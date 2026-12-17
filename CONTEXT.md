# Glossary

One definition per term; use the same words in code comments, logs and docs. Terms marked
*(planned)* belong to the agreed direction ([docs/thesis-direction.md](docs/thesis-direction.md))
but aren't implemented yet.

## Participants and devices

**Household**: A home in the simulated community, with a load and possibly PV and a battery.
_Avoid_: prosumer (for households without production), user, customer, node.
_Code_: `ProsumerAgent`, agent names `prosumer<N>`.

**Prosumer**: A household that also produces energy (has PV).
_Avoid_: using it for every household.

**Community**: The set of households simulated in one run.
_Avoid_: network, grid.

**Component**: A household's device modelled as its own agent: load, PV generator or battery.
_Avoid_: capability (that is the configuration flag saying which components exist).

**Load**: The energy a household consumes in a period.
_Avoid_: consumption rate.

**PV generation**: The energy a household's solar panels produce in a period.
_Avoid_: generation rate.
_Code_: generator agent (`ProsumerGeneratorAgent`).

**Battery**: A household's energy storage, with a capacity, power limits and efficiencies.
_Avoid_: ESS, BESS (dataset terms), storage unit.

**State of charge**: The energy currently stored in a battery, in kWh.
_Avoid_: SOC percentage (state the unit), capacity.

## Time

**Tick**: One step of simulated time, equal to one 15-minute period.
_Avoid_: slot, time step.

**Turn**: One ActressMAS round in which every agent acts once; a tick takes one or more turns.
_Avoid_: using it as a synonym for tick.

**Period**: The index (0–95) of a 15-minute interval within the dataset's day; tick *n* uses period *n* mod 96.
_Avoid_: time slot, hh:mm string keys.

## Energy and money

**Net energy**: PV generation minus load for a household in one tick; positive is a surplus, negative a deficit.

**Import**: Energy a household takes from the grid in a tick.
_Avoid_: buy (for energy amounts), consumption.

**Export**: Energy a household sends to the grid in a tick.
_Avoid_: sell (for energy amounts), feed (for amounts).

**Tariff**: A household's retail prices per period: a buy price for imports and a feed-in price for exports.
_Avoid_: market price (that is the planned wholesale price).

**Feed-in price**: The price a household is paid per kWh exported.
_Avoid_: sell price (except as the database column name), feed-in factor.

**Bill**: A household's net cost over a run: imports at the buy price minus exports at the feed-in price; positive means the household pays.

**Energy balance check**: The end-of-run test that, per household, PV generation − load = (export − import) + (energy into the battery − energy out of it).

**Baseline**: Today's behaviour (battery first, then grid, no coordination), against which every change and mechanism is compared.

**Central optimum**: The best result possible for the whole community when one planner controls every battery and knows the whole day in advance; the upper bound for every mechanism.
_Avoid_: central optimisation (that is a mechanism the VPP can use), benchmark.

**Reference model**: An independent plain-loop implementation of the baseline rules (`tools/reference_model.py`) whose totals must equal the simulation's.

**Mechanism**: How households are coordinated in a run; today only the baseline.
_Avoid_: strategy, policy (for the whole run).

**Market price**: The wholesale day-ahead price (OMIE, Portugal) at which the VPP trades the community's net energy. A household's tariff is not a market price.

**Price day**: The calendar day a run takes its market prices from, named after its price spread: small, median or large.

**Adjusted market cost**: What the community's net energy costs on the market, plus the price of energy missing from the batteries at the end. Mechanisms are compared on it.

**Scenario**: The circumstances a run simulates, e.g. a normal day. Runs of the same scenario are compared with each other.

**Run folder**: The files one run leaves behind (settings, metrics, values per tick); the source of truth for results.

## Coordination *(planned)*

**VPP (virtual power plant)** *(planned)*: An agent that bundles many households' flexibility and acts towards markets and the grid operator as one larger plant.

**Aggregator** *(planned)*: The organisation role that operates a VPP; see "Flagged ambiguities".

**Grid operator** *(planned)*: The agent representing the distribution grid operator, which watches the transformer limit and requests flexibility.
_Avoid_: DSO in prose (fine in references), grid (see "Flagged ambiguities").

**Option** *(planned)*: One thing a component or household could do in the next tick, with its energy effect and cost.
_Avoid_: action, choice.

**Flexibility** *(planned)*: A household's ability to change its import or export on request, by using its battery, PV curtailment or shiftable load.

**Congestion** *(planned)*: A situation in which the aggregated load or feed-in exceeds the transformer limit.

**Transformer limit** *(planned)*: The maximum power the street's transformer may carry.
_Avoid_: grid capacity, feeder limit.

**Redispatch**: The German grid operators' process of changing planned generation or load to relieve congestion; "Redispatch 3.0" is the discussed extension to assets below 100 kW via aggregators.

## Flagged ambiguities

Open questions for the project owner.

- **"Grid" vs "grid operator".** Today `GridAgent` (agent name `grid`) only supplies energy and
  bills households. The planned grid operator also watches congestion. Rename `GridAgent`, or keep
  "grid" for supply/billing and add a separate grid-operator agent?
- **"VPP" vs "aggregator".** Same agent, or VPP = the technical bundle and aggregator = the
  business role? Proposed: VPP for the agent, aggregator only for the real-world role.
- **"Option" vs "bid" / "offer".** When options are sent to a market they become bids. Keep
  "option" inside households and "bid" only for market messages?
- **`ProsumerAgent` naming.** The code says prosumer for every household. Rename to
  `HouseholdAgent` (and agent names `household<N>`) at some point, or keep the code names?
- **Source "kW" capacities.** The dataset labels battery and EV capacities "kW"; they are treated as
  kWh (see [docs/features/simulation-data.md](docs/features/simulation-data.md)).
