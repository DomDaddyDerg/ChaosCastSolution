# DOCS-CONFIGURATION — All Config Fields Reference

**File:** `StreamerBotConfig.json` (located in Vintage Story `ModConfig/` folder)  
**Last Updated:** 2025

---

## How Configuration Works

- Config is loaded on mod startup and creates a default file if missing.
- Use `/cast reload` in-game to hot-reload changes without restarting.
- All fields have sensible defaults — the mod works out of the box.

---

## Security & Identity

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `AuthorizedStreamerName` | string | `"DomDaddyDerg"` | The in-game player name allowed to relay packets. Case-insensitive. |
| `AuthorizedStreamerUID` | string | `""` | Legacy UID fallback — not used if name is set. |
| `EnableSecurity` | bool | `true` | When `true`, only the authorized player can relay Streamer.bot packets. |
| `LogSecurityViolations` | bool | `true` | Log when unauthorized players attempt to send packets. |

---

## HTTP Listener (Client-Side)

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `HttpListenerPort` | int | `8081` | Port for the local HTTP listener. |
| `HttpListenerPrefix` | string | `"http://localhost:8081/vs/"` | Full URL prefix. Must end with `/`. |

---

## Targeting & Feedback

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `AllowRandomTargeting` | bool | `true` | Allow `"target":"random"` to pick a random online player. |
| `FallbackToStreamer` | bool | `true` | If target player not found, fall back to the authorized streamer. |
| `BroadcastTargetedActions` | bool | `true` | Show action messages to all players (`true`) or only the target (`false`). |
| `EnableLogging` | bool | `true` | Enable detailed action logging to server console. |

---

## Temporal & Stability

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `VoidRiftStabilityDrain` | double | `0.3` | Stability drained by `voidrift` (0.0–1.0 scale). |
| `AstralBlessingStabilityRestore` | double | `0.5` | Stability restored by `astralblessing`. |
| `TemporalStormRadius` | double | `20.0` | Radius (blocks) for `temporalstorm` AoE drain. |
| `TemporalStormStabilityDrain` | double | `0.2` | Stability drained per player in storm radius. |
| `TemporalSanctuaryRadius` | double | `10.0` | Sanctuary zone radius (blocks). |
| `TemporalSanctuaryDuration` | double | `60.0` | How long sanctuary lasts (seconds). |
| `TemporalSanctuaryProtection` | double | `1.0` | Stability restore rate inside sanctuary. |
| `DrifterInvasionCount` | int | `3` | Base drifter count for `drifterinvasion`. |
| `DrifterSpawnRadius` | double | `8.0` | Spawn radius for invasion drifters. |
| `DrifterInvasionStabilityThreshold` | double | `0.5` | If stability below this, spawn 50% more drifters. |

---

## Blacksmithing & Forge

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `ForgeSearchRadius` | double | `5.0` | Radius (blocks) to search for nearby forge/firepit. |
| `StokeTemperatureIncrease` | double | `200.0` | Temperature added by `stoke` (°C). |
| `QuenchTemperatureDecrease` | double | `400.0` | Temperature removed by `quench` (°C). |
| `MeteorIronDropCount` | int | `2` | Meteoric iron ore chunks dropped by `meteoriron`. |
| `ItemDropRadius` | double | `3.0` | Radius for item drops (ingots, tools, etc.). |
| `HammerCurseDurabilityLoss` | int | `50` | Durability removed from held tool by `hammercurse`. |
| `ToolBreakChance` | double | `0.4` | Probability (0.0–1.0) that `toolbreak` destroys the held item. |

---

## Entity Spawning

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `SpawnDrifterCount` | int | `2` | Drifters spawned by `spawndrifter`. |
| `SpawnLocustCount` | int | `4` | Locusts spawned by `spawnlocust`. |
| `SpawnWolfCount` | int | `3` | Wolves spawned by `spawnwolf`. |
| `SpawnChickenCount` | int | `5` | Chickens spawned by `spawnchicken`. |
| `SpawnPigCount` | int | `3` | Pigs spawned by `spawnpig`. |
| `HostileSpawnRadius` | double | `8.0` | Spawn radius for hostile mobs. |
| `FriendlySpawnRadius` | double | `5.0` | Spawn radius for friendly mobs. |
| `RandomHordeMinCount` | int | `4` | Minimum mobs in `randomhorde`. |
| `RandomHordeMaxCount` | int | `8` | Maximum mobs in `randomhorde`. |
| `BossRaidSpawnRadius` | double | `10.0` | Spawn radius for `bossraid`. |
| `BossRaidEscortCount` | int | `2` | Escort mobs spawned alongside boss. |

