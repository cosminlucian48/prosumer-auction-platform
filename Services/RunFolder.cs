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
            "load_kwh,pv_generation_kwh,battery_in_kwh,battery_out_kwh,battery_charge_kwh,import_kwh,export_kwh,cost_eur";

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
                        $"{Utils.Num(market.PriceAt(t.Tick))},{Utils.Num(MarketCost(t.Tick, t.Values, market))}")
                    .Prepend($"tick,time,{TickColumns},market_price_eur_per_kwh,market_cost_eur"));

            File.WriteAllLines(Path.Combine(folder, "household_ticks.csv"),
                recorder.Households
                    .SelectMany(h => recorder.TicksOf(h.Name)
                        .Select(t => $"{h.Name},{t.Tick},{Utils.TimeOfDay(t.Tick)},{Row(t.Values)}"))
                    .Prepend($"household,tick,time,{TickColumns}"));

            File.WriteAllLines(Path.Combine(folder, "households.csv"),
                households.Select(HouseholdRow).Prepend(
                    "household,has_pv,battery_capacity_kwh,battery_charging_efficiency,battery_discharging_efficiency," +
                    "battery_max_charge_kw,battery_max_discharge_kw,load_kwh,pv_generation_kwh,battery_in_kwh,battery_out_kwh," +
                    "battery_charge_start_kwh,battery_charge_end_kwh,import_kwh,export_kwh,billed_eur"));

            WriteJson(folder, "metrics.json", Metrics(households, community, market));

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
            IReadOnlyList<HouseholdTotals> households, IReadOnlyList<(int Tick, HouseholdTick Values)> community, MarketDay market)
        {
            // Mechanisms are compared on the adjusted cost: without the battery term, simply draining the
            // batteries would look like a gain (ADR-009).
            double marketCost = community.Sum(t => MarketCost(t.Tick, t.Values, market));
            double batteryDifference = households.Sum(h =>
                (h.ChargeAtStart - h.ChargeAtEnd) * market.RefillPrice(h.Household.Battery?.ChargingEfficiency ?? 1));

            var metrics = new Dictionary<string, object>
            {
                ["load_kwh"] = households.Sum(h => h.Sum.Load),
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
                ["max_energy_balance_error_kwh"] = households.Max(h => Math.Abs(h.Imbalance)),
            };

            // Peaks are net at community level: what would flow through a shared transformer.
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
                days = settings.Simulation.Days,
                ticks = recorder.TotalTicks,
                complete_ticks = completeTicks,
                // Only the model settings: no environment values, so no secrets can end up here.
                settings = new { settings.Simulation, settings.Battery, settings.Prosumers },
            };
        }

        private static HouseholdTotals Totals(HouseholdSpec household, RunRecorder recorder)
        {
            var sum = new HouseholdTick(0, 0, 0, 0, 0, 0, 0, 0);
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
            Utils.Num(h.Sum.Load), Utils.Num(h.Sum.Generation), Utils.Num(h.Sum.BatteryIn), Utils.Num(h.Sum.BatteryOut),
            Utils.Num(h.ChargeAtStart), Utils.Num(h.ChargeAtEnd),
            Utils.Num(h.Sum.Import), Utils.Num(h.Sum.Export), Utils.Num(h.Sum.CostEur ?? 0));

        /// <summary>A power limit; empty = unlimited or no battery.</summary>
        private static string Limit(double? kw) => kw is { } value ? Utils.Num(value) : "";

        /// <summary>
        /// What the community's net energy of one tick costs the VPP on the market; negative = it earns.
        /// Households' imports and exports cancel out: the VPP supplies everyone and only trades the rest.
        /// </summary>
        private static double MarketCost(int tick, HouseholdTick community, MarketDay market) =>
            (community.Import - community.Export) * market.PriceAt(tick);

        private static string Row(HouseholdTick t) => string.Join(',',
            Utils.Num(t.Load), Utils.Num(t.Generation), Utils.Num(t.BatteryIn), Utils.Num(t.BatteryOut),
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
                (Sum.Generation - Sum.Load) - (Sum.Export - Sum.Import) - (Sum.BatteryIn - Sum.BatteryOut);
        }
    }
}
