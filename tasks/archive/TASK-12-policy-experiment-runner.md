# TASK-12: Experiment Runner & Decision Trace Metrics

**Epic**: [EPIC-03: Agentic Policy Scaffolding](EPIC-03-agentic-policy-scaffolding.md)  
**Priority**: High  
**Complexity**: Medium  
**Status**: Not Started  
**Depends on**: TASK-09, TASK-10

---

## Problem

Dissertation comparison requires reproducible A/B runs (deterministic vs AI vs hybrid),
but there is no run-mode control or unified metric trace schema.

---

## Solution

Add experiment-mode configuration and trace outputs for each decision.

Recommended modes:

- `Deterministic`
- `AI`
- `Hybrid`

Capture per decision:

- mode,
- context hash,
- proposed action,
- guardrail adjustments,
- fallback reason,
- resulting settlement/cost deltas.

---

## Acceptance Criteria

- [ ] Same scenario can run in all three modes with identical input seeds.
- [ ] Decision traces are persisted and queryable for comparative analysis.
- [ ] Core metrics are comparable across modes (bill, imports/exports, unmet demand, violations).
