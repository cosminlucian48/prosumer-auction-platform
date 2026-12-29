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

**Electric car**: The household's car. It is away during the day and has to regain its trip's energy while it is at home; it never delivers energy back.
_Avoid_: EV (dataset term), vehicle.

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

**Net energy**: PV generation minus load and car for a household in one tick; positive is a surplus, negative a deficit.

**Import**: Energy a household takes from the grid in a tick.
_Avoid_: buy (for energy amounts), consumption.

**Export**: Energy a household sends to the grid in a tick.
_Avoid_: sell (for energy amounts), feed (for amounts).

**Tariff**: A household's retail prices per period: a buy price for imports and a feed-in price for exports.
_Avoid_: market price (that is the wholesale price).

**Feed-in price**: The price a household is paid per kWh exported.
_Avoid_: sell price (except as the database column name), feed-in factor.

**Bill**: A household's net cost over a run: imports at the buy price minus exports at the feed-in price; positive means the household pays.

**Energy balance check**: The end-of-run test that, per household, PV generation − load − car = (export − import) + (energy into the battery − energy out of it).

**Baseline**: Today's behaviour (battery first, then grid, no coordination), against which every change and mechanism is compared.

**Central optimum**: The best result possible for the whole community when one planner controls every battery and car and knows the whole day in advance; the upper bound for every mechanism.
_Avoid_: central optimisation (that is a mechanism the VPP can use), benchmark.

**Reference model**: An independent plain-loop implementation of the baseline rules (`tools/reference_model.py`) whose totals must equal the simulation's.

**Mechanism**: How households are coordinated in a run; today only the baseline.
_Avoid_: strategy, policy (for the whole run).

**Market price**: The wholesale day-ahead price (OMIE, Portugal) for each hour of the day. A household's tariff is not a market price.

**Price day**: The calendar day a run takes its market prices from, named after its price spread: small, median or large.

**Adjusted market cost**: What the community's net energy costs on the market, plus the price of energy missing from the batteries at the end.

**Total cost**: Adjusted market cost plus the overload charge. Mechanisms are compared on it.

**Overload charge**: The extra price per kWh above the cable limit; a rule of the game, not a real tariff.

**Scenario**: The circumstances a run simulates, e.g. a normal day. Runs of the same scenario are compared with each other.

**Run folder**: The files one run leaves behind (settings, metrics, values per tick); the source of truth for results.

## Coordination *(planned)*

**Approach**: Everyday word for a mechanism that coordinates homes: selfish, auction or price negotiation.

**Coordinator** *(planned)*: The agent that runs the auction or announces the prices; it sees bids and plans, never a home's private data.
_Avoid_: aggregator, grid operator.

**VPP (virtual power plant)**: Many small devices that act together like one larger plant; here the role the coordinator plays.
_Avoid_: using it as an agent name.

**Cable limit**: The maximum power the community's shared cable may carry.
_Avoid_: transformer limit, grid capacity.

**Overload**: A moment in which the community's net power exceeds the cable limit.
_Avoid_: congestion (fine in "congestion game").

**Plan** *(planned)*: What a home's battery will do in every tick of the day.
_Avoid_: schedule, option.

**Bid** *(planned)*: What a home offers to pay for space on the cable.

**Round** *(planned)*: One exchange between homes and coordinator: prices or bids out, answers back. A round takes one or more turns.

**Nash equilibrium**: A situation in which no home can do better by changing only its own plan.

**Price of anarchy**: How much worse the total result is when everyone is selfish, compared with the ideal.

## Flagged ambiguities

Open questions for the project owner.

- **`ProsumerAgent` naming.** The code says prosumer for every household. Rename to
  `HouseholdAgent` (and agent names `household<N>`) at some point, or keep the code names?
- **Source "kW" capacities.** The dataset labels battery and EV capacities "kW"; they are treated as
  kWh (see [docs/features/simulation-data.md](docs/features/simulation-data.md)).
