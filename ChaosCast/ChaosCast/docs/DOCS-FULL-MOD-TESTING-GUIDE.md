# ChaosCast Full Mod Testing Guide

A single reference document for verifying every system in the ChaosCast mod — usable by developers, streamers, and testers. Work through each section top to bottom for a complete validation pass.

---

## Table of Contents

1. [Prerequisites & Environment Setup](#1-prerequisites--environment-setup)
2. [Installation & Build Verification](#2-installation--build-verification)
3. [Configuration File Validation](#3-configuration-file-validation)
4. [Input Mode Testing](#4-input-mode-testing)
   - 4.1 [Streamer.bot Mode (cast)](#41-streamerbot-mode-cast)
   - 4.2 [Native Twitch EventSub Mode (twitch)](#42-native-twitch-eventsub-mode-twitch)
   - 4.3 [Dual / Both Mode](#43-dual--both-mode)
5. [Security & Authorization](#5-security--authorization)
6. [Cooldown System](#6-cooldown-system)
7. [Player Targeting & Resolution](#7-player-targeting--resolution)
8. [Effect Executor — Core Effects](#8-effect-executor--core-effects)
   - 8.1 [Health & Damage](#81-health--damage)
   - 8.2 [Temporal Stability](#82-temporal-stability)
   - 8.3 [Saturation & Speed](#83-saturation--speed)
   - 8.4 [Sounds & Particles](#84-sounds--particles)
   - 8.5 [Chat Messages](#85-chat-messages)
9. [Effect Executor — Advanced Effects](#9-effect-executor--advanced-effects)
   - 9.1 [Entity Spawning](#91-entity-spawning)
   - 9.2 [Item Drops](#92-item-drops)
   - 9.3 [Teleportation](#93-teleportation)
   - 9.4 [Weather & Time](#94-weather--time)
   - 9.5 [Forge / Blacksmithing Chaos](#95-forge--blacksmithing-chaos)
   - 9.6 [Block Manipulation](#96-block-manipulation)
   - 9.7 [Held Item Effects](#97-held-item-effects)
   - 9.8 [Composite Effects (Random / Sequence / Conditional / Delay)](#98-composite-effects-random--sequence--conditional--delay)
10. [Stateful / Legacy Actions (Switch Fallback)](#10-stateful--legacy-actions-switch-fallback)
    - 10.1 [Temporal Sanctuary](#101-temporal-sanctuary)
    - 10.2 [Voting Actions](#102-voting-actions)
    - 10.3 [Karma Actions](#103-karma-actions)
    - 10.4 [Bounty Action](#104-bounty-action)
11. [Karma System](#11-karma-system)
12. [Escalation / Doom Meter](#12-escalation--doom-meter)
13. [Bounty System](#13-bounty-system)
14. [Combo Tracker](#14-combo-tracker)
15. [Chain Reaction (Chaos & Blessing)](#15-chain-reaction-chaos--blessing)
16. [Voting System](#16-voting-system)
17. [Statistics Manager](#17-statistics-manager)
18. [HUD Elements](#18-hud-elements)
    - 18.1 [Karma HUD](#181-karma-hud)
    - 18.2 [Escalation / Doom Meter HUD](#182-escalation--doom-meter-hud)
    - 18.3 [Bounty HUD](#183-bounty-hud)
19. [ImGui Streamer Dashboard](#19-imgui-streamer-dashboard)
20. [Action Node Editor](#20-action-node-editor)
21. [ActionDefinitions.json & ActionRegistry](#21-actiondefinitionsjson--actionregistry)
22. [Network Channel & Packet Flow](#22-network-channel--packet-flow)
23. [Persistence (World Save / Load)](#23-persistence-world-save--load)
24. [Edge Cases & Stress Tests](#24-edge-cases--stress-tests)
25. [Regression Checklist](#25-regression-checklist)

---

## 1. Prerequisites & Environment Setup

| Item | Requirement |
|------|-------------|
| Vintage Story version | **1.21.x** |
| .NET SDK | **10.0** |
| Server type | Multiplayer (local or BisectHosting) |
| Streamer.bot | 0.2.x+ (only needed for `cast` or `both` input modes) |
| vsimgui mod | Required for ImGui Dashboard & Node Editor (soft dependency) |
| Twitch account | Required for native EventSub mode; Channel Points enabled |

**Checklist:**
- [ ] Vintage Story server and client both running on same or separate machines
- [ ] Mod `.dll` deployed to `%appdata%/VintagestoryData/Mods/` on the **client** machine
- [ ] `ChaosCastConfig.json` present in `%appdata%/VintagestoryData/ModConfig/ChaosCast/`
- [ ] At least one player online on the test server
- [ ] Log output accessible (client log: `%appdata%/VintagestoryData/Logs/client-main.txt`)

---

## 2. Installation & Build Verification

### Build from Source

```powershell
# From solution root
dotnet build ChaosCast\ChaosCast\ChaosCast.csproj -c Debug
```

**Expected:** Build succeeds with 0 errors. One `.dll` produced in `bin/Debug/`.

### Mod Load Check

- [ ] Launch Vintage Story with the mod enabled
- [ ] Open client log and search for `[ChaosCast]`
- [ ] Confirm log line: `Network channel registered: chaoscast`
- [ ] Confirm log line: `EffectExecutor initialized with X effect types` (should be **30+**)
- [ ] No `[ChaosCast] ERROR` lines on startup

---

## 3. Configuration File Validation

Config file path: `%appdata%/VintagestoryData/ModConfig/ChaosCast/ChaosCastConfig.json`

### 3.1 Defaults Test
- [ ] Delete `ChaosCastConfig.json`, start client — confirm file is regenerated with defaults
- [ ] Default `HttpListenerPrefix` = `http://localhost:8081/vs/`
- [ ] Default `EnableSecurity` = `false`
- [ ] Default `EnableCooldowns` = `true`
- [ ] Default input mode: check `TwitchInputMode` field (default: `"both"`)

### 3.2 Key Fields to Validate

| Config Key | Expected Behavior When Changed |
|------------|-------------------------------|
| `AuthorizedStreamerName` | Only packets from this username are relayed |
| `EnableSecurity` | `false` = all packets pass; `true` = enforces streamer name check |
| `HttpListenerPrefix` | Changes the address and port the local HTTP listener binds to. `HttpListenerPort` is not read. |
| `TwitchInputMode` | `"cast"`, `"twitch"`, or `"both"` — controls which input paths are active |
| `EnableKarma` | `false` disables karma HUD and karma tracking |
| `EnableEscalation` | `false` disables doom meter |
| `EnableBounties` | `false` disables bounty system |
| `EnableVoting` | `false` disables vote actions |
| `EnableCooldowns` | `false` bypasses all cooldown checks |

---

## 4. Input Mode Testing

### 4.1 Streamer.bot Mode (`cast`)

Set in config: `"TwitchInputMode": "cast"`

- [ ] Client log shows: `HttpListener started on http://localhost:8081/vs/`
- [ ] Client log shows: `Twitch EventSub disabled, using Streamer.bot only`
- [ ] Twitch EventSub client is **not** initialized

**Send a test payload via PowerShell:**

```powershell
$body = '{"ActionId":"heal","TargetPlayer":"TestPlayer","TriggeringViewer":"TestViewer","Cost":0}'
Invoke-RestMethod -Uri "http://localhost:8081/vs/" -Method POST -Body $body -ContentType "application/json"
```

- [ ] Server log shows action received and processed
- [ ] Target player receives the heal effect in-game

### 4.2 Native Twitch EventSub Mode (`twitch`)

Set in config: `"TwitchInputMode": "twitch"`, `"EnableTwitchEventSub": true`

- [ ] Client log shows: `HttpListener disabled, using native Twitch EventSub only`
- [ ] Client log shows WebSocket connection to `wss://eventsub.wss.twitch.tv/ws`
- [ ] Client log shows: `Session ID acquired` after successful handshake
- [ ] Client log shows subscriptions created for configured event types

**Redeem Test (Channel Points):**
- [ ] Redeem a Channel Point reward mapped in `TwitchRedeemMappings`
- [ ] Confirm action fires in-game within ~2 seconds
- [ ] Unmapped redeem logs a warning: `Unmapped redeem received: 'RewardName'`

**Chat Command Test:**
- [ ] Type a command in Twitch chat matching `TwitchCommandPrefix` + mapped command (e.g., `!heal PlayerName`)
- [ ] Confirm action fires in-game
- [ ] Unmapped command is silently ignored (no spam in logs)

### 4.3 Dual / Both Mode

Set in config: `"TwitchInputMode": "both"`

- [ ] HTTP listener starts successfully
- [ ] Twitch EventSub WebSocket connects successfully
- [ ] Both a Streamer.bot POST and a Twitch chat command trigger actions independently in the same session
- [ ] No duplicate execution from both sources simultaneously

---

## 5. Security & Authorization

Set `"EnableSecurity": true` and `"AuthorizedStreamerName": "YourUsername"`.

- [ ] Packet from `AuthorizedStreamerName` → processed normally
- [ ] Packet from a **different** username → blocked, log shows security violation
- [ ] `LogSecurityViolations: true` → violation is written to log
- [ ] `LogSecurityViolations: false` → violation is silently dropped
- [ ] With `EnableSecurity: false` → all packets are processed regardless of sender name

> **Note:** `AuthorizedStreamerName` is a relay gate only. It does **not** determine action targets. Targets always resolve from `TargetPlayer` field in the packet.

---

## 6. Cooldown System

### Global Cooldown
- [ ] Fire two actions back-to-back within `GlobalCooldown` seconds (default: 2s)
- [ ] Second action is blocked with a cooldown message

### Action Cooldown
- [ ] Fire the same action twice within `DefaultActionCooldown` (default: 5s)
- [ ] Second is blocked until cooldown expires

### Viewer Cooldown
- [ ] Same viewer fires any two actions within `DefaultViewerCooldown` (default: 10s)
- [ ] Second is blocked

### Override Cooldowns
- [ ] Fire `bossraid` — confirm cooldown is 60s (overridden)
- [ ] Fire `temporalsanctuary` — confirm cooldown is 45s

### Disable Cooldowns
- [ ] Set `"EnableCooldowns": false`
- [ ] Fire same action multiple times rapidly — all should execute

---

## 7. Player Targeting & Resolution

- [ ] Send packet with `TargetPlayer` = exact in-game username → that player is targeted
- [ ] Send packet with `TargetPlayer` = empty/null and `FallbackToStreamer: true` → streamer (AuthorizedStreamerName) is targeted
- [ ] Send packet with `TargetPlayer` = empty/null and `FallbackToStreamer: false` → action fires on random online player (if `AllowRandomTargeting: true`)
- [ ] Send packet with `TargetPlayer` = non-existent player → action is dropped, log shows player not found
- [ ] `BroadcastTargetedActions: true` → chat message announces the targeted player

---

## 8. Effect Executor — Core Effects

For each test below, send a POST payload (Streamer.bot mode) or trigger via mapped Twitch redeem with the corresponding `ActionId`.

### 8.1 Health & Damage

| Action | Effect | Verification |
|--------|--------|-------------|
| `heal` | ModifyHealth (positive) | Target's HP increases visually |
| `damage` | DamagePlayer | Target takes damage, screen flashes red |
| `instakill` | DamagePlayer (max) | Target dies |
| `poison` | DamagePlayer (DoT) | Target receives poison status |

- [ ] ModifyHealth does not exceed player's max HP
- [ ] DamagePlayer at 1 HP kills the player (if configured)

### 8.2 Temporal Stability

| Action | Effect | Verification |
|--------|--------|-------------|
| `voidrift` | ModifyTemporalStability (drain) | Stability meter drops |
| `astralblessing` | ModifyTemporalStability (restore) | Stability meter rises |
| `temporalstorm` | ModifyTemporalStabilityRadius | All players in radius lose stability |

- [ ] Stability cannot go below 0 or above 1.0
- [ ] Sounds play on void rift and astral blessing
- [ ] Radius effect hits all players within `TemporalStormRadius` (default: 20 blocks)

### 8.3 Saturation & Speed

| Action | Effect | Verification |
|--------|--------|-------------|
| `feed` | ModifySaturation (positive) | Saturation bar fills |
| `starve` | ModifySaturation (negative) | Saturation bar drains |
| `speedboost` | ModifySpeed | Player moves faster for `SpeedDuration` seconds |
| `slow` | ModifySpeed (slow) | Player moves slower for `SlowDuration` seconds |

- [ ] Speed/slow effects expire after the configured duration
- [ ] Multiple speed effects don't stack infinitely

### 8.4 Sounds & Particles

- [ ] `PlaySound` with a valid `AssetLocation` plays audio at target's position
- [ ] Invalid `AssetLocation` logs a warning, does not crash
- [ ] `SpawnParticles` creates visible particle burst at target's position

### 8.5 Chat Messages

- [ ] `SendChatMessage` sends a message visible only to the target player
- [ ] `BroadcastMessage` sends a message visible to **all** online players
- [ ] Both include the viewer name and action info in the message (if configured)

---

## 9. Effect Executor — Advanced Effects

### 9.1 Entity Spawning

| Action | Expected Entity | Config Key |
|--------|----------------|------------|
| `spawndrifter` | 2 x `game:drifter-normal` | counts in `ActionDefinitions.json` |
| `spawnlocust` | 2 x `game:locust-corrupt`, 2 x `game:locust-bronze` | counts in `ActionDefinitions.json` |
| `spawnwolf` | 2 x `game:wolf-eurasian-adult-male`, 1 x `game:wolf-eurasian-adult-female` | counts in `ActionDefinitions.json` |
| `spawnchicken` | 5 x `game:chicken-hen` | counts in `ActionDefinitions.json` |
| `randomenemy` | SpawnEntityRandom — random hostile | pool in ActionDefinitions |
| `horde` | SpawnEntityMultipleTypes — mixed mob group | `RandomHordeMinCount`/`MaxCount` |
| `bossraid` | Boss + escort drifters | `BossRaidSpawnRadius`, `BossRaidEscortCount` |

- [ ] Entities spawn within the configured radius of target player
- [ ] Invalid entity AssetLocation logs error and skips (no crash)
- [ ] `SpawnFallingBlock` causes a block to fall at target position

### 9.2 Item Drops

| Action | Dropped Item | Config Key |
|--------|-------------|------------|
| `givemeteoriron` | Meteoric iron ingot | `MeteorIronDropCount` |
| `givefood` | Random food items | `FoodDropCount` |
| `givetrash` | Junk/useless items | `TrashDropCount` |
| `giveitem` | Specific item from `ExtraData` | `GiveItemDefaultCount` |
| `randomore` | Random ore | `RandomOreMinCount`/`MaxCount` |

- [ ] Items drop on the ground near the target player
- [ ] `SpawnItemEntityRandom` picks from a configured item pool
- [ ] `giveitem` with invalid item code logs warning and drops nothing

### 9.3 Teleportation

| Scenario | Expected |
|----------|----------|
| `randomtp` — no extra data | Teleport to random position within `RandomTpRadius` |
| `teleport` — ExtraData has `x`,`y`,`z` keys | Teleport to exact coordinates |
| Target is in a cave/underground | Teleport still completes (may place inside terrain — document as known) |

- [ ] Player is not teleported to inside a solid block (if coordinate teleport is used)
- [ ] Cooldown of 15s is enforced for both teleport actions

### 9.4 Weather & Time

| Action | Effect |
|--------|--------|
| `storm` | SetWeather → stormy weather |
| `clearsky` | SetWeather → clear |
| `setday` | SetTime → daytime |
| `setnight` | SetTime → nighttime |

- [ ] Weather change is visible within a few seconds of action
- [ ] Time change is visually immediate

### 9.5 Forge / Blacksmithing Chaos

- [ ] `stoke` — Searches within `ForgeSearchRadius` (default: 5 blocks) of target, increases forge temperature by `StokeTemperatureIncrease` (default: 200°)
- [ ] `quench` — Decreases forge temperature by `QuenchTemperatureDecrease` (default: 400°)
- [ ] No forge nearby → action logs "no forge found" and does nothing
- [ ] `hammercurse` — Reduces durability of held hammer by `HammerCurseDurabilityLoss` (default: 50)
- [ ] `breaktool` — Has `ToolBreakChance` (default: 40%) to destroy held tool

### 9.6 Block Manipulation

- [ ] `PlaceBlock` — Places the specified block at a position near the target
- [ ] `RemoveBlock` — Removes a block at specified position
- [ ] Invalid block code logs warning, does not crash

### 9.7 Held Item Effects

- [ ] `DropHeldItem` — Target player's held item drops to the ground
- [ ] `BreakHeldItem` — Target player's held item is destroyed
- [ ] `ModifyHeldItemDurability` — Held item's durability changes by specified amount
- [ ] All three do nothing (and log gracefully) if target has no held item

### 9.8 Composite Effects (Random / Sequence / Conditional / Delay)

| Effect Type | Test Procedure |
|-------------|---------------|
| `ExecuteRandomActions` | Action with this effect should execute one of its sub-actions randomly each trigger |
| `ExecuteActionSequence` | Each sub-action fires in order |
| `ConditionalEffect` | Effect only fires when its condition evaluates true (test both true and false conditions) |
| `Delay` | Observable pause between effects in a sequence |

- [ ] `ExecuteRandomActions` over 10 triggers shows variety (not always same sub-action)
- [ ] `Delay` of 2000ms produces a noticeable 2-second gap between effects

---

## 10. Stateful / Legacy Actions (Switch Fallback)

These actions cannot be expressed purely in JSON and use the legacy switch handler.

### 10.1 Temporal Sanctuary

ActionId: `temporalsanctuary`

- [ ] Fires → sanctuary bubble activates around target player
- [ ] Chat broadcasts sanctuary activation message
- [ ] Players within `TemporalSanctuaryRadius` (default: 10 blocks) are protected from stability drain
- [ ] Sanctuary expires after `TemporalSanctuaryDuration` (default: 60s)
- [ ] Chat broadcasts sanctuary expiry
- [ ] 45s cooldown is enforced before re-triggering

### 10.2 Voting Actions

ActionIds: `votespawn`, `voteweather`, `votefate`

See Section [16. Voting System](#16-voting-system) for full tests.

### 10.3 Karma Actions

ActionIds: `karmaup`, `karmadown`

See Section [11. Karma System](#11-karma-system) for full tests.

### 10.4 Bounty Action

ActionId: `bounty`

See Section [13. Bounty System](#13-bounty-system) for full tests.

---

## 11. Karma System

Requires `"EnableKarma": true` in config.

### Tier Thresholds (defaults)

| Tier | Karma Value |
|------|------------|
| VoidTouched | ≤ -15 |
| Corrupted | -14 to -10 |
| Unsettled | -9 to -5 |
| Neutral | -4 to 4 |
| Blessed | 5 to 9 |
| Radiant | 10 to 14 |
| Ascended | ≥ 15 |

### Test Cases

- [ ] `karmadown` action → target player's karma decreases, log shows new karma value
- [ ] `karmaup` action → target player's karma increases
- [ ] Karma crosses a tier boundary → in-game chat notifies the player of tier change
- [ ] Karma HUD updates to reflect new tier (see [18.1](#181-karma-hud))
- [ ] **VoidTouched tier** → passive negative effects apply (speed penalty, drifter spawns per config)
- [ ] **Ascended tier** → passive positive effects apply (speed bonus)
- [ ] `GetKarma` for player with no history returns 0
- [ ] Karma persists through server restart (see [23](#23-persistence-world-save--load))

### Karma Weights
- [ ] Actions defined in `KarmaActionWeights` with negative values increase dark karma on trigger
- [ ] Actions with positive values increase light karma on trigger
- [ ] Combo tracker uses karma weights to categorize actions (see [14](#14-combo-tracker))

---

## 12. Escalation / Doom Meter

Requires `"EnableEscalation": true` in config.

### Threshold Names

| Level | Threshold | Name |
|-------|-----------|------|
| 0 | 0% | Peaceful |
| 1 | 25% | Unease |
| 2 | 50% | Dread |
| 3 | 75% | Terror |
| 4 | 100% | Cataclysm |

### Test Cases

- [ ] Fire dark-weight actions (e.g., `voidrift`, `spawndrifters`) → meter increases
- [ ] Fire light-weight actions (e.g., `astralblessing`, `heal`) → meter decreases
- [ ] Meter crosses 25% → broadcast message "The air grows uneasy..." (or configured text)
- [ ] Meter crosses 50% → ambient hostile effect triggers (e.g., extra drifter spawns)
- [ ] Meter crosses 75% → more severe ambient effect
- [ ] Meter reaches 100% → **Cataclysm** auto-fires — confirm this triggers a cataclysm action
- [ ] Cataclysm fires only **once** until meter drops and resets (`cataclysmFired` flag)
- [ ] Escalation HUD updates in real time (see [18.2](#182-escalation--doom-meter-hud))
- [ ] Meter persists through server restart (see [23](#23-persistence-world-save--load))
- [ ] `EscalationDarkWeights` and `EscalationLightWeights` in config correctly map action IDs to weights

---

## 13. Bounty System

Requires `"EnableBounties": true` in config.

### Test Cases

- [ ] `bounty` action from viewer → places one bounty on the target player
- [ ] In-game chat announces: "X has Y bounties!"
- [ ] Same viewer tries to bounty the same player before `BountyViewerCooldown` expires → blocked with remaining time message
- [ ] Bounty count reaches `BountyThreshold` (default: check config) → punishment fires
- [ ] Punishment action is the configured `BountyPunishmentAction` in ActionDefinitions
- [ ] Bounty count resets after punishment fires
- [ ] `EnableBountyHud: true` → HUD shows active bounties (see [18.3](#183-bounty-hud))
- [ ] Bounty data persists through server restart (see [23](#23-persistence-world-save--load))

---

## 14. Combo Tracker

Requires `"EnableCombos": true` in config.

### How Combos Work

Multiple unique viewers trigger same-alignment actions within the sliding window → bonus combo effect fires.

### Test Cases

- [ ] 3+ unique viewers trigger dark-weight actions within the combo window → **Dark Combo** fires
- [ ] 3+ unique viewers trigger light-weight actions within the combo window → **Light Combo** fires
- [ ] Same viewer repeating does **not** satisfy uniqueness requirement
- [ ] Actions with karma weight = 0 (neutral) do not contribute to combos
- [ ] After a combo fires, `lastDarkCombo`/`lastLightCombo` cooldown prevents immediate re-trigger
- [ ] Combo bonus action is broadcasted to chat
- [ ] Expired records outside the sliding window are pruned and do not count

---

## 15. Chain Reaction (Chaos & Blessing)

Config keys: `ChaosActionCount`, `ChaosDelayMs`, `ChaosActionPool`, `BlessingActionCount`, `BlessingDelayMs`, `BlessingActionPool`

### Test Cases

- [ ] Trigger `chaos` action → `ChaosActionCount` (default: 4) random actions from `ChaosActionPool` fire sequentially
- [ ] Each sub-action is delayed by `ChaosDelayMs` (default: 2000ms) — 2s gap is observable
- [ ] If `ChaosActionPool` is empty → nothing fires, no crash
- [ ] Trigger `blessing` action → `BlessingActionCount` actions from `BlessingActionPool` fire
- [ ] Both respect cooldowns (60s default for `chaos` and `blessing`)
- [ ] Chain actions themselves trigger `EscalationManager.RecordAction` and `KarmaManager` updates

---

## 16. Voting System

Requires `"EnableVoting": true` in config.

### Vote Types

| ActionId | Options Presented |
|----------|------------------|
| `votespawn` | Entity spawn options (e.g., drifters, locusts, wolves) |
| `voteweather` | Weather options (storm, clear, snow) |
| `votefate` | Random fate options for the target player |

### Test Cases

- [ ] Trigger `votespawn` → server chat announces vote with numbered options
- [ ] Viewers send votes (via chat command or Streamer.bot) with option numbers (1, 2, 3...)
- [ ] Duplicate votes from same viewer: only latest vote counts
- [ ] After `VoteDuration` seconds (default: 30s) → vote ends, winning option executes
- [ ] At `VoteAnnounceInterval` (default: 10s) → running tally is announced in chat
- [ ] Tie vote → one of the tied options executes (random or first — document which)
- [ ] Attempting to start a second vote while one is active → blocked with message
- [ ] After vote ends, new vote can be started

---

## 17. Statistics Manager

Requires `"EnableStatistics": true` in config.

### Test Cases

- [ ] After multiple actions, `TotalActionsProcessed` count increases correctly
- [ ] `ActionCounts` dictionary correctly tallies per-action counts
- [ ] `ViewerCounts` dictionary correctly tallies per-viewer counts
- [ ] `TargetCounts` dictionary correctly tallies per-player-targeted counts
- [ ] `GetMostTriggeredAction()` returns the action with the highest count
- [ ] `GetMostActiveViewer()` returns the viewer with the most triggers
- [ ] `GetMostTargetedPlayer()` returns the most targeted player
- [ ] Stats auto-save every `StatsSaveIntervalSeconds` (default: 60s) — confirm in logs
- [ ] Stats persist through server restart (see [23](#23-persistence-world-save--load))
- [ ] `SessionStartTime` resets each server restart (per-session stat)

---

## 18. HUD Elements

### 18.1 Karma HUD

Requires `"EnableKarmaHud": true` and `"EnableKarma": true`.

- [ ] HUD displays current karma tier name on screen
- [ ] Position respects `KarmaHudPosition` config value
- [ ] HUD updates immediately when karma changes (no restart required)
- [ ] `EnableKarmaHud: false` → HUD is not rendered
- [ ] HUD is visible in single-player and multiplayer
- [ ] Does not overlap other vanilla HUD elements at default position

### 18.2 Escalation / Doom Meter HUD

Requires `"EnableEscalation": true`.

- [ ] HUD displays doom meter bar and current threshold name
- [ ] Bar fills and drains in real time as actions are triggered
- [ ] Threshold name changes at each 25% increment
- [ ] HUD is properly positioned and does not clip off screen

### 18.3 Bounty HUD

Requires `"EnableBounties": true` and `"EnableBountyHud": true`.

- [ ] HUD displays current bounty count for the local player
- [ ] Updates immediately when a bounty is placed on the local player
- [ ] Hidden or shows 0 when local player has no bounties

---

## 19. ImGui Streamer Dashboard

Requires `"EnableImGuiDashboard": true` and `vsimgui` mod installed.

- [ ] On startup: log confirms `vsimgui` detected and dashboard initialized
- [ ] If `vsimgui` is absent: log shows `ImGui dashboard enabled but vsimgui not installed — skipped` (no crash)
- [ ] If initialize fails: log shows fallback warning and native HUDs remain active
- [ ] Dashboard window opens in-game (check mod keybind or menu)
- [ ] Dashboard displays real-time stats: total actions, top viewer, most targeted player
- [ ] Dashboard displays current karma tiers for online players
- [ ] Dashboard displays current escalation meter value
- [ ] Dashboard displays active vote status (if a vote is in progress)
- [ ] Dashboard updates without needing to close/reopen the window
- [ ] `ImGuiDashboardData` object is shared correctly between mod system and dashboard renderer

---

## 20. Action Node Editor

Requires `"EnableNodeEditor": true` and `vsimgui` mod installed.

- [ ] On startup: log confirms Node Editor initialized (if vsimgui present)
- [ ] Node Editor window opens in-game
- [ ] Can drag and create effect nodes on the canvas
- [ ] Can connect nodes with edges to form action chains
- [ ] Saving from Node Editor sends a `ReloadActionsPacket` to the server
- [ ] Server receives `ReloadActionsPacket` and reloads `ActionDefinitions.json`
- [ ] Log confirms: `Actions reloaded by NodeEditor`
- [ ] If vsimgui absent: editor silently skipped, no crash

---

## 21. ActionDefinitions.json & ActionRegistry

Config path: `%appdata%/VintagestoryData/ModConfig/ActionDefinitions.json`

- [ ] File loads on server startup — log confirms action count
- [ ] Each action has a unique `ActionId`
- [ ] Each action's `Effects` array contains only valid `Type` values (see EffectExecutor handler list)
- [ ] Action with unknown effect type logs a warning, skips that effect, continues others
- [ ] Send `ReloadActionsPacket` (via Node Editor save or manual trigger) → new action definitions take effect without restart
- [ ] Duplicate `ActionId` in the file → second entry overwrites first (or logs a warning — document observed behavior)
- [ ] Action with empty `Effects` array → fires silently and does nothing

### Valid Effect Types (30+)

```
ModifyHealth, ModifyTemporalStability, ModifySaturation, ModifySpeed,
DamagePlayer, PlaySound, SpawnParticles, SendChatMessage, BroadcastMessage,
SpawnEntity, SpawnItemEntity, TeleportPlayer, SetWeather, SetTime,
ModifyForgeTemperature, ModifyHeldItemDurability, DropHeldItem, BreakHeldItem,
PlaceBlock, RemoveBlock, ExecuteRandomActions, ExecuteActionSequence,
ConditionalEffect, Delay, ModifyTemporalStabilityRadius, SpawnItemEntityRandom,
SpawnEntityRandom, SpawnEntityMultipleTypes, SpawnFallingBlock
```

- [ ] Confirm all of the above resolve to a registered handler in `EffectExecutor`

---

## 22. Network Channel & Packet Flow

Channel name: `chaoscast`

### Registered Packet Types

| Packet | Direction | Purpose |
|--------|-----------|---------|
| `StreamerBotEventPacket` | Client → Server | Relay action from HTTP listener or Twitch EventSub |
| `KarmaUpdatePacket` | Server → Client | Sync karma state to client HUD |
| `EscalationUpdatePacket` | Server → Client | Sync doom meter to client HUD |
| `BountyUpdatePacket` | Server → Client | Sync bounty count to client HUD |
| `ReloadActionsPacket` | Client → Server | Trigger server-side ActionDefinitions reload |

### Test Cases

- [ ] Trigger an action → `StreamerBotEventPacket` arrives on server, action executes
- [ ] Karma change → `KarmaUpdatePacket` sent to client, karma HUD updates
- [ ] Escalation change → `EscalationUpdatePacket` sent to client, doom meter HUD updates
- [ ] Bounty placed → `BountyUpdatePacket` sent to client, bounty HUD updates
- [ ] Node Editor save → `ReloadActionsPacket` sent, server reloads definitions
- [ ] All packet types registered in `StartPre` before client/server sides initialize

---

## 23. Persistence (World Save / Load)

The following systems save data to the world's savegame using unique keys:

| System | Save Key |
|--------|---------|
| Karma | `twitchvs_karma` |
| Escalation / Doom Meter | `twitchvs_escalation` |
| Bounties | `twitchvs_bounty` |
| Statistics | `twitchvs_statistics` |

### Test Procedure

1. Start a fresh world
2. Trigger several actions to build up karma, escalation, bounties, and stats
3. Note the current values
4. Stop the server cleanly
5. Restart the server
6. Verify each system restores to the noted values

- [ ] Karma values for all players restored correctly
- [ ] Escalation meter value and threshold restored correctly
- [ ] Bounty counts per player restored correctly
- [ ] Statistics counts (total actions, action counts, viewer counts) restored correctly
- [ ] `cataclysmFired` flag is correctly persisted (cataclysm does not re-fire on reload if meter is at 100%)

---

## 24. Edge Cases & Stress Tests

### Edge Cases

- [ ] **Empty server** — action fired with no players online → graceful failure, no crash
- [ ] **Target player disconnects mid-action** — effect that requires player reference handles `null` without crash
- [ ] **Malformed JSON** POST to HTTP listener → 400 response or silent drop, no server crash
- [ ] **Very long `ActionId`** (> 64 chars) in POST → truncated or rejected gracefully
- [ ] **`ExtraData` with malformed JSON** → logged as warning, action still executes with defaults
- [ ] **Spawn entity at world boundary** → no crash (entity may fail to spawn)
- [ ] **Forge action with no nearby forge** → graceful message, no crash
- [ ] **`BreakHeldItem` when player holds nothing** → no crash, no effect
- [ ] **Twitch EventSub WebSocket disconnects** → automatic reconnect with exponential backoff (2s → 4s → 8s... capped at 120s)

### Stress Tests

- [ ] Fire 20 actions in rapid succession → all process without deadlock or crash
- [ ] Simulate 50 Streamer.bot POSTs in 5 seconds → `ConcurrentQueue` handles without data loss
- [ ] Run both HTTP listener and Twitch EventSub simultaneously and fire from both — no duplicate side effects

---

## 25. Regression Checklist

Run this after any code change to confirm nothing is broken.

- [ ] Build passes with 0 errors
- [ ] Mod loads without `[ChaosCast] ERROR` log lines
- [ ] At least one action fires successfully end-to-end
- [ ] Karma HUD displays and updates
- [ ] Escalation HUD displays and updates
- [ ] Bounty HUD displays and updates
- [ ] Cooldowns are enforced
- [ ] Security gate blocks unauthorized senders (with `EnableSecurity: true`)
- [ ] World data persists through a restart
- [ ] `ReloadActionsPacket` correctly reloads `ActionDefinitions.json` on the server
- [ ] ImGui dashboard initializes (if vsimgui present) or gracefully skips (if absent)
- [ ] No `NullReferenceException` or `ObjectDisposedException` in logs after 10 minutes of normal play

---

*Last updated: 2025 | Branch: `upgrade-to-NET10` | Maintainer: ChaosCast Dev Team*
