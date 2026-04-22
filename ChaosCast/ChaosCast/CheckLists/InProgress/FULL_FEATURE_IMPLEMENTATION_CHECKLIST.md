# Full Feature Implementation Checklist

**Status:** In Progress
**Last Updated:** 2025
**Architecture:** Client-to-Server HTTP Relay via Streamer.bot + Native Twitch EventSub (Phase 31)

> **Legend:** `[x]` = Complete | `[ ]` = Pending | Phases 1-19 and 30 are complete. Phases 20-29, 31, and 32 are pending.

---

## Phase 1: Core Infrastructure — COMPLETE

1. - [x] Register network channel (`streamerbot_integration`)
2. - [x] Implement client-side HTTP listener (`http://localhost:8080/vs/`)
3. - [x] Implement server-side packet handler with main-thread delegation
4. - [x] Build basic event router with `switch` statement
5. - [x] Add Protobuf-net packet serialization
6. - [x] Implement test `ping` action

---

## Phase 2: Configuration & Security System — COMPLETE

1. - [x] Create `StreamerBotConfig.json` configuration file
2. - [x] Add `AuthorizedStreamerName` field (primary, name-based security gate)
3. - [x] Add `AuthorizedStreamerUID` field (legacy fallback only)
4. - [x] Add `EnableSecurity` toggle
5. - [x] Add `HttpListenerPort` and `HttpListenerPrefix` fields
6. - [x] Implement config loading in `StartClientSide`
7. - [x] Add case-insensitive player name validation in `OnServerReceivedPacket`
8. - [x] Log security violations
9. - [x] Generate default config file on missing config
10. - [x] Add `/cast reload` admin command
11. - [x] Add `/cast status` command
12. - [x] Add `EnableLogging` and `LogSecurityViolations` toggles
13. - [x] Create `PlayerResolver` system for name-based targeting (random, partial match, fallback)
14. - [x] Add `TriggeringViewer` and `Cost` fields to packet
15. - [x] Create `DOCS-SETUP-GUIDE.md`

---

## Phase 3: Void & Temporal Stability Mechanics — COMPLETE

### 3.1 Void Rift (Stability Drain)
1. - [x] Create `!voidrift` action handler
2. - [x] Resolve target player by name
3. - [x] Drain temporal stability via `EntityBehaviorTemporalStabilityAffected` (default: -0.3)
4. - [x] Play void rift sound (`game:sounds/effect/deepbell`)
5. - [x] Spawn void particle effects at player location

### 3.2 Astral Blessing (Stability Restore)
1. - [x] Create `!astralblessing` action handler
2. - [x] Restore temporal stability (default: +0.5)
3. - [x] Play astral chime sound
4. - [x] Spawn celestial particle effects

### 3.3 Advanced Temporal Effects
1. - [x] `!temporalstorm` — drain stability from all nearby players (radius: 20 blocks)
2. - [x] `!temporalsanctuary` — create temporary stability-safe zone (10-block radius, 60s) — **permanent hardcoded exception**
3. - [x] `!drifterinvasion` — spawn drifters around target (3 base, 5 if stability low) via `ConditionalEffect`

---

## Phase 4: Blacksmithing Chaos System — COMPLETE

### 4.1 Forge Temperature Manipulation
1. - [x] `!stoke` — increase nearest forge temperature (default: +200C)
2. - [x] `!quench` — decrease nearest forge temperature (default: -400C)
3. - [x] `!perfectheat` — set forge to optimal temperature via `ModifyForgeTemperature` with `mode="optimal"`

### 4.2 Material Drops & Anvil Chaos
1. - [x] `!meteoriron` — spawn meteoric iron ore chunks near player
2. - [x] `!dropingot` — drop random metal ingot near anvil or player
3. - [x] `!slag` — drop useless scrap items (3-5 items)
4. - [x] `!hammercurse` — reduce held tool durability (default: -50)
5. - [x] `!anvilblessing` — drop a random finished master-crafted tool
6. - [x] `!toolbreak` — chance to break equipped item (default: 40%)

---

## Phase 5: Entity & Mob Management — COMPLETE

### 5.1 Hostile Mob Spawning
1. - [x] `!spawndrifter` — spawn drifters around target (default: 2)
2. - [x] `!spawnlocust` — spawn locust swarm (default: 4, mixed normal/bronze)
3. - [x] `!spawnwolf` — spawn wolf pack (default: 3, mixed male/female)

### 5.2 Friendly/Neutral Spawns
1. - [x] `!spawnchicken` — spawn passive chickens (default: 5, mixed rooster/hen)
2. - [x] `!spawnpig` — spawn wild pigs near player (default: 3, mixed male/female)

### 5.3 Advanced Spawning
1. - [x] `!randomhorde` — spawn random mix of hostile mobs (6 mobs from hostile pool)
2. - [x] `!bossraid` — spawn boss-tier creature (1 nightmare drifter + 2 deep drifter escorts)

---

## Phase 6: Environmental & World Events — COMPLETE

### 6.1 Weather Control
1. - [x] `!rain` — heavy rain with strong wind
2. - [x] `!clearsky` — sunny with calm breeze
3. - [x] `!storm` — heavy thunderstorm with lightning

### 6.2 Time Manipulation
1. - [x] `!day` — set world time to noon
2. - [x] `!night` — set world time to midnight
3. - [x] `!sunrise` — set time to dawn (6:00)
4. - [x] `!sunset` — set time to dusk (18:00)

### 6.3 World Events
1. - [x] `!earthquake` — falling debris blocks + crash sound + dust particles
2. - [x] `!meteorshower` — falling meteors with fire trails + meteoric iron drops at impact

---

## Phase 7: Player Effects & Teleportation — COMPLETE

