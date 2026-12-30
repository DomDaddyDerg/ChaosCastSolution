using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;

namespace ChaosCast.Helpers
{
    /// <summary>
    /// Manages the global Escalation/Doom Meter that rises with dark actions and falls with light actions.
    /// At thresholds (25%, 50%, 75%, 100%), ambient effects escalate. At 100%, Cataclysm auto-fires.
    /// </summary>
    public class EscalationManager
    {
        private const string SaveKey = "twitchvs_escalation";

        private ICoreServerAPI sapi;
        private ChaosCastConfig config;

        // Meter state
        private double meterValue; // 0.0 to 100.0
        private int currentThreshold; // 0, 1, 2, 3, 4 (represents 0%, 25%, 50%, 75%, 100%)
        private DateTime lastUpdate;

        // Threshold ambient effect timers
        private long thresholdTickCounter;
        private bool cataclysmFired;

        /// <summary>
        /// Current meter value (0.0 - 100.0)
        /// </summary>
        public double MeterValue => meterValue;

        /// <summary>
        /// Current threshold level (0-4)
        /// </summary>
        public int CurrentThreshold => currentThreshold;

        /// <summary>
        /// Threshold names for display
        /// </summary>
        public static readonly string[] ThresholdNames = { "Peaceful", "Unease", "Dread", "Terror", "Cataclysm" };

        public void Initialize(ICoreServerAPI api, ChaosCastConfig cfg)
        {
            sapi = api;
            config = cfg;

            LoadFromWorld();
            lastUpdate = DateTime.UtcNow;
            thresholdTickCounter = 0;
            cataclysmFired = false;
        }

        public void UpdateConfig(ChaosCastConfig cfg)
        {
            config = cfg;
            if (!config.Escalation.EnableEscalation)
                RemoveTerrorEffects();
        }

        /// <summary>
        /// Called when an action is executed. Adjusts meter based on action's alignment.
        /// </summary>
        public void RecordAction(string actionId)
        {
            if (!config.Escalation.EnableEscalation)
                return;

            double weight = 0;

            // Check dark actions
            if (config.Escalation.EscalationDarkWeights.TryGetValue(actionId, out double darkWeight))
            {
                weight = darkWeight; // Positive value increases meter
            }
            // Check light actions
            else if (config.Escalation.EscalationLightWeights.TryGetValue(actionId, out double lightWeight))
            {
                weight = -lightWeight; // Negative value decreases meter
            }

            if (weight != 0)
            {
                AddToMeter(weight);
            }
        }

        /// <summary>
        /// Add value to meter (positive = toward Cataclysm, negative = toward peace)
        /// </summary>
        public void AddToMeter(double amount)
        {
            double oldValue = meterValue;
            int oldThreshold = currentThreshold;

            meterValue = Math.Clamp(meterValue + amount, 0.0, 100.0);
            currentThreshold = GetThresholdFromValue(meterValue);

            if (Math.Abs(oldValue - meterValue) > 0.01)
            {
                lastUpdate = DateTime.UtcNow;

                // Check for threshold transitions
                if (oldThreshold != currentThreshold)
                {
                    OnThresholdChanged(oldThreshold, currentThreshold);
                }

                // Check for Cataclysm
                if (currentThreshold == 4 && !cataclysmFired)
                {
                    TriggerCataclysm();
                }
            }
        }

        /// <summary>
        /// Apply passive decay per tick (if enabled)
        /// </summary>
        public void ApplyDecay(float deltaTime)
        {
            if (!config.Escalation.EnableEscalation || config.Escalation.EscalationDecayRate <= 0)
                return;

            // Decay rate is per minute, deltaTime is in seconds
            double decayAmount = (config.Escalation.EscalationDecayRate / 60.0) * (deltaTime / 1000.0);
            
            if (meterValue > 0 && decayAmount > 0)
            {
                AddToMeter(-decayAmount);
            }
        }

        /// <summary>
        /// Update ambient threshold effects (called from server tick)
        /// </summary>
        public void UpdateThresholdEffects()
        {
            if (!config.Escalation.EnableEscalation || currentThreshold == 0)
                return;

            thresholdTickCounter++;

            // Threshold 1 (25% - Unease): Void sounds every 30s
            if (currentThreshold >= 1 && thresholdTickCounter % (30 * 20) == 0)
            {
                ApplyUnease();
            }

            // Threshold 2 (50% - Dread): Stability drain every 60s + force storm
            if (currentThreshold >= 2 && thresholdTickCounter % (60 * 20) == 0)
            {
                ApplyDread();
            }

            // Threshold 3 (75% - Terror): Slowness + drifter spawns every 45s
            if (currentThreshold >= 3 && thresholdTickCounter % (45 * 20) == 0)
            {
                ApplyTerror();
            }
        }

        private void ApplyUnease()
        {
            // Void ambient sounds on all players
            foreach (var player in sapi.World.AllOnlinePlayers)
            {
                if (player is IServerPlayer serverPlayer)
                {
                    SoundEffects.PlayAtPlayer("void", serverPlayer, sapi);
                    ParticleEffects.SpawnAtPlayer(ParticleType.Void, serverPlayer, sapi);
                }
            }
        }

        private void ApplyDread()
        {
            // Stability drain on all players + force storm weather
            sapi.BroadcastMessageToAllGroups(
                "[Doom Meter] DREAD! The world grows darker...",
                EnumChatType.Notification);

            // Small stability drain on everyone
            foreach (var player in sapi.World.AllOnlinePlayers)
            {
                if (player is IServerPlayer serverPlayer)
                {
                    TemporalStabilityHelper.DrainStability(serverPlayer, 0.05, sapi);
                }
            }

            // Force storm weather (fire via existing action system - would need callback to ExecuteAction)
            // For now, just apply effects directly
        }

