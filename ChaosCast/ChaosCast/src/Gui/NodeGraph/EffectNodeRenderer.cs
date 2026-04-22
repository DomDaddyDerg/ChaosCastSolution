#if VSIMGUI
using System;
using System.Collections.Generic;
using System.Numerics;
using ImGuiNET;

namespace ChaosCast.Gui.NodeGraph
{
    /// <summary>
    /// Renders the parameter fields inside an ImNodes effect node body.
    /// Each <c>RenderNode</c> call must be invoked BETWEEN ImNodes.BeginNode / EndNode
    /// and their corresponding attribute BeginInputAttribute / BeginOutputAttribute calls.
    /// </summary>
    public static class EffectNodeRenderer
    {
        // Shared dropdown state arrays
        private static readonly string[] ModeAddSet = { "add", "set" };
        private static readonly string[] ChatTypes = { "Normal", "OwnPlayer", "AllPlayers", "Operator" };
        private static readonly string[] WeatherTypes = { "clear", "rain", "storm" };
        private static readonly string[] TimeOfDay = { "dawn", "sunrise", "noon", "day", "dusk", "sunset", "midnight", "night" };
        private static readonly string[] Categories = { "dark", "light", "neutral" };

        private static readonly string[] SoundKeys =
        {
            "heal", "void", "astral", "hurt", "fire", "anvil", "crash",
            "deepbell", "wolf", "locust", "steam", "teleport"
        };

        private static readonly string[] ParticleTypes =
        {
            "Heal", "Poison", "Void", "Astral", "Hostile", "Friendly",
            "Fire", "Spark", "Anvil", "Teleport", "Earthquake", "Meteor", "Boss"
        };

        private static readonly string[] ForgeMode = { "add", "optimal" };

        // ─── helpers ─────────────────────────────────────────────────────────────

        private static string GetStr(EffectNode node, string key, string def = "")
            => node.Parameters.TryGetValue(key, out var v) ? v?.ToString() ?? def : def;

        private static float GetFloat(EffectNode node, string key, float def = 0f)
            => node.Parameters.TryGetValue(key, out var v) && float.TryParse(v?.ToString(), out var r) ? r : def;

        private static int GetInt(EffectNode node, string key, int def = 0)
            => node.Parameters.TryGetValue(key, out var v) && int.TryParse(v?.ToString(), out var r) ? r : def;

        private static bool GetBool(EffectNode node, string key, bool def = false)
            => node.Parameters.TryGetValue(key, out var v) && bool.TryParse(v?.ToString(), out var r) ? r : def;

        private static void Set(EffectNode node, string key, object value)
            => node.Parameters[key] = value;

        private static void FloatField(EffectNode node, string key, string label, float def = 0f, float min = -9999f, float max = 9999f)
        {
            float v = GetFloat(node, key, def);
            ImGui.SetNextItemWidth(120f);
            if (ImGui.SliderFloat($"{label}##{node.NodeId}_{key}", ref v, min, max))
                Set(node, key, v);
        }

        private static void IntField(EffectNode node, string key, string label, int def = 0, int min = -9999, int max = 9999)
        {
            int v = GetInt(node, key, def);
            ImGui.SetNextItemWidth(120f);
            if (ImGui.SliderInt($"{label}##{node.NodeId}_{key}", ref v, min, max))
                Set(node, key, v);
        }

        private static void TextField(EffectNode node, string key, string label, string def = "")
        {
            var val = GetStr(node, key, def);
            ImGui.SetNextItemWidth(180f);
            if (ImGui.InputText($"{label}##{node.NodeId}_{key}", ref val, 256))
                Set(node, key, val);
        }

        private static void TextAreaField(EffectNode node, string key, string label, string def = "")
        {
            var val = GetStr(node, key, def);
            ImGui.SetNextItemWidth(220f);
            ImGui.TextDisabled(label);
            if (ImGui.InputTextMultiline($"##{node.NodeId}_{key}", ref val, 512, new Vector2(220, 60)))
                Set(node, key, val);
        }

