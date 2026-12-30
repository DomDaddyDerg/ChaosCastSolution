using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using ChaosCast.Helpers;

namespace ChaosCast.Helpers
{
    public enum KarmaTier
    {
        VoidTouched,
        Corrupted,
        Unsettled,
        Neutral,
        Blessed,
        Radiant,
        Ascended
    }

    public class KarmaManager
    {
        private const string SaveKey = "twitchvs_karma";
        private const string KarmaSpeedStat = "karma_speed";
        private const string KarmaSlowStat = "karma_slow";

        private readonly Dictionary<string, int> karmaData = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, KarmaTier> previousTiers = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> drifterSpawnCounters = new(StringComparer.OrdinalIgnoreCase);

        private ChaosCastConfig config;
        private ICoreServerAPI sapi;

        public void Initialize(ICoreServerAPI serverApi, ChaosCastConfig cfg)
        {
            sapi = serverApi;
            config = cfg;
            LoadFromWorld();
        }

        public void UpdateConfig(ChaosCastConfig cfg)
        {
            config = cfg;
            if (!config.Karma.EnableKarma)
            {
                foreach (string name in karmaData.Keys)
                    RemoveKarmaStats(name);
            }
        }

        public int AddKarma(string playerName, int amount)
        {
            if (string.IsNullOrWhiteSpace(playerName)) return 0;

            karmaData.TryGetValue(playerName, out int current);
            int newValue = current + amount;
            karmaData[playerName] = newValue;

            return newValue;
        }

