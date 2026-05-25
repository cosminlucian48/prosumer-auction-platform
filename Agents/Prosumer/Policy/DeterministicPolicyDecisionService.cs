using ProsumerAuctionPlatform.Constants;
using System.Collections.Generic;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Baseline deterministic policy: always prefer battery over grid.
    /// Returns a static ordered list of role names — zero allocations per call.
    /// Channel availability is checked at runtime by the chain runner in ProsumerAgent.
    /// </summary>
    internal sealed class DeterministicPolicyDecisionService : IPolicyDecisionService
    {
        private static readonly DecisionResult StaticDecision = new DecisionResult
        {
            SurplusChannelOrder = new[] { AgentRoles.Battery, AgentRoles.Grid },
            DeficitChannelOrder = new[] { AgentRoles.Battery, AgentRoles.Grid },
        };

        public DecisionResult DefaultDecision => StaticDecision;
        public DecisionResult Decide(DecisionContext _) => StaticDecision;
    }
}
