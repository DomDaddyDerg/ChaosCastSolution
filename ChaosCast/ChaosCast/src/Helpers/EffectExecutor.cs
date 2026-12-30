using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using ChaosCast.Config;
using ChaosCast.Helpers;

namespace ChaosCast.Helpers
{
    /// <summary>
    /// Context object passed to effect handlers containing all necessary references.
    /// </summary>
    public class EffectContext
    {
        public EffectDefinition Effect { get; set; }
        public IServerPlayer TargetPlayer { get; set; }
        public string Viewer { get; set; }
        public ICoreServerAPI Sapi { get; set; }

        /// <summary>
        /// Optional extra data from packet (used for dynamic parameters like teleport coordinates or item codes).
        /// This allows actions to accept runtime parameters that aren't defined in ActionDefinitions.json.
        /// </summary>
        public string ExtraData { get; set; }
    }

    /// <summary>
    /// Executes effects from action definitions. Central dispatcher for data-driven actions.
    /// Registers 30+ effect types that can be composed in JSON to create actions.
    /// </summary>
    public class EffectExecutor
    {
        private ICoreServerAPI sapi;
        private Dictionary<string, Action<EffectContext>> effectHandlers;

        /// <summary>
        /// Initializes the effect executor and registers all effect handlers.
        /// </summary>
        public void Initialize(ICoreServerAPI api)
        {
            sapi = api;
            RegisterEffectHandlers();
            sapi.Logger.Notification("[ChaosCast] EffectExecutor initialized with {0} effect types", effectHandlers.Count);
        }

        /// <summary>
        /// Registers all available effect types with their handler methods.
        /// </summary>
        private void RegisterEffectHandlers()
        {
            effectHandlers = new Dictionary<string, Action<EffectContext>>(StringComparer.OrdinalIgnoreCase)
            {
                // Core 10 effect types (Week 1)
                ["ModifyHealth"] = ExecuteModifyHealth,
                ["ModifyTemporalStability"] = ExecuteModifyTemporalStability,
                ["ModifySaturation"] = ExecuteModifySaturation,
                ["ModifySpeed"] = ExecuteModifySpeed,
                ["DamagePlayer"] = ExecuteDamagePlayer,
                ["PlaySound"] = ExecutePlaySound,
                ["SpawnParticles"] = ExecuteSpawnParticles,
                ["SendChatMessage"] = ExecuteSendChatMessage,
                ["BroadcastMessage"] = ExecuteBroadcastMessage,
                ["SpawnEntity"] = ExecuteSpawnEntity,

                // Advanced 15 effect types (Week 3)
                ["SpawnItemEntity"] = ExecuteSpawnItemEntity,
                ["TeleportPlayer"] = ExecuteTeleportPlayer,
                ["SetWeather"] = ExecuteSetWeather,
                ["SetTime"] = ExecuteSetTime,
                ["ModifyForgeTemperature"] = ExecuteModifyForgeTemperature,
                ["ModifyHeldItemDurability"] = ExecuteModifyHeldItemDurability,
                ["DropHeldItem"] = ExecuteDropHeldItem,
                ["BreakHeldItem"] = ExecuteBreakHeldItem,
                ["PlaceBlock"] = ExecutePlaceBlock,
                ["RemoveBlock"] = ExecuteRemoveBlock,
                ["ExecuteRandomActions"] = ExecuteExecuteRandomActions,
                ["ExecuteActionSequence"] = ExecuteExecuteActionSequence,
                ["ConditionalEffect"] = ExecuteConditionalEffect,
                ["Delay"] = ExecuteDelay,

                // Additional effect types (Option A - Complex Actions)
                ["ModifyTemporalStabilityRadius"] = ExecuteModifyTemporalStabilityRadius,
                ["SpawnItemEntityRandom"] = ExecuteSpawnItemEntityRandom,
                ["SpawnEntityRandom"] = ExecuteSpawnEntityRandom,
                ["SpawnEntityMultipleTypes"] = ExecuteSpawnEntityMultipleTypes,
                ["SpawnFallingBlock"] = ExecuteSpawnFallingBlock
            };
        }

        /// <summary>
        /// Executes all effects from an action definition in sequence.
        /// Must be called from main thread (use sapi.Event.EnqueueMainThreadTask).
        /// Supports extraData parameter injection for dynamic actions (teleport, give, etc.).
        /// </summary>
        public void ExecuteAction(ActionDefinition action, EffectContext baseContext)
        {
            // Parse extraData once if present (for teleport coordinates, give item codes, etc.)
            Dictionary<string, object> extraParams = null;
            if (!string.IsNullOrEmpty(baseContext.ExtraData))
            {
                try
                {
                    extraParams = JsonConvert.DeserializeObject<Dictionary<string, object>>(baseContext.ExtraData);
                }
                catch (Exception ex)
                {
                    sapi.Logger.Warning("[ChaosCast] Failed to parse extraData for action '{0}': {1}", action.ActionId, ex.Message);
                }
            }

            foreach (var effect in action.Effects)
            {
                if (effectHandlers.TryGetValue(effect.Type, out var handler))
                {
                    try
                    {
                        // Merge extraData parameters into effect parameters (extraData overrides JSON)
                        var mergedParams = new Dictionary<string, object>(effect.Parameters);
                        if (extraParams != null)
                        {
                            foreach (var kvp in extraParams)
                            {
                                mergedParams[kvp.Key] = kvp.Value;
                            }
                        }

                        // Create effect with merged parameters
                        var mergedEffect = new EffectDefinition
                        {
                            Type = effect.Type,
                            Parameters = mergedParams
                        };

                        var context = new EffectContext
                        {
                            Effect = mergedEffect,
                            TargetPlayer = baseContext.TargetPlayer,
                            Viewer = baseContext.Viewer,
                            Sapi = sapi,
                            ExtraData = baseContext.ExtraData
                        };
                        handler(context);
                    }
                    catch (Exception ex)
                    {
                        sapi.Logger.Error("[ChaosCast] Effect '{0}' failed in action '{1}': {2}", effect.Type, action.ActionId, ex.Message);
                        sapi.Logger.Error(ex.StackTrace);
                    }
                }
                else
                {
                    sapi.Logger.Warning("[ChaosCast] Unknown effect type '{0}' in action '{1}'", effect.Type, action.ActionId);
                }
            }
        }

