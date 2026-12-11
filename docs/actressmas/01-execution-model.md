# 01 — Execution Model (v3.1, derived from source)

Source: `actress-mas-docs/ActressMas-master/ActressMAS v3.1/Source Code and Examples/ActressMas Framework/ActressMas/Agents/{Agent,EnvironmentMas,AgentCollection}.cs`.

## 1. The simulation loop

```text
env.Start()
  turn = 0
  loop:
     RunTurn(turn)
     turn++
     if noTurns != 0 && turn >= noTurns  -> break
     if Agents.Count == 0                -> break
  SimulationFinished()

RunTurn(turn):
  snapshot = current agents            // agents added during this turn wait for the next one
  for each agent in snapshot (order/concurrency depends on mode):
      if agent was removed meanwhile -> skip          (sequential only; in parallel mode it may still run this turn)
      if agent.MustRunSetup         -> agent.Setup(); MustRunSetup = false
      else                          -> if UsingObservables: agent.See(filtered observables)
                                       agent.InternalAct()
  Thread.Sleep(delayAfterTurn)
  TurnFinished(turn)

agent.InternalAct():
  if queue not empty:
      while queue not empty: Act(dequeue())            // drains, including messages that arrive *during* the loop
  else:
      ActDefault()
```

Consequences:

- `Start()` **blocks** the calling thread until the simulation ends. `Continue(n)` runs `n`
  more turns afterwards, and its turn counter **restarts at 0**.
- `noTurns = 0` means run until no agents remain. An agent that never calls `Stop()`
  keeps the simulation alive forever.
- The **Setup turn is a full turn**: an agent does not run `Act`/`ActDefault` in the turn
  in which it runs `Setup`. Messages sent to it meanwhile are queued and handled on its
  next turn.
- `TurnFinished(turn)` runs **after** `delayAfterTurn` and after all agents. This is the
  place for per-turn statistics, injecting exogenous events (weather, price feed),
  advancing a simulated clock, or writing a CSV row (see the Predator–Prey
  `WorldEnvironment`).
- An agent added *during* a turn (from `Setup`/`Act` via `Environment.Add`, as in the
  Skynet benchmark) runs its `Setup` in the **next** turn.
- **No exception handling.** Nothing in the loop catches exceptions. One thrown from `Setup`,
  `See`, `Act` or `ActDefault` ends `Start()`. In sequential mode this happens immediately:
  agents later in the turn do not run and `TurnFinished` is skipped. In parallel mode it is an
  `AggregateException` after the turn's other agents finish. Agents that must survive bad input
  need their own `try/catch`.

## 2. Agent lifecycle

```text
new MyAgent(...)          constructor: allocate collections, store config (no messaging; Environment is null)
env.Add(agent, "name")    sets Name, Environment; agent now reachable by messages
[turn k]   Setup()        initial messages, read Environment.Memory, register with brokers
[turn k+1…] See()?  then  Act(m) × N    or   ActDefault()
Stop()                    removes itself from the environment, effective immediately
    or Environment.Remove(agent|name)   removal decided by someone else (e.g. predator eats prey)
[mobile]  Move("C2")      SaveState() -> serialised -> removed locally -> recreated remotely via
                          Activator.CreateInstance(type) -> LoadState(state) -> Setup() again
```

- The paper recommends using the **constructor** for data structures and parameters from
  outside, and **`Setup`** for agent logic such as the first messages.
- There is no `Start`, pause or resume on an agent. To suspend one, guard `Act`/`ActDefault`
  with a boolean flag.
- `Stop()` inside `Act` removes the agent, but the current `InternalAct` loop keeps
  draining the rest of the queue in that turn.

## 3. Message delivery semantics

`Send` calls `Environment.Send(message)`, which does
`if (Agents.ContainsKey(receiver)) Agents[receiver].Post(message)`, and `Post` enqueues into
the receiver's `ConcurrentQueue<Message>`.

| Property | Behaviour |
|---|---|
| Delivery | Immediate enqueue into the receiver's queue. No buffering until end of turn |
| Unknown or removed receiver | **Silently dropped**. No exception, no dead-letter queue |
| Ordering | FIFO per receiver, so messages from one sender to one receiver keep their order. There is no global ordering |
| Latency | 0 turns if the receiver has not yet run in this turn (or is still draining its queue), otherwise 1 turn |
| Self-send | `Send(Name, …)` from `Act` goes into the queue that is being drained, so it is handled **in the same turn**. An agent that always replies to itself never ends its turn |
| Copying | None. `ContentObj` is the **same object instance** on both sides |
| Broadcast | `Environment.AllAgents()` snapshot, then one `Send` per agent (O(n) per broadcast). Excludes the sender unless `includeSender: true` |
| Sending from outside | `env.Send(new Message("env", "agentX", "finish"))` works between `Start()`/`Continue()` calls or from `TurnFinished` (see Contract Net and IPD examples) |
| Remote | `Send("agent@Container2", "text")` goes through Container, Server, and the remote Container. **String content only**: sending `ContentObj` to a remote agent throws |

### Latency example (sequential, `randomOrder:false`, insertion order A, B; reproduced on v3.1, 2026-12-11)

```text
turn 1: A.Setup -> Send(B,"x")   B.Setup (x is queued)
turn 2: A.ActDefault             B.Act("x") -> Send(A,"y")        <- y is queued for A, A already ran
turn 3: A.Act("y")                ...
```

If B had been added **before** A, B would have handled `x` in turn 2 before A ran, and A
would have handled `y` in turn 2 as well. The paper uses this on purpose: **add the manager
or auctioneer agent last** with `randomOrder:false, parallel:false` so that it sees all
replies from the current turn before it runs.

