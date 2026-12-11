# EPIC-11: Demand Response & Smart Load Management

**Status**: Placeholder / Not Planned  
**Priority**: Low  
**Depends on**: EPIC-02, EPIC-04 (price signals from auction/market)

---

## Summary

Allow prosumers to reduce or shift their controllable load in response to high prices or
grid stress signals. The `ProsumerLoadAgent` currently reports a fixed pre-loaded profile;
this epic makes a portion of that load flexible and price-responsive.

---

## Potential Subtasks

- **Flexible vs. inflexible load split** — `ProsumerLoadAgent` distinguishes
  `baseload` (always on) from `flexLoad` (deferrable); reports both separately.
- **Demand response signal** — `EnergyMarketAgent` or a grid operator sends a
  `demand_response_event <curtailPercent> <durationTicks>` message when price exceeds a
  threshold.
- **Load curtailment handler** — prosumer reduces the flex portion of load for the
  signalled duration; logs curtailed kWh.
- **Load shifting** — defer flex load to a future tick window when price is lower;
  schedule via the forecasting agent (EPIC-10).
- **Incentive / compensation** — prosumers that respond to DR events receive a payment
  credit; settlement recorded in `_currentBill`.
- **Opt-in configuration** — `"DemandResponseEnabled": true` flag per prosumer in
  `appsettings.json`.

---

## Notes

- Demand response is a key mechanism in modern smart grids and a natural fit for an
  agent-based model (each agent makes its own curtailment decision).
- The `ProsumerLoadDataModel` and `ProsumerLoads.csv` would need a flex/base split column.
