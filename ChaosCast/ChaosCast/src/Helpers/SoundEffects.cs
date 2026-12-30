using System;
using System.Collections.Generic;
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
            ["astral"]     = new("game:sounds/effect/receptionbell",              32f, 1.0f),
            ["fire"]       = new("game:sounds/torch-ignite",                      16f, 1.2f),
            ["steam"]      = new("game:sounds/effect/extinguish",                 16f, 1.0f),
            ["toolbreak"]  = new("game:sounds/effect/toolbreak",                  16f, 1.0f),
            ["anvil"]      = new("game:sounds/effect/anvilhit3",                  16f, 1.0f),
            ["teleport"]   = new("game:sounds/effect/translocate-breakdimension", 32f, 1.0f),
            ["heal"]       = new("game:sounds/player/poultice",                   16f, 1.0f),
            ["hurt"]       = new("game:sounds/player/hurt1",                      16f, 1.0f),
            ["crash"]      = new("game:sounds/effect/rockslide",                  32f, 1.0f),
            ["deepbell"]   = new("game:sounds/effect/deepbell",                   32f, 0.8f),
            ["wolf"]       = new("game:sounds/creature/wolf/growl*",              24f, 1.0f),
            ["locust"]     = new("game:sounds/creature/locust/idle",              16f, 1.0f),
        };

        public static void Play(string soundName, Vec3d position, ICoreServerAPI sapi, float? volumeOverride = null, float? rangeOverride = null)
        {
            try
            {
                if (!_builtInSounds.TryGetValue(soundName, out var def))
                {
                    if (!soundName.Contains('/'))
                    {
                        sapi.Logger.Warning("[StreamerBot] Sound '{0}' not found. Use a built-in name ({1}) or a full path like 'game:sounds/effect/anvilhit3'", soundName, string.Join(", ", _builtInSounds.Keys));
                        return;
                    }

                    // A dedicated server ships without .ogg files, so only the client can tell whether a path exists.
                    def = new SoundDef(soundName, 16f, 1.0f);
                }

                sapi.World.PlaySoundAt(
                    new AssetLocation(def.AssetPath),
                    position.X, position.Y, position.Z,
                    null, true,
                    rangeOverride ?? def.Range,
                    volumeOverride ?? def.Volume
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

        private record SoundDef(string AssetPath, float Range, float Volume);
    }
}
