using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class ChainReactionHelper
    {
        private static readonly string[] DefaultChaosPool =
        {
            "voidrift", "poison", "spawndrifter", "spawnlocust", "spawnwolf",
            "slow", "hammercurse", "slag", "trash", "earthquake",
            "night", "storm", "quench", "randomhorde", "toolbreak"
        };

        private static readonly string[] DefaultBlessingPool =
        {
            "astralblessing", "heal", "feed", "speed", "fooddrop",
            "tooldrop", "randomore", "dropingot", "meteoriron",
            "perfectheat", "anvilblessing", "clearsky", "day"
        };

        public static string[] GetChaosPool(ChaosCastConfig config)
        {
            return config.ChainReactions.ChaosActionPool != null && config.ChainReactions.ChaosActionPool.Length > 0
                ? config.ChainReactions.ChaosActionPool
                : DefaultChaosPool;
        }

        public static string[] GetBlessingPool(ChaosCastConfig config)
        {
            return config.ChainReactions.BlessingActionPool != null && config.ChainReactions.BlessingActionPool.Length > 0
                ? config.ChainReactions.BlessingActionPool
                : DefaultBlessingPool;
        }

        public static string[] SelectRandomActions(string[] pool, int count, Random random)
        {
            if (pool.Length <= count)
                return pool.ToArray();

            var shuffled = pool.OrderBy(_ => random.Next()).ToArray();
            return shuffled.Take(count).ToArray();
        }

        public static void ExecuteChain(
            string[] selectedActions,
            int delayMs,
            string targetPlayer,
            Vintagestory.API.Server.IServerPlayer fromPlayer,
            string triggeringViewer,
            ICoreServerAPI sapi,
            Action<string, string, Vintagestory.API.Server.IServerPlayer, string, string> executeAction)
        {
            for (int i = 0; i < selectedActions.Length; i++)
            {
                string action = selectedActions[i];
                int delay = i * delayMs;

                sapi.Event.RegisterCallback((dt) =>
                {
                    try
                    {
                        executeAction(action, targetPlayer, fromPlayer, triggeringViewer, string.Empty);
                    }
                    catch (Exception ex)
                    {
                        sapi.Logger.Error("[ChaosCast] Chain reaction sub-action '{0}' failed: {1}", action, ex.Message);
                    }
                }, delay);
            }
        }
    }
}
