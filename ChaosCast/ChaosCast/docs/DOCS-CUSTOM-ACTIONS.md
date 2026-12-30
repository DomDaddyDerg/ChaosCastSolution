# DOCS-CUSTOM-ACTIONS — Custom Action Builder Reference

**Version:** 1.0  
**Phase:** 12 (Advanced Features & Polish)  
**Last Updated:** 2025

---

## Overview

The Custom Action Builder lets you define **composite actions** entirely in `ModConfig/ChaosCast/ChaosCastConfig.json` — no C# code required. A single Streamer.bot command can trigger a sequence of built-in actions with delays, conditions, repeats, and per-step target overrides.

Hot-reloadable via `/cast reload`.

---

## JSON Schema Reference

Custom actions live in the inner `"CustomActions"` dictionary, inside the `"CustomActions"` section of `ChaosCastConfig.json`. The dictionary key is the **action ID** — the value you send from Streamer.bot.

```json
"CustomActions": {
  "EnableCustomActions": true,
  "CustomActions": {
    "<actionId>": {
      "DisplayName": "Friendly Name",
      "Description": "Admin notes (optional)",
      "Steps": [ ... ],
      "KarmaWeight": null,
      "CooldownOverride": null,
      "Enabled": true
    }
  }
}
```

### Top-Level Toggle

| Field | Type | Default | Description |
|---|---|---|---|
| `EnableCustomActions` | bool | `true` | Master toggle — disables all custom actions when `false` |

### CustomActionDefinition

| Field | Type | Default | Description |
|---|---|---|---|
| `DisplayName` | string | `""` | Friendly name shown in chat messages. Falls back to the action ID if empty |
| `Description` | string | `""` | Admin reference only — not shown in-game |
| `Steps` | array | `[]` | Ordered list of `CustomActionStep` objects (see below) |
| `KarmaWeight` | int? | `null` | Karma applied at the custom-action level. `null` = no karma from this action |
| `CooldownOverride` | double? | `null` | Per-action cooldown in seconds. `null` = uses default cooldown settings |
| `Enabled` | bool | `true` | Toggle without removing the definition |

### CustomActionStep

| Field | Type | Default | Description |
|---|---|---|---|
| `Action` | string | `""` | **Required.** Built-in action ID to execute (e.g., `"heal"`, `"voidrift"`) |
| `Delay` | int | `0` | Milliseconds to wait before this step executes. Delays accumulate across steps |
| `Condition` | string | `""` | Condition expression that must be true for this step to run. Empty = always run |
| `ConditionFailBehavior` | string | `"Skip"` | `"Skip"` = skip this step, continue chain. `"Abort"` = stop entire chain |
| `OverrideTarget` | string | `""` | Override target for this step. `"self"` = the sender, `"random"` = random player, or a specific player name |
| `ExtraData` | string | `""` | Pass-through data for actions that need it (e.g., item code for `give`) |
| `RepeatCount` | int | `1` | Execute this step N times (clamped 1–10) |

---

## Condition Syntax Reference

Conditions are simple expressions in the format `field operator value`.

### Supported Fields

| Field | Example | What It Reads |
|---|---|---|
| `health` | `"health < 50"` | Target player's HP as a percentage (0–100) |
| `stability` | `"stability < 0.3"` | Target player's temporal stability (0.0–1.0) |
| `time` | `"time == night"` | World hour. Symbolic: `night` (20–06), `day` (06–20), `dawn` (05–08), `dusk` (17–20). Or numeric hour |
| `karma` | `"karma < -5"` | Target player's karma value from the karma system |
| `holding` | `"holding == hammer"` | Contains-match on the target's right-hand item code path |
| `chance` | `"chance 40"` | 40% probability roll (special syntax — no operator needed) |

### Supported Operators

`<`, `>`, `<=`, `>=`, `==`, `!=`

### Special Rules

- **Empty/missing condition** → always `true` (step runs unconditionally)
- **Unknown field** → logs a warning, evaluates to `false`
- **Malformed expression** → logs a warning, evaluates to `false` (never crashes)
- **`chance`** uses special syntax: `"chance <number>"` — no operator between field and value

