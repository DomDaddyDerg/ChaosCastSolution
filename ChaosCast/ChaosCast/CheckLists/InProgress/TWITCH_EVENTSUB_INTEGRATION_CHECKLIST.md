# Twitch EventSub Integration Checklist (Phase 31)

**Status:** Weeks 1-5 Complete — Week 6 (Integration Testing) Pending
**Last Updated:** 2025
**Goal:** Allow the mod to receive Twitch events directly (no Streamer.bot required) while keeping full Streamer.bot support as an alternative input pipeline.

---

## Architecture Overview

**Current flow (Streamer.bot):**
```
Twitch -> Streamer.bot -> HTTP POST localhost -> Client HttpListener -> IClientNetworkChannel -> Server -> ExecuteAction()
```

**New flow (Native Twitch EventSub):**
```
Twitch EventSub WebSocket -> Client TwitchEventSubClient -> IClientNetworkChannel -> Server -> ExecuteAction()
```

**Key insight:** Both pipelines produce the same `StreamerBotEventPacket` and feed into the same `pendingPackets` queue. The server side does not change at all. Only the client gains a second input source.

**Input Modes (config-driven via `TwitchInputMode`):**
- `"streamerbot"` — HttpListener only (current default, fully backwards compatible)
- `"twitch"` — EventSub WebSocket only (no Streamer.bot needed)
- `"both"` — both inputs run simultaneously

---

## Week 1: Config & OAuth Foundation — COMPLETE

### 1.1 Config Section
1. - [x] Create `TwitchEventSubConfig` class in `StreamerBotConfig.cs`
2. - [x] Add `EnableTwitchEventSub` (bool, default: `false`)
3. - [x] Add `TwitchClientId` (string) — from Twitch Developer Console app
4. - [x] Add `TwitchAccessToken` (string) — user access token with required scopes
5. - [x] Add `TwitchChannelName` (string) — the broadcaster's Twitch channel to listen on
6. - [x] Add `TwitchInputMode` (string, default: `"both"`) — `"streamerbot"`, `"twitch"`, or `"both"`
7. - [x] Add `TwitchRedeemMappings` (Dictionary<string, string>) — maps reward title to action ID (e.g., `"Void Rift": "voidrift"`)
8. - [x] Add `TwitchCommandPrefix` (string, default: `"!"`) — prefix for chat command triggers
9. - [x] Add `TwitchCommandMappings` (Dictionary<string, string>) — maps chat command to action ID (e.g., `"voidrift": "voidrift"`)
10. - [x] Add `EnableTwitchChatCommands` (bool, default: `true`)
11. - [x] Add `EnableTwitchRedeems` (bool, default: `true`)
12. - [x] Add `TwitchEventSub` section to `StreamerBotConfig` root class
13. - [x] Add null-check in `LoadConfiguration` (`config.TwitchEventSub ??= defaults.TwitchEventSub`)
14. - [x] Add defaults in `CreateDefault()`

### 1.2 Input Mode Logic
1. - [x] In `StartClientSide`, check `TwitchInputMode`:
   - `"streamerbot"` — start only HttpListener (current behavior)
   - `"twitch"` — start only EventSub WebSocket, skip HttpListener
   - `"both"` — start both inputs side by side
2. - [x] Both pipelines enqueue into the same `pendingPackets` `ConcurrentQueue`
3. - [x] `DrainPendingPackets` tick sends all queued packets — no server changes needed

---

## Week 2: Twitch EventSub WebSocket Client — COMPLETE

### 2.1 Core Client (`src/Twitch/TwitchEventSubClient.cs`)
1. - [x] Use `System.Net.WebSockets.ClientWebSocket` (built into .NET, zero NuGet dependencies)
2. - [x] Connect to `wss://eventsub.wss.twitch.tv/ws`
3. - [x] Handle `session_welcome` — extract `session.id` for subscription registration
4. - [x] Handle `session_keepalive` — no-op, reset timeout
5. - [x] Handle `session_reconnect` — reconnect to new URL
6. - [x] Handle `notification` — parse event data and produce `StreamerBotEventPacket`
7. - [x] Auto-reconnect on disconnect with exponential backoff
8. - [x] `try-catch` around all JSON parsing and WebSocket reads
9. - [x] Background task via `Task.Run()` (same pattern as HttpListener)
10. - [x] Clean shutdown via `CancellationTokenSource`