        #region Core Effect Type Handlers (Week 1: 10 Essential)

        /// <summary>
        /// ModifyHealth - Add/set player health via WatchedAttributes.
        /// Parameters: amount (double), mode ("add"|"set", default: "add")
        /// </summary>
        private void ExecuteModifyHealth(EffectContext ctx)
        {
            var amount = ctx.Effect.GetParam<double>("amount");
            var mode = ctx.Effect.GetParam<string>("mode", "add");

            var health = ctx.TargetPlayer.Entity.WatchedAttributes.GetTreeAttribute("health");
            if (health == null)
            {
                sapi.Logger.Warning("[ChaosCast] ModifyHealth: Player has no health attribute");
                return;
            }

            var currentHp = health.GetFloat("currenthealth");
            var maxHp = health.GetFloat("maxhealth");

            if (mode == "add")
            {
                health.SetFloat("currenthealth", Math.Clamp(currentHp + (float)amount, 0, maxHp));
            }
            else if (mode == "set")
            {
                health.SetFloat("currenthealth", Math.Clamp((float)amount, 0, maxHp));
            }

            ctx.TargetPlayer.Entity.WatchedAttributes.MarkPathDirty("health");
        }

        /// <summary>
        /// ModifyTemporalStability - Add/set player temporal stability via EntityBehavior.
        /// Parameters: amount (double)
        /// </summary>
        private void ExecuteModifyTemporalStability(EffectContext ctx)
        {
            var amount = ctx.Effect.GetParam<double>("amount");

            var stabilityBehavior = ctx.TargetPlayer.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
            if (stabilityBehavior != null)
            {
                stabilityBehavior.OwnStability += amount;
            }
        }

        /// <summary>
        /// ModifySaturation - Add/set player saturation via WatchedAttributes.
        /// Parameters: amount (double), mode ("add"|"set", default: "add")
        /// </summary>
        private void ExecuteModifySaturation(EffectContext ctx)
        {
            var amount = ctx.Effect.GetParam<double>("amount");
            var mode = ctx.Effect.GetParam<string>("mode", "add");

            var saturation = ctx.TargetPlayer.Entity.WatchedAttributes.GetTreeAttribute("hunger");
            if (saturation == null)
            {
                sapi.Logger.Warning("[ChaosCast] ModifySaturation: Player has no hunger attribute");
                return;
            }

            var currentSat = saturation.GetFloat("currentsaturation");
            var maxSat = saturation.GetFloat("maxsaturation");

            if (mode == "add")
            {
                saturation.SetFloat("currentsaturation", Math.Clamp(currentSat + (float)amount, 0, maxSat));
            }
            else if (mode == "set")
            {
                saturation.SetFloat("currentsaturation", Math.Clamp((float)amount, 0, maxSat));
            }

            ctx.TargetPlayer.Entity.WatchedAttributes.MarkPathDirty("hunger");
        }

        /// <summary>
        /// ModifySpeed - Apply speed multiplier with duration via Stats.
        /// Parameters: multiplier (double), duration (int, seconds)
        /// </summary>
        private void ExecuteModifySpeed(EffectContext ctx)
        {
            var multiplier = ctx.Effect.GetParam<double>("multiplier");
            var duration = ctx.Effect.GetParam<int>("duration", 30);

            var statCode = "walkspeed";
            // Walk speed is the sum of its modifiers on a base of 1, so store the difference from 1
            ctx.TargetPlayer.Entity.Stats.Set(statCode, "streamerbot_speed", (float)(multiplier - 1.0), false);

            // Auto-remove after duration
            sapi.Event.RegisterCallback((dt) =>
            {
                if (ctx.TargetPlayer?.Entity != null)
                {
                    ctx.TargetPlayer.Entity.Stats.Remove(statCode, "streamerbot_speed");
                }
            }, duration * 1000);
        }

        /// <summary>
        /// DamagePlayer - Apply damage via ReceiveDamage().
        /// Parameters: amount (double), damageType (string, default: "Poison")
        /// </summary>
        private void ExecuteDamagePlayer(EffectContext ctx)
        {
            var amount = ctx.Effect.GetParam<double>("amount");
            var damageType = ctx.Effect.GetParam<string>("damageType", "Poison");

            var dmgSource = new DamageSource
            {
                Source = EnumDamageSource.Internal,
                Type = EnumDamageType.Poison
            };

            ctx.TargetPlayer.Entity.ReceiveDamage(dmgSource, (float)amount);
        }

        /// <summary>
        /// PlaySound - Play sound at player/location using existing SoundEffects helper.
        /// Parameters: sound (string), atPlayer (bool, default: true), volume (float, optional), range (float, optional)
        /// </summary>
        private void ExecutePlaySound(EffectContext ctx)
        {
            var sound = ctx.Effect.GetParam<string>("sound");
            var atPlayer = ctx.Effect.GetParam<bool>("atPlayer", true);

            // Optional volume and range overrides
            float? volume = ctx.Effect.HasParam("volume") ? (float?)ctx.Effect.GetParam<double>("volume") : null;
            float? range = ctx.Effect.HasParam("range") ? (float?)ctx.Effect.GetParam<double>("range") : null;

            if (atPlayer)
            {
                SoundEffects.PlayAtPlayer(sound, ctx.TargetPlayer, sapi, volume, range);
            }
            else
            {
                SoundEffects.Play(sound, ctx.TargetPlayer.Entity.Pos.XYZ, sapi, volume, range);
            }
        }

        /// <summary>
        /// SpawnParticles - Spawn particles at player/location using existing ParticleEffects helper.
        /// Parameters: particleType (string), atPlayer (bool, default: true)
        /// </summary>
        private void ExecuteSpawnParticles(EffectContext ctx)
        {
            var particleTypeStr = ctx.Effect.GetParam<string>("particleType");
            var atPlayer = ctx.Effect.GetParam<bool>("atPlayer", true);

            if (Enum.TryParse<ParticleType>(particleTypeStr, true, out var particleType))
            {
                if (atPlayer)
                {
                    ParticleEffects.SpawnAtPlayer(particleType, ctx.TargetPlayer, sapi);
                }
                else
                {
                    ParticleEffects.Spawn(particleType, ctx.TargetPlayer.Entity.Pos.XYZ, sapi);
                }
            }
            else
            {
                sapi.Logger.Warning("[ChaosCast] SpawnParticles: Invalid particle type '{0}'", particleTypeStr);
            }
        }

