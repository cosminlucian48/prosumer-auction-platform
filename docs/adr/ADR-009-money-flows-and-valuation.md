# ADR-009: The VPP is the households' energy supplier, and leftover battery energy has a price

Status: Proposed
Date: 2026-12-17
Author: Claude (drafted)
Deciders: project owner

## Context

- "VPP revenue" has no meaning until it is fixed who pays whom between household, retailer, VPP and
  market.
- The same energy must not be counted twice: what a battery delivers to its own house already saves
  the tariff, so it can't also be sold.
- In the baseline day the batteries start with 793.5 kWh and end with 62.6 kWh. A mechanism that
  empties them would look better than it is.
- A prototype of the central optimum (250 households, one day, perfect foresight, no transformer
  limit) compared the options:

| Case | Largest possible gain per day |
|---|---|
| No VPP: each household uses its own battery optimally against its tariff | €57 |
| Households keep their retailer, the VPP sells their exports (two winter price days) | €61 and €82 |
| The VPP is the supplier (five winter price days) | €80–244, before grid fees |

## Decision

- **The VPP is also the energy supplier.** It buys and sells the community's net energy at the
  day-ahead market price. The community's **market cost** is the sum over all ticks of
  (import − export) × market price.
- **Households never pay more than their baseline bill.** What the VPP gains compared with the
  baseline's market cost is shared among them; how is decided in the revenue-sharing step.
- **Leftover battery energy is priced** at what it costs to put it back: the day's cheapest market
  price divided by the charging efficiency. The **adjusted market cost** is the market cost plus
  (charge at start − charge at end) × that price. Mechanisms are compared on it.
- **Price days follow a rule:** the days of January–February 2023 with the smallest, median and largest
  spread between the cheapest and the dearest hour. The dataset has no date, but its PV curve is a
  winter day and its tariffs are from 2023.

## Alternatives considered

- **Households keep their retailer, the VPP sells their exports:** closer to an independent
  aggregator, but most of the gain needs no VPP; the VPP itself adds €4–25 per day.
- **Same battery charge at the end as at the start:** would change the baseline rules.
- **Report the battery difference without a price:** leaves every comparison open to argument.
- **One hand-picked price day:** simpler, but open to the objection that it was chosen to flatter.

## Consequences

- ✅ One clear number to compare mechanisms on, without double counting.
- ✅ The baseline simulation and its bills stay as they are.
- ❌ Grid fees and taxes are left out: energy that batteries export and the community buys back would
  cost more in reality, so the gains are upper estimates.
- ❌ Being the supplier is a stronger assumption about the VPP than being an independent aggregator.
