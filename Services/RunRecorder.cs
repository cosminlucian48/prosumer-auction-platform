using System;
using System.Collections.Generic;
using System.Linq;

namespace ProsumerAuctionPlatform.Services
{
    /// <summary>
    /// Collects what every household did in every tick, in memory, for the run folder
    /// (<see cref="RunFolder"/>). It only observes: agents never read from it, so it can't influence a
    /// run. Not thread-safe, like the rest of the world it relies on sequential execution.
    /// </summary>
    internal sealed class RunRecorder
    {
        private readonly Dictionary<string, HouseholdTick?[]> _ticks;

        public RunRecorder(IReadOnlyList<HouseholdSpec> households, int totalTicks)
        {
            Households = households;
            TotalTicks = totalTicks;
            _ticks = households.ToDictionary(h => h.Name, _ => new HouseholdTick?[totalTicks]);
        }

        public IReadOnlyList<HouseholdSpec> Households { get; }

        public int TotalTicks { get; }

        /// <summary>Called by a household when it has settled a tick.</summary>
        public void RecordSettlement(string household, int tick, HouseholdTick settled) => _ticks[household][tick] = settled;

        /// <summary>Called by the grid when it has billed a household's tick (always after its settlement).</summary>
        public void RecordCost(string household, int tick, double costEur)
        {
            if (_ticks[household][tick] is { } settled)
                _ticks[household][tick] = settled with { CostEur = costEur };
        }

        /// <summary>The household's settled ticks, in order.</summary>
        public IEnumerable<(int Tick, HouseholdTick Values)> TicksOf(string household)
        {
            var ticks = _ticks[household];
            for (int tick = 0; tick < ticks.Length; tick++)
            {
                if (ticks[tick] is { } values)
                    yield return (tick, values);
            }
        }

        /// <summary>The sum over all households for one tick, or null if a household didn't settle and get billed for it.</summary>
        public HouseholdTick? CommunityTick(int tick)
        {
            var total = HouseholdTick.Zero;
            foreach (var ticks in _ticks.Values)
            {
                if (ticks[tick] is not { CostEur: not null } values)
                    return null;
                total = total.Plus(values);
            }
            return total;
        }
    }

    /// <summary>
    /// One household's settled tick (kWh per tick). <paramref name="BatteryCharge"/> is the energy stored
    /// at the end of the tick; <paramref name="Car"/> is what the electric car took in; <paramref name="CostEur"/> is null until the grid has billed the tick.
    /// </summary>
    internal sealed record HouseholdTick(
        double Load, double Car, double Generation, double BatteryIn, double BatteryOut, double BatteryCharge,
        double Import, double Export, double? CostEur = null)
    {
        public static readonly HouseholdTick Zero = new(0, 0, 0, 0, 0, 0, 0, 0, CostEur: 0);

        public HouseholdTick Plus(HouseholdTick other) => new(
            Load + other.Load, Car + other.Car, Generation + other.Generation, BatteryIn + other.BatteryIn, BatteryOut + other.BatteryOut,
            BatteryCharge + other.BatteryCharge, Import + other.Import, Export + other.Export,
            (CostEur ?? 0) + (other.CostEur ?? 0));
    }
}
