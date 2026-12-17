# EPIC-09: Web Dashboard & Visualisations

**Status**: Placeholder / Not Planned  
**Priority**: Medium (dissertation demo artifact)  
**Depends on**: EPIC-08 (backend API + SignalR)

---

## Summary

A real-time web dashboard that visualises the running MAS simulation: prosumer energy
flows, battery state, market prices, auction activity, and bill totals. The primary
artifact for demonstrating the platform in the dissertation.

This corresponds to the `03-web-dashboard` section documented in `docs/`.

---

## Potential Subtasks

- **Project scaffold** — React + TypeScript + Vite, served as a static site or via
  Docker `nginx` container; connects to EPIC-08 API and SignalR hub.
- **Live energy flow panel** — per-prosumer bar chart of generation vs. load vs. battery
  SOC; updates on each tick via SignalR.
- **Market price chart** — time-series line chart of grid buy/sell price per tick.
- **Auction activity panel** — current auction round, bids received, clearing price,
  volume settled; only visible when an auction format is active (EPIC-04).
- **Battery SOC gauge** — visual indicator per prosumer; colour-coded by charge level.
- **Bill tracker** — running total cost/revenue per prosumer; table with per-tick delta.
- **Simulation controls** — pause / resume / reset buttons calling EPIC-08 control endpoints.
- **Prosumer topology map** — node graph showing prosumers and the VPP/grid boundary
  (feeds from EPIC-05/06 when available).
- **Historical replay view** — scrub timeline to replay a previous simulation run from DB.

---

## Notes

- See `docs/03-web-dashboard/README.md` for the existing design notes on components,
  controls, and visualisations.
- Framework choice (React vs. Blazor vs. plain HTML) is TBD; React is assumed based on
  existing docs structure.
- Dashboard is read-only except for simulation controls; no agent messages are sent
  directly from the browser.