### 2.2 Event Subscription Registration (`src/Twitch/TwitchApiHelper.cs`)
1. - [x] `POST https://api.twitch.tv/helix/eventsub/subscriptions` with session transport
2. - [x] Subscribe to `channel.channel_points_custom_reward_redemption.add`
3. - [x] Subscribe to `channel.chat.message` (requires `user:read:chat` scope)
4. - [x] Include `Client-ID` and `Authorization: Bearer <token>` headers
5. - [x] Handle 401 (token expired) gracefully with log warning
6. - [x] Resolve broadcaster user ID from channel name via `GET /helix/users?login={channelName}`
7. - [x] Cache broadcaster ID after first lookup

### 2.3 Event-to-Packet Translation (`src/Twitch/TwitchEventMapper.cs`)
1. - [x] `MapRedeemToPacket(JObject eventData, TwitchEventSubConfig config)` -> `StreamerBotEventPacket`
   - Read `reward.title` -> look up in `TwitchRedeemMappings` -> set `ActionId`
   - Read `user_input` -> parse for target player name -> set `TargetPlayer`
   - Read `user_name` -> set `TriggeringViewer`
   - Read `reward.cost` -> set `Cost`
   - Log warning and skip if reward title not in mappings
2. - [x] `MapChatCommandToPacket(JObject eventData, TwitchEventSubConfig config)` -> `StreamerBotEventPacket`
   - Read `message.text` -> check starts with `TwitchCommandPrefix`
   - Parse command name and arguments (e.g., `!voidrift PlayerName`)
   - Look up command in `TwitchCommandMappings` -> set `ActionId`
   - First argument after command -> set `TargetPlayer`
   - Read `chatter.user_name` -> set `TriggeringViewer`
   - Silently ignore if command not in mappings (not every chat message is a command)
3. - [x] Return `null` for unmapped events (caller skips enqueue)

---

## Week 3: Mod System Wiring & Lifecycle — COMPLETE

### 3.1 StartClientSide Integration
1. - [x] Add `TwitchEventSubClient` field to mod system
2. - [x] If `TwitchInputMode` is `"twitch"` or `"both"`:
   - Validate config (ClientId, AccessToken, ChannelName all non-empty)
   - Create `TwitchEventSubClient` instance
   - Pass `pendingPackets` queue and config to client
   - Start WebSocket connection via `Task.Run()`
   - Log: `"[StreamerBot] Twitch EventSub client started for channel: {channelName}"`
3. - [x] If `TwitchInputMode` is `"streamerbot"`:
   - Skip EventSub initialization
   - Log: `"[StreamerBot] Twitch EventSub disabled, using Streamer.bot only"`
4. - [x] If `TwitchInputMode` is `"twitch"`:
   - Skip HttpListener initialization entirely
   - Log: `"[StreamerBot] HttpListener disabled, using native Twitch only"`

### 3.2 Dispose & Cleanup
1. - [x] Cancel WebSocket `CancellationToken` in `Dispose()`
2. - [x] Close WebSocket connection gracefully
3. - [x] Log: `"[StreamerBot] Twitch EventSub client stopped"`
4. - [x] Existing HttpListener cleanup unchanged

### 3.3 Reload Support
1. - [x] `/cast reload` stops existing EventSub client and re-reads config
2. - [ ] Start new client with updated settings after reload — **client-side only, restarts on next client load**

---

## Week 4: Status, Logging & Admin Commands — COMPLETE

