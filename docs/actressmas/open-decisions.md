# Open Decisions — ActressMAS & Platform

Decisions raised by the ActressMAS framework review (2026-09-23; facts re-verified 2026-12-11). Background for each is in the
other files of this folder. Update the **Status** line when a decision is made (and record the
choice + date), then do the follow-ups listed under "When decided".

> **Keep the Claude helpers in sync.** `CLAUDE.md` (repo root) and the `actressmas` skill
> (`.claude/skills/actressmas/SKILL.md`) were written while these decisions were open — they
> describe the *current* state (v3.0 DLL, .NET 8, string messages, wall-clock `TickAgent`) and in
> places explicitly say "open decision, don't change unilaterally". After deciding anything below,
> update those two files (and the relevant `docs/actressmas/*.md`) so Claude follows the new rule
> instead of the old one. Each decision lists what to touch.

| # | Decision | Recommendation | Status |
|---|---|---|---|
| D1 | How to consume ActressMAS (v3.0 DLL → v3.1 DLL or vendored source) | Vendor v3.1 source | ✅ B — vendored 3.1 source (2026-12-11) |
| D2 | .NET target (stay on .NET 8 or move to .NET 10) | .NET 10 LTS (.NET 8 out of support since 10 Nov 2026) | ✅ A — .NET 10 (2026-12-11) |
| D3 | Need for distribution / mobile agents (Server, Container, `Move`) | Not needed → ignore | ⬜ Open |
| D4 | Reproducibility: turn-driven time + deterministic experiment mode | Yes | ⬜ Open |
| D5 | Message format: string protocol vs typed `record` payloads | Typed records for new protocols | ⬜ Open |
| D6 | (Minor) Licence clarification (Apache 2.0 file vs GPL headers) | Ask the author / note in thesis | ⬜ Open |

---

## D1 — ActressMAS library: DLL swap or vendored source

