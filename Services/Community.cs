using System;
using System.Collections.Generic;
using System.Linq;
using ProsumerAuctionPlatform.Constants;
using ProsumerAuctionPlatform.DatabaseConnections;

namespace ProsumerAuctionPlatform.Services
{
    /// <summary>One household to simulate: its agent name, its components and (if any) its battery and electric car.</summary>
    public sealed record HouseholdSpec(string Name, CapabilitySettings Capabilities, BatterySettings? Battery, CarSpec? Car = null);

    /// <summary>
    /// Decides which households take part in a run.
    /// <list type="bullet">
    /// <item><b>Dataset (default):</b> households from the database with their real PV and battery
    /// allocation; all 250, or the ids in <c>Simulation:HouseholdIds</c>.</item>
    /// <item><b>Manual:</b> the <c>Prosumers</c> list in the configuration, for hand-made test cases; without cars.</item>
    /// </list>
    /// </summary>
    public static class Community
    {
        public static IReadOnlyList<HouseholdSpec> Build(SimulationSettings settings) =>
            settings.Prosumers.Count > 0 ? FromConfiguration(settings) : FromDataset(settings.Simulation);

        private static IReadOnlyList<HouseholdSpec> FromConfiguration(SimulationSettings settings) =>
            settings.Prosumers
                .Select(p => new HouseholdSpec(p.Name, p.Capabilities, p.Capabilities.HasBattery ? p.BatteryFor(settings.Battery) : null))
                .ToList();

        private static IReadOnlyList<HouseholdSpec> FromDataset(SimulationOptions simulation)
        {
            IReadOnlyCollection<int> householdIds = simulation.HouseholdIds;
            var rows = DatabaseConnection.Instance.GetHouseholds();
            if (householdIds.Count > 0)
            {
                var unknown = householdIds.Except(rows.Select(r => r.ProsumerId)).ToList();
                if (unknown.Count > 0)
                    throw new InvalidOperationException(
                        $"Config error: Simulation:HouseholdIds contains ids not in the database: {string.Join(", ", unknown)}.");
                rows = rows.Where(r => householdIds.Contains(r.ProsumerId)).ToList();
            }

            return rows.Select(row => ToSpec(row, simulation.ElectricCars)).ToList();
        }

        private static HouseholdSpec ToSpec(HouseholdRow row, bool withCar)
        {
            BatterySettings? battery = null;
            if (row.BatteryModel != null)
            {
                // The dataset gives one efficiency per battery model; it is treated as round-trip and
                // split evenly between charging and discharging (assumption, see data/README.md).
                double oneWay = Math.Sqrt(row.RoundTripEfficiency);
                battery = new BatterySettings
                {
                    MaximumCapacity = row.CapacityKWh,
                    InitialStateOfChargePercent = row.CapacityKWh > 0 ? (row.InitialChargeKWh ?? 0) / row.CapacityKWh : 0,
                    ChargingEfficiency = oneWay,
                    DischargingEfficiency = oneWay,
                    MaxChargeKw = row.MaxChargeKw,
                    MaxDischargeKw = row.MaxDischargeKw,
                };
            }

            var capabilities = new CapabilitySettings
            {
                HasLoad = true,
                HasGenerator = row.HasPv,
                HasBattery = battery != null,
            };
            CarSpec? car = withCar && row.CarDailyEnergyKWh is { } energy
                ? new CarSpec(energy, row.DeparturePeriod!.Value, row.ArrivalPeriod!.Value, row.ChargerKw!.Value)
                : null;
            return new HouseholdSpec(AgentNames.GetProsumerName(row.ProsumerId), capabilities, battery, car);
        }
    }
}
