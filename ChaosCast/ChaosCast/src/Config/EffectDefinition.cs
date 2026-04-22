using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using ProtoBuf;

namespace ChaosCast.Config
{
    /// <summary>
    /// Defines a single atomic effect to be executed as part of an action.
    /// Effects are composable building blocks (e.g., "ModifyHealth", "PlaySound", "SpawnEntity").
    /// </summary>
    [ProtoContract]
    public class EffectDefinition
    {
        /// <summary>
        /// Effect type identifier. Must match a registered effect handler in EffectExecutor.
        /// Examples: "ModifyHealth", "SpawnEntity", "PlaySound", "SendChatMessage"
        /// </summary>
        [ProtoMember(1)]
        public string Type { get; set; }

        /// <summary>
        /// Dynamic parameters dictionary. Keys and value types depend on effect type.
        /// Stored as object to support any JSON primitive or complex type.
        /// </summary>
        [ProtoMember(2)]
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();

        /// <summary>
        /// Retrieves a parameter value by key with type conversion and default fallback.
        /// Handles JSON deserialization quirks (JObject, JArray, numeric type mismatches).
        /// </summary>
        /// <typeparam name="T">Expected parameter type</typeparam>
        /// <param name="key">Parameter key</param>
        /// <param name="defaultValue">Fallback value if key missing or conversion fails</param>
        /// <returns>Parameter value or default</returns>
        public T GetParam<T>(string key, T defaultValue = default)
        {
            if (!Parameters.TryGetValue(key, out var value))
            {
                return defaultValue;
            }

            try
            {
                // Handle null
                if (value == null)
                {
                    return defaultValue;
                }

                // Handle direct type match
                if (value is T directMatch)
                {
                    return directMatch;
                }

                // Handle Newtonsoft.Json JToken types (common from JSON deserialization)
                if (value is JToken jToken)
                {
                    return jToken.ToObject<T>();
                }

                // Handle numeric conversions (JSON may deserialize as long/double)
                if (typeof(T).IsPrimitive || typeof(T) == typeof(decimal))
                {
                    return (T)Convert.ChangeType(value, typeof(T));
                }

                // Handle string conversions
                if (typeof(T) == typeof(string))
                {
                    return (T)(object)value.ToString();
                }

                // Fallback: attempt direct cast
                return (T)value;
            }
            catch (Exception)
            {
                // Conversion failed, return default
                return defaultValue;
            }
        }

        /// <summary>
        /// Checks if a parameter exists in the dictionary.
        /// </summary>
        public bool HasParam(string key)
        {
            return Parameters.ContainsKey(key);
        }

        /// <summary>
        /// Returns a concise string representation for logging and debugging.
        /// </summary>
        public override string ToString()
        {
            return $"Effect[{Type}] ({Parameters.Count} params)";
        }
    }
}
