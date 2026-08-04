using ProsumerAuctionPlatform.Constants;
using System;
using System.Collections.Generic;

namespace ProsumerAuctionPlatform.Agents.Prosumer.Policy
{
    /// <summary>
    /// Validates a <see cref="DecisionResult"/> against physical and structural constraints
    /// before it is handed to the settlement chain runner.
    /// <para>
    /// On any violation the invalid result is discarded, the reason is logged with a structured
    /// Serilog warning, and the deterministic fallback decision is returned instead.
    /// This ensures the simulation never deadlocks due to a bad policy output.
    /// </para>
    /// </summary>
    internal sealed class PolicyGuardrailValidator
    {
        private readonly IPolicyDecisionService _fallback;
        private readonly IReadOnlyCollection<string> _knownRoles;

        /// <param name="fallback">
        /// Deterministic baseline service whose <see cref="IPolicyDecisionService.DefaultDecision"/>
        /// is returned whenever validation fails.
        /// </param>
        /// <param name="knownRoles">
        /// The set of role names that are registered in the channel registry.
        /// Any role name outside this set is considered unknown.
        /// </param>
        public PolicyGuardrailValidator(
            IPolicyDecisionService fallback,
            IReadOnlyCollection<string> knownRoles)
        {
            _fallback   = fallback ?? throw new ArgumentNullException(nameof(fallback));
            _knownRoles = knownRoles ?? throw new ArgumentNullException(nameof(knownRoles));
        }

        /// <summary>
        /// Validates <paramref name="candidate"/>. Returns it unchanged when all checks pass.
        /// Returns the deterministic fallback decision and logs a warning when any check fails.
        /// Catches and logs any exception thrown by an upstream <c>Decide()</c> call.
        /// </summary>
        /// <param name="candidate">The decision result to validate.</param>
        /// <param name="context">The decision context used to produce the candidate.</param>
        /// <param name="agentName">The prosumer agent name — included in log output.</param>
        public DecisionResult ValidateOrFallback(
            DecisionResult candidate,
            DecisionContext context,
            string agentName)
        {
            try
            {
                var (isValid, reason) = Validate(candidate, context);
                if (isValid)
                    return candidate;

                Serilog.Log.Warning(
                    "Guardrail violation {Reason} for prosumer {Agent} — falling back to deterministic policy. " +
                    "Surplus order: [{SurplusOrder}], Deficit order: [{DeficitOrder}]",
                    reason,
                    agentName,
                    candidate?.SurplusChannelOrder != null ? string.Join(", ", candidate.SurplusChannelOrder) : "<null>",
                    candidate?.DeficitChannelOrder != null ? string.Join(", ", candidate.DeficitChannelOrder) : "<null>");

                return _fallback.DefaultDecision;
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex,
                    "Guardrail caught exception {Reason} for prosumer {Agent} — falling back to deterministic policy",
                    GuardrailViolationReason.PolicyException,
                    agentName);

                return _fallback.DefaultDecision;
            }
        }

        // ── Private validation rules ────────────────────────────────────────────

        private (bool IsValid, GuardrailViolationReason Reason) Validate(
            DecisionResult candidate,
            DecisionContext context)
        {
            // Rule: non-negative pending energy (data integrity)
            if (context.PendingSurplusEnergy < 0 || context.PendingDeficitEnergy < 0)
                return (false, GuardrailViolationReason.NegativePendingEnergy);

            // Rule: non-null / non-empty channel orders
            if (candidate?.SurplusChannelOrder == null || candidate.SurplusChannelOrder.Count == 0 ||
                candidate.DeficitChannelOrder  == null || candidate.DeficitChannelOrder.Count  == 0)
                return (false, GuardrailViolationReason.EmptyChannelOrder);

            // Rule: all role names must be registered
            foreach (var role in candidate.SurplusChannelOrder)
            {
                if (!_knownRoles.Contains(role))
                    return (false, GuardrailViolationReason.UnknownRole);
            }
            foreach (var role in candidate.DeficitChannelOrder)
            {
                if (!_knownRoles.Contains(role))
                    return (false, GuardrailViolationReason.UnknownRole);
            }

            // Rule: grid must always be reachable as the final fallback
            if (!candidate.SurplusChannelOrder.Contains(AgentRoles.Grid) ||
                !candidate.DeficitChannelOrder.Contains(AgentRoles.Grid))
                return (false, GuardrailViolationReason.MissingRequiredGrid);

            // Rule: battery role must only appear when the prosumer actually has a battery
            if (!context.HasBattery)
            {
                if (candidate.SurplusChannelOrder.Contains(AgentRoles.Battery) ||
                    candidate.DeficitChannelOrder.Contains(AgentRoles.Battery))
                    return (false, GuardrailViolationReason.BatteryRequestedWhenAbsent);
            }

            return (true, GuardrailViolationReason.None);
        }
    }
}
