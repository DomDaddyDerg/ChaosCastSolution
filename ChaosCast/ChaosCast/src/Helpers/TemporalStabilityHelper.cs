using System;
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
    }
}
