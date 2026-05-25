using ProsumerAuctionPlatform.Constants;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Settlement
{
    /// <summary>
    /// Settlement channel that routes surplus/deficit through the Virtual Power Plant coordinator.
    /// Intended for EPIC-05.
    ///
    /// When active, the VPP aggregates offers from multiple prosumers and dispatches them as a
    /// single block to the grid or auction, achieving better rates than individual settlement.
    ///
    /// To activate:
    ///   1. Accept an <see cref="IProsumerSettlementContext"/> in the constructor.
    ///   2. Implement <see cref="TrySettleSurplus"/> to send an offer to the VPP coordinator agent.
    ///   3. Implement <see cref="TrySettleDeficit"/> to request energy from the VPP pool.
    ///   4. Handle VPP confirmation messages in ProsumerAgent and call On*Confirmed callbacks
    ///      (pattern identical to <see cref="BatterySettlementChannel"/>).
    ///   5. Uncomment <c>[AgentRoles.Vpp] = new VppSettlementChannel(this)</c> in ProsumerAgent
    ///      and update any policy that should prefer VPP over direct grid settlement.
    /// </summary>
    internal sealed class VppSettlementChannel : ISettlementChannel
    {
        public string Name => AgentRoles.Vpp;

        // TODO (EPIC-05): set to true once the VPP coordinator agent is registered.
        public bool IsAvailable             => false;
        public bool HasPendingSurplusRequest => false;
        public bool HasPendingDeficitRequest => false;

        public double TrySettleSurplus(double pending) => 0;
        public double TrySettleDeficit(double pending) => 0;
    }
}