        /// <summary>
        /// SendChatMessage - Send colored chat message with template variable substitution.
        /// Parameters: message (string), chatType (string, default: "Notification")
        /// Template vars: {viewer}, {target}
        /// </summary>
        private void ExecuteSendChatMessage(EffectContext ctx)
        {
            var message = ctx.Effect.GetParam<string>("message");
            var chatTypeStr = ctx.Effect.GetParam<string>("chatType", "Notification");

            // Template variable substitution
            message = message.Replace("{viewer}", ctx.Viewer);
            message = message.Replace("{target}", ctx.TargetPlayer.PlayerName);

            EnumChatType chatType = EnumChatType.Notification;
            if (Enum.TryParse(chatTypeStr, true, out EnumChatType parsedType))
            {
                chatType = parsedType;
            }

            ctx.TargetPlayer.SendMessage(GlobalConstants.GeneralChatGroup, message, chatType);
        }

        /// <summary>
        /// BroadcastMessage - Send message to all players.
        /// Parameters: message (string), chatType (string, default: "Notification")
        /// Template vars: {viewer}, {target}
        /// </summary>
        private void ExecuteBroadcastMessage(EffectContext ctx)
        {
            var message = ctx.Effect.GetParam<string>("message");
            var chatTypeStr = ctx.Effect.GetParam<string>("chatType", "Notification");

            // Template variable substitution
            message = message.Replace("{viewer}", ctx.Viewer);
            message = message.Replace("{target}", ctx.TargetPlayer.PlayerName);

            EnumChatType chatType = EnumChatType.Notification;
            if (Enum.TryParse(chatTypeStr, true, out EnumChatType parsedType))
            {
                chatType = parsedType;
            }

            sapi.BroadcastMessageToAllGroups(message, chatType);
        }

        /// <summary>
        /// SpawnEntity - Spawn entity by AssetLocation near player.
        /// Parameters: entityCode (string), count (int, default: 1), radius (double, default: 5)
        /// </summary>
        private void ExecuteSpawnEntity(EffectContext ctx)
        {
            var entityCode = ctx.Effect.GetParam<string>("entityCode");
            var count = ctx.Effect.GetParam<int>("count", 1);
            var radius = ctx.Effect.GetParam<double>("radius", 5);

            var entityType = sapi.World.GetEntityType(new AssetLocation(entityCode));
            if (entityType == null)
            {
                ReportUnknownEntity(ctx, entityCode);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                var entity = sapi.World.ClassRegistry.CreateEntity(entityType);
                if (entity != null)
                {
                    // Random position near player
                    var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                    var dist = sapi.World.Rand.NextDouble() * radius;
                    var offsetX = Math.Cos(angle) * dist;
                    var offsetZ = Math.Sin(angle) * dist;

                    var spawnPos = ctx.TargetPlayer.Entity.Pos.XYZ.AddCopy(offsetX, 1, offsetZ);

                    // Find valid ground position
                    var groundY = sapi.World.BlockAccessor.GetRainMapHeightAt((int)spawnPos.X, (int)spawnPos.Z);
                    spawnPos.Y = groundY + 1;

                    entity.ServerPos.SetPos(spawnPos);
                    entity.Pos.SetFrom(entity.ServerPos);

                    sapi.World.SpawnEntity(entity);
                }
            }
        }

        private void ReportUnknownEntity(EffectContext ctx, string entityCode, bool notifyPlayer = true)
        {
            sapi.Logger.Warning("[ChaosCast] {0}: Unknown entity '{1}', so it was not spawned. The code does not exist in this game version or in the installed mods. Correct it in ModConfig/ChaosCast/ActionDefinitions.json.",
                ctx.Effect.Type, entityCode);

            if (notifyPlayer)
            {
                ctx.TargetPlayer.SendMessage(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] Could not spawn '{entityCode}': unknown entity. See the server log.", EnumChatType.CommandError);
            }
        }

        #endregion

        #region Advanced Effect Type Handlers (Week 3: 15 Additional)

        /// <summary>
        /// SpawnItemEntity - Drop items near player.
        /// Parameters: itemCode (string) OR item (string alias), count (int, default: 1), radius (double, default: 5)
        /// Supports "item" parameter for backwards compatibility with give action packets.
        /// </summary>
        private void ExecuteSpawnItemEntity(EffectContext ctx)
        {
            // Support both "itemCode" (JSON) and "item" (extraData from give action)
            var itemCode = ctx.Effect.GetParam<string>("itemCode");
            if (string.IsNullOrEmpty(itemCode))
            {
                itemCode = ctx.Effect.GetParam<string>("item");
            }

            var count = ctx.Effect.GetParam<int>("count", 1);
            var radius = ctx.Effect.GetParam<double>("radius", 5);

            var item = sapi.World.GetItem(new AssetLocation(itemCode));
            var block = sapi.World.GetBlock(new AssetLocation(itemCode));

            if (item == null && block == null)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnItemEntity: Unknown item/block '{0}'", itemCode);
                return;
            }

            var targetPos = ctx.TargetPlayer.Entity.Pos.XYZ;

            for (int i = 0; i < count; i++)
            {
                var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                var dist = sapi.World.Rand.NextDouble() * radius;
                var offsetX = Math.Cos(angle) * dist;
                var offsetZ = Math.Sin(angle) * dist;
                var spawnPos = targetPos.AddCopy(offsetX, 1, offsetZ);

                Vintagestory.API.Common.ItemStack stack;
                if (item != null)
                {
                    stack = new Vintagestory.API.Common.ItemStack(item, 1);
                }
                else
                {
                    stack = new Vintagestory.API.Common.ItemStack(block, 1);
                }

                sapi.World.SpawnItemEntity(stack, spawnPos);
            }
        }

