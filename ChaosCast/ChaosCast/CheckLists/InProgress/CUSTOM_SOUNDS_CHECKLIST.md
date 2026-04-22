# Custom Sounds Checklist

**Status:** Not Started
**Last Updated:** 2025
**Prerequisite:** `SoundEffects.cs` with 12 hardcoded presets and raw `AssetLocation` fallback — working

---

## Current State

`SoundEffects.cs` has:
- 12 hardcoded sound aliases: `void`, `astral`, `fire`, `steam`, `toolbreak`, `anvil`, `teleport`, `hurt`, `crash`, `deepbell`, `wolf`, `locust`
- Each maps to a `SoundDef(AssetPath, Range, Volume)`
- Fallback: if alias not found, treats the string as a raw `AssetLocation` and plays it directly (range 16f, volume 1.0f)
- `PlaySound` effect type in `EffectExecutor` passes the `sound` parameter straight to `SoundEffects.Play()`

**Gap:** Users can use full asset paths like `"game:sounds/effect/chime"` in JSON actions, but:
1. No way to define custom short aliases via config
2. No way to add custom `.ogg` files to the mod
3. Fallback plays with fixed range/volume (no per-sound tuning)
4. None of this is documented

---

## Section 1: Config — Custom Sound Aliases

> Let users define their own named sound shortcuts in `StreamerBotConfig.json`.

1. - [ ] Create `CustomSoundConfig` section class in `StreamerBotConfig.cs`
   - `EnableCustomSounds` (bool, default: `true`)
   - `CustomSoundAliases` (Dictionary<string, CustomSoundEntry>)
2. - [ ] Create `CustomSoundEntry` class: `AssetPath` (string), `Range` (float, default: 16f), `Volume` (float, default: 1.0f)
3. - [ ] Add `CustomSounds` section to root `StreamerBotConfig`
4. - [ ] Add null-coalesce defaults in `LoadConfiguration`
5. - [ ] Populate `CreateDefault()` with example entries:
   - `"epic"` -> `"game:sounds/effect/translocate-breakdimension"` (range: 48, volume: 1.5)
   - `"oof"` -> `"game:sounds/player/hurt1"` (range: 24, volume: 0.8)
   - `"custom1"` -> `"chaoscast:sounds/custom/mysound"` (demonstrates mod-local path)

---

## Section 2: SoundEffects — Merge Custom Aliases at Startup

> Load config aliases into the sound map so they work identically to built-in presets.

1. - [ ] Add `public static void LoadCustomSounds(Dictionary<string, CustomSoundEntry> customAliases, ICoreServerAPI sapi)` method
   - Iterate `customAliases`, create `SoundDef` for each, merge into runtime dictionary
   - Built-in aliases take priority — warn and skip if user tries to override `void`, `astral`, etc.
   - Log: `"[StreamerBot] Loaded {count} custom sound aliases"`
   - Log each alias at debug level: `"[StreamerBot] '{alias}' -> '{assetPath}' (range: {range}, vol: {volume})"`
2. - [ ] Convert `SoundMap` from `readonly` to mutable runtime dictionary
   - Private static `_builtInSounds` (readonly, the 12 originals as seed)
   - Private static `_runtimeSounds` (mutable, populated in `LoadCustomSounds`)
   - `Play()` checks `_runtimeSounds` first, then falls back to raw `AssetLocation`
3. - [ ] Call `LoadCustomSounds()` in `StartServerSide` after config load
4. - [ ] Call `LoadCustomSounds()` again on `/cast reload` (hot-reload support)
5. - [ ] Update `GetAvailableSounds()` to return both built-in and custom keys

---

## Section 3: Custom `.ogg` Files — Asset Folder Structure

> Let users drop custom `.ogg` files into the mod's assets folder for use in actions.

1. - [ ] Create `assets/chaoscast/sounds/custom/` directory
2. - [ ] Add `_README.txt` placeholder explaining usage:
   - Drop `.ogg` files here
   - Reference as `"chaoscast:sounds/custom/filename"` (without `.ogg` extension)
3. - [ ] Verify Vintage Story auto-discovers `.ogg` files in `assets/[modid]/sounds/` at mod load
4. - [ ] Verify `sapi.World.PlaySoundAt(new AssetLocation("chaoscast:sounds/custom/test"), ...)` works in-game
5. - [ ] Verify the existing `.csproj` glob `<Content Include="assets\**\*.*">` covers the new sounds folder

---

## Section 4: Improved Fallback Behavior

> When a sound name is not in the alias map, improve the raw `AssetLocation` fallback.

1. - [ ] Check if the raw `AssetLocation` is valid before playing
   - Use `sapi.World.AssetManager.Exists(...)` or equivalent
   - Graceful skip + warning: `"[StreamerBot] Sound '{soundName}' not found — not a built-in alias and not a valid asset path"`
2. - [ ] Keep the existing `try-catch` for runtime safety
3. - [ ] Extend `PlaySound` effect type in `EffectExecutor` to accept optional `volume` (float) and `range` (float) parameters
   - Pass them through to `SoundEffects.Play()` as overrides
   - Enables JSON actions to tune volume/range even for raw asset paths

---

## Section 5: Admin Commands

> Expose sound system info to server admins.

1. - [ ] `/cast sounds list` — show all available sounds (built-in and custom)
   - Format: `"[built-in] void -> game:sounds/effect/deepbell (range: 32, vol: 0.5)"`
   - Format: `"[custom] epic -> game:sounds/effect/translocate-breakdimension (range: 48, vol: 1.5)"`
2. - [ ] `/cast sounds test <soundName>` — play a sound at the admin's location for testing
   - Works with aliases, raw asset paths, and custom `.ogg` paths
3. - [ ] `/cast sounds reload` — reload custom sound aliases from config (calls `LoadCustomSounds` again)

---

## Section 6: Documentation

> Document the sound system for users and action creators.

1. - [ ] Create `docs/DOCS-CUSTOM-SOUNDS.md`
   - List all 12 built-in aliases with descriptions
   - Explain how to add custom aliases via `StreamerBotConfig.json`
   - Explain how to add custom `.ogg` files (folder structure, naming, referencing)
   - Explain `PlaySound` effect type parameters: `sound`, `atPlayer`, `volume`, `range`
   - Examples:
     - Using a built-in alias: `"sound": "void"`
     - Using a custom alias: `"sound": "epic"`
     - Using a raw game path: `"sound": "game:sounds/effect/chime"`
     - Using a custom `.ogg`: `"sound": "chaoscast:sounds/custom/mysound"`
     - With volume/range overrides: `"sound": "crash", "volume": 0.5, "range": 48`
   - Admin commands reference
2. - [ ] Add Custom Sounds section to `DOCS-CONFIGURATION.md`
3. - [ ] Add sound testing commands to `DOCS-TESTING-GUIDE.md`
4. - [ ] Update `DOCS-EFFECT-TYPES-REFERENCE.md` — add `volume` and `range` optional parameters to `PlaySound` entry

---

## Section 7: Build & Verification

1. - [ ] Clean build with no errors
2. - [ ] Verify built-in sounds still work unchanged
3. - [ ] Verify custom aliases from config load and play correctly
4. - [ ] Verify custom `.ogg` file in `assets/.../sounds/custom/` plays via action
5. - [ ] Verify `/cast sounds list` shows both built-in and custom sounds
6. - [ ] Verify `/cast sounds test <name>` plays sounds correctly
7. - [ ] Verify `/cast reload` picks up new custom aliases
8. - [ ] Verify invalid sound names log warnings but do not crash
9. - [ ] Verify `GetAvailableSounds()` returns the combined list
