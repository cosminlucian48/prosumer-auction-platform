# EPIC-04: Auction Engine — Multi-Format Auctions

**Status**: Placeholder / Not Planned  
**Priority**: High (core dissertation feature)  
**Depends on**: EPIC-03 (policy scaffold), EPIC-02 (TASK-03 pluggable settlement channel)

---

## Summary

Restore the Dutch auction mechanism that is currently stubbed out, and extend it to support
multiple auction formats configurable per simulation run. The auctioneer becomes a pluggable
component that can be swapped or combined.

---

## Potential Subtasks

- **Restore Dutch Auction** — re-wire `DutchAuctioneerAgent` into the world; re-enable the
  commented auction branch in `ProsumerAgent.HandleStartAuctioning()`; complete the
  seller/buyer matching round-trip.
- **English Auction (ascending-price)** — alternative to Dutch for deficit coverage.
- **Sealed-Bid / Vickrey Auction** — second-price sealed bid; relevant for academic comparison.
- **Double-Sided Auction / Continuous-Time Market** — buyers and sellers submit bids
  simultaneously; market-clearing price computed per interval.
- **Auction format selector** — configurable per simulation run via `appsettings.json`
  (`"AuctionFormat": "Dutch" | "English" | "DoubleSided"`).
- **Auction metrics & settlement reporting** — clearing price history, bid/ask spread,
  volume settled per round stored to DB.
- **Multi-auctioneer topology** — one auctioneer per prosumer cluster; agents route bids
  to the correct auctioneer.

---

## Notes

- `DutchAuctioneerAgent.cs` already exists; commented-out send calls are in
  `ProsumerAgent.HandleStartAuctioning()` and `HandleSellingPrice()`.
- `_auctionEnergyPriceVariationFromGrid` and `_isAuctioning` fields are preserved.
- `AuctionSettlementChannel` stub (from TASK-03) is the insertion point.
