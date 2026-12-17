# Dissertation Direction — Review & Proposal (rev. 2, September 2026)

> **Revision 2 (2026-09-24)** incorporates your answers: a master's thesis in **4–5 months**;
> **MAS is the focus** (the supervisor is a MAS professor) with AI as the differentiator; energy
> is the application domain (you work in the sector, and it is hot in 2026); **no mandatory
> dataset or country framing**; LLMs via **free-tier APIs and local models**.
>
> Nothing in the code or `tasks/` has been changed. If you adopt a direction, the backlog
> (`tasks/EPIC-*`), `docs/actressmas/open-decisions.md`, `CLAUDE.md` and the `actressmas` skill
> should be updated to match.

---

## TL;DR

- **Main shift from rev. 1:** the thesis contribution should be a **MAS contribution**
  (agent architectures × interaction protocols × incentives), with the energy community as a
  realistic, topical *testbed*, and not an energy-systems study that happens to use agents.
- **Recommended thesis:**
  **"Classical vs. LLM-Based Agents Coordinating a Prosumer Energy Community: Protocols,
  Coalitions and Incentives"** (working title).
  The core is an **experimental matrix**: *agent architectures* (reactive, deliberative/BDI,
  LLM-based, hybrid) × *coordination mechanisms* (market / double auction, negotiation,
  coalition formation with Shapley allocation). Outcomes are measured with MAS criteria:
  social welfare vs. a centralised optimum, fairness, **stability** (does anyone want to
  leave?), **individual rationality**, **truthfulness/manipulability**, and communication and
  computation cost.
- **Why this is hot in 2026:** "agentic AI" and **LLM-based multi-agent systems** are the
  dominant AI topic. 2026 papers are only now asking whether LLM agents negotiate rationally,
  form stable coalitions, or stay truthful. For example, a May 2026 benchmark found simple
  heuristic code agents beating most LLMs at bidding and bargaining. Meanwhile energy
  communities and energy sharing became EU law in 2026. **Nobody has run this comparison
  inside a transparent, message-passing MAS in an energy setting.** That is your gap.
- **ActressMAS contribution:** a small, reusable **`LlmAgent` extension** for ActressMAS, with
  LLM calls that span several turns without blocking the turn barrier, deterministic
  guardrails, and record/replay for reproducibility. A MAS professor will value this, and the
  project needs it anyway.
- **Energy realism stays, cheaply:** households with PV, batteries and EVs, real tariffs,
  15-min slots, and your map UI with live controls (add/remove agents, weather, switch
  mechanism, "cut the grid"). The dataset is a choice, not a constraint (§6).

---

## 1. Where the project stands (unchanged from rev. 1, condensed)

**Solid:** separate prosumer component agents (load/PV/battery) with a role registry;
the settlement chain (`ISettlementChannel`); the policy seam
(`IPolicyDecisionService`) with guardrails and a deterministic fallback, which matches the
2026 best practice of "LLM proposes, deterministic code disposes"; config, secrets, Docker
and Seq.

**Must fix, whatever the direction:**

1. **Inverted economics:** `GridSellPrice = GridBuyPrice × 2` pays exports at twice retail.
   Real feed-in is far *below* retail (e.g. €0.045 vs €0.107–0.234/kWh).
2. **Units:** the data is kW averaged over 15 min (kWh = kW/4), but the code sums the raw values.
3. **Time is wall-clock and not reproducible** (`TickAgent` background loop), and
   experiments are impossible to repeat (see `docs/actressmas/04-pitfalls.md` F2).
4. **The Dutch auction is non-functional** (not wired, WIP clearing, no buyer, no payment).
5. **Trivial LLM decision:** it only orders `[battery, grid]`, and the prompt hard-codes the answer.
6. Only 1 prosumer configured. No tests, no metrics, no UI/backend yet.
7. **Scope:** 13 epics and no research question.

---

## 2. The 2026 landscape, seen through a MAS lens

### 2.1 AI/MAS side: LLM-based agents in strategic multi-agent settings

- **Coalitions.** *Coalition Formation in LLM Agent Networks* (Apr 2026) grounds LLM coalition
  formation in **hedonic games**. LLM coalitions reached Nash-stable partitions in only
  **~73%** of 2,400 episodes, and their agents show bounded rationality.
- **Negotiation.** Several 2026 benchmarks (multi-party negotiation from real data, TERMS-Bench,
  *Counterparty Modeling is Not Strategy*, *Do LLM Agents Negotiate Rationally?* over A2A/MCP)
  report recurring failures: accepting dominated offers, inconsistent goals, and inferring
  the other side's preferences without using them strategically.
- **Bidding.** *Cattle Trade* (May 2026): **two heuristic code agents outperformed most of the
  tested LLMs** in bluffing, bidding and bargaining games. The failure modes include overbidding.
- **Cooperation.** *CoopEval* (Apr 2026) benchmarks mechanisms that sustain cooperation among
  LLM agents in social dilemmas.
- **Generative agent-based modelling (GABM).** LLM "generative agents" are increasingly used to
  simulate *human* household energy behaviour: ACM Sustainability Week 2026, BuildSys
  (*WattCouncil*), *Behavioral Generative Agents for Energy Operations*, and PV-adoption agents.
- **Energy-specific LLM agents.** LLM-enhanced MARL for P2P trading (IEEE TSG 2026), LLM policy
  agents for energy-poverty equity in P2P markets (Sept 2026), Grid-Agent and GridMind for grid
  operation. All of them are *hybrid*: an LLM plus solvers/validators.

**Gap for this thesis:** existing studies use either abstract games (with no domain) or
Python RL stacks (with no explicit agent protocols). A **controlled comparison of agent
architectures across classic MAS protocols (auction, negotiation, coalition formation), in an
energy community with real physical constraints, on an agent platform with explicit message
passing**, is new and testable within 4–5 months.

### 2.2 Energy side: why a prosumer community is the right testbed

