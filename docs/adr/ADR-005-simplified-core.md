# ADR-005: A simplified, turn-based core with separate component agents

Status: Accepted
Date: 2026-12-11
Author: Claude (drafted)
Deciders: project owner

## Context

- The code (~3,400 lines) had many half-built features: an LLM policy with guardrails, a pluggable
  settlement-channel chain, a Dutch auctioneer that was never wired in, VPP and auction stubs, a
  readiness handshake with a role registry, and a wall-clock ticker on a background thread.
- The core had real bugs: a market price that never updated, exports paid twice the import price,
  culture-dependent time keys, a startup race, and runs that never ended.

## Decision

- **Remove** the AI policy, the settlement-channel chain, the auctioneer, the handshake and role
  registry. Their old documentation and task board are archived in
  [`docs/archive/`](../archive/README.md); git history keeps the code.
- **Keep separate agents** for each household's load, generator and battery.
- **Time is turns:** a tick agent sends one tick per turn (one 15-minute period), for
  `Simulation:Days` × 96 ticks; the world runs `ticks + 10` turns, then logs summaries and ends.
- **Sequential, insertion-order execution** (`parallel: false, randomOrder: false`), so runs are
  repeatable.
- **String messages** that carry their tick index, with numbers in the invariant culture. Typed
  messages remain an open decision ([backlog](../backlog.md#vpp-protocol)).

## Alternatives considered

- **Merge the components into the household agent** as plain objects: simpler, but the owner chose
  to keep separate agents.
- **Keep the wall-clock ticker:** non-repeatable runs, and an off-turn thread calling `Broadcast`.

## Consequences

- ✅ About 1,300 lines; deterministic; ends by itself; known bugs gone.
- ✅ One tick per turn, a fixed horizon and sequential runs are in place; several rounds per tick
  remain an open decision ([backlog](../backlog.md#vpp-protocol)).
- ❌ Agents do blocking SQLite reads inside their turns (fine at the current size).
- ❌ Parallel mode isn't used.
