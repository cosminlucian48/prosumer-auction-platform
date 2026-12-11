# EPIC-08: Backend API & Data Services Layer

**Status**: Placeholder / Not Planned  
**Priority**: Medium (required before dashboard)  
**Depends on**: EPIC-01, EPIC-02

---

## Summary

Expose the simulation state and historical data through a REST/WebSocket API so that
external clients (dashboard, test harness, external research tools) can interact with the
running MAS without coupling to internal agent message passing.

This corresponds to the `02-backend-interface-layer` section documented in `docs/`.

---

## Potential Subtasks

- **ASP.NET Core host alongside MAS** — run a Kestrel web server in the same process (or
  a separate sidecar container) that shares the SQLite database with the simulation.
- **REST endpoints** — tick status, prosumer list, per-prosumer energy summary, battery
  SOC, market price history, bill totals. See `docs/02-backend-interface-layer/api-endpoints/`.
- **SignalR hub** — push live tick events, SOC updates, and price changes to connected
  dashboard clients in real time. See `docs/02-backend-interface-layer/signalr-hubs/`.
- **Data persistence service** — agents write structured records to SQLite after each
  tick; API reads from DB (no direct agent calls from API layer).
- **Simulation control endpoints** — `POST /sim/pause`, `/sim/resume`, `/sim/reset`;
  inject into the MAS via a shared control channel.
- **Authentication & CORS** — API key header or JWT for non-localhost access; CORS
  configured for the dashboard origin.
- **OpenAPI / Swagger** — auto-generated API docs; useful for dissertation documentation.

---

## Notes

- The clearest separation: agents write state to SQLite → API reads from SQLite. No
  direct agent-to-API coupling. This avoids thread-safety issues with ActressMas.
- `docker-compose.yml` would add an `api` service alongside `prosumer-dev`.
- See `docs/02-backend-interface-layer/README.md` for the existing design notes.
