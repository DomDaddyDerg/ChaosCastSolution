using System;
using System.Linq;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class PlayerResolver
    {
        public static IServerPlayer ResolveTarget(
            ICoreServerAPI sapi, 
            string targetName, 
            IServerPlayer fromPlayer, 
            ChaosCastConfig config,
            out string resolvedMethod)
        {
            resolvedMethod = "unknown";

            if (string.IsNullOrWhiteSpace(targetName))
            {
                if (config.Targeting.FallbackToStreamer && fromPlayer != null)
                {
                    resolvedMethod = "fallback_to_streamer";
                    return fromPlayer;
                }
                
                resolvedMethod = "no_target";
                return null;
            }

            targetName = targetName.Trim();

            if (targetName.Equals("random", StringComparison.OrdinalIgnoreCase))
            {
                if (!config.Targeting.AllowRandomTargeting)
                {
                    resolvedMethod = "random_disabled";
                    return null;
                }

                var onlinePlayers = sapi.World.AllOnlinePlayers
                    .Where(p => p is IServerPlayer)
                    .Cast<IServerPlayer>()
                    .ToList();

                if (onlinePlayers.Count == 0)
                {
                    resolvedMethod = "no_players_online";
                    return null;
                }

                var random = new Random();
                var randomPlayer = onlinePlayers[random.Next(onlinePlayers.Count)];
                resolvedMethod = "random_selection";
                return randomPlayer;
            }

            if (targetName.Equals("streamer", StringComparison.OrdinalIgnoreCase) ||
                targetName.Equals("me", StringComparison.OrdinalIgnoreCase) ||
                targetName.Equals("self", StringComparison.OrdinalIgnoreCase))
            {
                resolvedMethod = "explicit_streamer";
                return fromPlayer;
            }

            var targetPlayer = sapi.World.AllOnlinePlayers
                .Where(p => p is IServerPlayer)
                .Cast<IServerPlayer>()
                .FirstOrDefault(p => p.PlayerName.Equals(targetName, StringComparison.OrdinalIgnoreCase));

            if (targetPlayer != null)
            {
                resolvedMethod = "exact_name_match";
                return targetPlayer;
            }

            targetPlayer = sapi.World.AllOnlinePlayers
                .Where(p => p is IServerPlayer)
                .Cast<IServerPlayer>()
                .FirstOrDefault(p => p.PlayerName.StartsWith(targetName, StringComparison.OrdinalIgnoreCase));

            if (targetPlayer != null)
            {
                resolvedMethod = "partial_name_match";
                return targetPlayer;
            }

            if (config.Targeting.FallbackToStreamer && fromPlayer != null)
            {
                resolvedMethod = "name_not_found_fallback_to_streamer";
                return fromPlayer;
            }

            resolvedMethod = "player_not_found";
            return null;
        }

        public static string GetTargetingFeedback(string targetName, IServerPlayer resolvedPlayer, string resolvedMethod, string viewerName)
        {
            switch (resolvedMethod)
            {
                case "exact_name_match":
                    return $"{viewerName} targeted {resolvedPlayer.PlayerName}!";
                
                case "partial_name_match":
                    return $"{viewerName} targeted {resolvedPlayer.PlayerName} (matched '{targetName}')!";
                
                case "random_selection":
                    return $"{viewerName} randomly targeted {resolvedPlayer.PlayerName}!";
                
                case "explicit_streamer":
                case "fallback_to_streamer":
                    return $"{viewerName} targeted the streamer!";
                
                case "name_not_found_fallback_to_streamer":
                    return $"{viewerName} tried to target '{targetName}' (not found), targeting streamer instead!";

                case "player_not_found":
                    return $"{viewerName} tried to target '{targetName}', but player not found!";
                
                case "random_disabled":
                    return $"{viewerName} tried random targeting, but it's disabled!";
                
                case "no_players_online":
                    return $"{viewerName} tried random targeting, but no players online!";
                
                case "no_target":
                    return $"{viewerName} didn't specify a target!";
                
                default:
                    return $"{viewerName} triggered an action.";
            }
        }
    }
}
