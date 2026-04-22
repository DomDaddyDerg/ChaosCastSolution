using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ChaosCast.Helpers
{
    public static class ForgeHelper
    {
        public static BlockEntityFirepit FindNearestForge(IServerPlayer player, ICoreServerAPI sapi, double searchRadius = 5.0)
        {
            try
            {
                var playerPos = player.Entity.Pos.XYZ;
                BlockEntityFirepit nearestForge = null;
                double nearestDistance = searchRadius;

                int minX = (int)Math.Floor(playerPos.X - searchRadius);
                int minY = (int)Math.Floor(playerPos.Y - searchRadius);
                int minZ = (int)Math.Floor(playerPos.Z - searchRadius);
                int maxX = (int)Math.Ceiling(playerPos.X + searchRadius);
                int maxY = (int)Math.Ceiling(playerPos.Y + searchRadius);
                int maxZ = (int)Math.Ceiling(playerPos.Z + searchRadius);

                for (int x = minX; x <= maxX; x++)
                {
                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int z = minZ; z <= maxZ; z++)
                        {
                            var pos = new BlockPos(x, y, z);
                            var blockEntity = sapi.World.BlockAccessor.GetBlockEntity(pos);

                            if (blockEntity is BlockEntityFirepit firepit)
                            {
                                double distance = playerPos.DistanceTo(new Vec3d(x + 0.5, y + 0.5, z + 0.5));
                                if (distance < nearestDistance)
                                {
                                    nearestDistance = distance;
                                    nearestForge = firepit;
                                }
                            }
                        }
                    }
                }

                return nearestForge;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error finding nearest forge: {0}", ex.Message);
                return null;
            }
        }

        public static bool IncreaseForgeTemperature(BlockEntityFirepit forge, float temperatureIncrease, ICoreServerAPI sapi)
        {
            try
            {
                if (forge == null) return false;

                float currentTemp = forge.GetField<float>("fuelBurnTime");
                forge.SetField("fuelBurnTime", currentTemp + temperatureIncrease);
                
                forge.MarkDirty(true);
                
                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error increasing forge temperature: {0}", ex.Message);
                return false;
            }
        }

        public static bool DecreaseForgeTemperature(BlockEntityFirepit forge, float temperatureDecrease, ICoreServerAPI sapi)
        {
            try
            {
                if (forge == null) return false;

                float currentTemp = forge.GetField<float>("fuelBurnTime");
                float newTemp = Math.Max(0, currentTemp - temperatureDecrease);
                forge.SetField("fuelBurnTime", newTemp);
                
                forge.MarkDirty(true);
                
                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error decreasing forge temperature: {0}", ex.Message);
                return false;
            }
        }

        public static void PlayForgeSound(BlockPos forgePos, string soundName, ICoreServerAPI sapi, float volume = 1.0f)
        {
            try
            {
                sapi.World.PlaySoundAt(
                    new AssetLocation(soundName),
                    forgePos.X + 0.5,
                    forgePos.Y + 0.5,
                    forgePos.Z + 0.5,
                    null,
                    true,
                    16f,
                    volume
                );
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error playing forge sound: {0}", ex.Message);
            }
        }

        public static void SpawnFireParticles(BlockPos forgePos, ICoreServerAPI sapi)
        {
            try
            {
                var pos = forgePos.ToVec3d().Add(0.5, 0.5, 0.5);
                
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = pos.AddCopy(-0.3, 0, -0.3),
                    AddPos = new Vec3d(0.6, 0.8, 0.6),
                    MinVelocity = new Vec3f(-0.1f, 0.5f, -0.1f),
                    AddVelocity = new Vec3f(0.2f, 0.5f, 0.2f),
                    MinSize = 0.3f,
                    MaxSize = 0.6f,
                    GravityEffect = -0.2f,
                    LifeLength = 1.0f,
                    MinQuantity = 25,
                    AddQuantity = 25,
                    Color = ColorUtil.ToRgba(255, 255, 100, 50),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = true
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning fire particles: {0}", ex.Message);
            }
        }

        public static void SpawnSteamParticles(BlockPos forgePos, ICoreServerAPI sapi)
        {
            try
            {
                var pos = forgePos.ToVec3d().Add(0.5, 0.5, 0.5);
                
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = pos.AddCopy(-0.3, 0, -0.3),
                    AddPos = new Vec3d(0.6, 1.0, 0.6),
                    MinVelocity = new Vec3f(-0.2f, 0.3f, -0.2f),
                    AddVelocity = new Vec3f(0.4f, 0.6f, 0.4f),
                    MinSize = 0.5f,
                    MaxSize = 1.0f,
                    GravityEffect = -0.3f,
                    LifeLength = 1.5f,
                    MinQuantity = 30,
                    AddQuantity = 40,
                    Color = ColorUtil.ToRgba(200, 200, 255, 220),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning steam particles: {0}", ex.Message);
            }
        }

        public static bool SpawnItemNearPosition(Vec3d position, string itemCode, int quantity, ICoreServerAPI sapi, double radius = 3.0)
        {
            try
            {
                var item = sapi.World.GetItem(new AssetLocation(itemCode));
                if (item == null)
                {
                    sapi.Logger.Warning("[ChaosCast] Item not found: {0}", itemCode);
                    return false;
                }

                var random = new Random();
                
                for (int i = 0; i < quantity; i++)
                {
                    double offsetX = (random.NextDouble() - 0.5) * radius * 2;
                    double offsetZ = (random.NextDouble() - 0.5) * radius * 2;
                    double offsetY = random.NextDouble() * 2;
                    
                    var spawnPos = position.AddCopy(offsetX, offsetY, offsetZ);
                    
                    var entityItem = sapi.World.SpawnItemEntity(new ItemStack(item, 1), spawnPos);
                    
                    if (entityItem != null)
                    {
                        entityItem.ServerPos.Motion.X = (random.NextDouble() - 0.5) * 0.2;
                        entityItem.ServerPos.Motion.Y = random.NextDouble() * 0.1 + 0.1;
                        entityItem.ServerPos.Motion.Z = (random.NextDouble() - 0.5) * 0.2;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning item: {0}", ex.Message);
                return false;
            }
        }

        public static bool SetForgeOptimalTemperature(BlockEntityFirepit forge, ICoreServerAPI sapi)
        {
            try
            {
                if (forge == null) return false;

                forge.SetField("fuelBurnTime", 600f);
                forge.MarkDirty(true);

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error setting forge optimal temperature: {0}", ex.Message);
                return false;
            }
        }

        public static void SpawnAnvilParticles(Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.3, 0.2, -0.3),
                    AddPos = new Vec3d(0.6, 0.5, 0.6),
                    MinVelocity = new Vec3f(-0.3f, 0.3f, -0.3f),
                    AddVelocity = new Vec3f(0.6f, 0.2f, 0.6f),
                    MinSize = 0.1f,
                    MaxSize = 0.2f,
                    GravityEffect = 0.3f,
                    LifeLength = 0.5f,
                    MinQuantity = 15,
                    AddQuantity = 25,
                    Color = ColorUtil.ToRgba(255, 255, 200, 50),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = true
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning anvil particles: {0}", ex.Message);
            }
        }

        public static bool DamagePlayerHeldItem(IServerPlayer player, int durabilityLoss, ICoreServerAPI sapi)
        {
            try
            {
                var activeSlot = player.InventoryManager.ActiveHotbarSlot;
                if (activeSlot == null || activeSlot.Empty) return false;

                var itemStack = activeSlot.Itemstack;
                if (itemStack == null) return false;

                int maxDurability = itemStack.Collectible.GetMaxDurability(itemStack);
                if (maxDurability <= 0) return false;

                int currentDurability = itemStack.Collectible.GetRemainingDurability(itemStack);
                int newDurability = Math.Max(0, currentDurability - durabilityLoss);

                itemStack.Attributes.SetInt("durability", newDurability);

                if (newDurability <= 0)
                {
                    activeSlot.Itemstack = null;
                    sapi.World.PlaySoundAt(new AssetLocation("game:sounds/effect/toolbreak"), player.Entity, null, true, 16f);
                }

                activeSlot.MarkDirty();
                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error damaging held item: {0}", ex.Message);
                return false;
            }
        }

        public static bool BreakPlayerHeldItem(IServerPlayer player, ICoreServerAPI sapi, double breakChance = 0.5)
        {
            try
            {
                var activeSlot = player.InventoryManager.ActiveHotbarSlot;
                if (activeSlot == null || activeSlot.Empty) return false;

                var itemStack = activeSlot.Itemstack;
                if (itemStack == null) return false;

                int maxDurability = itemStack.Collectible.GetMaxDurability(itemStack);
                if (maxDurability <= 0) return false;

                var random = new Random();
                if (random.NextDouble() > breakChance) return false;

                activeSlot.Itemstack = null;
                activeSlot.MarkDirty();

                sapi.World.PlaySoundAt(new AssetLocation("game:sounds/effect/toolbreak"), player.Entity, null, true, 16f);

                return true;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error breaking held item: {0}", ex.Message);
                return false;
            }
        }

        public static string[] GetToolDrops(string[] moddedExtras = null)
        {
            var vanilla = new string[]
            {
                "game:pickaxe-copper",
                "game:axe-copper",
                "game:shovel-copper",
                "game:knife-copper",
                "game:pickaxe-tinbronze",
                "game:axe-tinbronze",
                "game:sword-tinbronze",
                "game:pickaxe-iron",
                "game:axe-iron",
                "game:shovel-iron"
            };
            return MergeItemPools(vanilla, moddedExtras);
        }

        public static string[] GetRandomOreTypes()
        {
            return new string[]
            {
                "game:ore-copper",
                "game:ore-tin",
                "game:ore-iron",
                "game:ore-gold",
                "game:ore-silver",
                "game:ore-meteoriciron"
            };
        }

        public static string[] GetIngotTypes()
        {
            return new string[]
            {
                "game:ingot-iron",
                "game:ingot-copper",
                "game:ingot-gold",
                "game:ingot-silver",
                "game:ingot-steel"
            };
        }

        public static string[] GetSlagItems()
        {
            return new string[]
            {
                "game:stone-granite",
                "game:stone-andesite",
                "game:stick",
                "game:drygrass"
            };
        }

        public static string[] GetFoodItems(string[] moddedExtras = null)
        {
            var vanilla = new string[]
            {
                "game:fruit-blueberry",
                "game:fruit-cranberry",
                "game:fruit-redcurrant",
                "game:fruit-whitecurrant",
                "game:fruit-blackcurrant",
                "game:vegetable-carrot",
                "game:vegetable-onion",
                "game:vegetable-parsnip",
                "game:vegetable-turnip",
                "game:vegetable-pumpkin",
                "game:bread-rice"
            };
            return MergeItemPools(vanilla, moddedExtras);
        }

        public static string[] GetTrashItems(string[] moddedExtras = null)
        {
            var vanilla = new string[]
            {
                "game:stick",
                "game:stick",
                "game:drygrass",
                "game:drygrass",
                "game:stone-andesite",
                "game:stone-granite",
                "game:cattailtops",
                "game:flint",
                "game:rot"
            };
            return MergeItemPools(vanilla, moddedExtras);
        }

        public static string[] ValidateModdedPool(string[] pool, ICoreServerAPI sapi, string poolName)
        {
            if (pool == null || pool.Length == 0) return Array.Empty<string>();

            var validItems = new List<string>();
            foreach (string itemCode in pool)
            {
                var assetLoc = new AssetLocation(itemCode);
                var item = sapi.World.GetItem(assetLoc);
                var block = sapi.World.GetBlock(assetLoc);
                if (item != null || block != null)
                {
                    validItems.Add(itemCode);
                }
                else
                {
                    sapi.Logger.Warning("[ChaosCast] {0} pool: '{1}' not found — mod not installed, skipping", poolName, itemCode);
                }
            }
            return validItems.ToArray();
        }

        private static string[] MergeItemPools(string[] vanilla, string[] extras)
        {
            if (extras == null || extras.Length == 0) return vanilla;
            return vanilla.Concat(extras).ToArray();
        }

        public static bool SpawnItemOrBlockNearPosition(Vec3d position, string code, int quantity, ICoreServerAPI sapi, double radius = 3.0)
        {
            try
            {
                var assetLoc = new AssetLocation(code);
                var item = sapi.World.GetItem(assetLoc);
                if (item != null)
                {
                    return SpawnItemNearPosition(position, code, quantity, sapi, radius);
                }

                var block = sapi.World.GetBlock(assetLoc);
                if (block != null)
                {
                    var random = new Random();
                    for (int i = 0; i < quantity; i++)
                    {
                        double offsetX = (random.NextDouble() - 0.5) * radius * 2;
                        double offsetZ = (random.NextDouble() - 0.5) * radius * 2;
                        double offsetY = random.NextDouble() * 2;
                        var spawnPos = position.AddCopy(offsetX, offsetY, offsetZ);

                        var entityItem = sapi.World.SpawnItemEntity(new ItemStack(block, 1), spawnPos);
                        if (entityItem != null)
                        {
                            entityItem.ServerPos.Motion.X = (random.NextDouble() - 0.5) * 0.2;
                            entityItem.ServerPos.Motion.Y = random.NextDouble() * 0.1 + 0.1;
                            entityItem.ServerPos.Motion.Z = (random.NextDouble() - 0.5) * 0.2;
                        }
                    }
                    return true;
                }

                sapi.Logger.Warning("[ChaosCast] Item/Block not found: {0}", code);
                return false;
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning item/block: {0}", ex.Message);
                return false;
            }
        }
    }

    public static class ReflectionHelper
    {
        public static T GetField<T>(this object obj, string fieldName)
        {
            var field = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (field == null)
            {
                throw new Exception($"Field '{fieldName}' not found on type {obj.GetType().Name}");
            }
            return (T)field.GetValue(obj);
        }

        public static void SetField(this object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (field == null)
            {
                throw new Exception($"Field '{fieldName}' not found on type {obj.GetType().Name}");
            }
            field.SetValue(obj, value);
        }
    }
}
