namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Machine-readable reason codes produced by <see cref="PolicyGuardrailValidator"/>.
    /// Used in Serilog structured logs and persisted in TASK-12 decision traces.
    /// </summary>
    internal enum GuardrailViolationReason
    {
        /// <summary>No violation — decision passed all checks.</summary>
        None,

        /// <summary>SurplusChannelOrder or DeficitChannelOrder is null or empty.</summary>
        EmptyChannelOrder,

        /// <summary>A role name in the decision is not registered in the channel registry.</summary>
        UnknownRole,

        /// <summary>
        /// The grid role is absent from the channel order.
        /// Grid must always be reachable as the final physical fallback.
        /// </summary>
        MissingRequiredGrid,

        /// <summary>
        /// The battery role is included in the channel order but the prosumer has no battery.
        /// </summary>
        BatteryRequestedWhenAbsent,

        /// <summary>
        /// The decision context carries a negative pending energy value (data integrity violation).
        /// </summary>
        NegativePendingEnergy,

        /// <summary>
        /// The policy service threw an exception during <c>Decide()</c>.
        /// The guardrail caught it and fell back to the deterministic baseline.
        /// </summary>
        PolicyException,
    }
}
