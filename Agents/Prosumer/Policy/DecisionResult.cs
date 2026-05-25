using System.Collections.Generic;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Policy decision: settlement channel priority as an ordered list of role names
    /// (e.g. <see cref="Constants.AgentRoles.Battery"/>, <see cref="Constants.AgentRoles.Grid"/>).
    /// Serializable for experiment replay (TASK-12). The chain runner in ProsumerAgent
    /// resolves role names to concrete channel instances at execution time.
    /// </summary>
    public sealed record DecisionResult
    {
        public required IReadOnlyList<string> SurplusChannelOrder { get; init; }
        public required IReadOnlyList<string> DeficitChannelOrder { get; init; }
    }
}
