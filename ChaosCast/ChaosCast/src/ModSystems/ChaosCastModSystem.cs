using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using ChaosCast.Helpers;
using ChaosCast.Network;
using ChaosCast.Gui;
using ChaosCast.Config;
using ChaosCast.Twitch;

namespace ChaosCast
{
    public class ChaosCastModSystem : ModSystem
    {
        private const string ChannelName = "chaoscast";
        private const string ConfigFileName = "ChaosCastConfig.json";
        
        private IClientNetworkChannel clientChannel;
        private IServerNetworkChannel serverChannel;
        private HttpListener httpListener;
        private ICoreClientAPI capi;
        private ICoreServerAPI sapi;
        private bool isListening = false;
        private ChaosCastConfig config;
        private string configPath;
        private CooldownManager cooldownManager;
        private StatisticsManager statisticsManager;
        private VotingManager votingManager;
        private KarmaManager karmaManager;
        private KarmaHudElement karmaHud;
        private EscalationManager escalationManager;
        private EscalationHudElement escalationHud;
        private BountyManager bountyManager;
        private BountyHudElement bountyHud;
        private ComboTracker comboTracker;
        private ActionRegistry actionRegistry;
        private EffectExecutor effectExecutor;
        private ImGuiDashboardData imguiDashboardData;
#if VSIMGUI
        private ImGuiStreamerDashboard imguiDashboard;
        private ActionNodeEditor actionNodeEditor;
#endif
        private TwitchEventSubClient twitchEventSubClient;
        private ConcurrentQueue<StreamerBotEventPacket> pendingPackets = new ConcurrentQueue<StreamerBotEventPacket>();

        public override bool ShouldLoad(EnumAppSide forSide)
        {
            return true;
        }

        public override void StartPre(ICoreAPI api)
        {
            base.StartPre(api);
            
            api.Network.RegisterChannel(ChannelName)
                .RegisterMessageType<StreamerBotEventPacket>()
                .RegisterMessageType<KarmaUpdatePacket>()
                .RegisterMessageType<EscalationUpdatePacket>()
                .RegisterMessageType<BountyUpdatePacket>()
                .RegisterMessageType<ReloadActionsPacket>();

            Mod.Logger.Notification("[ChaosCast] Network channel registered: {0}", ChannelName);
        }

        public override void StartClientSide(ICoreClientAPI api)
        {
            capi = api;
            clientChannel = api.Network.GetChannel(ChannelName);

            LoadConfiguration(api);

            HudPositionManager.Initialize(api);

            if (config.Karma.EnableKarmaHud)
            {
                karmaHud = new KarmaHudElement(api, true, config.Karma.KarmaHudPosition);
                Mod.Logger.Notification("[ChaosCast] Karma HUD initialized via native HudElement (position: {0})", config.Karma.KarmaHudPosition);
            }

            // Phase 17: Initialize Escalation HUD
            if (config.Escalation.EnableEscalation)
            {
                escalationHud = new EscalationHudElement(api);
                Mod.Logger.Notification("[ChaosCast] Escalation/Doom Meter HUD initialized");
            }

            // Phase 18: Initialize Bounty HUD
            if (config.Bounties.EnableBounties && config.Bounties.EnableBountyHud)
            {
                bountyHud = new BountyHudElement(api);
                Mod.Logger.Notification("[ChaosCast] Bounty HUD initialized");
            }

            // ImGui Streamer Dashboard (soft dependency on vsimgui)
            imguiDashboardData = new ImGuiDashboardData();
#if VSIMGUI
            if (config.ImGuiDashboard.EnableImGuiDashboard)
            {
                bool vsimguiDetected = api.ModLoader.IsModEnabled("vsimgui") || api.ModLoader.IsModEnabled("imgui");
                if (vsimguiDetected)
                {
                    imguiDashboard = new ImGuiStreamerDashboard(api, imguiDashboardData, Mod.Logger);
                    if (!imguiDashboard.TryInitialize())
                    {
                        Mod.Logger.Warning("[ChaosCast] ImGui dashboard enabled but failed to initialize — falling back to native HUDs only");
                        imguiDashboard = null;
                    }
                }
                else
                {
                    Mod.Logger.Debug("[ChaosCast] ImGui dashboard enabled in config but vsimgui not installed — skipped");
                }
            }

            // Action Node Editor (soft dependency on vsimgui)
            if (config.ImGuiDashboard.EnableNodeEditor)
            {
                bool vsimguiAvailable = api.ModLoader.IsModEnabled("vsimgui") || api.ModLoader.IsModEnabled("imgui");
                if (vsimguiAvailable)
                {
                    actionNodeEditor = new ActionNodeEditor(api, Mod.Logger, () =>
                    {
                        try
                        {
                            clientChannel.SendPacket(new ReloadActionsPacket
                            {
                                RequestedBy = api.World.Player?.PlayerName ?? "NodeEditor"
                            });
                        }
                        catch (Exception ex)
                        {
                            Mod.Logger.Warning("[ChaosCast] Could not send reload packet: {0}", ex.Message);
                        }
                    });
                    if (!actionNodeEditor.TryInitialize())
                    {
                        Mod.Logger.Warning("[ChaosCast] Action Node Editor enabled but failed to initialize");
                        actionNodeEditor = null;
                    }
                }
                else
                {
                    Mod.Logger.Debug("[ChaosCast] Action Node Editor enabled in config but vsimgui not installed — skipped");
                }
            }
#endif

            clientChannel.SetMessageHandler<KarmaUpdatePacket>(OnClientReceivedKarmaUpdate);
            clientChannel.SetMessageHandler<EscalationUpdatePacket>(OnClientReceivedEscalationUpdate);
            clientChannel.SetMessageHandler<BountyUpdatePacket>(OnClientReceivedBountyUpdate);

            api.Event.RegisterGameTickListener(DrainPendingPackets, 50);

            string inputMode = config.TwitchEventSub?.TwitchInputMode?.ToLowerInvariant() ?? "both";
            bool streamerBotOnly = inputMode == "streamerbot" || inputMode == "cast";

            // Start HttpListener unless running in twitch-only mode
            if (inputMode != "twitch")
            {
                try
                {
                    httpListener = new HttpListener();
                    httpListener.Prefixes.Add(config.Http.HttpListenerPrefix);
                    httpListener.Start();
                    isListening = true;

                    Mod.Logger.Notification("[ChaosCast] Client-side HTTP listener started on {0}", config.Http.HttpListenerPrefix);

                    Task.Run(async () => await ListenForStreamerBotEvents());
                }
                catch (Exception ex)
                {
                    Mod.Logger.Error("[ChaosCast] Failed to start HTTP listener: {0}", ex.Message);
                }
            }
            else
            {
                Mod.Logger.Notification("[ChaosCast] HttpListener disabled, using native Twitch EventSub only");
            }

            // Start Twitch EventSub client unless running in streamerbot-only mode
            if (!streamerBotOnly && config.TwitchEventSub != null && config.TwitchEventSub.EnableTwitchEventSub)
            {
                StartTwitchEventSubClient();
            }
            else if (streamerBotOnly)
            {
                Mod.Logger.Notification("[ChaosCast] Twitch EventSub disabled, using Streamer.bot only");
            }
        }

        private void StartTwitchEventSubClient()
        {
            try
            {
                var cfg = config.TwitchEventSub;

                if (string.IsNullOrWhiteSpace(cfg.TwitchClientId) ||
                    string.IsNullOrWhiteSpace(cfg.TwitchAccessToken) ||
                    string.IsNullOrWhiteSpace(cfg.TwitchChannelName))
                {
                    Mod.Logger.Error("[ChaosCast] Cannot start — TwitchClientId, TwitchAccessToken, and TwitchChannelName must all be set in config");
                    return;
                }

                twitchEventSubClient?.Stop();

                string fallback = (config.Targeting?.FallbackToStreamer == true)
                    ? (config.Security?.AuthorizedStreamerName ?? string.Empty)
                    : string.Empty;

                twitchEventSubClient = new TwitchEventSubClient(
                    cfg,
                    Mod.Logger,
                    pendingPackets,
                    fallback,
                    config.Logging?.EnableLogging ?? true);
                twitchEventSubClient.Start();

                Mod.Logger.Notification("[ChaosCast] Twitch EventSub client started for channel: {0}", cfg.TwitchChannelName);
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Failed to start EventSub client: {0}", ex.Message);
            }
        }

        private void DrainPendingPackets(float dt)
        {
            while (pendingPackets.TryDequeue(out var packet))
            {
                try
                {
                    clientChannel.SendPacket(packet);
                }
                catch (Exception ex)
                {
                    Mod.Logger.Error("[ChaosCast] Error sending queued packet: {0}", ex.Message);
                }
            }
        }

        private void OnClientReceivedKarmaUpdate(KarmaUpdatePacket packet)
        {
            try
            {
                if (karmaHud != null)
                {
                    karmaHud.UpdateKarma(packet.KarmaValue, packet.TierName, packet.ActiveEffects);
                }

                imguiDashboardData?.UpdateKarma(packet.KarmaValue, packet.TierName, packet.ActiveEffects);

                if (config.Logging.EnableLogging)
                    Mod.Logger.Debug("[ChaosCast] Karma HUD updated: {0} = {1} ({2})", packet.PlayerName, packet.KarmaValue, packet.TierName);
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error processing karma update: {0}", ex.Message);
            }
        }

        private void OnClientReceivedEscalationUpdate(EscalationUpdatePacket packet)
        {
            try
            {
                if (escalationHud != null)
                {
                    escalationHud.UpdateMeter(packet.MeterValue, packet.CurrentThreshold, packet.ThresholdName);
                }

                imguiDashboardData?.UpdateEscalation(packet.MeterValue, packet.CurrentThreshold, packet.ThresholdName);

                if (config.Logging.EnableLogging)
                    Mod.Logger.Debug("[ChaosCast] Escalation HUD updated: {0:F1}% - {1}", packet.MeterValue, packet.ThresholdName);
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error processing escalation update: {0}", ex.Message);
            }
        }

        private void OnClientReceivedBountyUpdate(BountyUpdatePacket packet)
        {
            try
            {
                if (bountyHud != null)
                {
                    bountyHud.UpdateBounty(packet.BountyCount, packet.Threshold);
                }

                imguiDashboardData?.UpdateBounty(packet.BountyCount, packet.Threshold);

                if (config.Logging.EnableLogging)
                    Mod.Logger.Debug("[ChaosCast] Bounty HUD updated: {0} = {1}/{2}", packet.PlayerName, packet.BountyCount, packet.Threshold);
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error processing bounty update: {0}", ex.Message);
            }
        }

