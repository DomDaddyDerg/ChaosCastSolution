using System;
using System.Collections.Generic;
using System.IO;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class SoundEffects
    {
        private static readonly Dictionary<string, SoundDef> _builtInSounds = new(StringComparer.OrdinalIgnoreCase)
        {
            ["void"]       = new("game:sounds/effect/deepbell",                   32f, 0.5f),
            ["astral"]     = new("game:sounds/effect/chime",                      32f, 1.0f),
            ["fire"]       = new("game:sounds/effect/flames",                     16f, 1.2f),
            ["steam"]      = new("game:sounds/effect/extinguish",                 16f, 1.0f),
            ["toolbreak"]  = new("game:sounds/effect/toolbreak",                  16f, 1.0f),
            ["anvil"]      = new("game:sounds/effect/anvilhit3",                  16f, 1.0f),
            ["teleport"]   = new("game:sounds/effect/translocate-breakdimension", 32f, 1.0f),
            ["hurt"]       = new("game:sounds/player/hurt1",                      16f, 1.0f),
            ["crash"]      = new("game:sounds/environment/largecrash1",           32f, 1.0f),
            ["deepbell"]   = new("game:sounds/effect/deepbell",                   32f, 0.8f),
            ["wolf"]       = new("game:sounds/creature/wolf/growl",               24f, 1.0f),
            ["locust"]     = new("game:sounds/creature/locust/idle",              16f, 1.0f),
        };

        private static readonly Dictionary<string, SoundDef> _runtimeSounds = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> _userSoundPaths = new(StringComparer.OrdinalIgnoreCase); // Maps alias → file path
        private static bool _isInitialized = false;

        public static void LoadCustomSounds(Dictionary<string, TwitchVsIntegrationProject.CustomSoundEntry> customAliases, ICoreServerAPI sapi)
        {
            if (!_isInitialized)
            {
                // First initialization: copy built-in sounds to runtime dictionary
                foreach (var kvp in _builtInSounds)
                {
                    _runtimeSounds[kvp.Key] = kvp.Value;
                }
                _isInitialized = true;
            }

            if (customAliases == null || customAliases.Count == 0)
            {
                sapi.Logger.Debug("[StreamerBot] No custom sound aliases in config");
                return;
            }

            int loadedCount = 0;
            foreach (var kvp in customAliases)
            {
                string alias = kvp.Key;
                var entry = kvp.Value;

                // Warn if trying to override built-in sounds
                if (_builtInSounds.ContainsKey(alias))
                {
                    sapi.Logger.Warning("[StreamerBot] Custom sound alias '{0}' conflicts with built-in sound — skipping (built-in takes priority)", alias);
                    continue;
                }

                _runtimeSounds[alias] = new SoundDef(entry.AssetPath, entry.Range, entry.Volume);
                loadedCount++;

                sapi.Logger.Debug("[StreamerBot]   '{0}' → '{1}' (range: {2}, vol: {3})", 
                    alias, entry.AssetPath, entry.Range, entry.Volume);
            }

            sapi.Logger.Notification("[StreamerBot] Loaded {0} custom sound aliases from config", loadedCount);
        }

        public static void DiscoverCustomOggFiles(ICoreServerAPI sapi)
        {
            int bundledCount = 0;
            int userCount = 0;

            // Scan bundled assets folder
            try
            {
                var assetCategory = sapi.Assets.TryGet("twitchvsintegrationproject:sounds/custom/");
                if (assetCategory != null)
                {
                    var customSounds = sapi.Assets.GetMany("twitchvsintegrationproject:sounds/custom/", "twitchvsintegrationproject");
                    foreach (var asset in customSounds)
                    {
                        if (asset.Location.Path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                        {
                            string fileName = Path.GetFileNameWithoutExtension(asset.Location.Path);
                            string assetPath = $"twitchvsintegrationproject:sounds/custom/{fileName}";

                            // Check if already exists (config or built-in)
                            if (_runtimeSounds.ContainsKey(fileName))
                            {
                                sapi.Logger.Debug("[StreamerBot] Bundled sound '{0}' skipped — already defined", fileName);
                                continue;
                            }

                            _runtimeSounds[fileName] = new SoundDef(assetPath, 16f, 1.0f);
                            bundledCount++;
                            sapi.Logger.Debug("[StreamerBot]   [bundled] '{0}' → '{1}'", fileName, assetPath);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sapi.Logger.Debug("[StreamerBot] Error scanning bundled custom sounds: {0}", ex.Message);
            }

            // Scan ModConfig folder
            try
            {
                string customSoundsPath = Path.Combine(
                    sapi.GetOrCreateDataPath("ModConfig"),
                    "TwitchVsIntegration",
                    "CustomSounds"
                );

                if (!Directory.Exists(customSoundsPath))
                {
                    Directory.CreateDirectory(customSoundsPath);
                    sapi.Logger.Debug("[StreamerBot] Created ModConfig/TwitchVsIntegration/CustomSounds/ folder");

                    // Create README file
                    string readmePath = Path.Combine(customSoundsPath, "_README.txt");
                    File.WriteAllText(readmePath, 
@"Drop your custom .ogg sound files here.
The mod will auto-discover them at startup and reload.
Use the file name (without .ogg) as the sound alias in actions or config.
Example: ""mysound.ogg"" → use ""mysound"" in ActionDefinitions.json

User sounds override bundled sounds if names match.
This folder is accessible via FTP on hosted servers (e.g., BisectHosting).

For more info, see docs/DOCS-CUSTOM-SOUNDS.md");
                }

                if (Directory.Exists(customSoundsPath))
                {
                    var oggFiles = Directory.GetFiles(customSoundsPath, "*.ogg");
                    foreach (var oggFile in oggFiles)
                    {
                        try
                        {
                            string fileName = Path.GetFileNameWithoutExtension(oggFile);

                            // User sounds override bundled (but not config or built-in)
                            bool isOverride = _runtimeSounds.ContainsKey(fileName) && !_builtInSounds.ContainsKey(fileName);

                            // Store the file path for runtime loading
                            _userSoundPaths[fileName] = oggFile;

                            // Register with a special marker asset path
                            _runtimeSounds[fileName] = new SoundDef($"userfile:{fileName}", 16f, 1.0f);
                            userCount++;

                            if (isOverride)
                            {
                                sapi.Logger.Debug("[StreamerBot]   [user] '{0}' → '{1}' (overrides bundled)", fileName, oggFile);
                            }
                            else
                            {
                                sapi.Logger.Debug("[StreamerBot]   [user] '{0}' → '{1}'", fileName, oggFile);
                            }
                        }
                        catch (Exception ex)
                        {
                            sapi.Logger.Warning("[StreamerBot] Failed to load user sound file '{0}': {1}", oggFile, ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[StreamerBot] Error scanning ModConfig custom sounds: {0}", ex.Message);
            }

            if (bundledCount > 0)
            {
                sapi.Logger.Notification("[StreamerBot] Discovered {0} bundled custom sounds", bundledCount);
            }
            if (userCount > 0)
            {
                sapi.Logger.Notification("[StreamerBot] Discovered {0} user-added custom sounds from ModConfig", userCount);
            }
        }

        public static void Play(string soundName, Vec3d position, ICoreServerAPI sapi, float? volumeOverride = null, float? rangeOverride = null)
        {
            try
            {
                // Check runtime sound map first
                if (_runtimeSounds.TryGetValue(soundName, out var def))
                {
                    // Handle user-added sounds from ModConfig
                    if (def.AssetPath.StartsWith("userfile:"))
                    {
                        if (_userSoundPaths.TryGetValue(soundName, out var filePath))
                        {
                            try
                            {
                                // Attempt to play using full file path
                                // Note: This may not work on all VS versions. If it fails, the sound won't play
                                // but bundled sounds and config aliases will still work.
                                var fileAssetLocation = new AssetLocation($"file://{filePath}");

                                sapi.World.PlaySoundAt(
                                    fileAssetLocation,
                                    position.X, position.Y, position.Z,
                                    null, true,
                                    rangeOverride ?? def.Range,
                                    volumeOverride ?? def.Volume
                                );

                                sapi.Logger.Debug("[StreamerBot] Played user sound '{0}' from '{1}'", soundName, filePath);
                                return;
                            }
                            catch (Exception ex)
                            {
                                sapi.Logger.Warning("[StreamerBot] Failed to play user sound '{0}' from '{1}': {2}. User sounds from ModConfig may not be supported on this VS version. Use config aliases or bundled sounds instead.", soundName, filePath, ex.Message);
                                return;
                            }
                        }
                        else
                        {
                            sapi.Logger.Warning("[StreamerBot] User sound '{0}' registered but file path not found", soundName);
                            return;
                        }
                    }

                    // Standard asset location (built-in, config, bundled)
                    sapi.World.PlaySoundAt(
                        new AssetLocation(def.AssetPath),
                        position.X, position.Y, position.Z,
                        null, true,
                        rangeOverride ?? def.Range,
                        volumeOverride ?? def.Volume
                    );
                    return;
                }

                // Fallback: treat as raw asset path
                // Check if asset exists
                var assetLocation = new AssetLocation(soundName);
                if (sapi.Assets.TryGet(assetLocation) == null)
                {
                    sapi.Logger.Warning("[StreamerBot] Sound '{0}' not found — not a built-in alias and not a valid asset path", soundName);
                    return;
                }

                sapi.World.PlaySoundAt(
                    assetLocation,
                    position.X, position.Y, position.Z,
                    null, true, 
                    rangeOverride ?? 16f, 
                    volumeOverride ?? 1.0f
                );
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error playing sound '{0}': {1}", soundName, ex.Message);
            }
        }

        public static void PlayAtPlayer(string soundName, IServerPlayer player, ICoreServerAPI sapi, float? volumeOverride = null, float? rangeOverride = null)
        {
            Play(soundName, player.Entity.Pos.XYZ, sapi, volumeOverride, rangeOverride);
        }

        public static void PlayAtBlock(string soundName, BlockPos blockPos, ICoreServerAPI sapi, float? volumeOverride = null, float? rangeOverride = null)
        {
            Play(soundName, blockPos.ToVec3d().Add(0.5, 0.5, 0.5), sapi, volumeOverride, rangeOverride);
        }

        public static Dictionary<string, string> GetAvailableSounds()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // Built-in
            foreach (var kvp in _builtInSounds)
            {
                result[kvp.Key] = $"[built-in] {kvp.Value.AssetPath}";
            }

            // Runtime (config + discovered)
            foreach (var kvp in _runtimeSounds)
            {
                if (!_builtInSounds.ContainsKey(kvp.Key))
                {
                    string source = kvp.Value.AssetPath.StartsWith("file://") ? "[user]" :
                                   kvp.Value.AssetPath.StartsWith("twitchvsintegrationproject:") ? "[bundled/config]" :
                                   "[config]";
                    result[kvp.Key] = $"{source} {kvp.Value.AssetPath}";
                }
            }

            return result;
        }

        private record SoundDef(string AssetPath, float Range, float Volume);
    }
}