        private static void CheckField(EffectNode node, string key, string label, bool def = false)
        {
            bool v = GetBool(node, key, def);
            if (ImGui.Checkbox($"{label}##{node.NodeId}_{key}", ref v))
                Set(node, key, v);
        }

        private static void DropdownField(EffectNode node, string key, string label, string[] options, string def = "")
        {
            string current = GetStr(node, key, options.Length > 0 ? options[0] : def);
            int idx = Array.IndexOf(options, current);
            if (idx < 0) idx = 0;
            ImGui.SetNextItemWidth(160f);
            if (ImGui.Combo($"{label}##{node.NodeId}_{key}", ref idx, options, options.Length))
                Set(node, key, options[idx]);
        }

        private static void StringListField(EffectNode node, string key, string label)
        {
            var val = GetStr(node, key, "");
            ImGui.TextDisabled($"{label} (comma-separated)");
            ImGui.SetNextItemWidth(220f);
            if (ImGui.InputTextMultiline($"##{node.NodeId}_{key}", ref val, 512, new Vector2(220, 50)))
                Set(node, key, val);
        }

        // ─── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Render the parameter body for the given node, dispatching on <see cref="EffectNode.EffectType"/>.
        /// Call this between ImNodes Begin/End node delimiters, after the input attribute and before the output attribute.
        /// </summary>
        public static void RenderNode(EffectNode node)
        {
            try
            {
                switch (node.EffectType)
                {
                    // ── Core Effects ──────────────────────────────────────────
                    case "ModifyHealth":
                        FloatField(node, "amount", "Amount", 10f, -100f, 100f);
                        DropdownField(node, "mode", "Mode", ModeAddSet, "add");
                        break;

                    case "ModifyTemporalStability":
                        FloatField(node, "amount", "Amount", 0.2f, -1f, 1f);
                        break;

                    case "ModifyTemporalStabilityRadius":
                        FloatField(node, "amount", "Amount", 0.2f, -1f, 1f);
                        FloatField(node, "radius", "Radius", 10f, 1f, 50f);
                        break;

                    case "ModifySaturation":
                        FloatField(node, "amount", "Amount", 300f, -1000f, 1000f);
                        DropdownField(node, "mode", "Mode", ModeAddSet, "add");
                        break;

                    case "ModifySpeed":
                        FloatField(node, "multiplier", "Multiplier", 1.5f, 0.1f, 5f);
                        IntField(node, "duration", "Duration (s)", 30, 1, 300);
                        break;

                    case "DamagePlayer":
                        FloatField(node, "amount", "Amount", 4f, 0f, 100f);
                        TextField(node, "damageType", "Damage Type", "PiercingAttack");
                        break;

                    case "PlaySound":
                        DropdownField(node, "sound", "Sound", SoundKeys, "heal");
                        CheckField(node, "atPlayer", "At Player", true);
                        break;

                    case "SpawnParticles":
                        DropdownField(node, "particleType", "Particle Type", ParticleTypes, "Heal");
                        CheckField(node, "atPlayer", "At Player", true);
                        break;

                    case "SendChatMessage":
                        TextAreaField(node, "message", "Message", "Hello {viewer}!");
                        DropdownField(node, "chatType", "Chat Type", ChatTypes, "Normal");
                        break;

                    case "BroadcastMessage":
                        TextAreaField(node, "message", "Message", "{viewer} did something!");
                        DropdownField(node, "chatType", "Chat Type", ChatTypes, "AllPlayers");
                        break;

                    case "SpawnEntity":
                        TextField(node, "entityCode", "Entity Code", "game:drifter-normal");
                        IntField(node, "count", "Count", 1, 1, 20);
                        FloatField(node, "radius", "Radius", 5f, 1f, 30f);
                        break;

                    // ── Advanced Effects ──────────────────────────────────────
                    case "SpawnItemEntity":
                        TextField(node, "itemCode", "Item Code", "game:ingot-iron");
                        IntField(node, "count", "Count", 1, 1, 64);
                        FloatField(node, "radius", "Radius", 3f, 1f, 20f);
                        break;

                    case "TeleportPlayer":
                        CheckField(node, "random", "Random", true);
                        FloatField(node, "randomRadius", "Random Radius", 100f, 10f, 500f);
                        ImGui.Separator();
                        ImGui.TextDisabled("Fixed Coords (when random=false):");
                        FloatField(node, "x", "X", 0f, -10000f, 10000f);
                        FloatField(node, "y", "Y", 0f, -512f, 512f);
                        FloatField(node, "z", "Z", 0f, -10000f, 10000f);
                        break;

                    case "SetWeather":
                        DropdownField(node, "weatherType", "Weather", WeatherTypes, "rain");
                        break;

                    case "SetTime":
                        DropdownField(node, "timeOfDay", "Time of Day", TimeOfDay, "noon");
                        break;

                    case "ModifyForgeTemperature":
                        DropdownField(node, "mode", "Mode", ForgeMode, "add");
                        FloatField(node, "amount", "Amount", 200f, -2000f, 2000f);
                        FloatField(node, "searchRadius", "Search Radius", 5f, 1f, 20f);
                        break;

                    case "ModifyHeldItemDurability":
                        IntField(node, "amount", "Amount", -50, -1000, 1000);
                        DropdownField(node, "mode", "Mode", ModeAddSet, "add");
                        break;

                    case "DropHeldItem":
                        ImGui.TextDisabled("(no parameters)");
                        break;

                    case "BreakHeldItem":
                        FloatField(node, "chance", "Chance (0–1)", 0.5f, 0f, 1f);
                        break;

                    case "PlaceBlock":
                        TextField(node, "blockCode", "Block Code", "game:stone-granite");
                        IntField(node, "offsetX", "Offset X", 0, -10, 10);
                        IntField(node, "offsetY", "Offset Y", 1, -10, 10);
                        IntField(node, "offsetZ", "Offset Z", 0, -10, 10);
                        break;

                    case "RemoveBlock":
                        IntField(node, "offsetX", "Offset X", 0, -10, 10);
                        IntField(node, "offsetY", "Offset Y", 0, -10, 10);
                        IntField(node, "offsetZ", "Offset Z", 0, -10, 10);
                        break;

                    case "SpawnItemEntityRandom":
                        StringListField(node, "itemPool", "Item Pool");
                        IntField(node, "count", "Count", 1, 1, 64);
                        FloatField(node, "radius", "Radius", 3f, 1f, 20f);
                        break;

                    case "SpawnEntityRandom":
                        StringListField(node, "entityPool", "Entity Pool");
                        IntField(node, "count", "Count", 1, 1, 20);
                        FloatField(node, "radius", "Radius", 5f, 1f, 30f);
                        break;

                    case "SpawnEntityMultipleTypes":
                        StringListField(node, "entityTypes", "Entity Types");
                        StringListField(node, "countsPerType", "Counts Per Type");
                        FloatField(node, "radius", "Radius", 5f, 1f, 30f);
                        break;

                    case "SpawnFallingBlock":
                        TextField(node, "blockCode", "Block Code", "game:rock-granite");
                        IntField(node, "count", "Count", 3, 1, 20);
                        FloatField(node, "radius", "Radius", 5f, 1f, 30f);
                        FloatField(node, "heightOffset", "Height Offset", 10f, 0f, 50f);
                        break;

                    case "ConditionalEffect":
                        TextField(node, "condition", "Condition Type", "chance");
                        FloatField(node, "threshold", "Threshold / Chance", 0.5f, 0f, 1f);
                        ImGui.Separator();
                        ImGui.TextDisabled("True Effect:");
                        TextField(node, "trueEffectType", "Type", "ModifyHealth");
                        ImGui.TextDisabled("False Effect:");
                        TextField(node, "falseEffectType", "Type", "PlaySound");
                        break;

                    // ── Stubs (not yet implemented) ────────────────────────────
                    case "ExecuteRandomActions":
                    case "ExecuteActionSequence":
                    case "Delay":
                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1f));
                        ImGui.Text("Not Yet Implemented");
                        ImGui.PopStyleColor();
                        break;

                    default:
                        // Generic fallback: show all parameters as editable text fields
                        ImGui.TextDisabled($"Unknown type: {node.EffectType}");
                        foreach (var key in new List<string>(node.Parameters.Keys))
                        {
                            TextField(node, key, key);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                ImGui.TextColored(new Vector4(1f, 0.2f, 0.2f, 1f), $"Render error: {ex.Message}");
            }
        }