        private void LoadConfiguration(ICoreAPI api)
        {
            try
            {
                configPath = Path.Combine(api.GetOrCreateDataPath(Path.Combine("ModConfig", "ChaosCast")), ConfigFileName);

                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    config = JsonConvert.DeserializeObject<ChaosCastConfig>(json);
                    Mod.Logger.Notification("[ChaosCast] Configuration loaded from {0}", configPath);

                    var defaults = ChaosCastConfig.CreateDefault();
                    bool updated = false;

                    // Ensure all nested sections exist (handles old flat configs or partial JSON)
                    config.Security ??= defaults.Security;
                    config.Http ??= defaults.Http;
                    config.Logging ??= defaults.Logging;
                    config.Targeting ??= defaults.Targeting;
                    config.Temporal ??= defaults.Temporal;
                    config.Forge ??= defaults.Forge;
                    config.Spawning ??= defaults.Spawning;
                    config.Environment ??= defaults.Environment;
                    config.PlayerEffects ??= defaults.PlayerEffects;
                    config.ItemDrops ??= defaults.ItemDrops;
                    config.Cooldowns ??= defaults.Cooldowns;
                    config.ChainReactions ??= defaults.ChainReactions;
                    config.Voting ??= defaults.Voting;
                    config.Statistics ??= defaults.Statistics;
                    config.Karma ??= defaults.Karma;
                    config.DataDrivenActions ??= defaults.DataDrivenActions;
                    config.ModdedPools ??= defaults.ModdedPools;
                    config.CustomActions ??= defaults.CustomActions;
                    config.Escalation ??= defaults.Escalation;
                    config.Bounties ??= defaults.Bounties;
                    config.Combos ??= defaults.Combos;
                    config.ImGuiDashboard ??= defaults.ImGuiDashboard;
                    config.TwitchEventSub ??= defaults.TwitchEventSub;
                    // Ensure new node editor config fields have defaults
                    if (!config.ImGuiDashboard.EnableNodeEditor && config.ImGuiDashboard.NodeEditorHotkey == null)
                        config.ImGuiDashboard.NodeEditorHotkey = "F8";

                    if (config.Security.EnableSecurity && string.IsNullOrWhiteSpace(config.Security.AuthorizedStreamerName))
                    {
                        Mod.Logger.Warning("[ChaosCast] Security is enabled but AuthorizedStreamerName is not set! Please configure the streamer's in-game name.");
                    }

                    if (config.Karma.KarmaActionWeights == null || config.Karma.KarmaActionWeights.Count == 0)
                    {
                        config.Karma.KarmaActionWeights = defaults.Karma.KarmaActionWeights;
                        updated = true;
                    }
                    if (config.Cooldowns.ActionCooldownOverrides == null)
                    {
                        config.Cooldowns.ActionCooldownOverrides = defaults.Cooldowns.ActionCooldownOverrides;
                        updated = true;
                    }
                    if (config.ChainReactions.ChaosActionPool == null)
                    {
                        config.ChainReactions.ChaosActionPool = defaults.ChainReactions.ChaosActionPool;
                        updated = true;
                    }
                    if (config.ChainReactions.BlessingActionPool == null)
                    {
                        config.ChainReactions.BlessingActionPool = defaults.ChainReactions.BlessingActionPool;
                        updated = true;
                    }

                    if (updated)
                    {
                        string updatedJson = JsonConvert.SerializeObject(config, Formatting.Indented);
                        File.WriteAllText(configPath, updatedJson);
                        Mod.Logger.Notification("[ChaosCast] Configuration updated with missing defaults and saved");
                    }

                    CustomActionValidator.ValidateAndLog(config, Mod.Logger);
                }
                else
                {
                    config = ChaosCastConfig.CreateDefault();
                    string json = JsonConvert.SerializeObject(config, Formatting.Indented);
                    File.WriteAllText(configPath, json);
                    Mod.Logger.Notification("[ChaosCast] Default configuration created at {0}", configPath);
                    Mod.Logger.Warning("[ChaosCast] Please configure AuthorizedStreamerName in the config file!");
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error loading configuration: {0}", ex.Message);
                config = ChaosCastConfig.CreateDefault();
            }
        }

        private async Task ListenForStreamerBotEvents()
        {
            while (isListening && httpListener != null && httpListener.IsListening)
            {
                try
                {
                    var context = await httpListener.GetContextAsync();
                    _ = Task.Run(() => HandleHttpRequest(context));
                }
                catch (HttpListenerException)
                {
                    if (!isListening) break;
                }
                catch (Exception ex)
                {
                    Mod.Logger.Error("[ChaosCast] Error in HTTP listener: {0}", ex.Message);
                }
            }
        }

        private void HandleHttpRequest(HttpListenerContext context)
        {
            try
            {
                if (!context.Request.IsWebSocketRequest && context.Request.HttpMethod.ToUpperInvariant() != "POST")
                {
                    context.Response.StatusCode = 405;
                    byte[] errorBytes = Encoding.UTF8.GetBytes("{\"status\":\"error\",\"message\":\"Only POST requests are accepted\"}");
                    context.Response.OutputStream.Write(errorBytes, 0, errorBytes.Length);
                    context.Response.Close();
                    return;
                }

                if (context.Request.IsWebSocketRequest)
                {
                    context.Response.StatusCode = 400;
                    byte[] errorBytes = Encoding.UTF8.GetBytes("{\"status\":\"error\",\"message\":\"WebSocket not supported, use HTTP POST\"}");
                    context.Response.OutputStream.Write(errorBytes, 0, errorBytes.Length);
                    context.Response.Close();
                    return;
                }

                using (var reader = new System.IO.StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
                {
                    string jsonPayload = reader.ReadToEnd();

                    if (string.IsNullOrWhiteSpace(jsonPayload))
                    {
                        context.Response.StatusCode = 400;
                        context.Response.ContentType = "application/json";
                        byte[] emptyErr = Encoding.UTF8.GetBytes("{\"status\":\"error\",\"message\":\"Empty request body\"}");
                        context.Response.OutputStream.Write(emptyErr, 0, emptyErr.Length);
                        return;
                    }

                    if (config.Logging.EnableLogging)
                    {
                        Mod.Logger.Notification("[ChaosCast] Received payload: {0}", jsonPayload);
                    }

                    JObject json;
                    try
                    {
                        json = JObject.Parse(jsonPayload);
                    }
                    catch (JsonReaderException jex)
                    {
                        Mod.Logger.Warning("[ChaosCast] Malformed JSON received: {0}", jex.Message);
                        context.Response.StatusCode = 400;
                        context.Response.ContentType = "application/json";
                        byte[] parseErr = Encoding.UTF8.GetBytes($"{{\"status\":\"error\",\"message\":\"Malformed JSON: {EscapeJsonString(jex.Message)}\"}}");
                        context.Response.OutputStream.Write(parseErr, 0, parseErr.Length);
                        return;
                    }

                    string actionId = json["action"]?.ToString() ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(actionId))
                    {
                        Mod.Logger.Warning("[ChaosCast] Payload missing 'action' field");
                        context.Response.StatusCode = 400;
                        context.Response.ContentType = "application/json";
                        byte[] actionErr = Encoding.UTF8.GetBytes("{\"status\":\"error\",\"message\":\"Missing required 'action' field\"}");
                        context.Response.OutputStream.Write(actionErr, 0, actionErr.Length);
                        return;
                    }

                    string targetPlayer = json["target"]?.ToString() ?? string.Empty;
                    string triggeringViewer = json["viewer"]?.ToString() ?? json["user"]?.ToString() ?? "Unknown Viewer";
                    int cost = json["cost"]?.ToObject<int>() ?? 0;

                    var packet = new StreamerBotEventPacket
                    {
                        ActionId = actionId,
                        TargetPlayer = targetPlayer,
                        TriggeringViewer = triggeringViewer,
                        Cost = cost,
                        ExtraData = jsonPayload
                    };

                    pendingPackets.Enqueue(packet);

                    if (config.Logging.EnableLogging)
                    {
                        Mod.Logger.Notification("[ChaosCast] Queued action '{0}' from viewer '{1}' targeting '{2}'", 
                            actionId, triggeringViewer, string.IsNullOrWhiteSpace(targetPlayer) ? "none" : targetPlayer);
                    }

                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "application/json";
                    byte[] responseBytes = Encoding.UTF8.GetBytes(
                        $"{{\"status\":\"ok\",\"action\":\"{EscapeJsonString(actionId)}\",\"viewer\":\"{EscapeJsonString(triggeringViewer)}\",\"target\":\"{EscapeJsonString(targetPlayer)}\"}}");
                    context.Response.OutputStream.Write(responseBytes, 0, responseBytes.Length);
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error handling HTTP request: {0}\nStack: {1}", ex.Message, ex.StackTrace);
                try
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";
                    byte[] errorBytes = Encoding.UTF8.GetBytes($"{{\"status\":\"error\",\"message\":\"{EscapeJsonString(ex.Message)}\"}}");
                    context.Response.OutputStream.Write(errorBytes, 0, errorBytes.Length);
                }
                catch { }
            }
            finally
            {
                context.Response.Close();
            }
        }

