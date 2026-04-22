# Action Framework Architecture

How the JSON-driven action pipeline works — from `ActionDefinitions.json` through `ActionRegistry` to `EffectExecutor`.

---

## Overview

All viewer-triggered actions flow through a three-stage pipeline:

```
ActionDefinitions.json
       ↓  (loaded at startup by ActionRegistry)
  ActionRegistry
       ↓  (lookup by ActionId)
  EffectExecutor.ExecuteAction()
       ↓  (dispatches each Effect in sequence)
  Effect Handler (e.g. ModifyHealth, SpawnEntity, …)
```

The switch statement in `ChaosCastModSystem.ExecuteAction()` is a legacy fallback for a small set of stateful actions (voting, karma, chains, `temporalsanctuary`, `ping`, `bounty`) that cannot be expressed as effect chains. The JSON pipeline is checked first for every incoming action; the switch is only reached when `ActionRegistry` returns no match.

---

## Stage 1 — ActionDefinitions.json

`ActionDefinitions.json` (project root, copied to output directory) defines every JSON-driven action as a named entry under the `"Actions"` key.

### File structure

```json
{
  "Actions": {
    "heal": {
      "ActionId": "heal",
      "DisplayName": "Heal",
      "Category": "light",
      "Karma": 2,
      "Cooldown": 10,
      "Cost": 0,
      "Effects": [
        { "Type": "ModifyHealth", "Parameters": { "amount": 10, "mode": "add" } },
        { "Type": "PlaySound",    "Parameters": { "sound": "heal" } }
      ],
      "RequiredMod": "",
      "Enabled": true
    }
  }
}
```

### ActionDefinition schema

| Field | Type | Default | Description |
|---|---|---|---|
| `ActionId` | string | — | Unique key; must match the dictionary key in `"Actions"` |
| `DisplayName` | string | — | Human-readable name shown in logs and HUD |
| `Category` | string | — | `"light"`, `"dark"`, or `"neutral"` — drives karma and escalation |
| `Karma` | int | 0 | Points added to the karma score when triggered |
| `Cooldown` | double | 0 | Per-action cooldown in seconds |
| `Cost` | int | 0 | Channel-point cost (informational; not enforced by the mod) |
| `Effects` | EffectDefinition[] | — | Ordered list of effects to execute |
| `RequiredMod` | string | `""` | If non-empty, action is skipped when the named mod is absent |
| `Enabled` | bool | `true` | Set to `false` to disable an action without removing it |

### EffectDefinition schema

| Field | Type | Description |
|---|---|---|
| `Type` | string | Effect type name (case-insensitive); must match a registered handler |
| `Parameters` | object | Key/value pairs passed to the handler; values can be strings, numbers, booleans, arrays, or nested objects |

---

## Stage 2 — ActionRegistry

`ActionRegistry` (in `src/Helpers/ActionRegistry.cs`) is responsible for loading, validating, and hot-reloading action definitions.

### Startup

On `ModSystem.StartServerSide()`, `ActionRegistry.Initialize(sapi, jsonPath)` is called:

1. Resolves the definitions path relative to the **Vintage Story ModData folder** (not the mod root). This lets the server operator override the file without redeploying the mod.
2. Deserializes the JSON into an `ActionDefinitionCollection`.
3. Logs the count of loaded actions.
4. If `ValidateActionsOnStartup` is `true` (default), logs warnings for any `Enabled` actions whose `RequiredMod` is not loaded.

### Lookup

```csharp
if (actionRegistry.TryGetAction(actionId, out var definition))
{
    effectExecutor.ExecuteAction(definition, context);
}
```

`TryGetAction` performs a case-insensitive lookup by `ActionId`. Returns `false` for unknown or `Enabled: false` actions.

### Hot-reload

Sending `/cast reload` (server command) calls `ActionRegistry.Reload()`, which re-reads the JSON file without restarting the server. Useful for tuning actions live during a stream.

---

## Stage 3 — EffectExecutor

`EffectExecutor` (in `src/Helpers/EffectExecutor.cs`) iterates through an action's `Effects` list and dispatches each one to the matching handler.

### Execution flow

```csharp
foreach (var effect in action.Effects)
{
    // merge ExtraData → effect.Parameters, then call handler
}
```

Effects run **sequentially** on the **main server thread**. All game-world mutations are already on the correct thread because `OnServerReceivedPacket` enqueues execution via `sapi.Event.EnqueueMainThreadTask`.

### ExtraData parameter injection

Some actions require runtime parameters that cannot be hardcoded in JSON — for example, the `teleport` action receives coordinates from the Streamer.bot payload, and the `give` action receives an item code chosen by the viewer.

When the packet's `ExtraData` field is non-empty, `ExecuteAction` deserializes it as `Dictionary<string, object>` and **merges its keys into each effect's Parameters before dispatch**. ExtraData keys override JSON-defined keys, allowing the same action definition to be driven by dynamic viewer input.

Example — `teleport` packet sends `ExtraData: {"x":512,"y":65,"z":-200}`:

```json
{
  "ActionId": "teleport",
  "Effects": [
    {
      "Type": "TeleportPlayer",
      "Parameters": {}
    }
  ]
}
```

At runtime, `TeleportPlayer` receives `{ "x": 512, "y": 65, "z": -200 }` injected from ExtraData.

### Error handling

Each effect handler is wrapped in a `try-catch`. A failing effect logs an error with the stack trace and **does not abort the remaining effects** in the action. Unknown effect types log a warning and are silently skipped.

---

## Legacy Switch Fallback

A small number of actions are handled by a hardcoded `switch` in `ChaosCastModSystem.ExecuteAction()`. These actions involve stateful subsystems that cannot be expressed as a simple effect chain:

| ActionId | Reason for switch |
|---|---|
| `vote_for_chaos`, `vote_for_order`, `vote_submit`, `vote_skip` | Voting state machine with phase tracking |
| `karma_status`, `karma_check`, `karma_reset` | Cross-player karma scoreboard queries |
| `chains`, `unchains` | Persistent effect timer management |
| `temporalsanctuary` | Grants temporal sanctuary buff via reflection |
| `ping` | Server echo / latency diagnostic |
| `bounty` | BountyManager stateful activation |

**Do not add new cases to the switch.** New actions must use the JSON pipeline.

---

## Adding a New Action

1. Add an entry to `ActionDefinitions.json` under the `"Actions"` key.
2. Choose one or more effect types from [`DOCS-EFFECT-TYPES-REFERENCE.md`](DOCS-EFFECT-TYPES-REFERENCE.md).
3. Set `Category`, `Karma`, `Cooldown`, and `Effects` appropriately.
4. If the action needs runtime parameters from the Streamer.bot payload, leave those `Parameters` fields empty or omitted — they will be injected via ExtraData.
5. Send `/cast reload` in-game to hot-reload without restarting.

---

## Stub Effect Types

Three registered effect types are placeholders that **do nothing at runtime** (they log a warning and return):

| Type | Intended use | Status |
|---|---|---|
| `ExecuteRandomActions` | Pick N random actions from a named pool | Stub — requires callback to ModSystem |
| `ExecuteActionSequence` | Execute a sequence of actions with delays | Stub — requires callback to ModSystem |
| `Delay` | Pause between effects in a chain | Stub — async delay requires RegisterCallback restructure |

Do not use these in production `ActionDefinitions.json` entries. All other 26 registered types are fully functional.
