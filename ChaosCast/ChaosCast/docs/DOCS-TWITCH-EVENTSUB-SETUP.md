# Twitch EventSub Native Integration Setup Guide

**Phase 31** — This guide walks through enabling the mod's built-in Twitch EventSub client so you can receive channel point redeems and chat commands **directly**, without Streamer.bot installed.

---

## Overview

The mod supports three input modes, controlled by `TwitchInputMode` in your config:

| Mode | HttpListener | Twitch EventSub | Use When |
|------|-------------|-----------------|----------|
| `"both"` (default) | ✅ Running | ✅ Running | You want Streamer.bot for complex automations + direct Twitch for simple redeems |
| `"twitch"` | ❌ Disabled | ✅ Running | No Streamer.bot — pure native Twitch integration |
| `"streamerbot"` | ✅ Running | ❌ Disabled | Legacy / Streamer.bot-only setup |

`"both"` and `"twitch"` also need `EnableTwitchEventSub` set to `true`. `"streamerbot"` keeps EventSub off whatever that setting says. The older value `"cast"` still works and means the same as `"streamerbot"`.

---

## Step 1: Create a Twitch Developer Application

1. Go to [https://dev.twitch.tv/console](https://dev.twitch.tv/console)
2. Click **Register Your Application**
3. Fill in the form:
   - **Name:** anything (e.g. `TwitchVsMod`)
   - **OAuth Redirect URLs:** `http://localhost`
   - **Category:** Game Integration
4. Click **Create**, then copy your **Client ID** — you'll need it in the config

---

## Step 2: Generate a User Access Token

You need a **User Access Token** (not a Client Credentials token) with these OAuth scopes:

| Scope | Purpose |
|-------|---------|
| `channel:read:redemptions` | Receive channel point redeem events |
| `user:read:chat` | Receive chat message events |

### Easy Method — Twitch Token Generator

Use **[https://twitchtokengenerator.com](https://twitchtokengenerator.com)**:
1. Select **Custom Scope Token**
2. Enable `channel:read:redemptions` and `user:read:chat`
3. Click **Generate Token** and authorize with your Twitch account
4. Copy the **Access Token** shown on the results page

> ⚠️ Tokens expire. If the mod logs `"Token expired"`, generate a new one and update your config.

---

## Step 3: Configure the Mod

Open `ModConfig/ChaosCast/ChaosCastConfig.json` (created on first run) and fill in the `TwitchEventSub` section:

```json
"TwitchEventSub": {
  "EnableTwitchEventSub": true,
  "TwitchClientId": "YOUR_CLIENT_ID_HERE",
  "TwitchAccessToken": "YOUR_ACCESS_TOKEN_HERE",
  "TwitchChannelName": "yourchannelname",
  "TwitchInputMode": "twitch",
  "EnableTwitchRedeems": true,
  "EnableTwitchChatCommands": true,
  "TwitchCommandPrefix": "!",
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
  },
  "TwitchCommandMappings": {
    "voidrift": "voidrift",
    "heal": "heal",
    "poison": "poison",
    "bounty": "bounty",
    "karma": "karmacheck"
  }
}
```

> **TwitchChannelName** must be the broadcaster's login name in **lowercase** (e.g. `"mystreamer"`, not `"MyStreamer"`).

---

## Step 4: Set Up Channel Point Rewards in Twitch Dashboard

1. Go to [https://dashboard.twitch.tv](https://dashboard.twitch.tv) → **Viewer Rewards** → **Channel Points** → **Manage Rewards & Challenges**
2. Click **Add Custom Reward**
3. Set the **Reward Name** to exactly match a key in your `TwitchRedeemMappings` (e.g. `"Void Rift"`)
4. Set cost, require viewer input if you want them to specify a target player, and save

> **Target player via viewer input:** If you enable "Require Viewer to Enter Text", the text they type becomes the `TargetPlayer`. Leave it disabled to let the server's targeting logic pick a player automatically.

---

## How Redeem Title → Action Mapping Works

When a viewer redeems a channel point reward:

1. The mod receives the event from Twitch's WebSocket
2. It looks up the **reward title** in `TwitchRedeemMappings`
3. If found, it creates a packet with the mapped **action ID**
4. The viewer's typed input (if any) becomes the `TargetPlayer`
5. The packet is relayed to the server exactly like a Streamer.bot payload

If the reward title is **not** in your mappings, the mod logs a warning:
```
[TwitchEventSub] Unmapped redeem received: 'My Reward' — add it to TwitchRedeemMappings in config
```

---

## How Chat Command → Action Mapping Works

When a viewer types a chat message:

1. The mod checks if it starts with `TwitchCommandPrefix` (default `!`)
2. It parses the command name (e.g. `!voidrift PlayerName`)
3. It looks up the command in `TwitchCommandMappings`
4. If found, the first argument after the command becomes the `TargetPlayer`
5. If no target is given and `FallbackToStreamer` is `true` in your `Targeting` config, the streamer is targeted

If the command is **not** in your mappings, the message is silently ignored (not every chat message is a command).

---

## Admin Commands (In-Game)

| Command | Description |
|---------|-------------|
| `/cast twitch status` | Show EventSub connection state, channel, session ID |
| `/cast twitch mappings` | List all configured redeem and command mappings |
| `/cast twitch reconnect` | Force-stop the EventSub client (reconnects on next game start) |
| `/cast status` | Full status including Input Mode and EventSub state |
| `/cast reload` | Reload config from disk |

---

## Troubleshooting

### Token Expired
```
[TwitchEventSub] Token expired or invalid while looking up broadcaster ID. Please refresh your access token.
```
**Fix:** Generate a new token at [twitchtokengenerator.com](https://twitchtokengenerator.com) and update `TwitchAccessToken` in your config, then use `/cast reload`.

### Wrong Channel Name
```
[TwitchEventSub] Could not resolve broadcaster ID for channel 'MyChannel'. Check TwitchChannelName in config.
```
**Fix:** `TwitchChannelName` must be the **login name in lowercase**, not the display name.

### Unmapped Redeem / Command
```
[TwitchEventSub] Unmapped redeem received: 'My Reward Title' — add it to TwitchRedeemMappings in config
```
**Fix:** Copy the exact reward title from Twitch into your `TwitchRedeemMappings` dictionary. Titles are matched case-insensitively.

### EventSub Not Starting
Check that all three required fields are filled in:
- `TwitchClientId` — from your Twitch Developer Console app
- `TwitchAccessToken` — user access token with required scopes
- `TwitchChannelName` — the channel login name

And `EnableTwitchEventSub` must be `true`.

---

## Zero Extra Dependencies

The EventSub client uses only built-in .NET APIs:
- `System.Net.WebSockets.ClientWebSocket` — WebSocket connection
- `System.Net.Http.HttpClient` — API calls for broadcaster ID lookup and subscriptions
- `Newtonsoft.Json` — already a project dependency

No additional NuGet packages required.