---

## Environment & World

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `EarthquakeRadius` | double | `10.0` | Debris drop radius for `earthquake`. |
| `EarthquakeBlockDropCount` | int | `5` | Number of debris blocks dropped. |
| `MeteorShowerCount` | int | `3` | Number of meteors in `meteorshower`. |
| `MeteorShowerRadius` | double | `12.0` | Meteor impact scatter radius. |

---

## Player Effects

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `RandomTpRadius` | double | `100.0` | Max distance (blocks) for `randomtp`. |
| `HealAmount` | double | `10.0` | HP restored by `heal`. |
| `FeedSaturation` | double | `600.0` | Saturation restored by `feed`. |
| `PoisonDamage` | double | `4.0` | Damage dealt by `poison`. |
| `SpeedMultiplier` | double | `1.5` | Walk speed multiplier for `speed` (1.0 = normal). |
| `SpeedDuration` | double | `30.0` | Duration of `speed` buff (seconds). |
| `SlowMultiplier` | double | `0.4` | Walk speed multiplier for `slow`. |
| `SlowDuration` | double | `20.0` | Duration of `slow` debuff (seconds). |

---

## Items & Resources

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `GiveItemDefaultCount` | int | `1` | Default item count for `give` if not specified. |
| `RandomOreMinCount` | int | `1` | Minimum ore pieces from `randomore`. |
| `RandomOreMaxCount` | int | `3` | Maximum ore pieces from `randomore`. |
| `FoodDropCount` | int | `3` | Food items dropped by `fooddrop`. |
| `TrashDropCount` | int | `5` | Junk items dropped by `trash`. |

---

## Cooldown System

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `EnableCooldowns` | bool | `true` | Master toggle for all cooldowns. |
| `DefaultActionCooldown` | double | `5.0` | Seconds before the same action can fire again. |
| `DefaultViewerCooldown` | double | `10.0` | Seconds before the same viewer can fire any action. |
| `GlobalCooldown` | double | `2.0` | Seconds before any action can fire server-wide. |
| `ActionCooldownOverrides` | dict | *(see below)* | Per-action cooldown overrides (seconds). |

### Default Cooldown Overrides

```json
{
  "bossraid": 60.0,
  "temporalstorm": 30.0,
  "temporalsanctuary": 45.0,
  "randomtp": 15.0,
  "teleport": 15.0,
  "meteorshower": 30.0,
  "earthquake": 30.0,
  "storm": 20.0,
  "chaos": 60.0,
  "blessing": 60.0,
  "votespawn": 45.0,
  "voteweather": 45.0,
  "votefate": 45.0
}
```

---

## Chain Reactions

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `ChaosActionCount` | int | `4` | Number of dark actions triggered by `chaos`. |
| `ChaosDelayMs` | int | `2000` | Delay between each chaos sub-action (ms). |
| `ChaosActionPool` | string[] | `[]` | Custom dark action pool. Empty = uses built-in defaults. |
| `BlessingActionCount` | int | `4` | Number of light actions triggered by `blessing`. |
| `BlessingDelayMs` | int | `2000` | Delay between each blessing sub-action (ms). |
| `BlessingActionPool` | string[] | `[]` | Custom light action pool. Empty = uses built-in defaults. |

---

## Voting

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `EnableVoting` | bool | `true` | Enable/disable the voting system. |
| `VoteDuration` | int | `30` | Voting window duration (seconds). |
| `VoteAnnounceInterval` | int | `10` | Seconds between tally broadcasts during a vote. |

---

## Statistics

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `EnableStatistics` | bool | `true` | Enable/disable action tracking. |
| `StatsSaveIntervalSeconds` | int | `60` | How often stats are saved to disk (seconds). |

---

