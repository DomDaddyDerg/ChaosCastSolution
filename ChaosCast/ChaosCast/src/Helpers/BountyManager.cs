using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;

namespace ChaosCast.Helpers
{
    /// <summary>
    /// Manages player bounties placed by viewers. When bounties reach threshold, punishment actions fire.
    /// </summary>
    public class BountyManager
    {
        private const string SaveKey = "twitchvs_bounty";

        private ICoreServerAPI sapi;
        private ChaosCastConfig config;

        // Per-player bounty count
        private Dictionary<string, int> playerBounties = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // Track which viewers have placed bounties on which players (for cooldown)
        private Dictionary<string, DateTime> viewerBountyCooldowns = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        // Track punishment triggers (to enable escalation)
        private Dictionary<string, int> playerPunishmentCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public void Initialize(ICoreServerAPI api, ChaosCastConfig cfg)
        {
            sapi = api;
            config = cfg;
            LoadFromWorld();
        }

        public void UpdateConfig(ChaosCastConfig cfg)
        {
            config = cfg;
        }

        /// <summary>
        /// Attempt to place a bounty on a player from a viewer
        /// </summary>
        public bool PlaceBounty(string playerName, string viewerName, out string message)
        {
            if (!config.Bounties.EnableBounties)
            {
                message = "Bounty system is disabled";
                return false;
            }

            // Check viewer cooldown
            string cooldownKey = $"{viewerName}:{playerName}";
            if (viewerBountyCooldowns.TryGetValue(cooldownKey, out DateTime lastBounty))
            {
                double secondsSince = (DateTime.UtcNow - lastBounty).TotalSeconds;
                if (secondsSince < config.Bounties.BountyViewerCooldown)
                {
                    double remaining = config.Bounties.BountyViewerCooldown - secondsSince;
                    message = $"{viewerName} must wait {remaining:F0}s before placing another bounty on {playerName}";
                    return false;
                }
            }

            // Add bounty
            if (!playerBounties.ContainsKey(playerName))
            {
                playerBounties[playerName] = 0;
            }

            playerBounties[playerName]++;
            viewerBountyCooldowns[cooldownKey] = DateTime.UtcNow;

            int currentBounties = playerBounties[playerName];
            int threshold = config.Bounties.BountyThreshold;

            // Check if threshold reached
            if (currentBounties >= threshold)
            {
                message = $"💀 BOUNTY CLAIMED! {playerName} faces judgment!";
                TriggerPunishment(playerName);
                return true;
            }
            else if (currentBounties == threshold - 1)
            {
                message = $"🔥 {playerName} has {currentBounties} bounties! ONE MORE and the void claims them!";
                return true;
            }
            else
            {
                message = $"⚠️ {viewerName} placed a bounty on {playerName}! ({currentBounties}/{threshold})";
                return true;
            }
        }

        /// <summary>
        /// Fire punishment action(s) and reset bounty
        /// </summary>
        private void TriggerPunishment(string playerName)
        {
            if (!playerPunishmentCount.ContainsKey(playerName))
            {
                playerPunishmentCount[playerName] = 0;
            }

            playerPunishmentCount[playerName]++;
            int punishmentLevel = playerPunishmentCount[playerName];

            // Select punishment action(s) from pool
            var punishmentPool = config.Bounties.BountyPunishmentPool;
            if (punishmentPool == null || punishmentPool.Count == 0)
            {
                sapi.Logger.Warning("[ChaosCast] Bounty punishment pool is empty!");
                ResetBounty(playerName);
                return;
            }

            var random = new Random();

            // Escalation: first trigger = 1 action, second = 2 actions, etc. (capped at 3)
            int actionCount = Math.Min(punishmentLevel, 3);

            sapi.BroadcastMessageToAllGroups(
                $"💀 BOUNTY TRIGGERED! {playerName} suffers {actionCount} punishment(s)!",
                EnumChatType.Notification);

            // Fire punishment(s) with slight delay between each
            for (int i = 0; i < actionCount; i++)
            {
                string punishmentAction = punishmentPool[random.Next(punishmentPool.Count)];
                int delay = i * 1500; // 1.5 second stagger

                sapi.Event.RegisterCallback((dt) =>
                {
                    // This will be called from the BountyManager's trigger callback
                    // The actual execution needs to be done via a callback to ExecuteAction
                    // For now, just log it - will be wired in ModSystem
                    if (config.Logging.EnableLogging)
                    {
                        sapi.Logger.Notification("[ChaosCast] Bounty punishment: {0} → {1}", playerName, punishmentAction);
                    }

                    // The ModSystem will need to provide a callback to ExecuteAction
                    // Store punishment for retrieval
                    QueuePunishment(playerName, punishmentAction);
                }, delay);
            }

            // Reset bounty after punishment
            ResetBounty(playerName);

            // Announce reset
            sapi.Event.RegisterCallback((dt) =>
            {
                sapi.BroadcastMessageToAllGroups(
                    $"Bounty on {playerName} has been cleared.",
                    EnumChatType.Notification);
            }, actionCount * 1500 + 1000);
        }

