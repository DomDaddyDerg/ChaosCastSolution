# DOCS-ARCHITECTURE — System Architecture Reference

**Last Updated:** 2025

---

## Overview

This mod integrates a local Streamer.bot instance with a remote Vintage Story multiplayer server (BisectHosting) without opening custom firewall ports. It uses a **client-to-server relay** architecture where the streamer's game client bridges HTTP requests from Streamer.bot to the server over Vintage Story's built-in network channel.

---

## Network Flow

```
Streamer.bot (local)                    Vintage Story Client (local)                  Vintage Story Server (remote)
┌─────────────────┐                     ┌────────────────────────┐                    ┌─────────────────────────┐
│  C# Sub-Action  │──HTTP POST──────────│  HttpListener          │                    │                         │
│  localhost:8081  │  JSON payload       │  (background thread)   │                    │                         │
└─────────────────┘                     │                        │                    │                         │
                                        │  Parse JSON → packet   │                    │                         │
                                        │  IClientNetworkChannel │──protobuf packet──▶│  IServerNetworkChannel  │
                                        │  .SendPacket()         │  (VS built-in)     │  OnServerReceivedPacket │
                                        └────────────────────────┘                    │                         │
                                                                                      │  Security check         │
                                                                                      │  EnqueueMainThreadTask  │
                                                                                      │  ExecuteGameLogic()     │
                                                                                      │    → cooldown check     │
                                                                                      │    → ExecuteAction()    │
                                                                                      │    → cooldown apply     │
                                                                                      │    → statistics record  │
                                                                                      │    → karma update       │
                                                                                      └─────────────────────────┘
```

### Why This Design?

- **No custom ports needed.** BisectHosting only opens the VS game port. The mod piggybacks on the existing game connection.
- **Streamer.bot runs locally.** It sends HTTP to `localhost` — no internet exposure.
- **Server does all game logic.** The client is just a relay. This works for multiplayer because all game state lives on the server.

---

## Threading Model

Vintage Story's `ICoreServerAPI` and `ICoreClientAPI` are **strictly single-threaded**. Network listeners run on background threads. The mod bridges this gap with `EnqueueMainThreadTask`.

### Thread Boundaries

| Thread | What Runs Here |
|--------|---------------|
| **Background (client)** | `HttpListener` loop — receives Streamer.bot JSON, parses, creates packet |
| **Client main thread** | `IClientNetworkChannel.SendPacket()` — sends protobuf to server |
| **Server network thread** | `OnServerReceivedPacket()` — receives packet, does security check |
| **Server main thread** | `ExecuteGameLogic()` — all game world interaction (spawns, effects, blocks) |

### Critical Rule

```csharp
// WRONG — crashes or corrupts game state
OnServerReceivedPacket(packet) {
    sapi.World.SpawnEntity(...);  // ❌ called from network thread
}

// RIGHT — delegates to main thread
OnServerReceivedPacket(packet) {
    sapi.Event.EnqueueMainThreadTask(() => {
        sapi.World.SpawnEntity(...);  // ✅ called from main thread
    }, "streamerBotAction");
}
```

---

## Component Architecture

### Core Components

| Component | File | Role |
|-----------|------|------|
| `ChaosCastModSystem` | `src/ModSystems/` | Main entry point — client HTTP listener, server packet handler, command router |
| `StreamerBotEventPacket` | `src/Network/` | Protobuf packet — carries action, target, viewer, cost, extraData |
| `KarmaUpdatePacket` | `src/Network/` | Protobuf packet — server→client karma HUD sync |
| `StreamerBotConfig` | `src/Config/` | All configuration fields with defaults |

### Helper Systems

| Component | File | Role |
|-----------|------|------|
| `PlayerResolver` | `src/Helpers/` | Resolves target player by name, supports random/partial/fallback |
| `CooldownManager` | `src/Helpers/` | 3-layer cooldown (global → action → viewer) |
| `StatisticsManager` | `src/Helpers/` | Tracks action/viewer/target counts, persists to JSON |
| `KarmaManager` | `src/Helpers/` | Per-player karma tracking, tier effects, persistence |
| `VotingManager` | `src/Helpers/` | Timed multi-choice voting with auto-resolution |
| `ChainReactionHelper` | `src/Helpers/` | Staggered multi-action execution (chaos/blessing) |
| `CustomActionExecutor` | `src/Helpers/` | JSON-defined composite actions with conditions/delays |
| `CustomActionValidator` | `src/Helpers/` | Validates custom action definitions on config load |
| `ConditionEvaluator` | `src/Helpers/` | Parses condition expressions (health, stability, karma, etc.) |

### Effect Libraries

| Component | File | Role |
|-----------|------|------|
| `SoundEffects` | `src/Helpers/` | Centralized sound playback — 13 named sounds, or any full sound path |
| `ParticleEffects` | `src/Helpers/` | Centralized particles — 13 `ParticleType` values |
| `PlayerEffectsHelper` | `src/Helpers/` | Healing and feeding |
| `TemporalStabilityHelper` | `src/Helpers/` | Stability drain/restore, void particles |
| `ForgeHelper` | `src/Helpers/` | Filters out modded pool items whose mod is not installed |
| `EntitySpawnHelper` | `src/Helpers/` | Entity spawning with position validation |

### Client-Side

| Component | File | Role |
|-----------|------|------|
| `KarmaHudRenderer` | `src/Gui/` | In-game karma bar overlay with tier colors and pulse animation |

### Config Models

| Component | File | Role |
|-----------|------|------|
| `CustomActionDefinition` | `src/Config/` | Data model for JSON-defined custom actions |
| `CustomActionStep` | `src/Config/` | Data model for individual steps in a custom action |

---

## Action Dispatch Pipeline

```
HTTP POST → ParseJSON → StreamerBotEventPacket → IClientNetworkChannel
    → IServerNetworkChannel → OnServerReceivedPacket
        → Security check (AuthorizedStreamerName)
        → EnqueueMainThreadTask
            → ExecuteGameLogic
                → Cooldown check (3-layer)
                → ExecuteAction (switch on normalizedAction)
                    → case "heal": SafeExecuteHandler → HandleHeal()
                    → case "voidrift": SafeExecuteHandler → HandleVoidRift()
                    → ...other built-in actions...
                    → default: check CustomActions → CustomActionExecutor.Execute()
                    → default fallback: "Unknown action" error
                → Cooldown apply
                → Statistics record
                → Karma update (weight lookup → AddKarma → tier check → HUD sync)
```

---

## Persistence

| Data | File | Save Trigger |
|------|------|-------------|
| Configuration | `ModConfig/ChaosCast/ChaosCastConfig.json` | Manual edit + `/cast reload` |
| Karma | `ModConfig/KarmaData.json` | On change + periodic + server shutdown |
| Statistics | `ModConfig/StreamerBotStats.json` | Periodic (60s) + server shutdown |

---

## Key Design Decisions

1. **Player names over UIDs.** Target resolution uses in-game names (case-insensitive) so any player on the multiplayer server can be targeted by name from Streamer.bot.
2. **No recursion in custom actions.** Custom action steps can only call built-in actions — prevents infinite loops.
3. **Built-in actions always win.** If a custom action ID matches a built-in, the built-in takes priority.
4. **Fail-safe error handling.** 4 layers of try-catch (HTTP → packet → dispatch → per-action). Malformed config never crashes the server.
5. **Hot-reloadable.** `/cast reload` re-reads all server config including `ActionDefinitions.json`, custom actions, cooldown overrides, and karma weights.
