# Effect Types Reference

Complete reference for all effect types registered in `EffectExecutor`. Use these as building blocks in `ActionDefinitions.json`.

26 effect types are fully functional. 3 are stubs (noted at the bottom).

---

## How to read this document

Each entry lists:
- **Parameters** table — name, type, default (if optional), and description
- **JSON example** — minimal snippet showing the effect in context

Parameter types follow C# conventions: `double`, `int`, `float`, `bool`, `string`, `string[]`, `object`.

`{viewer}` and `{target}` are template variables substituted at runtime in message strings.

---

## Core Effects (10)

---

### ModifyHealth

Add to or set the player's current health.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `amount` | double | — | HP to add (positive) or remove (negative) |
| `mode` | string | `"add"` | `"add"` to adjust current HP; `"set"` to set HP to exact value |

```json
{
  "Type": "ModifyHealth",
  "Parameters": { "amount": 10, "mode": "add" }
}
```

---

### ModifyTemporalStability

Adjust the player's temporal stability (0.0–1.0 scale).

| Parameter | Type | Default | Description |
|---|---|---|---|
| `amount` | double | — | Amount to add; use negative to drain stability |

```json
{
  "Type": "ModifyTemporalStability",
  "Parameters": { "amount": -0.3 }
}
```

---

### ModifySaturation

Add to or set the player's food saturation.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `amount` | double | — | Saturation points to add or set (game units; max ≈ 3000) |
| `mode` | string | `"add"` | `"add"` or `"set"` |

```json
{
  "Type": "ModifySaturation",
  "Parameters": { "amount": 600, "mode": "add" }
}
```

---

### ModifySpeed

Apply a movement speed multiplier for a duration.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `multiplier` | double | — | Speed multiplier (e.g., `1.5` = 50% faster, `0.4` = slow) |
| `duration` | int | `30` | Duration in seconds before the effect is removed |

```json
{
  "Type": "ModifySpeed",
  "Parameters": { "multiplier": 1.5, "duration": 30 }
}
```

---

### DamagePlayer

Deal direct damage to the player.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `amount` | double | — | Damage amount in half-hearts |
| `damageType` | string | `"Poison"` | Vintage Story damage type name (e.g., `"Poison"`, `"BluntAttack"`, `"Fire"`) |

```json
{
  "Type": "DamagePlayer",
  "Parameters": { "amount": 4, "damageType": "Poison" }
}
```

---

### PlaySound

Play a named sound effect at the player or at a fixed position. Supports 4 sound sources: built-in aliases (12), config aliases, bundled .ogg files, and user .ogg files. See [DOCS-CUSTOM-SOUNDS.md](DOCS-CUSTOM-SOUNDS.md) for full sound system documentation.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `sound` | string | — | Sound alias or asset path. Examples: `"void"` (built-in), `"epic"` (config alias), `"example_test"` (bundled .ogg), `"mysound"` (user .ogg), `"game:sounds/effect/chime"` (raw asset path) |
| `atPlayer` | bool | `true` | `true` = play at target player position; `false` = play at world origin (not recommended) |
| `volume` | float | *(from sound definition)* | **Optional.** Volume multiplier override (0.0 = silent, 1.0 = normal, 2.0 = double). Overrides the sound's default volume. |
| `range` | float | *(from sound definition)* | **Optional.** Hearing distance override in blocks. Overrides the sound's default range. |

**Built-in Sound Aliases (12):**
- `void`, `astral`, `fire`, `steam`, `toolbreak`, `anvil`, `teleport`, `hurt`, `crash`, `deepbell`, `wolf`, `locust`

**Custom Sound Sources:**
- **Config Aliases:** Define in `StreamerBotConfig.json` under `CustomSounds.CustomSoundAliases`
- **Bundled Sounds:** `.ogg` files in `assets/twitchvsintegrationproject/sounds/custom/` (mod developer)
- **User Sounds:** `.ogg` files in `ModConfig/TwitchVsIntegration/CustomSounds/` (streamer-added, requires FTP on hosted servers)

**Priority Order:** Config aliases (highest) → User .ogg → Bundled .ogg → Built-in aliases (lowest)

**Examples:**

