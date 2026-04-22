using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace ChaosCast.Twitch
{
    /// <summary>
    /// Thin wrapper around the Twitch Helix API for EventSub subscription management.
    /// </summary>
    internal sealed class TwitchApiHelper
    {
        private readonly TwitchEventSubConfig _config;
        private readonly ILogger _logger;
        private readonly HttpClient _http;

        private string _cachedBroadcasterId;

        internal TwitchApiHelper(TwitchEventSubConfig config, ILogger logger)
        {
            _config = config;
            _logger = logger;
            _http = new HttpClient();
            _http.DefaultRequestHeaders.Add("Client-ID", config.TwitchClientId);
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.TwitchAccessToken}");
        }

        /// <summary>
        /// Resolves the broadcaster's numeric user ID from their login name.
        /// Caches the result for subsequent calls.
        /// </summary>
        internal async Task<string> GetBroadcasterIdAsync()
        {
            if (!string.IsNullOrEmpty(_cachedBroadcasterId))
                return _cachedBroadcasterId;

            try
            {
                string url = $"https://api.twitch.tv/helix/users?login={Uri.EscapeDataString(_config.TwitchChannelName)}";
                HttpResponseMessage response = await _http.GetAsync(url).ConfigureAwait(false);

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    _logger.Warning("[ChaosCast] Token expired or invalid while looking up broadcaster ID. Please refresh your access token.");
                    return null;
                }

                response.EnsureSuccessStatusCode();
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                JObject json = JObject.Parse(body);
                string id = json["data"]?[0]?["id"]?.ToString();

                if (string.IsNullOrEmpty(id))
                {
                    _logger.Warning("[ChaosCast] Could not resolve broadcaster ID for channel '{0}'. Check TwitchChannelName in config.", _config.TwitchChannelName);
                    return null;
                }

                _cachedBroadcasterId = id;
                _logger.Notification("[ChaosCast] Resolved broadcaster ID for '{0}': {1}", _config.TwitchChannelName, id);
                return id;
            }
            catch (Exception ex)
            {
                _logger.Error("[ChaosCast] Error resolving broadcaster ID: {0}", ex.Message);
                return null;
            }
        }

        /// <summary>
            /// Subscribes to the given EventSub subscription type using WebSocket transport.
            /// Respects Twitch rate limits — retries once after the Ratelimit-Reset window on HTTP 429.
            /// </summary>
            internal async Task<bool> SubscribeAsync(string subscriptionType, string broadcasterId, string sessionId, CancellationToken ct = default)
            {
                const int maxAttempts = 3;

                for (int attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    try
                    {
                        var condition = subscriptionType == "channel.chat.message"
                            ? new JObject
                                {
                                    ["broadcaster_user_id"] = broadcasterId,
                                    ["user_id"] = broadcasterId
                                }
                            : new JObject
                                {
                                    ["broadcaster_user_id"] = broadcasterId
                                };

                        var body = new JObject
                        {
                            ["type"] = subscriptionType,
                            ["version"] = GetSubscriptionVersion(subscriptionType),
                            ["condition"] = condition,
                            ["transport"] = new JObject
                            {
                                ["method"] = "websocket",
                                ["session_id"] = sessionId
                            }
                        };

                        string bodyJson = body.ToString(Formatting.None);
                        using var content = new StringContent(bodyJson, Encoding.UTF8, "application/json");
                        HttpResponseMessage response = await _http.PostAsync("https://api.twitch.tv/helix/eventsub/subscriptions", content, ct).ConfigureAwait(false);

                        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                        {
                            _logger.Warning("[ChaosCast] Token expired while subscribing to '{0}'. Please refresh your access token.", subscriptionType);
                            return false;
                        }

                        if ((int)response.StatusCode == 429)
                        {
                            // Twitch returns Ratelimit-Reset as a Unix timestamp (seconds)
                            int waitSeconds = 10; // safe default
                            if (response.Headers.TryGetValues("Ratelimit-Reset", out var resetValues))
                            {
                                foreach (var val in resetValues)
                                {
                                    if (long.TryParse(val, out long resetEpoch))
                                    {
                                        long nowEpoch = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                                        waitSeconds = (int)Math.Max(1, Math.Min(resetEpoch - nowEpoch + 1, 60));
                                        break;
                                    }
                                }
                            }

                            if (attempt < maxAttempts)
                            {
                                _logger.Warning("[ChaosCast] Rate limited subscribing to '{0}' (attempt {1}/{2}). Waiting {3}s before retry.", subscriptionType, attempt, maxAttempts, waitSeconds);
                                try { await Task.Delay(TimeSpan.FromSeconds(waitSeconds), ct).ConfigureAwait(false); }
                                catch (OperationCanceledException) { return false; }
                                continue;
                            }

                            _logger.Warning("[ChaosCast] Rate limit exceeded for '{0}' after {1} attempts. Will retry on next connection.", subscriptionType, maxAttempts);
                            return false;
                        }

                        if (response.IsSuccessStatusCode)
                        {
                            _logger.Notification("[ChaosCast] Subscribed to '{0}' successfully", subscriptionType);
                            return true;
                        }

                        string errorBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        _logger.Warning("[ChaosCast] Failed to subscribe to '{0}': {1} — {2}", subscriptionType, (int)response.StatusCode, errorBody);
                        return false;
                    }
                    catch (OperationCanceledException)
                    {
                        return false;
                    }
                    catch (Exception ex)
                    {
                        _logger.Error("[ChaosCast] Error subscribing to '{0}': {1}", subscriptionType, ex.Message);
                        return false;
                    }
                }

                return false;
            }

        private static string GetSubscriptionVersion(string type) => type switch
        {
            "channel.chat.message" => "1",
            _ => "1"
        };

        internal void Dispose()
        {
            try { _http?.Dispose(); } catch { }
        }
    }
}