---

## Changing a Default Action

Default actions such as `heal`, `feed` and `spawnwolf` are not defined here. They live in `ModConfig/ChaosCast/ActionDefinitions.json` on the server.

1. Back up the file.
2. Find the action by its ID and edit the `Parameters` of its effects. For example, `feed` restores the `amount` set on its `ModifySaturation` effect.
3. Run `/cast reload` as an admin.

The mod creates this file once and never overwrites your copy, so fixes to the defaults do not reach an existing file. To take the current defaults, move the file elsewhere and restart. See [`DOCS-ACTION-FRAMEWORK.md`](DOCS-ACTION-FRAMEWORK.md) for the format and [`DOCS-EFFECT-TYPES-REFERENCE.md`](DOCS-EFFECT-TYPES-REFERENCE.md) for effect parameters.

---

## Step-by-Step Guide: Creating Your First Custom Action

### 1. Open `ChaosCastConfig.json`

Find the `"CustomActions"` section (or add it after the last existing property).

### 2. Add a new entry

```json
"CustomActions": {
  "EnableCustomActions": true,
  "CustomActions": {
    "myaction": {
      "DisplayName": "My First Action",
      "Description": "Heals the target, then spawns a chicken.",
      "Steps": [
        { "Action": "heal", "Delay": 0 },
        { "Action": "spawnchicken", "Delay": 2000 }
      ],
      "Enabled": true
    }
  }
}
```

### 3. Reload in-game

Run `/cast reload` as an admin.
```
[StreamerBot] Custom actions loaded: 1 enabled, 0 disabled, 0 warnings
```

### 4. Test it

Run `/cast custom test myaction` to execute it on yourself.

### 5. Trigger from Streamer.bot

In Streamer.bot, create a sub-action that sends:
```json
{"action": "myaction", "target": "DomDaddyDerg", "viewer": "SomeViewer"}
```

That's it — the same HTTP POST format used for every built-in action.

---

## Examples

### Cursed Blessing
Heal the target, then 3 seconds later tear reality around them.

```json
"cursedblessing": {
  "DisplayName": "Cursed Blessing",
  "Description": "Heal the target, then tear reality around them 3 seconds later.",
  "Steps": [
    { "Action": "heal", "Delay": 0 },
    { "Action": "voidrift", "Delay": 3000 }
  ],
  "KarmaWeight": -1,
  "Enabled": true
}
```

### Emergency Kit
If the player's health is below 30%, give them the full rescue package. Otherwise, just a snack.

```json
"emergencykit": {
  "DisplayName": "Emergency Kit",
  "Description": "If health is low, full rescue package. Otherwise just a snack.",
  "Steps": [
    { "Action": "heal", "Delay": 0, "Condition": "health < 30" },
    { "Action": "feed", "Delay": 500, "Condition": "health < 30" },
    { "Action": "speed", "Delay": 1000, "Condition": "health < 30", "ConditionFailBehavior": "Skip" },
    { "Action": "feed", "Delay": 0, "Condition": "health >= 30" }
  ],
  "KarmaWeight": 2,
  "Enabled": true
}
```

### Night Terror
Plunge the world into darkness, spawn drifters, then unleash a storm.

```json
"nightterror": {
  "DisplayName": "Night Terror",
  "Description": "Plunge the world into darkness, then unleash drifters and a storm.",
  "Steps": [
    { "Action": "night", "Delay": 0 },
    { "Action": "spawndrifter", "Delay": 2000, "RepeatCount": 2 },
    { "Action": "storm", "Delay": 1000 }
  ],
  "KarmaWeight": -3,
  "CooldownOverride": 45.0,
  "Enabled": true
}
```

### Lucky Roll
Roll the dice — chance-gated rewards with different probabilities.

```json
"luckyroll": {
  "DisplayName": "Lucky Roll",
  "Description": "Roll the dice — meteoric iron, a tool, or trash. Only one hits.",
  "Steps": [
    { "Action": "meteoriron", "Delay": 0, "Condition": "chance 50", "ConditionFailBehavior": "Skip" },
    { "Action": "tooldrop", "Delay": 0, "Condition": "chance 30", "ConditionFailBehavior": "Skip" },
    { "Action": "trash", "Delay": 0, "Condition": "chance 20", "ConditionFailBehavior": "Skip" }
  ],
  "Enabled": true
}
```

