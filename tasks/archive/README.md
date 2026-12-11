# Task Board

All planned improvements for the Prosumer Auction Platform simulation.

The tables, "up next" list, and dependency graph below are **generated** from the
`**Status**` / `**Depends on**` fields in each `EPIC-*.md` / `TASK-*.md` file. Never edit
them by hand — edit the individual task/epic files instead, then run:

```
python3 tasks/scripts/parse_tasks.py
```

For a visual, filterable version of this board (status columns + interactive dependency
graph), open **[Grid Control](https://claude.ai/code/artifact/b805e92e-9ec9-44d2-bf51-daa896212b8b)**
— see `tasks/board.json` for the raw data and `.claude/skills/task-workflow/SKILL.md` for
the workflow that keeps it in sync.

---

<!-- GENERATED:BEGIN (do not edit — run tasks/scripts/parse_tasks.py) -->

## Epics

| ID | Title | Status |
|----|-------|--------|
| [EPIC-01](EPIC-01-project-configuration-secrets.md) | Project Configuration & Secrets Management | Completed |
| [EPIC-02](EPIC-02-modular-prosumer-architecture.md) | Modular Prosumer Architecture | Completed |
| [EPIC-03](EPIC-03-agentic-policy-scaffolding.md) | Agentic Policy Scaffolding (Deterministic vs AI) | In Progress |
| [EPIC-04](EPIC-04-auction-engine.md) | Auction Engine — Multi-Format Auctions | Placeholder |
| [EPIC-05](EPIC-05-virtual-power-plant.md) | Virtual Power Plant (VPP) Aggregation | Placeholder |
| [EPIC-06](EPIC-06-grid-modeling.md) | Grid Modeling & Network Constraints | Placeholder |
| [EPIC-07](EPIC-07-real-energy-market-integration.md) | Real Energy Market Integration | Placeholder |
| [EPIC-08](EPIC-08-backend-api-layer.md) | Backend API & Data Services Layer | Placeholder |
| [EPIC-09](EPIC-09-web-dashboard.md) | Web Dashboard & Visualisations | Placeholder |
| [EPIC-10](EPIC-10-forecasting-scheduling.md) | Forecasting & Predictive Scheduling | Placeholder |
| [EPIC-11](EPIC-11-demand-response.md) | Demand Response & Smart Load Management | Placeholder |
| [EPIC-12](EPIC-12-observability-analytics.md) | Observability, Metrics & Simulation Analytics | Placeholder |
| [EPIC-13](EPIC-13-dynamic-world-composition.md) | Dynamic World Composition & Runtime Lifecycle | Placeholder |

## Tasks

| ID | Title | Epic | Priority | Complexity | Status |
|----|-------|------|----------|------------|--------|
| [TASK-01](TASK-01-dynamic-capability-readiness.md) | Dynamic Capability-Based Readiness | EPIC-02 | **High** | Medium | Completed |
| [TASK-02](TASK-02-role-endpoint-registration.md) | Role Endpoint Registration | EPIC-02 | **High** | High | Completed |
| [TASK-03](TASK-03-pluggable-settlement-strategy.md) | Pluggable Settlement Strategy Chain | EPIC-02 | Medium | High | Completed |
| [TASK-04](TASK-04-messagetypes-domain-grouping.md) | MessageTypes Domain Grouping | EPIC-02 | Medium | Low | Completed |
| [TASK-05](TASK-05-world-configuration-driven-composition.md) | World Configuration-Driven Composition | EPIC-02 | Low | Low | Completed |
| [TASK-06](TASK-06-dotnet-framework-upgrade.md) | Upgrade Target Framework to .NET 8 | EPIC-01 | Medium | Low | Completed |
| [TASK-07](TASK-07-prosumer-capability-configuration.md) | Prosumer Capability Configuration in appsettings | EPIC-01 | Medium | Medium | Completed |
| [TASK-08](TASK-08-secrets-configuration-management.md) | Secrets & Environment Variable Hardening | EPIC-01 | **High** | Medium | Completed |
| [TASK-09](TASK-09-policy-interface-and-baseline.md) | Policy Interface + Deterministic Baseline Extraction | EPIC-03 | **High** | Medium | Completed |
| [TASK-10](TASK-10-policy-guardrails-fallback.md) | Policy Guardrails & Deterministic Fallback | EPIC-03 | **High** | Medium | Completed |
| [TASK-11](TASK-11-ai-policy-adapter.md) | AI Policy Adapter (Provider-Agnostic) | EPIC-03 | Medium | High | Completed |
| [TASK-12](TASK-12-policy-experiment-runner.md) | Experiment Runner & Decision Trace Metrics | EPIC-03 | **High** | Medium | Not Started |

## Up Next (unblocked, Not Started)

- **[TASK-12](TASK-12-policy-experiment-runner.md)** — Experiment Runner & Decision Trace Metrics (epic EPIC-03, priority High)

## Dependency Graph

```mermaid
flowchart TD
    TASK-01["TASK-01: Dynamic Capability-Based Readiness"]:::done
    TASK-02["TASK-02: Role Endpoint Registration"]:::done
    TASK-03["TASK-03: Pluggable Settlement Strategy Chain"]:::done
    TASK-04["TASK-04: MessageTypes Domain Grouping"]:::done
    TASK-05["TASK-05: World Configuration-Driven Composition"]:::done
    TASK-06["TASK-06: Upgrade Target Framework to .NET 8"]:::done
    TASK-07["TASK-07: Prosumer Capability Configuration in appsettings"]:::done
    TASK-08["TASK-08: Secrets & Environment Variable Hardening"]:::done
    TASK-09["TASK-09: Policy Interface + Deterministic Baseline Extraction"]:::done
    TASK-10["TASK-10: Policy Guardrails & Deterministic Fallback"]:::done
    TASK-11["TASK-11: AI Policy Adapter (Provider-Agnostic)"]:::done
    TASK-12["TASK-12: Experiment Runner & Decision Trace Metrics"]:::pending
    TASK-01 --> TASK-02
    TASK-04 --> TASK-02
    TASK-01 --> TASK-03
    TASK-02 --> TASK-03
    TASK-01 --> TASK-05
    TASK-07 --> TASK-05
    TASK-01 --> TASK-07
    TASK-03 --> TASK-09
    TASK-09 --> TASK-10
    TASK-09 --> TASK-11
    TASK-10 --> TASK-11
    TASK-09 --> TASK-12
    TASK-10 --> TASK-12
    classDef done fill:#1a7f37,color:#fff,stroke:#116329;
    classDef active fill:#9a6700,color:#fff,stroke:#7d5700;
    classDef pending fill:#57606a,color:#fff,stroke:#32383f;
    classDef placeholder fill:#8250df,color:#fff,stroke:#6639ba;
```

<!-- GENERATED:END -->

---

## Suggested Epic Sequencing

```
Phase 1 — Foundation
  EPIC-01  Configuration & Secrets
  EPIC-02  Modular Prosumer Architecture
  EPIC-03 Agentic Policy Scaffolding    (bridge before market features)
  EPIC-12  Observability & Metrics         (can start in parallel with EPIC-02)

Phase 2 — Core Features
  EPIC-04  Auction Engine                  (unblocked by EPIC-03 TASK-11)
  EPIC-08  Backend API Layer
  EPIC-05  Virtual Power Plant             (unblocked by EPIC-04)

Phase 3 — Smart Features
  EPIC-09  Web Dashboard                   (unblocked by EPIC-08)
  EPIC-10  Forecasting & Scheduling
  EPIC-11  Demand Response

Phase 4 — Research Extensions
  EPIC-07  Real Energy Market Integration
  EPIC-06  Grid Modeling & Network Constraints
  EPIC-13  Dynamic World Composition
```

---

## Background

See the full design review in [docs/README.md](../docs/README.md).

Key preserved state in the current codebase:
- `ProsumerAgent.HandleStartAuctioning()` — auction branch kept as TODO comments
- `ProsumerAgent._auctionEnergyPriceVariationFromGrid` — kept for future bid logic
- `ProsumerAgent._isAuctioning` — kept for future auction state tracking
- `DutchAuctioneerAgent` — instantiated in `Program.cs` but commented out of the world

TASK-03 (pluggable settlement strategy) is the natural re-entry point for restoring
the Dutch auction integration.
