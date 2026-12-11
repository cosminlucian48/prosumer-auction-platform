# TASK-09: Policy Interface + Deterministic Baseline Extraction

**Epic**: [EPIC-03: Agentic Policy Scaffolding](EPIC-03-agentic-policy-scaffolding.md)  
**Priority**: High  
**Complexity**: Medium  
**Status**: Completed (2026-04-17)  
**Depends on**: TASK-03

---

## Problem

Decision logic is embedded directly in prosumer handlers. This prevents side-by-side
comparison of deterministic and AI policies without code branching inside core agents.

---

## Solution

Extract decision logic behind policy interfaces and preserve current behavior as
`DeterministicPolicy`.

Suggested artifacts:

- `Services/Policy/IPolicyDecisionService.cs`
- `Services/Policy/DecisionContext.cs`
- `Services/Policy/DecisionResult.cs`
- `Services/Policy/DeterministicPolicyDecisionService.cs`

---

## Acceptance Criteria

- [x] Current deterministic outcomes are preserved when the deterministic policy is selected.
- [x] Prosumer settlement/bid logic calls policy interface, not direct hardcoded branches.
- [x] Policy context is immutable and serializable for replay.
