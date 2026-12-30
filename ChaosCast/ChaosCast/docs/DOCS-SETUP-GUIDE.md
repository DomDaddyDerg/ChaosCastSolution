# DOCS-SETUP-GUIDE — Streamer.bot Integration Quick Start

**For:** DomDaddyDerg  
**Last Updated:** 2025

---

## Prerequisites

- Vintage Story 1.21 with the ChaosCast mod installed
- Streamer.bot installed and running on the same PC as Vintage Story
- A Twitch channel with Streamer.bot connected

---

## Step 1: Install the Mod

1. Build the mod or get the release `.zip`
2. Copy to your Vintage Story `Mods/` folder
3. Start Vintage Story — the mod generates `ChaosCastConfig.json` in `ModConfig/ChaosCast/`
4. Set `"AuthorizedStreamerName"` to your in-game player name in the config
5. Restart or run `/cast reload` in-game

---

## Step 2: Verify the Mod is Running

In Vintage Story, open chat and run:

```
/cast status
```

You should see:
```
[StreamerBot] Status:
  Security: ENABLED
  Authorized Player: DomDaddyDerg
  Cooldowns: ENABLED
  ...
```

The client-side HTTP listener starts automatically on `http://localhost:8081/vs/`.

---

## Step 3: Create a Streamer.bot Action

In Streamer.bot:

1. **Create a new Action** (e.g., "Twitch Heal")
2. Add a **Sub-Action → C# → Execute C# Code**
3. Paste this template:

```csharp
using System;
using System.Net.Http;
using System.Threading.Tasks;

public class CPHInline
{
    public bool Execute()
    {
        string action = "heal";
        string target = "DomDaddyDerg";
        string viewer = args["userName"]?.ToString() ?? "Unknown";

        string json = $"{{\"action\":\"{action}\",\"target\":\"{target}\",\"viewer\":\"{viewer}\"}}";

        try
        {
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(3);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = client.PostAsync("http://localhost:8081/vs/", content).Result;
            CPH.LogInfo($"[VS Mod] {action}: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"[VS Mod] Failed: {ex.Message}");
        }

        return true;
    }
}
```

4. **Hook it to a Twitch trigger** (channel point redeem, chat command, etc.)

---

## Step 4: Test It

From PowerShell (while Vintage Story is running):

```powershell
Invoke-RestMethod -Uri "http://localhost:8081/vs/" -Method POST -ContentType "application/json" -Body '{"action":"ping","target":"DomDaddyDerg","viewer":"TestViewer"}'
```

You should see a chat message in-game confirming the ping.

---

## JSON Payload Format

Every action uses the same POST format:

```json
{
  "action": "heal",
  "target": "DomDaddyDerg",
  "viewer": "SomeTwitchUser",
  "cost": 0,
  "extraData": ""
}
```

| Field | Required | Description |
|-------|----------|-------------|
| `action` | **Yes** | Action ID (e.g., `"heal"`, `"voidrift"`, `"chaos"`) |
| `target` | No | Player name, `"streamer"`, `"random"`, or omit for default |
| `viewer` | No | Twitch viewer name (shown in chat feedback) |
| `cost` | No | Channel points spent (for `purify`/`humble` validation) |
| `extraData` | No | Extra data for specific actions (vote choice, item code for `give`) |

### Special Payloads

**Give a specific item:**
```json
{"action":"give","target":"DomDaddyDerg","viewer":"Santa","item":"game:ingot-gold","count":3}
```

**Teleport to coordinates:**
```json
{"action":"teleport","target":"DomDaddyDerg","viewer":"Navigator","x":100,"y":120,"z":-50}
```

**Cast a vote:**
```json
{"action":"vote","viewer":"VoterName","extraData":"2"}
```

---

## Built-In Actions

41 actions are set in `ActionDefinitions.json` and can be edited there. The Chains, Voting, Karma and Utility actions, `temporalsanctuary` and `bounty` are built into the code and are not in that file.

See `DOCS-TESTING-GUIDE.md` for the full list with test commands and config keys.

