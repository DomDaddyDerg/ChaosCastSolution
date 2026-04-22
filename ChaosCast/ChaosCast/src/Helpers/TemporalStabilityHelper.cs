using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ChaosCast.Helpers
{
    public static class TemporalStabilityHelper
    {
        public static bool DrainStability(IServerPlayer player, double amount, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                var stabilityBehavior = entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                if (stabilityBehavior == null)
                {
                    sapi.Logger.Warning("[ChaosCast] Player {0} does not have temporal stability behavior", player.PlayerName);
                    return false;
                }

                double currentStability = stabilityBehavior.OwnStability;
                double newStability = Math.Max(0, currentStability - amount);
                stabilityBehavior.OwnStability = newStability;

                sapi.Logger.Debug("[ChaosCast] Drained {0} stability from {1} (was {2:F2}, now {3:F2})", 
                    amount, player.PlayerName, currentStability, newStability);

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error draining stability: {0}", ex.Message);
                return false;
            }
        }

        public static bool RestoreStability(IServerPlayer player, double amount, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                var stabilityBehavior = entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                if (stabilityBehavior == null)
                {
                    sapi.Logger.Warning("[ChaosCast] Player {0} does not have temporal stability behavior", player.PlayerName);
                    return false;
                }

                double currentStability = stabilityBehavior.OwnStability;
                double maxStability = 1.5;
                double newStability = Math.Min(maxStability, currentStability + amount);
                stabilityBehavior.OwnStability = newStability;

                sapi.Logger.Debug("[ChaosCast] Restored {0} stability to {1} (was {2:F2}, now {3:F2})", 
                    amount, player.PlayerName, currentStability, newStability);

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error restoring stability: {0}", ex.Message);
                return false;
            }
        }

        public static double GetCurrentStability(IServerPlayer player)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return 0;

                var stabilityBehavior = entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                if (stabilityBehavior == null) return 0;

                return stabilityBehavior.OwnStability;
            }
            catch
            {
                return 0;
            }
        }

        public static void SpawnVoidParticles(IServerPlayer player, ICoreServerAPI sapi)
        {
            try
            {
                var pos = player.Entity.Pos.XYZ;
                
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = pos.AddCopy(-0.5, 0, -0.5),
                    AddPos = new Vec3d(1, 2, 1),
                    MinVelocity = new Vec3f(-0.2f, 0.5f, -0.2f),
                    AddVelocity = new Vec3f(0.4f, 1f, 0.4f),
                    MinSize = 0.3f,
                    MaxSize = 0.8f,
                    GravityEffect = -0.1f,
                    LifeLength = 1.5f,
                    MinQuantity = 20,
                    AddQuantity = 30,
                    Color = ColorUtil.ToRgba(200, 20, 20, 80),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false,
                    WithTerrainCollision = false
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning void particles: {0}", ex.Message);
            }
        }

        public static void SpawnAstralParticles(IServerPlayer player, ICoreServerAPI sapi)
        {
            try
            {
                var pos = player.Entity.Pos.XYZ;
                
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = pos.AddCopy(-0.5, 0, -0.5),
                    AddPos = new Vec3d(1, 2, 1),
                    MinVelocity = new Vec3f(-0.2f, 0.5f, -0.2f),
                    AddVelocity = new Vec3f(0.4f, 1f, 0.4f),
                    MinSize = 0.3f,
                    MaxSize = 0.8f,
                    GravityEffect = -0.3f,
                    LifeLength = 2f,
                    MinQuantity = 30,
                    AddQuantity = 40,
                    Color = ColorUtil.ToRgba(200, 100, 200, 255),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false,
                    WithTerrainCollision = false,
                    SelfPropelled = true
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning astral particles: {0}", ex.Message);
            }
        }

        public static void PlayVoidSound(IServerPlayer player, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.PlaySoundAt(
                    new AssetLocation("game:sounds/effect/deepbell"),
                    player.Entity.Pos.X,
                    player.Entity.Pos.Y,
                    player.Entity.Pos.Z,
                    null,
                    true,
                    32f,
                    0.5f
                );
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error playing void sound: {0}", ex.Message);
            }
        }

        public static void PlayAstralSound(IServerPlayer player, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.PlaySoundAt(
                    new AssetLocation("game:sounds/effect/chime"),
                    player.Entity.Pos.X,
                    player.Entity.Pos.Y,
                    player.Entity.Pos.Z,
                    null,
                    true,
                    32f,
                    1.0f
                );
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error playing astral sound: {0}", ex.Message);
            }
        }
    }
}