        /// <summary>
        /// TeleportPlayer - Move player to coordinates or random location.
        /// Parameters: x (double), y (double), z (double) OR random (bool), randomRadius (double, default: 100)
        /// </summary>
        private void ExecuteTeleportPlayer(EffectContext ctx)
        {
            var random = ctx.Effect.GetParam<bool>("random", false);

            if (random)
            {
                var randomRadius = ctx.Effect.GetParam<double>("randomRadius", 100);
                var originPos = ctx.TargetPlayer.Entity.Pos.XYZ;

                var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                var distance = randomRadius * (0.3 + sapi.World.Rand.NextDouble() * 0.7);
                var newX = originPos.X + Math.Cos(angle) * distance;
                var newZ = originPos.Z + Math.Sin(angle) * distance;

                int surfaceY = sapi.World.BlockAccessor.GetRainMapHeightAt((int)newX, (int)newZ);
                if (surfaceY <= 0) surfaceY = (int)originPos.Y;
                double newY = surfaceY + 1;

                ctx.TargetPlayer.Entity.TeleportToDouble(newX, newY, newZ);
            }
            else
            {
                var x = ctx.Effect.GetParam<double>("x");
                var y = ctx.Effect.GetParam<double>("y");
                var z = ctx.Effect.GetParam<double>("z");

                if (double.IsNaN(x) || double.IsNaN(y) || double.IsNaN(z))
                {
                    sapi.Logger.Warning("[ChaosCast] TeleportPlayer: Missing coordinates");
                    return;
                }

                // Validate destination
                var groundY = sapi.World.BlockAccessor.GetRainMapHeightAt((int)x, (int)z);
                if (groundY > 0 && Math.Abs(y - groundY) > 10)
                {
                    y = groundY + 1;
                }

                ctx.TargetPlayer.Entity.TeleportToDouble(x, y, z);
            }
        }

