# 03 — Examples Catalogue and Reusable Patterns

All paths are relative to `actress-mas-docs/ActressMas-master/ActressMAS v3.1/Source Code and Examples/Examples/`.
Theory for E01–E10 is in `ActressMas-master/Docs/NN *.pdf` (lecture notes based on
Wooldridge, Vidal, Dixit & Skeath, and FIPA specs). A Python port of most examples is in
`ActressMAS-PyLite/examples/`.

## Catalogue

| # | Example | Env settings | What it demonstrates | Relevance here |
|---|---|---|---|---|
| E00 | Agents1–5 | mixed | Setup/Act/ActDefault, parallel vs. sequential, `TurnFinished`, `Stop` in `ActDefault` | Basics |
| E00 | MultipleMessages | parallel, 20 turns | Manager/worker message storms, `Parse` dispatch | Stress test for message handling |
| E00 | SendingObjects | parallel | `Send(name, obj)` and `message.ContentObj as T` | **Typed messages**, recommended over strings |
| E01 | Reactive Architecture | parallel, delay 100 | Prioritised if/else rules (subsumption style). A "planet" agent is the environment | Rule-based baseline prosumer policy |
| E02 | BDI Architecture | seq, insertion order | Beliefs (dict), desires (set), intention, plan (list), belief revision → options → filter → plan → execute | Deliberative prosumer / VPP agent |
| E03 | LRTA* Search | parallel | Agent discovers a map through conversation with a map agent | — |
| E04 | Shapley Value | parallel | Coalition value and fair payoff split via a calculator agent | **Fair revenue sharing inside a VPP/coalition** |
| E05 | English (with broadcast) | seq, insertion order | Open-cry ascending auction. Bids are broadcast. Auctioneer ends after 2 silent turns | Auction engine |
| E05 | English (without broadcast) | parallel | Auctioneer-driven ascending price. Bidders reply only to the auctioneer. Scales better | Auction engine |
| E05 | Vickrey | parallel | Sealed-bid second-price. Truthful bidding is dominant | Auction engine, truthful mechanisms |
| E06 | Yellow Pages | parallel, `Continue()` | Broker registry: register/unregister/search. Agents added between `Start` and `Continue` | **Service discovery for the market** (who sells, who buys) |
| E07 | Zeuthen Strategy | seq, insertion order | Bilateral monotonic-concession negotiation with risk comparison. Utilities stored in `Memory` as `Func<double,double>` | **Bilateral P2P energy negotiation** |
| E08 | Contract Net Protocol | parallel, 100 turns, custom env | FIPA CNP performatives in a `CNPMessage` object. Phases scheduled by `turn % 7`. Side payments. Termination message injected with `env.Send` + `Continue(1)` | **Task/energy allocation with payments. Pattern for FIPA-style typed messages** |
| E09 | Mechanism Design | seq, two runs | Clarke (VCG/pivotal) tax. Shows lying does not pay | Incentive-compatible settlement |
| E10 | Iterated Prisoner's Dilemma | seq, custom env | Strategy subclasses (Tit-for-Tat, Random, Confess). The env sends "end" from `TurnFinished` | Strategy comparison harness |
| E11 | Predator–Prey (console + GUI) | seq, 1000 turns | 1000+ agents, world grid in `Memory`, agents spawn and remove agents, CSV per turn in `TurnFinished` | **Experiment logging pattern**, dynamic populations |
| E12 | Observables: ColorGame, NumberGame | seq, insertion order, 10 turns | `Observables`, `PerceptionFilter`, `See` | Local perception (e.g. grid neighbourhood) |
| E13 | Game of Life | seq, insertion order | Observables-based cellular automaton, two-phase evolve/update | Consistent synchronous updates |
| E14 | Voting | seq, insertion order | Condorcet winner, else Borda count, with 99 voters | Collective decisions (e.g. community battery) |
| E15 | Fictitious Play (v3.1 new) | parallel | Players best-respond to the empirical frequency of the opponent's actions | Learning bidders |
| E16 | Replicator Dynamics (v3.1 new) | parallel | Evolutionary population shares per strategy | Strategy population dynamics |
| E20 | Mobile: MasMobileConsole/Gui, MyServerConsole/Gui, RemoteMessages | containers | Server, containers, `Move`, `SaveState`/`LoadState`, `"a@container"` messaging | Only if you need distribution |
| E30 | PingPong, Skynet, SkynetNumeric | both | Throughput and agent-creation benchmarks. `ContentObj` long vs. string parsing | Performance baselines |