### 7.1 Teleportation
1. - [x] `!teleport` — teleport to coordinates from `extraData` with safety checks
2. - [x] `!randomtp` — teleport to random surface location within configurable radius

### 7.2 Status Effects
1. - [x] `!heal` — restore player health (default: +10 HP)
2. - [x] `!feed` — restore saturation (default: +600) and half-heal
3. - [x] `!poison` — apply poison damage (default: 4 damage)
4. - [x] `!speed` — apply speed boost (default: 1.5x for 30s), auto-remove via `RegisterCallback`
5. - [x] `!slow` — apply slowness debuff (default: 0.4x for 20s), auto-remove via `RegisterCallback`

---

## Phase 8: Item & Resource Management — COMPLETE

### 8.1 Item Giving
1. - [x] `!give` — spawn item by `AssetLocation` from `extraData` (count clamped 1-64)
2. - [x] `!randomore` — give random ore type (copper/tin/iron/gold/silver/meteoric iron)

### 8.2 Resource Drops
1. - [x] `!fooddrop` — drop random food items (default: 3)
2. - [x] `!tooldrop` — drop random copper/bronze/iron tool
3. - [x] `!trash` — drop useless/funny items (default: 5)

---

## Phase 9: Chat & Notification System — COMPLETE

1. - [x] Add colored chat messages via `EnumChatType.Notification` / `EnumChatType.CommandError`
2. - [x] Create `SoundEffects.cs` helper — 12 named sound aliases, `PlayAtPlayer`/`PlayAtBlock`/`Play` methods
3. - [x] Create `ParticleEffects.cs` helper — 13 predefined `ParticleType` enum values, `Spawn`/`SpawnAtPlayer`/`SpawnCustom` methods
4. - [x] Refactor all 40+ handler sound and particle calls to use centralized libraries

---

## Phase 10: Cooldown & Rate Limiting System — COMPLETE

1. - [x] Create `CooldownManager.cs` in `src/Helpers/`
2. - [x] Per-action cooldowns (default: 5s)
3. - [x] Per-viewer cooldowns (default: 10s)
4. - [x] Global cooldowns (default: 2s)
5. - [x] `ActionCooldownOverrides` dictionary for per-action custom durations
6. - [x] Cooldown check before dispatch in `ExecuteGameLogic` (skips `ping`)
7. - [x] Periodic cleanup of expired cooldown entries via server tick
8. - [x] Add `/cast cooldown reset [all|actionName]` and `/cast cooldown status` commands
9. - [x] Config: `EnableCooldowns`, `DefaultActionCooldown`, `DefaultViewerCooldown`, `GlobalCooldown`, `ActionCooldownOverrides`

---

## Phase 11: Streamer.bot Action Templates — COMPLETE

> See `DOCS-SETUP-GUIDE.md` for C# templates and `DOCS-TESTING-GUIDE.md` for all payloads.

1. - [x] Document JSON payload structure for all actions in `DOCS-TESTING-GUIDE.md`
2. - [x] Create working C# Execute Code templates (channel point redeem, chat command, random targeting)
3. - [x] Write setup guide for DomDaddyDerg with troubleshooting section (7 common issues)

---

## Phase 12: Advanced Features & Polish — COMPLETE

### 12.1 Viewer Voting System
1. - [x] Create voting framework with temporary vote dictionary
2. - [x] `!votespawn` (drifter vs wolf vs locust vs chicken)
3. - [x] `!voteweather` (rain vs storm vs clearsky vs night)
4. - [x] `!votefate` (heal vs poison vs speed vs slow)
5. - [x] `!vote` cast action with viewer field as voter ID

### 12.2 Chain Reactions
1. - [x] `!chaos` — triggers multiple random dark events from configurable pool with staggered delays
2. - [x] `!blessing` — triggers multiple random light events from configurable pool

### 12.3 Statistics Tracking
1. - [x] Create `StatisticsManager.cs`
2. - [x] Track total actions, most triggered action, most active viewer, most targeted player
3. - [x] Add `/cast stats [actions|viewers|targets|reset]` commands
4. - [x] Persist statistics to JSON file (periodic saves + on shutdown)

### 12.4 Custom Action Builder
1. - [x] Create data models: `CustomActionDefinition`, `CustomActionStep`
2. - [x] Create `ConditionEvaluator.cs` (health, stability, time, karma, held item, chance)
3. - [x] Create `CustomActionExecutor.cs` (sequenced steps with delays and conditions)
4. - [x] Wire into `ExecuteAction` default case (check `config.CustomActions` before "unknown action")
5. - [x] Add admin commands: `/cast custom [list|info|enable|disable|test]`
6. - [x] Add sample custom actions to config (cursedblessing, emergencykit, nightterror, luckyroll)
7. - [x] Create `docs/DOCS-CUSTOM-ACTIONS.md`

---

## Phase 13: Error Handling & Logging — COMPLETE

1. - [x] Wrap all action handlers in `SafeExecuteHandler()` (all 43 actions)
2. - [x] Log all errors with context (action, viewer, target, stack trace)
3. - [x] Return rich JSON error response to HTTP client: `{ action, viewer, target }`
4. - [x] Validate empty/missing/malformed JSON payloads (HTTP 400 with descriptive messages)
5. - [x] Validate empty `actionId` at server dispatch level (early return + warning log)
6. - [x] Add `EscapeJsonString()` utility to prevent JSON injection in error responses

---

## Phase 14: Testing & Documentation — COMPLETE

