# Documentation

Start here. How to install and run the project: [README](../README.md). Rules for working in the
repo: [AGENTS.md](../AGENTS.md). Terms: [glossary](../CONTEXT.md).

## The project

| Page | Content |
|---|---|
| [thesis-direction.md](thesis-direction.md) | Where the project is going: agents that share one cable; approaches, research questions, design, experiments, dashboard |
| [backlog.md](backlog.md) | Roadmap and tasks with their status, open decisions, ideas, known limitations |

## How it works now

| Page | Content |
|---|---|
| [architecture.md](architecture.md) | Components, agents, data flow per tick, messages, runtime and tooling |
| [features/simulation-run.md](features/simulation-run.md) | Ticks, horizon, running, output, baseline check |
| [features/results.md](features/results.md) | Run folders, metrics, comparing runs in MLflow |
| [features/central-optimum.md](features/central-optimum.md) | The ideal result every approach is measured against, per price day and cable limit |
| [features/energy-settlement.md](features/energy-settlement.md) | Readings, battery rules, import/export, billing, energy balance check |
| [features/community.md](features/community.md) | Which households take part: dataset or manual, batteries |
| [features/simulation-data.md](features/simulation-data.md) | The dataset, the database build, the data model |
| [features/configuration.md](features/configuration.md) | Where settings live, keys, secrets |

## Decisions

| Page | Content |
|---|---|
| [adr/overview.md](adr/overview.md) | All architecture decision records |
| [adr/ADR-000-template.md](adr/ADR-000-template.md) | Template for new ADRs |
| [ADR-001](adr/ADR-001-vendor-actressmas-source.md) | Vendor the ActressMAS 3.1 source |
| [ADR-002](adr/ADR-002-target-dotnet-10.md) | Target .NET 10 |
| [ADR-003](adr/ADR-003-mise-and-fnox.md) | mise for tools and tasks; fnox with age for settings and secrets |
| [ADR-004](adr/ADR-004-settings-homes.md) | appsettings.json = model, fnox = environment, Compose = container values |
| [ADR-005](adr/ADR-005-simplified-core.md) | Simplified, turn-based core with separate component agents |
| [ADR-006](adr/ADR-006-gecad-dataset-and-database.md) | GECAD v1.5 dataset, SQLite built from the unchanged source |
| [ADR-007](adr/ADR-007-thesis-direction-vpp.md) | Thesis direction: a multi-agent VPP of households (superseded by ADR-010) |
| [ADR-008](adr/ADR-008-mlflow-for-results.md) | Record every run in a run folder and in MLflow |
| [ADR-009](adr/ADR-009-money-flows-and-valuation.md) | Every home pays the market price, and overloading the cable costs extra |
| [ADR-010](adr/ADR-010-direction-agents-sharing-a-cable.md) | Thesis direction: agents that share one cable |

## Background research

| Page | Content |
|---|---|
| [research/README.md](research/README.md) | Index of research notes |
| [research/energy-agents-and-eom.md](research/energy-agents-and-eom.md) | Energy Agents and the Energy Option Model: background on describing what devices can do |
| [research/related-work.md](research/related-work.md) | Similar papers and open-source projects, and what we can use from them |
| [research/datasets.md](research/datasets.md) | Dataset provenance, problems found, candidate datasets |

## ActressMAS framework reference

| Page | Content |
|---|---|
| [actressmas/README.md](actressmas/README.md) | Overview and key points |
| [actressmas/01-execution-model.md](actressmas/01-execution-model.md) | Turns, message delivery, parallel vs sequential, observables |
| [actressmas/02-api-reference.md](actressmas/02-api-reference.md) | The public API and edge cases |
| [actressmas/03-patterns-and-examples.md](actressmas/03-patterns-and-examples.md) | Official examples and reusable patterns |
| [actressmas/04-pitfalls.md](actressmas/04-pitfalls.md) | Traps, and findings in this codebase |
| [actressmas/05-platform-and-versions.md](actressmas/05-platform-and-versions.md) | Versions, .NET, licence |

## Archive

| Page | Content |
|---|---|
| [archive/README.md](archive/README.md) | Pre-simplification docs, the old task board and the September 2026 proposal; kept for review, not maintained |

## Elsewhere in the repo

- [`data/source/gecad-energy-community-v1.5/README.md`](../data/source/gecad-energy-community-v1.5/README.md): dataset citation and licence.
- [`lib/ActressMas/README.md`](../lib/ActressMas/README.md): vendored framework provenance and changes from upstream.
