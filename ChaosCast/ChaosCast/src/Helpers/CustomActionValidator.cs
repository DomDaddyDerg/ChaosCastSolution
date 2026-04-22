using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;

namespace ChaosCast.Helpers
{
    public static class CustomActionValidator
    {
        private static readonly HashSet<string> BuiltInActions = new(StringComparer.OrdinalIgnoreCase)
        {
            "ping", "voidrift", "astralblessing", "temporalstorm", "temporalsanctuary",
            "drifterinvasion", "stoke", "quench", "meteoriron", "dropingot",
            "slag", "perfectheat", "hammercurse", "anvilblessing", "toolbreak",
            "spawndrifter", "spawnlocust", "spawnwolf", "spawnchicken", "spawnpig",
            "randomhorde", "bossraid", "rain", "clearsky", "storm",
            "day", "night", "sunrise", "sunset", "earthquake",
            "meteorshower", "teleport", "randomtp", "heal", "feed",
            "poison", "speed", "slow", "give", "randomore",
            "fooddrop", "tooldrop", "trash", "chaos", "blessing",
            "votespawn", "voteweather", "votefate", "vote",
            "purify", "humble", "karmacheck"
        };

        private const int MaxRepeatCount = 10;
        private const int MaxAccumulatedDelayMs = 60_000;

        public static bool IsBuiltInAction(string actionId)
        {
            return BuiltInActions.Contains(actionId);
        }

        public static void ValidateAndLog(ChaosCastConfig config, ILogger logger)
        {
            if (!config.CustomActions.EnableCustomActions || config.CustomActions == null || config.CustomActions.CustomActions.Count == 0)
            {
                if (config.CustomActions.EnableCustomActions)
                    logger.Notification("[ChaosCast] Custom actions enabled but none defined");
                return;
            }

            int enabledCount = 0;
            int disabledCount = 0;
            int warningCount = 0;

            foreach (var kvp in config.CustomActions.CustomActions)
            {
                string actionId = kvp.Key;
                var definition = kvp.Value;

                if (!definition.Enabled)
                {
                    disabledCount++;
                    continue;
                }

                var warnings = ValidateDefinition(actionId, definition, config);

                if (warnings.Count > 0)
                {
                    foreach (string warning in warnings)
                    {
                        logger.Warning(warning);
                    }
                    warningCount += warnings.Count;
                }

                enabledCount++;
            }

            logger.Notification("[ChaosCast] Custom actions loaded: {0} enabled, {1} disabled, {2} warnings",
                enabledCount, disabledCount, warningCount);
        }

        private static List<string> ValidateDefinition(string actionId, CustomActionDefinition definition, ChaosCastConfig config)
        {
            var warnings = new List<string>();

            // Check name conflict with built-in actions
            if (IsBuiltInAction(actionId))
            {
                warnings.Add($"[CustomAction] WARNING: '{actionId}' conflicts with a built-in action name. Built-in will take priority.");
            }

            if (definition.Steps == null || definition.Steps.Count == 0)
            {
                warnings.Add($"[CustomAction] WARNING: '{actionId}' has no steps defined");
                return warnings;
            }

            int accumulatedDelay = 0;

            for (int i = 0; i < definition.Steps.Count; i++)
            {
                var step = definition.Steps[i];

                // Check empty action
                if (string.IsNullOrWhiteSpace(step.Action))
                {
                    warnings.Add($"[CustomAction] WARNING: '{actionId}' step {i + 1} has no action defined");
                    continue;
                }

                // Check recursive reference (step references another custom action)
                if (config.CustomActions.CustomActions.ContainsKey(step.Action) && !IsBuiltInAction(step.Action))
                {
                    warnings.Add($"[CustomAction] ERROR: '{actionId}' step {i + 1} references custom action '{step.Action}'. Recursion is not allowed — disabling '{actionId}'");
                    definition.Enabled = false;
                    return warnings;
                }

                // Check unknown action
                if (!IsBuiltInAction(step.Action))
                {
                    warnings.Add($"[CustomAction] WARNING: '{actionId}' step {i + 1} references unknown action '{step.Action}'");
                }

                // Clamp RepeatCount
                if (step.RepeatCount > MaxRepeatCount)
                {
                    warnings.Add($"[CustomAction] WARNING: '{actionId}' step {i + 1} RepeatCount {step.RepeatCount} exceeds max ({MaxRepeatCount}), clamping");
                    step.RepeatCount = MaxRepeatCount;
                }
                if (step.RepeatCount < 1)
                {
                    step.RepeatCount = 1;
                }

                // Accumulate delay
                accumulatedDelay += Math.Max(0, step.Delay);
                if (accumulatedDelay > MaxAccumulatedDelayMs)
                {
                    warnings.Add($"[CustomAction] WARNING: '{actionId}' total delay exceeds {MaxAccumulatedDelayMs}ms at step {i + 1}, execution will be clamped");
                }

                // Validate condition syntax
                if (!string.IsNullOrWhiteSpace(step.Condition))
                {
                    if (!IsValidConditionSyntax(step.Condition))
                    {
                        warnings.Add($"[CustomAction] WARNING: '{actionId}' step {i + 1} has potentially malformed condition: '{step.Condition}'");
                    }
                }
            }

            return warnings;
        }

        private static bool IsValidConditionSyntax(string condition)
        {
            string expr = condition.Trim();

            // "chance <number>" form
            if (expr.StartsWith("chance ", StringComparison.OrdinalIgnoreCase))
            {
                string numberPart = expr.Substring(7).Trim();
                return double.TryParse(numberPart, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out _);
            }

            // Must contain an operator
            string[] operators = { "<=", ">=", "!=", "==", "<", ">" };
            foreach (string op in operators)
            {
                int idx = expr.IndexOf(op, StringComparison.Ordinal);
                if (idx > 0)
                {
                    string field = expr.Substring(0, idx).Trim().ToLowerInvariant();
                    string value = expr.Substring(idx + op.Length).Trim();

                    if (string.IsNullOrEmpty(field) || string.IsNullOrEmpty(value))
                        return false;

                    string[] knownFields = { "health", "stability", "time", "karma", "holding" };
                    return knownFields.Contains(field);
                }
            }

            return false;
        }
    }
}
