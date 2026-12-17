# EPIC-05: Virtual Power Plant (VPP) Aggregation

**Status**: Placeholder / Not Planned  
**Priority**: Medium  
**Depends on**: EPIC-02 (role registry), EPIC-04 (auction channels)

---

## Summary

A Virtual Power Plant agent aggregates multiple prosumers into a single dispatchable unit
that can participate in wholesale energy markets or provide ancillary services. Instead of
each prosumer trading independently, the VPP coordinates bids and dispatches on their behalf.

---

## Potential Subtasks

- **VPP coordinator agent** — collects surplus/deficit declarations from enrolled prosumers;
  computes aggregate net position; submits a single consolidated market bid/offer.
- **Prosumer enrollment** — prosumers opt-in to VPP at startup via config; VPP registers
  as a settlement channel (TASK-03 chain) with higher priority than the spot market.
- **Dispatch instructions** — VPP sends back charge/discharge commands to individual
  prosumer batteries after clearing.
- **Revenue sharing** — VPP settlement revenue distributed to enrolled prosumers
  proportionally (by contribution to aggregate bid).
- **VPP ↔ energy market interface** — VPP submits aggregate bids to `EnergyMarketAgent`;
  or bypasses local market entirely and connects to an external API (EPIC-07).
- **Cluster topology** — multiple VPPs with non-overlapping prosumer sets; prosumer can
  belong to one VPP at a time.

---

## Notes

- The VPP pattern is a natural extension of the settlement strategy chain (TASK-03).
  `VppSettlementChannel` would sit between battery and grid in the chain.
- VPP revenue sharing requires per-prosumer accounting beyond the current `_currentBill`.