## Karma System

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `EnableKarma` | bool | `true` | Master toggle for karma system. |
| `KarmaDarkTier1` | int | `-5` | Threshold for "Unsettled" tier. |
| `KarmaDarkTier2` | int | `-10` | Threshold for "Corrupted" tier. |
| `KarmaDarkTier3` | int | `-15` | Threshold for "Void-Touched" tier. |
| `KarmaLightTier1` | int | `5` | Threshold for "Blessed" tier. |
| `KarmaLightTier2` | int | `10` | Threshold for "Radiant" tier. |
| `KarmaLightTier3` | int | `15` | Threshold for "Ascended" tier. |
| `KarmaPurifyAmount` | int | `5` | How much `purify` shifts karma toward 0. |
| `KarmaHumbleAmount` | int | `5` | How much `humble` shifts karma toward 0. |
| `KarmaPurifyCost` | int | `5000` | Channel point cost for `purify`. |
| `KarmaHumbleCost` | int | `5000` | Channel point cost for `humble`. |
| `KarmaDrifterSpawnInterval` | int | `60` | Seconds between T3 dark drifter spawns. |
| `EnableKarmaHud` | bool | `true` | Show karma HUD overlay on client. |
| `KarmaHudPosition` | string | `"top-right"` | HUD position: `top-left`, `top-right`, `bottom-left`, `bottom-right`. |
| `KarmaActionWeights` | dict | *(see below)* | Per-action karma weight. Negative = dark, positive = light. |

### Default Karma Weights

Dark actions: `voidrift: -2`, `poison: -2`, `temporalstorm: -3`, `drifterinvasion: -2`, `spawndrifter: -1`, `spawnlocust: -1`, `spawnwolf: -1`, `randomhorde: -2`, `bossraid: -3`, `hammercurse: -1`, `toolbreak: -2`, `slag: -1`, `trash: -1`, `slow: -1`, `quench: -1`, `night: -1`, `storm: -1`, `earthquake: -2`

Light actions: `astralblessing: +2`, `heal: +2`, `feed: +1`, `speed: +1`, `temporalsanctuary: +3`, `perfectheat: +1`, `anvilblessing: +1`, `tooldrop: +1`, `fooddrop: +1`, `randomore: +1`, `dropingot: +1`, `meteoriron: +1`, `day: +1`, `sunrise: +1`, `clearsky: +1`

---

## Custom Actions

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `EnableCustomActions` | bool | `true` | Master toggle for custom action system. |
| `CustomActions` | dict | `{}` | Dictionary of custom action definitions. See `DOCS-CUSTOM-ACTIONS.md`. |

---

## DataDrivenActions

Controls the JSON-driven action pipeline (`ActionDefinitions.json` → `ActionRegistry` → `EffectExecutor`). See [`DOCS-ACTION-FRAMEWORK.md`](DOCS-ACTION-FRAMEWORK.md) for full pipeline documentation.

| Field | Type | Default | Description |
|---|---|---|---|
| `EnableDataDrivenActions` | bool | `true` | Master toggle for the JSON action pipeline. When `false`, all action lookups fall through directly to the legacy switch statement. |
| `ActionDefinitionsPath` | string | `"ActionDefinitions.json"` | Path to the action definitions file, relative to the Vintage Story ModData folder. Can be an absolute path to load from a custom location. |
| `ValidateActionsOnStartup` | bool | `true` | When `true`, logs warnings at startup for any enabled action whose `RequiredMod` is not currently loaded on the server. |
| `AllowCustomActionFiles` | bool | `true` | When `true`, additional action definition files can be loaded alongside the primary file (reserved for future multi-file support). |

**Example:**

```json
"DataDrivenActions": {
  "EnableDataDrivenActions": true,
  "ActionDefinitionsPath": "ActionDefinitions.json",
  "ValidateActionsOnStartup": true,
  "AllowCustomActionFiles": true
}
```

---

<<<<<<< HEAD:ChaosCast/ChaosCast/docs/DOCS-CONFIGURATION.md
## Twitch EventSub (`TwitchEventSub`)

Native Twitch EventSub integration � receive channel point redeems and chat commands directly without Streamer.bot.

> See the full setup guide: [`DOCS-TWITCH-EVENTSUB-SETUP.md`](DOCS-TWITCH-EVENTSUB-SETUP.md)

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `EnableTwitchEventSub` | bool | `false` | Master switch � must be `true` to start the EventSub client |
| `TwitchClientId` | string | `""` | Client ID from your Twitch Developer Console app |
| `TwitchAccessToken` | string | `""` | User access token with required OAuth scopes |
| `TwitchChannelName` | string | `""` | Broadcaster channel login name (lowercase) |
| `TwitchInputMode` | string | `"both"` | `"streamerbot"`, `"twitch"`, or `"both"` |
| `EnableTwitchRedeems` | bool | `true` | Allow channel point redeem events to fire actions |
| `EnableTwitchChatCommands` | bool | `true` | Allow chat `!command` events to fire actions |
| `TwitchCommandPrefix` | string | `"!"` | Prefix character for chat command triggers |
| `TwitchRedeemMappings` | Dictionary | see defaults | Maps Twitch reward title ? action ID |
| `TwitchCommandMappings` | Dictionary | see defaults | Maps chat command name ? action ID |

