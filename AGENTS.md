# AGENTS.md

This is a solo project: I approve all decisions, and skip the request template.

- Propose ideas and improvements at any time, also unasked; note the good ones under
  [Ideas and extensions](docs/backlog.md#ideas-and-extensions).
- I decide what gets built and how. Don't drop or shrink a topic because of deadlines or feasibility:
  state the trade-offs and leave the choice to me.

Master's dissertation: a multi-agent simulation of households (load, PV, battery) on the
**ActressMAS** .NET framework, comparing how self-interested agents share one cable
([docs/thesis-direction.md](docs/thesis-direction.md)).
Docs start at [docs/index.md](docs/index.md); terms are in [CONTEXT.md](CONTEXT.md).

## Commands

mise is not activated in the owner's shell: always use `mise run <task>` or `mise x -- <command>`
(a bare `dotnet` may be a different SDK).

| Command | Does |
|---|---|
| `mise run build` | Build the solution (expect 0 warnings) |
| `mise run test` | Run the tests: whole simulated days, checked against known totals |
| `mise run run` | Run the simulation on the host with fnox values; ends with `Energy balance OK …` |
| `mise run mlflow` | Start MLflow at http://localhost:5050 |
| `mise run experiment` | Run the simulation and log its run folder to MLflow; `mise run log-run` logs one later |
| `mise run optimum` | Compute the central optimum of the newest baseline run and log it to MLflow |
| `mise run reference` | Independent reference model; its totals must equal `mise run run` |
| `mise run data` | Rebuild `data/gecad-community.db` from the files in `data/source/` |
| `mise run up` / `mise run down` | Docker stack (app + Seq at http://localhost:5341 + MLflow) |
| `mise run secrets-check` | Check fnox values and secrets resolve |
| `mise run docs` | Serve the docs as a local site at http://localhost:8000 |
| `mise run docs-check` | Check doc links, the ADR overview, the docs index, the site navigation and list formatting |

Checks are the build, the tests, the energy balance, the reference model and docs-check.

## Layout

- `Program.cs`, `World.cs`: entry point and the ActressMAS environment.
- `Agents/`: `Prosumer/` (household agent + `Components/` load, generator, battery, car), `Grid/`, `Support/TickAgent.cs`.
- `Constants/` (`AgentNames`, `MessageTypes`), `Services/` (`SimulationSettings`, `Community`,
  `MarketDay`, `RunRecorder`, `RunFolder`),
  `DatabaseConnections/`, `Utils/` (`Utils`, `MasLog`).
- `lib/ActressMas/`: vendored framework source; read [its AGENTS.md](lib/ActressMas/AGENTS.md) first.
- `data/`: unchanged source dataset, `build_database.py`, the SQLite database. `tools/`: reference
  model, docs check, docs site, MLflow logging, central optimum. `tests/`: test project. `runs/`: results, git-ignored.
- `docs/`: architecture, features, ADRs, backlog, research, ActressMAS reference. `docs/archive/` is
  history, not the current design.
- `actress-mas-docs/`: git-ignored local mirror of upstream ActressMAS material; may be missing.

## Code conventions

- Match the surrounding code: `internal` agent classes, `_camelCase` fields, logging via `MasLog`.
- Comment code as you write or change it: what a class is for, why a rule or number is the way it is,
  units and assumptions. Don't repeat what the code already says, and update comments with the code.
- Agent names only from `AgentNames`, message actions only from `MessageTypes`; numbers via
  `Utils.Num` / `Utils.TryParseTickValues` (invariant culture).
- New agent: name builder, message constants, registration in `World`, and its rows in
  [docs/architecture.md](docs/architecture.md).

## ActressMAS rules

Load the **`actressmas` skill** before changing any agent, environment or message protocol.

- Only the v3.x API (`Agent`, `EnvironmentMas`, `Message`); never v2.x types or `RunnableMas`.
- Time is turns: no timers, `Task.Delay` or `Thread.Sleep` in agents.
- `Environment` is null in constructors; messaging and `Memory` belong in `Setup()`.
- The framework catches no exceptions: agents catch and log their own.
- Runs stay sequential and repeatable; flag any blocking I/O inside `Act`.
- Don't edit `lib/ActressMas/` as a side effect ([ADR-001](docs/adr/ADR-001-vendor-actressmas-source.md)).

## Data, configuration and secrets

- Never edit `data/source/`; change `data/build_database.py` and run `mise run data`.
- `appsettings.json` = the simulated model; `fnox.toml` = environment and secrets; Compose =
  container values ([ADR-004](docs/adr/ADR-004-settings-homes.md)).
- Never hard-code, print or document secrets. The owner types them with `fnox set NAME`.

## Documentation rules

- Update docs in the same change as the code whenever behaviour, commands, interfaces, the data
  model or assumptions change.
- Describe the present. Correct outdated text instead of adding "update" notes; history belongs in
  git and ADRs.
- Explain why; the code already shows what.
- Label anything temporary, with what replaces it. Give each open question an owner.
- Add every new page to [docs/index.md](docs/index.md) and to `nav` in `zensical.toml`.
- Put a blank line before a list and nest lists by 4 spaces, or the local site shows running text.
- Keep task and step statuses in [docs/backlog.md](docs/backlog.md) current as work starts and ends.
- Never put secrets, credentials or personal data in docs.
- Use the terms in [CONTEXT.md](CONTEXT.md); add a term as soon as it's agreed; ask about the
  flagged ambiguities.

**One home per fact** (link instead of copying):

| Information | Home |
|---|---|
| What changed | Commit message |
| How something works now | `docs/` (architecture, features) |
| How to install and run it | `README.md` |
| Why a lasting decision was made | ADR in `docs/adr/` |
| What a term means | `CONTEXT.md` |
| How to work in this repo | `AGENTS.md` |
| What is planned or still open | `docs/backlog.md` |

## Decisions (ADRs)

Write an ADR when a choice crosses module boundaries, has a non-obvious trade-off, or would
surprise a newcomer. Small choices go in the feature page's decisions table.

1. Stop before implementing; give the options and a recommendation.
2. Wait for the owner's decision.
3. Write `docs/adr/ADR-NNN-slug.md` (from `ADR-000-template.md`) with status `Proposed`, and add it
   to `docs/adr/overview.md` and `docs/index.md` in the same change.
4. Only the owner sets `Accepted`.
5. Never change the substance of an accepted ADR: write a new one that supersedes it, link both
   ways, and update the old one's status.
6. When related work is finished, remind the owner of ADRs still `Proposed`.

## Commits

- Conventional Commits: `<type>(<scope>): <description>`, types `feat`, `fix`, `refactor`, `docs`,
  `test`, `chore`, `ci`; mark breaking changes with `!`.
- No `Co-Authored-By` or other attribution lines in commit messages.
- Commit or push only when the owner asks.

## Definition of done

- `mise run build` has 0 warnings; `mise run test` passes; `mise run run` ends with `Energy balance OK`; for changes that
  must keep the baseline, `mise run reference` matches.
- Affected docs, the glossary and `docs/index.md` are updated; `mise run docs-check` passes.
- Any significant decision has an ADR and an overview row.
- Open risks and deferred work are in `docs/backlog.md`.
