using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace ChaosCast
{
    // ═══════════════════════════════════════════════════════════════
    //  SECTION CLASSES
    // ═══════════════════════════════════════════════════════════════

    public class SecurityConfig
    {
        [JsonProperty("AuthorizedStreamerUID")]
        public string AuthorizedStreamerUID { get; set; } = string.Empty;

        [JsonProperty("AuthorizedStreamerName")]
        public string AuthorizedStreamerName { get; set; } = "";

        [JsonProperty("EnableSecurity")]
        public bool EnableSecurity { get; set; } = false;
    }

    public class HttpConfig
    {
        [JsonProperty("HttpListenerPort")]
        public int HttpListenerPort { get; set; } = 8081;

        [JsonProperty("HttpListenerPrefix")]
        public string HttpListenerPrefix { get; set; } = "http://localhost:8081/vs/";
    }

    public class LoggingConfig
    {
        [JsonProperty("EnableLogging")]
        public bool EnableLogging { get; set; } = true;

        [JsonProperty("LogSecurityViolations")]
        public bool LogSecurityViolations { get; set; } = true;
    }

    public class TargetingConfig
    {
        [JsonProperty("AllowRandomTargeting")]
        public bool AllowRandomTargeting { get; set; } = true;

        [JsonProperty("FallbackToStreamer")]
        public bool FallbackToStreamer { get; set; } = true;

        [JsonProperty("BroadcastTargetedActions")]
        public bool BroadcastTargetedActions { get; set; } = true;
    }

    public class TemporalConfig
    {
        [JsonProperty("VoidRiftStabilityDrain")]
        public double VoidRiftStabilityDrain { get; set; } = 0.3;

        [JsonProperty("AstralBlessingStabilityRestore")]
        public double AstralBlessingStabilityRestore { get; set; } = 0.5;

        [JsonProperty("TemporalStormRadius")]
        public double TemporalStormRadius { get; set; } = 20.0;

        [JsonProperty("TemporalStormStabilityDrain")]
        public double TemporalStormStabilityDrain { get; set; } = 0.2;

        [JsonProperty("TemporalSanctuaryRadius")]
        public double TemporalSanctuaryRadius { get; set; } = 10.0;

        [JsonProperty("TemporalSanctuaryDuration")]
        public double TemporalSanctuaryDuration { get; set; } = 60.0;

        [JsonProperty("TemporalSanctuaryProtection")]
        public double TemporalSanctuaryProtection { get; set; } = 1.0;

        [JsonProperty("DrifterInvasionCount")]
        public int DrifterInvasionCount { get; set; } = 3;

        [JsonProperty("DrifterSpawnRadius")]
        public double DrifterSpawnRadius { get; set; } = 8.0;

        [JsonProperty("DrifterInvasionStabilityThreshold")]
        public double DrifterInvasionStabilityThreshold { get; set; } = 0.5;
    }

    public class ForgeConfig
    {
        [JsonProperty("ForgeSearchRadius")]
        public double ForgeSearchRadius { get; set; } = 5.0;

        [JsonProperty("StokeTemperatureIncrease")]
        public float StokeTemperatureIncrease { get; set; } = 200f;

        [JsonProperty("QuenchTemperatureDecrease")]
        public float QuenchTemperatureDecrease { get; set; } = 400f;

        [JsonProperty("MeteorIronDropCount")]
        public int MeteorIronDropCount { get; set; } = 2;

        [JsonProperty("ItemDropRadius")]
        public double ItemDropRadius { get; set; } = 3.0;

        [JsonProperty("HammerCurseDurabilityLoss")]
        public int HammerCurseDurabilityLoss { get; set; } = 50;

        [JsonProperty("ToolBreakChance")]
        public double ToolBreakChance { get; set; } = 0.4;
    }

    public class SpawningConfig
    {
        [JsonProperty("SpawnDrifterCount")]
        public int SpawnDrifterCount { get; set; } = 2;

        [JsonProperty("SpawnLocustCount")]
        public int SpawnLocustCount { get; set; } = 4;

        [JsonProperty("SpawnWolfCount")]
        public int SpawnWolfCount { get; set; } = 3;

        [JsonProperty("SpawnChickenCount")]
        public int SpawnChickenCount { get; set; } = 5;

        [JsonProperty("SpawnPigCount")]
        public int SpawnPigCount { get; set; } = 3;

        [JsonProperty("HostileSpawnRadius")]
        public double HostileSpawnRadius { get; set; } = 8.0;

        [JsonProperty("FriendlySpawnRadius")]
        public double FriendlySpawnRadius { get; set; } = 5.0;

        [JsonProperty("RandomHordeMinCount")]
        public int RandomHordeMinCount { get; set; } = 4;

        [JsonProperty("RandomHordeMaxCount")]
        public int RandomHordeMaxCount { get; set; } = 8;

        [JsonProperty("BossRaidSpawnRadius")]
        public double BossRaidSpawnRadius { get; set; } = 10.0;

        [JsonProperty("BossRaidEscortCount")]
        public int BossRaidEscortCount { get; set; } = 2;
    }

    public class EnvironmentConfig
    {
        [JsonProperty("EarthquakeRadius")]
        public double EarthquakeRadius { get; set; } = 10.0;

        [JsonProperty("EarthquakeBlockDropCount")]
        public int EarthquakeBlockDropCount { get; set; } = 5;

        [JsonProperty("MeteorShowerCount")]
        public int MeteorShowerCount { get; set; } = 3;

        [JsonProperty("MeteorShowerRadius")]
        public double MeteorShowerRadius { get; set; } = 12.0;
    }

    public class PlayerEffectsConfig
    {
        [JsonProperty("RandomTpRadius")]
        public double RandomTpRadius { get; set; } = 100.0;

        [JsonProperty("HealAmount")]
        public float HealAmount { get; set; } = 10f;

        [JsonProperty("FeedSaturation")]
        public float FeedSaturation { get; set; } = 600f;

        [JsonProperty("PoisonDamage")]
        public float PoisonDamage { get; set; } = 4f;

        [JsonProperty("SpeedMultiplier")]
        public float SpeedMultiplier { get; set; } = 1.5f;

        [JsonProperty("SpeedDuration")]
        public double SpeedDuration { get; set; } = 30.0;

        [JsonProperty("SlowMultiplier")]
        public float SlowMultiplier { get; set; } = 0.4f;

        [JsonProperty("SlowDuration")]
        public double SlowDuration { get; set; } = 20.0;
    }

    public class ItemDropsConfig
    {
        [JsonProperty("GiveItemDefaultCount")]
        public int GiveItemDefaultCount { get; set; } = 1;

        [JsonProperty("RandomOreMinCount")]
        public int RandomOreMinCount { get; set; } = 1;

        [JsonProperty("RandomOreMaxCount")]
        public int RandomOreMaxCount { get; set; } = 3;

        [JsonProperty("FoodDropCount")]
        public int FoodDropCount { get; set; } = 3;

        [JsonProperty("TrashDropCount")]
        public int TrashDropCount { get; set; } = 5;
    }

    public class CooldownConfig
    {
        [JsonProperty("EnableCooldowns")]
        public bool EnableCooldowns { get; set; } = true;

        [JsonProperty("DefaultActionCooldown")]
        public double DefaultActionCooldown { get; set; } = 5.0;

        [JsonProperty("DefaultViewerCooldown")]
        public double DefaultViewerCooldown { get; set; } = 10.0;

        [JsonProperty("GlobalCooldown")]
        public double GlobalCooldown { get; set; } = 2.0;

        [JsonProperty("ActionCooldownOverrides")]
        public Dictionary<string, double> ActionCooldownOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ["bossraid"] = 60.0,
            ["temporalstorm"] = 30.0,
            ["temporalsanctuary"] = 45.0,
            ["randomtp"] = 15.0,
            ["teleport"] = 15.0,
            ["meteorshower"] = 30.0,
            ["earthquake"] = 30.0,
            ["storm"] = 20.0,
            ["chaos"] = 60.0,
            ["blessing"] = 60.0,
            ["votespawn"] = 45.0,
            ["voteweather"] = 45.0,
            ["votefate"] = 45.0
        };
    }

    public class ChainReactionConfig
    {
        [JsonProperty("ChaosActionCount")]
        public int ChaosActionCount { get; set; } = 4;

        [JsonProperty("ChaosDelayMs")]
        public int ChaosDelayMs { get; set; } = 2000;

        [JsonProperty("ChaosActionPool")]
        public string[] ChaosActionPool { get; set; } = Array.Empty<string>();

        [JsonProperty("BlessingActionCount")]
        public int BlessingActionCount { get; set; } = 4;

        [JsonProperty("BlessingDelayMs")]
        public int BlessingDelayMs { get; set; } = 2000;

        [JsonProperty("BlessingActionPool")]
        public string[] BlessingActionPool { get; set; } = Array.Empty<string>();
    }

    public class VotingConfig
    {
        [JsonProperty("EnableVoting")]
        public bool EnableVoting { get; set; } = true;

        [JsonProperty("VoteDuration")]
        public int VoteDuration { get; set; } = 30;

        [JsonProperty("VoteAnnounceInterval")]
        public int VoteAnnounceInterval { get; set; } = 10;
    }

    public class StatisticsConfig
    {
        [JsonProperty("EnableStatistics")]
        public bool EnableStatistics { get; set; } = true;

        [JsonProperty("StatsSaveIntervalSeconds")]
        public int StatsSaveIntervalSeconds { get; set; } = 60;
    }

    public class KarmaConfig
    {
        [JsonProperty("EnableKarma")]
        public bool EnableKarma { get; set; } = true;

        [JsonProperty("KarmaDarkTier1")]
        public int KarmaDarkTier1 { get; set; } = -5;

        [JsonProperty("KarmaDarkTier2")]
        public int KarmaDarkTier2 { get; set; } = -10;

        [JsonProperty("KarmaDarkTier3")]
        public int KarmaDarkTier3 { get; set; } = -15;

        [JsonProperty("KarmaLightTier1")]
        public int KarmaLightTier1 { get; set; } = 5;

        [JsonProperty("KarmaLightTier2")]
        public int KarmaLightTier2 { get; set; } = 10;

        [JsonProperty("KarmaLightTier3")]
        public int KarmaLightTier3 { get; set; } = 15;

        [JsonProperty("KarmaPurifyAmount")]
        public int KarmaPurifyAmount { get; set; } = 5;

        [JsonProperty("KarmaHumbleAmount")]
        public int KarmaHumbleAmount { get; set; } = 5;

        [JsonProperty("KarmaPurifyCost")]
        public int KarmaPurifyCost { get; set; } = 5000;

        [JsonProperty("KarmaHumbleCost")]
        public int KarmaHumbleCost { get; set; } = 5000;

        [JsonProperty("KarmaDrifterSpawnInterval")]
        public int KarmaDrifterSpawnInterval { get; set; } = 60;

        [JsonProperty("EnableKarmaHud")]
        public bool EnableKarmaHud { get; set; } = true;

        [JsonProperty("KarmaHudPosition")]
        public string KarmaHudPosition { get; set; } = "top-right";

        [JsonProperty("KarmaActionWeights")]
        public Dictionary<string, int> KarmaActionWeights { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            // Dark actions (negative karma)
            ["voidrift"] = -2,
            ["poison"] = -2,
            ["temporalstorm"] = -3,
            ["drifterinvasion"] = -2,
            ["spawndrifter"] = -1,
            ["spawnlocust"] = -1,
            ["spawnwolf"] = -1,
            ["randomhorde"] = -2,
            ["bossraid"] = -3,
            ["hammercurse"] = -1,
            ["toolbreak"] = -2,
            ["slag"] = -1,
            ["trash"] = -1,
            ["slow"] = -1,
            ["quench"] = -1,
            ["night"] = -1,
            ["storm"] = -1,
            ["earthquake"] = -2,

            // Light actions (positive karma)
            ["astralblessing"] = 2,
            ["heal"] = 2,
            ["feed"] = 1,
            ["speed"] = 1,
            ["temporalsanctuary"] = 3,
            ["perfectheat"] = 1,
            ["anvilblessing"] = 1,
            ["tooldrop"] = 1,
            ["fooddrop"] = 1,
            ["randomore"] = 1,
            ["dropingot"] = 1,
            ["meteoriron"] = 1,
            ["day"] = 1,
            ["sunrise"] = 1,
            ["clearsky"] = 1
        };
    }

    public class DataDrivenActionsConfig
    {
        /// <summary>
        /// Enables the data-driven action system. When true, actions are loaded from ActionDefinitions.json.
        /// Phase 30: Set to true (36/43 actions migrated - 84%).
        /// </summary>
        [JsonProperty("EnableDataDrivenActions")]
        public bool EnableDataDrivenActions { get; set; } = true;

        /// <summary>
        /// Path to ActionDefinitions.json file. Relative to ModData directory.
        /// </summary>
        [JsonProperty("ActionDefinitionsPath")]
        public string ActionDefinitionsPath { get; set; } = "ActionDefinitions.json";

        /// <summary>
        /// Validates all action definitions on startup and logs warnings for issues.
        /// </summary>
        [JsonProperty("ValidateActionsOnStartup")]
        public bool ValidateActionsOnStartup { get; set; } = true;

        /// <summary>
        /// Allows loading custom action definition files from actions/ folder.
        /// Future feature for community action packs.
        /// </summary>
        [JsonProperty("AllowCustomActionFiles")]
        public bool AllowCustomActionFiles { get; set; } = true;
    }

    public class ModdedPoolsConfig
    {
        [JsonProperty("EnableModdedItemPools")]
        public bool EnableModdedItemPools { get; set; } = true;

        [JsonProperty("ModdedToolDropItems")]
        public string[] ModdedToolDropItems { get; set; } = new string[]
        {
            // Combat Overhaul: Armory
            "armory:halberd-copper", "armory:halberd-tinbronze", "armory:halberd-iron", "armory:halberd-steel",
            "armory:pike-copper", "armory:pike-tinbronze", "armory:pike-iron", "armory:pike-steel",
            "armory:towershield-copper", "armory:towershield-tinbronze", "armory:towershield-iron", "armory:towershield-steel",
            "armory:buckler-copper", "armory:buckler-tinbronze", "armory:buckler-iron", "armory:buckler-steel",
            // Medieval Expansion
            "medievalexpansion:mace-copper", "medievalexpansion:mace-tinbronze", "medievalexpansion:mace-iron",
            "medievalexpansion:warhammer-copper", "medievalexpansion:warhammer-tinbronze", "medievalexpansion:warhammer-iron",
            "medievalexpansion:battleaxe-copper", "medievalexpansion:battleaxe-tinbronze", "medievalexpansion:battleaxe-iron",
            // Firearms
            "maltiezfirearms:musket-iron", "maltiezfirearms:pistol-iron", "maltiezfirearms:blunderbuss-iron",
            // Crossbows
            "maltiezcrossbows:crossbow-iron", "maltiezcrossbows:crossbow-steel",
            // CAN Jewelry
            "canjewelry:ring-gold", "canjewelry:necklace-gold", "canjewelry:bracelet-gold"
        };

        [JsonProperty("ModdedFoodDropItems")]
        public string[] ModdedFoodDropItems { get; set; } = new string[]
        {
            // Expanded Foods
            "expandedfoods:pie-fruit", "expandedfoods:soup-vegetable", "expandedfoods:meal-hearty",
            // Grapes and Wine
            "apegrapes:wine-red", "apegrapes:wine-white", "apegrapes:grapejuice",
            // Tankards & Goblets
            "tankardsandgoblets:tankard-copper", "tankardsandgoblets:goblet-gold",
            // Bottoms Up
            "bottomsup:bottle-wine"
        };

        [JsonProperty("ModdedTrashItems")]
        public string[] ModdedTrashItems { get; set; } = new string[]
        {
            // PipeLeaf
            "pipeleaf:pipe-clay", "pipeleaf:tobacco-dried",
            // Scaffolding
            "scaffolding:scaffolding-oak",
            // Lavoisier
            "lavoisier:reagent-saltite",
            // Coinage (insulting copper coins)
            "coinage:coin-copper"
        };

        [JsonProperty("ModdedBlessingItems")]
        public string[] ModdedBlessingItems { get; set; } = new string[]
        {
            // Top-tier weapons from Armory
            "armory:halberd-steel", "armory:pike-steel", "armory:towershield-steel",
            // Firearms (rare)
            "maltiezfirearms:musket-iron", "maltiezfirearms:pistol-iron",
            // Crossbows
            "maltiezcrossbows:crossbow-steel",
            // CAN Jewelry (valuable)
            "canjewelry:ring-gold", "canjewelry:necklace-gold", "canjewelry:bracelet-gold",
            // Primitive Survival useful items
            "primitivesurvival:fishingrod-copper", "primitivesurvival:snare-iron"
        };
    }

    public class CustomActionsConfig
    {
        [JsonProperty("EnableCustomActions")]
        public bool EnableCustomActions { get; set; } = true;

        [JsonProperty("CustomActions")]
        public Dictionary<string, CustomActionDefinition> CustomActions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class EscalationConfig
    {
        [JsonProperty("EnableEscalation")]
        public bool EnableEscalation { get; set; } = true;

        /// <summary>
        /// Weights for dark actions (how much they increase the doom meter)
        /// </summary>
        [JsonProperty("EscalationDarkWeights")]
        public Dictionary<string, double> EscalationDarkWeights { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            // Temporal dark
            ["voidrift"] = 2.0,
            ["temporalstorm"] = 4.0,

            // Spawning hostile
            ["spawndrifter"] = 2.0,
            ["spawnlocust"] = 2.5,
            ["spawnwolf"] = 2.5,
            ["randomhorde"] = 5.0,
            ["bossraid"] = 8.0,
            ["drifterinvasion"] = 4.0,

            // Player effects dark
            ["poison"] = 1.5,
            ["slow"] = 1.0,

            // Smithing chaos
            ["hammercurse"] = 1.5,
            ["toolbreak"] = 2.0,
            ["slag"] = 0.5,

            // Environment
            ["storm"] = 2.0,
            ["night"] = 0.5,
            ["earthquake"] = 3.0,
            ["meteorshower"] = 3.0,

            // Items dark
            ["trash"] = 0.5,

            // Chain reactions
            ["chaos"] = 10.0
        };

        /// <summary>
        /// Weights for light actions (how much they decrease the doom meter)
        /// </summary>
        [JsonProperty("EscalationLightWeights")]
        public Dictionary<string, double> EscalationLightWeights { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            // Temporal light
            ["astralblessing"] = 2.0,

            // Spawning friendly
            ["spawnchicken"] = 0.5,
            ["spawnpig"] = 0.5,

            // Player effects light
            ["heal"] = 1.5,
            ["feed"] = 1.0,
            ["speed"] = 1.0,

            // Smithing blessings
            ["meteoriron"] = 1.0,
            ["dropingot"] = 1.0,
            ["anvilblessing"] = 2.0,
            ["perfectheat"] = 1.5,

            // Environment
            ["clearsky"] = 1.5,
            ["day"] = 0.5,
            ["sunrise"] = 1.0,

            // Items light
            ["randomore"] = 1.0,
            ["fooddrop"] = 1.0,
            ["tooldrop"] = 1.5,

            // Chain reactions
            ["blessing"] = 10.0
        };

        /// <summary>
        /// Actions to fire at 100% (Cataclysm)
        /// </summary>
        [JsonProperty("CataclysmActions")]
        public List<string> CataclysmActions { get; set; } = new()
        {
            "bossraid",
            "temporalstorm",
            "earthquake",
            "chaos"
        };

        /// <summary>
        /// Passive decay rate per minute (0 = no decay)
        /// </summary>
        [JsonProperty("EscalationDecayRate")]
        public double EscalationDecayRate { get; set; } = 0.0;

        /// <summary>
        /// Threshold values (don't change unless you know what you're doing)
        /// </summary>
        [JsonProperty("EscalationThresholds")]
        public int[] EscalationThresholds { get; set; } = { 25, 50, 75, 100 };
    }

    public class BountyConfig
    {
        [JsonProperty("EnableBounties")]
        public bool EnableBounties { get; set; } = true;

        /// <summary>
        /// Number of bounties needed to trigger punishment
        /// </summary>
        [JsonProperty("BountyThreshold")]
        public int BountyThreshold { get; set; } = 5;

        /// <summary>
        /// Cooldown (in seconds) before same viewer can bounty same target again
        /// </summary>
        [JsonProperty("BountyViewerCooldown")]
        public double BountyViewerCooldown { get; set; } = 60.0;

        /// <summary>
        /// Whether bounties decay over time (not implemented - bounties stick until triggered)
        /// </summary>
        [JsonProperty("BountyDecay")]
        public bool BountyDecay { get; set; } = false;

        /// <summary>
        /// Actions to fire as punishment when bounty threshold reached
        /// </summary>
        [JsonProperty("BountyPunishmentPool")]
        public List<string> BountyPunishmentPool { get; set; } = new()
        {
            "drifterinvasion",
            "chaos",
            "temporalstorm",
            "bossraid",
            "randomhorde",
            "poison",
            "toolbreak"
        };

        /// <summary>
        /// Enable client-side HUD showing bounty count
        /// </summary>
        [JsonProperty("EnableBountyHud")]
        public bool EnableBountyHud { get; set; } = true;
    }

    public class ComboConfig
    {
        [JsonProperty("EnableCombos")]
        public bool EnableCombos { get; set; } = true;

        /// <summary>
        /// Sliding window duration (in seconds) to track actions for combos
        /// </summary>
        [JsonProperty("ComboWindowSeconds")]
        public double ComboWindowSeconds { get; set; } = 10.0;

        /// <summary>
        /// Minimum unique viewers needed to trigger a combo
        /// </summary>
        [JsonProperty("ComboMinViewers")]
        public int ComboMinViewers { get; set; } = 3;

        /// <summary>
        /// Cooldown (in seconds) after a combo fires to prevent rapid re-triggering
        /// </summary>
        [JsonProperty("ComboCooldownSeconds")]
        public double ComboCooldownSeconds { get; set; } = 30.0;

        /// <summary>
        /// Bonus actions to fire when dark combo triggers
        /// </summary>
        [JsonProperty("DarkComboEffects")]
        public List<string> DarkComboEffects { get; set; } = new()
        {
            "spawndrifter",
            "temporalstorm",
            "poison",
            "slow",
            "voidrift"
        };

        /// <summary>
        /// Bonus actions to fire when light combo triggers
        /// </summary>
        [JsonProperty("LightComboEffects")]
        public List<string> LightComboEffects { get; set; } = new()
        {
            "heal",
            "feed",
            "astralblessing",
            "speed",
            "fooddrop"
        };

        /// <summary>
        /// Target for combo effects (default: "random" - picks random online player)
        /// </summary>
        [JsonProperty("ComboTarget")]
        public string ComboTarget { get; set; } = "random";
    }

    public class TwitchEventSubConfig
    {
        [JsonProperty("EnableTwitchEventSub")]
        public bool EnableTwitchEventSub { get; set; } = false;

        /// <summary>
        /// Client ID from your Twitch Developer Console application.
        /// </summary>
        [JsonProperty("TwitchClientId")]
        public string TwitchClientId { get; set; } = "";

        /// <summary>
        /// User access token with channel:read:redemptions and user:read:chat scopes.
        /// </summary>
        [JsonProperty("TwitchAccessToken")]
        public string TwitchAccessToken { get; set; } = "";

        /// <summary>
        /// The broadcaster's Twitch channel login name (lowercase).
        /// </summary>
        [JsonProperty("TwitchChannelName")]
        public string TwitchChannelName { get; set; } = "";

        /// <summary>
        /// "streamerbot" = HttpListener only, "twitch" = EventSub only, "both" = both simultaneously.
        /// </summary>
        [JsonProperty("TwitchInputMode")]
        public string TwitchInputMode { get; set; } = "both";

        /// <summary>
        /// Maps Twitch channel point reward title → action ID (e.g. "Void Rift": "voidrift").
        /// </summary>
        [JsonProperty("TwitchRedeemMappings")]
        public Dictionary<string, string> TwitchRedeemMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Void Rift"] = "voidrift",
            ["Astral Blessing"] = "astralblessing",
            ["Spawn Drifters"] = "spawndrifter",
            ["Heal Player"] = "heal",
            ["Poison Player"] = "poison",
            ["Random Teleport"] = "randomtp",
            ["Boss Raid"] = "bossraid",
            ["Spin the Wheel"] = "spin",
            ["Place Bounty"] = "bounty"
        };

        /// <summary>
        /// Prefix character for chat command triggers.
        /// </summary>
        [JsonProperty("TwitchCommandPrefix")]
        public string TwitchCommandPrefix { get; set; } = "!";

        /// <summary>
        /// Maps chat command name (without prefix) → action ID (e.g. "voidrift": "voidrift").
        /// </summary>
        [JsonProperty("TwitchCommandMappings")]
        public Dictionary<string, string> TwitchCommandMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ["voidrift"] = "voidrift",
            ["heal"] = "heal",
            ["poison"] = "poison",
            ["bounty"] = "bounty",
            ["karma"] = "karmacheck"
        };

        /// <summary>
        /// Allow chat !command triggers to fire actions.
        /// </summary>
        [JsonProperty("EnableTwitchChatCommands")]
        public bool EnableTwitchChatCommands { get; set; } = true;

        /// <summary>
        /// Allow channel point redeem triggers to fire actions.
        /// </summary>
        [JsonProperty("EnableTwitchRedeems")]
        public bool EnableTwitchRedeems { get; set; } = true;
    }

    public class CustomSoundEntry
    {
        [JsonProperty("AssetPath")]
        public string AssetPath { get; set; } = "";

        [JsonProperty("Range")]
        public float Range { get; set; } = 16f;

        [JsonProperty("Volume")]
        public float Volume { get; set; } = 1.0f;
    }

    public class ImGuiDashboardConfig
    {
        /// <summary>
        /// Master toggle. The dashboard only activates when this is true AND vsimgui is installed.
        /// </summary>
        [JsonProperty("EnableImGuiDashboard")]
        public bool EnableImGuiDashboard { get; set; } = true;

        /// <summary>
        /// Enable the visual action node editor (requires vsimgui). Separate from the streamer dashboard.
        /// </summary>
        [JsonProperty("EnableNodeEditor")]
        public bool EnableNodeEditor { get; set; } = true;

        /// <summary>
        /// Hotkey to toggle the node editor window. Default is F8 (dashboard is F7).
        /// </summary>
        [JsonProperty("NodeEditorHotkey")]
        public string NodeEditorHotkey { get; set; } = "F8";

        /// <summary>
        /// Auto-save node editor state when the window is closed.
        /// </summary>
        [JsonProperty("AutoSaveNodeEditorState")]
        public bool AutoSaveNodeEditorState { get; set; } = true;

        /// <summary>
        /// Snap nodes to grid when dragging.
        /// </summary>
        [JsonProperty("NodeEditorGridSnap")]
        public bool NodeEditorGridSnap { get; set; } = false;
    }

    // ═══════════════════════════════════════════════════════════════
    //  ROOT CONFIG
    // ═══════════════════════════════════════════════════════════════

    public class ChaosCastConfig
    {
        [JsonProperty("Security")]
        public SecurityConfig Security { get; set; } = new();

        [JsonProperty("Http")]
        public HttpConfig Http { get; set; } = new();

        [JsonProperty("Logging")]
        public LoggingConfig Logging { get; set; } = new();

        [JsonProperty("Targeting")]
        public TargetingConfig Targeting { get; set; } = new();

        [JsonProperty("Temporal")]
        public TemporalConfig Temporal { get; set; } = new();

        [JsonProperty("Forge")]
        public ForgeConfig Forge { get; set; } = new();

        [JsonProperty("Spawning")]
        public SpawningConfig Spawning { get; set; } = new();

        [JsonProperty("Environment")]
        public EnvironmentConfig Environment { get; set; } = new();

        [JsonProperty("PlayerEffects")]
        public PlayerEffectsConfig PlayerEffects { get; set; } = new();

        [JsonProperty("ItemDrops")]
        public ItemDropsConfig ItemDrops { get; set; } = new();

        [JsonProperty("Cooldowns")]
        public CooldownConfig Cooldowns { get; set; } = new();

        [JsonProperty("ChainReactions")]
        public ChainReactionConfig ChainReactions { get; set; } = new();

        [JsonProperty("Voting")]
        public VotingConfig Voting { get; set; } = new();

        [JsonProperty("Statistics")]
        public StatisticsConfig Statistics { get; set; } = new();

        [JsonProperty("Karma")]
        public KarmaConfig Karma { get; set; } = new();

        [JsonProperty("DataDrivenActions")]
        public DataDrivenActionsConfig DataDrivenActions { get; set; } = new();

        [JsonProperty("ModdedPools")]
        public ModdedPoolsConfig ModdedPools { get; set; } = new();

        [JsonProperty("CustomActions")]
        public CustomActionsConfig CustomActions { get; set; } = new();

        [JsonProperty("Escalation")]
        public EscalationConfig Escalation { get; set; } = new();

        [JsonProperty("Bounties")]
        public BountyConfig Bounties { get; set; } = new();

        [JsonProperty("Combos")]
        public ComboConfig Combos { get; set; } = new();

        [JsonProperty("ImGuiDashboard")]
        public ImGuiDashboardConfig ImGuiDashboard { get; set; } = new();

        [JsonProperty("TwitchEventSub")]
        public TwitchEventSubConfig TwitchEventSub { get; set; } = new();

        public static ChaosCastConfig CreateDefault()
        {
            return new ChaosCastConfig();
        }
    }
}
