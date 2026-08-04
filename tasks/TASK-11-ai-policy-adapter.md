# TASK-11: AI Policy Adapter (Provider-Agnostic)

**Epic**: [EPIC-03: Agentic Policy Scaffolding](EPIC-03-agentic-policy-scaffolding.md)  
**Priority**: Medium  
**Complexity**: High  
**Status**: Completed (2026-06-11)  
**Depends on**: TASK-09, TASK-10

---

## Problem

There is no standardized adapter in the project for requesting AI policy decisions while
keeping simulation code provider-neutral.

---

## Solution

Implement an `AIPolicyDecisionService` that conforms to the same policy interface and can
be configured to call a model/provider without changing simulation agents.

Requirements:

- structured input/output schema,
- strict response parsing,
- deterministic fallback on parsing or provider failures,
- configurable temperature/token limits for reproducibility.

---

## Acceptance Criteria

- [x] AI adapter can be toggled by configuration without code changes in agents.
- [x] Adapter returns validated `DecisionResult` objects only.
- [x] Provider/network errors trigger deterministic fallback automatically.
