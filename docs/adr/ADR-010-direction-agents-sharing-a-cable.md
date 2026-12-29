# ADR-010: Thesis direction: agents that share one cable

Status: Accepted
Date: 2026-12-29
Author: Claude (drafted)
Deciders: project owner

Supersedes [ADR-007](ADR-007-thesis-direction-vpp.md).

## Context

- The master's is about distributed processing and web technologies, and the owner's multi-agent course
  covered equilibrium and auctions. The owner doesn't want a thesis full of electrical details.
- The direction of ADR-007 was drifting there: market value, grid operators, fees, redispatch.
- The central optimum showed a clean multi-agent problem in our own data: batteries that all follow the
  price raise the street's peak from 373 to more than 930 kW.

## Decision

The thesis is about **agents**, with energy as the example. It asks how self-interested agents can
share one limited cable, and compares **selfish behaviour, an auction and a price negotiation** with
the ideal result, for homes with batteries and one electric car each. It compares them on quality, messages, robustness and honesty, and shows them in a
web dashboard. The full direction is in [thesis-direction.md](../thesis-direction.md); the work plan is
in the [backlog](../backlog.md).

## Alternatives considered

- **Keep ADR-007's direction:** closer to how real VPPs work, but it needs much more energy knowledge,
  and the agent part gets less room.
- **Make the energy model more realistic first** (fees, wear, losses): more believable euros, but it
  adds nothing to the agent questions.

## Consequences

- ✅ Matches the degree and the course; every approach is a known multi-agent topic.
- ✅ Everything built so far is still used: agents, data, run recording, central optimum.
- ❌ Savings in euros are only good for comparing approaches, not as a forecast.
- ❌ Well-studied territory: our own angle has to be found in the literature step.
- ❌ The separate grid-operator agent, the option model and revenue sharing leave the roadmap. The
  last two stay on the ideas list.
- ❌ ADR-009 (still a draft) no longer fits and has to be replaced.