### Blacksmith's Gamble (target override example)
Stoke the forge for the target, but also heal yourself.

```json
"blacksmithgamble": {
  "DisplayName": "Blacksmith's Gamble",
  "Steps": [
    { "Action": "stoke", "Delay": 0 },
    { "Action": "heal", "Delay": 1000, "OverrideTarget": "self" }
  ],
  "Enabled": true
}
```

---

## Admin Commands

| Command | Description |
|---|---|
| `/cast custom list` | List all custom actions (ID, display name, step count, ON/OFF) |
| `/cast custom info <id>` | Show detailed steps, conditions, delays for a specific action |
| `/cast custom enable <id>` | Enable a custom action at runtime |
| `/cast custom disable <id>` | Disable a custom action at runtime |
| `/cast custom test <id>` | Execute as admin (self-target, bypasses cooldowns) |
| `/cast status` | Shows custom action count in the status summary |
| `/cast reload` | Reloads config — picks up new/changed custom actions |

---

## Troubleshooting

### "Unknown action" in chat
- The action ID in your Streamer.bot payload must **exactly match** the dictionary key in `CustomActions` (case-insensitive)
- Check that `EnableCustomActions` is `true`
- Check that the specific action has `"Enabled": true`
- Run `/cast custom list` to see what's loaded

### Steps not executing
- Check the server log for `[CustomAction]` or `[ConditionEvaluator]` warnings
- A condition evaluating to `false` will skip (or abort) the step silently — check your condition syntax
- If using `"ConditionFailBehavior": "Abort"`, a failed condition stops the **entire chain**

### "Conflicts with a built-in action name"
- If your custom action ID matches a built-in (e.g., `"heal"`), the built-in **always wins**
- Rename your custom action to something unique (e.g., `"superheal"`)

### Recursive action detected / auto-disabled
- A custom action step **cannot** reference another custom action — only built-in actions
- The validator will auto-disable the offending action and log an error
- Fix: change the step to reference built-in actions directly

### Condition always false
- `health` is a **percentage** (0–100), not raw HP. Use `"health < 50"` not `"health < 7.5"`
- `stability` is 0.0–1.0. Use `"stability < 0.3"` not `"stability < 30"`
- `chance` expects a number 0–100. `"chance 40"` = 40% probability
- `time` symbolic values: `night`, `day`, `dawn`, `dusk`. Or use numeric hours: `"time < 6"`

### RepeatCount not working
- Clamped to 1–10. Values above 10 are clamped with a warning in the log
- Repeats execute at the same delay offset (no additional gap between repeats)

---

## Limitations & Safety Constraints

| Constraint | Value | Reason |
|---|---|---|
| Max accumulated delay | 60,000ms (60s) | Prevents runaway chains that execute minutes later |
| Max repeat count | 10 | Prevents action spam from a single step |
| No recursion | Custom actions can only call built-in actions | Prevents infinite loops |
| Built-in priority | Built-in actions always win on name conflict | Prevents overriding core functionality |
| Main thread execution | All steps run on the main game thread | Vintage Story API requirement |
| Hot-reload | Changes take effect on `/cast reload` | No server restart needed |
| Enable/disable is runtime-only | `/cast custom enable/disable` does not persist to JSON |

---

## File Locations

| File | Purpose |
|---|---|
| `ModConfig/ChaosCast/ChaosCastConfig.json` | Define custom actions here |
| `ModConfig/ChaosCast/ActionDefinitions.json` | Change default actions here |
| `src/Config/CustomActionDefinition.cs` | Data model for action definitions |
| `src/Config/CustomActionStep.cs` | Data model for individual steps |
| `src/Helpers/ConditionEvaluator.cs` | Parses and evaluates condition expressions |
| `src/Helpers/CustomActionExecutor.cs` | Executes step sequences with delays and conditions |
| `src/Helpers/CustomActionValidator.cs` | Validates definitions on config load |
