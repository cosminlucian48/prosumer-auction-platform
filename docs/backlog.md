# Backlog

What is being worked on, what comes next, and what still needs a decision. The direction behind it:
[thesis-direction.md](thesis-direction.md). Owner of every item: the project owner (solo project).

**Status:** 🔵 ongoing · 🟡 next · ⚪ planned · ✅ done

## Roadmap

Two phases: first the bedrock, a simple version of every approach that runs end to end; then literature
and depth.

### Phase 1: The bedrock

**Goal:** the same problem, solved by each approach in its simplest form, and compared.

**Rule:** nothing from the [ideas list](#ideas-and-extensions) is added before step 8 is done. More
complexity comes later, on top of something that works.

| Step | Status | Done when |
|---|---|---|
| 1. Data correctness | ✅ Done 2026-12-17 | A 250-household day matches the reference model exactly |
| 2. [Results in MLflow](features/results.md) | ✅ Done 2026-12-17 | Two runs can be compared in MLflow |
| 3. [Market price and central optimum](features/central-optimum.md) | ✅ Done 2026-12-17 | The largest possible gain over the baseline is known |
| [4. The shared cable, with electric cars](#step-4-the-shared-cable) | 🟡 Next | The street has cars, and the ideal result is known for several cable limits |
| [5. Selfish agents](#step-5-selfish-agents) | ⚪ Planned | Homes plan for themselves until nobody wants to change, or the maximum number of rounds is reached |
| [6. Auction](#step-6-auction) | ⚪ Planned | Homes bid for space on the cable, and the limit is respected |
| [7. Price negotiation](#step-7-price-negotiation) | ⚪ Planned | Prices move until the plans fit on the cable |
| 8. First comparison | ⚪ Planned | All approaches are side by side in MLflow: cost, overload, messages, rounds |

### Phase 2: Literature and depth

**Goal:** find our own angle, then stress the approaches and show them.

| Step | Status | Done when |
|---|---|---|
| [9. Literature and final questions](#step-9-literature-and-final-questions) | ⚪ Planned | We know what exists, and the [research questions](thesis-direction.md#3-research-questions) are final |
| [10. Stress tests](#step-10-stress-tests) | ⚪ Planned | Results for 1,000 homes, failing agents and lying agents |
| 11. [Live dashboard](thesis-direction.md#9-live-dashboard) | ⚪ Planned | The agents, the cable and the bids can be watched in a browser |
| 12. [Final experiments](thesis-direction.md#7-experiments) | ⚪ Planned | All experiments are run, with tables and charts for the thesis |

## Tasks

Only the ongoing or next step is split into tasks; a later step gets its own when it is about to
start. Tick a task when it's finished, put 🔵 in front of the one being worked on, and update the
step's status in the roadmap.

### Step 4: The shared cable

- [x] 4.1 Owner decides the [rules](thesis-direction.md#rules-for-every-approach): what homes pay, what an
  overload costs, when homes plan
- [ ] 4.2 Replace the draft [ADR-009](adr/ADR-009-money-flows-and-valuation.md) to match 4.1
- [ ] 4.3 Import the electric cars into the database, and add a car as a device of the household; the
  baseline without cars stays, so that `mise run reference` still matches
- [ ] 4.4 `tools/optimum.py`: batteries end the day as full as they started, cars are charged in time,
  and the cable has a limit
- [ ] 4.5 Pick the size of the overload charge and the cable limits to compare, and update the
  [results](features/central-optimum.md#results)
- [ ] 4.6 Add a test project, before the first new agent logic

### Supporting tasks

Not tied to a step; do them when convenient.

- [ ] CI runs the build, the simulation and the reference comparison (today it only checks docs)
- [ ] **Before publishing the code:** choose a project licence (there is none yet), and settle the
  ActressMAS licence (its `LICENSE` file is Apache 2.0, its source headers say GNU GPL): ask the
  author, or note the discrepancy in the thesis. Also check OMIE's terms for the price files in
  `data/source/`, and whether the GitHub repository is already public

## Notes for later steps

What is already known, as input for when the step starts.

### Step 5: Selfish agents

- Decide first: the [message protocol](#vpp-protocol).
- Models to follow: the charging games in [related work](research/related-work.md). Theory there says
  selfish agents can get close to the ideal in large groups; if ours do too, messages, failures and
  lying become the more interesting questions.
- Every home plans its own day, sees how full the cable gets, and plans again. If nobody changes
  their plan any more, that is a Nash equilibrium.
- If all homes change at once they may keep jumping between the same hours. Letting them take turns
  is the usual cure; comparing both is interesting in itself.
- Load the time series before the run instead of reading SQLite inside turns.
- Record messages, rounds and decisions per run; the dashboard needs them too.

### Step 6: Auction

- Start with the simplest form: one sealed bid per home and hour, and one price per hour for everyone
  who wins.
- Known difficulty: a home needs several hours that fit together, so winning only some of them can be
  useless.
- ActressMAS ships examples of English and Vickrey auctions and of the Clarke tax
  ([patterns](actressmas/03-patterns-and-examples.md)).

### Step 7: Price negotiation

- The coordinator raises the price in hours where the cable is too full and lowers it where there is
  room.
- The size of the price steps decides whether it settles quickly, slowly or never.

### Step 9: Literature and final questions

- Topics: congestion games and the price of anarchy, auctions for shared capacity, price-based
  coordination, decentralised charging of electric cars, honesty and robustness.
- Notes go in [research/](research/README.md). Starting points:
  [related work](research/related-work.md) and [references](thesis-direction.md#references).
- Main check: what is new in comparing these approaches on messages, failures and lying?

### Step 10: Stress tests

- Larger communities are made by copying homes, with the cable limit growing in proportion.
- Failures are simulated inside the one process: an agent stops answering, or a message is dropped.

## Open decisions

When one is decided, record it as an ADR ([overview](adr/overview.md)), or in the feature page if it
is small, and remove it here. Open naming questions are in the
[glossary](../CONTEXT.md#flagged-ambiguities).

| Decision | Needed before |
|---|---|
| [Message protocol](#vpp-protocol) | Step 5 |
| [Live or replay](#live-or-replay) | Step 11 |

### VPP protocol

How homes and the coordinator exchange bids, prices and plans. Today a tick is one turn, and messages
are strings parsed with `Utils.TryParseTickValues`.

- **Rounds:** a fixed maximum, or until no agent changes its plan. Recommendation: stop when nobody
  changes, with a fixed maximum, so every run ends.
- **Message format:** strings as today, or typed immutable `record` payloads via `ContentObj` (shared
  by reference, local only). Recommendation: records for the new protocol, existing messages
  migrated when convenient, and `MasLog` extended to log them.

### Live or replay

- **Options:** A. a web server connected to the running simulation; B. a static page that replays a
  recorded run.
- **Trade-off:** A shows more web technology and allows interaction, such as stopping an agent during
  the run. B is simpler, always works in a presentation, and can't influence experiments.
- **Recommendation:** B first, then A on top of the same recorded events.

## Ideas and extensions

Not planned. The owner decides which ones move to the roadmap; anyone working here may add ideas.

| Idea | What it adds |
|---|---|
| Learning agents that improve their bids day after day | A link to learning in games; needs several days of data |
| [AI or LLM agents](thesis-direction.md#6-where-ai-fits-optional) | Compares AI with classical strategies under the same rules |
| Homes trade directly with each other | Coordination without any coordinator |
| Groups of homes that cooperate (coalitions, Shapley value) | Another course topic: how to share a joint gain fairly |
| Mixed streets: some homes selfish, some cooperative | Shows how many cooperative homes are needed |
| Agents distributed over several processes | Real distribution instead of simulated; needs a replacement for the ActressMAS containers |
| A second electric car per home; cars that deliver energy back | Even more competition for the cable, and more flexibility |
| Vary the community (share of batteries and PV) | Shows whether results hold beyond this one community |
| Several days of data | Firmer conclusions; needed for learning |
| [Options per device](research/energy-agents-and-eom.md) (Energy Option Model) | A general way to describe devices, useful once there are more kinds |
| Grid fees, inverter losses, battery wear | More realistic euros; a rough check with placeholder values cut the possible gain on the median day from €91 to about €20 |

## Known limitations and technical debt

| Item | Why it matters | Planned fix |
|---|---|---|
| Blocking SQLite reads inside agent turns | Slows large runs; holds the turn barrier | Step 5 |
| One day of data; day 2 repeats day 1 | Limits conclusions and learning strategies | Not planned; see [research/datasets.md](research/datasets.md) for candidates |
| No test project | Only end-to-end checks (energy balance, reference model) | Step 4 |
| Battery efficiency treated as round-trip; "kW" capacities read as kWh | The dataset paper doesn't say what its efficiency means | Stated as an assumption in the thesis |
| Batteries end the day emptier than they start | Contradicts the dataset, where they end as full as they start | Step 4 for the ideal and all new approaches; the baseline keeps its rules, and its missing energy is priced |
| Parallel mode unused | Sequential only | Not planned; see ActressMAS notes in [actressmas/04-pitfalls.md](actressmas/04-pitfalls.md) |
