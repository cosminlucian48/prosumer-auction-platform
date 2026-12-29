# ADR-009: Every home pays the market price, and overloading the cable costs extra

Status: Accepted
Date: 2026-12-29
Author: Claude (drafted)
Deciders: project owner

## Context

- Self-interested agents need a bill of their own to care about
  ([ADR-010](ADR-010-direction-agents-sharing-a-cable.md)).
- Without a consequence, nobody would care about the shared cable, and there would be no game to study.
- All approaches have to be compared on one number that can't be improved by a trick, such as emptying
  the batteries.

## Decision

- **Every home pays the day-ahead market price** for its own net energy, (import − export) × price.
- **Energy above the cable limit costs extra**, in either direction. The homes that use the cable at that
  moment pay the charge. How it is split among them is decided with the selfish agents (step 5).
- **The charge is 0.50 €/kWh.** It only has to be higher than anything a home can gain by shifting energy
  on the price days (at most about 0.18 €/kWh), so that overloading never pays for the community.
- **A battery ends the day as full as it started**, as in the dataset. The baseline doesn't follow this
  rule; its missing energy is priced at the day's cheapest price divided by the charging efficiency.
- **Total cost** = market cost + price of missing battery energy + overload charge. All approaches are
  compared on it.
- **Price days follow a rule:** the days of January–February 2023 with the smallest, median and largest
  spread between the cheapest and the dearest hour. The dataset gives no date; that it is a winter day is
  our reading of its PV curve.

## Alternatives considered

- **One supplier (a VPP) that keeps the gain and shares it later:** the first draft of this ADR. It hides
  the interest of the single home, which is what the thesis is about.
- **Cut everyone's power in proportion, or switch the street off, when the cable overloads:** more
  physical, but harder for agents to calculate with, and it gives no single cost.
- **Same battery rule for the baseline:** would change its rules and break the reference model.

## Consequences

- ✅ Every agent has a clear goal, and every approach gets one comparable number.
- ✅ The dataset's retail tariffs stay in use only for the baseline's bill (`billed_eur`), which the
  reference model checks.
- ❌ The overload charge is invented. The euros it adds depend on its size, so overload is also reported
  in kWh, and the charge should be varied in the final experiments.
- ❌ No grid fees, taxes or battery wear: the euros are for comparing, not a forecast.