        public override void StartServerSide(ICoreServerAPI api)
        {
            sapi = api;
            serverChannel = api.Network.GetChannel(ChannelName);

            LoadConfiguration(api);
            InitializeCooldownManager();

            // Managers are always initialized so that /cast reload can enable them later
            statisticsManager = new StatisticsManager();
            statisticsManager.Initialize(api);
            if (config.Statistics.EnableStatistics)
            {
                Mod.Logger.Notification("[ChaosCast] Statistics manager initialized");
            }

            votingManager = new VotingManager();

            karmaManager = new KarmaManager();
            karmaManager.Initialize(api, config);
            if (config.Karma.EnableKarma)
            {
                Mod.Logger.Notification("[ChaosCast] Karma system initialized");
            }

            // Phase 17: Initialize Escalation/Doom Meter system
            escalationManager = new EscalationManager();
            escalationManager.Initialize(api, config);
            if (config.Escalation.EnableEscalation)
            {
                Mod.Logger.Notification("[ChaosCast] Escalation/Doom Meter system initialized");
            }

            // Phase 18: Initialize Bounty Board system
            bountyManager = new BountyManager();
            bountyManager.Initialize(api, config);
            if (config.Bounties.EnableBounties)
            {
                Mod.Logger.Notification("[ChaosCast] Bounty Board system initialized (threshold: {0})", config.Bounties.BountyThreshold);
            }

            // Phase 19: Initialize Combo System
            comboTracker = new ComboTracker();
            comboTracker.Initialize(api, config, karmaManager);
            if (config.Combos.EnableCombos)
            {
                Mod.Logger.Notification("[ChaosCast] Combo System initialized (window: {0}s, min viewers: {1})", 
                    config.Combos.ComboWindowSeconds, config.Combos.ComboMinViewers);
            }

            // Phase 30: Initialize data-driven action system
            if (config.DataDrivenActions.EnableDataDrivenActions)
            {
                actionRegistry = new ActionRegistry();
                actionRegistry.Initialize(api, config.DataDrivenActions.ActionDefinitionsPath);

                effectExecutor = new EffectExecutor();
                effectExecutor.Initialize(api);

                Mod.Logger.Notification("[ChaosCast] Data-driven action system initialized ({0} actions loaded)", actionRegistry.Count);

            }
            else
            {
                Mod.Logger.Debug("[ChaosCast] Data-driven actions disabled, using hardcoded switch statement");
            }

            serverChannel.SetMessageHandler<StreamerBotEventPacket>(OnServerReceivedPacket);
            serverChannel.SetMessageHandler<ReloadActionsPacket>(OnServerReceivedReloadRequest);

            if (config.ModdedPools.EnableModdedItemPools)
            {
                config.ModdedPools.ModdedToolDropItems = ForgeHelper.ValidateModdedPool(config.ModdedPools.ModdedToolDropItems, sapi, "ModdedToolDrop");
                config.ModdedPools.ModdedFoodDropItems = ForgeHelper.ValidateModdedPool(config.ModdedPools.ModdedFoodDropItems, sapi, "ModdedFoodDrop");
                config.ModdedPools.ModdedTrashItems = ForgeHelper.ValidateModdedPool(config.ModdedPools.ModdedTrashItems, sapi, "ModdedTrash");
                config.ModdedPools.ModdedBlessingItems = ForgeHelper.ValidateModdedPool(config.ModdedPools.ModdedBlessingItems, sapi, "ModdedBlessing");
                int totalModded = config.ModdedPools.ModdedToolDropItems.Length + config.ModdedPools.ModdedFoodDropItems.Length + config.ModdedPools.ModdedTrashItems.Length + config.ModdedPools.ModdedBlessingItems.Length;
                Mod.Logger.Notification("[ChaosCast] Modded item pools validated: {0} items across 4 pools (tool:{1}, food:{2}, trash:{3}, blessing:{4})",
                    totalModded, config.ModdedPools.ModdedToolDropItems.Length, config.ModdedPools.ModdedFoodDropItems.Length, config.ModdedPools.ModdedTrashItems.Length, config.ModdedPools.ModdedBlessingItems.Length);
            }

            api.RegisterCommand("cast", "ChaosCast integration commands", "[reload|status|cooldown|stats|vote|karma|custom]", OnStreamerBotCommand, "root");
            
            Mod.Logger.Notification("[ChaosCast] Server-side packet handler registered");
            
            if (config.Security.EnableSecurity)
            {
                string authDisplay = !string.IsNullOrWhiteSpace(config.Security.AuthorizedStreamerName)
                    ? config.Security.AuthorizedStreamerName
                    : (!string.IsNullOrWhiteSpace(config.Security.AuthorizedStreamerUID) ? $"UID:{config.Security.AuthorizedStreamerUID}" : "NOT SET");
                Mod.Logger.Notification("[ChaosCast] Security enabled. Authorized player: {0}", authDisplay);
            }
            else
            {
                Mod.Logger.Warning("[ChaosCast] Security is DISABLED. Any player can trigger actions!");
            }

            api.Event.RegisterGameTickListener((dt) => OnServerTick(dt), 1000);
            Mod.Logger.Notification("[ChaosCast] Sanctuary update system registered");

            api.Event.GameWorldSave += OnWorldSave;

            api.Event.PlayerJoin += OnPlayerJoinSendKarma;
            api.Event.PlayerJoin += OnPlayerJoinSendEscalation;
            api.Event.PlayerJoin += OnPlayerJoinSendBounty;
        }

        private void OnPlayerJoinSendKarma(IServerPlayer player)
        {
            try
            {
                if (!config.Karma.EnableKarma) return;

                int karma = karmaManager.GetKarma(player.PlayerName);
                if (karma != 0)
                {
                    string tierName = KarmaManager.GetTierDisplayName(karmaManager.GetTier(player.PlayerName));
                    SendKarmaUpdate(player.PlayerName, karma, tierName);
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error sending karma on join for {0}: {1}", player.PlayerName, ex.Message);
            }
        }

        private void OnPlayerJoinSendEscalation(IServerPlayer player)
        {
            try
            {
                if (!config.Escalation.EnableEscalation || escalationManager == null || escalationManager.MeterValue <= 0) return;

                var packet = new EscalationUpdatePacket
                {
                    MeterValue = escalationManager.MeterValue,
                    CurrentThreshold = escalationManager.CurrentThreshold,
                    ThresholdName = EscalationManager.ThresholdNames[escalationManager.CurrentThreshold]
                };

                serverChannel.SendPacket(packet, player);
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error sending escalation on join for {0}: {1}", player.PlayerName, ex.Message);
            }
        }

        private void OnPlayerJoinSendBounty(IServerPlayer player)
        {
            try
            {
                if (!config.Bounties.EnableBounties || bountyManager == null) return;

                int bounty = bountyManager.GetBounty(player.PlayerName);
                if (bounty <= 0) return;

                var packet = new BountyUpdatePacket
                {
                    PlayerName = player.PlayerName,
                    BountyCount = bounty,
                    Threshold = config.Bounties.BountyThreshold
                };

                serverChannel.SendPacket(packet, player);
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error sending bounty on join for {0}: {1}", player.PlayerName, ex.Message);
            }
        }

        private void OnServerTick(float dt)
        {
            TemporalSanctuaryManager.UpdateSanctuaries(sapi);
            cooldownManager?.CleanupExpired();

            if (config.Karma.EnableKarma)
            {
                karmaManager?.ApplyKarmaEffects();
            }

            // Phase 17: Update Escalation system
            if (config.Escalation.EnableEscalation && escalationManager != null)
            {
                escalationManager.UpdateThresholdEffects();
                escalationManager.ApplyDecay(dt);
            }

            // Phase 18: Process bounty punishments and cleanup
            if (config.Bounties.EnableBounties && bountyManager != null)
            {
                // Execute any queued punishments
                var punishments = bountyManager.GetQueuedPunishments();
                foreach (var (playerName, action) in punishments)
                {
                    var target = sapi.World.AllOnlinePlayers.FirstOrDefault(p => 
                        p.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase)) as IServerPlayer;

                    if (target != null)
                    {
                        sapi.Event.EnqueueMainThreadTask(() =>
                        {
                            ExecuteAction(action, target.PlayerName, target, "BountySystem", "");
                        }, "bountyPunishment");
                    }
                }

                // Cleanup expired viewer cooldowns
                bountyManager.CleanupExpiredCooldowns();
            }
        }

        private void OnWorldSave()
        {
            try
            {
                karmaManager?.SaveToWorld();
                escalationManager?.SaveToWorld();
                bountyManager?.SaveToWorld();
                statisticsManager?.SaveToWorld();

                Mod.Logger.Debug("[ChaosCast] All manager data saved to world");
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error during world save: {0}", ex.Message);
            }
        }

        private void OnServerReceivedReloadRequest(IServerPlayer fromPlayer, ReloadActionsPacket packet)
        {
            try
            {
                if (actionRegistry == null) return;

                sapi.Event.EnqueueMainThreadTask(() =>
                {
                    actionRegistry.LoadDefinitions();
                    Mod.Logger.Notification("[ChaosCast] ActionDefinitions hot-reloaded via node editor (requested by {0}, {1} actions loaded)",
                        packet.RequestedBy, actionRegistry.Count);
                }, "reloadActions");
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error processing reload request: {0}", ex.Message);
            }
        }