```json
// Basic usage with built-in alias
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "void", 
    "atPlayer": true 
  }
}

// With volume override (make it louder)
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "astral", 
    "atPlayer": true,
    "volume": 1.5
  }
}

// With range override (wider hearing distance)
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "crash", 
    "atPlayer": true,
    "range": 64.0
  }
}

// With both overrides
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "deepbell", 
    "atPlayer": true,
    "volume": 2.0,
    "range": 96.0
  }
}

// Using config alias
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "epic", 
    "atPlayer": true 
  }
}

// Using bundled sound
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "example_epic", 
    "atPlayer": true 
  }
}

// Using raw game asset path
{
  "Type": "PlaySound",
  "Parameters": { 
    "sound": "game:sounds/effect/translocate-breakdimension", 
    "atPlayer": true 
  }
}
```

**Testing:**
- Use `/streamerbot sounds list` to see all available sounds
- Use `/streamerbot sounds test <soundName>` to play at your location
- Use `/streamerbot sounds reload` after config changes

**Related Config:**
```json
{
  "CustomSounds": {
    "EnableCustomSounds": true,
    "CustomSoundAliases": {
      "epic": {
        "AssetPath": "game:sounds/effect/translocate-breakdimension",
        "Range": 48.0,
        "Volume": 1.5
      }
    }
  }
}
```

---

### SpawnParticles

Spawn a particle effect at the player or at a fixed position.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `particleType` | string | — | Particle type enum name (e.g., `"Heal"`, `"Poison"`, `"Void"`, `"Astral"`, `"Fire"`, `"Spark"`) |
| `atPlayer` | bool | `true` | `true` = spawn at player position; `false` = spawn at world origin |

```json
{
  "Type": "SpawnParticles",
  "Parameters": { "particleType": "Heal", "atPlayer": true }
}
```

---

### SendChatMessage

Send a message to the targeted player only.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `message` | string | — | Message text; supports `{viewer}` and `{target}` placeholders |
| `chatType` | string | `"Notification"` | Vintage Story `EnumChatType` (e.g., `"Notification"`, `"AllGroups"`, `"OwnMessage"`) |

```json
{
  "Type": "SendChatMessage",
  "Parameters": {
    "message": "💚 {viewer} healed {target} for 10 HP!",
    "chatType": "Notification"
  }
}
```

---

### BroadcastMessage

Send a message to all online players.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `message` | string | — | Message text; supports `{viewer}` and `{target}` placeholders |
| `chatType` | string | `"Notification"` | Vintage Story `EnumChatType` |

```json
{
  "Type": "BroadcastMessage",
  "Parameters": {
    "message": "🌍 {viewer} triggered a server-wide event on {target}!",
    "chatType": "Notification"
  }
}
```

---

### SpawnEntity

Spawn one or more entities near the player using their `AssetLocation` code.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `entityCode` | string | — | Full entity AssetLocation (e.g., `"game:drifter-surface"`, `"game:wolf-male"`) |
| `count` | int | `1` | Number of entities to spawn |
| `radius` | double | `5` | Max spawn distance from the player in blocks |

Entities are placed on the surface (rain map height) within the given radius.

```json
{
  "Type": "SpawnEntity",
  "Parameters": { "entityCode": "game:drifter-surface", "count": 2, "radius": 5 }
}
```

---

## Advanced Effects (12 functional)

---

### SpawnItemEntity

Drop item stacks near the player. Accepts both a JSON-defined `itemCode` and a runtime `item` parameter injected via ExtraData (used by the `give` action).

| Parameter | Type | Default | Description |
|---|---|---|---|
| `itemCode` | string | — | Full item or block AssetLocation (e.g., `"game:ingot-iron"`) |
| `item` | string | — | Alias for `itemCode` (used when injected from ExtraData) |
| `count` | int | `1` | Number of stacks to drop |
| `radius` | double | `5` | Scatter radius in blocks |

```json
{
  "Type": "SpawnItemEntity",
  "Parameters": { "itemCode": "game:ingot-meteoriciron", "count": 1, "radius": 3 }
}
```

---

### TeleportPlayer

Move the player to specific coordinates or a random nearby location.

**Fixed coordinates mode:**

| Parameter | Type | Default | Description |
|---|---|---|---|
| `x` | double | — | World X coordinate |
| `y` | double | — | World Y coordinate (adjusted to surface if >10 blocks off) |
| `z` | double | — | World Z coordinate |

**Random mode:**

| Parameter | Type | Default | Description |
|---|---|---|---|
| `random` | bool | `false` | Set `true` to teleport to a random nearby location |
| `randomRadius` | double | `100` | Maximum distance in blocks for random teleport |

Fixed coordinates can also be supplied at runtime via ExtraData (enabling viewer-chosen teleport destinations).