1. - [x] Create `DOCS-ARCHITECTURE.md` (relay system, threading model, component architecture)
2. - [x] Create `DOCS-TESTING-GUIDE.md` (all 43 actions, payloads, PowerShell test commands)
3. - [x] Create `DOCS-SETUP-GUIDE.md` (setup, Streamer.bot templates, troubleshooting)
4. - [x] Create `DOCS-CONFIGURATION.md` (all 70+ config fields)
5. - [x] Create `DOCS-CUSTOM-ACTIONS.md` (JSON DSL for custom actions)

---

## Phase 15: Deployment & Maintenance — COMPLETE

1. - [x] Create release build with `PackageRelease` MSBuild target (`chaoscast.zip`)
2. - [x] Create `DOCS-INSTALL-GUIDE.md` (server admin, client, building from source)
3. - [x] Update `modinfo.json` to version `1.0.0`
4. - [x] Create `CHANGELOG.md` with full 1.0.0 release notes
5. - [x] Set up GitHub releases via `release.yml` workflow (tag `v*.*.*` triggers auto release)
6. - [ ] Test release build on BisectHosting server — **manual step**
7. - [ ] Gather streamer feedback — **ongoing**

---

## Phase 16: Karma System — COMPLETE

### 16.1 Core System
1. - [x] Create `KarmaManager.cs` in `src/Helpers/`
2. - [x] Per-player karma tracking (Dictionary keyed by player name)
3. - [x] `KarmaTier` enum: VoidTouched, Corrupted, Unsettled, Neutral, Blessed, Radiant, Ascended
4. - [x] Karma weight lookup per action (configurable in config)

### 16.2 Multi-Tier Effects
1. - [x] Dark T1 (-5 "Unsettled"): void particles, minor stability drain
2. - [x] Dark T2 (-10 "Corrupted"): permanent slowness (0.85x), void sounds
3. - [x] Dark T3 (-15 "Void-Touched"): heavier slow (0.7x), periodic drifter spawn
4. - [x] Light T1 (+5 "Blessed"): astral particles, minor heal tick
5. - [x] Light T2 (+10 "Radiant"): speed boost (1.15x), stability restore
6. - [x] Light T3 (+15 "Ascended"): higher speed (1.3x), saturation restore

### 16.3 Redeem Actions
1. - [x] `!purify` — shift dark karma toward 0 (cost: 5000 points)
2. - [x] `!humble` — shift light karma toward 0 (cost: 5000 points)
3. - [x] `!karmacheck` — report current karma + tier of target player

### 16.4 Admin Commands
1. - [x] `/cast karma check <playerName>`
2. - [x] `/cast karma reset <playerName|all>`
3. - [x] `/cast karma set <playerName> <value>`

### 16.5 Client-Side Karma HUD
1. - [x] Create `KarmaHudRenderer.cs` — karma bar with tier threshold markers, color-coded
2. - [x] Sync karma via `KarmaUpdatePacket`, send state on player join
3. - [x] Configurable position, auto-hide at Neutral

### 16.6 Persistence & Config
1. - [x] Save/load karma data to `KarmaData.json`
2. - [x] Config: all thresholds, weights, costs in `StreamerBotConfig.json`
3. - [x] `EnableKarma` toggle

---

## Phase 17: Escalation Meter (Chat Tug-of-War) — COMPLETE

### 17.1 Core System
1. - [x] Create `EscalationManager.cs` in `src/Helpers/`
2. - [x] Global meter value (double, 0.0-100.0), clamped range
3. - [x] Dark actions add to meter, light actions subtract (configurable weights)
4. - [x] Persist meter to `EscalationData.json`, reset after Cataclysm fires

### 17.2 Threshold Effects
1. - [x] 25% "Unease" — periodic void ambient sounds (every 30s), subtle dark particles
2. - [x] 50% "Dread" — stability drain tick on all players (every 60s), forced storm weather
3. - [x] 75% "Terror" — passive slowness (0.9x) on all players, periodic drifter spawns (every 45s)
4. - [x] 100% "Cataclysm" — auto-trigger: boss raid + temporal storm + earthquake + chaos chain, then reset to 0
5. - [x] Announce threshold changes in chat, play escalating sounds, remove effects when meter drops below threshold

### 17.3 Client-Side HUD
1. - [x] Create `EscalationHudElement.cs` — text display with doom meter value and threshold name
2. - [x] Sync via `EscalationUpdatePacket`, color transitions: green -> yellow -> orange -> red

### 17.4 Config & Admin Commands
1. - [x] Config: `EnableEscalation`, `EscalationDarkWeights` (35 actions), `EscalationLightWeights` (25 actions), `EscalationThresholds`, `CataclysmActions`, `EscalationDecayRate`
2. - [x] `/cast escalation status|set <value>|reset`

---

## Phase 18: Bounty Board (Chat Targets Players) — COMPLETE

### 18.1 Core System
1. - [x] Create `BountyManager.cs` in `src/Helpers/`
2. - [x] Per-player bounty count (Dictionary keyed by player name)
3. - [x] At threshold: auto-fire punishment action(s) then reset bounty to 0
4. - [x] One bounty per viewer per target per cooldown window

### 18.2 Punishment System
1. - [x] Configurable punishment pool (default: `drifterinvasion`, `chaos`, `temporalstorm`, `bossraid`)
2. - [x] Escalating punishments: 1st trigger = 1 action, 2nd = 2 staggered, 3rd = 3 (capped at 3)
3. - [x] Chat announcements at bounty add, threshold-1 warning, trigger, and reset

### 18.3 Client-Side HUD & Config
1. - [x] Create `BountyHudElement.cs` — color-coded bounty count, auto-hide when inactive, synced via `BountyUpdatePacket`
2. - [x] Config: `EnableBounties`, `BountyThreshold`, `BountyPunishmentPool`, `BountyViewerCooldown`, `BountyDecay`, `EnableBountyHud`

