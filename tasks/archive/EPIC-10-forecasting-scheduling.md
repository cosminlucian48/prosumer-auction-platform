# EPIC-10: Forecasting & Predictive Scheduling

**Status**: Placeholder / Not Planned  
**Priority**: Low (research extension)  
**Depends on**: EPIC-02, EPIC-07 (price feed)

---

## Summary

Give prosumers the ability to look ahead — predicting near-future load, generation, and
market prices — so they can schedule battery charge/discharge proactively rather than
reacting tick-by-tick. This shifts the simulation from purely reactive to anticipatory.

---

## Potential Subtasks

- **Load forecast agent** — uses recent tick history and the loaded CSV profile to
  predict load for the next N ticks; publishes a `load_forecast <values>` message.
- **Generation forecast agent** — similar for solar/wind generation; could integrate a
  simple weather signal input.
- **Price forecast** — from historic CSV or EPIC-07 day-ahead prices; published as
  `price_forecast <values>`.
- **Prosumer scheduling agent** — receives all three forecasts; computes an optimal
  charge/discharge schedule for the battery (e.g. charge when price is low / generation
  is high, discharge when price is high / load peaks).
- **Schedule executor** — sends pre-computed `store`/`consume` instructions to the
  battery on each tick instead of waiting for surplus/deficit signals.
- **Forecast accuracy tracking** — stores forecast vs. actual delta to DB for
  academic analysis.

---

## Notes

- The simplest useful forecast is a moving average or last-N-ticks replay of the CSV
  profile. Full ML forecasting (LSTM, prophet) is optional.
- Anticipatory scheduling conflicts with the reactive settlement chain (TASK-03) —
  define which takes priority and under what conditions.
