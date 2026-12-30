# Changelog

All notable changes to Twitch Vs Integration are documented here.

---

## [0.0.3-alpha] — Unreleased

### Fixed
- Every action reported an object reference error when Karma was disabled before startup.
- Several default actions named items, blocks or creatures that do not exist in the game, so they did nothing or gave only part of their drops. Affected actions: `spawnwolf`, `spawnpig`, `spawnlocust`, `randomhorde`, `meteoriron`, `meteorshower`, `earthquake`, `randomore`, `slag`, `fooddrop`, `tooldrop` and `anvilblessing`. Updating the mod never overwrites an existing `ModConfig/ChaosCast/ActionDefinitions.json`, so change these codes in it by hand:

  | Action | Old code | New code |
  |--------|----------|----------|
  | `spawnwolf`, `randomhorde` | `game:wolf-male` | `game:wolf-eurasian-adult-male` |
  | `spawnwolf`, `randomhorde` | `game:wolf-female` | `game:wolf-eurasian-adult-female` |
  | `spawnlocust`, `randomhorde` | `game:locust-normal` | `game:locust-corrupt` |
  | `randomhorde` | `game:hyena-male` | `game:hyena-spotted-adult-male` |
  | `spawnpig` | `game:pig-wild-male` | `game:pig-eurasian-adult-male` |
  | `spawnpig` | `game:pig-wild-female` | `game:pig-eurasian-adult-female` |
  | `meteoriron`, `meteorshower` | `game:ore-meteoriciron` | `game:metalbit-meteoriciron` |
  | `randomore` | `game:ore-copper` | `game:ore-medium-nativecopper-andesite` |
  | `slag` | `game:metalscrap-iron` | `game:metalbit-iron` |
  | `slag` | `game:metalscrap-copper` | `game:metalbit-copper` |
  | `slag` | `game:metalscrap-tinbronze` | `game:metalbit-tinbronze` |
  | `fooddrop` | `game:bread-char` | `game:bread-spelt-perfect` |
  | `tooldrop` | `game:axe-copper` | `game:axe-felling-copper` |
  | `tooldrop` | `game:sword-copper` | `game:blade-falx-copper` |
  | `tooldrop` | `game:knife-copper` | `game:knife-generic-copper` |
  | `anvilblessing` | `game:axe-iron` | `game:axe-felling-iron` |
  | `anvilblessing` | `game:axe-steel` | `game:axe-felling-steel` |
  | `anvilblessing` | `game:sword-iron` | `game:blade-falx-iron` |
  | `anvilblessing` | `game:sword-steel` | `game:blade-falx-steel` |
  | `anvilblessing` | `game:knife-iron` | `game:knife-generic-iron` |
  | `earthquake` | `game:stone-granite` (as `blockCode`) | `game:rock-granite` |
  | `meteorshower` | `game:stone-andesite` (as `blockCode`) | `game:rock-andesite` |

- `feed`, and any action using `ModifySaturation`, did not restore satiety.
- `day`, `night`, `sunrise` and `sunset` skipped several days and left the time of day unchanged.
- `slow` made players faster, and `speed` was stronger than its setting. Karma walk speed effects did nothing, and the escalation Terror effect sped players up.
- `hammercurse`, and any action using `ModifyHeldItemDurability`, wrote the damage taken as the durability left. A nearly broken tool was repaired and a new one was nearly broken.
- `/cast reload` did not apply Karma, Escalation, Bounty or Combo settings, and enabling one that was off at startup made actions fail.
- `TwitchInputMode: "streamerbot"` did not turn Twitch EventSub off.
- Named action sounds never played. Every built-in sound name was rejected, and so were full sound paths.
- `astral`, `fire`, `crash` and `wolf` pointed at sounds that do not exist in the game, and `heal` had no sound.
- `rain`, `storm`, `clearsky` and the weather vote announced a change but left the weather alone. They now move the server's rain cycle to matching weather, and it changes on its own from there. `storm` also starts heavy thunder. These actions clear a fixed rain level set with `/weather setprecip`.
- `stoke`, `quench` and `perfectheat` never changed any heat. They now heat or cool the nearest firepit, or the item in the nearest forge.
- `drifterinvasion`, and any action using `ConditionalEffect`, skipped its nested effect.
- `votespawn` ran an unknown action when the vote ended, so nothing spawned.