        /// <summary>
        /// SetWeather - Change weather via reflection (version-safe).
        /// Parameters: weatherType (string: "clear", "rain", "storm")
        /// </summary>
        private void ExecuteSetWeather(EffectContext ctx)
        {
            var weatherType = ctx.Effect.GetParam<string>("weatherType", "rain");

            try
            {
                var weatherSystemType = sapi.ModLoader.GetModSystem("Vintagestory.ServerMods.WorldGeneration.WeatherSystemServer")?.GetType();
                if (weatherSystemType == null)
                {
                    sapi.Logger.Warning("[ChaosCast] SetWeather: WeatherSystemServer not found");
                    return;
                }

                var weatherSystem = sapi.ModLoader.GetModSystem("Vintagestory.ServerMods.WorldGeneration.WeatherSystemServer");
                var simField = weatherSystemType.GetField("weatherSimByMapRegion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (simField == null)
                {
                    sapi.Logger.Warning("[ChaosCast] SetWeather: Cannot access weather simulation");
                    return;
                }

                var weatherData = simField.GetValue(weatherSystem) as System.Collections.IDictionary;
                if (weatherData != null)
                {
                    foreach (System.Collections.DictionaryEntry entry in weatherData)
                    {
                        var sim = entry.Value;
                        var simType = sim.GetType();

                        switch (weatherType.ToLower())
                        {
                            case "clear":
                                simType.GetField("curWeatherEvent", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.SetValue(sim, null);
                                break;
                            case "rain":
                            case "storm":
                                // Set precipitation and wind values via reflection
                                var newPrecType = simType.GetField("NewWePattern", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                                if (newPrecType != null)
                                {
                                    var pattern = newPrecType.GetValue(sim);
                                    if (pattern != null)
                                    {
                                        var patternType = pattern.GetType();
                                        patternType.GetProperty("State")?.SetValue(pattern, weatherType == "storm" ? 1.0 : 0.5);
                                    }
                                }
                                break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sapi.Logger.Warning("[ChaosCast] SetWeather failed (version mismatch?): {0}", ex.Message);
            }
        }

        /// <summary>
        /// SetTime - Change world time via Calendar.
        /// Parameters: hour (double, 0-24) OR timeOfDay (string: "dawn", "noon", "dusk", "midnight")
        /// </summary>
        private void ExecuteSetTime(EffectContext ctx)
        {
            var hour = ctx.Effect.GetParam<double>("hour", double.NaN);
            var timeOfDay = ctx.Effect.GetParam<string>("timeOfDay", "");

            double targetHour = hour;

            if (!string.IsNullOrEmpty(timeOfDay))
            {
                switch (timeOfDay.ToLower())
                {
                    case "dawn":
                    case "sunrise":
                        targetHour = 6.0;
                        break;
                    case "noon":
                    case "day":
                        targetHour = 12.0;
                        break;
                    case "dusk":
                    case "sunset":
                        targetHour = 18.0;
                        break;
                    case "midnight":
                    case "night":
                        targetHour = 0.0;
                        break;
                }
            }

            if (double.IsNaN(targetHour))
            {
                sapi.Logger.Warning("[ChaosCast] SetTime: No valid time specified");
                return;
            }

            var calendar = sapi.World.Calendar;
            double currentHour = calendar.HourOfDay;
            double hourDiff = targetHour - currentHour;

            if (hourDiff < 0) hourDiff += calendar.HoursPerDay;

            calendar.Add((float)hourDiff);
        }

        /// <summary>
        /// ModifyForgeTemperature - Find nearby forge and change temperature.
        /// Parameters: amount (float), mode ("add"|"optimal", default: "add"), searchRadius (double, default: 5)
        /// Mode "optimal" sets forge to ideal temperature for smithing (1100°C)
        /// </summary>
        private void ExecuteModifyForgeTemperature(EffectContext ctx)
        {
            var mode = ctx.Effect.GetParam<string>("mode", "add");
            var searchRadius = ctx.Effect.GetParam<double>("searchRadius", 5);

            var playerPos = ctx.TargetPlayer.Entity.Pos.AsBlockPos;
            Vintagestory.GameContent.BlockEntityFirepit nearestForge = null;
            double nearestDist = double.MaxValue;

            sapi.World.BlockAccessor.WalkBlocks(
                playerPos.AddCopy(-(int)searchRadius, -(int)searchRadius, -(int)searchRadius),
                playerPos.AddCopy((int)searchRadius, (int)searchRadius, (int)searchRadius),
                (block, x, y, z) =>
                {
                    var pos = new BlockPos(x, y, z);
                    var be = sapi.World.BlockAccessor.GetBlockEntity(pos);
                    if (be is Vintagestory.GameContent.BlockEntityFirepit forge)
                    {
                        double dist = playerPos.DistanceTo(pos);
                        if (dist < nearestDist)
                        {
                            nearestDist = dist;
                            nearestForge = forge;
                        }
                    }
                });

            if (nearestForge != null)
            {
                var tempField = nearestForge.GetType().GetField("furnaceTemperature", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (tempField != null)
                {
                    float newTemp = 0;

                    if (mode.Equals("optimal", StringComparison.OrdinalIgnoreCase))
                    {
                        // Set to optimal smithing temperature (1100°C - perfect for most metalworking)
                        newTemp = 1100f;
                        sapi.Logger.Debug("[ChaosCast] ModifyForgeTemperature: Setting forge to optimal temperature (1100°C)");
                    }
                    else
                    {
                        // Default "add" mode
                        var amount = ctx.Effect.GetParam<float>("amount");
                        float currentTemp = (float)tempField.GetValue(nearestForge);
                        newTemp = Math.Max(0, currentTemp + amount);
                    }

                    tempField.SetValue(nearestForge, newTemp);
                    nearestForge.MarkDirty(true);
                }
            }
            else
            {
                sapi.Logger.Debug("[ChaosCast] ModifyForgeTemperature: No forge found within {0} blocks", searchRadius);
            }
        }

        /// <summary>
        /// ModifyHeldItemDurability - Damage or repair held item.
        /// Parameters: amount (int), mode ("add"|"set", default: "add")
        /// </summary>
        private void ExecuteModifyHeldItemDurability(EffectContext ctx)
        {
            var amount = ctx.Effect.GetParam<int>("amount");
            var mode = ctx.Effect.GetParam<string>("mode", "add");

            var activeSlot = ctx.TargetPlayer.InventoryManager.ActiveHotbarSlot;
            if (activeSlot == null || activeSlot.Empty)
            {
                sapi.Logger.Debug("[ChaosCast] ModifyHeldItemDurability: Player not holding an item");
                return;
            }

            var itemstack = activeSlot.Itemstack;
            if (itemstack?.Collectible == null || itemstack.Collectible.GetMaxDurability(itemstack) <= 0)
            {
                sapi.Logger.Debug("[ChaosCast] ModifyHeldItemDurability: Item has no durability");
                return;
            }

            int currentDurability = itemstack.Collectible.GetRemainingDurability(itemstack);
            int maxDurability = itemstack.Collectible.GetMaxDurability(itemstack);

            if (mode == "add")
            {
                int newDurability = Math.Clamp(currentDurability + amount, 0, maxDurability);
                itemstack.Attributes.SetInt("durability", newDurability);
            }
            else if (mode == "set")
            {
                int clamped = Math.Clamp(amount, 0, maxDurability);
                itemstack.Attributes.SetInt("durability", clamped);
            }

            activeSlot.MarkDirty();
        }

        /// <summary>
        /// DropHeldItem - Disarm player (drop active item).
        /// Parameters: none
        /// </summary>
        private void ExecuteDropHeldItem(EffectContext ctx)
        {
            var activeSlot = ctx.TargetPlayer.InventoryManager.ActiveHotbarSlot;
            if (activeSlot == null || activeSlot.Empty)
            {
                sapi.Logger.Debug("[ChaosCast] DropHeldItem: Player not holding an item");
                return;
            }

            var itemstack = activeSlot.TakeOut(1);
            if (itemstack != null)
            {
                sapi.World.SpawnItemEntity(itemstack, ctx.TargetPlayer.Entity.Pos.XYZ.AddCopy(0, 0.5, 0));
                activeSlot.MarkDirty();
            }
        }

        /// <summary>
        /// BreakHeldItem - Destroy held item with chance.
        /// Parameters: chance (double, 0-1, default: 0.4)
        /// </summary>
        private void ExecuteBreakHeldItem(EffectContext ctx)
        {
            var chance = ctx.Effect.GetParam<double>("chance", 0.4);

            if (sapi.World.Rand.NextDouble() > chance)
            {
                sapi.Logger.Debug("[ChaosCast] BreakHeldItem: Chance failed ({0})", chance);
                return;
            }

            var activeSlot = ctx.TargetPlayer.InventoryManager.ActiveHotbarSlot;
            if (activeSlot == null || activeSlot.Empty)
            {
                sapi.Logger.Debug("[ChaosCast] BreakHeldItem: Player not holding an item");
                return;
            }

            activeSlot.TakeOutWhole();
            activeSlot.MarkDirty();
        }

        /// <summary>
        /// PlaceBlock - Place block at position.
        /// Parameters: blockCode (string), x (int), y (int), z (int) OR offsetX (int), offsetY (int), offsetZ (int)
        /// </summary>
        private void ExecutePlaceBlock(EffectContext ctx)
        {
            var blockCode = ctx.Effect.GetParam<string>("blockCode");

            var block = sapi.World.GetBlock(new AssetLocation(blockCode));
            if (block == null)
            {
                sapi.Logger.Warning("[ChaosCast] PlaceBlock: Unknown block '{0}'", blockCode);
                return;
            }

            int x, y, z;

            if (ctx.Effect.HasParam("x"))
            {
                x = ctx.Effect.GetParam<int>("x");
                y = ctx.Effect.GetParam<int>("y");
                z = ctx.Effect.GetParam<int>("z");
            }
            else
            {
                var offsetX = ctx.Effect.GetParam<int>("offsetX", 0);
                var offsetY = ctx.Effect.GetParam<int>("offsetY", 1);
                var offsetZ = ctx.Effect.GetParam<int>("offsetZ", 0);

                var playerPos = ctx.TargetPlayer.Entity.Pos.AsBlockPos;
                x = playerPos.X + offsetX;
                y = playerPos.Y + offsetY;
                z = playerPos.Z + offsetZ;
            }

            var pos = new BlockPos(x, y, z);
            sapi.World.BlockAccessor.SetBlock(block.Id, pos);
            sapi.World.BlockAccessor.MarkBlockDirty(pos);
        }

        /// <summary>
        /// RemoveBlock - Remove block at position.
        /// Parameters: x (int), y (int), z (int) OR offsetX (int), offsetY (int), offsetZ (int)
        /// </summary>
        private void ExecuteRemoveBlock(EffectContext ctx)
        {
            int x, y, z;

            if (ctx.Effect.HasParam("x"))
            {
                x = ctx.Effect.GetParam<int>("x");
                y = ctx.Effect.GetParam<int>("y");
                z = ctx.Effect.GetParam<int>("z");
            }
            else
            {
                var offsetX = ctx.Effect.GetParam<int>("offsetX", 0);
                var offsetY = ctx.Effect.GetParam<int>("offsetY", 1);
                var offsetZ = ctx.Effect.GetParam<int>("offsetZ", 0);

                var playerPos = ctx.TargetPlayer.Entity.Pos.AsBlockPos;
                x = playerPos.X + offsetX;
                y = playerPos.Y + offsetY;
                z = playerPos.Z + offsetZ;
            }

            var pos = new BlockPos(x, y, z);
            sapi.World.BlockAccessor.SetBlock(0, pos);
            sapi.World.BlockAccessor.MarkBlockDirty(pos);
        }

        /// <summary>
        /// ExecuteRandomActions - Pick N random actions from pool (for chaos/blessing).
        /// Parameters: actionPool (string[]), count (int, default: 3)
        /// Note: This requires access to the parent action executor - not fully implemented yet
        /// </summary>
        private void ExecuteExecuteRandomActions(EffectContext ctx)
        {
            sapi.Logger.Warning("[ChaosCast] ExecuteRandomActions: Not yet implemented (requires action executor reference)");
            // This would need to call back to the ModSystem's ExecuteAction method
            // For now, this is a placeholder
        }

        /// <summary>
        /// ExecuteActionSequence - Execute list of actions with delays (for chains).
        /// Parameters: actions (string[]), delay (int, milliseconds between actions, default: 1000)
        /// Note: This requires access to the parent action executor - not fully implemented yet
        /// </summary>
        private void ExecuteExecuteActionSequence(EffectContext ctx)
        {
            sapi.Logger.Warning("[ChaosCast] ExecuteActionSequence: Not yet implemented (requires action executor reference)");
            // This would need to call back to the ModSystem's ExecuteAction method
            // For now, this is a placeholder
        }

        /// <summary>
        /// ConditionalEffect - Execute effect only if condition met.
        /// Parameters: condition (string), threshold (double), trueEffect (object), falseEffect (object, optional)
        /// Conditions: "health_below", "health_above", "stability_below", "stability_above", "time_day", "time_night", "chance"
        /// Supports nested effect execution
        /// </summary>
        private void ExecuteConditionalEffect(EffectContext ctx)
        {
            var condition = ctx.Effect.GetParam<string>("condition");

            bool conditionMet = false;

            switch (condition?.ToLower())
            {
                case "health_below":
                    var healthThreshold = ctx.Effect.GetParam<double>("threshold", 10);
                    var health = ctx.TargetPlayer.Entity.WatchedAttributes.GetTreeAttribute("health");
                    if (health != null)
                    {
                        conditionMet = health.GetFloat("currenthealth") < healthThreshold;
                    }
                    break;

                case "health_above":
                    var healthThresholdAbove = ctx.Effect.GetParam<double>("threshold", 10);
                    var healthAbove = ctx.TargetPlayer.Entity.WatchedAttributes.GetTreeAttribute("health");
                    if (healthAbove != null)
                    {
                        conditionMet = healthAbove.GetFloat("currenthealth") > healthThresholdAbove;
                    }
                    break;

                case "stability_below":
                    var stabilityThreshold = ctx.Effect.GetParam<double>("threshold", 0.5);
                    var stabilityBehavior = ctx.TargetPlayer.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                    if (stabilityBehavior != null)
                    {
                        conditionMet = stabilityBehavior.OwnStability < stabilityThreshold;
                    }
                    break;

                case "stability_above":
                    var stabilityThresholdAbove = ctx.Effect.GetParam<double>("threshold", 0.5);
                    var stabilityBehaviorAbove = ctx.TargetPlayer.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                    if (stabilityBehaviorAbove != null)
                    {
                        conditionMet = stabilityBehaviorAbove.OwnStability > stabilityThresholdAbove;
                    }
                    break;

                case "time_day":
                    conditionMet = sapi.World.Calendar.HourOfDay >= 6 && sapi.World.Calendar.HourOfDay < 18;
                    break;

                case "time_night":
                    conditionMet = sapi.World.Calendar.HourOfDay < 6 || sapi.World.Calendar.HourOfDay >= 18;
                    break;

                case "chance":
                    var chanceValue = ctx.Effect.GetParam<double>("chance", 0.5);
                    conditionMet = sapi.World.Rand.NextDouble() < chanceValue;
                    break;

                default:
                    sapi.Logger.Warning("[ChaosCast] ConditionalEffect: Unknown condition '{0}'", condition);
                    break;
            }

            // Execute the appropriate nested effect based on condition result
            var effectToExecute = conditionMet 
                ? ctx.Effect.GetParam<object>("trueEffect") 
                : ctx.Effect.GetParam<object>("falseEffect");

            if (effectToExecute != null)
            {
                // Parse the nested effect object and execute it
                try
                {
                    // The effect is stored as a Dictionary when parsed from JSON
                    if (effectToExecute is Dictionary<string, object> effectDict)
                    {
                        // Convert dictionary to EffectDefinition
                        var nestedEffect = new EffectDefinition
                        {
                            Type = effectDict.ContainsKey("Type") ? effectDict["Type"]?.ToString() : "Unknown",
                            Parameters = effectDict.ContainsKey("Parameters") && effectDict["Parameters"] is Dictionary<string, object> paramDict
                                ? paramDict
                                : new Dictionary<string, object>()
                        };

                        // Create a new context for the nested effect
                        var nestedContext = new EffectContext
                        {
                            Effect = nestedEffect,
                            TargetPlayer = ctx.TargetPlayer,
                            Viewer = ctx.Viewer,
                            Sapi = ctx.Sapi
                        };

                        // Execute the nested effect
                        if (effectHandlers.TryGetValue(nestedEffect.Type, out var handler))
                        {
                            handler(nestedContext);
                            sapi.Logger.Debug("[ChaosCast] ConditionalEffect: Executed {0} effect (condition: {1}, result: {2})", 
                                nestedEffect.Type, condition, conditionMet);
                        }
                        else
                        {
                            sapi.Logger.Warning("[ChaosCast] ConditionalEffect: Unknown nested effect type '{0}'", nestedEffect.Type);
                        }
                    }
                }
                catch (Exception ex)
                {
                    sapi.Logger.Error("[ChaosCast] ConditionalEffect: Error executing nested effect - {0}", ex.Message);
                }
            }
            else
            {
                sapi.Logger.Debug("[ChaosCast] ConditionalEffect: Condition '{0}' evaluated to {1}, but no {2}Effect defined", 
                    condition, conditionMet, conditionMet ? "true" : "false");
            }
        }

        /// <summary>
        /// Delay - Wait before next effect.
        /// Parameters: duration (int, milliseconds)
        /// Note: This doesn't actually pause execution - effects run synchronously
        /// For true delays, actions need to be split into separate ExecuteAction calls
        /// </summary>
        private void ExecuteDelay(EffectContext ctx)
        {
            var duration = ctx.Effect.GetParam<int>("duration", 1000);
            sapi.Logger.Debug("[ChaosCast] Delay effect: {0}ms (note: runs synchronously, not async)", duration);
            // Actual implementation would need to use RegisterCallback for async delays
            // For now, this is just a marker
        }

        #endregion

        #region Additional Effect Types (Option A - Complex Actions)

        /// <summary>
        /// ModifyTemporalStabilityRadius - AoE temporal stability modification.
        /// Parameters: amount (double), radius (double, default: 20)
        /// </summary>
        private void ExecuteModifyTemporalStabilityRadius(EffectContext ctx)
        {
            var amount = ctx.Effect.GetParam<double>("amount");
            var radius = ctx.Effect.GetParam<double>("radius", 20);

            var targetPos = ctx.TargetPlayer.Entity.Pos.XYZ;
            int affectedCount = 0;

            foreach (var player in sapi.World.AllOnlinePlayers)
            {
                if (player is IServerPlayer serverPlayer && serverPlayer.Entity != null)
                {
                    double distance = serverPlayer.Entity.Pos.XYZ.DistanceTo(targetPos);
                    if (distance <= radius)
                    {
                        var stabilityBehavior = serverPlayer.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
                        if (stabilityBehavior != null)
                        {
                            stabilityBehavior.OwnStability += amount;
                            affectedCount++;
                        }
                    }
                }
            }

            sapi.Logger.Debug("[ChaosCast] ModifyTemporalStabilityRadius: Affected {0} players within {1} blocks", affectedCount, radius);
        }

        /// <summary>
        /// SpawnItemEntityRandom - Spawn random item from pool.
        /// Parameters: itemPool (string[]), count (int, default: 1), radius (double, default: 5)
        /// </summary>
        private void ExecuteSpawnItemEntityRandom(EffectContext ctx)
        {
            var itemPoolParam = ctx.Effect.GetParam<object>("itemPool");
            var count = ctx.Effect.GetParam<int>("count", 1);
            var radius = ctx.Effect.GetParam<double>("radius", 5);

            if (itemPoolParam == null)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnItemEntityRandom: itemPool is null");
                return;
            }

            // Handle both JSON arrays and string arrays
            string[] itemPool;
            if (itemPoolParam is Newtonsoft.Json.Linq.JArray jArray)
            {
                itemPool = jArray.ToObject<string[]>();
            }
            else if (itemPoolParam is string[] strArray)
            {
                itemPool = strArray;
            }
            else
            {
                sapi.Logger.Warning("[ChaosCast] SpawnItemEntityRandom: itemPool is not an array");
                return;
            }

            if (itemPool == null || itemPool.Length == 0)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnItemEntityRandom: itemPool is empty");
                return;
            }

            var targetPos = ctx.TargetPlayer.Entity.Pos.XYZ;

            for (int i = 0; i < count; i++)
            {
                string randomItem = itemPool[sapi.World.Rand.Next(itemPool.Length)];

                var item = sapi.World.GetItem(new AssetLocation(randomItem));
                var block = sapi.World.GetBlock(new AssetLocation(randomItem));

                if (item == null && block == null)
                {
                    sapi.Logger.Warning("[ChaosCast] SpawnItemEntityRandom: Unknown item/block '{0}'", randomItem);
                    continue;
                }

                var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                var dist = sapi.World.Rand.NextDouble() * radius;
                var offsetX = Math.Cos(angle) * dist;
                var offsetZ = Math.Sin(angle) * dist;
                var spawnPos = targetPos.AddCopy(offsetX, 1, offsetZ);

                Vintagestory.API.Common.ItemStack stack;
                if (item != null)
                {
                    stack = new Vintagestory.API.Common.ItemStack(item, 1);
                }
                else
                {
                    stack = new Vintagestory.API.Common.ItemStack(block, 1);
                }

                sapi.World.SpawnItemEntity(stack, spawnPos);
            }
        }

        /// <summary>
        /// SpawnEntityRandom - Spawn random entity from pool.
        /// Parameters: entityPool (string[]), count (int, default: 1), radius (double, default: 5)
        /// </summary>
        private void ExecuteSpawnEntityRandom(EffectContext ctx)
        {
            var entityPoolParam = ctx.Effect.GetParam<object>("entityPool");
            var count = ctx.Effect.GetParam<int>("count", 1);
            var radius = ctx.Effect.GetParam<double>("radius", 5);

            if (entityPoolParam == null)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnEntityRandom: entityPool is null");
                return;
            }

            // Handle both JSON arrays and string arrays
            string[] entityPool;
            if (entityPoolParam is Newtonsoft.Json.Linq.JArray jArray)
            {
                entityPool = jArray.ToObject<string[]>();
            }
            else if (entityPoolParam is string[] strArray)
            {
                entityPool = strArray;
            }
            else
            {
                sapi.Logger.Warning("[ChaosCast] SpawnEntityRandom: entityPool is not an array");
                return;
            }

            if (entityPool == null || entityPool.Length == 0)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnEntityRandom: entityPool is empty");
                return;
            }

            for (int i = 0; i < count; i++)
            {
                string randomEntity = entityPool[sapi.World.Rand.Next(entityPool.Length)];

                var entityType = sapi.World.GetEntityType(new AssetLocation(randomEntity));
                if (entityType == null)
                {
                    ReportUnknownEntity(ctx, randomEntity, notifyPlayer: false);
                    continue;
                }

                var entity = sapi.World.ClassRegistry.CreateEntity(entityType);
                if (entity != null)
                {
                    var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                    var dist = sapi.World.Rand.NextDouble() * radius;
                    var offsetX = Math.Cos(angle) * dist;
                    var offsetZ = Math.Sin(angle) * dist;

                    var spawnPos = ctx.TargetPlayer.Entity.Pos.XYZ.AddCopy(offsetX, 1, offsetZ);

                    var groundY = sapi.World.BlockAccessor.GetRainMapHeightAt((int)spawnPos.X, (int)spawnPos.Z);
                    spawnPos.Y = groundY + 1;

                    entity.ServerPos.SetPos(spawnPos);
                    entity.Pos.SetFrom(entity.ServerPos);

                    sapi.World.SpawnEntity(entity);
                }
            }
        }

        /// <summary>
        /// SpawnEntityMultipleTypes - Spawn multiple different entity types.
        /// Parameters: entityTypes (string[]), countsPerType (int[], optional - defaults to 1 each)
        /// </summary>
        private void ExecuteSpawnEntityMultipleTypes(EffectContext ctx)
        {
            var entityTypesParam = ctx.Effect.GetParam<object>("entityTypes");
            var countsPerTypeParam = ctx.Effect.GetParam<object>("countsPerType");
            var radius = ctx.Effect.GetParam<double>("radius", 5);

            if (entityTypesParam == null)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnEntityMultipleTypes: entityTypes is null");
                return;
            }

            // Handle JSON arrays
            string[] entityTypes;
            if (entityTypesParam is Newtonsoft.Json.Linq.JArray jArray)
            {
                entityTypes = jArray.ToObject<string[]>();
            }
            else if (entityTypesParam is string[] strArray)
            {
                entityTypes = strArray;
            }
            else
            {
                sapi.Logger.Warning("[ChaosCast] SpawnEntityMultipleTypes: entityTypes is not an array");
                return;
            }

            int[] countsPerType = null;
            if (countsPerTypeParam != null)
            {
                if (countsPerTypeParam is Newtonsoft.Json.Linq.JArray jCountArray)
                {
                    countsPerType = jCountArray.ToObject<int[]>();
                }
                else if (countsPerTypeParam is int[] intArray)
                {
                    countsPerType = intArray;
                }
            }

            // Default to 1 of each type if not specified
            if (countsPerType == null)
            {
                countsPerType = new int[entityTypes.Length];
                for (int i = 0; i < entityTypes.Length; i++)
                    countsPerType[i] = 1;
            }

            if (entityTypes.Length != countsPerType.Length)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnEntityMultipleTypes: entityTypes and countsPerType length mismatch");
                return;
            }

            for (int typeIndex = 0; typeIndex < entityTypes.Length; typeIndex++)
            {
                string entityCode = entityTypes[typeIndex];
                int count = countsPerType[typeIndex];

                var entityType = sapi.World.GetEntityType(new AssetLocation(entityCode));
                if (entityType == null)
                {
                    ReportUnknownEntity(ctx, entityCode);
                    continue;
                }

                for (int i = 0; i < count; i++)
                {
                    var entity = sapi.World.ClassRegistry.CreateEntity(entityType);
                    if (entity != null)
                    {
                        var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                        var dist = sapi.World.Rand.NextDouble() * radius;
                        var offsetX = Math.Cos(angle) * dist;
                        var offsetZ = Math.Sin(angle) * dist;

                        var spawnPos = ctx.TargetPlayer.Entity.Pos.XYZ.AddCopy(offsetX, 1, offsetZ);

                        var groundY = sapi.World.BlockAccessor.GetRainMapHeightAt((int)spawnPos.X, (int)spawnPos.Z);
                        spawnPos.Y = groundY + 1;

                        entity.ServerPos.SetPos(spawnPos);
                        entity.Pos.SetFrom(entity.ServerPos);

                        sapi.World.SpawnEntity(entity);
                    }
                }
            }
        }

        /// <summary>
        /// SpawnFallingBlock - Spawn falling block at position (for earthquake debris).
        /// Parameters: blockCode (string), count (int, default: 1), radius (double, default: 10), heightOffset (double, default: 3)
        /// </summary>
        private void ExecuteSpawnFallingBlock(EffectContext ctx)
        {
            var blockCode = ctx.Effect.GetParam<string>("blockCode");
            var count = ctx.Effect.GetParam<int>("count", 1);
            var radius = ctx.Effect.GetParam<double>("radius", 10);
            var heightOffset = ctx.Effect.GetParam<double>("heightOffset", 3);

            var block = sapi.World.GetBlock(new AssetLocation(blockCode));
            if (block == null)
            {
                sapi.Logger.Warning("[ChaosCast] SpawnFallingBlock: Unknown block '{0}'", blockCode);
                return;
            }

            var targetPos = ctx.TargetPlayer.Entity.Pos.XYZ;

            for (int i = 0; i < count; i++)
            {
                var angle = sapi.World.Rand.NextDouble() * Math.PI * 2;
                var dist = sapi.World.Rand.NextDouble() * radius;
                var offsetX = Math.Cos(angle) * dist;
                var offsetZ = Math.Sin(angle) * dist;
                var spawnPos = targetPos.AddCopy(offsetX, heightOffset + sapi.World.Rand.NextDouble() * 2, offsetZ);

                // Spawn as item entity (falling effect)
                var stack = new Vintagestory.API.Common.ItemStack(block, 1);
                sapi.World.SpawnItemEntity(stack, spawnPos);
            }
        }

        #endregion

    }
}
