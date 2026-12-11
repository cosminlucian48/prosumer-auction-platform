# TASK-03: Pluggable Settlement Strategy Chain

**Epic**: [EPIC-02: Modular Prosumer Architecture](EPIC-02-modular-prosumer-architecture.md)  
**Priority**: Medium  
**Complexity**: High  
**Status**: Completed (2026-04-16)  
**Depends on**: TASK-01 (capabilities), TASK-02 (role registry)

---

## Problem

Surplus and deficit settlement is hard-coded in `ProsumerAgent`:

```
surplus → TryStorePendingSurplus() → if battery full → SellEnergyToGrid()
deficit → TryCoverPendingDeficit() → if no battery  → BuyEnergyFromGrid()
```

There is no way to insert the auction channel or a VPP route without editing the core
agent. Every new settlement option requires new `if` branches in the same two methods.
The auction scaffolding is currently preserved as TODO comments exactly because there is
no clean insertion point.

---

## Solution

Introduce an ordered list of **settlement channel handlers**. Each handler is given the
opportunity to absorb some or all of a surplus/deficit. Unresolved energy passes to the
next handler. The grid is always the last (fallback) handler.

### `ISettlementChannel` interface

Create `Services/Settlement/ISettlementChannel.cs`:

```csharp
namespace ProsumerAuctionPlatform.Services.Settlement
{
    /// <summary>
    /// Attempts to settle pending surplus or deficit energy.
    /// Returns the amount of energy that was dispatched to this channel
    /// (may be less than requested if the channel is at capacity or busy).
    /// </summary>
    public interface ISettlementChannel
    {
        string Name { get; }
        bool IsAvailable { get; }

        /// <summary>Offer surplus energy to this channel.</summary>
        double TrySettleSurplus(double pendingAmount, ProsumerAgent prosumer);

        /// <summary>Request this channel cover an energy deficit.</summary>
        double TrySettleDeficit(double pendingAmount, ProsumerAgent prosumer);
    }
}
```

### Concrete channel implementations

Create `Services/Settlement/BatterySettlementChannel.cs`:

```csharp
public class BatterySettlementChannel : ISettlementChannel
{
    public string Name => "battery";
    public bool IsAvailable => /* prosumer.HasBattery && outstandingRequest == 0 */;

    public double TrySettleSurplus(double pending, ProsumerAgent p) { /* store logic */ }
    public double TrySettleDeficit(double pending, ProsumerAgent p) { /* consume logic */ }
}
```

Create `Services/Settlement/GridSettlementChannel.cs` (always available, always last):

```csharp
public class GridSettlementChannel : ISettlementChannel
{
    public string Name => "grid";
    public bool IsAvailable => true; // grid is always available

    public double TrySettleSurplus(double pending, ProsumerAgent p) { /* sell to grid */ }
    public double TrySettleDeficit(double pending, ProsumerAgent p)  { /* buy from grid */ }
}
```

### Channel chain in `ProsumerAgent`

```csharp
private readonly List<ISettlementChannel> _surplusChain;
private readonly List<ISettlementChannel> _deficitChain;

// Constructor (or Setup):
_surplusChain = new List<ISettlementChannel>
{
    new BatterySettlementChannel(this),
    // new AuctionSettlementChannel(this),  // TODO: re-enable when auction agent is active
    new GridSettlementChannel(this),         // must be last
};
_deficitChain = new List<ISettlementChannel>
{
    new BatterySettlementChannel(this),
    // new AuctionSettlementChannel(this),  // TODO: re-enable when auction agent is active
    new GridSettlementChannel(this),
};
```

### Resolve surplus/deficit through the chain

```csharp
private void ResolveSurplus(double amount)
{
    double remaining = amount;
    foreach (var channel in _surplusChain)
    {
        if (remaining <= double.Epsilon) break;
        if (!channel.IsAvailable) continue;
        double settled = channel.TrySettleSurplus(remaining, this);
        remaining = Math.Max(0, remaining - settled);
    }
}
```

### Auction re-activation path

When the Dutch auction is ready, create `Services/Settlement/AuctionSettlementChannel.cs`
and insert it into both chains **before** `GridSettlementChannel`. No changes to
`ProsumerAgent` core logic are needed.

---

## Files to Create / Change

| File | Change |
|------|--------|
| `Services/Settlement/ISettlementChannel.cs` | **Create** interface |
| `Services/Settlement/BatterySettlementChannel.cs` | **Create** extracted battery logic |
| `Services/Settlement/GridSettlementChannel.cs` | **Create** extracted grid logic |
| `Services/Settlement/AuctionSettlementChannel.cs` | **Create (stubbed)** — placeholder with `IsAvailable = false` |
| `Agents/Prosumer/ProsumerAgent.cs` | Replace `TryStorePendingSurplus` / `TryCoverPendingDeficit` with chain execution |

---

## Acceptance Criteria

- Inserting `AuctionSettlementChannel` into the chain at position 0 requires only one
  line change (adding it to the list) and zero changes to `ProsumerAgent` routing logic.
- `GridSettlementChannel` is always last and absorbs all unresolved energy.
- Back-pressure logic (outstanding request gate) lives inside `BatterySettlementChannel`,
  not in `ProsumerAgent`.
- Runtime behaviour for the basic battery+grid mode is bit-for-bit identical to before.

---

## Notes

- Channel implementations need access to prosumer state (`_pendingSurplusEnergy`,
  `_outstandingStoreRequest`, etc.) and the ability to call `Send()`. Pass `this` or use
  an internal accessor interface — avoid making private fields public.
- Channels can be stateful (they hold outstanding request counters). The prosumer's
  `Handle*` callbacks need to route confirmations back through the correct channel.
  Consider a `OnSurplusConfirmed(string channelName, double amount)` dispatch method.
- This is the largest refactor in EPIC-02. Implement TASK-01 and TASK-02 first so the
  capability guard and role-based `Send` are in place before extracting channels.
- Keep the existing `TODO` comments in `HandleStartAuctioning()` until this task lands;
  they document exactly where `AuctionSettlementChannel` inserts.
