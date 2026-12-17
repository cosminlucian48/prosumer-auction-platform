# CLAUDE.md

Dissertation project: a multi-agent prosumer energy-trading / auction simulation built on the
**ActressMAS** .NET multi-agent framework (Florin Leon). Single project, no test project yet.

## Build & run

- Solution: `ProsumerAuctionPlatform.sln` → `ProsumerAuctionPlatform.csproj` + `lib/ActressMas/ActressMas.csproj`,
  both `net10.0` (decision D2). `global.json` accepts any 10.0.x SDK.
- Toolchain via **mise** (`mise.toml`: .NET 10 SDK, fnox, age). mise is not activated in the user's shell, so run
  commands as `mise run <task>` (`build`, `run`, `up`, `down`, `secrets-check`) or `mise x -- dotnet ...`.
  A bare `dotnet` may resolve to a different SDK. Docker: `mise run up` (app in `dotnet watch` + Seq at
  http://localhost:5341 + SQLite volume).
- Config precedence: `appsettings.json` → `appsettings.{DOTNET_ENVIRONMENT}.json` → env vars. Local values and secrets
  are env vars supplied by **fnox** from `fnox.toml` (`fnox exec`, used by the mise tasks): plain values in clear
  text, secrets (none yet; API keys later) age-encrypted. Never hard-code or print secrets; add them with
  `fnox set NAME` (the user types the value) and verify with `fnox check`. Container-network values (Seq URL,
  DB path) are fixed in `docker-compose.yml`.

## Layout

- **How the simulation works: `docs/simulation/README.md`** (agents, per-tick protocol, rules, data, config).
- `Program.cs` loads `SimulationSettings`, sets up logging, builds the `World` and runs it to the end.
- `World.cs` — the `EnvironmentMas` subclass (sequential, insertion order, `ticks + 10` turns); adds the grid,
  the tick agent and each prosumer with its load/generator/battery agents; logs the summaries at the end.
- `Agents/` — `Prosumer/` (agent + `Components/` load, generator, battery), `Grid/GridAgent.cs`, `Support/TickAgent.cs`.
- `Constants/` — `AgentNames` (name builders), `MessageTypes` (message action strings, grouped by domain).
- `Services/SimulationSettings.cs` — all configuration and its validation.
- `lib/ActressMas/` — the ActressMAS 3.1 framework, vendored as **unmodified source** and built as its own project
  (decision D1). Read its `README.md` before changing anything there; prefer subclassing over editing.
- `Utils/MasLog.cs` — structured Serilog helpers for message sent/received/events. Use them in agents.
- **Where the project is going: `docs/thesis-direction.md`** (master's dissertation: a multi-agent VPP of household
  prosumers; research questions, design, build order). Read it before planning features.
- `docs/` — `simulation/` (current design), `research/` (EOM, datasets), **`actressmas/` (framework reference)**.
- `actress-mas-docs/` — git-ignored local mirror of https://github.com/florinleon/ActressMas (framework source
  v2.1/3.0/3.1, examples, lecture notes, manuals) plus the paper. Read-only reference; missing on a fresh clone.
  The app project excludes it (and `lib/`) from its default globs, and `.dockerignore` keeps it out of images.
- `docs/archive/`, `tasks/archive/` — pre-simplification docs and the old task board, kept for review only.
  They describe removed or unbuilt features; don't treat them as the current design.

## ActressMAS — non-negotiables

Load the **`actressmas` skill** before writing or changing any agent, environment, or message protocol.
The short version:

- Only the **v3.x API** exists: `Agent`, `EnvironmentMas`, `Message`. Never use v2.x types
  (`ConcurrentAgent`, `TurnBasedAgent`, `TurnBasedEnvironment`) or `RunnableMas`.
- Simulation time is **turns**. No timers, `Task.Delay` loops, or `Thread.Sleep` inside agents.
- `Environment` is `null` in agent constructors — messaging and `Memory` access belong in `Setup()`.
- Agents communicate only by messages addressed by name (`AgentNames.*`); message actions come
  from `MessageTypes.*`. Format/parse numbers with `CultureInfo.InvariantCulture`.
- Don't block inside `Act`/`ActDefault` (DB/HTTP/LLM) without flagging the turn-barrier cost.
- The framework catches no exceptions: one throwing agent ends the whole run. Agents catch and log their own errors.
- Parallel mode is not thread-safe for shared state (`Environment.Memory`, statics, services) and
  is never reproducible; experiments must be runnable with `parallel: false` and a seeded `Random`.

Some of these rules depend on pending decisions tracked in `docs/actressmas/open-decisions.md`
(library version, .NET target, distribution, turn-driven time, message format). Check it before
changing any of those areas; when a decision is recorded there, update this file and the skill to match.

## Conventions

- Match the surrounding code: `internal` agent classes, `_camelCase` fields, logging via `MasLog`.
- New agent → name builder in `AgentNames`, message constants in `MessageTypes`, registration in `World`,
  and its rows in `docs/simulation/README.md` (agents table, tick sequence, messages).
