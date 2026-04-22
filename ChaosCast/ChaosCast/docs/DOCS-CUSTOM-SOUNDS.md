# Custom Sounds System

The Custom Sounds system allows streamers to personalize action audio without touching code. Sounds can be defined through config aliases, bundled with the mod, or added by users via the ModConfig folder.

**Table of Contents:**
- [Sound Sources Overview](#sound-sources-overview)
- [Built-In Sound Aliases](#built-in-sound-aliases)
- [Custom Config Aliases](#custom-config-aliases)
- [Bundled Sounds](#bundled-sounds)
- [User-Added Sounds](#user-added-sounds)
- [Priority & Override Rules](#priority--override-rules)
- [Using Sounds in Actions](#using-sounds-in-actions)
- [Admin Commands](#admin-commands)
- [Troubleshooting](#troubleshooting)

---

## Sound Sources Overview

The mod supports **4 sound sources** with different use cases:

| Source | Location | Use Case | Survives Updates |
|--------|----------|----------|------------------|
| **Built-in** | Code | Core mod sounds (void, astral, etc.) | ✅ Always available |
| **Config Aliases** | `StreamerBotConfig.json` | Custom shortcuts to game sounds | ✅ User-configurable |
| **Bundled** | `assets/.../sounds/custom/` | Default sounds shipped with mod | ⚠️ Overwritten on update |
| **User** | `ModConfig/.../CustomSounds/` | Streamer's personal sounds | ✅ Persists across updates |

---

## Built-In Sound Aliases

12 pre-configured sound shortcuts are always available:

| Alias | Description | Asset Path | Range | Volume |
|-------|-------------|------------|-------|--------|
| `void` | Deep ominous bell (temporal void) | `game:sounds/effect/deepbell` | 32 | 0.5 |
| `astral` | Bright magical chime (astral blessing) | `game:sounds/effect/chime` | 32 | 1.0 |
| `fire` | Crackling flames | `game:sounds/effect/flames` | 16 | 1.2 |
| `steam` | Hissing water extinguish | `game:sounds/effect/extinguish` | 16 | 1.0 |
| `toolbreak` | Tool breaking sound | `game:sounds/effect/toolbreak` | 16 | 1.0 |
| `anvil` | Anvil hit | `game:sounds/effect/anvilhit3` | 16 | 1.0 |
| `teleport` | Dimensional break (translocator) | `game:sounds/effect/translocate-breakdimension` | 32 | 1.0 |
| `hurt` | Player hurt grunt | `game:sounds/player/hurt1` | 16 | 1.0 |
| `crash` | Large environmental crash | `game:sounds/environment/largecrash1` | 32 | 1.0 |
| `deepbell` | Deep bell (alternate void sound) | `game:sounds/effect/deepbell` | 32 | 0.8 |
| `wolf` | Wolf growl | `game:sounds/creature/wolf/growl` | 24 | 1.0 |
| `locust` | Locust idle buzz | `game:sounds/creature/locust/idle` | 16 | 1.0 |

**Usage Example:**
```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "void",
    "atPlayer": true
  }
}
```

---

## Custom Config Aliases

Define your own sound shortcuts in `StreamerBotConfig.json`:

### Configuration

Add to the `CustomSounds` section:

```json
{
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
}
```

### Properties

- **`AssetPath`** (string, required): Vintage Story asset location
  - Game sounds: `game:sounds/...`
  - Mod sounds: `twitchvsintegrationproject:sounds/custom/...`
- **`Range`** (float, default: 16.0): Hearing distance in blocks
- **`Volume`** (float, default: 1.0): Volume multiplier (0.0 = silent, 2.0 = double)

### Finding Game Sound Paths

1. Explore Vintage Story's sound assets: `Vintagestory/assets/survival/sounds/`
2. Use the format: `game:sounds/category/filename` (without `.ogg`)
3. Common categories: `effect`, `player`, `creature`, `environment`, `block`

### Hot-Reload

Changes take effect immediately with `/streamerbot reload` — no server restart needed!

---

## Bundled Sounds

Mod developers can ship default `.ogg` files with the mod.

### Location

```
assets/twitchvsintegrationproject/sounds/custom/
```

### Usage

Bundled sounds are auto-discovered at startup. Reference by filename (without `.ogg`):

```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "example_epic"
  }
}
```

If you ship `example_epic.ogg` in the bundled folder, users can use `"sound": "example_epic"` in actions.

### For Mod Developers

Add `.ogg` files to `assets/twitchvsintegrationproject/sounds/custom/` in your mod source. The `.csproj` should already include `<Content Include="assets\**\*.*">` to copy them to build output.

---

## User-Added Sounds

Streamers can add their own `.ogg` files via the ModConfig folder.

### Location

```
ModConfig/TwitchVsIntegration/CustomSounds/
```

**On Hosted Servers (BisectHosting, etc.):**
- Access via FTP/SFTP
- Navigate to your server's main directory
- Go to `ModConfig/TwitchVsIntegration/CustomSounds/`
- Upload `.ogg` files

### Setup

1. **Create the folder** (auto-created on first server start)
2. **Add `.ogg` files** (e.g., `mysound.ogg`)
3. **Reload sounds:** `/streamerbot sounds reload`
4. **Use in actions:** `"sound": "mysound"`

### File Requirements

- **Format:** Ogg Vorbis (`.ogg` extension)
- **Channels:** Mono or Stereo (mono recommended for 3D positional sound)
- **Sample Rate:** 44.1kHz or 48kHz recommended
- **Bitrate:** 128-256 kbps for good quality/size balance

### Converting Audio Files

Use [Audacity](https://www.audacityteam.org/) (free):
1. **File → Open** your audio file
2. **Tracks → Stereo Track to Mono** (optional but recommended)
3. **File → Export → Export as OGG**
4. Choose quality: 5-8 (higher = better quality, larger file)

### Important Notes

⚠️ **Vintage Story API Limitations:**

User-added `.ogg` playback uses the `file://` protocol, which **may not work on all Vintage Story versions**. If playback fails, the mod logs a warning and suggests alternatives.

**Recommended Alternatives:**
1. **Config Aliases** (most reliable): Map your custom name to a game sound
2. **Bundled Sounds** (guaranteed): Add sounds to the mod's assets folder

If you need custom sounds to work 100% reliably, use bundled sounds or config aliases pointing to game sounds.

---

## Priority & Override Rules

When multiple sources define the same sound name, this priority applies:

```
Config Aliases (highest)
    ↓
User .ogg files
    ↓
Bundled .ogg files
    ↓
Built-in aliases
    ↓
Raw asset paths (lowest)
```

### Examples

1. **User overrides bundled:**
   - Bundled: `epic.ogg` → plays vanilla sound
   - User adds: `ModConfig/.../CustomSounds/epic.ogg` → plays user's sound instead

2. **Config overrides everything:**
   - User: `epic.ogg` in ModConfig
   - Config: `"epic": {"AssetPath": "game:sounds/effect/chime"}`
   - **Result:** Plays the chime (config wins)

3. **Built-in is protected:**
   - Config tries: `"void": {...}`
   - **Result:** Skipped with warning (built-in takes priority)

---

## Using Sounds in Actions

### Basic PlaySound Effect

```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "void",
    "atPlayer": true
  }
}
```

### With Volume/Range Overrides

```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "crash",
    "atPlayer": true,
    "volume": 0.5,
    "range": 48.0
  }
}
```

### Using Different Sound Sources

```json
// Built-in alias
{"sound": "void"}

// Config alias
{"sound": "epic"}

// Bundled sound
{"sound": "example_epic"}

// User sound (from ModConfig)
{"sound": "mysound"}

// Raw game asset path
{"sound": "game:sounds/effect/chime"}

// Mod asset path
{"sound": "twitchvsintegrationproject:sounds/custom/test"}
```

### PlaySound Parameters

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `sound` | string | ✅ Yes | - | Sound alias or asset path |
| `atPlayer` | bool | No | `true` | Play at target player (true) or fixed location (false) |
| `volume` | float | No | 1.0 | Volume multiplier (0.0-2.0 typical) |
| `range` | float | No | 16.0 | Hearing distance in blocks |

### Complex Example

```json
{
  "ActionId": "epicbossraid",
  "DisplayName": "Epic Boss Raid",
  "Effects": [
    {
      "Type": "PlaySound",
      "Parameters": {
        "sound": "deepbell",
        "atPlayer": true,
        "volume": 2.0,
        "range": 64.0
      }
    },
    {
      "Type": "SpawnParticles",
      "Parameters": {
        "particleType": "Boss",
        "atPlayer": true
      }
    },
    {
      "Type": "SendChatMessage",
      "Parameters": {
        "message": "⚠️ {viewer} has summoned a BOSS to hunt {target}!",
        "chatType": "OwnMessage"
      }
    },
    {
      "Type": "SpawnEntity",
      "Parameters": {
        "entityCode": "drifter-corrupt",
        "count": 1,
        "radius": 8.0
      }
    }
  ]
}
```

---

## Admin Commands

Test and manage the sound system using in-game commands.

### `/streamerbot sounds list`

Shows all available sounds with source labels.

**Example Output:**
```
[StreamerBot] Available Sounds (45):
  Built-in: 12 | Config: 3 | Bundled: 5 | User: 2
  void — [built-in] game:sounds/effect/deepbell
  epic — [config] game:sounds/effect/translocate-breakdimension
  example_epic — [bundled] twitchvsintegrationproject:sounds/custom/example_epic
  mysound — [user] ModConfig/TwitchVsIntegration/CustomSounds/mysound.ogg
  ... and 41 more
```

**Notes:**
- Limited to first 20 sounds to avoid chat spam
- Shows count summary by source type
- Indicates overrides (e.g., "overrides bundled")

### `/streamerbot sounds test <soundName>`

Plays a sound at your current location for testing.

**Examples:**
```
/streamerbot sounds test void
/streamerbot sounds test epic
/streamerbot sounds test mysound
/streamerbot sounds test game:sounds/effect/chime
```

**Usage Tips:**
- Test before adding to actions
- Verify volume/range feel right in-game
- Check that custom sounds load correctly

### `/streamerbot sounds reload`

Reloads config aliases and re-scans both sound folders.

**Example:**
```
/streamerbot sounds reload
```

**When to Use:**
- After editing `StreamerBotConfig.json`
- After adding new `.ogg` files to ModConfig
- After adding bundled sounds (dev only)

**Also Available:**
- `/streamerbot reload` — Full config reload (includes sounds)

---

## Troubleshooting

### Sound Not Playing

**Check the logs** (`Logs/server-main.txt`):

```
[StreamerBot] Sound 'mysound' not found — not a built-in alias and not a valid asset path
```

**Solutions:**
1. Verify sound name spelling (case-insensitive but must match)
2. Run `/streamerbot sounds list` to see available sounds
3. Check if `.ogg` file exists in ModConfig folder
4. Try `/streamerbot sounds reload` to re-scan

### User .ogg File Not Working

**Log Message:**
```
[StreamerBot] Failed to play user sound 'mysound' from '...': ... User sounds from ModConfig may not be supported on this VS version.
```

**Solutions:**
1. **Use Config Alias Instead:**
   ```json
   "CustomSoundAliases": {
     "mysound": {
       "AssetPath": "game:sounds/effect/chime",
       "Range": 16.0,
       "Volume": 1.0
     }
   }
   ```

2. **Use Bundled Sound:** Add `.ogg` to `assets/.../sounds/custom/` folder

3. **File Format Issue:** Verify `.ogg` is valid Ogg Vorbis (re-export with Audacity)

### Config Alias Not Loading

**Check:**
1. Valid JSON syntax (use [JSONLint](https://jsonlint.com/))
2. Correct nesting under `CustomSounds.CustomSoundAliases`
3. All required properties present (`AssetPath`)
4. No typos in property names (case-sensitive)

**Example Valid Structure:**
```json
{
  "CustomSounds": {
    "EnableCustomSounds": true,
    "CustomSoundAliases": {
      "myalias": {
        "AssetPath": "game:sounds/effect/chime",
        "Range": 16.0,
        "Volume": 1.0
      }
    }
  }
}
```

### Sound Too Quiet/Loud

**Adjust volume in action:**
```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "void",
    "volume": 1.5
  }
}
```

**Or in config alias:**
```json
{
  "myalias": {
    "AssetPath": "game:sounds/...",
    "Volume": 1.5
  }
}
```

**Recommended Ranges:**
- Quiet ambience: `0.3-0.5`
- Normal effects: `0.8-1.2`
- Dramatic sounds: `1.5-2.0`

### Sound Can't Be Heard Far Away

**Increase range:**
```json
{
  "Type": "PlaySound",
  "Parameters": {
    "sound": "crash",
    "range": 64.0
  }
}
```

**Typical Ranges:**
- Personal sounds: `8-16` blocks
- Local effects: `16-32` blocks
- Area alerts: `32-64` blocks
- Server-wide: `128+` blocks (not recommended - performance impact)

### Override Not Working

**Priority order (highest to lowest):**
1. Config aliases (always win)
2. User .ogg files
3. Bundled .ogg files
4. Built-in aliases

**If user sound not overriding:**
- Check filename matches exactly (without `.ogg`)
- Run `/streamerbot sounds reload`
- Verify file in correct folder: `ModConfig/TwitchVsIntegration/CustomSounds/`

### Permission Denied (Hosted Servers)

**FTP Upload Fails:**
1. Verify FTP credentials
2. Check folder permissions
3. Create `CustomSounds/` folder manually if missing
4. Contact hosting support if persistent

---

## Best Practices

### For Streamers

1. **Test first:** Use `/streamerbot sounds test` before adding to actions
2. **Volume consistency:** Keep volumes between 0.8-1.2 for most sounds
3. **Range awareness:** Larger ranges = more players hear it (can be spam)
4. **File naming:** Use descriptive names (`boss_roar.ogg` not `sound1.ogg`)
5. **Backup config:** Save your `CustomSoundAliases` before mod updates

### For Mod Developers

1. **Bundle defaults:** Ship common sounds users will want
2. **Document paths:** List all bundled sounds in README
3. **Keep it small:** Optimize `.ogg` files (128-192 kbps is plenty)
4. **Test fallbacks:** Ensure actions work even if custom sounds fail
5. **Use config aliases:** Most reliable for cross-version compatibility

### For Action Designers

1. **Match mood:** Pick sounds that fit the action's theme
2. **Volume context:** Loud sounds for dramatic events, quiet for ambience
3. **Range matters:** Boss spawns = wide range, personal effects = narrow
4. **Particle sync:** Pair sounds with matching particle effects
5. **Message timing:** Use sounds to punctuate chat messages

---

## Technical Details

### Sound Discovery Order

1. **Startup:**
   ```
   Built-in sounds loaded (hardcoded)
        ↓
   Config aliases loaded from StreamerBotConfig.json
        ↓
   Bundled .ogg files discovered in assets/
        ↓
   User .ogg files discovered in ModConfig/
        ↓
   All registered in _runtimeSounds map
   ```

2. **Playback Resolution:**
   ```
   Check _runtimeSounds for exact match
        ↓
   If userfile: → Load from _userSoundPaths
        ↓
   If standard asset: → Use AssetLocation
        ↓
   If not found: → Try as raw asset path
        ↓
   If invalid: → Log warning, skip playback
   ```

### File Locations

| Type | Path | Access |
|------|------|--------|
| Config | `ModConfig/TwitchVsIntegration/StreamerBotConfig.json` | Read/Write |
| User Sounds | `ModConfig/TwitchVsIntegration/CustomSounds/*.ogg` | Read/Write |
| Bundled Sounds | `assets/twitchvsintegrationproject/sounds/custom/*.ogg` | Read-only |
| Logs | `Logs/server-main.txt` | Read-only |

### Performance Considerations

- **Sound caching:** All aliases loaded at startup (no runtime I/O)
- **User .ogg files:** Loaded from disk on-demand (slight overhead)
- **Range impact:** Larger ranges = more clients receive packets
- **Recommended limits:** <50 custom aliases, <20 user .ogg files

---

## Related Documentation

- **[Configuration Guide](DOCS-CONFIGURATION.md)** — Full config reference
- **[Effect Types Reference](DOCS-EFFECT-TYPES-REFERENCE.md)** — All effect parameters
- **[Testing Guide](DOCS-TESTING-GUIDE.md)** — How to test sounds
- **[Action Creation Guide](DOCS-ACTION-CREATION.md)** — Building custom actions

---

**Need Help?**
- Check logs: `Logs/server-main.txt`
- Test commands: `/streamerbot sounds list`, `test`, `reload`
- Join our Discord: [link]
- Report issues: [GitHub Issues](https://github.com/DomDaddyDerg/TwitchVsIntegrationSolution/issues)
