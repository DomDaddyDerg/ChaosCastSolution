using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class PlayerEffectsHelper
    {
        public static bool TeleportPlayer(IServerPlayer player, double x, double y, double z, ICoreServerAPI sapi)
        {
            try
            {
                var blockAccessor = sapi.World.BlockAccessor;
                var blockPos = new BlockPos((int)x, (int)y, (int)z);

                var block = blockAccessor.GetBlock(blockPos);
                var blockAbove = blockAccessor.GetBlock(blockPos.UpCopy());

                if (block != null && block.Id != 0 && blockAbove != null && blockAbove.Id != 0)
                {
                    for (int yOff = -3; yOff <= 10; yOff++)
                    {
                        var testPos = new BlockPos((int)x, (int)y + yOff, (int)z);
                        var testBlock = blockAccessor.GetBlock(testPos);
                        var testAbove = blockAccessor.GetBlock(testPos.UpCopy());
                        var testAbove2 = blockAccessor.GetBlock(testPos.UpCopy(2));

                        if (testBlock != null && testBlock.SideSolid[BlockFacing.UP.Index] &&
                            testAbove != null && testAbove.Id == 0 &&
                            testAbove2 != null && testAbove2.Id == 0)
                        {
                            y = testPos.Y + 1;
                            break;
                        }
                    }
                }

                player.Entity.TeleportTo(new Vec3d(x, y, z));
                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error teleporting player: {0}", ex.Message);
                return false;
            }
        }

        public static bool HealPlayer(IServerPlayer player, float amount, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                float currentHealth = entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth", 0) ?? 0;
                float maxHealth = entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("maxhealth", 15) ?? 15;

                float newHealth = Math.Min(maxHealth, currentHealth + amount);
                entity.WatchedAttributes.GetTreeAttribute("health")?.SetFloat("currenthealth", newHealth);
                entity.WatchedAttributes.MarkPathDirty("health");

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error healing player: {0}", ex.Message);
                return false;
            }
        }

        public static bool FeedPlayer(IServerPlayer player, float saturation, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                float currentSat = entity.WatchedAttributes.GetTreeAttribute("hunger")?.GetFloat("currentsaturation", 0) ?? 0;
                float maxSat = entity.WatchedAttributes.GetTreeAttribute("hunger")?.GetFloat("maxsaturation", 1500) ?? 1500;

                float newSat = Math.Min(maxSat, currentSat + saturation);
                entity.WatchedAttributes.GetTreeAttribute("hunger")?.SetFloat("currentsaturation", newSat);
                entity.WatchedAttributes.MarkPathDirty("hunger");

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error feeding player: {0}", ex.Message);
                return false;
            }
        }

        public static bool DamagePlayer(IServerPlayer player, float damage, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                entity.ReceiveDamage(new DamageSource()
                {
                    Source = EnumDamageSource.Internal,
                    Type = EnumDamageType.Poison
                }, damage);

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error damaging player: {0}", ex.Message);
                return false;
            }
        }

        public static bool ApplySpeedBoost(IServerPlayer player, float multiplier, double durationSeconds, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                string statName = "streamerbot_speed";
                entity.Stats.Set(statName, "walkspeed", multiplier - 1.0f, false);

                sapi.Event.RegisterCallback((dt) =>
                {
                    try
                    {
                        entity.Stats.Remove(statName, "walkspeed");
                    }
                    catch { }
                }, (int)(durationSeconds * 1000));

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error applying speed boost: {0}", ex.Message);
                return false;
            }
        }

        public static bool ApplySlowness(IServerPlayer player, float multiplier, double durationSeconds, ICoreServerAPI sapi)
        {
            try
            {
                var entity = player.Entity;
                if (entity == null) return false;

                string statName = "streamerbot_slow";
                entity.Stats.Set(statName, "walkspeed", -(1.0f - multiplier), false);

                sapi.Event.RegisterCallback((dt) =>
                {
                    try
                    {
                        entity.Stats.Remove(statName, "walkspeed");
                    }
                    catch { }
                }, (int)(durationSeconds * 1000));

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error applying slowness: {0}", ex.Message);
                return false;
            }
        }

        public static void SpawnTeleportParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.5, 0, -0.5),
                    AddPos = new Vec3d(1.0, 2.0, 1.0),
                    MinVelocity = new Vec3f(-0.3f, 0.5f, -0.3f),
                    AddVelocity = new Vec3f(0.6f, 1.0f, 0.6f),
                    MinSize = 0.2f,
                    MaxSize = 0.5f,
                    GravityEffect = -0.2f,
                    LifeLength = 1.5f,
                    MinQuantity = 30,
                    AddQuantity = 40,
                    Color = ColorUtil.ToRgba(200, 50, 200, 255),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning teleport particles: {0}", ex.Message);
            }
        }

        public static void SpawnHealParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.3, 0, -0.3),
                    AddPos = new Vec3d(0.6, 1.5, 0.6),
                    MinVelocity = new Vec3f(-0.1f, 0.3f, -0.1f),
                    AddVelocity = new Vec3f(0.2f, 0.5f, 0.2f),
                    MinSize = 0.2f,
                    MaxSize = 0.4f,
                    GravityEffect = -0.15f,
                    LifeLength = 1.5f,
                    MinQuantity = 20,
                    AddQuantity = 30,
                    Color = ColorUtil.ToRgba(200, 50, 255, 50),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning heal particles: {0}", ex.Message);
            }
        }

        public static void SpawnPoisonParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.3, 0, -0.3),
                    AddPos = new Vec3d(0.6, 1.5, 0.6),
                    MinVelocity = new Vec3f(-0.1f, 0.1f, -0.1f),
                    AddVelocity = new Vec3f(0.2f, 0.3f, 0.2f),
                    MinSize = 0.1f,
                    MaxSize = 0.3f,
                    GravityEffect = -0.05f,
                    LifeLength = 2.0f,
                    MinQuantity = 15,
                    AddQuantity = 25,
                    Color = ColorUtil.ToRgba(180, 80, 180, 30),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning poison particles: {0}", ex.Message);
            }
        }
    }
}