### Changed
- `/cast reload` now re-reads `ActionDefinitions.json`.
- Spawn actions with an unknown entity code now say in the server log which code failed and where to correct it. Fixed-list spawns also tell the target player in chat.
- An unknown sound name now lists the valid names in the server log.

### Removed
- Unused helper code, including a custom sound folder and custom sound names that were never connected to the mod.

### Documentation
- Corrected the built-in action count to 50+. 41 are set in `ActionDefinitions.json` and 12 are built into the code.
- Removed leftover merge markers from `DOCS-CONFIGURATION.md` and corrected the security defaults it lists.
- Corrected the config file name and location, and what `/cast reload` applies.
- Added Streamer.bot-only and charity donation setup, how to change default actions, and troubleshooting for failed actions.
- Rewrote the sound guide to match what the mod does.

---

## [1.0.0] — 2025

### Added

#### Core Systems
- Client-to-server HTTP relay architecture (Streamer.bot → localhost → game server)
- Protobuf-net network packet serialization
- `StreamerBotConfig.json` with 70+ configurable fields
- Player targeting by name with random, partial match, and fallback support
- Security system — authorized player validation (case-insensitive)
- Hot-reload via `/cast reload`

#### Actions (43 built-in)
- **Temporal:** `voidrift`, `astralblessing`, `temporalstorm`, `temporalsanctuary`, `drifterinvasion`
- **Forge:** `stoke`, `quench`, `perfectheat`, `meteoriron`, `dropingot`, `slag`, `hammercurse`, `anvilblessing`, `toolbreak`
- **Spawns:** `spawndrifter`, `spawnlocust`, `spawnwolf`, `spawnchicken`, `spawnpig`, `randomhorde`, `bossraid`
- **Weather:** `rain`, `clearsky`, `storm`
- **Time:** `day`, `night`, `sunrise`, `sunset`
- **World:** `earthquake`, `meteorshower`
- **Player:** `heal`, `feed`, `poison`, `speed`, `slow`, `teleport`, `randomtp`
- **Items:** `give`, `randomore`, `fooddrop`, `tooldrop`, `trash`
- **Chains:** `chaos`, `blessing`
- **Voting:** `votespawn`, `voteweather`, `votefate`, `vote`
- **Karma:** `purify`, `humble`, `karmacheck`
- **Utility:** `ping`

#### Cooldown System
- 3-layer cooldowns: global (2s), per-action (5s), per-viewer (10s)
- Per-action cooldown overrides for high-impact actions
- Admin commands: `/cast cooldown reset`, `/cast cooldown status`

#### Karma System
- Per-player karma tracking (negative = dark, positive = light)
- 7-tier system: Void-Touched → Corrupted → Unsettled → Neutral → Blessed → Radiant → Ascended
- Persistent tier effects (particles, speed/slow modifiers, stability drain/restore, drifter spawns)
- Expensive channel point redeems (`purify`, `humble`) to shift karma
- Client-side HUD overlay with karma bar, tier name, and pulse animation
- Full persistence to `KarmaData.json`

#### Custom Action Builder
- JSON-defined composite actions with sequenced steps, delays, and conditions
- Condition evaluator: health, stability, time, karma, held item, chance
- Per-step target overrides, repeat counts, condition fail behaviors
- Config-load validation (recursion detection, delay/repeat clamping)
- Admin commands: `/cast custom [list|info|enable|disable|test]`

#### Statistics Tracking
- Action, viewer, and target tracking with persistence
- Admin commands: `/cast stats [actions|viewers|targets|reset]`

#### Voting System
- Timed multi-choice voting (spawn, weather, fate categories)
- Auto-resolution with tie-breaking

#### Infrastructure
- Centralized `SoundEffects` library (12 named sounds)
- Centralized `ParticleEffects` library (13 particle types)
- 4-layer error handling (HTTP → packet → dispatch → per-action)
- `SafeExecuteHandler` wrapping all 43 action handlers

#### Documentation
- `DOCS-ARCHITECTURE.md` — system design and component map
- `DOCS-CONFIGURATION.md` — all config fields reference
- `DOCS-SETUP-GUIDE.md` — DomDaddyDerg quickstart with Streamer.bot templates
- `DOCS-TESTING-GUIDE.md` — all 43 actions with PowerShell test commands
- `DOCS-CUSTOM-ACTIONS.md` — custom action JSON DSL reference