        /// <summary>
        /// Returns default parameters pre-filled for a newly spawned effect node.
        /// </summary>
        public static Dictionary<string, object> DefaultParameters(string effectType)
        {
            return effectType switch
            {
                "ModifyHealth"                  => new() { ["amount"] = 10f, ["mode"] = "add" },
                "ModifyTemporalStability"       => new() { ["amount"] = 0.2f },
                "ModifyTemporalStabilityRadius" => new() { ["amount"] = 0.2f, ["radius"] = 10f },
                "ModifySaturation"              => new() { ["amount"] = 300f, ["mode"] = "add" },
                "ModifySpeed"                   => new() { ["multiplier"] = 1.5f, ["duration"] = 30 },
                "DamagePlayer"                  => new() { ["amount"] = 4f, ["damageType"] = "PiercingAttack" },
                "PlaySound"                     => new() { ["sound"] = "heal", ["atPlayer"] = true },
                "SpawnParticles"                => new() { ["particleType"] = "Heal", ["atPlayer"] = true },
                "SendChatMessage"               => new() { ["message"] = "Hello {viewer}!", ["chatType"] = "Normal" },
                "BroadcastMessage"              => new() { ["message"] = "{viewer} did something!", ["chatType"] = "AllPlayers" },
                "SpawnEntity"                   => new() { ["entityCode"] = "game:drifter-normal", ["count"] = 1, ["radius"] = 5f },
                "SpawnItemEntity"               => new() { ["itemCode"] = "game:ingot-iron", ["count"] = 1, ["radius"] = 3f },
                "TeleportPlayer"                => new() { ["random"] = true, ["randomRadius"] = 100f },
                "SetWeather"                    => new() { ["weatherType"] = "rain" },
                "SetTime"                       => new() { ["timeOfDay"] = "noon" },
                "ModifyForgeTemperature"        => new() { ["mode"] = "add", ["amount"] = 200f, ["searchRadius"] = 5f },
                "ModifyHeldItemDurability"      => new() { ["amount"] = -50, ["mode"] = "add" },
                "DropHeldItem"                  => new(),
                "BreakHeldItem"                 => new() { ["chance"] = 0.5f },
                "PlaceBlock"                    => new() { ["blockCode"] = "game:stone-granite", ["offsetX"] = 0, ["offsetY"] = 1, ["offsetZ"] = 0 },
                "RemoveBlock"                   => new() { ["offsetX"] = 0, ["offsetY"] = 0, ["offsetZ"] = 0 },
                "SpawnItemEntityRandom"         => new() { ["itemPool"] = "", ["count"] = 1, ["radius"] = 3f },
                "SpawnEntityRandom"             => new() { ["entityPool"] = "", ["count"] = 1, ["radius"] = 5f },
                "SpawnEntityMultipleTypes"      => new() { ["entityTypes"] = "", ["countsPerType"] = "", ["radius"] = 5f },
                "SpawnFallingBlock"             => new() { ["blockCode"] = "game:rock-granite", ["count"] = 3, ["radius"] = 5f, ["heightOffset"] = 10f },
                "ConditionalEffect"             => new() { ["condition"] = "chance", ["threshold"] = 0.5f, ["trueEffectType"] = "ModifyHealth", ["falseEffectType"] = "PlaySound" },
                "ExecuteRandomActions"          => new(),
                "ExecuteActionSequence"         => new(),
                "Delay"                         => new() { ["ms"] = 1000 },
                _                               => new()
            };
        }
    }
}
#endif
