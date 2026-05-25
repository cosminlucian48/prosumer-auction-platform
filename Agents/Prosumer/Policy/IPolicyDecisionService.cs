namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Decides settlement channel priority given the current prosumer state.
    /// The channel registry is injected at construction — <see cref="Decide"/> only needs live state.
    /// Implementations: deterministic baseline, AI-assisted, or hybrid fallback.
    /// </summary>
    public interface IPolicyDecisionService
    {
        /// <summary>
        /// Safe starting order used before the first live tick arrives (e.g. battery callbacks
        /// that fire before the first <c>NetEnergyReady</c> cycle).
        /// </summary>
        DecisionResult DefaultDecision { get; }

        /// <summary>Decide channel order given the current prosumer state snapshot.</summary>
        DecisionResult Decide(DecisionContext context);
    }
}
