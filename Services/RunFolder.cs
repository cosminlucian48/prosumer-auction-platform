using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ProsumerAuctionPlatform.Services
{
    /// <summary>
    /// Writes a finished run to its own folder: settings, metrics and per-tick values. The files are the
    /// source of truth for results; tools/log_run.py copies them to MLflow
    /// (docs/features/results.md, ADR-008).
    /// </summary>
    internal static class RunFolder
    {
        private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
        private const double HoursPerTick = Utils.MinutesPerTick / 60.0;
        private const string TickColumns =
            "load_kwh,car_kwh,pv_generation_kwh,battery_in_kwh,battery_out_kwh,battery_charge_kwh,import_kwh,export_kwh,cost_eur";

        /// <summary>Writes all files and returns the folder's path.</summary>
        public static string Write(SimulationSettings settings, RunRecorder recorder, MarketDay market, DateTimeOffset startedAt)
        {
            string folder = CreateFolder(settings, startedAt);
            var community = Enumerable.Range(0, recorder.TotalTicks)
                .Select(tick => (Tick: tick, Values: recorder.CommunityTick(tick)))
                .Where(t => t.Values != null)
                .Select(t => (t.Tick, Values: t.Values!))
                .ToList();
            var households = recorder.Households.Select(h => Totals(h, recorder)).ToList();

            File.WriteAllLines(Path.Combine(folder, "community_ticks.csv"),
                community
                    .Select(t => $"{t.Tick},{Utils.TimeOfDay(t.Tick)},{Row(t.Values)}," +
                        $"{Utils.Num(market.PriceAt(t.Tick))},{Utils.Num(MarketCost(t.Tick, t.Values, market))},{Utils.Num(Overload(t.Values, settings.Simulation))}")
                    .Prepend($"tick,time,{TickColumns},market_price_eur_per_kwh,market_cost_eur,overload_kwh"));

            File.WriteAllLines(Path.Combine(folder, "household_ticks.csv"),
                recorder.Households
                    .SelectMany(h => recorder.TicksOf(h.Name)
                        .Select(t => $"{h.Name},{t.Tick},{Utils.TimeOfDay(t.Tick)},{Row(t.Values)}"))
                    .Prepend($"household,tick,time,{TickColumns}"));

            File.WriteAllLines(Path.Combine(folder, "households.csv"),
                households.Select(HouseholdRow).Prepend(
                    "household,has_pv,battery_capacity_kwh,battery_charging_efficiency,battery_discharging_efficiency," +
                    "battery_max_charge_kw,battery_max_discharge_kw,car_daily_kwh,car_departure_period,car_arrival_period,car_charger_kw,load_kwh,car_kwh,pv_generation_kwh,battery_in_kwh,battery_out_kwh," +
                    "battery_charge_start_kwh,battery_charge_end_kwh,import_kwh,export_kwh,billed_eur"));

            WriteJson(folder, "metrics.json", Metrics(households, community, market, settings.Simulation));

            // Last on purpose: a folder without run.json is an unfinished write.
            WriteJson(folder, "run.json", Description(settings, recorder, market, startedAt, Path.GetFileName(folder), community.Count));
            return folder;
        }

        private static string CreateFolder(SimulationSettings settings, DateTimeOffset startedAt)
        {
            string name = $"{startedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{settings.RunName}";
            string folder = Path.Combine(settings.Run.OutputFolder, name);
            for (int n = 2; Directory.Exists(folder); n++)
                folder = Path.Combine(settings.Run.OutputFolder, $"{name}-{n}");
            Directory.CreateDirectory(folder);
            return folder;
        }

        private static Dictionary<string, object> Metrics(
            IReadOnlyList<HouseholdTotals> households, IReadOnlyList<(int Tick, HouseholdTick Values)> community, MarketDay market,
            SimulationOptions simulation)
        {
            // Mechanisms are compared on the total cost. It contains the battery term because without the battery term, simply draining the
            // batteries would look like a gain (ADR-009).
            double marketCost = community.Sum(t => MarketCost(t.Tick, t.Values, market));
            double batteryDifference = households.Sum(h =>
                (h.ChargeAtStart - h.ChargeAtEnd) * market.RefillPrice(h.Household.Battery?.ChargingEfficiency ?? 1));

            double overload = community.Sum(t => Overload(t.Values, simulation));
            double overloadCost = overload * simulation.OverloadEurPerKWh;

            var metrics = new Dictionary<string, object>
            {
                ["load_kwh"] = households.Sum(h => h.Sum.Load),
                ["car_kwh"] = households.Sum(h => h.Sum.Car),
                ["pv_generation_kwh"] = households.Sum(h => h.Sum.Generation),
                ["import_kwh"] = households.Sum(h => h.Sum.Import),
                ["export_kwh"] = households.Sum(h => h.Sum.Export),
                ["battery_in_kwh"] = households.Sum(h => h.Sum.BatteryIn),
                ["battery_out_kwh"] = households.Sum(h => h.Sum.BatteryOut),
                ["battery_charge_start_kwh"] = households.Sum(h => h.ChargeAtStart),
                ["battery_charge_end_kwh"] = households.Sum(h => h.ChargeAtEnd),
                ["billed_eur"] = households.Sum(h => h.Sum.CostEur ?? 0),
                ["market_cost_eur"] = marketCost,
                ["battery_difference_eur"] = batteryDifference,
                ["adjusted_market_cost_eur"] = marketCost + batteryDifference,
                ["overload_kwh"] = overload,
                ["overload_cost_eur"] = overloadCost,
                ["total_cost_eur"] = marketCost + batteryDifference + overloadCost,
                ["max_energy_balance_error_kwh"] = households.Max(h => Math.Abs(h.Imbalance)),
            };

            // Peaks are net at community level: what would flow through the shared cable.
            if (community.Count > 0)
            {
                AddPeak("import", community.MaxBy(t => t.Values.Import - t.Values.Export), sign: 1);
                AddPeak("export", community.MaxBy(t => t.Values.Export - t.Values.Import), sign: -1);
            }
            return metrics;

            void AddPeak(string direction, (int Tick, HouseholdTick Values) peak, int sign)
            {
                double kw = Math.Max(0, sign * (peak.Values.Import - peak.Values.Export) / HoursPerTick);
                metrics[$"peak_{direction}_kw"] = kw;
                if (kw > 0)
                    metrics[$"peak_{direction}_time"] = $"day {peak.Tick / Utils.TicksPerDay + 1} {Utils.TimeOfDay(peak.Tick)}";
            }
        }

        private static object Description(
            SimulationSettings settings, RunRecorder recorder, MarketDay market, DateTimeOffset startedAt,
            string folderName, int completeTicks)
        {
            var (commit, uncommittedChanges) = GitState();
            return new
            {
                folder = folderName,
                name = settings.RunName,
                scenario = settings.Scenario,
                mechanism = settings.Simulation.Mechanism,
                price_day = market.Name,
                price_date = market.Date,
                started_at = startedAt.ToString("O", CultureInfo.InvariantCulture),
                correlation_id = Utils.CorrelationId,
                git_commit = commit,
                uncommitted_changes = uncommittedChanges,
                households = recorder.Households.Count,
                households_with_pv = recorder.Households.Count(h => h.Capabilities.HasGenerator),
                households_with_battery = recorder.Households.Count(h => h.Battery != null),
                households_with_car = recorder.Households.Count(h => h.Car != null),
                cable_limit_kw = settings.Simulation.CableLimitKw,
                overload_eur_per_kwh = settings.Simulation.OverloadEurPerKWh,
                days = settings.Simulation.Days,
                ticks = recorder.TotalTicks,
                complete_ticks = completeTicks,
                // Only the model settings: no environment values, so no secrets can end up here.
                settings = new { settings.Simulation, settings.Battery, settings.Prosumers },
            };
        }

        private static HouseholdTotals Totals(HouseholdSpec household, RunRecorder recorder)
        {
            var sum = HouseholdTick.Zero;
            double chargeAtStart = household.Battery?.InitialChargeKWh ?? 0;
            double chargeAtEnd = chargeAtStart;
            foreach (var (_, values) in recorder.TicksOf(household.Name))
            {
                sum = sum.Plus(values);
                chargeAtEnd = values.BatteryCharge;
            }
            return new HouseholdTotals(household, sum, chargeAtStart, chargeAtEnd);
        }

        private static string HouseholdRow(HouseholdTotals h) => string.Join(',',
            h.Household.Name, h.Household.Capabilities.HasGenerator ? "true" : "false",
            Utils.Num(h.Household.Battery?.MaximumCapacity ?? 0),
            // Efficiency 1 without a battery, so calculations over all households need no special case.
            Utils.Num(h.Household.Battery?.ChargingEfficiency ?? 1), Utils.Num(h.Household.Battery?.DischargingEfficiency ?? 1),
            Limit(h.Household.Battery?.MaxChargeKw), Limit(h.Household.Battery?.MaxDischargeKw),
            // Empty without a car.
            Limit(h.Household.Car?.DailyEnergyKWh), h.Household.Car?.DeparturePeriod.ToString(CultureInfo.InvariantCulture) ?? "",
            h.Household.Car?.ArrivalPeriod.ToString(CultureInfo.InvariantCulture) ?? "", Limit(h.Household.Car?.ChargerKw),
            Utils.Num(h.Sum.Load), Utils.Num(h.Sum.Car), Utils.Num(h.Sum.Generation), Utils.Num(h.Sum.BatteryIn), Utils.Num(h.Sum.BatteryOut),
            Utils.Num(h.ChargeAtStart), Utils.Num(h.ChargeAtEnd),
            Utils.Num(h.Sum.Import), Utils.Num(h.Sum.Export), Utils.Num(h.Sum.CostEur ?? 0));

        /// <summary>A number that may be missing; empty = unlimited, or no such device.</summary>
        private static string Limit(double? kw) => kw is { } value ? Utils.Num(value) : "";

        /// <summary>
        /// What the community's net energy of one tick costs at the market price; negative = it earns.
        /// Every household pays this price for its own net energy, so the sum is the community's cost.
        /// </summary>
        private static double MarketCost(int tick, HouseholdTick community, MarketDay market) =>
            (community.Import - community.Export) * market.PriceAt(tick);

        /// <summary>
        /// Energy of one tick above the cable limit (kWh), in either direction: the cable doesn't care
        /// whether the street imports or exports.
        /// </summary>
        private static double Overload(HouseholdTick community, SimulationOptions simulation) =>
            Math.Max(0, Math.Abs(community.Import - community.Export) - simulation.CableLimitKw * HoursPerTick);

        private static string Row(HouseholdTick t) => string.Join(',',
            Utils.Num(t.Load), Utils.Num(t.Car), Utils.Num(t.Generation), Utils.Num(t.BatteryIn), Utils.Num(t.BatteryOut),
            Utils.Num(t.BatteryCharge), Utils.Num(t.Import), Utils.Num(t.Export),
            t.CostEur is { } cost ? Utils.Num(cost) : "");

        private static void WriteJson(string folder, string file, object content) =>
            File.WriteAllText(Path.Combine(folder, file), JsonSerializer.Serialize(content, Json) + "\n");

        /// <summary>The commit the code ran from, and whether anything but documentation differed from it.</summary>
        private static (string Commit, bool? UncommittedChanges) GitState()
        {
            string? commit = Git("rev-parse", "HEAD");
            string? changes = Git("status", "--porcelain", "--", ".", ":!docs", ":!*.md");
            return (commit ?? "unknown", changes == null ? null : changes.Length > 0);
        }

        private static string? Git(params string[] arguments)
        {
            try
            {
                var start = new ProcessStartInfo("git", arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
                using var process = Process.Start(start)!;
                process.ErrorDataReceived += (_, _) => { };
                process.BeginErrorReadLine();
                string output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                return process.ExitCode == 0 ? output : null;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return null; // git isn't installed
            }
        }

        private sealed record HouseholdTotals(HouseholdSpec Household, HouseholdTick Sum, double ChargeAtStart, double ChargeAtEnd)
        {
            /// <summary>The energy balance check of the end summary; 0 when balanced.</summary>
            public double Imbalance =>
                (Sum.Generation - Sum.Load - Sum.Car) - (Sum.Export - Sum.Import) - (Sum.BatteryIn - Sum.BatteryOut);
        }
    }
}
