# TASK-04: MessageTypes Domain Grouping

**Epic**: [EPIC-02: Modular Prosumer Architecture](EPIC-02-modular-prosumer-architecture.md)  
**Priority**: Medium  
**Complexity**: Low  
**Status**: Completed (2026-04-16)  
**Depends on**: Nothing (standalone refactor)

---

## Problem

`Constants/MessageTypes.cs` is a single flat class with all message constants:

```csharp
public class MessageTypes
{
    public const string Tick = "tick";
    public const string ComponentReady = "component_ready";
    public const string ProsumerStart = "prosumer_start";
    public const string FindProsumers = "find_prosumers";
    public const string BatterySOC = "battery_soc";
    public const string StoreEnergy = "store";
    public const string EnergyStored = "energy_stored";
    // ...  auction constants ...
    // ...  market constants ...
```

As the number of agent types grows (auction, VPP, demand-response), the file becomes
unnavigable. There is no way to tell from the constant name which domain it belongs to,
or which agents produce/consume it. Developers must grep to find usages.

---

## Solution

Replace the single flat class with nested static classes grouped by domain:

```csharp
namespace ProsumerAuctionPlatform.Constants
{
    public static class MessageTypes
    {
        /// <summary>Simulation lifecycle messages sent by TickAgent.</summary>
        public static class Lifecycle
        {
            public const string Tick           = "tick";
            public const string ComponentReady = "component_ready";
            public const string ProsumerStart  = "prosumer_start";
        }

        /// <summary>Energy market price broadcast messages.</summary>
        public static class Market
        {
            public const string FindProsumers    = "find_prosumers";
            public const string EnergyMarketPrice = "energy_market_price";
        }

        /// <summary>Battery component messages (prosumer ↔ battery).</summary>
        public static class Battery
        {
            public const string BatterySOC           = "battery_soc";
            public const string StoreEnergy          = "store";
            public const string EnergyStored         = "energy_stored";
            public const string ConsumeEnergy        = "consume";
            public const string EnergyConsumed       = "energy_consumed";
            public const string BatteryMaximumCapacity = "battery_maximum_capacity";
        }

        /// <summary>Load and generation reading messages (components → prosumer).</summary>
        public static class Readings
        {
            public const string LoadUpdate       = "load_update";
            public const string GenerationUpdate = "generation_update";
        }

        /// <summary>Grid / VPP settlement messages (prosumer ↔ energy market).</summary>
        public static class Grid
        {
            public const string StartAuctioning       = "start_auctioning";
            public const string SellEnergyConfirmation = "sell_energy_confirmation";
            public const string BuyEnergyConfirmation  = "buy_energy_confirmation";
        }

        /// <summary>Dutch auction messages (prosumer ↔ auctioneer).</summary>
        public static class Auction
        {
            public const string ExcessToSell  = "excess_to_sell";
            public const string DeficitToBuy  = "deficit_to_buy";
            public const string SellingPrice  = "selling_price";
        }
    }
}
```

### Migration strategy

All existing call sites use `MessageTypes.SomeConstant`. The nested structure changes
them to `MessageTypes.Battery.StoreEnergy`, etc.

To make migration incremental, add **forwarding aliases** at the top-level class until
all call sites are updated:

```csharp
// Temporary aliases — remove after all call sites are migrated.
[Obsolete("Use MessageTypes.Battery.StoreEnergy")]
public const string StoreEnergy = Battery.StoreEnergy;
```

This lets the project build at every step of the migration.

---

## Files to Change

| File | Change |
|------|--------|
| `Constants/MessageTypes.cs` | Restructure into nested static classes; add temporary aliases |
| `Agents/Prosumer/ProsumerAgent.cs` | Update all `MessageTypes.*` references to new paths |
| `Agents/Prosumer/Components/ProsumerBatteryAgent.cs` | Same |
| `Agents/Prosumer/Components/ProsumerLoadAgent.cs` | Same |
| `Agents/Prosumer/Components/ProsumerGeneratorAgent.cs` | Same |
| `Agents/EnergyMarket/EnergyMarketAgent.cs` | Same |
| `Agents/Support/TickAgent.cs` | Same |
| `Agents/Auctions/DutchAuctioneer/DutchAuctioneerAgent.cs` | Same |

---

## Acceptance Criteria

- [x] All `switch (action)` blocks and `Send(...)` calls compile using the new nested paths.
- [x] No temporary alias remains — migration done in one pass, no `[Obsolete]` constants added.
- [x] Build: 0 errors, 0 new warnings.
- [x] IDE auto-complete shows grouped constants (e.g. `MessageTypes.Battery.` lists only
  battery-related constants).

## Validation Snapshot (2026-04-16)

### `Constants/MessageTypes.cs` restructured into 6 nested static classes:
- `Lifecycle` — `Tick`, `ComponentReady`, `ProsumerStart`, `Started`
- `Market` — `FindProsumers`, `EnergyMarketPrice`
- `Battery` — `BatterySOC`, `StoreEnergy`, `EnergyStored`, `ConsumeEnergy`, `EnergyConsumed`, `BatteryMaximumCapacity`
- `Readings` — `LoadUpdate`, `GenerationUpdate`
- `Grid` — `StartAuctioning`, `SellEnergy`, `SellEnergyConfirmation`, `BuyEnergyConfirmation`
- `Auction` — `ExcessToSell`, `DeficitToBuy`, `SellingPrice`, `EnergyBid`

### `Constants/AgentRoles.cs` created:
- Role label constants: `Battery`, `Generator`, `Load`, `EnergyMarket`, `Auction`
- Ready for use by the role registry in TASK-02

### Call sites updated (7 files, 0 aliases needed):
- `Agents/Prosumer/ProsumerAgent.cs`
- `Agents/Prosumer/Components/ProsumerBatteryAgent.cs`
- `Agents/Prosumer/Components/ProsumerLoadAgent.cs`
- `Agents/Prosumer/Components/ProsumerGeneratorAgent.cs`
- `Agents/EnergyMarket/EnergyMarketAgent.cs`
- `Agents/Support/TickAgent.cs`
- `Agents/Auctions/DutchAuctioneer/DutchAuctioneerAgent.cs`

### Build result: **0 errors, 10 pre-existing warnings** (none introduced by this task)

---

## Notes

- Do this task before TASK-02 so the role endpoint registration can use the clean grouped
  constants from the start.
- The alias approach means this can be done in two PRs: one to restructure + add aliases,
  one to remove aliases after call sites are updated.
- Also create `Constants/AgentRoles.cs` alongside this task, containing role label
  constants (`"battery"`, `"load"`, `"generator"`, `"energy_market"`, `"auction"`) used
  by the role registry introduced in TASK-02.