v3.0 has E00–E14 plus E20 and E30. v3.1 adds E15, E16 and SkynetNumeric. v2.1 had parallel
"Concurrent" (C00–C11) and "Turn-Based" (T00–T11) variants of the early examples.

---

## Pattern 1 — String protocol with `Parse` (what the examples do)

```csharp
public override void Act(Message message)
{
    message.Parse(out string action, out List<string> p);
    switch (action)
    {
        case "bid":    HandleBid(message.Sender, Convert.ToInt32(p[0])); break;
        case "winner": HandleWinner(p[0]); break;
    }
}
```

This is simple and easy to log. Its drawbacks: parsing is culture-sensitive
(`Convert.ToDouble("0,5")`), it is stringly typed, and it breaks if a parameter contains
spaces. This project currently uses it (`MessageTypes.*` constants, parsed with its own
`Utils.TryParseMessage` rather than `message.Parse`, plus `MasLog.Received`,
which normalises commas). If you keep strings, always format and parse with
`CultureInfo.InvariantCulture`.

## Pattern 2 — Typed messages (recommended for a complex project)

The CNP example uses a `CNPMessage` class with a `Performatives` enum. A modern version:

```csharp
public enum Performative { Cfp, Propose, Refuse, AcceptProposal, RejectProposal, InformDone, InformResult, Failure, Inform, Request }

public abstract record AgentMessage(Performative Performative);
public sealed record BidMessage(string AuctionId, double PricePerKWh, double QuantityKWh) : AgentMessage(Performative.Propose);

// send
Send(AgentNames.DutchAuctioneer, new BidMessage(auctionId, 0.21, 3.5), conversationId: auctionId);

// receive
public override void Act(Message m)
{
    switch (m.ContentObj)
    {
        case BidMessage bid: HandleBid(m.Sender, bid); break;
        case null: HandleText(m); break;           // string protocol still possible
    }
}
```

Records are immutable, so the shared-reference issue goes away. Pattern matching replaces
`Parse`. Put the correlation id in `conversationId`. Local only, because remote messages must be strings.

## Pattern 3 — Deadline by silent turns (auctions)

```csharp
private int _turnsToWait = 2;
public override void Act(Message m) { _turnsToWait = 2; /* handle */ }
public override void ActDefault()  { if (--_turnsToWait <= 0) CloseRound(); }
```

This is fragile if unrelated messages, such as ticks, keep arriving: `ActDefault` never runs
while the queue is non-empty. For an auctioneer that also receives ticks, keep an explicit
`deadlineTurn`/`deadlineTick` and check it in both `Act` and `ActDefault`.

## Pattern 4 — Count the replies you expect

Shapley manager, Mechanism Design decision maker, Police in IPD: store the expected count
(`FilteredAgents("worker").Count`, or the list of CFP recipients) and act when
`received == expected`. Combine it with a turn deadline so that one missing agent cannot
stall the protocol. FIPA CNP requires a `reply-by` for this reason.

## Pattern 5 — Scheduled phases from the environment

```csharp
public class MarketWorld : EnvironmentMas
{
    public MarketWorld(...) : base(...) { Memory["Turn"] = 0; }
    public override void TurnFinished(int turn)
    {
        Memory["Turn"] = turn + 1;
        Memory["SimTime"] = Start + TimeSpan.FromMinutes(turn + 1);   // simulated clock
        // write metrics row, inject exogenous events, etc.
    }
}
```

