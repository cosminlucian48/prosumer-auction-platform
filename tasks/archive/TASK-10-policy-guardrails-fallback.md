# TASK-10: Policy Guardrails & Deterministic Fallback

**Epic**: [EPIC-03: Agentic Policy Scaffolding](EPIC-03-agentic-policy-scaffolding.md)  
**Priority**: High  
**Complexity**: Medium  
**Status**: Completed (2026-06-08)  
**Depends on**: TASK-09

---

## Problem

AI-proposed actions can violate safety or physical constraints if executed directly.

---

## Solution

Add a deterministic guardrail validator and fallback mechanism.

Guardrails include:

- action bounds,
- battery SOC/capacity limits,
- non-negative and conserved energy movement,
- role/capability compatibility,
- timeout handling.

If validation fails or times out, fallback to deterministic policy.

---

## Acceptance Criteria

- [x] Invalid AI actions are rejected before execution.
- [x] Fallback path is deterministic and logged with reason codes.
- [x] Simulation continues without deadlocks on policy timeout/error.
