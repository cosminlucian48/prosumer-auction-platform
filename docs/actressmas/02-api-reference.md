# 02 — API Reference (ActressMAS 3.1)

Namespace: `ActressMas`. This is the complete public surface (from `ActressMas.xml` and the
source). The bundled `ActressMasManual.chm/.pdf` documents v3.0. Per its `readme.txt`, v3.1
has the same API except that `RunnableMas` was removed.

Also public but internal plumbing, not intended for use: `SocketServerLib.*`,
`AsyncClientServerLib.*`, `BasicClientServerLib.*` (a bundled third-party TCP socket library).

---

## `abstract class Agent`

### Properties

| Member | Notes |
|---|---|
| `string Name { get; set; }` | Set by `EnvironmentMas.Add`. Must be unique within the environment |
| `EnvironmentMas Environment { get; set; }` | Set by `Add`. **`null` inside the constructor** |
| `Dictionary<string,string> Observables` | Properties visible to other agents. Only used when observers set `UsingObservables` |
| `bool UsingObservables` | Default `false`. When `true`, `See(...)` is called before each act |

### Overridables (the agent's behaviour)

| Member | When it is called |
|---|---|
| `virtual void Setup()` | Once, on the agent's first turn. Also called **again after a Move** to a new container |
| `virtual void Act(Message message)` | Once per message in the queue, every turn the queue is non-empty |
| `virtual void ActDefault()` | On turns where the queue is empty when the agent runs |
| `virtual bool PerceptionFilter(Dictionary<string,string> observed)` | For each other agent with observables. Return `true` to perceive it. Default `false` |
| `virtual void See(List<ObservableAgent> observableAgents)` | Once per turn before `Act`/`ActDefault`, if `UsingObservables` |
| `virtual AgentState SaveState()` | Before a move. Return your `[Serializable]` `AgentState` subclass. Default `null` (moving then fails) |
| `virtual void LoadState(AgentState state)` | After arrival, before `Setup()` |

### Actions

| Member | Notes |
|---|---|
| `void Send(string receiver, string content, string conversationId = "")` | `receiver` may be `"name@container"` for remote |
| `void Send(string receiver, dynamic contentObj, string conversationId = "")` | Object payload goes into `Message.ContentObj`. **Throws for remote receivers**. Overloads are resolved at runtime: a `string` goes to `Content`, anything else to `ContentObj` |
| `void SendToMany(List<string> receivers, string/dynamic content, string conversationId = "")` | A loop over `Send` |
| `void Broadcast(string/dynamic content, bool includeSender = false, string conversationId = "")` | To **every** agent in the local environment, component/helper agents included |
| `void Stop()` | Removes this agent (`Environment.Remove(this)`) |
| `bool CanMove(string destination)` | Checks that there is a container, that the destination differs from the current one, and that it is in `AllContainers()` |
| `void Move(string destination)` | `SaveState()` + type + name, then removed locally and sent via the server |

## `class EnvironmentMas`

```csharp
public EnvironmentMas(int noTurns = 0, int delayAfterTurn = 0,
                      bool randomOrder = true, Random rand = null, bool parallel = true)
```

| Member | Notes |
|---|---|
| `void Add(Agent agent)` / `void Add(Agent agent, string name)` | Throws on a null or empty name or a duplicate name. Can be called while running |
| `void Remove(Agent agent)` | No-op for `null`. **Parallel mode:** throws if the agent is already gone (the `TryRemove` fails). **Sequential mode:** a second removal is a silent no-op |
| `void Remove(string agentName)` | **Throws `KeyNotFoundException`** if the name does not exist (indexer lookup) |
| `void Start()` | Blocking run of up to `noTurns` turns (0 = until no agents remain) |
| `void Continue(int noTurns = 0)` | Runs more turns after `Start()` returns. The turn index passed to `TurnFinished` restarts at 0 |
| `virtual void TurnFinished(int turn)` | Hook. Runs after every turn, 0-based |
| `virtual void SimulationFinished()` | Hook. Runs once at the end of `Start()`/`Continue()` |
| `void Send(Message message)` | Inject a message from outside, or forward one. Drops it silently if the receiver is unknown |
| `void SendRemote(string receiverContainer, Message message)` | Low-level. Prefer `Agent.Send("a@c", …)` |
| `List<string> AllAgents()` | Snapshot of the names |
| `List<string> FilteredAgents(string nameFragment)` | **Substring** match on names |
| `string RandomAgent()` / `RandomAgent(Random rand)` | v3.1 uses the environment's `rand` (v3.0 created a new `Random` on every call) |
| `int NoAgents` | Count |
| `Dictionary<string, dynamic> Memory` | Shared blackboard. Not thread-safe |
| `string ContainerName` | `""` when not running inside a connected container |
| `List<string> AllContainers()` | Throws `NullReferenceException` if no container is set |

## `[Serializable] class Message`

| Member | Notes |
|---|---|
| `Message()`; `Message(sender, receiver, string content[, conversationId])`; `Message(sender, receiver, dynamic contentObj[, conversationId])` | |
| `string Sender`, `Receiver`, `Content`, `ConversationId` | Remote senders show up as `"name@container"`, so you can reply to `message.Sender` directly |
| `dynamic ContentObj` | Cast it or pattern-match it: `if (m.ContentObj is Bid b) …` |
| `string Format()` | `"[Sender -> Receiver]: Content"`. Does not show `ContentObj` |
| `void Parse(out string action, out List<string> parameters)` | Splits `Content` on whitespace: first token is the action, the rest are parameters. Uses `Split()` without removing empty entries, so a double space produces an empty parameter |
| `void Parse(out string action, out string parameters)` | Parameters re-joined with single spaces |
| `void Parse1P(out string action, out string parameter)` | Exactly one parameter. **Throws** if there is none |

`Parse*` throw `NullReferenceException` when `Content` is `null`, which happens for `ContentObj` messages.
Check `message.ContentObj != null` first when an agent receives both kinds.

## `class ObservableAgent`

`Dictionary<string,string> Observed`, a **copy** of the observed agent's `Observables` taken when `See` is called.

## `[Serializable] abstract class AgentState`

`Type AgentType`, `string Name` (both set by the framework). Subclass it, add public
serialisable fields, and mark the subclass `[Serializable]`. It acts as the memento for `Move`.

## Distribution types

| Type | Members |
|---|---|
| `Server` | `Server(int port, int pingMs)`, `Start()`, `Stop()`, `event NewTextEventHandler NewText` (log lines, `"Containers:\n…"` listings) |
| `Container` | `Container(string serverIP, int serverPort, string name)` (no spaces in the name), `Start()` (connect and register), `RunMas(EnvironmentMas env)` (starts `env.Start()` on a new thread), `Stop()`, `string Name`, `List<string> AllContainers()`, `event NewText` |
| `NewTextEventArgs` / `NewTextEventHandler` | `string Text` |
| `Info` | `static readonly string Version` |

## Removed or renamed across versions (to avoid outdated snippets)

| Old | Now |
|---|---|
| v2.x `ConcurrentAgent`, `TurnBasedAgent`, `ConcurrentEnvironment`, `TurnBasedEnvironment`, `Environment` | v3.x has a single `Agent` and `EnvironmentMas` with a `parallel` flag |
| v2.x `Act(Queue<Message>)` for turn-based agents | `Act(Message)` per message |
| v3.0 `RunnableMas` + `Container.RunMas(env, mas)` | v3.1 `Container.RunMas(env)` (populate `env` first) |
| Paper and manual: "observables can be any object" | Typed as `Dictionary<string,string>` |
