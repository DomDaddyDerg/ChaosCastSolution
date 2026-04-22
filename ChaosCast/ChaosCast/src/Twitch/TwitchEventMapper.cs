using System;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace ChaosCast.Twitch
{
    /// <summary>
    /// Translates Twitch EventSub notification payloads into StreamerBotEventPackets.
    /// Returns null for unmapped or irrelevant events — callers should skip enqueue on null.
    /// </summary>
    internal static class TwitchEventMapper
    {
        private const int MaxUserInputLength = 64;

        // Strip non-printable / control characters from user-supplied strings
        private static string Sanitize(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            // Keep only printable ASCII + common Unicode letters/digits
            string cleaned = Regex.Replace(input, @"[\p{C}]", string.Empty);
            if (cleaned.Length > MaxUserInputLength)
                cleaned = cleaned.Substring(0, MaxUserInputLength);
            return cleaned.Trim();
        }

        /// <summary>
        /// Maps a channel.channel_points_custom_reward_redemption.add event to a packet.
        /// Returns null if the reward title has no mapping.
        /// </summary>
        internal static StreamerBotEventPacket MapRedeemToPacket(JObject eventData, TwitchEventSubConfig config, ILogger logger)
        {
            try
            {
                string rewardTitle = eventData["reward"]?["title"]?.ToString() ?? string.Empty;

                if (!config.TwitchRedeemMappings.TryGetValue(rewardTitle, out string actionId))
                {
                    logger.Warning("[ChaosCast] Unmapped redeem received: '{0}' — add it to TwitchRedeemMappings in config", rewardTitle);
                    return null;
                }

                string userInput = eventData["user_input"]?.ToString() ?? string.Empty;
                string userName = Sanitize(eventData["user_name"]?.ToString() ?? "Unknown");
                int cost = eventData["reward"]?["cost"]?.ToObject<int>() ?? 0;

                // user_input is the target player name — sanitize and truncate
                string targetPlayer = Sanitize(userInput);

                return new StreamerBotEventPacket
                {
                    ActionId = actionId,
                    TargetPlayer = targetPlayer,
                    TriggeringViewer = userName,
                    Cost = cost,
                    ExtraData = eventData.ToString()
                };
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] Error mapping redeem to packet: {0}", ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Maps a channel.chat.message event to a packet if the message starts with the command prefix.
        /// Returns null if the message is not a mapped command.
        /// <paramref name="fallbackPlayerName"/> is used as the target when no argument is provided
        /// and FallbackToStreamer is enabled in config (pass the AuthorizedStreamerName or empty string).
        /// </summary>
        internal static StreamerBotEventPacket MapChatCommandToPacket(
            JObject eventData,
            TwitchEventSubConfig config,
            ILogger logger,
            string fallbackPlayerName = "")
        {
            try
            {
                string messageText = eventData["message"]?["text"]?.ToString() ?? string.Empty;
                string prefix = config.TwitchCommandPrefix ?? "!";

                if (!messageText.StartsWith(prefix, StringComparison.Ordinal))
                    return null;

                // Parse: !commandName [targetPlayer] [extra...]
                string withoutPrefix = messageText.Substring(prefix.Length).TrimStart();
                string[] parts = withoutPrefix.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 0) return null;

                string commandName = parts[0].ToLowerInvariant();

                if (!config.TwitchCommandMappings.TryGetValue(commandName, out string actionId))
                    return null; // Not every chat message is a command — silently ignore

                // First argument is the target player name; fall back to streamer if not provided
                string targetPlayer = parts.Length > 1
                    ? Sanitize(parts[1])
                    : fallbackPlayerName;

                string chatterName = Sanitize(eventData["chatter_user_name"]?.ToString() ?? "Unknown");

                return new StreamerBotEventPacket
                {
                    ActionId = actionId,
                    TargetPlayer = targetPlayer,
                    TriggeringViewer = chatterName,
                    Cost = 0,
                    ExtraData = eventData.ToString()
                };
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] Error mapping chat command to packet: {0}", ex.Message);
                return null;
            }
        }
    }
}
