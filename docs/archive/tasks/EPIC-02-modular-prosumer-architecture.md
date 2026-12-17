# EPIC-02: Modular Prosumer Architecture

**Status**: Completed (2026-04-17)

## Summary

Make prosumer agents fully composable. Any prosumer instance must be able to run with any
subset of components — battery, generator, load, auction capability — without touching the
core orchestration logic or hardcoding component names.

Current state: readiness dependencies are already capability-driven in `ProsumerAgent`, and
`World.AddProsumer` already registers component agents conditionally from
`ProsumerCapabilities`. Remaining gaps are role-based endpoint registration, grouped message
types, and pluggable settlement strategy extraction.

## Motivation

- Dissertation requirement: support prosumer profiles — generation + storage, load-only,
  storage-only, auction-only buyer, etc.
- Auction integration (EPIC-04) needs to slot in as a first-class settlement channel without
  re-writing the surplus/deficit routing logic.
- Enables multi-agent scenarios where different prosumers have different roles.

## Subtasks (in recommended implementation order)

| Task | Title | Priority | Complexity |
|------|-------|----------|------------|
| [TASK-04](TASK-04-messagetypes-domain-grouping.md) | MessageTypes Domain Grouping | Medium | Low |
| [TASK-05](TASK-05-world-configuration-driven-composition.md) | World Configuration-Driven Composition | Low | Low |
| [TASK-01](TASK-01-dynamic-capability-readiness.md) | Dynamic Capability-Based Readiness | High | Medium |
| [TASK-02](TASK-02-role-endpoint-registration.md) | Role Endpoint Registration | High | High |
| [TASK-03](TASK-03-pluggable-settlement-strategy.md) | Pluggable Settlement Strategy Chain | Medium | High |

## Definition of Done

- [x] A prosumer can start with only load (no battery, no generator) without deadlocking.
- [x] A prosumer can start with battery + generator but no auction capability.
- [x] Adding a new component type requires changes in exactly one place (World).
- [x] `ProsumerAgent` contains zero direct calls to `AgentNames.GetBatteryName(...)` or
      similar hardcoded name helpers; uses a role registry instead.
- [x] Settlement strategy is swappable per-prosumer via configuration.
- [x] Build passes with zero errors after all refactors (no automated tests yet).

## Dependencies

- EPIC-01 (TASK-07) should land first — prosumer capability config in `appsettings.json`
  will drive which components are spawned in World, feeding this epic.

## Notes

- Auction scaffolding (`HandleSellingPrice`, `_isAuctioning`) was removed as dead code.
  `AuctionSettlementChannel` carries the activation guide and per-prosumer price preference
  notes for when EPIC-04 restores the auctioneer.
- `MessageTypes.Grid` class was removed entirely (grid settlement is now synchronous inside
  `GridSettlementChannel`). `StartAuctioning` was renamed to `NetEnergyReady` and moved to
  `MessageTypes.Lifecycle`.
- ActressMas agents communicate via string messages only. The role registry pattern does
  not require framework changes — it is a local dictionary in `ProsumerAgent`.
