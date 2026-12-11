# EPIC-13: Dynamic World Composition & Runtime Lifecycle

**Status**: Placeholder / Not Planned  
**Priority**: Medium  
**Depends on**: EPIC-02 (role registry and dynamic readiness), TASK-07 heterogeneous startup composition

---

## Summary

Allow the running MAS world to add, remove, and reconfigure prosumers dynamically at safe
runtime boundaries. This goes beyond startup composition: the system should be able to apply
requested topology changes without corrupting readiness state, leaving orphaned component
agents behind, or mutating the world mid-settlement.

---

## Motivation

- Research scenarios may need new prosumers to join or leave while the simulation is running.
- Demand-side churn, outages, and late market participants are easier to model when world
  composition is not frozen at startup.
- A controlled runtime composition layer creates the foundation for future dashboard-driven
  experimentation and scenario control.

---

## Potential Subtasks

- **Composition manager service** — introduce a single orchestration layer that owns the
  desired and live prosumer topology instead of letting runtime code call `World.Add(...)`
  directly.
- **Tick-boundary mutation queue** — queue add/remove/update requests and apply them only at
  safe synchronization points, typically the end of a simulation tick.
- **Prosumer registry** — track live prosumers, their component agents, their capability flags,
  and their lifecycle state.
- **Graceful prosumer removal** — define cleanup semantics for pending energy buffers,
  outstanding battery requests, and in-flight component messages before an agent leaves.
- **Runtime capability reconfiguration** — support replacing a prosumer's capabilities by
  draining and rebuilding its component graph without restarting the world.
- **External control surface** — later, expose runtime topology changes through the backend API
  or a scenario runner once EPIC-08 lands.

---

## Definition of Done

- [ ] A prosumer can be added at runtime with a validated capability set and become active
      without restarting the simulation.
- [ ] A prosumer can be removed at runtime without leaving orphaned component agents or
      corrupted readiness state behind.
- [ ] Runtime topology changes are applied only at explicit safe points, not during arbitrary
      message handling.
- [ ] The world has a single composition orchestration service responsible for live topology.
- [ ] Build and existing startup scenarios continue to work unchanged.

---

## Notes

- This epic is intentionally separate from TASK-07. Startup composition and runtime mutation
  are different problems and should not be solved in the same implementation step.
- Direct agent naming and readiness coupling in `ProsumerAgent` should be reduced first via
  EPIC-02 so runtime composition does not need to patch hidden dependencies all over the code.
- The safest initial design is to treat runtime changes as desired-state updates processed by
  a queue at tick boundaries, not immediate graph mutation from arbitrary agents.