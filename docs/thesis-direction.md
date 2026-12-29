# Thesis direction: agents that share one cable

**Status:** the direction since 2026-12-29
([ADR-010](adr/ADR-010-direction-agents-sharing-a-cable.md)).

**Working title:** *Sharing one cable: comparing selfish behaviour, auctions and price negotiation in a
multi-agent system of home batteries and electric cars.*

**What kind of thesis this is:** a paper about **agents**, with energy as the example. The master's
is about distributed processing and web technologies, so the depth goes into coordination, messages,
scale and the live dashboard. The energy side stays as simple as it can be.

---

## 1. The idea

> 250 homes share one power cable. Each has an electric car that must be charged by morning, and many
> have a battery. Everybody wants to charge at the same time, and the cable overloads. How should
> independent, self-interested agents agree on who charges when?

This is a classic multi-agent problem: many agents that each want the best for themselves compete for
one limited resource. The thesis solves the same problem in several ways and compares them.

The problem is real in our data. Today the street's peak is 373 kW.

- If every battery simply follows the price, it goes above 930 kW
  ([results](features/central-optimum.md#results)).
- If one car per home starts charging on arrival, with no price signal at all, it reaches about
  1,300 kW (a one-off estimate: each car recharges the day's trip at 7.4 or 11 kW).

## 2. The approaches we compare

| Approach | How it works | Course topic |
|---|---|---|
| **Selfish** | Each home plans for itself and reacts to what the others do, until nobody wants to change | Game theory, Nash equilibrium |
| **Auction** | Homes bid for space on the cable; an auctioneer decides who gets it and what they pay | Auctions, mechanism design |
| **Price negotiation** | A coordinator announces a price for using the cable per hour, homes answer with their plans, and the price moves until the plans fit | Negotiation, market equilibrium |
| **Ideal** | One planner decides everything and knows everything. Impossible in reality; it is the yardstick | Central optimisation |

Today's behaviour (each home uses its battery only for itself and ignores prices) stays as the
**baseline**.

## 3. Research questions

These are working questions. They become final after the literature step
([backlog](backlog.md#step-9-literature-and-final-questions)).

**Main question:** *How well can self-interested agents share a limited resource without a central
planner, and what does each way of coordinating them cost?*

1. **Quality.** How close does each approach get to the ideal, and how much is lost when everyone is
   selfish (the *price of anarchy*)?
2. **Communication.** How many messages and rounds does each approach need, and how does that grow
   from 250 to 1,000 homes and more?
3. **Robustness.** What happens when agents fail, or messages get lost?
4. **Honesty.** Can an agent gain by lying, and which approach prevents that?

## 4. Scope

| In scope | Out of scope |
|---|---|
| Homes with load, PV, a battery and **one electric car** that only charges, at home | A second car, cars that deliver energy back, public charging, heat pumps |
| One shared cable with a power limit | Voltages, power flow, several grid levels |
| One known electricity price per hour | Real market rules, bidding on real exchanges |
| Simulated agents in one process, including simulated failures | Agents distributed across processes or machines (ActressMAS containers, mobile agents) |
| A web dashboard that shows the simulation | A production system, real devices |

**Simplifications.** The thesis states these on one page, each with a source, and doesn't model them:

- no grid fees or taxes;
- no battery wear;
- everyone knows the day's prices, load and PV in advance;
- the homes are too few to change the market price;
- the load and PV profiles are partly synthetic, from a published dataset.

They make the savings in euros look larger than they would be in reality. The thesis therefore
compares approaches with each other and doesn't promise savings.

## 5. System design

### Agents

| Agent | Role | Status |
|---|---|---|
| **Household** | Plans its battery and car in its own interest; bids or answers prices | Exists; planning is new |
| **Load, PV, battery** | The devices of a household | Exist |
| **Car** | Away during the day, back in the evening; must be charged before it leaves | New |
| **Coordinator** | Runs the auction or announces the prices. It sees only bids and plans, never a home's private data | New |
| **Grid** | Supplies energy and bills the households | Exists |
| **Tick** | The clock, one tick per 15 minutes | Exists |

The coordinator plays the role of a small **virtual power plant (VPP)**: it lets many small batteries
act together.

### One day

1. **Prices:** every home learns the electricity price of each hour of the day.
2. **Agreement:** the homes agree on their plans, using one of the approaches. This takes several
   rounds of messages.
3. **Execution:** the day runs tick by tick, and every battery and car follows its plan.
4. **Measurement:** the run is recorded and compared in MLflow.

Only step 2 differs between the approaches, so the comparison is fair.

### Rules for every approach

- Same homes, same prices, same cable limit.
- **Every home pays the hourly market price** for its own energy, so every agent has a goal of its own.
- **An overload costs extra:** energy above the cable limit has an additional charge, paid by the homes
  that use the cable at that moment. Without a consequence, selfish agents would ignore the cable.
- **Homes plan once, before the day starts,** for the whole day: the prices are known a day ahead, and
  the messages are easier to follow and count.
- A car has to regain the energy of its daily trip while it is at home.
- A battery ends the day as full as it started, so nobody wins by emptying it. The dataset says the
  same: every battery's final charge equals its initial charge.

## 6. Where AI fits (optional)

An AI agent can be one more kind of household or bidder behind the same messages, for example one that
learns how to bid. It is optional, and the results don't depend on it. LLM calls stay outside the
simulation's turn loop or are recorded, so that runs remain repeatable.

## 7. Experiments

| Question | What we vary | What we measure |
|---|---|---|
| Quality | Cable limit, price day | Total cost compared with the ideal, overload of the cable |
| Communication | Number of homes | Messages, rounds, run time |
| Robustness | Share of failing agents, lost messages | How much worse the result gets, and whether the approach still finishes |
| Honesty | One or more agents that lie | What the liar gains and what the others lose |

Fairness (who saves how much) is reported for every run.

## 8. Data

- **Homes:** 250 homes from the published GECAD dataset, 150 with a battery and 200 with PV. The dataset has two
  cars per home, with trip, departure and arrival times; we use the first
  ([details](research/datasets.md)). Larger communities are made by copying homes.
- **Prices:** real hourly prices for three days in 2023, picked by a rule
  ([central optimum](features/central-optimum.md)).

## 9. Live dashboard

A web page that makes the agents visible, and the thesis demo:

- the street, with each home's battery filling and emptying;
- the cable, turning from green to red;
- the bids or prices, round by round;
- the approaches side by side on the same day.

Whether the page is connected to a running simulation or replays a recorded one is
[still open](backlog.md#live-or-replay).

## 10. Risks

| Risk | What we do about it |
|---|---|
| Similar comparisons already exist (likely, especially for charging electric cars, see [related work](research/related-work.md)) | The literature step comes before the final questions. Possible angles of our own: messages, failures and lying, compared on the same data |
| Too many energy details | New energy details go to the [ideas list](backlog.md#ideas-and-extensions), not into the model |
| An approach never settles | Every negotiation has a maximum number of rounds; not settling is a result too |
| One day of data | Three price days and several cable limits; more days are an extension |

## References

**Checked** (abstract or relevant page read; read in full before citing):

- Hirth (2026), [The overlooked price feedback](https://arxiv.org/abs/2609.35111): batteries that all
  follow the price can create new peaks, although less so once the price reacts to them
- Faia et al. (2023), [the GECAD dataset](https://pmc.ncbi.nlm.nih.gov/articles/PMC10293983/)
- Otte et al. (2024), [Aggregators in digitalised power systems](https://www.iea-isgan.org/wp-content/uploads/2024/07/ISGAN_Aggregator_final.pdf)

**Reading list, not checked yet** (listed from memory; verify the details first):

- Rosenthal (1973), congestion games; Koutsoupias & Papadimitriou (1999), price of anarchy
- Vickrey (1961) and Clarke (1971), auctions in which honesty pays
- Kok, Warmer & Kamphuis (2005), *PowerMatcher*, AAMAS: a market of agents for electricity
- More candidates, with what was read of each: [related work](research/related-work.md)
- Mohsenian-Rad et al. (2010), household energy scheduling as a game
- Ma, Callaway & Hiskens (2013) and Gan, Topcu & Low (2013), decentralised charging of electric cars

Sources for the earlier, more energy-focused direction are in this page's git history.