### 18.4 Admin Commands
1. - [x] `/cast bounty list|check <player>|clear <player|all>|set <player> <count>`

---

## Phase 19: Combo System (Chat Coordination Rewards) — COMPLETE

### 19.1 Core System
1. - [x] Create `ComboTracker.cs` in `src/Helpers/`
2. - [x] Sliding window tracking (default: 10s) of recent actions by unique viewers
3. - [x] Dark combo: 3+ unique viewers trigger dark actions in window -> fire bonus dark effect
4. - [x] Light combo: 3+ unique viewers trigger light actions in window -> fire bonus light effect

### 19.2 Config & Admin Commands
1. - [x] Config: `EnableCombos`, `ComboWindowSeconds`, `ComboMinViewers`, `DarkComboEffects`, `LightComboEffects`, `ComboCooldownSeconds`, `ComboTarget`
2. - [x] `/cast combo status|reset`

---

## Phase 20: Wheel of Fate (Chat Roulette)

**Status:** Not Started

### 20.1 Core System
1. - [ ] Create `WheelOfFateManager.cs` in `src/Helpers/`
2. - [ ] Add `spin` action to `ActionDefinitions.json` with BroadcastMessage announcing the spin
3. - [ ] Weighted outcome pool in config (action ID + weight + display name + tier)
4. - [ ] Dramatic countdown in chat (3...2...1...) via staggered `RegisterCallback`
5. - [ ] Execute winning action against target player via `ExecuteAction()` after reveal

### 20.2 Outcome Categories
1. - [ ] "Jackpot" tier (low weight): massive reward — `randomore`, `heal`, `feed`, `speed`
2. - [ ] "Blessing" tier (medium weight): standard good — `heal`, `feed`, `tooldrop`, `clearsky`
3. - [ ] "Nothing" tier (medium weight): comedic dud — `trash`, `spawnchicken`, `slag`
4. - [ ] "Curse" tier (medium weight): standard bad — `poison`, `slow`, `spawndrifter`, `storm`
5. - [ ] "Catastrophe" tier (low weight): worst case — `bossraid`, `chaos`, `temporalstorm`, `earthquake`

### 20.3 Chat Announcements
1. - [ ] Spin start: `"[Viewer] spins the Wheel of Fate! Spinning... 3..."`
2. - [ ] Countdown staggered: `"...2..."` -> `"...1..."` via `RegisterCallback`
3. - [ ] Result reveal with tier name: `"RESULT: CATASTROPHE -- Boss Raid incoming!"`

### 20.4 Config & Admin Commands
1. - [ ] Config: `EnableWheelOfFate`, `WheelSpinDelayMs` (default: 2000), `WheelOutcomes` list, `WheelCooldown` (default: 30s)
2. - [ ] Admin: `/cast wheel spin|status`

---

## Phase 21: Player Contracts (Chat Assigns Missions)

**Status:** Not Started