| Category | Actions |
|----------|---------|
| Temporal | `voidrift`, `astralblessing`, `temporalstorm`, `temporalsanctuary`, `drifterinvasion` |
| Forge | `stoke`, `quench`, `perfectheat`, `meteoriron`, `dropingot`, `slag`, `hammercurse`, `anvilblessing`, `toolbreak` |
| Spawns | `spawndrifter`, `spawnlocust`, `spawnwolf`, `spawnchicken`, `spawnpig`, `randomhorde`, `bossraid` |
| Weather | `rain`, `clearsky`, `storm` |
| Time | `day`, `night`, `sunrise`, `sunset` |
| World | `earthquake`, `meteorshower` |
| Player | `heal`, `feed`, `poison`, `speed`, `slow`, `teleport`, `randomtp` |
| Items | `give`, `randomore`, `fooddrop`, `tooldrop`, `trash` |
| Chains | `chaos`, `blessing` |
| Voting | `votespawn`, `voteweather`, `votefate`, `vote` |
| Karma | `purify`, `humble`, `karmacheck` |
| Utility | `ping` |

---

## Streamer.bot Template Variants

### Channel Point Redeem → Action

```csharp
public bool Execute()
{
    string action = "voidrift";
    string target = "DomDaddyDerg";
    string viewer = args["userName"]?.ToString() ?? "Unknown";
    int cost = Convert.ToInt32(args.ContainsKey("rewardCost") ? args["rewardCost"] : 0);

    string json = $"{{\"action\":\"{action}\",\"target\":\"{target}\",\"viewer\":\"{viewer}\",\"cost\":{cost}}}";

    try
    {
        using var client = new HttpClient();
        client.Timeout = TimeSpan.FromSeconds(3);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        client.PostAsync("http://localhost:8081/vs/", content).Wait();
    }
    catch { }

    return true;
}
```

### Chat Command with Viewer Targeting

For `!heal @playername`:

```csharp
public bool Execute()
{
    string action = "heal";
    string viewer = args["userName"]?.ToString() ?? "Unknown";
    string input = args.ContainsKey("rawInput") ? args["rawInput"].ToString().Trim() : "";
    string target = string.IsNullOrEmpty(input) ? "DomDaddyDerg" : input.Replace("@", "");

    string json = $"{{\"action\":\"{action}\",\"target\":\"{target}\",\"viewer\":\"{viewer}\"}}";

    try
    {
        using var client = new HttpClient();
        client.Timeout = TimeSpan.FromSeconds(3);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        client.PostAsync("http://localhost:8081/vs/", content).Wait();
    }
    catch { }

    return true;
}
```

### Random Target

```csharp
string json = $"{{\"action\":\"spawndrifter\",\"target\":\"random\",\"viewer\":\"{viewer}\"}}";
```

---

## Troubleshooting

### "Connection refused" from Streamer.bot

- Vintage Story must be running with the mod loaded **before** Streamer.bot sends the request.
- Check that `HttpListenerPrefix` in config matches the URL in your C# sub-action (default: `http://localhost:8081/vs/`).
- If port 8081 is in use, change the port in both `HttpListenerPrefix` and the Streamer.bot URL, then restart the game.

### Actions fire but nothing happens in-game

- Check Vintage Story server log for `[StreamerBot]` messages.
- Verify `AuthorizedStreamerName` matches your in-game name exactly (case-insensitive but must match).
- If `EnableSecurity` is `true`, only the authorized player's client can relay packets.

### One action fails but others work

- Search the server log for `[ChaosCast]` right after the action fires.
- `Unknown entity '...'` means `ActionDefinitions.json` names a creature that does not exist in your game version or mods. Correct the code in that file.
- Installs that created `ActionDefinitions.json` before the code fixes still contain codes the game does not have. Updating the mod never overwrites that file. Replace the codes listed under `[Unreleased]` in [`CHANGELOG.md`](../CHANGELOG.md), then run `/cast reload`.
- If Streamer.bot reports status 400, the payload is not valid JSON or has no `action`. Escape quotes in viewer and donor names.

### "Cooldown" messages blocking actions

