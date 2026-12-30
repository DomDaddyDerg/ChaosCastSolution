using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    /// <summary>
    /// Tracks recent actions in a sliding window to detect organic chat coordination.
    /// When multiple unique viewers trigger same-category actions, fires bonus combo effect.
    /// </summary>
    public class ComboTracker
    {
        private ICoreServerAPI sapi;
        private ChaosCastConfig config;
        private KarmaManager karmaManager;

        // Track recent actions: viewer, action, timestamp
        private List<ActionRecord> recentActions = new List<ActionRecord>();

        // Cooldown to prevent immediate re-triggering
        private DateTime? lastDarkCombo;
        private DateTime? lastLightCombo;

        private class ActionRecord
        {
            public string Viewer { get; set; }
            public string Action { get; set; }
            public DateTime Timestamp { get; set; }
            public int KarmaWeight { get; set; }
        }

        public void Initialize(ICoreServerAPI api, ChaosCastConfig cfg, KarmaManager karma)
        {
            sapi = api;
            config = cfg;
            karmaManager = karma;
        }

        public void UpdateConfig(ChaosCastConfig cfg)
        {
            config = cfg;
        }

        /// <summary>
        /// Record an action and check for combo triggers
        /// </summary>
        /// <returns>Combo type if triggered, otherwise null</returns>
        public string RecordAction(string viewer, string actionId, out string targetPlayer, out IServerPlayer fromPlayer)
        {
            targetPlayer = null;
            fromPlayer = null;

            if (!config.Combos.EnableCombos)
                return null;

            // Get karma weight for this action to determine category
            int weight = karmaManager.GetKarmaWeight(actionId);

            // Skip neutral actions (weight = 0)
            if (weight == 0)
                return null;

            // Prune old entries outside sliding window
            PruneExpiredActions();

            // Add new action record
            recentActions.Add(new ActionRecord
            {
                Viewer = viewer,
                Action = actionId,
                Timestamp = DateTime.UtcNow,
                KarmaWeight = weight
            });

            // Check for combo
            if (weight < 0)
            {
                return CheckDarkCombo();
            }
            else if (weight > 0)
            {
                return CheckLightCombo();
            }

            return null;
        }

        private string CheckDarkCombo()
        {
            // Check cooldown
            if (lastDarkCombo.HasValue)
            {
                double secondsSince = (DateTime.UtcNow - lastDarkCombo.Value).TotalSeconds;
                if (secondsSince < config.Combos.ComboCooldownSeconds)
                    return null;
            }

            // Get all dark actions within window
            var darkActions = recentActions.Where(a => a.KarmaWeight < 0).ToList();

            // Count unique viewers
            var uniqueViewers = darkActions.Select(a => a.Viewer).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            // Check if threshold met
            if (uniqueViewers >= config.Combos.ComboMinViewers)
            {
                lastDarkCombo = DateTime.UtcNow;

                if (config.Logging.EnableLogging)
                {
                    sapi.Logger.Notification("[ChaosCast] DARK COMBO! {0} unique viewers coordinated", uniqueViewers);
                }

                return "dark";
            }

            return null;
        }

        private string CheckLightCombo()
        {
            // Check cooldown
            if (lastLightCombo.HasValue)
            {
                double secondsSince = (DateTime.UtcNow - lastLightCombo.Value).TotalSeconds;
                if (secondsSince < config.Combos.ComboCooldownSeconds)
                    return null;
            }

            // Get all light actions within window
            var lightActions = recentActions.Where(a => a.KarmaWeight > 0).ToList();

            // Count unique viewers
            var uniqueViewers = lightActions.Select(a => a.Viewer).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            // Check if threshold met
            if (uniqueViewers >= config.Combos.ComboMinViewers)
            {
                lastLightCombo = DateTime.UtcNow;

                if (config.Logging.EnableLogging)
                {
                    sapi.Logger.Notification("[ChaosCast] LIGHT COMBO! {0} unique viewers united", uniqueViewers);
                }

                return "light";
            }

            return null;
        }

        /// <summary>
        /// Select a random action from the appropriate combo pool
        /// </summary>
        public string SelectComboEffect(string comboType)
        {
            var random = new Random();

            if (comboType == "dark" && config.Combos.DarkComboEffects != null && config.Combos.DarkComboEffects.Count > 0)
            {
                return config.Combos.DarkComboEffects[random.Next(config.Combos.DarkComboEffects.Count)];
            }
            else if (comboType == "light" && config.Combos.LightComboEffects != null && config.Combos.LightComboEffects.Count > 0)
            {
                return config.Combos.LightComboEffects[random.Next(config.Combos.LightComboEffects.Count)];
            }

            return null;
        }

        /// <summary>
        /// Remove actions outside the sliding window
        /// </summary>
        private void PruneExpiredActions()
        {
            DateTime cutoff = DateTime.UtcNow.AddSeconds(-config.Combos.ComboWindowSeconds);
            recentActions.RemoveAll(a => a.Timestamp < cutoff);
        }

        /// <summary>
        /// Get current window statistics (for debugging/admin commands)
        /// </summary>
        public (int darkCount, int lightCount, int uniqueViewers) GetWindowStats()
        {
            PruneExpiredActions();

            int darkCount = recentActions.Count(a => a.KarmaWeight < 0);
            int lightCount = recentActions.Count(a => a.KarmaWeight > 0);
            int uniqueViewers = recentActions.Select(a => a.Viewer).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            return (darkCount, lightCount, uniqueViewers);
        }

        /// <summary>
        /// Reset all tracking (admin command)
        /// </summary>
        public void Reset()
        {
            recentActions.Clear();
            lastDarkCombo = null;
            lastLightCombo = null;
        }
    }
}
