# Backlog

What is being worked on, what comes next, and what still needs a decision. The direction behind it:
[thesis-direction.md](thesis-direction.md). Owner of every item: the project owner (solo project).

**Status:** 🔵 ongoing · 🟡 next · ⚪ planned · ✅ done

## Roadmap

The work has two phases: first a complete, standard VPP that runs end to end, then literature and
depth. Each step keeps the simulation working and documented. Today's behaviour is the baseline,
checked by `mise run reference` ([features/simulation-run.md](features/simulation-run.md#baseline-check)).

### Phase 1: Standard implementation

**Goal:** every part of the VPP exists in its simplest standard form and runs end to end. No
research question has to be chosen for this phase.

| Step | Status | Done when |
|---|---|---|
| 1. Data correctness | ✅ Done 2026-12-17 | A 250-household day matches the reference model exactly |
| [2. Results in MLflow](#step-2-results-in-mlflow) | 🔵 Ongoing | Two runs can be compared in MLflow |
| [3. Market price and central optimum](#step-3-market-price-and-central-optimum) | ⚪ Planned | The largest possible gain over the baseline is known |
| [4. Option model](#step-4-option-model) | ⚪ Planned | A baseline strategy built on options gives exactly today's totals |
| [5. VPP agent and protocol](#step-5-vpp-agent-and-protocol) | ⚪ Planned | The VPP dispatches households centrally, via options |
| [6. Grid operator](#step-6-grid-operator) | ⚪ Planned | Congestion is detected, and the VPP follows the grid operator's requests |
| [7. Revenue sharing and full comparison](#step-7-revenue-sharing-and-full-comparison) | ⚪ Planned | The whole chain runs, and is compared with the baseline and the optimum in MLflow |

### Phase 2: Literature and depth

**Goal:** understand the topic in depth, choose the focus, and extend the standard VPP. This phase is
open on purpose: steps 8 and 9 decide what the later steps contain.

| Step | Status | Done when |
|---|---|---|
| [8. Literature deep dives](#step-8-literature-deep-dives) | ⚪ Planned | Each topic has a research note: what exists, what is missing, what we could add |
| 9. [Choose the research focus](#research-question-focus) | ⚪ Planned | The research questions in [thesis-direction.md](thesis-direction.md#3-research-questions) are final |
| 10. Expand the solution | ⚪ Planned | The mechanisms the focus needs are built; candidates: [ideas and extensions](#ideas-and-extensions) |
| 11. [Final experiments](thesis-direction.md#7-experiments) | ⚪ Planned | All scenarios and sensitivity checks are run, with tables and charts for the thesis |

## Tasks

Only the ongoing or next step is split into tasks; a later step gets its own when it is about to
start. Tick a task when it's finished, put 🔵 in front of the one being worked on, and update the
step's status in the roadmap.

### Step 2: Results in MLflow

Design: [ADR-008](adr/ADR-008-mlflow-for-results.md).

- [ ] 🔵 **2.1** Agree the run-folder layout, the metrics, and the MLflow names (experiments, parameters, metrics)
- [ ] **2.2** MLflow server in Docker Compose, with its data in a volume
- [ ] **2.3** The simulation writes the run folder: settings, per-run metrics (energy totals, bills, peak import, battery charge at start and end) and per-tick metrics
- [ ] **2.4** Script that logs a run folder to MLflow
- [ ] **2.5** One mise command that runs the simulation and logs the result
- [ ] **2.6** Record the baseline, and compare it with a second run in MLflow

### Supporting tasks

Not tied to a step; do them when convenient.

- [ ] CI runs the build, the simulation and the reference comparison (today it only checks docs)
- [ ] Verify the battery assumptions (round-trip efficiency, "kW" capacities as kWh) against the
  dataset paper or data sheets
- [ ] **Before publishing the code:** choose a project licence (there is none yet), and settle the
  ActressMAS licence (its `LICENSE` file is Apache 2.0, its source headers say GNU GPL): ask the
  author, or note the discrepancy in the thesis

## Notes for later steps

What is already known, as input for when the step starts.

### Step 3: Market price and central optimum

- Decide first: [battery charge at the start and end of a run](#battery-charge-at-the-start-and-end-of-a-run)
  and [money flows](#money-flows).
- Price series: one day of OMIE day-ahead prices.
- The optimum sees the whole day in advance, so it is an upper bound and not a strategy a real VPP
  could follow. It can live outside the agents, next to the reference model.
- If the optimum barely beats the baseline, change the scenarios before building the VPP.

### Step 4: Option model

- Decide first: [looking ahead](#looking-ahead).
- Design question: a few discrete options per household per tick, or continuous amounts? A few
  levels keep the protocol and the logs readable.
- Add a test project together with the option model.

### Step 5: VPP agent and protocol

- Decide first: [VPP protocol](#vpp-protocol), and the [naming questions](../CONTEXT.md#flagged-ambiguities).
- Load the time series before the run instead of reading SQLite inside turns.
- Add the detailed event log here (messages and decisions per tick): this is when there are
  decisions to log.

### Step 6: Grid operator

- Standard form: one transformer limit, and the grid operator always wins.
- The limit still has to be chosen. Baseline community import peaks at about 373 kW, around 22:30.

### Step 7: Revenue sharing and full comparison

- Standard form: equal sharing, and sharing proportional to the flexibility delivered.

### Step 8: Literature deep dives

- Topics: VPP coordination, market vs grid conflicts, fair revenue sharing, robustness, learning
  agents; they match the [candidate focuses](#research-question-focus).
- Notes go in [research/](research/README.md). Starting points: the references in
  [thesis-direction.md](thesis-direction.md#references).

## Open decisions

When one is decided, record it as an ADR ([overview](adr/overview.md)), or in the feature page if it
is small, and remove it here. Open naming questions are in the
[glossary](../CONTEXT.md#flagged-ambiguities).

| Decision | Needed before |
|---|---|
| [Battery charge at the start and end of a run](#battery-charge-at-the-start-and-end-of-a-run) | Step 3 |
| [Money flows](#money-flows) | Step 3 |
| [Looking ahead](#looking-ahead) | Step 4 |
| [VPP protocol](#vpp-protocol) | Step 5 |
| [Research question focus](#research-question-focus) | Step 10 (decided in step 9, after the literature) |

### Battery charge at the start and end of a run

In the baseline day the batteries start with 793.5 kWh and end with 62.6 kWh. The difference, about
731 kWh, is energy nobody pays for: it lowers the bills, and mechanisms that empty the batteries
would look better than they are. The central optimum would empty them on purpose.

- **Options:** A. require the same charge at the end as at the start; B. put a price on the
  difference in the results; C. accept it and report it.
- **Recommendation:** B, because it leaves the baseline rules unchanged; report both charges from
  step 2 on (task 2.3).

### Money flows

Who pays whom between household, retailer, VPP and market. "VPP revenue" means nothing until this is
fixed.

- **Options:** A. households keep their retail tariff, and the VPP earns on the wholesale market with
  the flexibility it adds on top, then shares that revenue; B. the VPP is also the retailer: it buys
  and sells all energy at wholesale prices and bills the households.
- **Recommendation:** A, because today's bills stay valid as the comparison.

### Looking ahead

Options describe only the next tick, but a battery earns money by waiting for a better price.

- **Options:** A. the VPP plans the whole day from the known day-ahead prices and uses options to
  adjust per tick; B. each option carries a value for the energy left in the battery, derived from
  future prices; C. no look-ahead, only simple rules.
- **Recommendation:** A, because day-ahead prices really are known in advance. Load and PV still need
  a forecast; start with a perfect one and add errors later.

### VPP protocol

How households and the VPP exchange options and decisions within one tick
([the planned protocol](thesis-direction.md#53-per-tick-protocol-options-then-decision)). Today a
tick is one turn, and messages are strings parsed with `Utils.TryParseTickValues`.

- **Rounds per tick:** a fixed maximum, or until no agent changes its choice. Recommendation: a
  fixed maximum, so every run ends.
- **Message format:** strings as today, or typed immutable `record` payloads via `ContentObj` (shared
  by reference, local only). Recommendation: records for the new protocol, existing messages
  migrated when convenient, and `MasLog` extended to log them.

### Research question focus

Which question gets the most depth. The current questions are in
[thesis-direction.md](thesis-direction.md#3-research-questions).

| Focus | Question |
|---|---|
| A. Market vs grid, with agents | How much market value must a VPP give up to keep the transformer within its limit, and how much of that loss can agent-based coordination avoid? |
| B. Price of decentralisation | How close can households that share little information get to the central optimum, and at what cost in messages? |
| C. Fairness and honesty | Which revenue-sharing rule keeps every household better off inside the VPP, and does misreporting pay? |
| D. Robustness | How well does each mechanism hold up when forecasts are wrong, households opt out or messages are lost? |
| E. Learning agents | When does a learning or LLM-based strategy beat simple rules, and is the gain worth the lost transparency? |

**First recommendation**, to be reviewed after the literature deep dives: A, with B as its method: measure central and decentralised coordination against
the same transformer limit. Fairness is reported for every run, and D supplies the sensitivity checks.

## Ideas and extensions

Candidates for step 10, not planned yet. The owner decides which ones move to the roadmap; anyone working here may add ideas.

| Idea | What it adds |
|---|---|
| EVs (two per household in the dataset) | Much more flexibility, and real evening congestion |
| Sweep the transformer limit instead of fixing one value | A curve of market value against grid safety, not a single result |
| Internal bidding (PowerMatcher-style) | A market-like alternative to central dispatch |
| Decentralised coordination | Coordination without a central decision maker |
| More market-vs-grid schemes | Alternatives to "the grid operator always wins" |
| Shapley value as a sharing rule | A well-founded fairness reference |
| Households that misreport their options | Tests how robust each mechanism is to strategic behaviour |
| Forecast errors, opt-outs and lost messages | Tests how robust each mechanism is to a less ideal world |
| Battery wear cost | Stops strategies from cycling batteries for tiny gains |
| Vary the community (share of batteries and PV, number of households) | Shows whether results hold beyond this one community |
| Multi-day data | Firmer conclusions; needed for learning strategies |
| [AI strategy or LLM interface](thesis-direction.md#6-where-ai-fits-optional) | Compares AI with classical strategies under the same scenarios |
| [Replay demo](thesis-direction.md#9-visual-demo-optional) | Makes the coordination visible; uses the event log of step 5 |

## Known limitations and technical debt

| Item | Why it matters | Planned fix |
|---|---|---|
| Blocking SQLite reads inside agent turns | Slows large runs; holds the turn barrier | Step 5 |
| One day of data; day 2 repeats day 1 | Limits conclusions and learning strategies | A multi-day source (e.g. Ausgrid) when needed; see [research/datasets.md](research/datasets.md) |
| No wholesale market price | The VPP needs one to sell flexibility | Step 3 |
| No test project | Only end-to-end checks (energy balance, reference model) | Step 4 |
| Battery efficiency treated as round-trip; "kW" capacities read as kWh | Assumptions about the dataset | [Supporting task](#supporting-tasks) |
| Batteries end the day emptier than they start | Distorts bills and comparisons | [Open decision](#battery-charge-at-the-start-and-end-of-a-run) |
| Parallel mode unused | Sequential only | Not planned; see ActressMAS notes in [actressmas/04-pitfalls.md](actressmas/04-pitfalls.md) |
