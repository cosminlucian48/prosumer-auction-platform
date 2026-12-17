# 04 — Pitfalls, Gotchas and Project-Specific Findings

Every item below comes from the v3.1 source (see [01](01-execution-model.md)), not from the manual.

## Framework-level pitfalls

### Concurrency and determinism

1. **Parallel mode is only actor-safe for an agent's own fields.** Not protected:
   `Environment.Memory` (a plain `Dictionary`), other agents' `Observables` (read in `See`
   while the owner may be writing them), `static` fields (the examples use
   `static Random _rand`, and `System.Random` is not thread-safe), singletons and services
   (SQLite connections, HTTP/LLM clients, Serilog enrichers are fine). **Fix:** use
   sequential mode for experiments, or keep every shared object immutable or thread-safe.
2. **Parallel mode is never reproducible**, even with a seeded `Random`. The seed only fixes
   the order in sequential mode. Thesis results should come from `parallel:false` runs with
   seeds.
3. **`(randomOrder:false, parallel:true)` throws** in the constructor.
4. **A parallel turn is not a bounded step.** `InternalAct` loops `while (queue not empty)`, so
   request/reply chains between concurrently running agents can go on indefinitely within one
   turn (the PingPong benchmark does 10M messages in a few thousand turns). Do not treat
   "number of messages per turn" as bounded.
5. **The turn barrier.** In parallel mode `Parallel.Invoke` waits for every agent, so one blocking call
   (DB, HTTP, LLM, `Thread.Sleep`) delays the whole world. In sequential mode it delays
   everyone after it. The paper suggests fine-grained actions, or a separate container, for long work.

### Messaging

6. **Messages to unknown or removed agents vanish silently.** Typos in names and messages to an
   agent that has just stopped are invisible bugs. Wrap `Send` in a helper that checks
   `Environment.AllAgents().Contains(receiver)` in debug builds, or log every send.
