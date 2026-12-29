# Energy Agents and the Energy Option Model (EOM)

Research notes from a review of the **Agent.HyGrid / Energy Agents** toolchain and the **Energy
Option Model**, carried out in December 2026 to find ideas for this project. Sources: the public
repository [`enflexit/energyagents`](https://github.com/enflexit/energyagents) (cloned at commit
`68bec6b`, 20 Aug 2026), the EOM paper (Derksen & Unland, 2016) and the publications listed at the
end.

**Bottom line:** we don't adopt the software. It's a large Java/JADE toolchain, and the EOM core is
closed source. Its **ideas** are useful background; the option model itself is on the
[ideas list](../backlog.md#ideas-and-extensions), not on the roadmap:

1. a small option model per component ("EOM-lite");
2. an **options → decision** coordination protocol per tick;
3. pluggable evaluation strategies, starting from a baseline;
4. aggregation as a system of systems.

They are listed under [Ideas we adopt](#5-ideas-we-adopt).

---

## 1. Background

- **Agent.HyGrid** was a German research project funded by the Federal Ministry for Economic
  Affairs. It was run by the University of Duisburg-Essen with EnFlex.IT and completed in January
    2019. It built agent-based **active management of low-voltage distribution grids**, from
  simulation to a field test. A follow-up project, InSekt, extended it to medium-voltage and
  district-heating networks.
- **The toolchain has three layers:**
    1. **Agent.Workbench (AWB)**: a multi-agent platform on top of **JADE** (FIPA-compliant Java
       agents). [EnFlexIT/AgentWorkbench](https://github.com/EnFlexIT/AgentWorkbench), LGPL-2.1,
       v3.0.0 (Nov 2025, Java 21), actively maintained.
    2. **Energy Option Model (EOM)**: a standard description of what an energy system *can* do.
    3. **Energy Agents** (the "HyGrid feature", this repository): one agent per energy system /
       grid component.

## 2. What is in the repository

About 700 Java files in OSGi bundles under `eclipseProjects/de.enflexit.ea/bundles/`:

| Bundle(s) | Content |
|---|---|
| `core` | `AbstractEnergyAgent` (base agent), IO abstraction, real-time control, planning dispatcher, monitoring |
| `core.simulation` | Simulation manager, **central decision process**, discrete and continuous time models |
| `core.aggregation` | Aggregation of systems, sub-networks, network calculation |
| `core.centralExecutiveAgent` | Platform-wide coordination, proxies, live monitoring |
| `core.blackboard`, `core.dataModel`, `core.configuration(.eom)` | Shared state, data model, EOM configuration |
| `electricity.*` | Power-flow calculation and estimation, transformer, sensor |
| `topologies` | Grid topologies, including a **pandapower** importer (updated Aug 2026) |
| `prosumer`, `deployment`, `ops`, `ui`, `dashboard` | Prosumer agent, deployment to devices, operations, GUIs |

Things to know:

- **The EOM core library (`de.enflexit.eom.core`) is not open source.** It is not in this
  repository or in any public EnFlexIT repository; the code only *uses* it (about 500 imports from
  `energy.*` / `energygroup.*`). Its concepts here were reconstructed from a complete model file
  (`de.enflexit.ea.electricity.transformer/EOM-INF/TransformerBaseModel.xml`), from how the code
  calls it, and from the 2016 paper.
- **The documentation is thin.** The wiki pages are mostly stubs, and `samples.eom` is empty.
- **The repository has no licence file.** Treat it as reading material: we take ideas, never code.
- **The paper states the EOM "was registered for a patent" (2016, grant pending at the time).**
  Studying and citing the concepts is normal academic practice. Before building a close,
  general-purpose replica of the EOM, check the patent's status or ask the authors. This is a flag,
  not legal advice.

## 3. The Energy Option Model

The EOM separates **what a system can do** (the model) from **what it should do** (a pluggable
strategy). It starts from a system boundary and energy conservation (first law of
thermodynamics).

### 3.1 Model elements

| Concept | Meaning | Example: a home battery |
|---|---|---|
| **TechnicalSystem** | One energy conversion process with its boundary | The battery |
| **TechnicalInterface** | An energy connection: carrier (electricity, heat, gas, …), direction, domain data (AC, voltage, phase) | One AC connection |
| **TechnicalInterfaceConfiguration** | Alternative ways to connect or run the system | Slow vs fast charging; washing-machine programs |
| **Operating states** (graph vertices) | Modes, each with energy flows per interface (constant, empirical or calculated), a duration, and min/max dwell time | `Idle`, `Charge` (+3.5 kW), `Discharge` (−3.5 kW) |
| **State transitions** (graph edges) | Which state may follow which; a self-loop repeats a state | `Charge ↔ Idle ↔ Discharge` |
| **System variables** | Static information, measurements, controllable set points, end-user set points, environment information (forecasts) | State of charge, "full by 06:00" |
| **Storage** | Capacity attached to an interface | 20 kWh |
| **Cost / utility model** | (a) a function per energy carrier × direction, (b) custom cost classes added on top | Buy price for import, feed-in for export, battery wear |
| **Evaluation strategy** | Produces a **schedule**: the system's states over a time window | Greedy, price-aware, optimal |
| **TechnicalSystemGroup** | Aggregation ("system of systems"): the group is itself a technical system; interfaces and storage add up | A VPP; a house = PV + battery + load |

The XML model (`TransformerBaseModel.xml`) shows the persisted structure: `TechnicalSystem` →
`InterfaceConfigurations` → `TechnicalInterfaces` + `SystemStates` (with `Flows`, `Duration`,
`StateTransitions`) → `SystemVariables` → `EvaluationSettings` (initial state, cost models,
evaluation strategy classes).

### 3.2 How decisions are made

- **Differences Graph.** Each unique, discretised system state (time, configuration, operating
  state, set points, storage level) is a vertex. Each edge is the change to a possible next state:
  energy flows, amounts, losses and costs.
- **An evaluation walks the graph.** From the current evaluated state
  (`TechnicalSystemStateEvaluation`), list every allowed next step, pick one, advance time, repeat
  until the end of the window or a target state (e.g. "battery full at 06:00"). The chosen path
  **is the schedule**. `TransformerControlStrategyRT` in the repo is exactly this loop. Graph
  algorithms (e.g. Dijkstra) can optimise the path.
- **Strategies are pluggable,** and several can run **in parallel**. The agent compares the
  resulting schedules and keeps the best. The authors compare this to BDI deliberation.
- **Build a "regular behaviour" baseline first.** In the paper's EV example, greedy charging was
  compared with price-aware charging (−27% cost). Only against such a baseline can smarter
  strategies be judged.
- **Time resolution is a trade-off.** Fine steps suit real-time control but make planning
  expensive: every step means resolving all possible next states. The paper reports 0.13 s for 1 EV
  and 37.7 s for 200 EVs in an aggregation.

### 3.3 Three ways to use it, from the paper

1. **Local:** an agent plans its own system.
2. **Central:** an aggregator holds its members' models, evaluates the group and sends each member
   its schedule (today's VPPs).
3. **Decentralised, turn-based:** agents take turns. Each receives the summed schedule of all
   previous agents, plans its own system against it, and forwards the new sum. This is
   naturally a **turn-based message protocol**, which matches ActressMAS.

## 4. Patterns in the Energy Agents code

| Pattern | Where | What it does |
|---|---|---|
| **Options → central decision** | `core.simulation/.../AbstractCentralDecisionProcess`, `DiscreteSimulationStepCentralDecision` | Each time step, every agent registers its **possible next states** (evaluated, with flows and costs) as its "systems variability". A pluggable decision process picks **one per agent**; the shipped example picks randomly. The step can repeat as `Iteration` (decide, re-check, e.g. after a grid calculation) until it is declared `Final`. |
| **Aggregation** | `core.aggregation` | Collects member schedules and states, runs network calculations per sub-network |
| **Energy Agent anatomy** | `AbstractEnergyAgent` | Internal data model (observable), swappable IO (`getIOSimulated()` / `getIOReal()`) for simulation, testbed or real device, a real-time control loop, a planning dispatcher, monitoring and logging |
| **Planning dispatcher** | `core/planning` | Registers named planners (strategy classes) per use case (demand response, local market, VPP) and runs them over a window |
| **Discrete vs continuous time** | `TimeModelDiscrete`, `TimeModelContinuous` | Both supported by the simulation manager |

## 5. Ideas we adopt

These are proposals for this project; none is implemented yet. They keep the current principles:
ActressMAS, separate component agents, deterministic turn-based runs.

### 5.1 An option model per component ("EOM-lite")

A small typed C# model, not the full EOM standard.

**Model:**

- operating states, each with its power or energy per tick;
- allowed transitions with min/max dwell time;
- storage limits (capacity, efficiencies);
- a cost function per direction (buy vs feed-in).

**Each component exposes its options for the next tick:**

| Component | Options |
|---|---|
| Battery | `Idle`, `Charge(x)`, `Discharge(x)`, within limits |
| Generator | `Produce`, optionally `Curtail(x)` |
| Load | `Fixed`, optionally `Shift(x)` (demand response, later) |

This replaces the hard-coded "battery first, then grid" rule with explicit, comparable options.

### 5.2 "Options → decision" as the per-tick protocol

**Today:** each prosumer settles its own tick.

**Proposed:**

1. Each prosumer combines its components' options into **household options for the tick**, each
   with its grid exchange and cost. For example: *idle → import 2.0 kWh*, *discharge → import 0*,
   *charge from grid → import 5.5*.
2. It sends them to a coordinator (grid, market, VPP, or itself for local control).
3. The coordinator **decides**, and prosumers and components apply the decision.

**Why it matters for the thesis:** the option model stays the same while the **decision process is
swapped**:

- local greedy rule (the baseline);
- price-signal response;
- auction or market clearing;
- central optimum;
- LLM-based agent.

That is exactly the proposal's matrix of agent architectures × coordination mechanisms, compared
fairly: same households, same options, different mechanism.

**How it maps onto ActressMAS:** options go out in one turn and the decision arrives in the next.
The EOM's `Iteration` / `Final` becomes **several turns per tick**: decide, check (e.g. against a
grid limit), possibly decide again, then finalise. How many
rounds a tick may take is part of the open [VPP protocol](../backlog.md#vpp-protocol) decision.

### 5.3 Pluggable evaluation strategies, baseline first

- The current behaviour becomes the **baseline strategy**, and must reproduce today's results
  exactly.
- Price-aware, forecast-based and optimal strategies are measured against it.
- Several strategies can run side by side, with the best schedule kept (EOM's BDI-like
  deliberation).
- If an LLM policy comes back, it is one strategy among them, behind the same interface.

### 5.4 Aggregation as a system of systems

- A household (PV + battery + load) presents **one** combined option set.
- A **VPP agent** does the same for its members and can act as a bigger prosumer. This is the
  path to the VPP work and to coalitions, where revenue is shared with the Shapley value (see
  `docs/actressmas/03-patterns-and-examples.md`, E04).

### 5.5 Options as bids

An option set with costs is essentially a **bid curve**: "I can deliver 2 kWh at cost X, or 4 kWh
at cost Y". When auctions return:

- prosumers derive bids from their options;
- the auctioneer is one more decision process (5.2).

The paper cites **PowerMatcher** (Kok et al., 2005) as the classic market-based version of this
idea. Read it before redesigning auctions.

### 5.6 Turn-based decentralised planning (later)

The paper's decentralised mode (pass the summed schedule from agent to agent) is a natural
ActressMAS protocol. It is a candidate coordination mechanism for the comparison in 5.2.

## 6. What we don't adopt

- The Java / JADE / OSGi stack, the desktop GUI and deployment tooling.
- The full XML EOM standard and its general graph search at fine time resolution. The authors
  themselves note the cost.
- Grid power-flow calculation, for now. If network constraints are needed later, the pandapower
  route used by the repo, plus the Forest sur-Marque network data (see
  [datasets.md](datasets.md)), is the way in.
- The real-hardware IO layer (simulated vs real device). The project has no hardware.

## 7. Open questions before implementing

1. Where the decision happens first: the grid agent, or a separate market/coordinator agent? The
   prosumer deciding locally is the baseline.
2. How many options per household per tick (a few discrete levels vs continuous amounts)? Fewer
   keeps the protocol and the logs readable.
3. The turn budget per tick ([VPP protocol](../backlog.md#vpp-protocol)): a fixed number of iterations, or "until no agent changes its
   choice"?
4. Message format for option sets: this is where typed `record` payloads ([VPP protocol](../backlog.md#vpp-protocol))
   would pay off.

## References

- Derksen, C., Unland, R. (2016). *The EOM: An Adaptive Energy Option, State and Assessment Model
  for Open Hybrid Energy Systems.* Proceedings of FedCSIS 2016, pp. 1507–1515.
  doi:10.15439/2016F392. [PDF](https://annals-csis.org/Volume_8/pliks/392.pdf)
- Derksen, C., Linnenberg, T., Unland, R., Fay, A. (2015). *Structure and classification of unified
  energy agents as a base for the systematic development of future energy grids.* Engineering
  Applications of Artificial Intelligence. doi:10.1016/j.engappai.2014.10.005
- Derksen, C., Linnenberg, T., Unland, R., Fay, A. (2013). *Unified Energy Agents as a Base for the
  Systematic Development of Future Energy Grids.* MATES 2013, LNCS 8076, pp. 236–249.
- Kok, J. K., Warmer, C. J., Kamphuis, I. G. (2005). *PowerMatcher: Multiagent Control in the
  Electricity Infrastructure.* AAMAS 2005, pp. 75–82.
- Repositories: [enflexit/energyagents](https://github.com/enflexit/energyagents),
  [EnFlexIT/AgentWorkbench](https://github.com/EnFlexIT/AgentWorkbench).
- Project: [Agent.HyGrid](https://www.agent-hygrid.net/en/welcome/).
