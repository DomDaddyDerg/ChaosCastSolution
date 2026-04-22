# Changelog

All notable changes to Twitch Vs Integration are documented here.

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
