# ActressMAS — Framework Reference for this Project

A review of everything in `actress-mas-docs/`: framework source for v2.1, v3.0 and v3.1,
35 example projects in v3.1 (32 in v3.0), the Python "PyLite" port, the lecture notes in `Docs/*.pdf`, the
API manual, and the reference paper (Leon, *ActressMAS, a .NET Multi-Agent Framework
Inspired by the Actor Model*, Mathematics 2022, 10(3):382, doi:10.3390/math10030382).

**Version reviewed:** ActressMAS **3.1** (the latest; `Info.Version = "ActressMas Version 3.1"`,
source copyright 2018–2026). Older versions are covered only where they explain a
behaviour or a difference.

**Source and verification.** `actress-mas-docs/` is a local, git-ignored mirror of
<https://github.com/florinleon/ActressMas>, plus the paper and a copy of the manual. On
2026-12-11 it was compared file by file with upstream `HEAD` (last upstream commit
2026-02-20) and was identical, apart from line endings in three `.sln` files. The same day,
the claims in this folder were re-checked against the v3.1 source and the paper, and by a smoke
test that ran the v3.1 DLL on .NET 10. A fresh clone of this repo has no `actress-mas-docs/`:
download it from that URL.

| Document | What it covers |
|---|---|
| [01-execution-model.md](01-execution-model.md) | How turns, `Setup`/`Act`/`ActDefault`/`See`, message delivery, and parallel vs. sequential execution actually work (from the source, not only the docs) |
| [02-api-reference.md](02-api-reference.md) | Every public type and member in v3.1, with the behaviour you only see in the source |
| [03-patterns-and-examples.md](03-patterns-and-examples.md) | Catalogue of the official examples and the reusable patterns in them (auctions, Contract Net, Yellow Pages, mechanism design, BDI, observables, mobility…), mapped to this project |
| [04-pitfalls.md](04-pitfalls.md) | Gotchas and traps, including ones already present in this codebase |
| [05-platform-and-versions.md](05-platform-and-versions.md) | Version history, target frameworks, .NET/C# recommendations, licensing, how to consume the library |
| [../backlog.md](../backlog.md#open-decisions) | **Open decisions** D3–D6 (distribution, turns per tick and seeding, message format, licence). Decided ones are ADRs: [ADR-001](../adr/ADR-001-vendor-actressmas-source.md) (library), [ADR-002](../adr/ADR-002-target-dotnet-10.md) (.NET 10) |

---

## The framework in one page

ActressMAS is a **small** (≈1,000 lines of core code) .NET multi-agent framework by Florin Leon
(Gheorghe Asachi Technical University of Iași). It started as a C# port of F#'s
`MailboxProcessor` (the "Actress" library) and grew agent features on top. It is designed
for **teaching and research simulations**. Its main goal is simplicity, not throughput or
industrial features.

What you get:

1. **`Agent`**: a base class you subclass. You override `Setup()` (runs once, on the agent's
   first turn), `Act(Message)` (runs once per queued message), `ActDefault()` (runs when the
   agent has no messages this turn, which is how agents act proactively), and optionally
   `See(...)`/`PerceptionFilter(...)` for observables.
2. **`EnvironmentMas`**: hosts the agents, runs them in **turns**, routes messages, and
   exposes a shared `Memory` dictionary. You subclass it to hook `TurnFinished(turn)` and
   `SimulationFinished()`.
3. **`Message`**: sender, receiver, a string `Content` **or** an object `ContentObj`, and an
   optional `ConversationId`. Loosely inspired by FIPA-ACL but nothing is enforced.
   Helpers `Parse`/`Parse1P` split `"action p1 p2 …"` strings.
4. **Execution modes**: `parallel: true` (default) runs all agents of a turn with
   `Parallel.Invoke`. `parallel: false` runs them one by one, in `randomOrder` (default) or
   insertion order. A seeded `Random` can be passed in for repeatable ordering.
5. **Observables**: agents publish `Dictionary<string,string>` properties. Other agents
   declare a `PerceptionFilter` predicate and get matching snapshots in `See()` before acting.
   Opt-in per agent via `UsingObservables = true`.
6. **Distribution and mobility**: a TCP `Server` plus one `Container` per process or
   machine. Agents can `Move(container)` (weak mobility: state goes through
   `SaveState`/`LoadState` and `Setup()` runs again on arrival) and send remote
   messages to `"agent@container"`.

What you **don't** get, so you build it yourself (examples show how): directory
facilitator / yellow pages, FIPA performatives and protocols, roles and organisations,
BDI engine or planner, timeouts and deadlines, async/await agents, persistence,
supervision/restart, back-pressure, logging, metrics, determinism in parallel mode.

## Key points to remember

- **Time is turns, not wall-clock.** A turn = every agent gets one activation. There is no
  timer API. Deadlines are expressed by counting turns in `ActDefault` (the auction examples
  use `_turnsToWait = 2`). `delayAfterTurn` only slows the loop down for visualisation.
- **`Act` is per message; `ActDefault` is "I got nothing this turn".** An agent with queued
  messages never runs `ActDefault` that turn. Pure-reactive agents only override `Act`.
- **Message latency is 0 *or* 1 turn** depending on execution order. In sequential mode, if the
  receiver runs later in the same turn than the sender, it processes the message
  **in the same turn**. In parallel mode it is a race. Protocols must not assume a fixed latency.
  Either count replies or put coordinators last with `randomOrder:false, parallel:false`.
- **Parallel mode is not deterministic and not fully thread-safe.** Each agent's own code
  runs sequentially, but `Environment.Memory`, `Observables`, static fields and any shared
  services (DB, HTTP clients, LLM clients) are accessed concurrently with no locking.
  For reproducible thesis experiments use `parallel: false` with a seeded `Random`.
- **A turn in parallel mode is not bounded.** `InternalAct` drains the queue while it is
  non-empty, so two agents replying to each other can keep going inside a single turn.
- **An agent can message itself within a turn.** A message an agent sends to itself (or to an
  agent still draining its queue) is handled in the same turn. An agent that answers every
  message with a message to itself never finishes its turn.
- **The framework catches no exceptions.** An exception from `Setup`/`Act`/`ActDefault` ends
  `Start()`. Sequential mode rethrows it at once; parallel mode throws an `AggregateException`
  after the turn's other agents finish. Agents must catch their own errors if one failure
  should not stop the run.
- **Everything is addressed by name** (`string`). Names must be unique. Messages to
  unknown or removed agents are **silently dropped**. `FilteredAgents(x)` is a *substring*
  match (`"prosumer1"` also matches `"prosumer10"` and `"batteryprosumer1"`).
- **`ContentObj` is passed by reference.** No copy or serialisation happens locally, so
  sender and receiver share the same instance. Use immutable `record`s.
- **The turn loop is a barrier.** In parallel mode every agent must finish before the next
  turn starts, so one slow agent (for example a blocking LLM call) stalls the whole world.
- **Remote/mobile features rely on `BinaryFormatter`**. That is disabled by default on .NET 8
  and **removed in .NET 9+**. Local (single-process) simulation is unaffected.

## Findings specific to this repository

These come from reading the framework source against the current code. See
[04-pitfalls.md](04-pitfalls.md#project-specific-findings) for details and fixes.

1. **(Resolved 2026-12-11: the app now builds the v3.1 source in `lib/ActressMas/`.)**
   **The DLL in the repo root was v3.0, not v3.1.** It still contained `RunnableMas`, and its
   version string is "ActressMas Version 3.0". v3.1 fixes an agent-removal race in the
   observables code, makes `RandomAgent()` honour the seeded `Random`, and makes
   `Remove(agent)` accept `null` (removing the same agent twice is a no-op in sequential
   mode but still throws in parallel mode). Swap to
   `actress-mas-docs/ActressMas-master/ActressMAS v3.1/ActressMas Dll/ActressMas.dll`.
2. **(Resolved 2026-12-11: `TickAgent` now ticks once per turn from `ActDefault`, and the world runs
   sequentially with a turn horizon.)**
   **`TickAgent` produced ticks from a `Task.Run` wall-clock loop** and called `Broadcast`
   from a thread-pool thread, outside the turn loop. This makes simulated time
   independent of turns, makes runs non-reproducible, and would break if the world were
   switched to `parallel: false` (plain `Dictionary` enumerated from two threads).
3. **Blocking I/O inside `Act`** (`.GetAwaiter().GetResult()` in the load/generator agents and the
   grid) holds the turn barrier. The LLM call was removed on 2026-12-11; the SQLite reads remain.
4. (Doc now archived.) `docs/archive/01-simulation-layer/environment/world.md` says "Framework ensures thread
   safety" for parallel execution. That is only true for a single agent's own fields.

## Recommended stack (summary; details in [05](05-platform-and-versions.md))

| Item | Recommendation |
|---|---|
| ActressMAS | **3.1** (latest), vendored as source in `lib/ActressMas/` ([ADR-001](../adr/ADR-001-vendor-actressmas-source.md)) |
| Target framework | **.NET 10 (LTS, supported to Nov 2028)**, adopted 2026-12-11 ([ADR-002](../adr/ADR-002-target-dotnet-10.md)) |
| C# | 14 (the .NET 10 default). The framework itself is written in C# 7.3 style and needs nothing newer |
| Execution mode for experiments | `parallel: false`, `randomOrder: true`, seeded `Random`, and a seeded RNG per agent |
| Execution mode for demos and scale | `parallel: true`, only after agents are free of shared mutable state |
| Distribution/mobility | Avoid unless the thesis needs it. If it does, vendor the source and replace `BinaryFormatter` with `System.Text.Json` |
