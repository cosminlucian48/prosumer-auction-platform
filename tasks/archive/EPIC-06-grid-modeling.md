# EPIC-06: Grid Modeling & Network Constraints

**Status**: Placeholder / Not Planned  
**Priority**: Low (academic extension)  
**Depends on**: EPIC-02, EPIC-04

---

## Summary

Model the physical electricity grid as a first-class entity in the simulation. Trades
between prosumers are only valid if the grid can carry the power without violating line
capacity or voltage constraints. This makes the simulation physically realistic and enables
research into congestion management and locational marginal pricing.

---

## Potential Subtasks

- **Grid topology agent** — holds a node/edge graph (busses and transmission lines);
  exposes a `can_route <from> <to> <kWh>` query message.
- **Line capacity constraints** — each edge has a maximum power flow; trades that would
  overload a line are rejected or curtailed.
- **Voltage / power-flow model** — simple DC power-flow approximation per simulation
  tick; or a simplified Kirchhoff-based model.
- **Locational marginal pricing (LMP)** — grid congestion produces different prices at
  different nodes; prosumers at congested nodes pay/receive a congestion component.
- **Grid operator agent** — dispatches prosumers to relieve congestion; sends curtailment
  messages to specific batteries or generators.
- **Grid topology configuration** — node/edge definition in a JSON or CSV file loaded at
  startup; prosumers assigned to nodes.
- **Fault simulation** — line trip events; prosumers islanded or re-routed.

---

## Notes

- This is the most academically complex epic. A DC power-flow model requires linear
  algebra (admittance matrix). Consider using a library or simplifying to a radial
  network with path-based flow checks.
- Without this epic, all trades are assumed lossless with unlimited grid capacity.
