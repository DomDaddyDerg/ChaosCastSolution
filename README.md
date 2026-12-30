# ChaosCast

> **Twitch chaos integration for Vintage Story.** Let your chat trigger in-game mayhem — mob spawns, forge sabotage, weather, temporal rifts, bounties, karma, voting, escalating doom, and 50+ built-in actions.

[![Build & Validate](https://github.com/DomDaddyDerg/ChaosCastSolution/actions/workflows/build.yml/badge.svg)](https://github.com/DomDaddyDerg/ChaosCastSolution/actions/workflows/build.yml)

---

## Table of Contents

- [What It Does](#what-it-does)
- [Requirements](#requirements)
- [Installation](#installation)
- [Streamer Setup](#streamer-setup)
  - [Option A — Streamer.bot](#option-a--streamerbot)
  - [Option B — Native Twitch EventSub](#option-b--native-twitch-eventsub)
- [Configuration](#configuration)
- [Actions Reference](#actions-reference)
- [Systems Overview](#systems-overview)
- [In-Game Commands](#in-game-commands)
- [Optional: ImGui Dashboard & Node Editor](#optional-imgui-dashboard--node-editor)
- [Building from Source](#building-from-source)
- [Onboarding Guide](./ONBOARDING.md)
- [Troubleshooting](#troubleshooting)
- [Support](#Support)

---

## What It Does

ChaosCast is a server+client mod that bridges your Twitch channel to Vintage Story. Viewers trigger actions through channel point redeems or chat commands. The streamer's game client relays those events to the server over the existing game connection — **no extra ports, no firewall rules**.

**Highlights:**
- 50+ built-in actions (spawns, temporal, forge, weather, items, effects)
- JSON-driven custom actions — define new actions without rewriting code
- Karma system — viewer choices shift the streamer between Light and Dark
- Escalating Doom Meter — builds toward server-wide cataclysm events
- Bounty system — viewers pile bounties on the streamer
- Voting sessions — chat votes on what happens next
- Combo system — synchronized viewer actions trigger bonus effects
- Works with Streamer.bot **or** direct Twitch EventSub (or both)
- Optional vsimgui F7 dashboard and F8 visual node editor

---

## Requirements

| Requirement | Notes |
|-------------|-------|
| Vintage Story **1.21.0+** | Server and client |
| Mod installed on **server AND streamer's client** | Other players don't need it |
| **Streamer.bot** OR a **Twitch Developer App** | See [Streamer Setup](#streamer-setup) |
| Optional: [vsimgui mod](https://mods.vintagestory.at/vsimgui) | For the F7 dashboard and F8 node editor |

---

## Installation

### Server

1. Download `ChaosCast-X.Y.Z-alpha.zip` from the [Releases](../../releases) page
2. Drop the `.zip` into the server's `Mods/` folder — **do not extract it**
   - BisectHosting: File Manager → `Mods/` → Upload
   - Self-hosted: `VintageStoryData/Mods/`
3. Restart the server
4. The mod auto-generates `ModConfig/ChaosCast/ChaosCastConfig.json` on first run

### Streamer Client

1. Drop the **same** `ChaosCast-X.Y.Z-alpha.zip` into your local `Mods/` folder
   - Windows: `%APPDATA%\VintageStoryData\Mods\`
2. Launch Vintage Story and connect to the server
3. The mod starts an HTTP listener on `http://localhost:8081/vs/` automatically
4. Point Streamer.bot (or your Twitch app) at that URL — see [Streamer Setup](#streamer-setup)

### Other Players

No action needed. The mod loads server-side for everyone. Non-streamers see effects (spawns, chat, particles) but cannot trigger actions.

---

## Streamer Setup

### Option A — Streamer.bot

Best if you want advanced automation, multi-step actions, or custom logic.

**Step 1 — Configure the mod**

Edit `ModConfig/ChaosCast/ChaosCastConfig.json` (generated on first run):
```json
{
  "Security": {
    "AuthorizedStreamerName": "YourExactInGameName",
    "EnableSecurity": true
  },
  "Http": {
    "HttpListenerPort": 8081,
    "HttpListenerPrefix": "http://localhost:8081/vs/"
  }
}
```

Restart or run `/cast reload` in-game.

**Step 2 — Create a Streamer.bot action**

1. In Streamer.bot, create a new Action (e.g. "VS Heal")
2. Add **Sub-Action → Execute C# Code** and paste:

```csharp
using System;
using System.Net.Http;

public class CPHInline
{
    public bool Execute()
    {
        string action = "heal";   // change to any action ID
        string target = "YourInGameName";
        string viewer = args["userName"]?.ToString() ?? "Unknown";

        string json = $"{{\"action\":\"{action}\",\"target\":\"{target}\",\"viewer\":\"{viewer}\"}}";

        try
        {
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(3);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            client.PostAsync("http://localhost:8081/vs/", content).Wait();
        }
        catch (Exception ex) { CPH.LogWarn($"[ChaosCast] {ex.Message}"); }

        return true;
    }
}
```

3. Hook the action to a Twitch trigger (channel point redeem, `!command`, bits, sub, etc.)

**Step 3 — Test**

```powershell
Invoke-RestMethod -Uri "http://localhost:8081/vs/" -Method POST -ContentType "application/json" -Body '{"action":"ping","target":"YourInGameName","viewer":"TestViewer"}'
```

You should see a confirmation message in-game chat.

**Payload format:**
```json
{
  "action": "heal",
  "target": "YourInGameName",
  "viewer": "TwitchUsername",
  "cost": 0,
  "extraData": ""
}
```

| Field | Required | Description |
|-------|----------|-------------|
| `action` | ✅ | Action ID (e.g. `"heal"`, `"voidrift"`, `"bossraid"`) |
| `target` | ✅ | In-game player name, or `"random"` for a random online player |
| `viewer` | ✅ | Twitch username — shown in chat messages and tracked for karma/combos |
| `cost` | No | Channel point cost — tracked in statistics |
| `extraData` | No | Optional string passed to custom actions |

---

### Option B — Native Twitch EventSub

No Streamer.bot required. The mod connects directly to Twitch.

**Step 1 — Create a Twitch Developer Application**

1. Go to [dev.twitch.tv/console](https://dev.twitch.tv/console) → Register Your Application
2. Set OAuth Redirect URL to `http://localhost`
3. Copy your **Client ID**

**Step 2 — Generate a User Access Token**

Use [twitchtokengenerator.com](https://twitchtokengenerator.com):
1. Select **Custom Scope Token**
2. Enable scopes: `channel:read:redemptions` and `user:read:chat`
3. Copy the **Access Token**

> ⚠️ Tokens expire. If you see `"Token expired"` in logs, generate a new one.

**Step 3 — Configure the mod**

```json
"TwitchEventSub": {
  "EnableTwitchEventSub": true,
  "TwitchClientId": "YOUR_CLIENT_ID",
  "TwitchAccessToken": "YOUR_ACCESS_TOKEN",
  "TwitchChannelName": "yourchannelname",
  "TwitchInputMode": "twitch",
  "TwitchRedeemMappings": {
    "Void Rift": "voidrift",
    "Astral Blessing": "astralblessing",
    "Heal Player": "heal",
    "Spawn Drifters": "spawndrifter",
    "Boss Raid": "bossraid"
  },
  "TwitchCommandMappings": {
    "heal": "heal",
    "poison": "poison",
    "bounty": "bounty"
  }
}
```

| `TwitchInputMode` | Streamer.bot | Twitch EventSub |
|-------------------|-------------|-----------------|
| `"both"` (default) | ✅ | ✅ |
| `"streamerbot"` | ✅ | ❌ |
| `"twitch"` | ❌ | ✅ |

For Streamer.bot-only input, set `TwitchInputMode` to `"streamerbot"`. See [Streamer.bot only, including charity donations](ChaosCast/ChaosCast/docs/DOCS-SETUP-GUIDE.md#streamerbot-only-including-charity-donations).

---

## Configuration

Config file: `ModConfig/ChaosCast/ChaosCastConfig.json`  
Hot-reload: `/cast reload`. Changes to `Http` or `TwitchEventSub` need a restart.

Key sections:

| Section | What it controls |
|---------|-----------------|
| `Security` | Authorized streamer name, security toggle |
| `Http` | HTTP listener port and URL prefix |
| `Targeting` | Random targeting, fallback to streamer, broadcast messages |
| `Temporal` | Stability drain/restore values, sanctuary radius/duration |
| `Forge` | Forge search radius, stoke/quench temperatures, item drop counts |
| `Spawning` | Mob counts and spawn radii for every spawn action |
| `Cooldowns` | Per-action and per-viewer cooldown overrides |
| `Karma` | Tier thresholds, action weights, HUD position |
| `Escalation` | Doom meter weights, cataclysm actions, decay rate |
| `Voting` | Vote duration, announce interval |
| `Bounties` | Bounty threshold, punishment pool, viewer cooldown |
| `Combos` | Combo window, min viewers, bonus effects |
| `TwitchEventSub` | Native Twitch connection settings and mappings |
| `ImGuiDashboard` | Enable F7 dashboard and F8 node editor, hotkeys |

Full field reference: [`docs/DOCS-CONFIGURATION.md`](ChaosCast/ChaosCast/docs/DOCS-CONFIGURATION.md)

---

## Actions Reference

### Temporal & Stability
| Action ID | Description |
|-----------|-------------|
| `voidrift` | Drain temporal stability |
| `astralblessing` | Restore temporal stability |
| `temporalstorm` | AoE stability drain in radius |
| `temporalsanctuary` | Protective stability bubble |
| `drifterinvasion` | Scaled drifter swarm based on stability |

### Mob Spawning
| Action ID | Description |
|-----------|-------------|
| `spawndrifter` | Spawn drifters |
| `spawnlocust` | Spawn locusts |
| `spawnwolf` | Spawn wolves |
| `spawnchicken` | Spawn chickens |
| `spawnpig` | Spawn pigs |
| `randomhorde` | Random mob type, random count |
| `bossraid` | Named boss + escort mobs |

### Player Effects
| Action ID | Description |
|-----------|-------------|
| `heal` | Restore health |
| `poison` | Apply poison damage |
| `feed` | Restore saturation |
| `speed` | Temporary speed boost |
| `slow` | Temporary movement penalty |
| `randomtp` | Teleport player to random location |

### Blacksmithing / Forge
| Action ID | Description |
|-----------|-------------|
| `stoke` | Increase forge/firepit temperature |
| `quench` | Decrease forge/firepit temperature |
| `perfectheat` | Set forge to perfect working temperature |
| `hammercurse` | Remove durability from held tool |
| `toolbreak` | Chance to destroy held tool |
| `meteoriron` | Drop meteoric iron near anvil |
| `dropingot` | Drop random metal ingot |
| `slag` | Drop useless slag |
| `anvilblessing` | Drop rare smithing material |

### Items & Drops
| Action ID | Description |
|-----------|-------------|
| `tooldrop` | Drop a random tool |
| `fooddrop` | Drop random food items |
| `randomore` | Drop random ore |
| `trash` | Drop useless junk items |
| `giveitem` | Give a specific item (JSON-configurable) |

### Environment
| Action ID | Description |
|-----------|-------------|
| `storm` | Start a rain/lightning storm |
| `clearsky` | Clear weather |
| `night` | Jump to night time |
| `day` | Jump to day time |
| `sunrise` | Jump to sunrise |
| `earthquake` | Shake the earth, drop debris |
| `meteorshower` | Falling meteoric iron rain |

### Meta / Chain Reactions
| Action ID | Description |
|-----------|-------------|
| `chaos` | Fire 4 random dark actions in sequence |
| `blessing` | Fire 4 random light actions in sequence |
| `spin` | Random action from the entire pool |
| `ping` | Test action — sends a chat confirmation |

### Voting & Interaction
| Action ID | Description |
|-----------|-------------|
| `votespawn` | Chat votes on which mob type to spawn |
| `voteweather` | Chat votes on weather type |
| `votefate` | Chat votes on heal vs poison |
| `bounty` | Place a bounty on the streamer |
| `karmacheck` | Show the streamer's current karma in chat |

---

## Systems Overview

### Karma
Viewer actions shift karma between −15 (Dark tier 3) and +15 (Light tier 3). At extremes, passive effects trigger automatically (drifter spawns on Dark, random heals on Light). The streamer's karma tier is visible in chat and on the HUD.

### Doom Meter (Escalation)
A 0–100% meter that fills from dark actions and drains from light ones. At 25/50/75% thresholds, warnings fire. At 100% — Cataclysm — a chain of devastating actions hits automatically. The meter resets after Cataclysm.

### Bounty System
Viewers each get one bounty to place per cooldown. When the bounty count hits the threshold (default: 5), a punishment action fires automatically. The bounty HUD shows the current count.

### Combo System
When multiple viewers trigger the same action within the combo window, a bonus effect fires. Dark combos add extra hostile actions; light combos add extra beneficial ones.

### Cooldowns
Per-action, per-viewer, and global cooldowns are all configurable. Override individual action cooldowns in the `ActionCooldownOverrides` map in config.

### Custom Actions
Define new actions entirely in `ActionDefinitions.json` using JSON effect definitions — no code needed. See [`docs/DOCS-CUSTOM-ACTIONS.md`](ChaosCast/ChaosCast/docs/DOCS-CUSTOM-ACTIONS.md).

---

## In-Game Commands

All commands are run in Vintage Story chat. Most require server operator privilege.

| Command | Description |
|---------|-------------|
| `/cast status` | Show system status (security, cooldowns, active features) |
| `/cast reload` | Hot-reload config and action definitions |
| `/cast karma` | Show your current karma and tier |
| `/cast karma <player>` | Show another player's karma |
| `/cast doom` | Show current doom meter value |
| `/cast bounty` | Show your current bounty count |
| `/cast test <action>` | Trigger an action on yourself for testing |
| `/cast actions` | List all registered action IDs |

---

## Optional: ImGui Dashboard & Node Editor

Install the [vsimgui mod](https://mods.vintagestory.at/vsimgui) on your **client** to unlock:

- **F7** — Streamer Dashboard: live karma, doom meter, bounty count, recent action feed
- **F8** — Visual Action Node Editor: drag-and-drop canvas to build and export `ActionDefinitions.json` entries

Both are soft dependencies — the mod works fine without vsimgui. Enable/disable in config:
```json
"ImGuiDashboard": {
  "EnableImGuiDashboard": true,
  "EnableNodeEditor": true
}
```

---

## Building from Source

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Vintage Story installed locally
- `VINTAGE_STORY` environment variable pointing to your install folder

```powershell
[System.Environment]::SetEnvironmentVariable("VINTAGE_STORY", "C:\Program Files\Vintage Story", "User")
```

### Debug Build (auto-deploys to local Mods folder)
```powershell
cd ChaosCast/ChaosCast
dotnet build
```

### Release Package (creates distributable zip)
```powershell
dotnet build -c Release -t:Package
# Output: bin/Release/package/ChaosCast-X.Y.Z-alpha.zip
```

### Publishing a Release
1. Update `"version"` in `modinfo.json`
2. Commit and push
3. Tag the commit and push the tag:
```powershell
git tag v0.1.0
git push origin v0.1.0
```
The release workflow fires automatically and publishes a GitHub Release with the zip attached.

---
## Support

- **Report bugs or request features:** [GitHub Issues](https://github.com/DomDaddyDerg/ChaosCastSolution/issues)
- **Ask questions or get quick help:** [GitHub Discussions](https://github.com/DomDaddyDerg/ChaosCastSolution/discussions)
- **See our FAQ/troubleshooting:** [SUPPORT.md](./SUPPORT.md)
- **Auto-responses:** Issues will receive an immediate bot reply with helpful links.

## Troubleshooting

**HTTP listener won't start**
- Check that port 8081 is not in use: `netstat -ano | findstr 8081`
- Change the port in `HttpListenerPrefix`, update Streamer.bot to match, and restart the game

**Actions fire but nothing happens**
- Check the server log for `[ChaosCast]` warnings, such as `Unknown entity`
- Run `/cast status` — verify you are the authorized player
- Check `AuthorizedStreamerName` matches your exact in-game name (case-insensitive)
- If `EnableSecurity` is `true`, confirm you are connected as that player

**Streamer.bot isn't sending anything**
- Test directly with PowerShell:
  ```powershell
  Invoke-RestMethod -Uri "http://localhost:8081/vs/" -Method POST -ContentType "application/json" -Body '{"action":"ping","target":"YourName","viewer":"test"}'
  ```
- Check Streamer.bot logs for HTTP errors

**Native Twitch — no events received**
- Confirm `EnableTwitchEventSub: true` in config
- Check `TwitchChannelName` is lowercase and matches your Twitch login exactly
- Re-generate your access token if logs show "Token expired"

**Mod not loading**
- Confirm the `.zip` is in `Mods/` on both server and client — do not extract it
- Check the server log for `[ChaosCast]` lines on startup

Full docs: [`ChaosCast/ChaosCast/docs/`](ChaosCast/ChaosCast/docs/)

---

## License

MIT — see [LICENSE](LICENSE) for details.

*Made by DomDaddyDerg*