## 4. Parallel vs. sequential

Constructor: `EnvironmentMas(int noTurns = 0, int delayAfterTurn = 0, bool randomOrder = true, Random rand = null, bool parallel = true)`

| (randomOrder, parallel) | Allowed | Behaviour |
|---|---|---|
| (true, true) — **default** | yes | `Parallel.Invoke` over all agents. Agents stored in a `ConcurrentDictionary` |
| (true, false) | yes | One at a time, new random permutation each turn (Fisher–Yates using `rand`). `Dictionary` storage |
| (false, false) | yes | One at a time, insertion order. Fully deterministic if agent logic is deterministic |
| (false, true) | **throws** in the constructor | — |

Notes:

- `rand` only affects **ordering** and `RandomAgent()`. Agents' own `Random` instances
  (the examples use `static Random _rand = new Random()`) have to be seeded separately.
  `System.Random` is also not thread-safe, so a shared static instance is unsafe in
  parallel mode.
- A single agent's `Setup`/`See`/`Act`/`ActDefault` never run concurrently with each other.
  That is the actor guarantee. Nothing else is guaranteed.
- `delayAfterTurn` is a `Thread.Sleep`. It does not model time, it only slows the loop.
- Performance from the paper (4-core 2 GHz, 8 GB): PingPong with 10 agents and
  10M messages takes 1.5 s in parallel (≈6.5M msg/s) and 3.9 s sequentially. Skynet agent
  creation with 10k/100k agents takes 3.8 s/444 s in parallel and 0.6 s/92 s sequentially.
  **Sequential is much faster when agents are created or removed dynamically**, and parallel
  is faster for message-heavy runs with a fixed population. For a few hundred prosumers,
  either mode is fast.

## 5. Proactiveness and time

The framework has **no timers**. The paper states that an early version used a `Timer`
to send wake-up messages, and `ActDefault` replaced it. The idioms are:

- **Deadline by idle turns:** `ActDefault(){ if (--_turnsToWait <= 0) Finish(); }`, and reset
  `_turnsToWait` on every `Act`. All auction examples use this.
- **Global phase by turn number:** keep the turn in `Memory["Turn"]`, updated in
  `TurnFinished` (Contract Net: `turn % 7 == 2` evaluates CFPs, `== 4` evaluates proposals,
  `== 6` issues new CFPs).
- **Two-phase synchronous update:** Game of Life alternates "evolve" (compute the next state from
  the neighbours) and "update" (commit) turns so that every cell reads a consistent snapshot.
- **Simulated clock:** derive it from the turn index, for example `tick = turn` and
  `simTime = start + turn * Δt`, in `TurnFinished`. It is then broadcast or stored in
  `Memory`. This keeps experiments reproducible, unlike a wall-clock timer.

## 6. Observables pipeline

Runs only for agents with `UsingObservables = true`, once per turn, **before**
`Act`/`ActDefault` (not before `Setup`):

```text
for every *other* agent a with a.Observables.Count > 0:
    if me.PerceptionFilter(a.Observables):   // your predicate over the other agent's dictionary
        list.Add(new ObservableAgent(copy of a.Observables))
me.See(list)
```

- Values are `string`. The paper says "any object", but the v3.x type is
  `Dictionary<string,string>`.
- The observed agent's name is **not** included automatically. Every example sets
  `Observables["Name"] = Name` in `Setup`.
- `PerceptionFilter` receives every other agent's dictionary, so guard against missing keys
  (Game of Life skips the `GridAgent`, which has no `X`/`Y`).
- Cost: O(n) filter calls per observing agent per turn, so O(n²) per turn when everyone
  observes everyone. This is fine for hundreds of agents but not for tens of thousands.
- Because agents mutate `Observables` during their turn, in sequential random order an
  observer may see some neighbours' **new** values and some **old** values. Use the
  two-phase update pattern when consistency matters.

## 7. Shared memory

`Environment.Memory` is a `Dictionary<string, dynamic>`, settable before `Start()` and
readable from any agent. The examples use it for configuration (`Size`, `NoResources`),
shared functions (Zeuthen stores utility `Func<double,double>`s), large world state
(Predator–Prey stores the whole `World` grid), and a turn counter.

The paper says to use it only when passing large or frequently accessed environment state
by message would be wasteful, such as stigmergy or the physical world. It should not
replace agent communication. It is **not thread-safe** in parallel mode.

## 8. Distribution (Server / Container)

```text
[Server(port, pingMs)]  <- TCP (127.0.0.1 only!) ->  [Container "C1" + EnvironmentMas]
                                                  [Container "C2" + EnvironmentMas]
```

- The server keeps a registry of container names (duplicates are rejected) and broadcasts
  the live container list every `pingMs`. It relays two kinds of message: "Request Move Agent"
  and "Send Remote Message".
- The server **binds to `127.0.0.1` hard-coded**, so as shipped all containers must be on
  the same machine. Multi-machine setups need a source change.
- Container flow: `new Container(ip, port, name)`, then `.Start()` (connect and register),
  then `.RunMas(env)`, which calls `env.Start()` on a **new thread**. In v3.0 this was
  `RunMas(env, RunnableMas)`. v3.1 removed `RunnableMas`, so configure the env before
  calling `RunMas`.
- Serialisation uses `BinaryFormatter`, Base64 and UTF-16 bytes. Agent state must be
  `[Serializable]` and derive from `AgentState`.
- `Environment.AllContainers()` returns the latest list from the server.
  `Agent.CanMove(dest)` checks that the container exists and is not the current one.
