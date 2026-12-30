using System;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class PlayerEffectsHelper
    {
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
    }
}