- **EU energy sharing** became a legal right: the energy-sharing provisions of Directive
  2024/1711 had to be transposed by **17 July 2026**, Germany passed §42c EnWG, and the
  Commission launched a **Citizens Energy Package** on **10 March 2026**. How to *allocate*
  shared energy and money fairly is an open question, and exactly a MAS/mechanism-design question.
- **Romania:** 330,000+ prosumers (≈3.8 GW, May 2026). The new prosumer law has applied since
  **July 2026**. Energy-community rules are still being drafted, and a 2026 review names
  **fair allocation and settlement rules** as the bottleneck.
- **Solar surplus:** 1,223 negative-price hours across EU bidding zones in Q1 2026 (Spain 397,
  Portugal 222). This makes local coordination (sharing, batteries, EV timing) valuable, and it
  creates **herding / rebound** effects when every agent reacts to the same signal, which is
  classic MAS emergence.
- **Flexibility and EVs:** 28+ European DSOs buy local flexibility. The IEA's *Electricity 2026*
  stresses coordinated EV charging.
- **Resilience:** the ENTSO-E final report on the **April 2025 Iberian blackout** (Mar 2026)
  renewed interest in islanded community operation. It makes a strong demo scenario.

---

## 3. Candidate thesis ideas, re-scored for a MAS supervisor

Scores (★1–5): **MAS depth** · **AI angle** · **energy relevance 2026** · **feasible in 4–5 months** · **demo value**.

| # | Idea | MAS | AI | Energy | Feasible | Demo |
|---|---|---|---|---|---|---|
| **1** | **Architecture × Mechanism matrix** in a prosumer community (classical vs LLM agents across auction, negotiation, coalition) | ★★★★★ | ★★★★★ | ★★★★☆ | ★★★★☆ | ★★★★★ |
| 2 | **Coalition formation of prosumers into VPPs/sharing groups** (hedonic games, core/Nash stability, Shapley payoffs), classical vs LLM negotiators | ★★★★★ | ★★★★☆ | ★★★★☆ | ★★★★☆ | ★★★☆☆ |
| 3 | **Mechanism design and manipulation:** truthful sharing mechanisms; do LLM agents misreport or collude? | ★★★★★ | ★★★★☆ | ★★★☆☆ | ★★★☆☆ | ★★☆☆☆ |
| 4 | **Generative ABM:** LLM personas as realistic households responding to tariffs, DR and community rules | ★★★☆☆ | ★★★★★ | ★★★★☆ | ★★★☆☆ | ★★★★☆ |
| 5 | **Local flexibility market** (DSO ↔ aggregators ↔ households via Contract Net), baseline gaming | ★★★★☆ | ★★★☆☆ | ★★★★★ | ★★★☆☆ | ★★★★☆ |
| 6 | **Islanded community rationing** after a blackout (voting, fair division, CNP) | ★★★★☆ | ★★★☆☆ | ★★★★☆ | ★★★★★ | ★★★★★ |
| (rev. 1 A) | Energy-sharing mechanisms comparison (energy-first framing) | ★★★☆☆ | ★★★☆☆ | ★★★★★ | ★★★★☆ | ★★★★★ |

**Reading the table:**

- **Idea 1 is recommended.** It is the broadest *coherent* option: three textbook MAS
  interaction families, three or four agent architectures, one domain.
- **Ideas 2 and 3 are narrower, deeper versions of Idea 1.** Choose one of them if the
  supervisor prefers depth in cooperative game theory (2) or mechanism design (3) over
  breadth. Both reuse the same platform.
- **Idea 6** stays as a **scenario and demo** inside Idea 1. **Idea 4** is an optional
  stretch: LLM personas can make the "LLM agent" behave like a human household rather than a
  profit maximiser.
- **Idea 5** is only worth choosing if you want more power-systems/industry flavour. Your
  energy-company job may make it attractive (see questions).
- Rev. 1's "Idea A" becomes the **energy framing** of Idea 1 (the mechanisms it compared are
  the same protocols).

---

## 4. Recommended thesis (Idea 1) in detail

### 4.1 Working title and one-sentence pitch

**"Classical vs. LLM-Based Agents Coordinating a Prosumer Energy Community: Protocols,
Coalitions and Incentives"**

*Pitch:* using ActressMAS, we build an energy-community testbed where household agents with
PV, batteries and EVs coordinate through three families of MAS interaction protocols. We
compare reactive, deliberative, LLM-based and hybrid agent architectures on efficiency,
fairness, stability, rationality and cost.

### 4.2 Research questions

- **RQ1 — Protocols.** With classical agents, how do **market (periodic double auction)**,
  **negotiation (bilateral alternating offers / Zeuthen-style monotonic concession)** and
  **coalition formation with Shapley allocation** compare on social welfare (as a % of the
  centralised optimum), fairness, coalition stability, and communication cost (messages,
  turns to agreement)?
- **RQ2 — Architectures.** Inside each protocol, how do **LLM-based** and **hybrid**
  (LLM plans, deterministic executor) agents compare with **reactive** and
  **deliberative/BDI** agents? Measures: welfare, **individual-rationality violations**,
  **dominated actions**, protocol errors caught by guardrails, and cost (tokens, € or
  local-model time, latency in turns).
- **RQ3 — Incentives and robustness.** In **mixed populations** (e.g. 0/10/25/50% LLM or
  strategic agents), do the protocols stay robust? Do agents **misreport** (valuation or
  forecast) when it pays, do **stable coalitions** survive, and do price-reactive populations
  create **herding / rebound peaks**?
- **RQ4 (optional) — Explainability and resilience.** Can LLM agents explain their decisions
  usefully to humans (UI, qualitative), and which protocol best keeps critical loads served
  when the community is islanded?

### 4.3 Experimental matrix

| Agent architecture ↓ / Protocol → | Baseline (no coordination) | Double auction (market) | Bilateral negotiation | Coalition formation + Shapley |
|---|---|---|---|---|
| Reactive (rules, E01-style) | ✔ | ✔ | ✔ | ✔ |
| Deliberative (BDI or utility-optimising, E02-style) | ✔ | ✔ | ✔ | ✔ |
| LLM-based (LLM decides within guardrails) | ✔ | ✔ | ✔ | ✔ |
| Hybrid (LLM plans, deterministic executes) | ✔ | ✔ | ✔ | ✔ |
| **Centralised optimum** (LP, upper bound) | — | one number per scenario | | |

