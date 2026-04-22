using System.Collections.Generic;
using ProtoBuf;

namespace ChaosCast.Config
{
    /// <summary>
    /// Data-driven action definition loaded from ActionDefinitions.json.
    /// Defines a composable action as a sequence of effects with metadata.
    /// </summary>
    [ProtoContract]
    public class ActionDefinition
    {
        /// <summary>
        /// Unique action identifier (e.g., "heal", "voidrift"). Must match incoming action ID from Streamer.bot.
        /// </summary>
        [ProtoMember(1)]
        public string ActionId { get; set; }

        /// <summary>
        /// Human-readable display name for admin commands and logging (e.g., "Heal", "Void Rift").
        /// </summary>
        [ProtoMember(2)]
        public string DisplayName { get; set; }

        /// <summary>
        /// Action category: "dark", "light", or "neutral". Used for karma, combo tracking, and alliances.
        /// </summary>
        [ProtoMember(3)]
        public string Category { get; set; }

        /// <summary>
        /// Karma weight applied to target player. Negative = dark, Positive = light, 0 = neutral.
        /// </summary>
        [ProtoMember(4)]
        public int Karma { get; set; }

        /// <summary>
        /// Cooldown duration in seconds. Overrides default cooldown for this action.
        /// </summary>
        [ProtoMember(5)]
        public double Cooldown { get; set; }

        /// <summary>
        /// Channel point cost (optional). Used for cost validation in Streamer.bot payload.
        /// </summary>
        [ProtoMember(6)]
        public int Cost { get; set; }

        /// <summary>
        /// Ordered list of effects to execute. Effects run sequentially on main thread.
        /// </summary>
        [ProtoMember(7)]
        public List<EffectDefinition> Effects { get; set; } = new List<EffectDefinition>();

        /// <summary>
        /// Required mod ID (e.g., "rustboundmagic"). If set, action is only available when mod is loaded.
        /// Null or empty = vanilla action (no mod dependency).
        /// </summary>
        [ProtoMember(8)]
        public string RequiredMod { get; set; }

        /// <summary>
        /// Whether this action is enabled. Allows server admins to disable specific actions without deleting definitions.
        /// </summary>
        [ProtoMember(9)]
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Returns a concise string representation for logging and debugging.
        /// </summary>
        public override string ToString()
        {
            return $"Action[{ActionId}] ({DisplayName}) - {Category} - Karma:{Karma} - {Effects.Count} effects";
        }
    }

    /// <summary>
    /// Root collection for all action definitions loaded from JSON.
    /// </summary>
    [ProtoContract]
    public class ActionDefinitionCollection
    {
        /// <summary>
        /// Dictionary of action definitions keyed by ActionId.
        /// </summary>
        [ProtoMember(1)]
        public Dictionary<string, ActionDefinition> Actions { get; set; } = new Dictionary<string, ActionDefinition>();
    }
}