        private void OnStreamerBotCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            string subCommand = args.PopWord();
            switch (subCommand?.ToLowerInvariant())
            {
                case "reload":
                    LoadConfiguration(sapi);
                    InitializeCooldownManager();
                    karmaManager.UpdateConfig(config);
                    escalationManager.UpdateConfig(config);
                    bountyManager.UpdateConfig(config);
                    comboTracker.UpdateConfig(config);
                    actionRegistry?.LoadDefinitions();

                    // Reconnect EventSub client with updated config (client-side only, but config reloads on server too)
                    if (twitchEventSubClient != null)
                    {
                        twitchEventSubClient.Stop();
                        twitchEventSubClient = null;
                    }

                    player.SendMessage(groupId, "[ChaosCast] Configuration reloaded successfully!", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Configuration reloaded by {0}", player.PlayerName);
                    break;

                case "status":
                    player.SendMessage(groupId, $"[ChaosCast] Status:", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Security: {(config.Security.EnableSecurity ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Authorized Player: {(string.IsNullOrWhiteSpace(config.Security.AuthorizedStreamerName) ? "NOT SET" : config.Security.AuthorizedStreamerName)}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Cooldowns: {(config.Cooldowns.EnableCooldowns ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    if (config.Cooldowns.EnableCooldowns)
                    {
                        player.SendMessage(groupId, $"  Action CD: {config.Cooldowns.DefaultActionCooldown}s | Viewer CD: {config.Cooldowns.DefaultViewerCooldown}s | Global CD: {config.Cooldowns.GlobalCooldown}s", EnumChatType.Notification);
                        player.SendMessage(groupId, $"  Active cooldowns: {cooldownManager.ActiveCooldownCount()}", EnumChatType.Notification);
                    }
                    player.SendMessage(groupId, $"  Statistics: {(config.Statistics.EnableStatistics ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Karma: {(config.Karma.EnableKarma ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Escalation: {(config.Escalation.EnableEscalation ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    if (config.Escalation.EnableEscalation && escalationManager != null)
                    {
                        player.SendMessage(groupId, $"    Doom Meter: {escalationManager.GetStatusText()}", EnumChatType.Notification);
                    }
                    player.SendMessage(groupId, $"  Bounties: {(config.Bounties.EnableBounties ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    if (config.Bounties.EnableBounties && bountyManager != null)
                    {
                        var activeBounties = bountyManager.GetAllBounties();
                        player.SendMessage(groupId, $"    Active Bounties: {activeBounties.Count} (threshold: {config.Bounties.BountyThreshold})", EnumChatType.Notification);
                    }
                    player.SendMessage(groupId, $"  Combos: {(config.Combos.EnableCombos ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    if (config.Combos.EnableCombos && comboTracker != null)
                    {
                        var (darkCount, lightCount, uniqueViewers) = comboTracker.GetWindowStats();
                        player.SendMessage(groupId, $"    Window: {darkCount} dark, {lightCount} light, {uniqueViewers} unique viewers ({config.Combos.ComboWindowSeconds}s)", EnumChatType.Notification);
                    }
                    if (config.CustomActions.EnableCustomActions && config.CustomActions != null && config.CustomActions.CustomActions.Count > 0)
                    {
                        int enabled = 0;
                        int disabled = 0;
                        foreach (var ca in config.CustomActions.CustomActions.Values)
                        {
                            if (ca.Enabled) enabled++; else disabled++;
                        }
                        player.SendMessage(groupId, $"  Custom Actions: {enabled} enabled, {disabled} disabled", EnumChatType.Notification);
                    }
                    else
                    {
                        player.SendMessage(groupId, $"  Custom Actions: {(config.CustomActions.EnableCustomActions ? "ENABLED (none defined)" : "DISABLED")}", EnumChatType.Notification);
                    }

                    // Twitch EventSub status
                    if (config.TwitchEventSub != null)
                    {
                        string inputMode = config.TwitchEventSub.TwitchInputMode ?? "both";
                        player.SendMessage(groupId, $"  Input Mode: {inputMode}", EnumChatType.Notification);

                        if (config.TwitchEventSub.EnableTwitchEventSub)
                        {
                            string connState = twitchEventSubClient?.IsConnected == true ? "Connected" : "Disconnected";
                            player.SendMessage(groupId, $"  Twitch EventSub: {connState}", EnumChatType.Notification);
                            player.SendMessage(groupId, $"  Twitch Channel: {config.TwitchEventSub.TwitchChannelName}", EnumChatType.Notification);
                            player.SendMessage(groupId, $"  Mapped Redeems: {config.TwitchEventSub.TwitchRedeemMappings?.Count ?? 0}", EnumChatType.Notification);
                            player.SendMessage(groupId, $"  Mapped Commands: {config.TwitchEventSub.TwitchCommandMappings?.Count ?? 0}", EnumChatType.Notification);
                        }
                        else
                        {
                            player.SendMessage(groupId, "  Twitch EventSub: Disabled", EnumChatType.Notification);
                        }
                    }
                    break;

                case "cooldown":
                    HandleCooldownCommand(player, groupId, args);
                    break;

                case "stats":
                    HandleStatsCommand(player, groupId, args);
                    break;

                case "vote":
                    HandleVoteAdminCommand(player, groupId, args);
                    break;

                case "karma":
                    HandleKarmaCommand(player, groupId, args);
                    break;

                case "custom":
                    HandleCustomCommand(player, groupId, args);
                    break;

                case "escalation":
                    HandleEscalationCommand(player, groupId, args);
                    break;

                case "bounty":
                    HandleBountyCommand(player, groupId, args);
                    break;

                case "combo":
                    HandleComboCommand(player, groupId, args);
                    break;

                case "twitch":
                    HandleTwitchCommand(player, groupId, args);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast [reload|status|cooldown|stats|vote|karma|custom|escalation|bounty|combo|twitch]", EnumChatType.CommandError);
                    break;
            }
        }

        private void HandleCooldownCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "reset":
                    string resetTarget = args.PopWord();
                    if (string.IsNullOrWhiteSpace(resetTarget) || resetTarget == "all")
                    {
                        cooldownManager.ResetAll();
                        player.SendMessage(groupId, "[ChaosCast] All cooldowns have been reset!", EnumChatType.CommandSuccess);
                        Mod.Logger.Notification("[ChaosCast] All cooldowns reset by {0}", player.PlayerName);
                    }
                    else
                    {
                        cooldownManager.ResetAction(resetTarget);
                        cooldownManager.ResetViewer(resetTarget);
                        player.SendMessage(groupId, $"[ChaosCast] Cooldowns reset for '{resetTarget}'", EnumChatType.CommandSuccess);
                    }
                    break;

                case "status":
                    player.SendMessage(groupId, $"[ChaosCast] Active cooldowns: {cooldownManager.ActiveCooldownCount()}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Enabled: {config.Cooldowns.EnableCooldowns}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Action: {config.Cooldowns.DefaultActionCooldown}s | Viewer: {config.Cooldowns.DefaultViewerCooldown}s | Global: {config.Cooldowns.GlobalCooldown}s", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Overrides: {config.Cooldowns.ActionCooldownOverrides.Count} action(s)", EnumChatType.Notification);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast cooldown [reset [all|actionName]|status]", EnumChatType.CommandError);
                    break;
            }
        }

        private void HandleStatsCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            if (!config.Statistics.EnableStatistics)
            {
                player.SendMessage(groupId, "[ChaosCast] Statistics tracking is disabled.", EnumChatType.CommandError);
                return;
            }

            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "actions":
                    player.SendMessage(groupId, "[ChaosCast] Top Actions:", EnumChatType.Notification);
                    foreach (string line in statisticsManager.GetTopActions())
                        player.SendMessage(groupId, line, EnumChatType.Notification);
                    break;

                case "viewers":
                    player.SendMessage(groupId, "[ChaosCast] Top Viewers:", EnumChatType.Notification);
                    foreach (string line in statisticsManager.GetTopViewers())
                        player.SendMessage(groupId, line, EnumChatType.Notification);
                    break;

                case "targets":
                    player.SendMessage(groupId, "[ChaosCast] Top Targets:", EnumChatType.Notification);
                    foreach (string line in statisticsManager.GetTopTargets())
                        player.SendMessage(groupId, line, EnumChatType.Notification);
                    break;

                case "reset":
                    statisticsManager.ResetAll();
                    statisticsManager.SaveToWorld();
                    player.SendMessage(groupId, "[ChaosCast] All statistics have been reset!", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Statistics reset by {0}", player.PlayerName);
                    break;

                default:
                    var uptime = statisticsManager.GetUptime();
                    var topAction = statisticsManager.GetMostTriggeredAction();
                    var topViewer = statisticsManager.GetMostActiveViewer();
                    var topTarget = statisticsManager.GetMostTargetedPlayer();

                    player.SendMessage(groupId, $"[ChaosCast] Statistics:", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Total actions: {statisticsManager.TotalActionsProcessed}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Top action: {topAction.Name} ({topAction.Count}x)", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Top viewer: {topViewer.Name} ({topViewer.Count}x)", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Top target: {topTarget.Name} ({topTarget.Count}x)", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Uptime: {uptime.Hours}h {uptime.Minutes}m {uptime.Seconds}s", EnumChatType.Notification);
                    break;
            }
        }

        private void HandleVoteAdminCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "cancel":
                    if (votingManager.IsVoteActive)
                    {
                        votingManager.CancelVote();
                        player.SendMessage(groupId, "[ChaosCast] Vote cancelled.", EnumChatType.CommandSuccess);
                    }
                    else
                    {
                        player.SendMessage(groupId, "[ChaosCast] No active vote to cancel.", EnumChatType.CommandError);
                    }
                    break;

                case "status":
                    if (votingManager.IsVoteActive)
                    {
                        var tally = votingManager.GetCurrentTally();
                        player.SendMessage(groupId, $"[ChaosCast] Active vote: {votingManager.ActiveVoteCategory}", EnumChatType.Notification);
                        foreach (var kvp in tally)
                            player.SendMessage(groupId, $"  Option {kvp.Key}: {kvp.Value} votes", EnumChatType.Notification);
                    }
                    else
                    {
                        player.SendMessage(groupId, "[ChaosCast] No active vote.", EnumChatType.Notification);
                    }
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast vote [cancel|status]", EnumChatType.CommandError);
                    break;
            }
        }

        private void HandleCustomCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            if (!config.CustomActions.EnableCustomActions)
            {
                player.SendMessage(groupId, "[ChaosCast] Custom actions are disabled.", EnumChatType.CommandError);
                return;
            }

            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "list":
                    if (config.CustomActions == null || config.CustomActions.CustomActions.Count == 0)
                    {
                        player.SendMessage(groupId, "[ChaosCast] No custom actions defined.", EnumChatType.Notification);
                        return;
                    }
                    player.SendMessage(groupId, $"[ChaosCast] Custom Actions ({config.CustomActions.CustomActions.Count}):", EnumChatType.Notification);
                    foreach (var kvp in config.CustomActions.CustomActions)
                    {
                        string displayName = !string.IsNullOrWhiteSpace(kvp.Value.DisplayName) ? kvp.Value.DisplayName : kvp.Key;
                        string status = kvp.Value.Enabled ? "ON" : "OFF";
                        int stepCount = kvp.Value.Steps?.Count ?? 0;
                        player.SendMessage(groupId, $"  {kvp.Key} — \"{displayName}\" ({stepCount} steps) [{status}]", EnumChatType.Notification);
                    }
                    break;

                case "info":
                    string infoId = args.PopWord();
                    if (string.IsNullOrWhiteSpace(infoId))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast custom info <actionId>", EnumChatType.CommandError);
                        return;
                    }
                    if (config.CustomActions == null || !config.CustomActions.CustomActions.TryGetValue(infoId, out var infoDef))
                    {
                        player.SendMessage(groupId, $"[ChaosCast] Custom action '{infoId}' not found.", EnumChatType.CommandError);
                        return;
                    }
                    string infoDisplay = !string.IsNullOrWhiteSpace(infoDef.DisplayName) ? infoDef.DisplayName : infoId;
                    player.SendMessage(groupId, $"[ChaosCast] Custom Action: {infoId}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Display Name: {infoDisplay}", EnumChatType.Notification);
                    if (!string.IsNullOrWhiteSpace(infoDef.Description))
                        player.SendMessage(groupId, $"  Description: {infoDef.Description}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Enabled: {infoDef.Enabled}", EnumChatType.Notification);
                    if (infoDef.KarmaWeight.HasValue)
                        player.SendMessage(groupId, $"  Karma Weight: {infoDef.KarmaWeight.Value}", EnumChatType.Notification);
                    if (infoDef.CooldownOverride.HasValue)
                        player.SendMessage(groupId, $"  Cooldown Override: {infoDef.CooldownOverride.Value}s", EnumChatType.Notification);
                    if (infoDef.Steps != null)
                    {
                        for (int i = 0; i < infoDef.Steps.Count; i++)
                        {
                            var step = infoDef.Steps[i];
                            string stepInfo = $"  Step {i + 1}: {step.Action}";
                            if (step.Delay > 0) stepInfo += $" (delay: {step.Delay}ms)";
                            if (step.RepeatCount > 1) stepInfo += $" (x{step.RepeatCount})";
                            if (!string.IsNullOrWhiteSpace(step.Condition)) stepInfo += $" [if {step.Condition}]";
                            if (!string.IsNullOrWhiteSpace(step.OverrideTarget)) stepInfo += $" → {step.OverrideTarget}";
                            player.SendMessage(groupId, stepInfo, EnumChatType.Notification);
                        }
                    }
                    break;

                case "enable":
                    string enableId = args.PopWord();
                    if (string.IsNullOrWhiteSpace(enableId))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast custom enable <actionId>", EnumChatType.CommandError);
                        return;
                    }
                    if (config.CustomActions == null || !config.CustomActions.CustomActions.TryGetValue(enableId, out var enableDef))
                    {
                        player.SendMessage(groupId, $"[ChaosCast] Custom action '{enableId}' not found.", EnumChatType.CommandError);
                        return;
                    }
                    enableDef.Enabled = true;
                    player.SendMessage(groupId, $"[ChaosCast] Custom action '{enableId}' ENABLED.", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Custom action '{0}' enabled by {1}", enableId, player.PlayerName);
                    break;

                case "disable":
                    string disableId = args.PopWord();
                    if (string.IsNullOrWhiteSpace(disableId))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast custom disable <actionId>", EnumChatType.CommandError);
                        return;
                    }
                    if (config.CustomActions == null || !config.CustomActions.CustomActions.TryGetValue(disableId, out var disableDef))
                    {
                        player.SendMessage(groupId, $"[ChaosCast] Custom action '{disableId}' not found.", EnumChatType.CommandError);
                        return;
                    }
                    disableDef.Enabled = false;
                    player.SendMessage(groupId, $"[ChaosCast] Custom action '{disableId}' DISABLED.", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Custom action '{0}' disabled by {1}", disableId, player.PlayerName);
                    break;

                case "test":
                    string testId = args.PopWord();
                    if (string.IsNullOrWhiteSpace(testId))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast custom test <actionId>", EnumChatType.CommandError);
                        return;
                    }
                    if (config.CustomActions == null || !config.CustomActions.CustomActions.TryGetValue(testId, out var testDef))
                    {
                        player.SendMessage(groupId, $"[ChaosCast] Custom action '{testId}' not found.", EnumChatType.CommandError);
                        return;
                    }
                    string testDisplay = !string.IsNullOrWhiteSpace(testDef.DisplayName) ? testDef.DisplayName : testId;
                    player.SendMessage(groupId, $"[ChaosCast] Testing custom action '{testDisplay}'...", EnumChatType.Notification);
                    CustomActionExecutor.Execute(testId, testDef, player.PlayerName, player,
                        player.PlayerName, string.Empty, sapi, config, karmaManager, ExecuteAction);
                    Mod.Logger.Notification("[ChaosCast] Custom action '{0}' test-executed by {1}", testId, player.PlayerName);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast custom [list|info|enable|disable|test] <actionId>", EnumChatType.CommandError);
                    break;
            }
        }

