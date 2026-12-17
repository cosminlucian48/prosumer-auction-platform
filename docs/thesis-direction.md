# Thesis direction: a multi-agent virtual power plant of household prosumers

**Status:** chosen on 2026-12-17 as the working direction for the master's dissertation. It may be
refined as the work progresses; record major changes here.

**Working title:** *A multi-agent virtual power plant of household prosumers: coordinating
small-scale flexibility for market value and grid congestion.*

**Constraints:**
- Built on **ActressMAS** (the vendored v3.1 source in `lib/ActressMas/`).
- AI is **optional**: a pluggable part, not a dependency (see [section 6](#6-where-ai-fits-optional)).
- A visual demo is **nice to have** (see [section 9](#9-visual-demo-optional)).

---

## 1. The idea in one paragraph

Many households now own flexible devices: home batteries, PV, EVs, heat pumps. Each is too small
to matter on its own. A **virtual power plant (VPP)** bundles them and acts towards markets and
grid operators as one larger plant. This thesis builds a VPP as a **multi-agent system**:
- household agents describe what their devices *could* do (their **options**);
- a VPP agent coordinates them to earn **market value**;
- a grid-operator agent asks for flexibility when the local transformer is **congested**.

The thesis compares **coordination mechanisms** inside the VPP, ways to resolve the **market vs
grid conflict**, and ways to **share revenue fairly**, all on the same households and the same data.

## 2. Motivation

- **Small assets are becoming grid resources.** Coordination, not generation, is now the hard
  problem.
- **Europe is building the rules.** ACER submitted a proposal for an EU **Network Code on Demand
  Response** in March 2025; it covers demand response in all markets and local services such as
  congestion management by distribution grid operators (not yet adopted as of June 2026). Member
  states must complete **national flexibility needs assessments by July 2026**.
- **Germany's redispatch is moving towards small assets.**
  - **Redispatch 2.0** (since October 2021) brings plants and storage of **≥100 kW** into
    congestion management, on a cost basis.
  - A market-based **"Redispatch 3.0"** for assets **below 100 kW** (household PV, batteries, EVs),
    offered **through aggregators**, is being discussed. Its enactment wasn't confirmed at the time
    of writing.
  - Open problems named in that discussion: determining and verifying the flexibility of small
    assets, and coordinating many of them. That is exactly a VPP of small prosumers.
- **Aggregators and grid operators compete for the same flexibility.** An aggregator selling home
  batteries on the market can clash with the grid operator's congestion management. Local
  flexibility markets (GOPACS, Piclo, NODES, …) are emerging but are poorly integrated with
  wholesale markets.
- **AI in VPPs today is mostly forecasting and optimisation.** Examples are automated bidding
  (reported for Next Kraftwerke) and machine learning including reinforcement learning for
  household assets (reported for Octopus/Kraken). No evidence was found of autonomous LLM agents
  running real VPPs.

## 3. Research questions

**Main question:** *How should a VPP coordinate many small prosumers so that it earns market value
while also helping the grid operator manage congestion, and how do different coordination
mechanisms compare on revenue, grid safety and fairness towards households?*

**Sub-questions:**

1. **Coordination inside the VPP.** How do central optimisation, internal bidding and decentralised
   coordination compare on value, on messages exchanged, and on scalability?
2. **Market vs grid.** How much market value does the VPP give up under different
   congestion-coordination schemes, and which scheme balances both goals best?
3. **Fairness.** Who provides the flexibility, who bears the cost of congestion, and how should
   revenue be shared (equal, proportional, Shapley value)? Can households gain by misreporting
   their options?
4. **(Optional) AI.** Does an AI-based bidding or dispatch strategy improve on classical
   strategies, and at what cost in reproducibility and transparency?

## 4. Scope

| In scope | Out of scope (for now) |
|---|---|
| Households with load, PV, battery; EVs as a later extension | Real hardware, real-time control |
| One VPP, one grid operator, one transformer limit | Power flow, voltages, multi-level grids |
| A simple market: a price series plus grid-operator flexibility requests | Detailed market-clearing rules of real exchanges |
| Deterministic, reproducible simulations (one day, then multi-day) | Live trading, forecasting models trained on large data |
| Comparison of mechanisms against baselines | A production-grade VPP |

## 5. System design

### 5.1 Agents

| Agent | Role | Status |
|---|---|---|
| **Household** (`ProsumerAgent`) | Collects its components' options; offers household options to the VPP; applies the VPP's decision; settles the remainder with the grid | Exists (simplified); option logic to add |
| **Components** (load, PV, battery agents) | Each describes its own options per tick and executes its part of the decision | Exist as separate agents; options to add |
| **VPP / aggregator** | Collects options, decides what to sell and to whom, dispatches members, shares revenue | **New** |
| **Grid operator** (DSO) | Watches aggregated load against a transformer limit; issues flexibility requests (green / yellow / red) | **New**, evolves from today's `GridAgent` |
| **Market** | Provides prices (energy price, feed-in, price for congestion flexibility) | **New**, starts as a price series |
| **Tick** | Simulation clock, one tick per 15-minute slot | Exists |

### 5.2 The option model (from the Energy Option Model and S2)

Each component describes **what it can do in the next tick**, not what it will do. The idea comes
from the Energy Option Model ([research/energy-agents-and-eom.md](research/energy-agents-and-eom.md)).
The vocabulary follows the European **S2 standard** (EN 50491-12-2:2022), the industry counterpart
of the same idea:

| Component | S2-style control type | Options per tick |
|---|---|---|
| Battery | Fill rate (storage level, charge and discharge limits, efficiencies) | Idle, charge x, discharge x |
| PV | Power profile, curtailable | Produce, curtail x |
| Load | Fixed profile; later shiftable | Fixed (later: shift x) |
| EV (later) | Fill rate with availability window and target charge | Idle, charge x |

A household combines its components' options into **household options**, each with its grid
exchange and its cost or value.

### 5.3 Per-tick protocol: options → decision

1. **Tick:** components read data and compute their options.
2. **Options:** households send their options to the VPP.
3. **Decision:** the VPP chooses per household (and what to offer on the market).
4. **Grid check:** the grid operator checks the aggregated result against the transformer limit and
   may issue a flexibility request.
5. **Iteration:** if the grid operator's request changes the picture, the VPP decides again
   (bounded number of rounds).
6. **Final:** households and components apply the decision; energy and money are settled.

This uses several ActressMAS turns per tick, the EOM's "iteration until final" idea. Two open
decisions follow (see [actressmas/open-decisions.md](actressmas/open-decisions.md)):
- **D4:** the turns per tick, and seeding.
- **D5:** the message format; option sets strongly favour typed records.

### 5.4 Mechanisms to compare

| Dimension | Variants |
|---|---|
| **Coordination inside the VPP** | (a) baseline: each household acts alone, no VPP; (b) central optimisation by the VPP; (c) internal bidding: households send bid curves, the VPP clears them (PowerMatcher-style); (d) decentralised: households adjust in turns to a shared aggregate schedule |
| **Market vs grid conflict** | (a) grid operator always wins; (b) grid capacity allocated using the VPP's bids; (c) reactive local flexibility market (the grid operator buys flexibility after the market decision); (d) negotiation between VPP and grid operator |
| **Revenue and burden sharing** | Equal, proportional to delivered flexibility, Shapley value (approximate for large groups); optionally households trying to misreport |

## 6. Where AI fits (optional)

AI is one more **pluggable strategy** behind the same interfaces, so it can be added late or left
out without changing the rest:

- **AI bidding / dispatch strategy for the VPP agent**, for example a learned or LLM-based policy,
  compared with the classical strategies on identical scenarios. Learned strategies need
  multi-day data.
- **LLM as household interface** (safer framing). The LLM turns household preferences ("car full
  by 7, house at 21 °C, the dishwasher can wait") into structured constraints, the EOM's
  "end-user set points". A validator checks them before use. Afterwards the LLM explains the
  decisions. Related work: constraint extraction from preferences (arXiv 2503.21360), LLM
  interfaces for home energy management (arXiv 2501.07919, 2510.26603, 2607.04569), and the
  planner-plus-validator pattern of Grid-Agent (arXiv 2508.05702). Explaining decisions back to the
  household is a gap in the work found.

**Rule:** LLM calls stay outside the turn loop (configuration or planning time) or are recorded, so
experiments remain reproducible.

## 7. Experiments

**Baselines:**
- **No coordination:** each household alone, battery first, then grid. This is today's behaviour.
- **Central optimum:** an upper bound for what coordination can achieve.

**Scenarios:**
- normal day;
- congested evening (tight transformer limit, many EVs);
- price spike;
- "cut the grid" stress test (optional).

**Metrics:**

| Group | Metrics |
|---|---|
| Value | VPP market revenue, household bills, total system cost |
| Grid | Congestion hours, peak import, energy above the limit, flexibility requested vs delivered |
| Fairness | Distribution of cost and revenue (Gini, Jain's index), who provides flexibility |
| Coordination cost | Messages per tick, turns per tick, run time |
| Strategic robustness (optional) | Gain from misreporting under each mechanism |

## 8. Data

Details and provenance: [research/datasets.md](research/datasets.md).

- **Households:** GECAD energy community dataset (Zenodo, CC BY 4.0). 250 households with 15-minute
  load and PV, battery specs for ~150 households, PV for ~200, two EVs each (EV specs from v1.5).
- **Must fix first:**
  - load and PV are **kW**, so they must be converted to kWh per tick (× 0.25);
  - use the dataset's real **feed-in price** (0.045 €/kWh) and both retail tariffs;
  - take each household's real battery and PV allocation.
- **Prices for the VPP's market:** the retail tariff to start; later day-ahead prices (OMIE for
  Iberia or ENTSO-E), stated as a modelling assumption.
- **Multi-day runs** (needed for learning strategies): a second source such as Ausgrid Solar Home,
  or the RWTH Aachen dynamic-price series. These are options listed in the datasets note.

## 9. Visual demo (optional)

The goal is to make the agents' coordination understandable at a glance.

**Concept:**
1. **Street map:** houses coloured by state (importing, exporting, charging), battery-level rings,
   and a transformer gauge turning green, yellow or red.
2. **VPP control room:** flexibility available vs sold vs delivered, the market price, the grid
   operator's requests.
3. **Message flow:** animated options → decision → dispatch between agents, which shows the MAS
   part.
4. **Replay timeline:** scrub through the day; switch mechanism to compare outcomes.
5. **What-if buttons:** cut the grid, double the EVs, drop messages.

**Architecture:** the simulation writes an **event log** (states, messages and decisions per tick)
to a file; a static web page **replays** it. Runs are deterministic, so replays are exact. The demo
needs no live connection and can't affect experiments.

**Similar work found:**
- Interreg CoPower's online community-VPP demonstration;
- Next Kraftwerke's interactive VPP explainer;
- TU Delft's Illuminator teaching tool;
- a dashboard for multi-agent EV-charging simulations (arXiv 2506.20400).

No map-first demo with autonomous prosumer agents was found.

## 10. Build order

Each step keeps the simulation working and documented. Today's behaviour becomes the baseline.

| # | Step | Done when |
|---|---|---|
| 1 | ✅ **Data correctness** (done 2026-12-17): kW→kWh, real feed-in price, both tariffs, real PV/battery allocation with power limits; all 250 households from the dataset | A 250-household day runs with plausible totals (~24.5 kWh per household) and matches `tools/reference_model.py` exactly |
| 2 | **Results output:** per-tick and per-run metrics plus an event log (CSV/JSON) | Two runs can be compared from files |
| 3 | **Option model** for battery, PV, load; a baseline strategy that reproduces today's results exactly | Identical totals before and after |
| 4 | **VPP agent and the options → decision protocol** (settle D4 turns per tick, D5 message format) | The VPP dispatches households via options |
| 5 | **Grid-operator agent** with transformer limit and flexibility requests | Congestion is detected and requests flow |
| 6 | **Mechanisms:** VPP coordination variants, market-vs-grid schemes, revenue sharing | All variants selectable by configuration |
| 7 | **Experiments and analysis:** scenarios × mechanisms, against both baselines | Results tables and charts for the thesis |
| 8 | *(Optional)* AI strategy and/or LLM household interface | Compared under the same scenarios |
| 9 | *(Optional)* Replay demo from the event log | The demo replays a recorded run |

## 11. Risks

| Risk | Mitigation |
|---|---|
| Scope creep (too many mechanisms) | Fix the minimum set: baseline, central optimum, one bidding mechanism, one conflict scheme; add more only when these work |
| One day of data limits conclusions | Start with one day for mechanisms; add a multi-day source before learning strategies |
| Central optimisation becomes complex | Start with a greedy or heuristic optimum; an exact optimum only if needed |
| Shapley value is exponential | Small coalitions, or sampling-based approximation |
| AI adds cost and non-reproducibility | Optional, pluggable, recorded; never a dependency of the core results |

## References

**VPPs, redispatch and policy**
- ACER, [Recommendation 01/2025 on the Network Code on Demand Response](https://www.acer.europa.eu/sites/default/files/documents/Recommendations/ACER_Recommendation_01-2025_Demand_Response_Network_Code.pdf);
  CIGRE Electra (June 2026), [From fragmentation to coordination](https://electra.cigre.org/346-june-2026/one-grid/from-fragmentation-to-coordination-how-the-network-code-on-demand-response-reshapes-demand-side-flexibility-in-europe)
- ACER, [EU-wide methodology to assess national flexibility needs](https://www.acer.europa.eu/news/acer-approves-eu-wide-methodology-assess-national-electricity-flexibility-needs)
- Ofgem, [Case study: Germany Redispatch 2.0](https://ofgem.gov.uk/publications/case-study-germany-redispatch-20);
  Vattenfall, [Redispatch 2.0](https://energysales.vattenfall.de/en/renewables/redispatch-2-0);
  Univ. Bayreuth, [DEER Whitepaper 2024 (Redispatch 3.0)](https://epub.uni-bayreuth.de/7694/1/DEER_Whitepaper_2024_Final.pdf);
  Fraunhofer CINES, [Redispatch](https://www.cines.fraunhofer.de/en/projects/redispatch.html)
- [AI-Driven Virtual Power Plants: A Comprehensive Review, Energies 2026](https://doi.org/10.3390/en19041084)
- Fraunhofer IEE, [EnergyConnect VPP](https://www.iee.fraunhofer.de/en/application-fields/energy-economics/energyconnect.html)

**Aggregators, grid operators and local flexibility markets**
- [TU Delft thesis: residential batteries and congestion management](https://repository.tudelft.nl/file/File_3d87021e-f305-4b38-99e6-46b38272d0b9?preview=1)
- [Papavasiliou: local flexibility platforms (DIW workshop, 2025)](https://www.diw.de/documents/dokumentenarchiv/17/diw_01.c.969305.de/20250702_localflexplatforms_usnodal_anthonypapavasiliou.pdf)
- [FLEXGRID, CIRED 2023](https://iris.polito.it/bitstream/11583/2985295/2/v_Submission_Full_paper_cired2023_%20FLEXGRID_Business%2c%20Regulatory%2c%20and%20Technica...rkets%20copia.pdf)
- [Market mechanism for grid-aware dispatch of aggregators (arXiv 2207.04528)](https://arxiv.org/pdf/2207.04528)

**Coordination and option models**
- Derksen & Unland (2016), *The EOM*, FedCSIS, doi:10.15439/2016F392; details in
  [research/energy-agents-and-eom.md](research/energy-agents-and-eom.md)
- Kok, Warmer & Kamphuis (2005), *PowerMatcher: Multiagent Control in the Electricity
  Infrastructure*, AAMAS
- S2: [EN 50491-12-2:2022](https://standards.iteh.ai/catalog/standards/clc/6c89cfc7-4f3c-429e-9c75-62307b1572ab/en-50491-12-2-2022),
  [S2 overview (OpenADR Users Conference)](https://www.openadr.org/assets/2_2_3_S2%20overview%20-%20OpenADR%20Users%20Conference.pdf)

**Fairness in flexibility allocation**
- [Fair Mechanisms for Smart Grid Congestion Management (TU Delft)](https://repository.tudelft.nl/record/uuid:bb3f0f87-ea66-4e75-b414-21425344248e);
  CWI publications [32687](https://ir.cwi.nl/pub/32687/32687D.pdf), [31746](https://ir.cwi.nl/pub/31746/31746.pdf)
- [Welfarist control design (arXiv 2606.23931)](https://arxiv.org/pdf/2606.23931)

**AI and LLM agents in energy**
- [Grid-Agent (arXiv 2508.05702)](https://arxiv.org/abs/2508.05702)
- [Behavioral Generative Agents for Power Dispatch and Auction (arXiv 2603.08477)](https://arxiv.org/abs/2603.08477)
- [From user preferences to optimization constraints using LLMs (arXiv 2503.21360)](https://arxiv.org/abs/2503.21360);
  [LLM interface for HEMS (arXiv 2501.07919)](https://arxiv.org/abs/2501.07919);
  [Agentic AI HEMS (arXiv 2510.26603)](https://arxiv.org/html/2510.26603v1);
  [LLMs for agentic home energy management (arXiv 2607.04569)](https://arxiv.org/abs/2607.04569)

**Demos**
- [Interreg CoPower: online community VPP demonstration](https://www.interreg-npa.eu/projects/copower/home/outputs-results/)
- [TU Delft: Illuminator](https://repository.tudelft.nl/record/uuid:4749f800-1b65-4dc9-8c19-279dc914ce89)
- [Dashboard for multi-agent simulation outputs (arXiv 2506.20400)](https://web3.arxiv.org/pdf/2506.20400)