        private Queue<(string playerName, string action)> punishmentQueue = new Queue<(string, string)>();

        private void QueuePunishment(string playerName, string action)
        {
            lock (punishmentQueue)
            {
                punishmentQueue.Enqueue((playerName, action));
            }
        }

        /// <summary>
        /// Get and clear any queued punishments. Called by ModSystem to execute them.
        /// </summary>
        public List<(string playerName, string action)> GetQueuedPunishments()
        {
            lock (punishmentQueue)
            {
                var punishments = punishmentQueue.ToList();
                punishmentQueue.Clear();
                return punishments;
            }
        }

        /// <summary>
        /// Get current bounty count for a player
        /// </summary>
        public int GetBounty(string playerName)
        {
            return playerBounties.TryGetValue(playerName, out int bounty) ? bounty : 0;
        }

        /// <summary>
        /// Reset bounty for a specific player
        /// </summary>
        public void ResetBounty(string playerName)
        {
            playerBounties.Remove(playerName);
        }

        /// <summary>
        /// Reset all bounties
        /// </summary>
        public void ResetAll()
        {
            playerBounties.Clear();
            playerPunishmentCount.Clear();
        }

        /// <summary>
        /// Set bounty count manually (admin)
        /// </summary>
        public void SetBounty(string playerName, int count)
        {
            if (count <= 0)
            {
                ResetBounty(playerName);
            }
            else
            {
                playerBounties[playerName] = count;
            }
        }

        /// <summary>
        /// Get all active bounties
        /// </summary>
        public Dictionary<string, int> GetAllBounties()
        {
            return new Dictionary<string, int>(playerBounties);
        }

        /// <summary>
        /// Cleanup expired viewer cooldowns
        /// </summary>
        public void CleanupExpiredCooldowns()
        {
            var now = DateTime.UtcNow;
            var expiredKeys = viewerBountyCooldowns
                .Where(kvp => (now - kvp.Value).TotalSeconds > config.Bounties.BountyViewerCooldown)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                viewerBountyCooldowns.Remove(key);
            }
        }

        public void SaveToWorld()
        {
            try
            {
                if (sapi == null) return;

                var data = new BountySaveData
                {
                    PlayerBounties = new Dictionary<string, int>(playerBounties),
                    PlayerPunishmentCount = new Dictionary<string, int>(playerPunishmentCount)
                };

                string json = JsonConvert.SerializeObject(data);
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                sapi.WorldManager.SaveGame.StoreData(SaveKey, bytes);
            }
            catch (Exception ex)
            {
                sapi?.Logger.Error("[ChaosCast] Error saving bounty data: {0}", ex.Message);
            }
        }

        private void LoadFromWorld()
        {
            try
            {
                byte[] bytes = sapi.WorldManager.SaveGame.GetData(SaveKey);
                if (bytes == null || bytes.Length == 0) return;

                string json = Encoding.UTF8.GetString(bytes);
                var data = JsonConvert.DeserializeObject<BountySaveData>(json);
                if (data == null) return;

                playerBounties.Clear();
                if (data.PlayerBounties != null)
                {
                    foreach (var kvp in data.PlayerBounties)
                        playerBounties[kvp.Key] = kvp.Value;
                }

                playerPunishmentCount.Clear();
                if (data.PlayerPunishmentCount != null)
                {
                    foreach (var kvp in data.PlayerPunishmentCount)
                        playerPunishmentCount[kvp.Key] = kvp.Value;
                }

                sapi.Logger.Notification("[ChaosCast] Bounty data loaded from world save: {0} active bounties", playerBounties.Count);
            }
            catch (Exception ex)
            {
                sapi?.Logger.Error("[ChaosCast] Error loading bounty data: {0}", ex.Message);
            }
        }

        private class BountySaveData
        {
            public Dictionary<string, int> PlayerBounties { get; set; }
            public Dictionary<string, int> PlayerPunishmentCount { get; set; }
        }
    }
}