        private void ApplyTerror()
        {
            // Apply slowness to all players + spawn drifters near random player
            sapi.BroadcastMessageToAllGroups(
                "[Doom Meter] TERROR! The shadows close in!",
                EnumChatType.Notification);

            foreach (var player in sapi.World.AllOnlinePlayers)
            {
                if (player is IServerPlayer serverPlayer)
                {
                    // Light slowness effect - using Stats system correctly
                    serverPlayer.Entity.Stats.Set("walkspeed", "escalation_terror", -0.1f, false);
                }
            }
        }

        private void TriggerCataclysm()
        {
            cataclysmFired = true;

            sapi.BroadcastMessageToAllGroups(
                "💀 CATACLYSM! The Doom Meter has reached 100%! Prepare for judgment!",
                EnumChatType.Notification);

            // Fire cataclysm actions (bossraid, temporalstorm, earthquake, chaos)
            // This would need a callback to ExecuteAction - for now just announce
            // TODO: Wire into mod system with action executor callback

            // Reset meter after cataclysm
            sapi.Event.RegisterCallback((dt) =>
            {
                ResetMeter();
                sapi.BroadcastMessageToAllGroups(
                    "[Doom Meter] The cataclysm subsides... The meter resets.",
                    EnumChatType.Notification);
                cataclysmFired = false;
            }, 5000); // 5 second delay
        }

        private void OnThresholdChanged(int oldThreshold, int newThreshold)
        {
            string oldName = ThresholdNames[oldThreshold];
            string newName = ThresholdNames[newThreshold];

            if (newThreshold > oldThreshold)
            {
                // Escalating
                sapi.BroadcastMessageToAllGroups(
                    $"[Doom Meter] {(int)meterValue}% — {newName.ToUpper()}! {GetThresholdMessage(newThreshold)}",
                    EnumChatType.Notification);

                SoundEffects.Play(GetThresholdSound(newThreshold), sapi.World.DefaultSpawnPosition.XYZ, sapi);
            }
            else
            {
                // De-escalating
                sapi.BroadcastMessageToAllGroups(
                    $"[Doom Meter] {(int)meterValue}% — Returning to {newName}...",
                    EnumChatType.Notification);

                // Remove ambient effects when dropping below thresholds
                if (newThreshold < 3)
                {
                    RemoveTerrorEffects();
                }
            }
        }

        private void RemoveTerrorEffects()
        {
            // Remove slowness from all players
            foreach (var player in sapi.World.AllOnlinePlayers)
            {
                if (player is IServerPlayer serverPlayer)
                {
                    // Remove the terror speed modifier
                    serverPlayer.Entity.Stats.Remove("walkspeed", "escalation_terror");
                }
            }
        }

        private string GetThresholdMessage(int threshold)
        {
            return threshold switch
            {
                1 => "Subtle unease spreads...",
                2 => "The world grows darker...",
                3 => "The shadows close in!",
                4 => "CATACLYSM INCOMING!",
                _ => ""
            };
        }

        private string GetThresholdSound(int threshold)
        {
            return threshold switch
            {
                1 => "void",
                2 => "deepbell",
                3 => "crash",
                4 => "crash",
                _ => "void"
            };
        }

        private int GetThresholdFromValue(double value)
        {
            if (value >= 100.0) return 4;
            if (value >= 75.0) return 3;
            if (value >= 50.0) return 2;
            if (value >= 25.0) return 1;
            return 0;
        }

        public void SetMeter(double value)
        {
            AddToMeter(value - meterValue);
        }

        public void ResetMeter()
        {
            SetMeter(0);
            cataclysmFired = false;
        }

        public void SaveToWorld()
        {
            try
            {
                if (sapi == null) return;

                var data = new EscalationSaveData
                {
                    MeterValue = meterValue,
                    LastUpdate = lastUpdate,
                    CurrentThreshold = currentThreshold
                };

                string json = JsonConvert.SerializeObject(data);
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                sapi.WorldManager.SaveGame.StoreData(SaveKey, bytes);
            }
            catch (Exception ex)
            {
                sapi?.Logger.Error("[ChaosCast] Failed to save escalation data: {0}", ex.Message);
            }
        }

        private void LoadFromWorld()
        {
            try
            {
                byte[] bytes = sapi.WorldManager.SaveGame.GetData(SaveKey);
                if (bytes == null || bytes.Length == 0)
                {
                    meterValue = 0.0;
                    currentThreshold = 0;
                    sapi.Logger.Notification("[ChaosCast] Escalation data initialized at 0%");
                    return;
                }

                string json = Encoding.UTF8.GetString(bytes);
                var data = JsonConvert.DeserializeObject<EscalationSaveData>(json);
                if (data == null)
                {
                    meterValue = 0.0;
                    currentThreshold = 0;
                    return;
                }

                meterValue = Math.Clamp(data.MeterValue, 0.0, 100.0);
                currentThreshold = Math.Clamp(data.CurrentThreshold, 0, 4);
                lastUpdate = data.LastUpdate;

                sapi.Logger.Notification("[ChaosCast] Escalation data loaded from world save: {0:F1}% ({1})",
                    meterValue, ThresholdNames[currentThreshold]);
            }
            catch (Exception ex)
            {
                sapi?.Logger.Error("[ChaosCast] Failed to load escalation data: {0}", ex.Message);
                meterValue = 0.0;
                currentThreshold = 0;
            }
        }

        private class EscalationSaveData
        {
            public double MeterValue { get; set; }
            public DateTime LastUpdate { get; set; }
            public int CurrentThreshold { get; set; }
        }

        public string GetStatusText()
        {
            return $"{meterValue:F1}% - {ThresholdNames[currentThreshold]} (Threshold {currentThreshold}/4)";
        }
    }
}