        private void InitializeCooldownManager()
        {
            cooldownManager = new CooldownManager
            {
                EnableCooldowns = config.Cooldowns.EnableCooldowns,
                DefaultActionCooldown = config.Cooldowns.DefaultActionCooldown,
                DefaultViewerCooldown = config.Cooldowns.DefaultViewerCooldown,
                GlobalCooldown = config.Cooldowns.GlobalCooldown,
                ActionCooldownOverrides = config.Cooldowns.ActionCooldownOverrides ?? new System.Collections.Generic.Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
            };

            Mod.Logger.Notification("[ChaosCast] Cooldown manager initialized (Enabled: {0}, Action: {1}s, Viewer: {2}s, Global: {3}s, Overrides: {4})",
                config.Cooldowns.EnableCooldowns, config.Cooldowns.DefaultActionCooldown, config.Cooldowns.DefaultViewerCooldown, config.Cooldowns.GlobalCooldown,
                config.Cooldowns.ActionCooldownOverrides?.Count ?? 0);
        }

        private void OnServerReceivedPacket(IServerPlayer fromPlayer, StreamerBotEventPacket packet)
        {
            try
            {
                if (config.Security.EnableSecurity)
                {
                    bool isAuthorized = false;

                    if (!string.IsNullOrWhiteSpace(config.Security.AuthorizedStreamerName))
                    {
                        isAuthorized = fromPlayer.PlayerName.Equals(config.Security.AuthorizedStreamerName, StringComparison.OrdinalIgnoreCase);
                    }
                    else if (!string.IsNullOrWhiteSpace(config.Security.AuthorizedStreamerUID))
                    {
                        isAuthorized = fromPlayer.PlayerUID == config.Security.AuthorizedStreamerUID;
                    }
                    else
                    {
                        Mod.Logger.Warning("[ChaosCast] Security is enabled but no AuthorizedStreamerName is set! All packets will be blocked.");
                    }

                    if (!isAuthorized)
                    {
                        if (config.Logging.LogSecurityViolations)
                        {
                            Mod.Logger.Warning("[ChaosCast] SECURITY VIOLATION: Player '{0}' attempted to send action '{1}' but is not authorized (expected: '{2}')!",
                                fromPlayer.PlayerName, packet.ActionId, config.Security.AuthorizedStreamerName);
                        }

                        sapi.SendMessageToGroup(
                            GlobalConstants.GeneralChatGroup,
                            $"[ChaosCast] Unauthorized action attempt blocked from {fromPlayer.PlayerName}",
                            EnumChatType.CommandError
                        );
                        return;
                    }
                }
                
                if (config.Logging.EnableLogging)
                {
                    Mod.Logger.Notification("[ChaosCast] Received packet from {0}: ActionId={1}, TargetPlayer={2}", 
                        fromPlayer.PlayerName, packet.ActionId, packet.TargetPlayer);
                }
                
                sapi.Event.EnqueueMainThreadTask(() =>
                {
                    ExecuteGameLogic(packet.ActionId, packet.TargetPlayer, fromPlayer, packet.TriggeringViewer, packet.ExtraData);
                }, "streamerBotAction");
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error processing packet: {0}", ex.Message);
            }
        }

