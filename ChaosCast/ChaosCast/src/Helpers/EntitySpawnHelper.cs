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
    }
}
