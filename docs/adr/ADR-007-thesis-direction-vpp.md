# ADR-007: Thesis direction: a multi-agent VPP of households

Status: Superseded by [ADR-010](ADR-010-direction-agents-sharing-a-cable.md)
Date: 2026-12-17
Author: Claude (drafted)
Deciders: project owner

## Context

- The project is a master's dissertation. It must use ActressMAS; AI is optional; a visual demo is
  welcome but not required.
- The owner wants to understand how virtual power plants (VPPs) work and whether European companies
  use AI in VPPs and energy communities.
- Germany's redispatch is moving towards small assets via aggregators ("Redispatch 3.0", under
  discussion), and EU rules make grid operators buy flexibility.

## Decision

The working direction is **a multi-agent VPP of households** that coordinates small-scale
flexibility for market value and grid congestion. It compares coordination mechanisms inside the
VPP, ways to resolve the market vs grid conflict, and fair revenue sharing, with AI as an optional,
pluggable strategy. The full design is in [thesis-direction.md](../thesis-direction.md); the work
plan is in the [backlog](../backlog.md).

## Alternatives considered

- **Fair flexibility allocation under a transformer limit** only: self-contained, but less about
  VPPs. It is now part of the chosen direction.
- **Aggregator vs grid operator** only: realistic, but narrower. It is the core of the chosen
  direction.
- **Classical vs LLM agents across mechanisms** (the September 2026 proposal, archived in
  [`docs/archive/`](../archive/README.md)): most current, highest risk.
- **P2P local market, coalitions, learning bidders** and other ideas from the brainstorm.

## Consequences

- ✅ A clear MAS contribution that builds on the simplified core and the data.
- ✅ AI can be added late, or left out, without changing the core results.
- ❌ Needs a wholesale market price and a grid-operator model that don't exist yet.
- ❌ The direction may be refined; major changes need a new ADR that supersedes this one.