```json
{ "Type": "TeleportPlayer", "Parameters": { "random": true, "randomRadius": 200 } }
```

```json
{ "Type": "TeleportPlayer", "Parameters": { "x": 512, "y": 65, "z": -200 } }
```

---

### SetWeather

Change the weather system state via reflection (version-tolerant; logs a warning if API has changed).

| Parameter | Type | Default | Description |
|---|---|---|---|
| `weatherType` | string | `"rain"` | `"clear"`, `"rain"`, or `"storm"` |

```json
{
  "Type": "SetWeather",
  "Parameters": { "weatherType": "storm" }
}
```

---

### SetTime

Set the world time of day.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `hour` | double | — | Target hour (0.0–24.0) |
| `timeOfDay` | string | — | Named preset: `"dawn"` / `"sunrise"` (6:00), `"noon"` / `"day"` (12:00), `"dusk"` / `"sunset"` (18:00), `"midnight"` / `"night"` (0:00) |

`timeOfDay` takes precedence over `hour` when both are provided.

```json
{
  "Type": "SetTime",
  "Parameters": { "timeOfDay": "midnight" }
}
```

---

### ModifyForgeTemperature

Find the nearest forge (firepit) within a radius and adjust its temperature.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `mode` | string | `"add"` | `"add"` to adjust by amount; `"optimal"` to set to 1100°C (ideal smithing temp) |
| `amount` | float | — | Temperature delta in °C (used only in `"add"` mode; negative to cool) |
| `searchRadius` | double | `5` | Search radius in blocks |

```json
{ "Type": "ModifyForgeTemperature", "Parameters": { "mode": "optimal" } }
```

```json
{ "Type": "ModifyForgeTemperature", "Parameters": { "mode": "add", "amount": -800 } }
```

---

### ModifyHeldItemDurability

Damage or repair the item in the player's active hotbar slot.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `amount` | int | — | Durability change (positive = repair, negative = damage) |
| `mode` | string | `"add"` | `"add"` to adjust; `"set"` to set remaining durability to exact value |

Silently skips if the player holds nothing or holds an item without durability.

```json
{
  "Type": "ModifyHeldItemDurability",
  "Parameters": { "amount": -50, "mode": "add" }
}
```

---

### DropHeldItem

Force the player to drop one of whatever they are holding. Silently skips if holding nothing.

No parameters.

```json
{
  "Type": "DropHeldItem",
  "Parameters": {}
}
```

---

### BreakHeldItem

Destroy the held item with a configurable probability.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `chance` | double | `0.4` | Probability 0.0–1.0 that the item is destroyed (0.4 = 40% chance) |

Silently skips if holding nothing or an item without durability tracking.

```json
{
  "Type": "BreakHeldItem",
  "Parameters": { "chance": 0.5 }
}
```

---

### PlaceBlock

Place a block at absolute world coordinates or at an offset relative to the player.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `blockCode` | string | — | Full block AssetLocation (e.g., `"game:fire"`, `"game:sand-normal"`) |
| `x` | int | — | Absolute world X (use this OR offsetX) |
| `y` | int | — | Absolute world Y |
| `z` | int | — | Absolute world Z |
| `offsetX` | int | `0` | Offset from player X (used when `x` is not provided) |
| `offsetY` | int | `1` | Offset from player Y |
| `offsetZ` | int | `0` | Offset from player Z |

```json
{ "Type": "PlaceBlock", "Parameters": { "blockCode": "game:fire", "offsetY": 0 } }
```

---

### RemoveBlock

Remove the block at absolute world coordinates or at an offset relative to the player. Replaces it with air.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `x` | int | — | Absolute world X (use this OR offsetX) |
| `y` | int | — | Absolute world Y |
| `z` | int | — | Absolute world Z |
| `offsetX` | int | `0` | Offset from player X |
| `offsetY` | int | `1` | Offset from player Y |
| `offsetZ` | int | `0` | Offset from player Z |

```json
{ "Type": "RemoveBlock", "Parameters": { "offsetX": 0, "offsetY": 0, "offsetZ": 0 } }
```

---

### ConditionalEffect

Execute a nested effect only when a runtime condition is met. Optionally execute a different effect when the condition is not met.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `condition` | string | — | Condition to evaluate (see table below) |
| `threshold` | double | varies | Comparison value for health/stability conditions |
| `chance` | double | `0.5` | Probability for the `"chance"` condition |
| `trueEffect` | object | — | EffectDefinition object to run when condition is `true` |
| `falseEffect` | object | — | EffectDefinition object to run when condition is `false` (optional) |

