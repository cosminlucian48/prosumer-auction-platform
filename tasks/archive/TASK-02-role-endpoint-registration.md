# TASK-02: Role Endpoint Registration

**Epic**: [EPIC-02: Modular Prosumer Architecture](EPIC-02-modular-prosumer-architecture.md)  
**Priority**: High  
**Complexity**: High  
**Status**: Completed (2026-04-16)  
**Depends on**: TASK-01 (dynamic readiness), TASK-04 (MessageTypes grouping)

---

## Problem

`ProsumerAgent` currently resolves component addresses by calling hardcoded name helpers:

```csharp
Send(AgentNames.GetBatteryName(this.Name), Utils.Str(MessageTypes.StoreEnergy, ...));
Send(AgentNames.GetBatteryName(this.Name), Utils.Str(MessageTypes.ConsumeEnergy, ...));
```

This creates two coupling problems:

1. **Name coupling** — replacing `ProsumerBatteryAgent` with a different storage agent
   (e.g. a shared VPP buffer agent with a different naming convention) requires changing
   every `Send(...)` call inside `ProsumerAgent`.

2. **Existence coupling** — the prosumer must know at *compile time* which components it
   has, and guard every `Send(...)` with a capability check. With a role registry, the
   check becomes "is the role registered?" — one location only.

---

## Solution

### Protocol change: `component_ready` carries a role label

Instead of the bare `component_ready` message each component sends today, include a role:

```
component_ready battery
component_ready generator
component_ready load
```

The `MessageTypes.ComponentReady` constant already exists — only the payload changes.

### Role registry in `ProsumerAgent`

```csharp
// Maps role label → actual agent name for Send() calls.
private readonly Dictionary<string, string> _roleRegistry = new();
```

### Updated `HandleDependencyReady`

```csharp
private void HandleDependencyReady(string sender, string role)
{
    _roleRegistry[role] = sender;           // register actual name under role
    _prosumerSetupReadiness[role] = true;   // use role as readiness key (not raw agent name)

    if (_hasStartedProsumerComponents) return;

    bool allReady = _prosumerSetupReadiness.Values.All(r => r);
    if (allReady)
    {
        _hasStartedProsumerComponents = true;
        SendToMany(_roleRegistry.Values.Union(new[]{ AgentNames.EnergyMarket }).ToList(),
                   MessageTypes.ProsumerStart);
    }
}
```

### `SendToRole` helper

```csharp
private void SendToRole(string role, string content)
{
    if (_roleRegistry.TryGetValue(role, out string agentName))
        Send(agentName, content);
    else
        Log.Warning("No agent registered for role {Role} — message dropped: {Content}", role, content);
}
```

### Replace all direct name calls

| Before | After |
|--------|-------|
| `Send(AgentNames.GetBatteryName(this.Name), ...)` | `SendToRole("battery", ...)` |
| `Send(AgentNames.GetLoadName(this.Name), ...)` | `SendToRole("load", ...)` |
| `Send(AgentNames.GetGeneratorName(this.Name), ...)` | `SendToRole("generator", ...)` |

### Component side: announce role in `Setup()`

Each component agent calls this in Setup() or when handling `prosumer_start`:

```csharp
// ProsumerBatteryAgent
Send(_prosumerName, Utils.Str(MessageTypes.ComponentReady, "battery"));

// ProsumerLoadAgent
Send(_prosumerName, Utils.Str(MessageTypes.ComponentReady, "load"));

// ProsumerGeneratorAgent
Send(_prosumerName, Utils.Str(MessageTypes.ComponentReady, "generator"));
```

### `_prosumerSetupReadiness` key change

Currently keyed by raw agent name (`"prosumer1_battery"`). After this task, keyed by role
label (`"battery"`). This removes the entire dependency on `AgentNames` inside
`ProsumerAgent.Setup()`.

```csharp
// Setup() — dynamically build from capabilities, keyed by role:
if (_capabilities.HasBattery)   _prosumerSetupReadiness["battery"]   = false;
if (_capabilities.HasGenerator) _prosumerSetupReadiness["generator"] = false;
if (_capabilities.HasLoad)      _prosumerSetupReadiness["load"]      = false;
_prosumerSetupReadiness["energy_market"] = false;
```

---

## Files to Change

| File | Change |
|------|--------|
| `Agents/Prosumer/ProsumerAgent.cs` | Add `_roleRegistry`; `SendToRole` helper; update `HandleDependencyReady`; replace all `GetBatteryName` calls |
| `Agents/Prosumer/Components/ProsumerBatteryAgent.cs` | Include role in `component_ready` payload |
| `Agents/Prosumer/Components/ProsumerLoadAgent.cs` | Include role in `component_ready` payload |
| `Agents/Prosumer/Components/ProsumerGeneratorAgent.cs` | Include role in `component_ready` payload |
| `Agents/EnergyMarket/EnergyMarketAgent.cs` | Include role `"energy_market"` in `find_prosumers` / readiness message |
| `Constants/MessageTypes.cs` | No constant changes needed; `ComponentReady` is already defined |

---

## Acceptance Criteria

- `ProsumerAgent` contains zero calls to `AgentNames.GetBatteryName(...)`,
  `AgentNames.GetLoadName(...)`, or `AgentNames.GetGeneratorName(...)`.
- Swapping `ProsumerBatteryAgent` for a custom storage agent only requires registering
  it under role `"battery"` and naming it differently in `World` — zero changes in
  `ProsumerAgent`.
- If `SendToRole` is called with a role that has no registered agent (e.g. battery role
  when HasBattery = false), a warning is logged and the message is dropped cleanly — no
  exception.
- Readiness gate works identically to current behaviour for fully-equipped prosumers.

---

## Notes

- The role name strings (`"battery"`, `"load"`, `"generator"`, `"energy_market"`) should
  be extracted as constants, e.g. in `Constants/AgentRoles.cs`, to avoid magic strings.
  Keep `AgentNames.cs` for the actual name helpers used only in `World`.
- After this task, `AgentNames.GetBatteryName(...)` is called only in `World.AddProsumer`
  when registering the component — one place. `AgentNames.cs` becomes World-only.
- This enables a future `ProsumerAuctionAgent` to announce role `"auction"` and be reached
  via `SendToRole("auction", ...)` without any prosumer core changes.