**Default Redeem Mappings:**
```json
"TwitchRedeemMappings": {
  "Void Rift": "voidrift",
  "Astral Blessing": "astralblessing",
  "Spawn Drifters": "spawndrifter",
  "Heal Player": "heal",
  "Poison Player": "poison",
  "Random Teleport": "randomtp",
  "Boss Raid": "bossraid",
  "Spin the Wheel": "spin",
  "Place Bounty": "bounty"
}
```

**Default Command Mappings:**
```json
"TwitchCommandMappings": {
  "voidrift": "voidrift",
  "heal": "heal",
  "poison": "poison",
  "bounty": "bounty",
  "karma": "karmacheck"
}
```

**Required OAuth Scopes:** `channel:read:redemptions`, `user:read:chat`
=======
## Custom Sounds

The custom sounds system allows user-configurable sound aliases and supports custom `.ogg` files. See [`DOCS-CUSTOM-SOUNDS.md`](DOCS-CUSTOM-SOUNDS.md) for full documentation.

| Field | Type | Default | Description |
|---|---|---|---|
| `EnableCustomSounds` | bool | `true` | Master toggle for custom sound aliases and auto-discovery. |
| `CustomSoundAliases` | dict | `{}` | Dictionary of custom sound aliases. Key = alias name, Value = `CustomSoundEntry` object. |

### CustomSoundEntry

Each custom sound alias has these properties:

| Field | Type | Default | Description |
|---|---|---|---|
| `AssetPath` | string | *(required)* | Vintage Story asset location. Examples: `"game:sounds/effect/chime"`, `"twitchvsintegrationproject:sounds/custom/mysound"` |
| `Range` | float | `16.0` | Hearing distance in blocks. |
| `Volume` | float | `1.0` | Volume multiplier (0.0 = silent, 2.0 = double volume). |

### Example Configuration

```json
"CustomSounds": {
  "EnableCustomSounds": true,
  "CustomSoundAliases": {
    "epic": {
      "AssetPath": "game:sounds/effect/translocate-breakdimension",
      "Range": 48.0,
      "Volume": 1.5
    },
    "oof": {
      "AssetPath": "game:sounds/player/hurt1",
      "Range": 24.0,
      "Volume": 0.8
    },
    "custom1": {
      "AssetPath": "twitchvsintegrationproject:sounds/custom/mysound",
      "Range": 16.0,
      "Volume": 1.0
    }
  }
}
```

### Sound Sources

The system supports 4 sound sources with automatic discovery:

1. **Built-in Aliases** (12 hardcoded): `void`, `astral`, `fire`, `steam`, `toolbreak`, `anvil`, `teleport`, `hurt`, `crash`, `deepbell`, `wolf`, `locust`
2. **Config Aliases** (above): Custom shortcuts defined in config
3. **Bundled Sounds**: `.ogg` files in `assets/twitchvsintegrationproject/sounds/custom/` (shipped with mod)
4. **User Sounds**: `.ogg` files in `ModConfig/TwitchVsIntegration/CustomSounds/` (added by streamers)

### Priority Order

When the same sound name exists in multiple sources:

```
Config Aliases (highest)
    ↓
User .ogg files
    ↓
Bundled .ogg files
    ↓
Built-in aliases (lowest)
```

### Hot-Reload

Changes to `CustomSoundAliases` take effect immediately with `/streamerbot reload` or `/streamerbot sounds reload`.

### Related Commands

- `/streamerbot sounds list` — Show all available sounds with source labels
- `/streamerbot sounds test <soundName>` — Play a sound at your location for testing
- `/streamerbot sounds reload` — Reload config aliases and re-scan sound folders

---

**See Also:**
- [DOCS-CUSTOM-SOUNDS.md](DOCS-CUSTOM-SOUNDS.md) — Complete custom sounds guide
- [DOCS-EFFECT-TYPES-REFERENCE.md](DOCS-EFFECT-TYPES-REFERENCE.md) — PlaySound effect parameters
>>>>>>> origin/dev:TwitchVsIntegrationProject/TwitchVsIntegrationProject/docs/DOCS-CONFIGURATION.md
