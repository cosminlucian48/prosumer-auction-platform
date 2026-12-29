# Architecture decision records

Lasting decisions and why they were made. New ADRs start as `Proposed`; only the project owner sets
`Accepted`. Use [ADR-000-template.md](ADR-000-template.md). Open decisions that aren't made yet are
in the [backlog](../backlog.md#open-decisions).

| Number | Title | Status | Date |
|---|---|---|---|
| [ADR-001](ADR-001-vendor-actressmas-source.md) | Vendor the ActressMAS 3.1 source instead of a DLL | Accepted | 2026-12-11 |
| [ADR-002](ADR-002-target-dotnet-10.md) | Target .NET 10 | Accepted | 2026-12-11 |
| [ADR-003](ADR-003-mise-and-fnox.md) | mise for tools and tasks; fnox with age for settings and secrets | Accepted | 2026-12-11 |
| [ADR-004](ADR-004-settings-homes.md) | appsettings.json holds the model, fnox the environment, Compose the container values | Accepted | 2026-12-11 |
| [ADR-005](ADR-005-simplified-core.md) | A simplified, turn-based core with separate component agents | Accepted | 2026-12-11 |
| [ADR-006](ADR-006-gecad-dataset-and-database.md) | GECAD v1.5 as the dataset, SQLite built from the unchanged source | Accepted | 2026-12-17 |
| [ADR-007](ADR-007-thesis-direction-vpp.md) | Thesis direction: a multi-agent VPP of households | Superseded by [ADR-010](ADR-010-direction-agents-sharing-a-cable.md) | 2026-12-17 |
| [ADR-008](ADR-008-mlflow-for-results.md) | Record every run in a run folder and in MLflow | Accepted | 2026-12-17 |
| [ADR-009](ADR-009-money-flows-and-valuation.md) | The VPP is the households' energy supplier, and leftover battery energy has a price | Proposed | 2026-12-17 |
| [ADR-010](ADR-010-direction-agents-sharing-a-cable.md) | Thesis direction: agents that share one cable | Accepted | 2026-12-29 |
