# EPIC-12: Observability, Metrics & Simulation Analytics

**Status**: Placeholder / Not Planned  
**Priority**: Medium  
**Depends on**: EPIC-01 (config layer), EPIC-08 (data persistence)

---

## Summary

Add structured per-tick metrics and end-of-simulation analytics so the simulation
produces quantifiable academic results: cost savings, self-sufficiency ratio, auction
efficiency, battery utilisation, etc. Extends the current Seq/Serilog logging with a
proper data pipeline.

---

## Potential Subtasks

- **Per-tick metrics record** — agent writes a structured `SimulationTick` row to DB
  after each settlement cycle (SOC, bill delta, energy settled via battery, grid, auction).
- **Simulation summary report** — at end-of-run, compute and log aggregate KPIs:
  self-sufficiency ratio, total grid import/export, total bill, peak battery SOC,
  auction clearing efficiency.
- **Seq dashboard / queries** — pre-built KQL/structured-log queries for Seq to filter
  by prosumer, tick range, settlement channel.
- **CSV export** — export simulation results to CSV for external analysis (Python/R).
- **Prometheus metrics endpoint** — expose live counters (ticks processed, energy settled,
  current SOC) via `/metrics` for Grafana dashboards (alternative to/alongside Seq).
- **Experiment runner** — script that runs multiple simulation configurations (different
  prosumer counts, auction formats, battery sizes) headlessly and collects results for
  comparison tables in the dissertation.
- **Reproducibility** — fixed random seed support (`"RandomSeed": 42` in appsettings)
  for deterministic replay of any simulation run.

---

## Notes

- Seq is already integrated and logs structured events. Extending it with a proper DB
  write path is incremental.
- The experiment runner is the highest-value item for dissertation data collection —
  once the core features are stable, batch runs across parameter sweeps produce the
  evidence base for academic conclusions.