Agents read `Environment.Memory["Turn"]` in `ActDefault` (the CNP `% 7` phases).

## Pattern 6 — Environment-as-agent vs. environment-in-Memory

- *Agent-mediated world* (Reactive "planet", BDI "terrain", LRTA "map"): the world is an agent,
  and perception and action are messages. The model is clean and inspectable, but costs one
  message round-trip per action.
- *Shared world object* (Predator–Prey `Memory["World"]`): the world is a C# object that all
  agents read and mutate directly. It is fast but requires sequential mode or locking.

For this project, the grid, the energy market prices, and the weather can each be an agent (the
current design) or a service object in `Memory`. Use agents when the interaction itself is part of
the thesis.

## Pattern 7 — Directory facilitator (Yellow Pages)

`BrokerAgent` keeps `Dictionary<service, List<provider>>`. Providers send `register <svc>` in
`Setup`, clients send `search <svc>` and then talk to providers directly. This is the
standard way to avoid hard-coded names, and it would replace name conventions like
`"battery"+prosumerName` for discovery.

## Pattern 8 — Coordinator placed last (sequential determinism)

`new EnvironmentMas(randomOrder:false, parallel:false)`, adding the auctioneer or manager
**after** all bidders. The coordinator then sees every reply sent in the same turn. The paper
recommends this explicitly.

## Pattern 9 — Experiment harness

- Rebuild the environment for each run (Mechanism Design runs two worlds back-to-back).
- Seed `Random` for the env **and** for each agent (derive per-agent seeds from a master seed
  and the agent index).
- Collect metrics in `TurnFinished` and flush them in `SimulationFinished` (Predator–Prey CSV).
- Use `noTurns` as the horizon (for example 1440 turns = one day at 1 min per turn).

## Pattern 10 — Mobility (only if needed)

```csharp
[Serializable] public class MyState : AgentState { public Queue<string> Route; public string Log; }
public override AgentState SaveState() => new MyState { Route = _route, Log = _log };
public override void LoadState(AgentState s) { var st = (MyState)s; _route = st.Route; _log = st.Log; }
public override void ActDefault() { if (CanMove(next)) Move(next); }
```

`Setup()` runs again on arrival, so use a `_firstStart` flag to tell home start from arrival.

---

## Mapping to this project's roadmap

| Thesis feature (old epics, archived in `docs/archive/tasks/`) | Closest ActressMAS example(s) | Notes |
|---|---|---|
| Auction engine (EPIC-04) — Dutch, English, Vickrey, double auction | E05 ×3, E09 | No Dutch or double-auction example exists. Build them on Patterns 2, 3, 4 and 8 |
| Settlement strategies (TASK-03) | E09 (VCG/Clarke), E04 (Shapley) | Shapley for coalition payouts, Clarke for truthful public-good decisions |
| Virtual Power Plant (EPIC-05) | E04 Shapley, E08 CNP, E14 Voting | The VPP as a CNP manager subcontracting to member prosumers, paid out by Shapley |
| Bilateral negotiation | E07 Zeuthen | Monotonic concession. The utility functions become price/energy utilities |
| Demand response (EPIC-11) | E08 CNP, E01 reactive rules | DR event = CFP with a reply-by deadline |
| Policy/AI agents (EPIC-03) | E01, E02, E15, E16 | Reactive vs. BDI vs. learning baselines to compare against the LLM policy |
| Grid modelling (EPIC-06) | E06 broker, Pattern 6 | The grid as an agent vs. a shared model |
| Dynamic world composition (EPIC-13) | E06 (`Add` between `Start`/`Continue`), Skynet (agents creating agents) | Runtime `Add`/`Remove` is supported. New agents set up on the next turn |
| Observability/analytics (EPIC-12) | E11 `WorldEnvironment` | `TurnFinished` → metrics sink |
| Experiment runner (TASK-12) | E09 back-to-back envs, E30 benchmarks | Seeded, sequential, parameter sweeps |
