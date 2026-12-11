# TASK-05: World Configuration-Driven Composition

**Epic**: [EPIC-02: Modular Prosumer Architecture](EPIC-02-modular-prosumer-architecture.md)  
**Priority**: Low  
**Complexity**: Low  
**Status**: Completed (validated 2026-04-16)  
**Depends on**: TASK-01 (ProsumerCapabilities record), TASK-07 (appsettings capability config)

---

## Problem

`World.AddProsumer` always creates three component agents unconditionally:

```csharp
public void AddProsumer(Agent prosumer, string prosumerName)
{
    base.Add(prosumer, prosumerName);
    var batteryAgent   = new ProsumerBatteryAgent(prosumerName);
    var generatorAgent = new ProsumerGeneratorAgent(prosumerName);
    var loadAgent      = new ProsumerLoadAgent(prosumerName);
    base.Add(batteryAgent,   AgentNames.GetBatteryName(prosumerName));
    base.Add(generatorAgent, AgentNames.GetGeneratorName(prosumerName));
    base.Add(loadAgent,      AgentNames.GetLoadName(prosumerName));
}
```

Similarly, `Program.cs` should not assume one shared setup for all prosumers. Composition
needs to be driven from an explicit configured prosumer list so mixed populations can be
created at startup without editing code.

---

## Solution

### Update `World.AddProsumer` signature (done in TASK-01)

```csharp
public void AddProsumer(ProsumerAgent prosumer, string name, ProsumerCapabilities caps)
{
    base.Add(prosumer, name);
    if (caps.HasLoad)      base.Add(new ProsumerLoadAgent(name),      AgentNames.GetLoadName(name));
    if (caps.HasGenerator) base.Add(new ProsumerGeneratorAgent(name), AgentNames.GetGeneratorName(name));
    if (caps.HasBattery)   base.Add(new ProsumerBatteryAgent(name),   AgentNames.GetBatteryName(name));
}
```

### Drive composition from the configured `Prosumers` list

After TASK-07 lands, `Program.cs` should read a typed list of prosumer definitions:

```json
{
  "Prosumers": [
    {
      "Name": "prosumer1",
      "Capabilities": {
        "HasBattery": true,
        "HasGenerator": true,
        "HasLoad": true,
        "HasAuction": false
      }
    },
    {
      "Name": "prosumer2",
      "Capabilities": {
        "HasBattery": false,
        "HasGenerator": true,
        "HasLoad": true,
        "HasAuction": false
      }
    }
  ]
}
```

```csharp
var prosumerDefinitions = configService.GetProsumerDefinitions();
foreach (var prosumer in prosumerDefinitions)
{
    var prosumerAgent = new ProsumerAgent(prosumer.Capabilities);
    world.AddProsumer(prosumerAgent, prosumer.Name, prosumer.Capabilities);
}
```

### Future: metadata beyond capabilities

Once the list-based model exists, it can grow with per-prosumer metadata such as tariff,
node assignment, startup SOC, or market roles without changing the composition pattern.

```json
{
  "Prosumers": [
    {
      "Name": "prosumer1",
      "Capabilities": { "HasBattery": true, "HasGenerator": true, "HasLoad": true, "HasAuction": false },
      "Node": "A1"
    }
  ]
}
```

This task still remains startup-only. Runtime add/remove belongs to EPIC-13.

---

## Files to Change

| File | Change |
|------|--------|
| `World.cs` | `AddProsumer` accepts `ProsumerCapabilities`; conditional component registration |
| `Program.cs` | Read configured prosumer definitions; pass each to `AddProsumer` |
| `Services/IConfigurationService.cs` | Add `GetProsumerDefinitions()` |
| `Services/ConfigurationService.cs` | Implement `GetProsumerDefinitions()` |

---

## Acceptance Criteria

- [x] A config with multiple prosumers and different capability combinations creates the
  expected mixed population at startup.
- [x] A load-only prosumer entry creates no generator or battery agents.
- [x] Changing prosumer composition requires only config change — no recompile.

## Validation Snapshot (2026-04-16)

- `World.AddProsumer(...)` composes load/generator/battery conditionally from `ProsumerCapabilities`
  and applies per-prosumer `ProsumerBatteryOverrides`.
- `Program.cs` reads `configService.GetProsumerDefinitions()` and iterates the list — the old
  `NumberOfProsumers` + shared `ProsumerDefaults` path is fully replaced.
- `appsettings.json` contains a heterogeneous `Prosumers` array with three example prosumers
  (battery+generator+load, generator+load, load-only).
- `IConfigurationService.GetProsumerDefinitions()` implemented with lazy loading, caching,
  unique-name validation, and `HasLoad` enforcement.

---

## Notes

- This task is low-complexity but depends on TASK-07 for the `Prosumers` config schema.
  Implementing TASK-01 first (which introduces `ProsumerCapabilities` and updates
  `World.AddProsumer` signature) still unblocks the runtime behavior safely.
- The `dutchAuctioneerAgent` in `Program.cs` is currently commented out. Add a
  `"HasAuction": false` capability flag here as a placeholder for when EPIC-04 lands.
