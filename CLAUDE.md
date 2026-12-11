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
  text, secrets such as `AiPolicy__ApiKey` age-encrypted. Never hard-code or print secrets; add them with
  `fnox set NAME` (the user types the value) and verify with `fnox check`. Container-network values (Seq URL,
  DB path) are fixed in `docker-compose.yml`.

## Layout

- `Program.cs` builds config, logging, policy service, then the `World` and calls `world.Start()` (blocking).
- `World.cs` — the `EnvironmentMas` subclass; `AddProsumer` also adds the prosumer's load/generator/battery component agents.
- `Agents/` — `Prosumer/` (agent + `Components/`, `Policy/`, `Settlement/` channels), `EnergyMarket/`,
  `Auctions/DutchAuctioneer/`, `Support/TickAgent.cs`.
- `Constants/` — `AgentNames` (name builders), `AgentRoles`, `MessageTypes` (message action strings, grouped by domain).
- `lib/ActressMas/` — the ActressMAS 3.1 framework, vendored as **unmodified source** and built as its own project
  (decision D1). Read its `README.md` before changing anything there; prefer subclassing over editing.
- `Utils/MasLog.cs` — structured Serilog helpers for message sent/received/events. Use them in agents.
- `docs/` — design docs per layer; **`docs/actressmas/` is the framework reference.**
- `actress-mas-docs/` — git-ignored local mirror of https://github.com/florinleon/ActressMas (framework source
  v2.1/3.0/3.1, examples, lecture notes, manuals) plus the paper. Read-only reference; missing on a fresh clone.
  The app project excludes it (and `lib/`) from its default globs, and `.dockerignore` keeps it out of images.
- `tasks/` — EPIC/TASK tracking; use the `task-workflow` skill for anything touching it.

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
- New agent → name builder in `AgentNames`, message constants in `MessageTypes`, registration in `World`/`Program`,
  and a doc page under `docs/01-simulation-layer/agents/`.