        public int GetKarma(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName)) return 0;
            karmaData.TryGetValue(playerName, out int value);
            return value;
        }

        public KarmaTier GetTier(string playerName)
        {
            return GetTierForValue(GetKarma(playerName));
        }

        public KarmaTier GetTierForValue(int karma)
        {
            if (karma <= config.Karma.KarmaDarkTier3) return KarmaTier.VoidTouched;
            if (karma <= config.Karma.KarmaDarkTier2) return KarmaTier.Corrupted;
            if (karma <= config.Karma.KarmaDarkTier1) return KarmaTier.Unsettled;
            if (karma >= config.Karma.KarmaLightTier3) return KarmaTier.Ascended;
            if (karma >= config.Karma.KarmaLightTier2) return KarmaTier.Radiant;
            if (karma >= config.Karma.KarmaLightTier1) return KarmaTier.Blessed;
            return KarmaTier.Neutral;
        }

        public int GetKarmaWeight(string actionId)
        {
            if (config.Karma.KarmaActionWeights != null &&
                config.Karma.KarmaActionWeights.TryGetValue(actionId, out int weight))
            {
                return weight;
            }
            return 0;
        }

        public void ResetKarma(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName)) return;
            karmaData.Remove(playerName);
            previousTiers.Remove(playerName);
            drifterSpawnCounters.Remove(playerName);
            RemoveKarmaStats(playerName);
        }

        public void ResetAll()
        {
            foreach (string name in karmaData.Keys.ToList())
                RemoveKarmaStats(name);

            karmaData.Clear();
            previousTiers.Clear();
            drifterSpawnCounters.Clear();
        }

        public static string GetTierDisplayName(KarmaTier tier)
        {
            return tier switch
            {
                KarmaTier.VoidTouched => "Void-Touched",
                KarmaTier.Corrupted => "Corrupted",
                KarmaTier.Unsettled => "Unsettled",
                KarmaTier.Neutral => "Neutral",
                KarmaTier.Blessed => "Blessed",
                KarmaTier.Radiant => "Radiant",
                KarmaTier.Ascended => "Ascended",
                _ => "Unknown"
            };
        }

        public static string GetTierEffects(KarmaTier tier)
        {
            return tier switch
            {
                KarmaTier.VoidTouched => "−30% spd · drain · drifter spawns",
                KarmaTier.Corrupted => "−15% spd · stability drain",
                KarmaTier.Unsettled => "Stability drain · void particles",
                KarmaTier.Blessed => "Passive regen · astral glow",
                KarmaTier.Radiant => "+15% spd · stability · regen",
                KarmaTier.Ascended => "+30% spd · stability · regen · food",
                _ => ""
            };
        }

        public bool CheckTierTransition(string playerName, out KarmaTier oldTier, out KarmaTier newTier)
        {
            newTier = GetTier(playerName);
            previousTiers.TryGetValue(playerName, out oldTier);

            if (oldTier != newTier)
            {
                previousTiers[playerName] = newTier;
                return true;
            }
            return false;
        }

        public void ApplyKarmaEffects()
        {
            if (sapi == null) return;

            foreach (var kvp in karmaData)
            {
                string playerName = kvp.Key;
                int karma = kvp.Value;
                KarmaTier tier = GetTierForValue(karma);

                IServerPlayer player = FindOnlinePlayer(playerName);
                if (player?.Entity == null) continue;

                try
                {
                    switch (tier)
                    {
                        case KarmaTier.VoidTouched:
                            ApplyDarkT3Effects(player, playerName);
                            break;
                        case KarmaTier.Corrupted:
                            ApplyDarkT2Effects(player);
                            break;
                        case KarmaTier.Unsettled:
                            ApplyDarkT1Effects(player);
                            break;
                        case KarmaTier.Ascended:
                            ApplyLightT3Effects(player);
                            break;
                        case KarmaTier.Radiant:
                            ApplyLightT2Effects(player);
                            break;
                        case KarmaTier.Blessed:
                            ApplyLightT1Effects(player);
                            break;
                        case KarmaTier.Neutral:
                            RemoveKarmaStatsForPlayer(player);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    sapi.Logger.Error("[ChaosCast] Error applying karma effects to {0}: {1}", playerName, ex.Message);
                }
            }
        }

        private void ApplyDarkT1Effects(IServerPlayer player)
        {
            RemoveKarmaStatsForPlayer(player);
            ParticleEffects.SpawnAtPlayer(ParticleType.Void, player, sapi);
            TemporalStabilityHelper.DrainStability(player, 0.02, sapi);
        }

        private void ApplyDarkT2Effects(IServerPlayer player)
        {
            ApplyDarkT1Effects(player);
            player.Entity.Stats.Set("walkspeed", KarmaSlowStat, -(1.0f - 0.85f), false);
        }

        private void ApplyDarkT3Effects(IServerPlayer player, string playerName)
        {
            RemoveKarmaStatsForPlayer(player);
            ParticleEffects.SpawnAtPlayer(ParticleType.Void, player, sapi);
            TemporalStabilityHelper.DrainStability(player, 0.02, sapi);
            player.Entity.Stats.Set("walkspeed", KarmaSlowStat, -(1.0f - 0.7f), false);

            drifterSpawnCounters.TryGetValue(playerName, out int counter);
            counter++;
            if (counter >= config.Karma.KarmaDrifterSpawnInterval)
            {
                counter = 0;
                EntitySpawnHelper.SpawnEntitiesAroundPlayer(player, "game:drifter-normal", 1, 8.0, sapi);
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[Karma] The void seeps through... a drifter materializes near {player.PlayerName}!",
                    EnumChatType.Notification);
            }
            drifterSpawnCounters[playerName] = counter;
        }

        private void ApplyLightT1Effects(IServerPlayer player)
        {
            RemoveKarmaStatsForPlayer(player);
            ParticleEffects.SpawnAtPlayer(ParticleType.Astral, player, sapi);
            PlayerEffectsHelper.HealPlayer(player, 0.5f, sapi);
        }

        private void ApplyLightT2Effects(IServerPlayer player)
        {
            ApplyLightT1Effects(player);
            player.Entity.Stats.Set("walkspeed", KarmaSpeedStat, 1.15f - 1.0f, false);
            TemporalStabilityHelper.RestoreStability(player, 0.01, sapi);
        }

        private void ApplyLightT3Effects(IServerPlayer player)
        {
            RemoveKarmaStatsForPlayer(player);
            ParticleEffects.SpawnAtPlayer(ParticleType.Astral, player, sapi);
            PlayerEffectsHelper.HealPlayer(player, 0.5f, sapi);
            player.Entity.Stats.Set("walkspeed", KarmaSpeedStat, 1.3f - 1.0f, false);
            TemporalStabilityHelper.RestoreStability(player, 0.01, sapi);
            PlayerEffectsHelper.FeedPlayer(player, 5f, sapi);
        }

        private void RemoveKarmaStatsForPlayer(IServerPlayer player)
        {
            try
            {
                player.Entity.Stats.Remove("walkspeed", KarmaSlowStat);
                player.Entity.Stats.Remove("walkspeed", KarmaSpeedStat);
            }
            catch { }
        }

        private void RemoveKarmaStats(string playerName)
        {
            IServerPlayer player = FindOnlinePlayer(playerName);
            if (player != null)
                RemoveKarmaStatsForPlayer(player);
        }

        private IServerPlayer FindOnlinePlayer(string playerName)
        {
            if (sapi == null || string.IsNullOrWhiteSpace(playerName)) return null;
            return sapi.World.AllOnlinePlayers
                .Where(p => p is IServerPlayer)
                .Cast<IServerPlayer>()
                .FirstOrDefault(p => p.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase));
        }

        public void SaveToWorld()
        {
            try
            {
                if (sapi == null) return;
                string json = JsonConvert.SerializeObject(karmaData);
                byte[] data = Encoding.UTF8.GetBytes(json);
                sapi.WorldManager.SaveGame.StoreData(SaveKey, data);
            }
            catch (Exception ex)
            {
                sapi?.Logger.Error("[ChaosCast] Error saving karma data: {0}", ex.Message);
            }
        }

        private void LoadFromWorld()
        {
            try
            {
                byte[] data = sapi.WorldManager.SaveGame.GetData(SaveKey);
                if (data == null || data.Length == 0) return;

                string json = Encoding.UTF8.GetString(data);
                var loaded = JsonConvert.DeserializeObject<Dictionary<string, int>>(json);
                if (loaded == null) return;

                karmaData.Clear();
                foreach (var kvp in loaded)
                    karmaData[kvp.Key] = kvp.Value;

                foreach (var kvp in karmaData)
                    previousTiers[kvp.Key] = GetTierForValue(kvp.Value);

                sapi.Logger.Notification("[ChaosCast] Karma data loaded from world save: {0} entries", karmaData.Count);
            }
            catch (Exception ex)
            {
                sapi?.Logger.Error("[ChaosCast] Error loading karma data: {0}", ex.Message);
            }
        }
    }
}