- **Population sizes:** classical agents scale to 250 households. LLM-heavy runs use about
  **20–50 households** (API limits and cost) or mixed populations (e.g. 25 LLM + 225 classical).
- **Scenarios:** sunny/cloudy day, ToU vs dynamic price (including negative-price hours), EV
  share, battery share. Blackout as a stress scenario.
- **Seeds:** N ≥ 10 per classical configuration. LLM configurations use temperature 0,
  repeated runs where affordable, and **recorded-response replay** for the rest.

### 4.4 Metrics (MAS-first, energy-grounded)

| Family | Metrics |
|---|---|
| Efficiency | Community cost (€), **welfare ratio vs centralised optimum** (a "price of anarchy"-style ratio), self-sufficiency % |
| Fairness | Gini / Jain index of savings, savings of households without PV, envy-freeness checks |
| Stability | Core violations or blocking coalitions (small N exact, larger N sampled), agents that would leave a coalition, Nash-stability rate |
| Rationality | Individual-rationality violations (worse off than no coordination), dominated offers accepted, contradictions across turns |
| Incentives | Gain from misreporting (tested by deviation experiments), bid shading vs valuation |
| Protocol cost | Messages per agreement, turns to agreement, failed or timed-out conversations |
| AI cost & safety | LLM calls, tokens, € or local seconds, latency in turns, guardrail interventions by reason code |
| Grid (light) | Peak import/export vs a transformer limit, export during negative-price slots |

### 4.5 Agents and protocols on ActressMAS

| Element | Design | ActressMAS basis |
|---|---|---|
| **Household agent** (evolves `ProsumerAgent`) | Holds preferences, private valuation and forecast, bill. Its *brain* is pluggable (reactive / BDI / LLM / hybrid) | Policy seam + settlement chain (existing) |
| Physical components | PV, load, battery, **EV** (arrival/departure, needed kWh) | Component agents (existing + EV) |
| **Market operator** | Periodic double auction per 15-min slot, prices bounded by [feed-in, retail] | E05 auctions, coordinator-last + reply counting |
| **Negotiation** | Bilateral alternating offers with deadline, Zeuthen-style risk-based concession as the classical baseline | E07 Zeuthen |
| **Coalition manager / broker** | Discovery (yellow pages), coalition proposals, Shapley payoffs (sampled for large N) | E06 broker, E04 Shapley |
| Grid / tariff agent | Retail, feed-in and dynamic prices, transformer limit | Evolve `EnergyMarketAgent` |
| Weather / scenario environment | Cloud factor, tariff switches, blackout; turn → slot clock; KPIs in `TurnFinished` | Patterns 5 and 9 in `docs/actressmas/03` |
| **Messages** | FIPA-inspired typed messages (`Cfp`, `Propose`, `Accept`, `Reject`, `Inform`), `ConversationId` per negotiation | E08 CNP message design |

### 4.6 The `LlmAgent` extension (a framework-level contribution)

Problem: ActressMAS turns are a barrier, so a synchronous LLM call stalls every agent
(see `docs/actressmas/04-pitfalls.md`). Proposed design:

1. **Asynchronous requests across turns.** In `Act`, the agent submits a request to an
   `ILlmGateway` and stores it as *pending*. The gateway completes it in the background. On a
   later turn the agent polls its **own** result queue (only the agent's thread touches the
   environment), then acts. This keeps the actor semantics.
2. **Latency modelled in turns.** In experiment mode a response is released exactly `d` turns
   after the request, regardless of wall-clock time. This makes runs **reproducible** even with
   real APIs, and "decision latency" becomes an experimental variable.
3. **Tools = agent actions.** The LLM gets function-calling tools like `propose(price, qty)`,
   `accept(offerId)`, `joinCoalition(id)` and `sendMessage(to, performative, content)`. Tool
   calls are validated by **deterministic guardrails** (physics, protocol state, price
   bounds) before becoming ActressMAS messages.
4. **Record/replay and caching.** Requests are keyed by a context hash. Recorded responses
   let you re-run the exact experiment for free (TASK-12 already plans context hashes).
5. **Provider-agnostic** via `Microsoft.Extensions.AI` (already in the project). Free-tier
   cloud APIs and local models sit behind the same interface.

This is a clean, describable contribution ("an LLM agent model for turn-based actor MAS")
and it is reusable beyond energy.

### 4.7 LLM providers (free tiers and local)

| Option | Use | Notes |
|---|---|---|
| **GitHub Models** (already configured) | Development, small experiments | Free with rate limits. Model choice varies |
| Other free tiers (e.g. Google Gemini API, Groq, OpenRouter free models, Mistral) | Extra capacity, model diversity (a cross-model comparison is itself a result) | **Limits change often, so check them when you start.** Keep everything behind `IChatClient` |
| **Local models via Ollama** (e.g. 7–14B Llama/Qwen/Mistral-class models) | Bulk runs, unlimited and reproducible | Speed depends on your machine (see questions). `Microsoft.Extensions.AI` supports Ollama |
| Replay mode | Final thesis figures | Zero cost, fully reproducible |

Budget rule of thumb: the LLM decides at **negotiation/plan points**, not every tick. For
example, 25 LLM households × ~10 decisions/day × 20 runs ≈ 5,000 calls, which is feasible on
free tiers plus local models.

### 4.8 Data (not mandatory, pick for convenience)

| Option | Pros | Cons |
|---|---|---|
| **`EC_EV_dataset.xlsx`** (already in repo) | 250 households: PV, 8 real battery models, **2 EVs each** with schedules, per-user ToU, feed-in, contracted power. Ready now | One day (96 slots). Portugal |
| Ausgrid Solar Home Electricity Data (Australia, public) | ~300 PV homes, 3 years, 30-min, seasons | No batteries/EVs. Australian tariffs |
| London Smart Meters (LCL, public) | ~5,500 homes, 2+ years, dynamic-tariff trial group | No PV. Older data (2011–14) |
| PVGIS (EU JRC, free) + synthetic loads | Any location (e.g. Iași/Bucharest), multi-year PV | Loads must be synthesised |
| Romanian day-ahead prices (OPCOM / ENTSO-E) | Real 2025–26 prices with negative hours | Needs a download/import step |