### 21.1 Core System
1. - [ ] Create `ContractManager.cs` in `src/Helpers/`
2. - [ ] Add `contract` action to `ActionDefinitions.json` with BroadcastMessage announcing contract start
3. - [ ] Contract types: `survive` (don't die for Xs), `kill` (kill N mobs), `stand` (stay within N blocks), `random`
4. - [ ] Timer-based tracking via `RegisterCallback`, contract expires after duration
5. - [ ] On success/failure: auto-fire reward or punishment action via `ExecuteAction()`
6. - [ ] One active contract per player (new contract replaces active one)

### 21.2 Tracking Hooks
1. - [ ] Hook player death event for `survive` tracking
2. - [ ] Hook entity death events for `kill` tracking
3. - [ ] Register server tick for position tracking (`stand`) and timer expiry

### 21.3 Config & Admin Commands
1. - [ ] Config: `EnableContracts`, `ContractDefaultDuration` (60s), `ContractKillCount` (3), `ContractStandRadius` (5 blocks), `ContractRewardPool`, `ContractPunishmentPool`, `ContractCooldown` (45s)
2. - [ ] Admin: `/cast contract list|cancel <player>|force <player> <type>`

---

## Phase 22: Viewer Alliances (Faction Wars)

**Status:** Not Started

### 22.1 Core System
1. - [ ] Create `AllianceManager.cs` in `src/Helpers/`
2. - [ ] Two factions: `Void` (dark) and `Astral` (light)
3. - [ ] First action determines viewer faction (locked for session)
4. - [ ] Per-faction score counter (incremented per aligned action)
5. - [ ] Periodic scoreboard broadcast (configurable interval, default: 300s)
6. - [ ] Score milestone announcements (every 25 points)

### 22.2 Finale System
1. - [ ] Triggered by `/cast alliance finale`
2. - [ ] Void wins: `temporalstorm` + `night` + random dark action on all players
3. - [ ] Astral wins: `temporalsanctuary` + `day` + random light action on all players
4. - [ ] Tie: both effects fire (total chaos)

### 22.3 Config & Admin Commands
1. - [ ] Config: `EnableAlliances`, `AllianceScoreboardInterval`, `AllianceMilestoneInterval`, `VoidFinaleActions`, `AstralFinaleActions`
2. - [ ] Admin: `/cast alliance status|score|finale|reset`

---

## Phase 23: Timed Events / Danger Waves (Auto-Escalation)

**Status:** Not Started

### 23.1 Core System
1. - [ ] Create `TimedEventManager.cs` in `src/Helpers/`
2. - [ ] Countdown timer via server tick, fires random event from intensity-appropriate pool at expiry
3. - [ ] Stream duration tracked since mod started (or last admin reset)
4. - [ ] Dark actions shave time off timer (default: -10s per dark action)

### 23.2 Intensity Tiers
1. - [ ] Tier 1 (0-30 min "Calm"): mild events — `rain`, `spawnchicken`, `fooddrop`, `clearsky`, `sunrise`
2. - [ ] Tier 2 (30-60 min "Rising"): moderate events — `spawnwolf`, `storm`, `slow`, `randomore`, `earthquake`
3. - [ ] Tier 3 (60-90 min "Dangerous"): harsh events — `randomhorde`, `temporalstorm`, `poison`, `meteorshower`
4. - [ ] Tier 4 (90+ min "Apocalypse"): brutal events — `bossraid`, `chaos`, `drifterinvasion`, `toolbreak`

### 23.3 Config & Admin Commands
1. - [ ] Config: `EnableTimedEvents`, `TimedEventIntervalSeconds` (900), `TimedEventWarningSeconds` (60), `TimedEventTarget`, `TimedEventTierDurations`, tier action pools, `TimedEventDarkAcceleration` (10s)
2. - [ ] Admin: `/cast events status|skip|pause|reset|tier <1-4>`

---

## Phase 24: Rustbound Magic Integration (Soft Dependency)

**Status:** Not Started
**Soft Dep:** `sapi.ModLoader.IsModEnabled("rustboundmagic")`

### 24.1 Detection & Bridge
1. - [ ] Create `RustboundMagicBridge.cs` in `src/Helpers/`
2. - [ ] Check and cache `IsRBMLoaded` flag in `StartServerSide`, log detection status
3. - [ ] Cache reflected `Type` references on startup to avoid per-action reflection overhead
4. - [ ] Graceful fallback for all RBM actions if mod not loaded

### 24.2 New Effect Types
1. - [ ] Create `ApplyRBMDebuff` effect type in `EffectExecutor.cs` (params: `debuffType`, `duration`, `intensity`)
2. - [ ] Create `ModifyRBMMana` effect type (params: `mode`: drain/fill, `amount`)
3. - [ ] Create `SpawnRBMEntity` effect type (params: `entityType`, `element`, `count`, `radius`)

### 24.3 Debuff Actions (via JSON + new effect types)
1. - [ ] `confusion` — reversed controls for 15s (Karma: -3)
2. - [ ] `silence` — no magic for 20s (Karma: -2)
3. - [ ] `paralysis` — frozen in place for 8s (Karma: -3)
4. - [ ] `blind` — can't see for 12s (Karma: -2)
5. - [ ] `frozen` — body temperature plummets for 15s (Karma: -2)
6. - [ ] `manaburn` — drains mana per second for 20s (Karma: -2)
7. - [ ] `wither` — reduces max HP by 50% for 25s (Karma: -3)
8. - [ ] `weighted` — no jump, 50% speed reduction for 15s (Karma: -1)
9. - [ ] `fatigue` — no sprinting or jumping for 20s (Karma: -1)
10. - [ ] `disarm` — drops main hand item instantly (Karma: -2)
11. - [ ] `stasis` — strips all active buffs, prevents new buffs for 15s (Karma: -3)
12. - [ ] `overgrowth` — speed degrades with movement for 20s (Karma: -1)

### 24.4 Mana & Magic Item Actions
1. - [ ] `manadrain` — set player mana to 0 (Karma: -3)
2. - [ ] `manafull` — restore player mana to max (Karma: +2)
3. - [ ] `spellscroll` — drop random RBM spell scroll near player (Karma: +1)
4. - [ ] `rustydust` — drop 3-5 rusty dust items (Karma: +1)
5. - [ ] `dropwand` — drop random RBM wand near player (Karma: +2)
6. - [ ] `dropcrystal` — drop random elemental crystal (8 element types) (Karma: +1)

### 24.5 Hostile Magic Entity Spawning
1. - [ ] `spawndrone` — spawn elemental drone (Karma: -2)
2. - [ ] `spawnsentry` — spawn elemental ranged sentry (Karma: -3)
3. - [ ] `spawnravager` — spawn exploding ravager (Karma: -4, cooldown: 60s, high cost)

### 24.6 Barrier & Ultimate Dark Action
1. - [ ] `magicbarrier` — apply barrier buff absorbing 15 HP (Karma: +2)
2. - [ ] `devouringvoid` — place Devouring Void block near player for 30s (Karma: -5, cooldown: 120s, min 5-block distance)

### 24.7 Config, Admin & Wiring
1. - [ ] Config: `EnableRustboundMagic`, `RBMDebuffDurations`, `RBMDefaultDebuffDuration` (15s), `RBMBarrierHP` (15), `RBMDevouringVoidDuration` (30s), `RBMDevouringVoidMinDistance` (5), item drop counts, entity spawn counts
2. - [ ] Admin: `/cast rbm status|test <action>`
3. - [ ] Register RBM karma weights, cooldown overrides, and add RBM actions to escalation/combo/alliance/wheel pools when detected
4. - [ ] Create `docs/DOCS-RUSTBOUND-MAGIC.md`

---

## Phase 25: Hydrate Or Diedrate Integration (Soft Dependency)

**Status:** Not Started
**Soft Dep:** `sapi.ModLoader.IsModEnabled("hydrateordiedrate")`

### 25.1 Detection & New Effect Types
1. - [ ] Check and cache `IsHODLoaded` in `StartServerSide`
2. - [ ] Create `ModifyThirst` effect type in `EffectExecutor.cs` (discover WatchedAttribute keys via reflection)

### 25.2 Actions (via JSON)
1. - [ ] `dehydrate` — set player thirst to 0 (Karma: -3)
2. - [ ] `hydrate` — restore player thirst to max (Karma: +2)
3. - [ ] `thirstdrain` — slow thirst drain over 20s via `RegisterCallback` chain (Karma: -2)
4. - [ ] `oasis` — restore thirst + slow regen tick for 30s (Karma: +3)

### 25.3 Config & Wiring
1. - [ ] Config: `EnableHydrateOrDiedrate`, `HODDehydrateAmount`, `HODThirstDrainRate`, `HODThirstDrainDuration` (20s), `HODOasisRegenDuration` (30s)
2. - [ ] Add HOD actions to dark/light pools and Wheel of Fate when detected
3. - [ ] Admin: `/cast hod status`

---

## Phase 26: Alchemy Integration (Soft Dependency)

**Status:** Not Started
**Soft Dep:** `sapi.ModLoader.IsModEnabled("alchemy")`

### 26.1 Detection & New Effect Types
1. - [ ] Check and cache `IsAlchemyLoaded` in `StartServerSide`
2. - [ ] Create `ApplyAlchemyPotion`, `RemoveAlchemyPotions`, `SpawnAlchemyItem` effect types in `EffectExecutor.cs`
3. - [ ] Build available potion list from Alchemy's item registry at startup

### 26.2 Actions (via JSON)
1. - [ ] `randpotion` — apply random potion (could be good or bad) (Karma: varies)
2. - [ ] `goodpotion` — apply random beneficial potion (Karma: +2)
3. - [ ] `badpotion` — apply random harmful potion (Karma: -2)
4. - [ ] `cleanse` — remove all active potion effects (Karma: +1)
5. - [ ] `droppotions` — drop 2-4 random potion items near player (Karma: +1)

### 26.3 Config & Wiring
1. - [ ] Config: `EnableAlchemy`, `AlchemyGoodPotionPool`, `AlchemyBadPotionPool`, `AlchemyPotionDropCount` ([2,4])
2. - [ ] Add Alchemy actions to dark/light pools and Wheel of Fate when detected
3. - [ ] Admin: `/cast alchemy status`

---

## Phase 27: Enchantment & Economy Integration (Soft Dependencies)

**Status:** Not Started
**Soft Deps:** `krpgenchantment`, `vinconomy`, `coinage`

### 27.1 Detection & New Effect Types
1. - [ ] Check and cache `IsKRPGLoaded`, `IsVinconomyLoaded`, `IsCoinageLoaded` in `StartServerSide`
2. - [ ] Create `ModifyItemEnchantment`, `ModifyPlayerCurrency`, `SpawnCoinageItem` effect types in `EffectExecutor.cs`

### 27.2 Enchantment Actions (via JSON, gated on `IsKRPGLoaded`)
1. - [ ] `enchant` — apply random beneficial enchantment to held item (Karma: +3, fails gracefully if nothing held)
2. - [ ] `curse` — apply random negative enchantment to held item (Karma: -3)
3. - [ ] `disenchant` — remove all enchantments from held item (Karma: -2)

### 27.3 Economy Actions (via JSON, gated on `IsVinconomyLoaded`)
1. - [ ] `givemoney` — add configurable currency to player balance (Karma: +1)
2. - [ ] `stealmoney` — remove configurable currency (floor at 0) (Karma: -2)
3. - [ ] `jackpot` — give large currency amount (Karma: +3, cooldown: 60s)

### 27.4 Coinage Actions (via JSON, gated on `IsCoinageLoaded`)
1. - [ ] `dropcoins` — drop 3-8 physical coin items near player (Karma: +1)

### 27.5 Config & Admin Commands
1. - [ ] Config: `EnableKRPGEnchantment`, `EnableVinconomy`, `EnableCoinage`, currency amounts, coin drop counts
2. - [ ] Admin: `/cast economy status`
3. - [ ] Add dark/light economy actions to respective pools; add enchant to Wheel of Fate

---

## Phase 28: Modded Item Pool Expansion (Config-Only)

**Status:** Partially Complete — No new code needed, only config item pool additions.

### 28.1 Weapon Pool Expansion (`!tooldrop`, `!anvilblessing`)
1. - [x] Combat Overhaul Armory: `armory:halberd-*`, `armory:pike-*`, `armory:towershield-*`, `armory:buckler-*`
2. - [x] Medieval Expansion: `medievalexpansion:mace-*`, `medievalexpansion:warhammer-*`
3. - [x] Maltie Firearms: `maltiezfirearms:musket-*`, `maltiezfirearms:pistol-*`, `maltiezfirearms:blunderbuss-*`
4. - [x] Maltie Crossbows: `maltiezcrossbows:crossbow-*`
5. - [x] CAN Jewelry: `canjewelry:ring-*`, `canjewelry:necklace-*`, `canjewelry:bracelet-*`
6. - [ ] Extra Firearms (`mannyextrafirearms`) — needs asset path verification
7. - [ ] More Arrows (`morearrows`) — needs asset path verification
8. - [ ] Toolsmith (`toolsmith`) — needs asset path verification
9. - [ ] Blacksmith Enhancements (`blacksmithenhancements`) — needs asset path verification

### 28.2 Food Pool Expansion (`!fooddrop`)
1. - [x] Expanded Foods: pies, soups, complex meals
2. - [x] Grapes and Wine: `apegrapes:wine-*`, `apegrapes:grapejuice`
3. - [x] Tankards & Goblets: `tankardsandgoblets:tankard-*`, `tankardsandgoblets:goblet-*`
4. - [x] Bottoms Up: `bottomsup:bottle-wine`
5. - [ ] A Culinary Artillery (`aculinaryartillery`) — needs asset path verification

### 28.3 Trash Pool Expansion (`!trash`, `!slag`)
1. - [x] PipeLeaf: `pipeleaf:pipe-clay`, `pipeleaf:tobacco-dried`
2. - [x] Scaffolding: `scaffolding:scaffolding-oak`
3. - [x] Lavoisier: `lavoisier:reagent-saltite`
4. - [x] Coinage copper coins: `coinage:coin-copper` (insulting "tips")

### 28.4 Primitive Survival Pool
1. - [ ] Traps, fishing, crude weapons (`primitivesurvival:snare-*`, `primitivesurvival:fishingrod-*`, etc.) — needs asset path verification

### 28.5 Validation & Config
1. - [x] Config: `ModdedToolDropItems`, `ModdedFoodDropItems`, `ModdedTrashItems`, `ModdedBlessingItems`, `EnableModdedItemPools`
2. - [x] Auto-populate defaults based on detected mods in `StartServerSide`
3. - [x] On startup: validate all modded item `AssetLocation` entries, log warnings for uninstalled mods, remove invalid items from runtime pools
4. - [ ] Admin: `/cast pools status` — show pool sizes and which mods contributed items
5. - [ ] Create `docs/DOCS-MODDED-ITEM-POOLS.md`

---

## Phase 29: Modded Entity & Novelty Integration (Soft Dependencies)

**Status:** Not Started
**Soft Deps:** `wolftaming`, `petai`, `draconis`, `animalcages`, `thievery`, `tabletopgames`, `woodenfortifications`

### 29.1 Detection
1. - [ ] Check and cache all seven mod flags in `StartServerSide`, log detection status for each

### 29.2 Wolf Taming + Pet AI Actions
1. - [ ] `spawntamedwolf` — spawn wolf and set taming attributes via PetAI reflection (Karma: +3, fallback to untamed on reflection failure)
2. - [ ] `wolfpack` — spawn 3-5 hostile wolves (Karma: -3)

### 29.3 Draconis Actions
1. - [ ] `dragonegg` — drop random dragon egg item near player (Karma: +5, cooldown: 300s, high cost)

### 29.4 Animal Cages Actions
1. - [ ] `mysterybox` — drop random filled animal cage (chicken/pig/wolf/bear by weight) (Karma: 0)

### 29.5 Thievery Actions
1. - [ ] `droplockpick` — drop 3 Thievery lockpick items (Karma: +1)

### 29.6 Tabletop Games Actions
1. - [ ] `dropchessboard` — drop a chess/checkers board item (Karma: 0, pure comedy)

### 29.7 Wooden Fortifications Actions
1. - [ ] `dropspikes` — drop 3-5 spike/palisade items near player (Karma: +1)

### 29.8 Config & Admin Commands
1. - [ ] Config: `EnableWolfTaming`, `EnableDraconis`, `EnableAnimalCages`, `EnableThievery`, `EnableTabletopGames`, `EnableWoodenFortifications`, `DragonEggCooldown` (300s), `MysteryBoxWeights`
2. - [ ] Admin: `/cast mods status` — show all detected mod integrations across Phases 24-29
3. - [ ] Add modded entity/item actions to appropriate dark/light pools and Wheel of Fate
4. - [ ] Create `docs/DOCS-MOD-INTEGRATIONS.md` — master reference for all mod integrations (Phases 24-29)

---

## Phase 30: Data-Driven Action Framework (Foundation Refactor) — COMPLETE (95.3% Migration)

> **Result:** 41/43 core gameplay actions migrated to JSON. 29 effect types implemented. 2 permanent hardcoded exceptions: `temporalsanctuary` (persistent zone state) and `ping` (test action).
> **See:** `Complete/PHASE_30_REMAINING_ACTIONS_CHECKLIST.md` for full migration analysis.
> **See:** `Complete/PHASE_30_5_OPTION_B_CLEANUP_SUMMARY.md` for switch cleanup.

### 30.1 Foundation (Core System)
1. - [x] Create `src/Config/ActionDefinition.cs` and `EffectDefinition.cs` data models
2. - [x] Create `src/Helpers/EffectExecutor.cs` — executes effects from definitions
3. - [x] Create `src/Helpers/ActionRegistry.cs` — loads and caches JSON definitions
4. - [x] Create `ActionDefinitions.json` in project root (copied to output on build)
5. - [x] Config: `EnableDataDrivenActions` (default: `true`), `ActionDefinitionsPath`, `ValidateActionsOnStartup`, `AllowCustomActionFiles`

### 30.2 Effect Types Implemented (29 Total)
**Core (10):** `ModifyHealth`, `ModifyTemporalStability`, `ModifySaturation`, `ModifySpeed`, `DamagePlayer`, `PlaySound`, `SpawnParticles`, `SendChatMessage`, `BroadcastMessage`, `SpawnEntity`

**Advanced (14):** `SpawnItemEntity`, `TeleportPlayer`, `SetWeather`, `SetTime`, `ModifyForgeTemperature`, `ModifyHeldItemDurability`, `DropHeldItem`, `BreakHeldItem`, `PlaceBlock`, `RemoveBlock`, `ModifyTemporalStabilityRadius`, `SpawnItemEntityRandom`, `SpawnEntityRandom`, `SpawnEntityMultipleTypes`, `SpawnFallingBlock`

**Complex (5):** `ConditionalEffect`, `ExecuteRandomActions` (placeholder), `ExecuteActionSequence` (placeholder), `Delay` (placeholder), `SpawnFallingBlock`

1. - [x] All 29 effect types implemented in `EffectExecutor.cs`
2. - [x] `extraData` parameter injection for dynamic runtime values (teleport coordinates, give item/count)
3. - [x] `ConditionalEffect` fully functional with nested effect support

### 30.3 Migration Results
1. - [x] 41 actions migrated to `ActionDefinitions.json` (Temporal/5, Forge/9, Spawning/6, Weather/7, Environment/2, Teleport/2, Items/5, Status/5)
2. - [x] Hot-reload working: edit JSON -> `/cast reload` -> changes apply immediately
3. - [x] `EnableDataDrivenActions` set to `true` by default in production config

### 30.4 Pending Tasks (Low Priority)
1. - [ ] Full integration test all 41 migrated actions via PowerShell
2. - [ ] Add `/cast actions list` admin command
3. - [ ] Add `/cast actions info <actionId>` admin command
4. - [ ] Add `/cast actions validate` admin command
5. - [ ] Mark old switch statement with `[Obsolete]` attribute + deprecation comment
6. - [ ] Update `DOCS-CONFIGURATION.md` with `EnableDataDrivenActions` flag
7. - [ ] Update `DOCS-TESTING-GUIDE.md` with JSON action testing workflow
8. - [ ] Add troubleshooting section to docs for common JSON errors

---

## Phase 31: Native Twitch EventSub Integration (Dual-Input Mode)

**Status:** Weeks 1-5 complete; Week 6 (integration testing) pending
**Detailed Checklist:** [TWITCH_EVENTSUB_INTEGRATION_CHECKLIST.md](TWITCH_EVENTSUB_INTEGRATION_CHECKLIST.md)

**Concept:** Allow the mod to receive Twitch events directly (no Streamer.bot required) while keeping full Streamer.bot support as an alternative input pipeline. Both pipelines produce the same `StreamerBotEventPacket` and feed into the same `pendingPackets` queue — the server side needs zero changes.

**Input Modes (config-driven):**
- `"streamerbot"` — HttpListener only (current default, fully backwards compatible)
- `"twitch"` — EventSub WebSocket only (no Streamer.bot needed)
- `"both"` — both inputs run simultaneously

### Summary Checklist
1. - [x] `TwitchEventSubConfig` section in `StreamerBotConfig.cs`
2. - [x] `TwitchEventSubClient.cs` — WebSocket client with auto-reconnect (zero NuGet deps, uses `System.Net.WebSockets`)
3. - [x] `TwitchApiHelper.cs` — subscribe to EventSub events via Twitch Helix API
4. - [x] `TwitchEventMapper.cs` — translate redeems/commands to `StreamerBotEventPacket` via config mappings
5. - [x] Wire into `StartClientSide` based on `TwitchInputMode`
6. - [x] Admin commands: `/cast twitch status|reconnect|mappings`
7. - [x] Default redeem and command mappings in config
8. - [x] Create `docs/DOCS-TWITCH-EVENTSUB-SETUP.md`
9. - [ ] Integration test: EventSub-only mode, Streamer.bot-only mode, dual mode
10. - [ ] Integration test: channel point redeem -> action execution
11. - [ ] Integration test: chat command -> action execution with target player
12. - [ ] Integration test: auto-reconnect on disconnect
13. - [ ] Integration test: token expiry handling and graceful error logging

---

## Phase 32: ImGui Library Enhancements (Dashboard, Graphs, Toasts, Config GUI, Node Editor)

**Status:** Not Started
**Detailed Checklists:**
- [IMGUI_DASHBOARD_ENHANCEMENT_CHECKLIST.md](IMGUI_DASHBOARD_ENHANCEMENT_CHECKLIST.md) — ImPlot graphs, Toastlib notifications, ConfigLib integration, action feed wiring
- [IMNODES_ACTION_EDITOR_CHECKLIST.md](IMNODES_ACTION_EDITOR_CHECKLIST.md) — ImNodes.NET visual action editor

**Libraries (all soft dependencies, `Private=False` in `.csproj`):**
- **ImPlot.NET** — Real-time graphs for karma history, doom meter, actions-per-minute
- **ImNodes.NET** — Visual node editor for building action chains and effect pipelines
- **Toastlib** — In-game toast notifications for dramatic moments (combos, karma transitions, bounties)
- **ConfigLib / AutoConfigLib** — In-game settings GUI (edit `StreamerBotConfig` without hand-editing JSON)

### Summary Checklist
1. - [ ] Time-series `RollingBuffer` history arrays in `ImGuiDashboardData` (karma, escalation, APM)
2. - [ ] Wire `PushAction()` into action dispatch pipeline via new `ActionFeedPacket` (protobuf)
3. - [ ] ImPlot graphs in dashboard tabs (karma line plot, escalation threshold chart, APM sparkline)
4. - [ ] Toastlib integration: toast notifications for karma tier transitions, escalation thresholds, bounty warnings, combos
5. - [ ] Wire toast helper into client-side packet handlers
6. - [ ] Config additions: `EnableImPlotGraphs`, `EnableToastNotifications`, `HistorySampleCount`, per-toast toggles
7. - [ ] ConfigLib/AutoConfigLib: register `StreamerBotConfig` for in-game config GUI
8. - [ ] ImNodes visual action editor — see `IMNODES_ACTION_EDITOR_CHECKLIST.md`
9. - [ ] Build verification: soft-dep graceful degradation for all libraries

---

## Optional Future Features

1. - [ ] Multi-streamer support (multiple authorized UIDs)
2. - [ ] Mobile app for remote triggering
3. - [ ] Discord bot integration
4. - [ ] Action marketplace (share custom actions with community)

---

## Notes & Reminders

- Always use `sapi.Event.EnqueueMainThreadTask()` for all game logic from network threads
- Validate all inputs from Streamer.bot — never trust external data
- Test on local server before deploying to BisectHosting
- Keep backups of world saves before testing destructive actions
- Monitor server performance — actions should not cause lag
- `AuthorizedStreamerName` is a **security gate only**, never an action target