        private void ExecuteGameLogic(string actionId, string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer, string extraData = "")
        {
            if (string.IsNullOrWhiteSpace(actionId))
            {
                Mod.Logger.Warning("[ChaosCast] Received packet with empty action ID from {0}", fromPlayer?.PlayerName ?? "unknown");
                return;
            }

            string normalizedAction = actionId.ToLowerInvariant();

            try
            {
                if (normalizedAction != "ping")
                {
                    var cooldownResult = cooldownManager.CheckCooldown(normalizedAction, triggeringViewer);
                    if (!cooldownResult.IsAllowed)
                    {
                        sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                            $"[Cooldown] {cooldownResult.Reason}", EnumChatType.CommandError);

                        if (config.Logging.EnableLogging)
                            Mod.Logger.Debug("[ChaosCast] Cooldown blocked: action={0}, viewer={1}, reason={2}", actionId, triggeringViewer, cooldownResult.Reason);

                        return;
                    }
                }

                ExecuteAction(normalizedAction, targetPlayer, fromPlayer, triggeringViewer, extraData);

                if (normalizedAction != "ping")
                {
                    cooldownManager.ApplyCooldown(normalizedAction, triggeringViewer);
                }

                if (config.Statistics.EnableStatistics && normalizedAction != "ping")
                {
                    statisticsManager?.RecordAction(normalizedAction, triggeringViewer, targetPlayer);
                }

                if (config.Karma.EnableKarma && normalizedAction != "ping")
                {
                    int weight = karmaManager.GetKarmaWeight(normalizedAction);
                    Mod.Logger.Notification("[ChaosCast] Karma weight lookup: action='{0}', weight={1}, target='{2}', weightsNull={3}, weightsCount={4}",
                        normalizedAction, weight, targetPlayer, config.Karma.KarmaActionWeights == null, config.Karma.KarmaActionWeights?.Count ?? -1);
                    if (weight != 0 && !string.IsNullOrWhiteSpace(targetPlayer))
                    {
                        IServerPlayer resolvedTarget = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out _);
                        string karmaTarget = resolvedTarget?.PlayerName ?? targetPlayer;

                        int newKarma = karmaManager.AddKarma(karmaTarget, weight);
                        KarmaTier tier = karmaManager.GetTier(karmaTarget);
                        string tierName = KarmaManager.GetTierDisplayName(tier);

                        if (karmaManager.CheckTierTransition(karmaTarget, out KarmaTier oldTier, out KarmaTier newTier))
                        {
                            string oldName = KarmaManager.GetTierDisplayName(oldTier);
                            string newName = KarmaManager.GetTierDisplayName(newTier);

                            if (newTier < KarmaTier.Neutral)
                            {
                                SoundEffects.PlayAtPlayer("deepbell", resolvedTarget, sapi);
                                ParticleEffects.SpawnAtPlayer(ParticleType.Void, resolvedTarget, sapi);
                            }
                            else if (newTier > KarmaTier.Neutral)
                            {
                                SoundEffects.PlayAtPlayer("astral", resolvedTarget, sapi);
                                ParticleEffects.SpawnAtPlayer(ParticleType.Astral, resolvedTarget, sapi);
                            }

                            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                                $"[Karma] {karmaTarget} has become {newName}! (karma: {newKarma})",
                                EnumChatType.Notification);
                        }

                        SendKarmaUpdate(karmaTarget, newKarma, tierName);

                        if (config.Logging.EnableLogging)
                            Mod.Logger.Debug("[ChaosCast] Karma: {0} {1:+#;-#;0} → {2} ({3})", karmaTarget, weight, newKarma, tierName);
                    }
                }

                // Phase 17: Record action for Escalation/Doom Meter
                if (config.Escalation.EnableEscalation && normalizedAction != "ping" && escalationManager != null)
                {
                    escalationManager.RecordAction(normalizedAction);
                    SendEscalationUpdate();
                }

                // Phase 19: Check for combos
                if (config.Combos.EnableCombos && normalizedAction != "ping" && comboTracker != null)
                {
                    string comboType = comboTracker.RecordAction(triggeringViewer, normalizedAction, out string comboTarget, out IServerPlayer comboFromPlayer);

                    if (!string.IsNullOrEmpty(comboType))
                    {
                        // Combo triggered!
                        string comboEffect = comboTracker.SelectComboEffect(comboType);

                        if (!string.IsNullOrEmpty(comboEffect))
                        {
                            // Determine target for combo effect
                            string resolvedTarget = config.Combos.ComboTarget;
                            IServerPlayer targetForCombo = null;

                            if (resolvedTarget == "random")
                            {
                                // Pick random online player
                                var onlinePlayers = sapi.World.AllOnlinePlayers.OfType<IServerPlayer>().ToList();
                                if (onlinePlayers.Count > 0)
                                {
                                    targetForCombo = onlinePlayers[new Random().Next(onlinePlayers.Count)];
                                    resolvedTarget = targetForCombo.PlayerName;
                                }
                            }
                            else
                            {
                                targetForCombo = PlayerResolver.ResolveTarget(sapi, resolvedTarget, fromPlayer, config, out _);
                            }

                            // Announce combo
                            string comboIcon = comboType == "dark" ? ">>>" : "***";
                            string comboName = comboType.ToUpperInvariant();
                            sapi.BroadcastMessageToAllGroups(
                                $"{comboIcon} {comboName} COMBO! Chat coordinated -- bonus {comboType} effect incoming!",
                                EnumChatType.Notification);

                            // Fire combo effect with slight delay for dramatic effect
                            sapi.Event.RegisterCallback((dt) =>
                            {
                                if (targetForCombo != null)
                                {
                                    ExecuteAction(comboEffect, targetForCombo.PlayerName, targetForCombo, "ComboSystem", "");
                                }
                            }, 1000);

                            if (config.Logging.EnableLogging)
                            {
                                sapi.Logger.Notification("[ChaosCast] {0} combo triggered → {1} on {2}", 
                                    comboType, comboEffect, resolvedTarget);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] UNHANDLED ERROR in action '{0}': {1}\nViewer: {2} | Target: {3} | Player: {4}\nStack: {5}",
                    actionId, ex.Message, triggeringViewer, targetPlayer, fromPlayer?.PlayerName ?? "null", ex.StackTrace);

                try
                {
                    sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                        $"[ChaosCast] Action '{actionId}' failed: {ex.Message}", EnumChatType.CommandError);
                }
                catch { }
            }
        }

        private void SafeExecuteHandler(string actionName, string triggeringViewer, string targetPlayer, IServerPlayer fromPlayer, Action handlerAction)
        {
            try
            {
                handlerAction();
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error in '{0}' handler: {1}\nViewer: {2} | Target: {3} | Player: {4}",
                    actionName, ex.Message, triggeringViewer, targetPlayer, fromPlayer?.PlayerName ?? "null");

                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] Action '{actionName}' failed: {ex.Message}", EnumChatType.CommandError);
            }
        }

        private void ExecuteAction(string normalizedAction, string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer, string extraData)
        {
            // Phase 30: Check data-driven actions first (if enabled)
            if (config.DataDrivenActions.EnableDataDrivenActions && actionRegistry != null && effectExecutor != null)
            {
                if (actionRegistry.TryGetAction(normalizedAction, out var actionDef))
                {
                    // Resolve target player
                    IServerPlayer resolvedPlayer = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);

                    if (resolvedPlayer != null)
                    {
                        // Execute via data-driven system
                        var context = new EffectContext
                        {
                            TargetPlayer = resolvedPlayer,
                            Viewer = triggeringViewer,
                            Sapi = sapi,
                            ExtraData = extraData  // Pass dynamic parameters for teleport/give/etc.
                        };

                        effectExecutor.ExecuteAction(actionDef, context);

                        if (config.Logging.EnableLogging)
                        {
                            Mod.Logger.Notification("[ChaosCast] Executed data-driven action '{0}' on {1} (viewer: {2})", 
                                normalizedAction, resolvedPlayer.PlayerName, triggeringViewer);
                        }

                        return; // Action handled by data-driven system
                    }
                    else
                    {
                        string feedback = PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer);
                        sapi.SendMessageToGroup(
                            GlobalConstants.GeneralChatGroup,
                            $"[ChaosCast] {feedback}",
                            EnumChatType.CommandError
                        );
                        return;
                    }
                }
                // If not found in JSON, fall through to hardcoded switch below
            }

            // Fall back to hardcoded switch statement (Phase 30: Only unmigrated actions remain)
            // 36 actions now handled by JSON-driven system in ActionDefinitions.json
            // Remaining 17 actions require manager state or complex logic
            switch (normalizedAction)
            {
                    case "ping":
                        IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);

                        if (target != null)
                        {
                            string feedback = PlayerResolver.GetTargetingFeedback(targetPlayer, target, resolvedMethod, triggeringViewer);

                            if (config.Targeting.BroadcastTargetedActions)
                            {
                                sapi.SendMessageToGroup(
                                    GlobalConstants.GeneralChatGroup,
                                    $"[ChaosCast] {feedback}",
                                    EnumChatType.Notification
                                );
                            }
                            else
                            {
                                target.SendMessage(GlobalConstants.GeneralChatGroup, 
                                    $"[ChaosCast] You've been targeted by a Twitch action!", 
                                    EnumChatType.Notification);
                            }

                            if (config.Logging.EnableLogging)
                            {
                                Mod.Logger.Notification("[ChaosCast] Executed 'ping' action on {0} via {1}", 
                                    target.PlayerName, resolvedMethod);
                            }
                        }
                        else
                        {
                            string feedback = PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer);
                            sapi.SendMessageToGroup(
                                GlobalConstants.GeneralChatGroup,
                                $"[ChaosCast] {feedback}",
                                EnumChatType.CommandError
                            );
                        }
                        break;

                    case "temporalsanctuary":
                        SafeExecuteHandler("temporalsanctuary", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleTemporalSanctuary(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    // MIGRATED TO JSON: drifterinvasion, perfectheat, randomhorde, bossraid, teleport, give

                    case "chaos":
                        SafeExecuteHandler("chaos", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleChaos(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    case "blessing":
                        SafeExecuteHandler("blessing", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleBlessing(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    case "votespawn":
                        SafeExecuteHandler("votespawn", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleVoteSpawn(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    case "voteweather":
                        SafeExecuteHandler("voteweather", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleVoteWeather(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    case "votefate":
                        SafeExecuteHandler("votefate", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleVoteFate(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    case "vote":
                        SafeExecuteHandler("vote", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleVoteCast(triggeringViewer, extraData));
                        break;

                    case "purify":
                        SafeExecuteHandler("purify", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandlePurify(targetPlayer, fromPlayer, triggeringViewer, extraData));
                        break;

                    case "humble":
                        SafeExecuteHandler("humble", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleHumble(targetPlayer, fromPlayer, triggeringViewer, extraData));
                        break;

                    case "karmacheck":
                        SafeExecuteHandler("karmacheck", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleKarmaCheck(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    case "bounty":
                        SafeExecuteHandler("bounty", triggeringViewer, targetPlayer, fromPlayer,
                            () => HandleBounty(targetPlayer, fromPlayer, triggeringViewer));
                        break;

                    default:
                        if (config.CustomActions.EnableCustomActions && config.CustomActions != null
                            && config.CustomActions.CustomActions.TryGetValue(normalizedAction, out var customDef)
                            && customDef.Enabled)
                        {
                            string displayName = !string.IsNullOrWhiteSpace(customDef.DisplayName) ? customDef.DisplayName : normalizedAction;

                            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                                $"[ChaosCast] Custom action '{displayName}' triggered by {triggeringViewer}!",
                                EnumChatType.Notification);

                            CustomActionExecutor.Execute(normalizedAction, customDef, targetPlayer, fromPlayer,
                                triggeringViewer, extraData, sapi, config, karmaManager, ExecuteAction);

                            if (config.Logging.EnableLogging)
                                Mod.Logger.Notification("[ChaosCast] Custom action '{0}' ({1} steps) executed by {2}",
                                    normalizedAction, customDef.Steps?.Count ?? 0, triggeringViewer);
                        }
                        else
                        {
                            Mod.Logger.Warning("[ChaosCast] Unknown action: {0}", normalizedAction);
                            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                                $"[ChaosCast] Unknown action: '{normalizedAction}'", EnumChatType.CommandError);
                        }
                        break;
                }
        }

        // ═══════════════════════════════════════════════════════════════
        // REMAINING HARDCODED ACTION HANDLERS (17 actions)
        // Phase 30.5: 35 handler methods removed (migrated to JSON)
        // ═══════════════════════════════════════════════════════════════

        private void HandleTemporalSanctuary(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);

            if (target == null)
            {
                string failureFeedback = PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer);
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup, 
                    $"[ChaosCast] {failureFeedback}", EnumChatType.CommandError);
                return;
            }

            var targetPos = target.Entity.Pos.XYZ;

            TemporalSanctuaryManager.CreateSanctuary(
                targetPos, 
                config.Temporal.TemporalSanctuaryRadius, 
                config.Temporal.TemporalSanctuaryDuration, 
                triggeringViewer, 
                target.PlayerName);

            SoundEffects.PlayAtPlayer("astral", target, sapi);
            TemporalSanctuaryManager.SpawnSanctuaryParticles(targetPos, config.Temporal.TemporalSanctuaryRadius, sapi);

            string successFeedback = PlayerResolver.GetTargetingFeedback(targetPlayer, target, resolvedMethod, triggeringViewer);
            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup, 
                $"[Temporal Sanctuary] {successFeedback} A {config.Temporal.TemporalSanctuaryRadius:F0}-block sanctuary protects {target.PlayerName} for {config.Temporal.TemporalSanctuaryDuration:F0} seconds!", 
                EnumChatType.Notification);

            if (config.Logging.EnableLogging)
            {
                Mod.Logger.Notification("[ChaosCast] Temporal Sanctuary created at {0} (radius: {1}, duration: {2}s)", 
                    target.PlayerName, config.Temporal.TemporalSanctuaryRadius, config.Temporal.TemporalSanctuaryDuration);
            }
        }

        // MIGRATED TO JSON: HandleDrifterInvasion, HandlePerfectHeat, HandleRandomHorde, HandleBossRaid, HandleTeleport, HandleGive

        private void HandleChaos(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);
            if (target == null)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] {PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer)}", EnumChatType.CommandError);
                return;
            }

            var pool = ChainReactionHelper.GetChaosPool(config);
            var random = new Random();
            var selected = ChainReactionHelper.SelectRandomActions(pool, config.ChainReactions.ChaosActionCount, random);

            SoundEffects.PlayAtPlayer("deepbell", target, sapi);
            ParticleEffects.SpawnAtPlayer(ParticleType.Void, target, sapi);

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[CHAOS] {triggeringViewer} unleashed CHAOS on {target.PlayerName}! {selected.Length} events incoming...",
                EnumChatType.Notification);

            ChainReactionHelper.ExecuteChain(selected, config.ChainReactions.ChaosDelayMs, targetPlayer, fromPlayer, triggeringViewer, sapi, ExecuteAction);

            int finalDelay = selected.Length * config.ChainReactions.ChaosDelayMs + 500;
            sapi.Event.RegisterCallback((dt) =>
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[CHAOS] The chaos subsides... {selected.Length} events triggered on {target.PlayerName}!",
                    EnumChatType.Notification);
            }, finalDelay);

            if (config.Logging.EnableLogging)
                Mod.Logger.Notification("[ChaosCast] Chaos: {0} sub-actions on {1} by {2}: [{3}]",
                    selected.Length, target.PlayerName, triggeringViewer, string.Join(", ", selected));
        }

        private void HandleBlessing(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);
            if (target == null)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] {PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer)}", EnumChatType.CommandError);
                return;
            }

            var pool = ChainReactionHelper.GetBlessingPool(config);
            var random = new Random();
            var selected = ChainReactionHelper.SelectRandomActions(pool, config.ChainReactions.BlessingActionCount, random);

            SoundEffects.PlayAtPlayer("astral", target, sapi);
            ParticleEffects.SpawnAtPlayer(ParticleType.Astral, target, sapi);

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[BLESSING] {triggeringViewer} blessed {target.PlayerName} with divine favor! {selected.Length} blessings incoming...",
                EnumChatType.Notification);

            ChainReactionHelper.ExecuteChain(selected, config.ChainReactions.BlessingDelayMs, targetPlayer, fromPlayer, triggeringViewer, sapi, ExecuteAction);

            int finalDelay = selected.Length * config.ChainReactions.BlessingDelayMs + 500;
            sapi.Event.RegisterCallback((dt) =>
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[BLESSING] The blessings fade... {selected.Length} gifts bestowed upon {target.PlayerName}!",
                    EnumChatType.Notification);
            }, finalDelay);

            if (config.Logging.EnableLogging)
                Mod.Logger.Notification("[ChaosCast] Blessing: {0} sub-actions on {1} by {2}: [{3}]",
                    selected.Length, target.PlayerName, triggeringViewer, string.Join(", ", selected));
        }

        private void HandleVoteSpawn(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            if (!config.Voting.EnableVoting)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Voting is disabled!", EnumChatType.CommandError);
                return;
            }

            if (votingManager.IsVoteActive)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[VOTE] A vote is already in progress! Wait for it to finish.", EnumChatType.CommandError);
                return;
            }

            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out _);
            string[] options = { "Drifter", "Wolf", "Locust", "Chicken" };

            votingManager.StartVote("Mob Spawn", options, config.Voting.VoteDuration, config.Voting.VoteAnnounceInterval,
                triggeringViewer, targetPlayer, target, fromPlayer, sapi, (winner, name, from, viewer, extra) => ExecuteVoteWinner("spawn" + winner, name, from, viewer, extra));
        }

        private void HandleVoteWeather(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            if (!config.Voting.EnableVoting)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Voting is disabled!", EnumChatType.CommandError);
                return;
            }

            if (votingManager.IsVoteActive)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[VOTE] A vote is already in progress! Wait for it to finish.", EnumChatType.CommandError);
                return;
            }

            string[] options = { "Rain", "Storm", "ClearSky", "Night" };

            votingManager.StartVote("Weather", options, config.Voting.VoteDuration, config.Voting.VoteAnnounceInterval,
                triggeringViewer, targetPlayer, null, fromPlayer, sapi, ExecuteVoteWinner);
        }

        private void HandleVoteFate(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            if (!config.Voting.EnableVoting)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Voting is disabled!", EnumChatType.CommandError);
                return;
            }

            if (votingManager.IsVoteActive)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[VOTE] A vote is already in progress! Wait for it to finish.", EnumChatType.CommandError);
                return;
            }

            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out _);
            string[] options = { "Heal", "Poison", "Speed", "Slow" };

            votingManager.StartVote("Player Fate", options, config.Voting.VoteDuration, config.Voting.VoteAnnounceInterval,
                triggeringViewer, targetPlayer, target, fromPlayer, sapi, ExecuteVoteWinner);
        }

        private void HandleVoteCast(string triggeringViewer, string extraData)
        {
            if (!votingManager.IsVoteActive)
            {
                return;
            }

            try
            {
                var json = JObject.Parse(extraData);
                int choice = json["choice"]?.ToObject<int>() ?? json["vote"]?.ToObject<int>() ?? 0;

                if (choice > 0 && votingManager.CastVote(triggeringViewer, choice))
                {
                    if (config.Logging.EnableLogging)
                        Mod.Logger.Debug("[ChaosCast] Vote cast: {0} chose option {1}", triggeringViewer, choice);
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Warning("[ChaosCast] Invalid vote payload from {0}: {1}", triggeringViewer, ex.Message);
            }
        }

        private void ExecuteVoteWinner(string action, string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer, string extraData)
        {
            sapi.Event.EnqueueMainThreadTask(() =>
            {
                ExecuteAction(action.ToLowerInvariant(), targetPlayer, fromPlayer, triggeringViewer, extraData);
            }, "voteWinnerAction");
        }

        private void HandlePurify(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer, string extraData)
        {
            if (!config.Karma.EnableKarma)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Karma system is disabled!", EnumChatType.CommandError);
                return;
            }

            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);
            if (target == null)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] {PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer)}", EnumChatType.CommandError);
                return;
            }

            int currentKarma = karmaManager.GetKarma(target.PlayerName);
            if (currentKarma >= 0)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[Karma] {target.PlayerName} has no dark karma to purify! (karma: {currentKarma})",
                    EnumChatType.CommandError);
                return;
            }

            int cost = 0;
            try
            {
                var json = JObject.Parse(extraData);
                cost = json["cost"]?.ToObject<int>() ?? 0;
            }
            catch { }

            if (cost < config.Karma.KarmaPurifyCost)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[Karma] Purify requires {config.Karma.KarmaPurifyCost} channel points! (received: {cost})",
                    EnumChatType.CommandError);
                return;
            }

            int shift = Math.Min(config.Karma.KarmaPurifyAmount, Math.Abs(currentKarma));
            int newKarma = karmaManager.AddKarma(target.PlayerName, shift);
            KarmaTier tier = karmaManager.GetTier(target.PlayerName);
            string tierName = KarmaManager.GetTierDisplayName(tier);

            karmaManager.CheckTierTransition(target.PlayerName, out _, out _);

            SoundEffects.PlayAtPlayer("astral", target, sapi);
            ParticleEffects.SpawnAtPlayer(ParticleType.Astral, target, sapi);

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[Karma] {triggeringViewer} purified {target.PlayerName}! Karma shifted +{shift} → {newKarma} ({tierName})",
                EnumChatType.Notification);

            SendKarmaUpdate(target.PlayerName, newKarma, tierName);

            if (config.Logging.EnableLogging)
                Mod.Logger.Notification("[ChaosCast] Purify: {0} purified {1} (+{2}) → {3} ({4})",
                    triggeringViewer, target.PlayerName, shift, newKarma, tierName);
        }

        private void HandleHumble(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer, string extraData)
        {
            if (!config.Karma.EnableKarma)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Karma system is disabled!", EnumChatType.CommandError);
                return;
            }

            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);
            if (target == null)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] {PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer)}", EnumChatType.CommandError);
                return;
            }

            int currentKarma = karmaManager.GetKarma(target.PlayerName);
            if (currentKarma <= 0)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[Karma] {target.PlayerName} has no light karma to humble! (karma: {currentKarma})",
                    EnumChatType.CommandError);
                return;
            }

            int cost = 0;
            try
            {
                var json = JObject.Parse(extraData);
                cost = json["cost"]?.ToObject<int>() ?? 0;
            }
            catch { }

            if (cost < config.Karma.KarmaHumbleCost)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[Karma] Humble requires {config.Karma.KarmaHumbleCost} channel points! (received: {cost})",
                    EnumChatType.CommandError);
                return;
            }

            int shift = Math.Min(config.Karma.KarmaHumbleAmount, currentKarma);
            int newKarma = karmaManager.AddKarma(target.PlayerName, -shift);
            KarmaTier tier = karmaManager.GetTier(target.PlayerName);
            string tierName = KarmaManager.GetTierDisplayName(tier);

            karmaManager.CheckTierTransition(target.PlayerName, out _, out _);

            SoundEffects.PlayAtPlayer("astral", target, sapi);
            ParticleEffects.SpawnAtPlayer(ParticleType.Heal, target, sapi);

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[Karma] {triggeringViewer} humbled {target.PlayerName}! Karma shifted -{shift} → {newKarma} ({tierName})",
                EnumChatType.Notification);

            SendKarmaUpdate(target.PlayerName, newKarma, tierName);

            if (config.Logging.EnableLogging)
                Mod.Logger.Notification("[ChaosCast] Humble: {0} humbled {1} (-{2}) → {3} ({4})",
                    triggeringViewer, target.PlayerName, shift, newKarma, tierName);
        }

        private void HandleKarmaCheck(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            if (!config.Karma.EnableKarma)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Karma system is disabled!", EnumChatType.CommandError);
                return;
            }

            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);
            if (target == null)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] {PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer)}", EnumChatType.CommandError);
                return;
            }

            int karma = karmaManager.GetKarma(target.PlayerName);
            KarmaTier tier = karmaManager.GetTier(target.PlayerName);
            string tierName = KarmaManager.GetTierDisplayName(tier);

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[Karma] {target.PlayerName}'s karma: {karma} ({tierName})",
                EnumChatType.Notification);
        }

        private void HandleBounty(string targetPlayer, IServerPlayer fromPlayer, string triggeringViewer)
        {
            if (!config.Bounties.EnableBounties)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    "[ChaosCast] Bounty system is disabled!", EnumChatType.CommandError);
                return;
            }

            IServerPlayer target = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out string resolvedMethod);
            if (target == null)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[ChaosCast] {PlayerResolver.GetTargetingFeedback(targetPlayer, null, resolvedMethod, triggeringViewer)}", EnumChatType.CommandError);
                return;
            }

            // Place bounty
            if (bountyManager.PlaceBounty(target.PlayerName, triggeringViewer, out string message))
            {
                sapi.BroadcastMessageToAllGroups(message, EnumChatType.Notification);

                // Send update to target client
                SendBountyUpdate(target.PlayerName);

                if (config.Logging.EnableLogging)
                    Mod.Logger.Notification("[ChaosCast] Bounty: {0} → {1} by {2}", 
                        target.PlayerName, bountyManager.GetBounty(target.PlayerName), triggeringViewer);
            }
            else
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[Bounty] {message}", EnumChatType.CommandError);
            }
        }

        private void HandleKarmaCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            if (!config.Karma.EnableKarma)
            {
                player.SendMessage(groupId, "[ChaosCast] Karma system is disabled.", EnumChatType.CommandError);
                return;
            }

            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "check":
                    string checkTarget = args.PopWord();
                    if (string.IsNullOrWhiteSpace(checkTarget))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast karma check <playerName>", EnumChatType.CommandError);
                        return;
                    }
                    int checkKarma = karmaManager.GetKarma(checkTarget);
                    string checkTier = KarmaManager.GetTierDisplayName(karmaManager.GetTier(checkTarget));
                    player.SendMessage(groupId, $"[Karma] {checkTarget}: {checkKarma} ({checkTier})", EnumChatType.Notification);
                    break;

                case "reset":
                    string resetTarget = args.PopWord();
                    if (string.IsNullOrWhiteSpace(resetTarget) || resetTarget.Equals("all", StringComparison.OrdinalIgnoreCase))
                    {
                        karmaManager.ResetAll();
                        karmaManager.SaveToWorld();
                        player.SendMessage(groupId, "[ChaosCast] All karma data has been reset!", EnumChatType.CommandSuccess);
                        Mod.Logger.Notification("[ChaosCast] All karma reset by {0}", player.PlayerName);
                    }
                    else
                    {
                        karmaManager.ResetKarma(resetTarget);
                        karmaManager.SaveToWorld();
                        player.SendMessage(groupId, $"[ChaosCast] Karma reset for '{resetTarget}'", EnumChatType.CommandSuccess);
                        SendKarmaUpdate(resetTarget, 0, KarmaManager.GetTierDisplayName(KarmaTier.Neutral));
                        Mod.Logger.Notification("[ChaosCast] Karma for {0} reset by {1}", resetTarget, player.PlayerName);
                    }
                    break;

                case "set":
                    string setTarget = args.PopWord();
                    string setValue = args.PopWord();
                    if (string.IsNullOrWhiteSpace(setTarget) || !int.TryParse(setValue, out int setAmount))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast karma set <playerName> <value>", EnumChatType.CommandError);
                        return;
                    }
                    karmaManager.ResetKarma(setTarget);
                    int resultKarma = karmaManager.AddKarma(setTarget, setAmount);
                    string setTier = KarmaManager.GetTierDisplayName(karmaManager.GetTier(setTarget));
                    karmaManager.CheckTierTransition(setTarget, out _, out _);
                    karmaManager.SaveToWorld();
                    SendKarmaUpdate(setTarget, resultKarma, setTier);
                    player.SendMessage(groupId, $"[ChaosCast] {setTarget} karma set to {resultKarma} ({setTier})", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Karma for {0} set to {1} by {2}", setTarget, resultKarma, player.PlayerName);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast karma [check <name>|reset <name|all>|set <name> <value>]", EnumChatType.CommandError);
                    break;
            }
        }

        private void HandleEscalationCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            if (!config.Escalation.EnableEscalation)
            {
                player.SendMessage(groupId, "[ChaosCast] Escalation/Doom Meter system is disabled.", EnumChatType.CommandError);
                return;
            }

            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "status":
                    string status = escalationManager.GetStatusText();
                    player.SendMessage(groupId, $"[Escalation] {status}", EnumChatType.Notification);
                    break;

                case "set":
                    string setValue = args.PopWord();
                    if (!double.TryParse(setValue, out double newValue) || newValue < 0 || newValue > 100)
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast escalation set <0-100>", EnumChatType.CommandError);
                        return;
                    }
                    escalationManager.SetMeter(newValue);
                    SendEscalationUpdate();
                    player.SendMessage(groupId, $"[Escalation] Doom Meter set to {newValue:F1}%", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Escalation meter set to {0:F1}% by {1}", newValue, player.PlayerName);
                    break;

                case "reset":
                    escalationManager.ResetMeter();
                    SendEscalationUpdate();
                    player.SendMessage(groupId, "[Escalation] Doom Meter has been reset to 0%!", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Escalation meter reset by {0}", player.PlayerName);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast escalation [status|set <0-100>|reset]", EnumChatType.CommandError);
                    break;
            }
        }

        private void HandleBountyCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            if (!config.Bounties.EnableBounties)
            {
                player.SendMessage(groupId, "[ChaosCast] Bounty system is disabled.", EnumChatType.CommandError);
                return;
            }

            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "list":
                    var allBounties = bountyManager.GetAllBounties();
                    if (allBounties.Count == 0)
                    {
                        player.SendMessage(groupId, "[Bounty] No active bounties.", EnumChatType.Notification);
                    }
                    else
                    {
                        player.SendMessage(groupId, $"[Bounty] Active Bounties ({allBounties.Count}):", EnumChatType.Notification);
                        foreach (var kvp in allBounties.OrderByDescending(x => x.Value))
                        {
                            player.SendMessage(groupId, $"  {kvp.Key}: {kvp.Value}/{config.Bounties.BountyThreshold}", EnumChatType.Notification);
                        }
                    }
                    break;

                case "check":
                    string checkTarget = args.PopWord();
                    if (string.IsNullOrWhiteSpace(checkTarget))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast bounty check <playerName>", EnumChatType.CommandError);
                        return;
                    }
                    int bountyCount = bountyManager.GetBounty(checkTarget);
                    player.SendMessage(groupId, $"[Bounty] {checkTarget}: {bountyCount}/{config.Bounties.BountyThreshold}", EnumChatType.Notification);
                    break;

                case "clear":
                    string clearTarget = args.PopWord();
                    if (string.IsNullOrWhiteSpace(clearTarget))
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast bounty clear <playerName|all>", EnumChatType.CommandError);
                        return;
                    }
                    if (clearTarget.Equals("all", StringComparison.OrdinalIgnoreCase))
                    {
                        bountyManager.ResetAll();
                        player.SendMessage(groupId, "[Bounty] All bounties cleared!", EnumChatType.CommandSuccess);
                        Mod.Logger.Notification("[ChaosCast] All bounties cleared by {0}", player.PlayerName);
                    }
                    else
                    {
                        bountyManager.ResetBounty(clearTarget);
                        SendBountyUpdate(clearTarget);
                        player.SendMessage(groupId, $"[Bounty] Bounty cleared for {clearTarget}", EnumChatType.CommandSuccess);
                        Mod.Logger.Notification("[ChaosCast] Bounty for {0} cleared by {1}", clearTarget, player.PlayerName);
                    }
                    break;

                case "set":
                    string setTarget = args.PopWord();
                    string setValue = args.PopWord();
                    if (string.IsNullOrWhiteSpace(setTarget) || !int.TryParse(setValue, out int setCount) || setCount < 0)
                    {
                        player.SendMessage(groupId, "[ChaosCast] Usage: /cast bounty set <playerName> <count>", EnumChatType.CommandError);
                        return;
                    }
                    bountyManager.SetBounty(setTarget, setCount);
                    SendBountyUpdate(setTarget);
                    player.SendMessage(groupId, $"[Bounty] {setTarget} bounty set to {setCount}", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Bounty for {0} set to {1} by {2}", setTarget, setCount, player.PlayerName);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast bounty [list|check <name>|clear <name|all>|set <name> <count>]", EnumChatType.CommandError);
                    break;
            }
        }

        private void HandleComboCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            if (!config.Combos.EnableCombos)
            {
                player.SendMessage(groupId, "[ChaosCast] Combo system is disabled.", EnumChatType.CommandError);
                return;
            }

            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "status":
                    var (darkCount, lightCount, uniqueViewers) = comboTracker.GetWindowStats();
                    player.SendMessage(groupId, "[Combo] Current Window Status:", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Window Duration: {config.Combos.ComboWindowSeconds}s", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Dark Actions: {darkCount}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Light Actions: {lightCount}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Unique Viewers: {uniqueViewers}/{config.Combos.ComboMinViewers}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Dark Pool: {config.Combos.DarkComboEffects.Count} effects", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Light Pool: {config.Combos.LightComboEffects.Count} effects", EnumChatType.Notification);
                    break;

                case "reset":
                    comboTracker.Reset();
                    player.SendMessage(groupId, "[Combo] Tracking window and cooldowns have been reset!", EnumChatType.CommandSuccess);
                    Mod.Logger.Notification("[ChaosCast] Combo tracker reset by {0}", player.PlayerName);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast combo [status|reset]", EnumChatType.CommandError);
                    break;
            }
        }

        private void SendKarmaUpdate(string playerName, int karmaValue, string tierName)
        {
            try
            {
                IServerPlayer target = sapi.World.AllOnlinePlayers
                    .Where(p => p is IServerPlayer)
                    .Cast<IServerPlayer>()
                    .FirstOrDefault(p => p.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase));

                if (target != null)
                {
                    KarmaTier tier = karmaManager.GetTier(playerName);
                    serverChannel.SendPacket(new KarmaUpdatePacket
                    {
                        PlayerName = playerName,
                        KarmaValue = karmaValue,
                        TierName = tierName,
                        ActiveEffects = KarmaManager.GetTierEffects(tier)
                    }, target);
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error sending karma update: {0}", ex.Message);
            }
        }

        private void SendEscalationUpdate()
        {
            try
            {
                if (escalationManager == null)
                    return;

                var packet = new EscalationUpdatePacket
                {
                    MeterValue = escalationManager.MeterValue,
                    CurrentThreshold = escalationManager.CurrentThreshold,
                    ThresholdName = EscalationManager.ThresholdNames[escalationManager.CurrentThreshold]
                };

                // Broadcast to all online players
                foreach (var player in sapi.World.AllOnlinePlayers)
                {
                    if (player is IServerPlayer serverPlayer)
                    {
                        serverChannel.SendPacket(packet, serverPlayer);
                    }
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error sending escalation update: {0}", ex.Message);
            }
        }

        private void SendBountyUpdate(string playerName)
        {
            try
            {
                if (bountyManager == null)
                    return;

                IServerPlayer target = sapi.World.AllOnlinePlayers
                    .FirstOrDefault(p => p.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase)) as IServerPlayer;

                if (target != null)
                {
                    var packet = new BountyUpdatePacket
                    {
                        PlayerName = playerName,
                        BountyCount = bountyManager.GetBounty(playerName),
                        Threshold = config.Bounties.BountyThreshold
                    };

                    serverChannel.SendPacket(packet, target);
                }
            }
            catch (Exception ex)
            {
                Mod.Logger.Error("[ChaosCast] Error sending bounty update: {0}", ex.Message);
            }
        }

        private static string EscapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        private void HandleTwitchCommand(IServerPlayer player, int groupId, CmdArgs args)
        {
            string subAction = args.PopWord();

            switch (subAction?.ToLowerInvariant())
            {
                case "status":
                    if (config.TwitchEventSub == null || !config.TwitchEventSub.EnableTwitchEventSub)
                    {
                        player.SendMessage(groupId, "[ChaosCast] Disabled in config (EnableTwitchEventSub = false)", EnumChatType.Notification);
                        return;
                    }
                    player.SendMessage(groupId, $"[ChaosCast] Connection: {(twitchEventSubClient?.IsConnected == true ? "Connected" : "Disconnected")}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Session ID: {twitchEventSubClient?.SessionId ?? "none"}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Channel: {config.TwitchEventSub.TwitchChannelName}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Input Mode: {config.TwitchEventSub.TwitchInputMode}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Redeems: {(config.TwitchEventSub.EnableTwitchRedeems ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    player.SendMessage(groupId, $"  Chat Commands: {(config.TwitchEventSub.EnableTwitchChatCommands ? "ENABLED" : "DISABLED")}", EnumChatType.Notification);
                    break;

                case "reconnect":
                    if (config.TwitchEventSub == null || !config.TwitchEventSub.EnableTwitchEventSub)
                    {
                        player.SendMessage(groupId, "[ChaosCast] EventSub is disabled in config", EnumChatType.CommandError);
                        return;
                    }
                    twitchEventSubClient?.Stop();
                    twitchEventSubClient = null;
                    // Note: EventSub client lives on client side; server can only inform the player
                    player.SendMessage(groupId, "[ChaosCast] Reconnect requested — restart your game client or use /cast reload on the client side", EnumChatType.Notification);
                    Mod.Logger.Notification("[ChaosCast] Reconnect requested by {0}", player.PlayerName);
                    break;

                case "mappings":
                    if (config.TwitchEventSub == null)
                    {
                        player.SendMessage(groupId, "[ChaosCast] Config section not loaded", EnumChatType.CommandError);
                        return;
                    }
                    player.SendMessage(groupId, "[ChaosCast] Redeem Mappings:", EnumChatType.Notification);
                    foreach (var kv in config.TwitchEventSub.TwitchRedeemMappings)
                        player.SendMessage(groupId, $"  '{kv.Key}' → '{kv.Value}'", EnumChatType.Notification);
                    player.SendMessage(groupId, "[ChaosCast] Command Mappings:", EnumChatType.Notification);
                    foreach (var kv in config.TwitchEventSub.TwitchCommandMappings)
                        player.SendMessage(groupId, $"  '{config.TwitchEventSub.TwitchCommandPrefix}{kv.Key}' → '{kv.Value}'", EnumChatType.Notification);
                    break;

                default:
                    player.SendMessage(groupId, "[ChaosCast] Usage: /cast twitch [status|reconnect|mappings]", EnumChatType.CommandError);
                    break;
            }
        }

        public override void Dispose()
        {
            isListening = false;

#if VSIMGUI
            imguiDashboard?.Shutdown();
            actionNodeEditor?.Shutdown();
#endif

            if (httpListener != null)
            {
                try
                {
                    httpListener.Stop();
                    httpListener.Close();
                    Mod.Logger.Notification("[ChaosCast] HTTP listener stopped");
                }
                catch (Exception ex)
                {
                    Mod.Logger.Error("[ChaosCast] Error stopping HTTP listener: {0}", ex.Message);
                }
            }

            if (twitchEventSubClient != null)
            {
                try
                {
                    twitchEventSubClient.Stop();
                    twitchEventSubClient = null;
                }
                catch (Exception ex)
                {
                    Mod.Logger.Error("[ChaosCast] Error stopping EventSub client: {0}", ex.Message);
                }
            }

            base.Dispose();
        }
    }
}