7. **Latency is 0 or 1 turn** depending on order (see [01 §3](01-execution-model.md#3-message-delivery-semantics)).
   Protocols that assume "the reply arrives next turn" fail randomly in `randomOrder` mode.
8. **`ActDefault` never runs while messages keep arriving.** An agent that receives a broadcast
   tick every turn never sees an idle turn, so the `_turnsToWait` deadline pattern breaks.
   Use explicit deadline ticks.
9. **`ContentObj` is shared by reference.** The CNP example mutates the received message and
   sends it back, which works only because the sender dropped its reference. With mutable
   classes, receiver-side edits leak into sender state. Use `record`s.
10. **`Parse*` on an object message throws** (`Content` is `null`). `Parse1P` throws with no
    parameter. `Convert.ToDouble` is culture-dependent. Use `InvariantCulture`.
11. **`Broadcast` hits every agent**, including helper/component agents, and costs O(n)
    (`AllAgents()` snapshot). With k broadcasters per turn it is O(k·n). Prefer `SendToMany` to
    a known subscriber list or a topic/broker agent.
12. **`FilteredAgents` is a substring match.** With this project's naming (`prosumer1`,
    `batteryprosumer1`, `loadprosumer1`, `prosumer10`), `FilteredAgents("prosumer1")` returns
    all of them. Use delimiters and prefixes (`prosumer:1`, `battery:prosumer:1`) or a
    registry/broker instead.

### Lifecycle

13. **`Environment` is `null` in the constructor.** Anything that needs `Memory`, `Name`, or
    `Send` belongs in `Setup()`.
14. **Setup takes a whole turn.** Messages sent to an agent in its setup turn are processed on
    its next turn. Agents added mid-turn set up on the following turn.
15. **Double removal throws in parallel mode** (`TryRemove` fails with "could not be removed").
    `Remove(string)` for an unknown name throws `KeyNotFoundException` in both modes. Guard
    with `AllAgents().Contains(name)`.
16. **`noTurns: 0` plus an agent that never stops means `Start()` never returns.** This
    project runs with 0 turns, so a clean shutdown needs every agent to `Stop()` or an
    explicit horizon.
17. **`Continue()` resets the turn index** passed to `TurnFinished` to 0. Keep your own
    absolute counter in the environment if you use `Continue`.
18. **`Setup()` runs again after `Move`.** Guard first-start logic with a flag stored in `AgentState`.

### Observables

19. Values are `string` only. Remember to publish `Observables["Name"] = Name` yourself.
20. `PerceptionFilter` gets *every* other agent's dictionary, so guard against missing keys.
21. The cost is O(n²) per turn when everyone observes everyone.
22. Sequential random order gives a mix of old and new neighbour values in the same turn. Use the
    two-phase (evolve/update) pattern for synchronous semantics.

### Distribution

23. `Server` **binds to `127.0.0.1` only**, so it does not work across machines without a source change.
24. Remote messages must be strings. Moving agents requires a `[Serializable]` `AgentState`.
25. `BinaryFormatter` is **disabled by default on .NET 8** (throws unless
    `<EnableUnsafeBinaryFormatterSerialization>true</…>`) and **removed in .NET 9+**. It is
    also a known deserialisation security risk. Any use of containers on a modern runtime
    requires patching the source (use `System.Text.Json` with an explicit type map).
26. There is no authentication or encryption. The container protocol is trusted-LAN only.

### Errors and self-messages

27. **The framework catches no exceptions.** One exception in `Setup`/`See`/`Act`/`ActDefault`
    ends `Start()` (sequential: the original exception, immediately; parallel:
    `AggregateException` after the turn). This project's agents wrap `Act` in `try/catch` and
    log. Keep doing that, but don't swallow errors silently in experiment runs.
28. **Self-messages are handled in the same turn.** `Send(Name, …)` inside `Act` lands in the
    queue being drained. For example, `ProsumerAgent`'s `net_energy_ready` is processed in the
    same turn, not the next. An agent that always replies to itself loops forever inside one turn.

---

## Project-specific findings

### F1 — The DLL in the repo root is v3.0 (resolved 2026-12-11)

> **Resolved by [ADR-001](../adr/ADR-001-vendor-actressmas-source.md).** The DLL is gone; the app now builds the unmodified v3.1 source in
> `lib/ActressMas/`. Kept below for the record.

`/ActressMas.dll` (61,952 bytes) reports "ActressMas Version 3.0", contains `RunnableMas`,
and lacks the v3.1 `AgentCollection.TryGetValue` fix. Its checksum matches neither shipped
binary (it is probably a local debug build of 3.0). Changes you would pick up in v3.1:

- The observables scan uses `TryGetValue`, which fixes a race where an agent removed during
  a scan caused `KeyNotFoundException`.
- `RandomAgent()` uses the environment's seeded `Random`, so it becomes reproducible.
- `Remove(agent)` is a no-op for a `null` agent instead of throwing "does not exist" (a
  second removal can still throw in parallel mode, see #15).
- Leaner sequential and parallel turn loops.
- `RunnableMas` is removed and replaced by `Container.RunMas(env)`.

The public API used by this project (`Agent`, `EnvironmentMas`, `Message`) is unchanged, so the
swap is drop-in.

### F2 — `TickAgent` uses a wall-clock background task (resolved 2026-12-11)

> **Resolved.** `TickAgent` now broadcasts `tick n` from `ActDefault` once per turn, the world is
> sequential (`parallel:false, randomOrder:false`) with `noTurns = ticks + 10`, and the run ends by
> itself. See [features/simulation-run.md](../features/simulation-run.md). Kept below for the record.

`Agents/Support/TickAgent.cs` starts `Task.Run(async … await Task.Delay(10_000))` in `Setup`
and calls `Broadcast(...)` from the thread pool:

- Simulated time is decoupled from turns. With `numberOfTurns = 0` and a small
  `delayAfterTurn`, the loop spins through many empty turns between ticks.
- Runs are **not reproducible**, and wall-clock duration depends on machine load.
- `Broadcast` runs concurrently with the turn loop. That is tolerated in parallel mode
  (`ConcurrentDictionary`) but would race in sequential mode (plain `Dictionary` enumerated
  while `Add`/`Remove` may happen). This blocks switching to the deterministic mode needed
  for experiments.
- The agent never `Stop()`s, so with 0 turns the simulation never ends.

**Fix:** drive time from the turn loop. Either the tick agent broadcasts in `ActDefault`
(once per turn, or every k turns), or `World.TurnFinished(turn)` computes `tick = turn` and
broadcasts via `Send(new Message(AgentNames.Tick, name, …))`, or stores the value in `Memory["Tick"]`.
Horizon = `noTurns`. For real-time demos, set `delayAfterTurn` to control speed.

### F3 — Blocking I/O inside agent turns (partly resolved 2026-12-11)

> The LLM policy (`AiPolicyDecisionService`) was removed and `EnergyMarketAgent` was replaced by
> `GridAgent`. Still blocking: one SQLite read per reading in the load/generator agents, and one per
> price slot in the grid (cached). Option (a) below, preloading, remains the planned fix.

`.GetAwaiter().GetResult()` appears in `ProsumerGeneratorAgent`, `ProsumerLoadAgent`,
`EnergyMarketAgent` (DB/HTTP-style reads) and in `AiPolicyDecisionService.Decide` (LLM calls).
Each call holds the turn barrier. With N prosumers that each call an LLM once per tick, one
tick costs roughly N × LLM latency in sequential mode, or the slowest call in parallel mode
(if the client allows concurrency).

Options: (a) preload time series into memory before `Start()` (fast and deterministic, and
best for experiments); (b) for the LLM policy, batch decisions or cache per state bucket and
enforce a timeout with fallback to the deterministic policy (TASK-10 already goes in this
direction); (c) run the LLM as a separate "policy oracle" agent that answers asynchronously,
with prosumers acting on the previous decision until the new one arrives.

### F4 — Incorrect statement in existing docs

`docs/archive/01-simulation-layer/environment/world.md` (archived 2026-12-11) → "Framework ensures thread safety". That is
only true per agent. Suggested wording: "Each agent's methods run sequentially. Shared state
(Memory, static fields, services) is not synchronised by the framework."

### F5 — Minor

- `World` shadows `EnvironmentMas.Add(Agent, string)` with a non-virtual `public void Add(...)`
  that only calls `base.Add`. It is harmless but redundant. Calls through an `EnvironmentMas`
  reference bypass it.
- `MasLog.Received` re-parses `Content`. With typed messages it should log `ContentObj`
  (for example via a `record`'s `ToString()`) as well.