**Supported conditions:**

| Condition | Description |
|---|---|
| `"health_below"` | Player's current HP < `threshold` |
| `"health_above"` | Player's current HP > `threshold` |
| `"stability_below"` | Temporal stability < `threshold` (0.0–1.0) |
| `"stability_above"` | Temporal stability > `threshold` |
| `"time_day"` | Server time is between 06:00 and 18:00 |
| `"time_night"` | Server time is outside 06:00–18:00 |
| `"chance"` | Random roll < `chance` |

```json
{
  "Type": "ConditionalEffect",
  "Parameters": {
    "condition": "health_below",
    "threshold": 5,
    "trueEffect": {
      "Type": "ModifyHealth",
      "Parameters": { "amount": 5, "mode": "add" }
    },
    "falseEffect": {
      "Type": "DamagePlayer",
      "Parameters": { "amount": 3, "damageType": "Poison" }
    }
  }
}
```

---

## Additional Effects (4)

---

### ModifyTemporalStabilityRadius

Apply a temporal stability change to all online players within a radius of the target player.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `amount` | double | — | Stability delta per player (positive or negative) |
| `radius` | double | `20` | Radius in blocks |

```json
{
  "Type": "ModifyTemporalStabilityRadius",
  "Parameters": { "amount": -0.2, "radius": 30 }
}
```

---

### SpawnItemEntityRandom

Drop a random item from a defined pool near the player.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `itemPool` | string[] | — | Array of item/block AssetLocation codes to pick from |
| `count` | int | `1` | Number of items to drop (each independently random) |
| `radius` | double | `5` | Scatter radius in blocks |

```json
{
  "Type": "SpawnItemEntityRandom",
  "Parameters": {
    "itemPool": ["game:ingot-iron", "game:ingot-copper", "game:ingot-lead"],
    "count": 3,
    "radius": 4
  }
}
```

---

### SpawnEntityRandom

Spawn a random entity from a defined pool near the player.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `entityPool` | string[] | — | Array of entity AssetLocation codes to pick from |
| `count` | int | `1` | Number of entities to spawn (each independently random) |
| `radius` | double | `5` | Spawn radius in blocks |

```json
{
  "Type": "SpawnEntityRandom",
  "Parameters": {
    "entityPool": ["game:drifter-surface", "game:locust-surface", "game:wolf-male"],
    "count": 1,
    "radius": 6
  }
}
```

---

### SpawnEntityMultipleTypes

Spawn fixed quantities of multiple specific entity types in one call.

| Parameter | Type | Default | Description |
|---|---|---|---|
| `entityTypes` | string[] | — | Ordered list of entity AssetLocation codes |
| `countsPerType` | int[] | `[1, 1, …]` | Count for each entity type; must match length of `entityTypes` |
| `radius` | double | `5` | Spawn radius in blocks |

```json
{
  "Type": "SpawnEntityMultipleTypes",
  "Parameters": {
    "entityTypes": ["game:drifter-surface", "game:drifter-corrupt"],
    "countsPerType": [2, 1],
    "radius": 5
  }
}
```

---

### SpawnFallingBlock

Spawn falling block entities above the player (used for earthquake/debris effects).

| Parameter | Type | Default | Description |
|---|---|---|---|
| `blockCode` | string | — | Block AssetLocation to fall (e.g., `"game:sand-normal"`, `"game:gravel-granite"`) |
| `count` | int | `1` | Number of falling blocks to spawn |
| `radius` | double | `10` | Horizontal scatter radius in blocks |
| `heightOffset` | double | `3` | How many blocks above the player to spawn the blocks |

```json
{
  "Type": "SpawnFallingBlock",
  "Parameters": { "blockCode": "game:gravel-granite", "count": 5, "radius": 8, "heightOffset": 4 }
}
```

---

## Stub Effect Types (Not Functional)

The following three types are **registered but do nothing**. They log a warning at runtime and return immediately. Do not use them in production actions.

| Type | Intended purpose | Blocker |
|---|---|---|
| `ExecuteRandomActions` | Pick N random action IDs from a pool and execute them | Requires a callback reference to `ModSystem.ExecuteAction()` which EffectExecutor does not hold |
| `ExecuteActionSequence` | Execute a list of action IDs sequentially with delays between them | Same callback requirement |
| `Delay` | Pause execution between effects in a chain | Effect dispatch is synchronous; a real delay requires restructuring around `sapi.Event.RegisterCallback` |
