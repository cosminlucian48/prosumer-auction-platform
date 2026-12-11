# EPIC-07: Real Energy Market Integration

**Status**: Placeholder / Not Planned  
**Priority**: Low  
**Depends on**: EPIC-01 (secrets management for API keys)

---

## Summary

Replace or augment the synthetic `EnergyMarketAgent` price feed with real-world energy
market data. Simulation ticks align to real time intervals; prices come from an external
API (day-ahead market, spot market, or a historical dataset replay).

---

## Potential Subtasks

- **Price feed adapter interface** — `IMarketPriceFeed` abstraction injected into
  `EnergyMarketAgent`; implementations: synthetic (current), CSV replay, API live.
- **Historical CSV price replay** — extend `EnergyMarketPrices.csv` to include real
  day-ahead prices from ENTSO-E or Nord Pool; `EnergyMarketAgent` replays in sequence.
- **ENTSO-E Transparency Platform API client** — fetch day-ahead prices for a configured
  bidding zone; cache per day. Requires API key (store via TASK-08 user secrets).
- **Real-time spot market feed** — WebSocket or polling integration with a market
  operator; injects live prices into the running simulation.
- **Price forecast injection** — publish predicted prices one interval ahead so prosumers
  can make anticipatory battery charge/discharge decisions.
- **Carbon intensity feed** — alongside price, inject a CO₂ intensity signal so prosumers
  can optimise for emissions, not just cost.

---

## Notes

- ENTSO-E Transparency Platform: https://transparency.entsoe.eu/  
  Free API key after registration; `/api?documentType=A44` for day-ahead prices.
- Separating the feed from the agent (adapter pattern) keeps the simulation architecture
  unchanged whether prices are synthetic or live.
- Time alignment: simulation ticks are currently ~1.5 s; real markets clear hourly. A
  mapping between tick index and market interval is needed.
