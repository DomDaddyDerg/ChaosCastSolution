using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ChaosCast.Helpers
{
    public static class EntitySpawnHelper
    {
        public static int SpawnEntitiesAroundPlayer(IServerPlayer player, string entityCode, int count, double radius, ICoreServerAPI sapi)
        {
            try
            {
                var playerPos = player.Entity.Pos.XYZ;
                int successfulSpawns = 0;
                var random = new Random();

                for (int i = 0; i < count; i++)
                {
                    double angle = random.NextDouble() * Math.PI * 2;
                    double distance = radius * (0.5 + random.NextDouble() * 0.5);
                    
                    double offsetX = Math.Cos(angle) * distance;
                    double offsetZ = Math.Sin(angle) * distance;
                    double offsetY = 0;

                    var spawnPos = playerPos.AddCopy(offsetX, offsetY, offsetZ);
                    
                    var validPos = FindValidSpawnPosition(spawnPos, sapi);
                    if (validPos != null)
                    {
                        var entityType = sapi.World.GetEntityType(new AssetLocation(entityCode));
                        if (entityType == null)
                        {
                            sapi.Logger.Warning("[ChaosCast] Entity type not found: {0}", entityCode);
                            continue;
                        }

                        var entity = sapi.World.ClassRegistry.CreateEntity(entityType);
                        if (entity != null)
                        {
                            entity.ServerPos.SetPos(validPos);
                            entity.Pos.SetFrom(entity.ServerPos);
                            
                            sapi.World.SpawnEntity(entity);
                            successfulSpawns++;
                        }
                    }
                }

                return successfulSpawns;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning entities: {0}", ex.Message);
                return 0;
            }
        }

        private static Vec3d FindValidSpawnPosition(Vec3d targetPos, ICoreServerAPI sapi)
        {
            try
            {
                var blockAccessor = sapi.World.BlockAccessor;
                
                for (int yOffset = -2; yOffset <= 5; yOffset++)
                {
                    var testPos = targetPos.AddCopy(0, yOffset, 0);
                    var blockPos = new BlockPos((int)testPos.X, (int)testPos.Y, (int)testPos.Z);
                    
                    var block = blockAccessor.GetBlock(blockPos);
                    var blockAbove = blockAccessor.GetBlock(blockPos.UpCopy());
                    var blockTwoAbove = blockAccessor.GetBlock(blockPos.UpCopy(2));
                    
                    if (block != null && block.SideSolid[BlockFacing.UP.Index] && 
                        blockAbove != null && blockAbove.Id == 0 &&
                        blockTwoAbove != null && blockTwoAbove.Id == 0)
                    {
                        return new Vec3d(testPos.X, blockPos.Y + 1, testPos.Z);
                    }
                }

                return targetPos;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error finding valid spawn position: {0}", ex.Message);
                return targetPos;
            }
        }

        public static void SpawnHostileParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.5, 0, -0.5),
                    AddPos = new Vec3d(1.0, 1.0, 1.0),
                    MinVelocity = new Vec3f(-0.2f, 0.2f, -0.2f),
                    AddVelocity = new Vec3f(0.4f, 0.4f, 0.4f),
                    MinSize = 0.2f,
                    MaxSize = 0.4f,
                    GravityEffect = 0.1f,
                    LifeLength = 1.0f,
                    MinQuantity = 20,
                    AddQuantity = 30,
                    Color = ColorUtil.ToRgba(150, 0, 0, 180),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = true
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning hostile particles: {0}", ex.Message);
            }
        }

        public static void SpawnFriendlyParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.5, 0, -0.5),
                    AddPos = new Vec3d(1.0, 0.5, 1.0),
                    MinVelocity = new Vec3f(-0.1f, 0.1f, -0.1f),
                    AddVelocity = new Vec3f(0.2f, 0.2f, 0.2f),
                    MinSize = 0.2f,
                    MaxSize = 0.4f,
                    GravityEffect = -0.05f,
                    LifeLength = 1.5f,
                    MinQuantity = 15,
                    AddQuantity = 20,
                    Color = ColorUtil.ToRgba(200, 180, 255, 100),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning friendly particles: {0}", ex.Message);
            }
        }

        public static string GetRandomHostileMob(Random random)
        {
            var mobs = GetCommonHostileMobs();
            return mobs[random.Next(mobs.Length)];
        }

        public static string[] GetCommonHostileMobs()
        {
            return new string[]
            {
                "game:drifter-normal",
                "game:drifter-deep",
                "game:drifter-tainted",
                "game:locust-normal"
            };
        }

        public static string[] GetLocustTypes()
        {
            return new string[]
            {
                "game:locust-normal",
                "game:locust-bronze"
            };
        }

        public static string[] GetWolfTypes()
        {
            return new string[]
            {
                "game:wolf-male",
                "game:wolf-female"
            };
        }

        public static string[] GetFriendlyMobs()
        {
            return new string[]
            {
                "game:chicken-rooster",
                "game:chicken-hen",
                "game:pig-wild-male",
                "game:pig-wild-female",
                "game:raccoon-male",
                "game:hare-male"
            };
        }

        public static string[] GetBossMobs()
        {
            return new string[]
            {
                "game:drifter-nightmare",
                "game:drifter-double-headed",
                "game:bear-male",
                "game:bear-female",
                "game:wolf-male",
                "game:hyena-male",
                "game:locust-corrupt"
            };
        }

        public static string GetBossDisplayName(string entityCode)
        {
            return entityCode switch
            {
                "game:drifter-nightmare" => "Nightmare Drifter",
                "game:drifter-double-headed" => "Double-Headed Drifter",
                "game:bear-male" => "Enraged Bear",
                "game:bear-female" => "Enraged Bear",
                "game:wolf-male" => "Alpha Wolf",
                "game:hyena-male" => "Hyena Packleader",
                "game:locust-corrupt" => "Corrupt Locust",
                _ => entityCode.Replace("game:", "").Replace("-", " ")
            };
        }

        public static void SpawnBossParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-1.0, 0, -1.0),
                    AddPos = new Vec3d(2.0, 2.0, 2.0),
                    MinVelocity = new Vec3f(-0.3f, 0.5f, -0.3f),
                    AddVelocity = new Vec3f(0.6f, 0.5f, 0.6f),
                    MinSize = 0.3f,
                    MaxSize = 0.7f,
                    GravityEffect = -0.1f,
                    LifeLength = 2.0f,
                    MinQuantity = 40,
                    AddQuantity = 40,
                    Color = ColorUtil.ToRgba(220, 80, 0, 200),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = true
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning boss particles: {0}", ex.Message);
            }
        }
    }
}