### 4.1 Status Integration (`/cast status`)
1. - [x] Show `Input Mode: both | streamerbot | twitch`
2. - [x] Show `Twitch EventSub: Connected | Disconnected | Disabled`
3. - [x] Show `Twitch Channel: {channelName}`
4. - [x] Show `Mapped Redeems: {count}`
5. - [x] Show `Mapped Commands: {count}`

### 4.2 Logging
1. - [x] Log all EventSub connection events (connect, disconnect, reconnect)
2. - [x] Log subscription confirmations
3. - [x] Log each mapped event received at debug level (gated by `EnableLogging`)
4. - [x] Log unmapped redeems/commands at warning level (helps users configure mappings)
5. - [x] Log token expiry warnings

### 4.3 Admin Commands
1. - [x] `/cast twitch status` — show EventSub connection state and active subscriptions
2. - [x] `/cast twitch reconnect` — force reconnect WebSocket
3. - [x] `/cast twitch mappings` — list all redeem and command mappings

---

## Week 5: Documentation & Default Mappings — COMPLETE

### 5.1 Default Redeem Mappings (in `CreateDefault()`)
1. - [x] `"Void Rift"` -> `"voidrift"`
2. - [x] `"Astral Blessing"` -> `"astralblessing"`
3. - [x] `"Spawn Drifters"` -> `"spawndrifter"`
4. - [x] `"Heal Player"` -> `"heal"`
5. - [x] `"Poison Player"` -> `"poison"`
6. - [x] `"Random Teleport"` -> `"randomtp"`
7. - [x] `"Boss Raid"` -> `"bossraid"`
8. - [x] `"Spin the Wheel"` -> `"spin"`
9. - [x] `"Place Bounty"` -> `"bounty"`

### 5.2 Default Command Mappings (in `CreateDefault()`)
1. - [x] `"voidrift"` -> `"voidrift"`
2. - [x] `"heal"` -> `"heal"`
3. - [x] `"poison"` -> `"poison"`
4. - [x] `"bounty"` -> `"bounty"`
5. - [x] `"karma"` -> `"karmacheck"`

### 5.3 Documentation
1. - [x] Create `docs/DOCS-TWITCH-EVENTSUB-SETUP.md`
   - How to create a Twitch Developer Application
   - Required OAuth scopes (`channel:read:redemptions`, `user:read:chat`)
   - How to generate an access token (link to Twitch token generator)
   - Config walkthrough with examples
   - How to set up channel point rewards in Twitch dashboard
   - How redeem title -> action mapping works
   - How chat command -> action mapping works
   - Troubleshooting: token expired, wrong channel, unmapped redeems
2. - [x] Update `docs/DOCS-CONFIGURATION.md` with `TwitchEventSub` section
3. - [x] Update `docs/DOCS-SETUP-GUIDE.md` with dual-mode explanation

---

## Week 6: Integration Testing — PENDING

### 6.1 Input Mode Tests
1. - [ ] Test EventSub-only mode (`TwitchInputMode: "twitch"`)
2. - [ ] Test Streamer.bot-only mode (`TwitchInputMode: "streamerbot"`)
3. - [ ] Test dual mode (`TwitchInputMode: "both"`)

### 6.2 Functional Tests
1. - [ ] Test channel point redeem -> action execution (end-to-end)
2. - [ ] Test chat command -> action execution with target player
3. - [ ] Test unmapped redeem/command produces warning log and graceful skip
4. - [ ] Test auto-reconnect on disconnect (simulate WebSocket drop)
5. - [ ] Test exponential backoff does not block main thread
6. - [ ] Test token expiry: 401 response produces log warning, no crash

### 6.3 Edge Case Tests
1. - [ ] Test `user_input` field empty (no target player specified) -> falls back to `PlayerResolver` default
2. - [ ] Test malformed JSON payload from EventSub -> `try-catch` handles gracefully
3. - [ ] Test config reload (`/cast reload`) while EventSub is connected
4. - [ ] Test both pipelines firing simultaneously in dual mode (no duplicate packets)
