using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace ChaosCast.Twitch
{
    /// <summary>
    /// Connects to the Twitch EventSub WebSocket endpoint, maintains the session,
    /// subscribes to configured events, and enqueues translated packets into
    /// the shared pendingPackets queue.
    /// </summary>
    internal sealed class TwitchEventSubClient
    {
        private const string WssEndpoint = "wss://eventsub.wss.twitch.tv/ws";
        private const int ReceiveBufferSize = 16384;

        private readonly TwitchEventSubConfig _config;
        private readonly ILogger _logger;
        private readonly ConcurrentQueue<StreamerBotEventPacket> _pendingPackets;
        private readonly string _fallbackPlayerName;
        private readonly bool _enableLogging;

        private CancellationTokenSource _cts;
        private TwitchApiHelper _api;

        // Connection state visible to admin commands
        internal bool IsConnected { get; private set; }
        internal string SessionId { get; private set; }

        internal TwitchEventSubClient(
            TwitchEventSubConfig config,
            ILogger logger,
            ConcurrentQueue<StreamerBotEventPacket> pendingPackets,
            string fallbackPlayerName = "",
            bool enableLogging = true)
        {
            _config = config;
            _logger = logger;
            _pendingPackets = pendingPackets;
            _fallbackPlayerName = fallbackPlayerName ?? string.Empty;
            _enableLogging = enableLogging;
        }

        /// <summary>Starts the WebSocket connection loop on a background task.</summary>
        internal void Start()
        {
            _cts = new CancellationTokenSource();
            _api = new TwitchApiHelper(_config, _logger);
            Task.Run(() => RunLoop(_cts.Token));
        }

        /// <summary>Gracefully stops the WebSocket and releases resources.</summary>
        internal void Stop()
        {
            try
            {
                _cts?.Cancel();
                _api?.Dispose();
                IsConnected = false;
                _logger.Notification("[ChaosCast] Client stopped");
            }
            catch (Exception ex)
            {
                _logger.Error("[ChaosCast] Error during stop: {0}", ex.Message);
            }
        }

        private async Task RunLoop(CancellationToken ct)
        {
            string connectUrl = WssEndpoint;
            int retryDelay = 2;

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await ConnectAndProcess(connectUrl, ct).ConfigureAwait(false);
                    retryDelay = 2; // reset on clean exit
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (ct.IsCancellationRequested) break;
                    IsConnected = false;
                    _logger.Warning("[ChaosCast] Disconnected: {0} — reconnecting in {1}s", ex.Message, retryDelay);

                    try { await Task.Delay(TimeSpan.FromSeconds(retryDelay), ct).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }

                    retryDelay = Math.Min(retryDelay * 2, 120);
                }
            }
        }

        private async Task ConnectAndProcess(string url, CancellationToken ct)
        {
            using var ws = new ClientWebSocket();
            _logger.Notification("[ChaosCast] Connecting to {0}", url);
            await ws.ConnectAsync(new Uri(url), ct).ConfigureAwait(false);
            IsConnected = true;
            _logger.Notification("[ChaosCast] WebSocket connected");

            var buffer = new byte[ReceiveBufferSize];
            var messageBuilder = new StringBuilder();

            while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                messageBuilder.Clear();
                WebSocketReceiveResult result;

                do
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        IsConnected = false;
                        _logger.Notification("[ChaosCast] WebSocket closed by server: {0}", result.CloseStatusDescription);
                        return;
                    }

                    messageBuilder.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                }
                while (!result.EndOfMessage);

                string rawMessage = messageBuilder.ToString();

                try
                {
                    JObject msg = JObject.Parse(rawMessage);
                    string messageType = msg["metadata"]?["message_type"]?.ToString();

                    switch (messageType)
                    {
                        case "session_welcome":
                            await HandleSessionWelcome(msg, ct).ConfigureAwait(false);
                            break;

                        case "session_keepalive":
                            // No-op — just resets the server's internal timeout
                            break;

                        case "session_reconnect":
                            string reconnectUrl = msg["payload"]?["session"]?["reconnect_url"]?.ToString();
                            _logger.Notification("[ChaosCast] Reconnect requested to: {0}", reconnectUrl);
                            IsConnected = false;
                            // Throw so RunLoop reconnects to the new URL
                            // Per Twitch spec, reconnect to the provided URL (not handled via loop variable here,
                            // but the reconnect URL is temporary; falling back to the main endpoint is acceptable)
                            throw new Exception($"session_reconnect to {reconnectUrl}");

                        case "notification":
                            HandleNotification(msg);
                            break;

                        case "revocation":
                            string revokedType = msg["payload"]?["subscription"]?["type"]?.ToString();
                            _logger.Warning("[ChaosCast] Subscription revoked: {0}", revokedType);
                            break;
                    }
                }
                catch (Newtonsoft.Json.JsonReaderException jex)
                {
                    _logger.Warning("[ChaosCast] Malformed JSON from EventSub: {0}", jex.Message);
                }
            }

            IsConnected = false;
        }

        private async Task HandleSessionWelcome(JObject msg, CancellationToken ct)
        {
            SessionId = msg["payload"]?["session"]?["id"]?.ToString();
            _logger.Notification("[ChaosCast] Session established: {0}", SessionId);

            string broadcasterId = await _api.GetBroadcasterIdAsync().ConfigureAwait(false);
            if (string.IsNullOrEmpty(broadcasterId))
            {
                _logger.Error("[ChaosCast] Cannot subscribe — failed to resolve broadcaster ID");
                return;
            }

            if (_config.EnableTwitchRedeems)
            {
                await _api.SubscribeAsync(
                    "channel.channel_points_custom_reward_redemption.add",
                    broadcasterId,
                    SessionId,
                    ct).ConfigureAwait(false);

                // Brief pause between subscription calls to respect Twitch's rate limit
                // (Twitch allows ~10 subscription requests per 10 seconds per session)
                try { await Task.Delay(500, ct).ConfigureAwait(false); }
                catch (OperationCanceledException) { return; }
            }

            if (_config.EnableTwitchChatCommands)
            {
                await _api.SubscribeAsync(
                    "channel.chat.message",
                    broadcasterId,
                    SessionId,
                    ct).ConfigureAwait(false);
            }
        }

        private void HandleNotification(JObject msg)
        {
            try
            {
                string subscriptionType = msg["metadata"]?["subscription_type"]?.ToString();
                JObject eventData = msg["payload"]?["event"] as JObject;

                if (eventData == null) return;

                StreamerBotEventPacket packet = null;

                switch (subscriptionType)
                {
                    case "channel.channel_points_custom_reward_redemption.add":
                        if (_config.EnableTwitchRedeems)
                            packet = TwitchEventMapper.MapRedeemToPacket(eventData, _config, _logger);
                        break;

                    case "channel.chat.message":
                        if (_config.EnableTwitchChatCommands)
                            packet = TwitchEventMapper.MapChatCommandToPacket(eventData, _config, _logger, _fallbackPlayerName);
                        break;
                }

                if (packet != null)
                {
                    _pendingPackets.Enqueue(packet);
                    if (_enableLogging)
                        _logger.Debug("[ChaosCast] Queued action '{0}' from viewer '{1}' targeting '{2}'",
                            packet.ActionId, packet.TriggeringViewer,
                            string.IsNullOrWhiteSpace(packet.TargetPlayer) ? "none" : packet.TargetPlayer);
                }
            }
            catch (Exception ex)
            {
                _logger.Error("[ChaosCast] Error handling notification: {0}", ex.Message);
            }
        }
    }
}
