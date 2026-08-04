# Task Board

All planned improvements for the Prosumer Auction Platform simulation.

---

## Epics

| ID | Title | Status |
|----|-------|--------|
| [EPIC-01](EPIC-01-project-configuration-secrets.md) | Project Configuration & Secrets Management | Completed |
| [EPIC-02](EPIC-02-modular-prosumer-architecture.md) | Modular Prosumer Architecture | Completed |
| [EPIC-03](EPIC-03-agentic-policy-scaffolding.md) | Agentic Policy Scaffolding (Deterministic vs AI) | Planned |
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

---

## Tasks

| ID | Title | Epic | Priority | Complexity | Status |
|----|-------|------|----------|------------|--------|
| [TASK-08](TASK-08-secrets-configuration-management.md) | Secrets & Environment Variable Hardening | EPIC-01 | **High** | Medium | Completed |
| [TASK-01](TASK-01-dynamic-capability-readiness.md) | Dynamic Capability-Based Readiness | EPIC-02 | **High** | Medium | Completed |
| [TASK-02](TASK-02-role-endpoint-registration.md) | Role Endpoint Registration | EPIC-02 | **High** | High | Completed |
| [TASK-04](TASK-04-messagetypes-domain-grouping.md) | MessageTypes Domain Grouping | EPIC-02 | Medium | Low | Completed |
| [TASK-06](TASK-06-dotnet-framework-upgrade.md) | Upgrade Target Framework to .NET 8 | EPIC-01 | Medium | Low | Completed |
| [TASK-03](TASK-03-pluggable-settlement-strategy.md) | Pluggable Settlement Strategy Chain | EPIC-02 | Medium | High | Completed |
| [TASK-07](TASK-07-prosumer-capability-configuration.md) | Prosumer Capability Configuration | EPIC-01 | Medium | Medium | Completed |
| [TASK-05](TASK-05-world-configuration-driven-composition.md) | World Configuration-Driven Composition | EPIC-02 | Low | Low | Completed |
| [TASK-09](TASK-09-policy-interface-and-baseline.md) | Policy Interface + Deterministic Baseline Extraction | EPIC-03 | High | Medium | Completed |
| [TASK-10](TASK-10-policy-guardrails-fallback.md) | Policy Guardrails & Deterministic Fallback | EPIC-03 | High | Medium | Not Started |
| [TASK-11](TASK-11-ai-policy-adapter.md) | AI Policy Adapter (Provider-Agnostic) | EPIC-03 | Medium | High | Not Started |
| [TASK-12](TASK-12-policy-experiment-runner.md) | Experiment Runner & Decision Trace Metrics | EPIC-03 | High | Medium | Not Started |

---

## Recommended Implementation Order

The tasks have dependencies — this order avoids rework:

```
✅ COMPLETED (Foundation Phase)
  TASK-06  Upgrade to .NET 8                    (standalone, no deps)
  TASK-08  Secrets & env var hardening          (standalone, no deps)
  TASK-01  Dynamic capability readiness         (EPIC-02 foundation)
  TASK-07  Prosumer capability configuration    (EPIC-01 config layer)
  TASK-05  World configuration-driven compose   (depends on TASK-01 + TASK-07)

⏭️  NEXT (Complete EPIC-02 – Modular Prosumer Architecture)
  TASK-04  MessageTypes domain grouping         (standalone, low risk — do first)
  TASK-02  Role endpoint registration           (depends on TASK-01 + TASK-04)
  TASK-03  Pluggable settlement strategy        (depends on TASK-01 + TASK-02 — largest refactor)

📋 FUTURE (EPIC-03 – Agentic Policy Scaffolding)
  TASK-09  Policy interface + deterministic baseline (depends on TASK-03)
  TASK-10  Policy guardrails + deterministic fallback (depends on TASK-09)
  TASK-11  AI policy adapter (provider-agnostic)      (depends on TASK-09 + TASK-10)
  TASK-12  Experiment runner + decision traces        (depends on TASK-09 + TASK-10)
```

---

## Dependency Graph

```
✅ FOUNDATION PHASE (Completed)

TASK-06 ──(standalone)
  ↓
TASK-08 ──(standalone)
  ↓
TASK-01 ──────────────────┐
  ├─→ TASK-07 ───┐        │
  │               ├─→ TASK-05 (EPIC-02 foundation complete)
  ├─→ TASK-04 ───┐
  │               ├─→ TASK-02 (next EPIC-02 work)
  │               │
  └─────────────┬─┘
                └─→ TASK-03 (final EPIC-02 refactor, largest)
                    ↓
                TASK-09 ─→ TASK-10 ─→ TASK-11
                                  ↘────→ TASK-12
                                       (EPIC-03 starts here)
```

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
