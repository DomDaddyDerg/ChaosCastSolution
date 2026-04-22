using System.Collections.Generic;
using System.Numerics;

namespace TwitchVsIntegrationProject.Gui.NodeGraph
{
    /// <summary>
    /// Represents one effect node in the visual node editor.
    /// Each node corresponds to one EffectDefinition in the exported ActionDefinition.
    /// </summary>
    public class EffectNode
    {
        /// <summary>
        /// Unique node ID within the graph (used by ImNodes for rendering).
        /// </summary>
        public int NodeId { get; set; }

        /// <summary>
        /// Effect type identifier (matches EffectDefinition.Type).
        /// Examples: "ModifyHealth", "PlaySound", "SpawnEntity", "SendChatMessage"
        /// </summary>
        public string EffectType { get; set; }

        /// <summary>
        /// Dynamic parameters dictionary (editable per-type in the node UI).
        /// Keys and value types depend on the effect type.
        /// </summary>
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        /// <summary>
        /// ImNodes input pin ID (for incoming links from previous effects).
        /// </summary>
        public int InputPinId { get; set; }

        /// <summary>
        /// ImNodes output pin ID (for outgoing links to next effects).
        /// </summary>
        public int OutputPinId { get; set; }

        /// <summary>
        /// Node position on the canvas (for layout persistence).
        /// ImNodes uses Vector2 for node positions.
        /// </summary>
        public Vector2 Position { get; set; }

        /// <summary>
        /// Visual label displayed in the node title bar (defaults to EffectType).
        /// </summary>
        public string DisplayName => EffectType;

        /// <summary>
        /// Helper: Set a parameter value (type-safe).
        /// </summary>
        public void SetParam<T>(string key, T value)
        {
            Parameters[key] = value;
        }

        /// <summary>
        /// Helper: Get a parameter value with fallback (type-safe).
        /// </summary>
        public T GetParam<T>(string key, T defaultValue = default)
        {
            if (!Parameters.TryGetValue(key, out var value))
            {
                return defaultValue;
            }

            try
            {
                // Handle direct type match
                if (value is T directMatch)
                {
                    return directMatch;
                }

                // Handle numeric conversions
                if (typeof(T).IsPrimitive || typeof(T) == typeof(decimal))
                {
                    return (T)System.Convert.ChangeType(value, typeof(T));
                }

                // Handle string conversions
                if (typeof(T) == typeof(string))
                {
                    return (T)(object)value.ToString();
                }

                // Fallback: attempt direct cast
                return (T)value;
            }
            catch
            {
                return defaultValue;
            }
        }

        /// <summary>
        /// Helper: Check if a parameter exists.
        /// </summary>
        public bool HasParam(string key)
        {
            return Parameters.ContainsKey(key);
        }

        /// <summary>
        /// Create a deep copy of this node (for duplicate functionality).
        /// </summary>
        public EffectNode Clone()
        {
            return new EffectNode
            {
                NodeId = this.NodeId, // Will be reassigned by graph
                EffectType = this.EffectType,
                Parameters = new Dictionary<string, object>(this.Parameters),
                InputPinId = this.InputPinId, // Will be reassigned by graph
                OutputPinId = this.OutputPinId, // Will be reassigned by graph
                Position = this.Position
            };
        }

        public override string ToString()
        {
            return $"Node[{NodeId}] {EffectType} ({Parameters.Count} params)";
        }
    }
}