**Context.** The root `ActressMas.dll` is **v3.0** (still contains `RunnableMas`). v3.1 fixes an
observables removal race, makes `RandomAgent()` use the seeded `Random`, and makes `Remove(agent)`
accept `null` (a second removal is a no-op in sequential mode but still throws in parallel mode). Public API used by this project is identical. See
[04-pitfalls.md F1](04-pitfalls.md#f1--the-dll-in-the-repo-root-is-v30) and
[05-platform-and-versions.md](05-platform-and-versions.md#how-to-consume-actressmas--vendor-the-31-source-recommended-or-swap-the-dll-minimum).

**Options.**
- **A. Swap the DLL** to `actress-mas-docs/.../ActressMAS v3.1/ActressMas Dll/ActressMas.dll` (+ `.xml`). 5 minutes, no code changes.
- **B. Vendor the v3.1 source** as an SDK-style class library (`net10.0` or `netstandard2.0`), excluding
  `ContainerServer/` + `ClientServer/` unless D3 needs them. Debuggable; allows small documented
  extensions (dead-letter hook, `TurnStarted`, deterministic parallel mode) that can be thesis contributions.
- C. Keep v3.0 (not recommended).

**Recommendation.** B (or A now, B later).

**When decided, update:**
- `CLAUDE.md` → "Layout" (add the library project if B) and remove nothing else.
- Skill → "Known issues" bullet ("root `ActressMas.dll` is v3.0") — remove; if B, add where the source
  lives and the rule for modifying it (keep headers, document every change).
- `docs/actressmas/04-pitfalls.md` F1, `README.md` "Findings" #1.
- `Dockerfile` / `.csproj` / `.sln` if B.

**Status:** ✅ Decided — choice: **B**, vendored ActressMAS 3.1 source in `lib/ActressMas/`, unmodified,
built by an SDK-style project targeting the same framework as the app — date: 2026-12-11.
The root `ActressMas.dll` was deleted. The distribution code is included, compiles (`SYSLIB0011` suppressed)
and is unused; making it work on .NET 9+ is D3. Follow-ups above are done.

---

## D2 — .NET target framework

**Context.** Project is `net8.0` (`global.json` 8.0.123, Docker `sdk:8.0` / `runtime:8.0`).
**.NET 8 LTS went out of support on 10 Nov 2026.** The host machine has only the .NET 10 SDK, so the
8.0.x pin in `global.json` already blocks local builds (Docker still works). .NET 10 LTS is supported to Nov 2028.
ActressMAS core runs fine on both; only `BinaryFormatter` (distribution) is affected (see D3).
Package versions are also mixed (`Microsoft.Extensions.AI` 9.5 vs `.AI.OpenAI` 10.3).

**Options.** A. Upgrade to `net10.0` / C# 14 now. B. Stay on .NET 8 until after a milestone, then upgrade. C. Stay on .NET 8.

**Recommendation.** A. Option B's deadline (Nov 2026) has passed. Could be tracked as a new task under EPIC-01.

**When decided, update:**
- `CLAUDE.md` → "Build & run" (`net8.0`, SDK pin).
- Skill → nothing .NET-version-specific today; if C# 12/14 features become the house style
  (primary constructors, records), add that to "This repo's conventions".
- `docs/actressmas/05-platform-and-versions.md`, `README.md` prerequisites.
- `global.json`, `ProsumerAuctionPlatform.csproj`, `Dockerfile`, package versions.

**Status:** ✅ Decided — choice: **A**, `net10.0` for the app and `lib/ActressMas` — date: 2026-12-11.
SDK from mise (`mise.toml`, `dotnet = "10"`); `global.json` 10.0.100 with `rollForward: latestFeature`; Docker
`sdk:10.0` / `runtime:10.0`. Packages aligned on 10.x (`Microsoft.Extensions.*` 10.0.16, `Microsoft.Extensions.AI*`
10.11.1); `Serilog.AspNetCore` replaced by `Serilog` + `Serilog.Sinks.Console`; unused DependencyInjection and
UserSecrets packages removed (config and secrets now come from fnox). Native SQLite pinned to
`SQLitePCLRaw.lib.e_sqlite3` 2.1.14 (CVE-2025-6965). C# 14 features are allowed but not yet a house style.
Follow-ups above are done.

---

## D3 — Distribution / mobile agents

**Context.** ActressMAS can run environments in multiple containers connected via a TCP server,
move agents (`Move`, `SaveState`/`LoadState`) and send `"agent@container"` messages. Limitations:
server binds **127.0.0.1 only**; remote payloads are strings only; serialization uses
**`BinaryFormatter` (disabled on .NET 8, removed on .NET 9+)**, i.e. it needs source patching (→ D1-B).
The socket library also calls `Thread.Abort` (`ClientServer/SocketServerLib/AbstractThread.cs`), which throws
`PlatformNotSupportedException` on .NET Core and later, so that needs patching too (found 2026-12-11 by the .NET 10 build).

**Options.** A. Not needed — single-process simulation (the backend/dashboard talk to it via API/SignalR).
B. Needed — requires vendored source + `System.Text.Json` serialization + bind-address fix.

**Recommendation.** A, unless distribution is itself a thesis contribution.

**When decided, update:**
- Skill → semantics item 10 currently says "don't introduce it without the user's explicit decision":
  if A, change to "not used in this project"; if B, replace with the patched design and its rules.
- `CLAUDE.md` → add a one-line rule if B.
- `docs/actressmas/01-execution-model.md` §8, `05-platform-and-versions.md`.

**Status:** ⬜ Open — choice: ___ — date: ___

---

## D4 — Reproducibility: turn-driven time & deterministic experiments

**Context.** Until 2026-12-11 `TickAgent` ticked from a wall-clock `Task.Run` loop (10 s), off the turn
loop, and the world ran with `noTurns: 0`, `parallel: true`: runs were not reproducible and never ended.
See [04-pitfalls.md F2/F3](04-pitfalls.md#f2--tickagent-uses-a-wall-clock-background-task).

**Update 2026-12-11 (simplification, not a decision):** most of option A is now in place because it was
the simplest code: one tick per turn, a turn horizon (`Simulation:Days`), sequential insertion-order
execution, and identical results across runs. Still open: whether experiments use `randomOrder: true` with
seeds (there is no randomness yet), per-agent RNGs, preloading the time series (SQLite reads still block),
and whether a real-time mode is wanted (`delayAfterTurn` already slows a run).

**Options.**
- A. Refactor: tick = turn (driven from `World.TurnFinished` or tick agent's `ActDefault`), horizon = `noTurns`,
  `parallel: false` + seeded `Random` (env and per-agent) for experiments, preload time series before `Start()`,
  keep `delayAfterTurn` for live demos only. LLM policy with timeout/fallback/caching (TASK-10).
- B. Keep wall-clock ticks (real-time demo feel), accept non-reproducible results.
- C. Support both: a config switch `TimeMode = Turn | RealTime`.

**Recommendation.** A (C if the dashboard needs real-time pacing — though `delayAfterTurn` already gives that).
Fits naturally with TASK-12 (experiment runner).

**When decided, update:**
- `CLAUDE.md` → the "Simulation time is turns" and "parallel: false + seeded Random" rules become
  the enforced standard (if A) or get softened (if B).
- Skill → "Known issues" (`TickAgent` bullet), semantics item 1, checklist items on timers/randomness;
  add the chosen clock API (e.g. `Memory["Tick"]`, tick message format) under "This repo's conventions".
- `docs/simulation/README.md` (the archived `docs/archive/01-simulation-layer/environment/world.md` also has
  the incorrect "Framework ensures thread safety" line — F4), `docs/actressmas/04-pitfalls.md` F2/F3.

**Status:** ⬜ Open — choice: ___ — date: ___

---

## D5 — Message format

**Context.** Current protocol: `"action p1 p2"` strings with actions from `Constants/MessageTypes.cs`,
parsed by `Utils.TryParseMessage` (a null-safe wrapper; `message.Parse` is not used); since 2026-12-11
every message carries its tick index and numbers are invariant-culture (`Utils.Num`, `Utils.TryParseTickValues`);
`MasLog.Received` re-parses strings for logging. ActressMAS also supports
object payloads (`ContentObj`) — shared by reference, local only. See
[03 Pattern 1 vs Pattern 2](03-patterns-and-examples.md#pattern-2--typed-messages-recommended-for-a-complex-project).

**Options.**
- A. Keep strings everywhere (simple, loggable; culture-sensitive parsing, no type safety).
- B. Typed immutable `record` payloads (+ optional `Performative` enum, `conversationId` for auction/CNP ids)
  for **new** protocols (auctions, CNP, VPP, negotiation); migrate old ones opportunistically.
- C. Migrate everything to records now.

**Recommendation.** B. Extend `MasLog` to log `ContentObj`.

**When decided, update:**
- Skill → "This repo's conventions" first bullet (currently: strings, "typed records is an open decision")
  and checklist item on `MessageTypes`/payloads; add the record/performative conventions and where records live.
- `CLAUDE.md` → "ActressMAS — non-negotiables" bullet about `MessageTypes.*`.
- `docs/simulation/README.md` (messages table), `Utils/MasLog.cs` (log `ContentObj`).

**Status:** ⬜ Open — choice: ___ — date: ___

---

## D6 — Licence clarification (minor)

**Context.** ActressMAS repo `LICENSE` = Apache 2.0; every source file header = GNU GPL. Irrelevant for
using the DLL academically with attribution; matters if you vendor/modify (D1-B) and publish your code.

**Options.** Ask the author (Florin Leon) which applies / note the discrepancy in the thesis; keep headers either way.

**When decided, update:** `docs/actressmas/05-platform-and-versions.md` licence note; skill (only if D1-B —
add "keep original headers" to the vendored-source rule).

**Status:** ⬜ Open — outcome: ___ — date: ___
