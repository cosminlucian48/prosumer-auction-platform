using System;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Immutable snapshot of prosumer state at the point of a settlement decision.
    /// Serializable for experiment replay and frontend exposure.
    /// </summary>
    public sealed record DecisionContext
    {
        public required int ProsumerId { get; init; }

        // Capabilities
        public required bool HasBattery { get; init; }
        public required bool HasGenerator { get; init; }
        public required bool HasLoad { get; init; }

        // Energy state
        public required double PendingSurplusEnergy { get; init; }
        public required double PendingDeficitEnergy { get; init; }
        public required double BatterySOC { get; init; }

        // Market prices
        public required double GridBuyPrice { get; init; }
        public required double GridSellPrice { get; init; }

        // Simulation time of the triggering tick
        public required DateTime SimulationTime { get; init; }
    }
}