**Recommendation:** use **EC_EV** as the household/asset base (it covers everything the
protocols need). Add a **scenario generator** (cloud factor, ±noise, price profiles including a
real negative-price day) to create more "days". For a MAS thesis this is sufficient. State
the limitation. Optionally swap in Romanian prices for local relevance.

### 4.9 UI (your "play with it" goal, now tied to the RQs)

- **Map** (Leaflet/OSM): households as nodes, colour for net position, ring for battery SOC,
  EV icon, **edges for live trades, negotiations and coalition membership** (coalitions shown
  as coloured hulls). This *visualises the MAS*, not just the energy.
- **Panels:** protocol activity (open negotiations, auction clearing, coalition changes),
  KPIs (welfare ratio, fairness, stability), an **LLM decision feed with explanations**
  ("why did H17 leave coalition C3?").
- **Controls** (queued, applied at slot boundaries):
  - add/remove households
  - change a household's architecture (rule → LLM)
  - weather slider
  - switch protocol
  - tariff, including a negative-price day
  - cut the grid
  - speed
- **Stack:** ASP.NET Core + SignalR in-process. The front-end is **Blazor** (all C#) or React
  (see questions).

### 4.10 Plan (≈19 weeks)

| Weeks | Phase | Deliverable |
|---|---|---|
| 1–3 | **Foundation:** turn-driven clock, seeded sequential mode, fix economics/units, data loader (N households), typed FIPA-style messages, metrics CSV, centralised LP optimum (e.g. Google OR-Tools for .NET) | Baseline results. Related-work notes started |
| 4–7 | **Protocols with classical agents:** double auction, bilateral negotiation, coalition formation + Shapley. Reactive and BDI brains | **RQ1** results |
| 8–11 | **`LlmAgent` extension:** gateway, turn-latency model, tools, guardrails, record/replay, providers (GitHub Models + Ollama) | LLM and hybrid brains in all protocols |
| 12–14 | **Experiments:** architecture matrix, mixed populations, misreporting deviations, herding | **RQ2, RQ3** results |
| 11–15 (parallel) | **UI + scenarios:** API/SignalR, map, controls, blackout scenario | Demo, RQ4 (qualitative) |
| 15–19 | **Writing** (drafting starts in week 2) and buffer | Thesis |

**Cut order if time slips:** RQ4 → hybrid architecture → negotiation protocol (keep market +
coalition) → UI polish.

### 4.11 Thesis chapter sketch

1. Introduction (energy sharing 2026, agentic AI, research gap, RQs)
2. Background: MAS architectures (reactive, BDI, LLM-based), interaction protocols
   (auctions, negotiation, coalition formation, Shapley), energy communities
3. Related work: LLM agents in games and negotiation (2024–26), MAS for P2P energy
4. Platform: ActressMAS, testbed architecture, `LlmAgent` extension, guardrails, reproducibility
5. Protocols and agent models (formal definitions)
6. Experimental design (matrix, scenarios, metrics, statistics)
7. Results (RQ1–RQ3, RQ4 if kept)
8. Discussion (when to trust LLM agents, protocol design lessons, threats to validity)
9. Conclusion and future work

### 4.12 What happens to the current backlog (proposal, not applied)

| Existing | Fate |
|---|---|
| EPIC-02 modular prosumer, EPIC-03 policy seam | **Keep.** They become the pluggable *agent brain* layer |
| EPIC-04 auctions | **Refocus:** double auction only (+ negotiation and coalition protocols as new epics) |
| EPIC-05 VPP | **Becomes** coalition formation (coalitions = VPPs/sharing groups) |
| EPIC-06 grid, EPIC-07 live markets, EPIC-10 forecasting, EPIC-11 DR | **Shrink/drop:** transformer limit only, dataset/scenario prices, noisy "perfect" forecasts, EV flexibility replaces DR |
| EPIC-08/09 backend + UI, EPIC-12 metrics, EPIC-13 dynamic world | **Keep** (metrics first) |
| **New** | Turn clock + units/economics fix · typed protocol messages · `LlmAgent` extension · experiment runner with replay · centralised optimum |

### 4.13 What Idea 1 is built on: precedents and references

**Short answer: every building block has a precedent, and the combination is new.** Real laws
define the setting. Field pilots have already run the market design. MAS research has studied
each protocol on its own for energy. The 2024–26 LLM-agent literature shows why comparing
classical and LLM agents is an open question. What nobody has done yet is put **the same
households** through **all three protocol families** with **classical and LLM brains side by
side**, on an explicit message-passing agent platform. That is the thesis contribution.

#### A. Design element → precedent

| Thesis design element | Existing precedent (law / project / paper) | Refs |
|---|---|---|
| Setting: a renewable energy community whose members share energy | EU law on renewable energy communities (RED II Art. 22) and citizen energy communities (Dir. 2019/944 Art. 16). **Right to energy sharing** (Dir. 2024/1711 Art. 15a, transposition deadline 17 Jul 2026). National versions: Portugal DL 15/2022 (collective self-consumption, RECs/CECs; amended 2026), Italy's CER decree (in force Jan 2024, tariff on *shared* energy), Germany §42c EnWG (2025). Romania: prosumer law (Jul 2026), community rules in preparation | [L1–L8] |
| Households with PV, batteries and 2 EVs, 15-min slots | **GECAD energy-community dataset** (Polytechnic of Porto, 250 households, 200 PV, 150 BESS, 500 EVs), published in *Data in Brief* 2023 and on Zenodo. This is the file already in `Resources/` | [D1, D2] |
| **Market protocol:** periodic double auction every 15 min, prices bounded by [feed-in, retail] | **Quartierstrom** (Walenstadt, CH, 2018–2020): 37 households, double auction every 15 min, prices between the 4 ct feed-in tariff and 20.75 ct retail. Self-consumption rose from 31.6% to 58.7%. **Brooklyn Microgrid** market-design study. Surveys of P2P and community markets. Double-auction theory | [P1–P4, M9, M10] |
| **Negotiation protocol:** bilateral alternating offers, Zeuthen concession | Zeuthen strategy / monotonic concession (Rosenschein & Zlotkin), Rubinstein alternating offers, negotiation decision functions (Faratin, Sierra & Jennings), automated-negotiation survey (Jennings et al.). ActressMAS example **E07 Zeuthen** | [M4–M7, A1] |
| **Coalition protocol:** prosumers form coalitions (VPPs / sharing groups), payoffs by Shapley value | Shapley value. Coalition formation in MAS (Shehory & Kraus). Coalition structure generation (Rahwan et al.). **Cooperatives of DERs as VPPs** (Chalkiadakis et al., AAMAS 2011) and VPP formation with scoring rules (Robu et al., AAAI 2012). Shapley-based allocation in energy communities (2023–2025 arXiv). ActressMAS examples **E04 Shapley**, **E06 Yellow Pages** | [M8, M11–M14, E4, E5, A1] |
| Incentive properties (truthfulness, individual rationality) | Vickrey auctions, Clarke/Groves (VCG) mechanisms, mechanism design for EV charging (Gerding et al.). ActressMAS example **E09 Mechanism Design** | [M15–M17, E6, A1] |
| Typed FIPA-style messages (`cfp`, `propose`, `accept`…) with conversation ids | FIPA ACL and the Contract Net protocol (Smith 1980). The IEEE PES MAS Working Group recommends FIPA standards for power-system agents. LLM-era successor: **Agent2Agent (A2A)** (Google → Linux Foundation 2025, 150+ organisations by 2026) | [M1–M3, S1, S2] |
| Agent architectures: reactive, BDI, deliberative | Brooks' subsumption architecture, Rao & Georgeff BDI, Wooldridge's textbook. ActressMAS examples **E01 Reactive**, **E02 BDI** | [M18–M20, A1] |
| **LLM-based agents** as a new architecture | Generative agents (Park et al. 2023). LLM-based multi-agent survey (Guo et al., IJCAI 2024). 2024–26 benchmarks showing LLM weaknesses in negotiation, bidding and coalition stability (73% Nash-stable. Heuristic code agents beat most LLMs in *Cattle Trade*). **LLM pricing agents reaching supra-competitive prices** (Fish et al.), which is an incentive/robustness concern our RQ3 tests | [G1–G11] |
| LLM agents in energy, with guardrails | LLM-enhanced MARL for P2P trading (IEEE TSG 2026), LLM policy agents for energy-poverty equity (2026), Grid-Agent, GridMind, the smart-grid agentic-AI tutorial (2026) | [G12–G16] |
| Agents simulating household behaviour (optional RQ4) | Behavioral generative agents for energy operations, WattCouncil, LLM household-consumption simulation (BuildSys 2025) | [G17–G19] |
| MAS in energy as an established research line | Ramchurn et al., "Putting the 'smarts' into the smart grid" (CACM 2012). **Power TAC**, the smart-grid trading-agent competition (Ketter et al. 2013). PowerMatcher (Kok et al. 2005). Agent-based micro-storage management (Vytelingum et al. 2010) | [E1–E3, E7] |
| Fairness as a first-class metric | **GECAD 2026 competition: "Fairness-aware Pricing in Energy Communities"** (same group as the dataset). Fair cost allocation with Shapley (2025). The Art. 15a focus on energy-poor households | [D3, E5, L3] |
| Platform | ActressMAS paper (Leon, *Mathematics* 2022) and its example suite | [A1, A2] |

#### B. Bibliography

Classic works (the M, E and some G entries) are cited from the standard literature. **Check page
numbers and editions against the publisher's copy when you write the thesis.** Online items were
checked on 2026-09-24.

**Platform**
- [A1] F. Leon, "ActressMAS, a .NET Multi-Agent Framework Inspired by the Actor Model," *Mathematics*, 10(3):382, 2022. doi:10.3390/math10030382 (copy in `actress-mas-docs/`)
- [A2] ActressMAS repository and examples: https://github.com/florinleon/ActressMas

**Law and policy**
- [L1] Directive (EU) 2018/2001 (RED II), Art. 22: renewable energy communities.
- [L2] Directive (EU) 2019/944, Art. 16: citizen energy communities.
- [L3] Directive (EU) 2024/1711 (Electricity Market Design reform), Art. 15a: energy sharing. Analysis: [European Papers](https://www.europeanpapers.eu/e-journal/unpacking-electricity-market-design-reform-introduction-right-energy-sharing). EU [Report on energy sharing](https://op.europa.eu/en/publication-detail/-/publication/a341dbb1-6c24-11f0-bf4e-01aa75ed71a1/language-en)
- [L4] European Commission, Citizens Energy Package (10 Mar 2026): [EC consumers page](https://energy.ec.europa.eu/topics/markets-and-consumers/energy-consumers-and-prosumers/protecting-and-empowering-energy-consumers_en)
- [L5] Portugal, Decree-Law 15/2022 (self-consumption, RECs/CECs): [Chambers overview](https://chambers.com/articles/portugal-new-legal-framework-of-the-sen-decree-law-no-15-2022-of-14-january-self-consumption-2), [NOVA Green Lab](https://greenlab.novalaw.unl.pt/publications/renewable-energy-communities-in-portugal-the-local-path-to-the-european-energy-transition/)
- [L6] Italy, CER decree (MASE, in force 24 Jan 2024): [CMS summary](https://cms.law/en/ita/publication/green-light-from-the-eu-for-the-italian-cer-renewable-energy-communities-decree), [Frontiers 2024 analysis](https://www.frontiersin.org/journals/built-environment/articles/10.3389/fbuil.2024.1365115/full)
- [L7] Germany, §42c EnWG energy sharing: [Taylor Wessing](https://www.taylorwessing.com/en/insights-and-events/insights/2025/11/energy-sharing-42-enwg)
- [L8] Romania, prosumer law (in force Jul 2026): [Romania Insider](https://www.romania-insider.com/constitutional-court-prosumers-law-april-2026), [energynomics](https://www.energynomics.ro/en/antal-lorant-prosumers-law-enters-into-force-marks-a-victory-for-hundreds-of-thousands-of-small-producers). Communities review: [Energies 19(12):2911, 2026](https://doi.org/10.3390/en19122911)

**Data and benchmarks**
- [D1] R. Faia, C. Goncalves, L. Gomes, Z. Vale, "Dataset of an energy community with prosumer consumption, photovoltaic generation, battery storage, and electric vehicles," *Data in Brief*, 109218, 2023. doi:10.1016/j.dib.2023.109218 ([PMC](https://pmc.ncbi.nlm.nih.gov/articles/PMC10293983/))
- [D2] Zenodo record v1.5: [10.5281/zenodo.11351017](https://zenodo.org/records/11351017)
- [D3] GECAD, [2026 Competition on Evolutionary Computation in the Energy Domain: Fairness-aware Pricing in Energy Communities](https://www.gecad.isep.ipp.pt/ERM-competitions/2026-3/)

**Real-world projects and P2P markets**
- [P1] Ableitner, Meeuw et al., "Quartierstrom: Implementation of a real world prosumer centric local energy market in Walenstadt, Switzerland," 2019. [arXiv:1905.07242](https://arxiv.org/abs/1905.07242). [Final report](https://quartier-strom.ch/index.php/en/2020/08/17/final-report-on-project-quartierstrom/). [ETH news](https://ethz.ch/en/news-and-events/eth-news/news/2019/06/quartierstrom-en.html)
- [P2] E. Mengelkamp et al., "Designing microgrid energy markets: A case study: The Brooklyn Microgrid," *Applied Energy* 210:870–880, 2018. doi:10.1016/j.apenergy.2017.06.054
- [P3] T. Sousa et al., "Peer-to-peer and community-based markets: A comprehensive review," *Renewable and Sustainable Energy Reviews* 104:367–378, 2019.
- [P4] W. Tushar et al., "Peer-to-Peer Trading in Electricity Networks: An Overview," *IEEE Trans. Smart Grid* 11(4), 2020. Also Y. Parag & B. Sovacool, "Electricity market design for the prosumer era," *Nature Energy* 1, 2016.

**MAS foundations**
- [M1] R. G. Smith, "The Contract Net Protocol," *IEEE Trans. Computers* C-29(12), 1980.
- [M2] FIPA, [ACL specifications](https://www.fipa.org/repository/aclspecs.html) (Communicative Act Library SC00037, ACL Message Structure SC00061, Contract Net IP SC00029)
- [M3] IEEE PES Multi-Agent Systems WG, [Standards and interoperability](https://site.ieee.org/pes-mas/agent-technology/standards-and-interoperability/)
- [M4] F. Zeuthen, *Problems of Monopoly and Economic Warfare*, 1930. J. S. Rosenschein & G. Zlotkin, *Rules of Encounter*, MIT Press, 1994.
- [M5] A. Rubinstein, "Perfect equilibrium in a bargaining model," *Econometrica* 50(1), 1982.
- [M6] P. Faratin, C. Sierra, N. R. Jennings, "Negotiation decision functions for autonomous agents," *Robotics and Autonomous Systems* 24, 1998.
- [M7] N. R. Jennings et al., "Automated negotiation: prospects, methods and challenges," *Group Decision and Negotiation* 10, 2001.
- [M8] L. S. Shapley, "A value for n-person games," in *Contributions to the Theory of Games II*, 1953.
- [M9] P. R. Wurman, W. E. Walsh, M. P. Wellman, "Flexible double auctions for electronic commerce," *Decision Support Systems* 24, 1998.
- [M10] P. Vytelingum, *The Structure and Behaviour of the Continuous Double Auction*, PhD thesis, Univ. of Southampton, 2006.
- [M11] O. Shehory & S. Kraus, "Methods for task allocation via agent coalition formation," *Artificial Intelligence* 101, 1998.
- [M12] T. Rahwan et al., "An anytime algorithm for optimal coalition structure generation," *JAIR* 34, 2009.
- [M13] G. Chalkiadakis, E. Elkind, M. Wooldridge, *Computational Aspects of Cooperative Game Theory*, Morgan & Claypool, 2011.
- [M14] A. Bogomolnaia & M. O. Jackson, "The stability of hedonic coalition structures," *Games and Economic Behavior* 38(2), 2002. (See [G6] for the LLM-agent version.)
- [M15] W. Vickrey, "Counterspeculation, auctions, and competitive sealed tenders," *Journal of Finance* 16(1), 1961.
- [M16] E. Clarke, "Multipart pricing of public goods," *Public Choice* 11, 1971. T. Groves, "Incentives in teams," *Econometrica* 41, 1973.
- [M17] Y. Shoham & K. Leyton-Brown, *Multiagent Systems: Algorithmic, Game-Theoretic, and Logical Foundations*, CUP, 2009.
- [M18] R. Brooks, "A robust layered control system for a mobile robot," *IEEE J. Robotics and Automation* 2(1), 1986.
- [M19] A. S. Rao & M. P. Georgeff, "BDI agents: from theory to practice," ICMAS 1995.
- [M20] M. Wooldridge, *An Introduction to MultiAgent Systems*, 2nd ed., Wiley, 2009.

**MAS for energy**
- [E1] S. D. Ramchurn, P. Vytelingum, A. Rogers, N. R. Jennings, "Putting the 'smarts' into the smart grid: a grand challenge for artificial intelligence," *Communications of the ACM* 55(4), 2012. doi:10.1145/2133806.2133825
- [E2] W. Ketter, J. Collins, P. Reddy, "Power TAC: A competitive economic simulation of the smart grid," *Energy Economics* 39:262–270, 2013. ([ScienceDirect](https://www.sciencedirect.com/science/article/abs/pii/S0140988313000959), [powertac.org](https://powertac.org))
- [E3] K. Kok, C. Warmer, R. Kamphuis, "PowerMatcher: multiagent control in the electricity infrastructure," AAMAS 2005 (industry track).
- [E4] G. Chalkiadakis, V. Robu, R. Kota, A. Rogers, N. R. Jennings, "Cooperatives of distributed energy resources for efficient virtual power plants," AAMAS 2011, pp. 787–794. ([Heriot-Watt portal](https://researchportal.hw.ac.uk/en/publications/cooperatives-of-distributed-energy-resources-for-efficient-virtua)). V. Robu et al., "Cooperative virtual power plant formation using scoring rules," AAAI 2012 ([PDF](https://eprints.soton.ac.uk/337074/1/scoringAAAI2012.pdf))
- [E5] Shapley allocation in energy communities: [Efficient methods for approximating the Shapley value for asset sharing in energy communities (arXiv:2301.00174)](https://arxiv.org/pdf/2301.00174). [Fair cost allocation via DLMP-based bilevel optimisation with Shapley (arXiv:2510.22321)](https://arxiv.org/pdf/2510.22321). [Allocation of locally generated electricity in RECs (arXiv:2009.05411)](https://arxiv.org/pdf/2009.05411)
- [E6] E. H. Gerding et al., "Online mechanism design for electric vehicle charging," AAMAS 2011.
- [E7] P. Vytelingum et al., "Agent-based micro-storage management for the smart grid," AAMAS 2010.

**LLM-based agents (general)**
- [G1] J. S. Park et al., "Generative Agents: Interactive Simulacra of Human Behavior," UIST 2023.
- [G2] T. Guo et al., "Large Language Model based Multi-Agents: A Survey of Progress and Challenges," IJCAI 2024.
- [G3] S. Abdelnabi et al., "LLM-Stakeholders Interactive Negotiation," NeurIPS 2024 D&B ([PDF](https://proceedings.neurips.cc/paper_files/paper/2024/file/984dd3db213db2d1454a163b65b84d08-Paper-Datasets_and_Benchmarks_Track.pdf))
- [G4] F. Bianchi et al., "How Well Can LLMs Negotiate? NegotiationArena," ICML 2024.
- [G5] S. Fish, Y. Gonczarowski, R. Shorrer, "Algorithmic Collusion by Large Language Models," [arXiv:2404.00806](https://arxiv.org/abs/2404.00806) (AEA 2025 session)
- [G6] "Coalition Formation in LLM Agent Networks: Stability Analysis and Convergence Guarantees," [arXiv:2604.14386](https://arxiv.org/html/2604.14386), 2026
- [G7] "Cattle Trade: A Multi-Agent Benchmark for LLM Bluffing, Bidding, and Bargaining," [arXiv:2605.14537](https://arxiv.org/abs/2605.14537), 2026
- [G8] "TERMS-Bench: Diagnosing LLM Negotiation Agents Beyond Deal Rate," [arXiv:2605.13909](https://arxiv.org/abs/2605.13909), 2026
- [G9] "Do LLM Agents Negotiate Rationally? A Mechanism-Design Framework for Verifiable Multi-Agent Interaction over A2A/MCP," [arXiv:2608.14613](https://arxiv.org/pdf/2608.14613), 2026
- [G10] "CoopEval: Benchmarking Cooperation-Sustaining Mechanisms and LLM Agents in Social Dilemmas," [arXiv:2604.15267](https://arxiv.org/pdf/2604.15267), 2026
- [G11] Benac et al., "A Benchmark for Multi-Party Negotiation Games from Real Negotiation Data," [arXiv:2603.14066](https://arxiv.org/abs/2603.14066v1), 2026. Also "Counterparty Modeling is Not Strategy," [arXiv:2605.16575](https://arxiv.org/html/2605.16575)

**LLM agents in energy**
- [G12] Lou et al., "LLM-Enhanced Multi-Agent Reinforcement Learning with Expert Workflow for Real-Time P2P Energy Trading," *IEEE Trans. Smart Grid*, 2026. [arXiv:2507.14995](https://arxiv.org/pdf/2507.14995)
- [G13] "Grounded, Compute-Efficient LLM Policy Agents for Energy-Poverty Equity in Physically-Constrained P2P Energy Markets," [arXiv:2609.01918](https://arxiv.org/pdf/2609.01918), 2026
- [G14] "Grid-Agent: An LLM-Powered Multi-Agent System for Power Grid Control," [arXiv:2508.05702](https://arxiv.org/abs/2508.05702)
- [G15] "GridMind: LLMs-Powered Agents for Power System Analysis and Operations," SC '25 Workshops, [ACM DL](https://dl.acm.org/doi/10.1145/3731599.3767409)
- [G16] "LLMs and Agentic AI Systems for Smart Grids: A Tutorial on Architectures and Applications," [arXiv:2607.18147](https://arxiv.org/pdf/2607.18147), 2026
- [G17] "Behavioral Generative Agents for Energy Operations," [arXiv:2506.12664](https://arxiv.org/pdf/2506.12664)
- [G18] "WattCouncil: Context-Aware Household Energy Scenario Generation With Governed LLMs," [arXiv:2607.10720](https://arxiv.org/html/2607.10720v1)
- [G19] "An LLM Framework for Inferring Household Energy Consumption Through Behaviour Simulation," BuildSys 2025, [doi:10.1145/3736425.3770093](https://doi.org/10.1145/3736425.3770093)

**Agent communication standards (LLM era)**
- [S1] Agent2Agent (A2A) Protocol: [Linux Foundation launch (Jun 2025)](https://www.linuxfoundation.org/press/linux-foundation-launches-the-agent2agent-protocol-project-to-enable-secure-intelligent-communication-between-ai-agents), [one-year update (Apr 2026)](https://www.linuxfoundation.org/press/a2a-protocol-surpasses-150-organizations-lands-in-major-cloud-platforms-and-sees-enterprise-production-use-in-first-year), [spec](https://a2a-protocol.org/latest/)
- [S2] Model Context Protocol (Anthropic, Nov 2024): the tool-access counterpart to A2A. It is relevant to the `LlmAgent` "tools = agent actions" design.

---

## 5. Further questions

1. **Is your supervisor the ActressMAS author (Prof. Florin Leon, TU Iași) or in his group?**
   If yes, framework contributions like `LlmAgent` and a deterministic parallel mode could even
   go upstream. Also ask them early whether **Idea 1 (breadth)** or **Idea 2/3 (depth)** fits
   their expectations.
2. **Your energy company:** is there a topic, data (anonymised) or product angle they'd like,
   e.g. community tariffs, EV smart charging or flexibility? That could tip the choice toward
   Idea 5, or add an "industry validation" section. Any confidentiality constraints?
3. **Hardware for local LLMs:** what machine? (For example, an Apple Silicon Mac with 16/32/64 GB
   RAM decides whether 7B, 14B or 32B-class local models are practical.)
4. **UI stack:** Blazor (C# everywhere) or React (bigger ecosystem, you may already know it)?
5. **Thesis language and template:** Romanian or English? Any required structure or page limit?
6. **Idea choice:** Idea 1 as proposed, or a deeper focus (2 = coalitions, 3 = mechanism
   design/manipulation)?

---

## Sources

**MAS / LLM agents (2024–2026)**
[Coalition Formation in LLM Agent Networks (2604.14386)](https://arxiv.org/html/2604.14386) ·
[Multi-Party Negotiation Benchmark (2603.14066)](https://arxiv.org/abs/2603.14066v1) ·
[TERMS-Bench (2605.13909)](https://arxiv.org/abs/2605.13909) ·
[Cattle Trade (2605.14537)](https://arxiv.org/abs/2605.14537) ·
[CoopEval (2604.15267)](https://arxiv.org/pdf/2604.15267) ·
[Do LLM Agents Negotiate Rationally? (2608.14613)](https://arxiv.org/pdf/2608.14613) ·
[Counterparty Modeling is Not Strategy (2605.16575)](https://arxiv.org/html/2605.16575) ·
[Game-theoretic LLM workflow (2411.05990)](https://arxiv.org/pdf/2411.05990) ·
[LLM-Stakeholders Interactive Negotiation (NeurIPS 2024)](https://proceedings.neurips.cc/paper_files/paper/2024/file/984dd3db213db2d1454a163b65b84d08-Paper-Datasets_and_Benchmarks_Track.pdf)

**Generative agents for energy behaviour**
[Behavioral Generative Agents for Energy Operations](https://arxiv.org/pdf/2506.12664) ·
[WattCouncil](https://arxiv.org/html/2607.10720v1) ·
[LLM framework for household consumption via behaviour simulation (BuildSys 2025)](https://doi.org/10.1145/3736425.3770093) ·
[Negotiating Comfort (2507.09657)](https://arxiv.org/pdf/2507.09657)

**LLM / agentic AI in energy**
[LLM-enhanced MARL for P2P trading](https://arxiv.org/pdf/2507.14995) ·
[LLM policy agents for energy-poverty equity](https://arxiv.org/pdf/2609.01918) ·
[Grid-Agent](https://arxiv.org/abs/2508.05702) ·
[GridMind](https://dl.acm.org/doi/10.1145/3731599.3767409) ·
[LLMs & agentic AI for smart grids — tutorial](https://arxiv.org/pdf/2607.18147)

**Energy sharing, communities, Romania**
[European Papers — right to energy sharing](https://www.europeanpapers.eu/e-journal/unpacking-electricity-market-design-reform-introduction-right-energy-sharing) ·
[Taylor Wessing — §42c EnWG](https://www.taylorwessing.com/en/insights-and-events/insights/2025/11/energy-sharing-42-enwg) ·
[EU report on energy sharing](https://op.europa.eu/en/publication-detail/-/publication/a341dbb1-6c24-11f0-bf4e-01aa75ed71a1/language-en) ·
[EC — empowering consumers](https://energy.ec.europa.eu/topics/markets-and-consumers/energy-consumers-and-prosumers/protecting-and-empowering-energy-consumers_en) ·
[Shapley for asset sharing in energy communities](https://arxiv.org/pdf/2301.00174) ·
[DLMP + Shapley fair cost allocation](https://arxiv.org/pdf/2510.22321) ·
[Romania Insider — prosumer law](https://www.romania-insider.com/constitutional-court-prosumers-law-april-2026) ·
[energynomics — Prosumers' Law](https://www.energynomics.ro/en/antal-lorant-prosumers-law-enters-into-force-marks-a-victory-for-hundreds-of-thousands-of-small-producers) ·
[330k Romanian prosumers](https://friendshipbridge.eu/2026/06/09/dan-pirsan-in-may-2026-romania-had-330000-prosumers/) ·
[Energies 2026 — REC/CEC review, Romania](https://doi.org/10.3390/en19122911)

**Prices, flexibility, resilience**
[pv magazine — negative prices 2026](https://www.pv-magazine.com/2026/07/15/europes-record-solar-output-drives-surge-in-negative-electricity-prices/) ·
[Ember — European Electricity Review 2026](https://ember-energy.org/latest-insights/european-electricity-review-2026/early-signs-of-the-impact-of-batteries/) ·
[Spain's 397 negative-price hours](https://gokhshtein.com/news/2026-09-12-spains-397-hours-of-negative-power-prices-show-storage) ·
[IEA Electricity 2026 — Flexibility](https://www.iea.org/reports/electricity-2026/flexibility) ·
[Electron — flexibility markets](https://electron.net/what-are-flexibility-markets-and-why-are-they-important/) ·
[ENTSO-E — Iberian blackout final report](https://www.entsoe.eu/news/2026/03/20/entso-e-publishes-expert-panel-final-report-on-28-april-2025-blackout-in-spain-and-portugal/) ·
[EPRI — blackout lessons](https://eprijournal.com/lessons-from-the-iberian-peninsula-blackout/)
