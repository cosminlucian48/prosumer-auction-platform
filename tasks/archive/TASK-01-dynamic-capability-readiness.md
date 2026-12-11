# TASK-01: Dynamic Capability-Based Readiness

**Epic**: [EPIC-02: Modular Prosumer Architecture](EPIC-02-modular-prosumer-architecture.md)  
**Priority**: High  
**Complexity**: Medium  
**Status**: Completed (validated 2026-04-16)  
**Depends on**: None (implemented)

---

## Problem

`ProsumerAgent.Setup()` always adds exactly four keys to `_prosumerSetupReadiness`:

```csharp
_prosumerSetupReadiness[AgentNames.GetLoadName(this.Name)]      = false;
_prosumerSetupReadiness[AgentNames.GetGeneratorName(this.Name)] = false;
_prosumerSetupReadiness[AgentNames.GetBatteryName(this.Name)]   = false;
_prosumerSetupReadiness[AgentNames.EnergyMarket]                = false;
```

If a prosumer has no battery (no `ProsumerBatteryAgent` registered), the battery key will
never receive a `component_ready` message. The prosumer waits forever and never sends
`prosumer_start`, so load and generator agents also never send their first readings.
**The simulation deadlocks silently for that prosumer.**

The same problem applies to a load-only prosumer (no generator) or any future optional
component.

---

## Solution

### 1. Introduce `ProsumerCapabilities` record

Create a new file `Models/ProsumerCapabilities.cs`:

```csharp
namespace ProsumerAuctionPlatform.Models
{
    public record ProsumerCapabilities(
        bool HasBattery,
        bool HasGenerator,
        bool HasLoad       // always true for now, but keep explicit
    );
}
```

### 2. Accept capabilities in `ProsumerAgent` constructor

```csharp
public ProsumerAgent(ProsumerCapabilities capabilities) : base()
{
    _capabilities = capabilities;
}
private readonly ProsumerCapabilities _capabilities;
```

### 3. Build the readiness dictionary dynamically in `Setup()`

Replace the four hard-coded lines with:

```csharp
// Energy market is always required.
_prosumerSetupReadiness[AgentNames.EnergyMarket] = false;

if (_capabilities.HasLoad)
    _prosumerSetupReadiness[AgentNames.GetLoadName(this.Name)] = false;
if (_capabilities.HasGenerator)
    _prosumerSetupReadiness[AgentNames.GetGeneratorName(this.Name)] = false;
if (_capabilities.HasBattery)
    _prosumerSetupReadiness[AgentNames.GetBatteryName(this.Name)] = false;
```

### 4. Guard battery-specific message handlers

Any handler that sends to the battery must first check `_capabilities.HasBattery`:

```csharp
private void TryStorePendingSurplus()
{
    if (!_capabilities.HasBattery)
    {
        // No battery — sell directly to grid.
        SellEnergyToGrid(_pendingSurplusEnergy);
        _pendingSurplusEnergy = 0;
        return;
    }
    // ... existing back-pressure logic ...
}

private void TryCoverPendingDeficit()
{
    if (!_capabilities.HasBattery || _currentBatteryStorageCapacity <= double.Epsilon)
    {
        BuyEnergyFromGrid(_pendingDeficitEnergy);
        _pendingDeficitEnergy = 0;
        return;
    }
    // ... existing consume request logic ...
}
```

### 5. Pass capabilities from `World.AddProsumer`

```csharp
public void AddProsumer(Agent prosumer, string prosumerName, ProsumerCapabilities caps)
{
    base.Add(prosumer, prosumerName);
    if (caps.HasLoad)      base.Add(new ProsumerLoadAgent(prosumerName),      AgentNames.GetLoadName(prosumerName));
    if (caps.HasGenerator) base.Add(new ProsumerGeneratorAgent(prosumerName), AgentNames.GetGeneratorName(prosumerName));
    if (caps.HasBattery)   base.Add(new ProsumerBatteryAgent(prosumerName),   AgentNames.GetBatteryName(prosumerName));
}
```

---

## Files to Change

| File | Change |
|------|--------|
| `Models/ProsumerCapabilities.cs` | **Create** — new record |
| `Agents/Prosumer/ProsumerAgent.cs` | Accept `ProsumerCapabilities` in constructor; dynamic readiness dict; guard battery handlers |
| `World.cs` | `AddProsumer` accepts `ProsumerCapabilities`; conditional component registration |
| `Program.cs` | Pass capabilities when constructing each `ProsumerAgent` |

---

## Acceptance Criteria

- A prosumer constructed with `HasBattery = false` starts and settles surplus/deficit
  against the grid directly, with no waiting for a battery readiness message.
- A prosumer constructed with `HasGenerator = false` operates on load-only and buys
  from grid/battery accordingly.
- A prosumer with all three capabilities behaves identically to the current baseline.
- No deadlock occurs for any combination of capability flags.

## Validation Snapshot (2026-04-16)

- `Models/ProsumerCapabilities.cs` exists and is used by `ProsumerAgent` and `World`.
- `ProsumerAgent.Setup()` builds readiness dynamically based on capability flags.
- `TryStorePendingSurplus()` and `TryCoverPendingDeficit()` guard battery operations with
    `HasBattery` and settle against grid directly when battery is unavailable.
- `World.AddProsumer(...)` conditionally adds load/generator/battery component agents.

---

## Notes

- `HasLoad = true` should be default/mandatory for now; enforce it with a guard in the
  constructor: `if (!capabilities.HasLoad) throw new ArgumentException(...)`.
- After TASK-02 (role registry), the `AgentNames.GetBatteryName(...)` calls inside the
  guards will be replaced by `SendToRole("battery", ...)`.
- The `ProsumerCapabilities` record will also be used by TASK-07 to deserialise
  configuration from `appsettings.json`.
