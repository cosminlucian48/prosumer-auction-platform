# EPIC-03: Agentic Policy Scaffolding (Deterministic vs AI)

**Status**: In Progress  
**Priority**: High (research differentiator)  
**Depends on**: EPIC-02 (especially TASK-03 pluggable settlement chain)

---

## Summary

Introduce a policy abstraction layer so the same ActressMas simulation can run in:

- deterministic mode (current baseline),
- AI-assisted mode (policy suggestions with hard guardrails),
- hybrid mode (AI first, deterministic fallback).

This epic does not replace simulation mechanics. It isolates decision logic so dissertation
experiments can compare outcomes under identical world conditions.

---

## Why Here (Between EPIC-02 and EPIC-04)

This scaffolding is the best insertion point before major market features:

- EPIC-02 gives modular roles/capabilities and pluggable settlement channels.
- EPIC-03 adds the decision-policy seam.
- EPIC-04+ (auction, VPP, grid, forecasting) can then consume the same policy seam.

Placing it after auctions would force rework across market handlers and duplicate logic.

---

## Scope

- Policy interfaces and deterministic baseline implementation.
- Guardrail validator and deterministic fallback path.
- Configuration switches for policy mode and providers.
- Decision tracing for reproducible experiments.

Out of scope in this epic:

- Advanced model fine-tuning.
- Full auction/VPP feature completion.
- UI dashboards for evaluation.

---

## Subtasks (recommended order)

| Task | Title | Priority | Complexity |
|------|-------|----------|------------|
| [TASK-09](TASK-09-policy-interface-and-baseline.md) | Policy Interface + Deterministic Baseline Extraction | High | Medium |
| [TASK-10](TASK-10-policy-guardrails-fallback.md) | Policy Guardrails & Deterministic Fallback | High | Medium |
| [TASK-11](TASK-11-ai-policy-adapter.md) | AI Policy Adapter (Provider-Agnostic) | Medium | High |
| [TASK-12](TASK-12-policy-experiment-runner.md) | Experiment Runner & Decision Trace Metrics | High | Medium |

---

## Definition of Done

- [ ] A single simulation scenario can run with `Deterministic`, `AI`, or `Hybrid` mode.
- [ ] Guardrails reject unsafe AI actions and auto-fallback to deterministic policy.
- [ ] Decision traces are persisted with enough context to reproduce and compare runs.
- [x] No ActressMas engine changes are required; integration remains in project agents/services.
- [x] Baseline deterministic behavior remains functionally equivalent when `Deterministic` mode is selected.

---

## Notes

- Keep all physical constraints deterministic and enforced in C# (battery limits, grid limits,
  non-negative energy, role constraints).
- AI should only propose actions inside a bounded action space; execution still passes through
  deterministic validators.
