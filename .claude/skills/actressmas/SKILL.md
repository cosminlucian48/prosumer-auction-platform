---
name: actressmas
description: Use when writing, changing, reviewing, or debugging anything built on the ActressMAS multi-agent framework in this repo — agent classes (anything deriving from ActressMas.Agent), the World/EnvironmentMas, message protocols (MessageTypes, Send/Broadcast/Act/ActDefault), auctions, negotiation, Contract Net, VPP/coalition logic, observables, simulation time/ticks, execution modes (parallel/sequential/seeded), or experiment runs. Also use when answering questions about how ActressMAS behaves.
---

# ActressMAS (v3.1) — working rules

ActressMAS is a small .NET framework you likely know little about, and web snippets often show
the obsolete v2.x API. **Trust this skill and `docs/actressmas/` over memory.** When a question
isn't answered here, read the framework source — it is short and it is in this repo:
`lib/ActressMas/Agents/` (`Agent.cs`, `EnvironmentMas.cs`, `Message.cs` ≈ 800 lines with comments).
The official examples, lecture notes and paper are in the git-ignored local folder `actress-mas-docs/`
(a mirror of <https://github.com/florinleon/ActressMas>). It may be missing on a fresh clone; then rely on
`docs/actressmas/` and say so.

Reference docs (read the relevant one before non-trivial work):

| Need | Read |
|---|---|
| Turn loop, delivery timing, parallel vs sequential, time, observables, distribution | `docs/actressmas/01-execution-model.md` |
| Exact public API & edge-case behaviour | `docs/actressmas/02-api-reference.md` |
| Protocol/architecture to copy (auctions, CNP, yellow pages, Zeuthen, Clarke tax, Shapley, BDI, observables, experiment harness) | `docs/actressmas/03-patterns-and-examples.md`, then the example source under `…/ActressMAS v3.1/Source Code and Examples/Examples/` |
| Traps, and known issues in this codebase (F1–F5) | `docs/actressmas/04-pitfalls.md` |
| Versions, .NET/C# targets, DLL vs vendored source, BinaryFormatter | `docs/actressmas/05-platform-and-versions.md` |
| Decisions that shape the rules below (accepted ADRs, and open decisions D3–D6) | `docs/adr/overview.md`, `docs/backlog.md` |

## The API that exists (v3.x only)

```csharp
public class MyAgent : Agent                       // ActressMas.Agent
{
    public MyAgent(/* config */) { /* allocate collections only; Environment is null here */ }
    public override void Setup()          { /* first turn: initial messages, read Environment.Memory */ }
    public override void Act(Message m)   { /* once per queued message */ }
    public override void ActDefault()     { /* turn with an empty queue: proactive behaviour, deadlines */ }
    // optional observables: set UsingObservables = true, fill Observables (Dictionary<string,string>),
    // override PerceptionFilter(Dictionary<string,string>) and See(List<ObservableAgent>)
}
// Agent: Name, Environment, Send(to, string|object, conversationId=""), SendToMany, Broadcast(content, includeSender=false),
//        Stop(), Move/CanMove/SaveState/LoadState (distribution only)
// EnvironmentMas(noTurns=0, delayAfterTurn=0, randomOrder=true, Random rand=null, parallel=true)
//        Add(agent, name), Remove(agent|name), Start() [blocking], Continue(n), Send(Message),
//        AllAgents(), FilteredAgents(substring), RandomAgent(), NoAgents, Memory (Dictionary<string,dynamic>),
//        virtual TurnFinished(int turn), virtual SimulationFinished()
// Message: Sender, Receiver, Content (string), ContentObj (dynamic), ConversationId,
//        Parse(out action, out List<string>|string), Parse1P(out action, out param), Format()
```

Does **not** exist — never generate: `ConcurrentAgent`, `TurnBasedAgent`, `TurnBasedEnvironment`,
`ConcurrentEnvironment`, `RunnableMas`, `Receive()/TryReceive()`, `ReplyChannel`, any async agent method,
timers, performative enums, directory facilitator, roles. Build those in user code if needed.

## Semantics you must design around

1. **Time = turns.** One turn = every agent activated once (Setup on its first turn, else See→Act×N or ActDefault).
   Deadlines are counted in turns; derive simulated clock from the turn index (e.g. in `TurnFinished`).
   `delayAfterTurn` only slows the loop.
2. **Delivery is immediate enqueue; latency is 0 or 1 turn** depending on whether the receiver runs later
   in the same turn. Never assume "reply arrives next turn". Count expected replies + a turn deadline.
   A message an agent sends **to itself** from `Act` is handled in the same turn (the queue is drained in a loop);
   never answer every message with a self-message.
   For deterministic coordinators: `randomOrder:false, parallel:false` and add the coordinator **last**.
3. **`ActDefault` only runs when the queue is empty.** Agents that receive a tick every turn never idle —
   use explicit deadline ticks, not "N silent turns", for them.
4. **Unknown/removed receivers → message silently dropped.** Double-check names (`AgentNames.*`).
5. **`FilteredAgents` is substring match** — `"prosumer1"` matches `prosumer10`, `batteryprosumer1`, `loadprosumer1`.
   Don't use it for identity; use explicit name lists, `AgentNames` builders, or a registry/broker agent.
6. **`ContentObj` is shared by reference** (no copy). Payload types must be immutable (`record`).
   `Parse*` throws on object messages (`Content == null`) — check `ContentObj` first when both kinds arrive.
7. **Parallel mode (the default):** each agent's own methods are serialized, nothing else is.
   `Environment.Memory`, statics (incl. `static Random`), and shared services are raced; results are not
   reproducible even with a seed. A slow agent blocks the turn barrier for everyone.
   `(randomOrder:false, parallel:true)` throws.
8. **Lifecycle:** `Environment` null in ctor; Setup consumes a full turn; agents added mid-turn set up next turn;
   `Remove(name)` on a missing name throws; double removal throws in parallel mode; `noTurns:0` runs until
   no agents remain (an agent that never stops ⇒ `Start()` never returns); `Continue()` restarts the turn index at 0.
9. **Broadcast reaches every agent** incl. component agents; O(n) per call. Prefer `SendToMany` to known subscribers.
10. **Distribution** (Server/Container/Move/`"a@container"`) uses `BinaryFormatter` (off in .NET 8, removed in .NET 9+)
    and the server binds 127.0.0.1 only. Don't introduce it without the user's explicit decision.
11. **The framework catches no exceptions.** One exception in `Setup`/`Act`/`ActDefault` ends `Start()`
    (parallel: `AggregateException`). Agents here wrap `Act` in `try/catch` and log via `MasLog`; keep that.

## This repo's conventions

- Message actions are strings from `Constants/MessageTypes.cs` (grouped by domain), sent as
  `"action p1 p2"` and parsed with `Utils.TryParseMessage(...)` (null-safe; don't mix in `message.Parse`). Format/parse numbers with `CultureInfo.InvariantCulture`.
  (Moving to typed `record` payloads via `ContentObj` is an open decision — don't switch protocols unilaterally;
  new *internal* payloads may use records if the user agrees.)
- Names come from `Constants/AgentNames.cs` builders (`prosumer<N>`, `loadprosumer<N>`, …). There is no
  handshake or role registry: agents added before `Start()` already receive messages.
- Every message after `tick` carries its tick index (`"action n values…"`); parse with `Utils.TryParseTickValues`,
  format numbers with `Utils.Num`. Agents tolerate 0-or-1-turn latency by keying state on the tick.
- The world is sequential, insertion order, with a turn horizon (`ticks + 10`); the design is in
  `docs/architecture.md`.
- Log with `MasLog.Sent/Received/Event/InfoDebug/Debug` (Serilog → Seq), not `Console.WriteLine`.
- Prosumer components are separate agents added by `World.AddProsumer`.
- ActressMAS is the **unmodified v3.1 source in `lib/ActressMas/`** (ADR-001). Don't edit it as a side effect.
  A deliberate framework change needs the user's agreement, keeps the original file header, is marked
  `// PROSUMER-CHANGE: <reason>`, and gets a row in `lib/ActressMas/README.md` ("Changes from upstream").
  Prefer subclassing `Agent`/`EnvironmentMas` over editing the framework.
- Known issues (see `04-pitfalls.md` "Project-specific findings"):
  the load/generator agents and the grid do blocking SQLite reads inside `Act` (fine at current size;
  preloading the data is the planned fix). Don't copy these patterns into new code; don't silently "fix" them
  in unrelated changes either — mention them when relevant.

## Checklist before finishing agent/protocol work

- [ ] Only v3.x API used; no timers/`Task.Run`/`Thread.Sleep`/`await` inside agents.
- [ ] Nothing in constructors touches `Environment`/`Send`.
- [ ] Every protocol step tolerates 0-or-1-turn latency and missing replies (count + deadline).
- [ ] Receiver names come from `AgentNames`; no `FilteredAgents` identity tricks.
- [ ] Message constants added to `MessageTypes`; numbers culture-invariant; payload objects immutable.
- [ ] No new shared mutable state (Memory/static) without stating the parallel-mode implication.
- [ ] Randomness injectable/seedable; logic still correct with `parallel:false, randomOrder:true`.
- [ ] Agents terminate (`Stop()`) or the run has a turn horizon.
- [ ] Code that can throw (parsing, I/O) is caught inside the agent; no self-message loops.
- [ ] New agent registered in `World` and documented in `docs/architecture.md` (and the feature page).
- [ ] Built it with `mise run build` (or `mise x -- dotnet build`)? Never claim an unverified build.