- Actions have default cooldowns (5s action, 10s viewer, 2s global).
- Use `/cast cooldown reset all` to clear.
- Adjust `DefaultActionCooldown`, `DefaultViewerCooldown`, `GlobalCooldown` in config.
- Add per-action overrides in `ActionCooldownOverrides`.

### "Unknown action" error

- Action names are case-insensitive but must match exactly (e.g., `"heal"` not `"Heal!"`)
- Check `DOCS-TESTING-GUIDE.md` for the correct action ID
- For custom actions, ensure `EnableCustomActions` is `true` and the action is `"Enabled": true`

### Karma HUD not showing

- Check `EnableKarmaHud` is `true` in config
- HUD auto-hides when karma is 0 (Neutral) — trigger an action to see it
- Try `/cast reload` to re-initialize

### Mod crashes on startup

- Delete `ChaosCastConfig.json` from `ModConfig/ChaosCast/` — the mod will generate a fresh default
- Check for malformed JSON in the config file (missing commas, brackets)
- Check server logs for the specific error message

### Actions work in singleplayer but not multiplayer

- This mod uses a client→server relay. The **streamer's client** must be connected to the server.
- The server receives the packet over the game's network channel — no custom ports needed.
- BisectHosting or other hosts don't need any firewall changes.

---

## Dual-Mode Setup (Streamer.bot + Native Twitch EventSub)

Both input pipelines can run **simultaneously** using `TwitchInputMode: "both"` (the default when EventSub is enabled).

### How dual-mode works

```
Twitch ? Streamer.bot ? HTTP POST localhost ? HttpListener -+
                                                             +-? pendingPackets queue -? Server -? ExecuteAction()
Twitch EventSub WebSocket ? TwitchEventSubClient -----------+
```

Both pipelines produce identical `StreamerBotEventPacket` objects and feed into the same queue. The server side is completely unaware of which source triggered an action.

### Recommended split

| Use Streamer.bot For | Use Native EventSub For |
|---------------------|------------------------|
| Complex automations with conditions | Simple channel point redeems |
| Multi-step action chains | Chat `!command` triggers |
| Sub/follow/bits/raid events | Low-latency single-action redeems |
| Integration with OBS, MIDI, etc. | Setups without Streamer.bot installed |

### Setup steps for dual-mode

1. Keep your existing Streamer.bot configuration intact
2. Set `TwitchInputMode` to `"both"` in config
3. Set `EnableTwitchEventSub` to `true`
4. Fill in `TwitchClientId`, `TwitchAccessToken`, `TwitchChannelName`
5. Configure `TwitchRedeemMappings` for rewards you want handled natively
6. Leave complex rewards mapped only in Streamer.bot � they won't appear in EventSub mappings so the mod ignores them

### Streamer.bot only, including charity donations

Use this when every action should come from Streamer.bot, for example Tiltify to Streamer.bot to ChaosCast.

1. On the streamer's PC, open `ModConfig/ChaosCast/ChaosCastConfig.json` in the Vintage Story data folder (`%appdata%/VintagestoryData` by default on Windows).
2. Find the existing `"TwitchEventSub"` section and set these two values. Leave the rest of the section as it is.

```json
"TwitchEventSub": {
  "EnableTwitchEventSub": false,
  "TwitchInputMode": "streamerbot"
}
```

3. Restart the game.

Either setting turns native Twitch input off. `EnableTwitchEventSub` is already `false` by default.

ChaosCast cannot tell a donation from any other Streamer.bot request. To accept donations only, limit it in Streamer.bot:

- Attach the ChaosCast HTTP sub-action only to your charity donation trigger.
- Remove or disable it on channel point, command, bits and sub triggers.
- Choose the action by donation amount inside Streamer.bot.
- Send only `action`, `target` and `viewer`. Extra fields replace effect settings of the same name, so a field called `amount` would change how much `heal` or `feed` restores.

### No-Streamer.bot setup

Set `TwitchInputMode` to `"twitch"` to disable the HttpListener entirely and use only native EventSub.
See [`DOCS-TWITCH-EVENTSUB-SETUP.md`](DOCS-TWITCH-EVENTSUB-SETUP.md) for the full walkthrough.
