using System;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ChaosCast.Helpers
{
    public static class ConditionEvaluator
    {
        private static readonly Random Rng = new();

        public static bool Evaluate(string conditionExpr, IServerPlayer target, ICoreServerAPI sapi, KarmaManager karmaManager)
        {
            if (string.IsNullOrWhiteSpace(conditionExpr))
                return true;

            try
            {
                string expr = conditionExpr.Trim();

                // "chance <number>" is a special single-operator form
                if (expr.StartsWith("chance ", StringComparison.OrdinalIgnoreCase))
                {
                    return EvaluateChance(expr);
                }

                // Parse into (field, operator, value)
                if (!TryParseExpression(expr, out string field, out string op, out string value))
                {
                    sapi.Logger.Warning("[ConditionEvaluator] Malformed condition: '{0}'", conditionExpr);
                    return false;
                }

                return EvaluateField(field, op, value, target, sapi, karmaManager);
            }
            catch (Exception ex)
            {
                sapi.Logger.Warning("[ConditionEvaluator] Error evaluating '{0}': {1}", conditionExpr, ex.Message);
                return false;
            }
        }

        private static bool EvaluateChance(string expr)
        {
            string numberPart = expr.Substring(7).Trim();
            if (double.TryParse(numberPart, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double threshold))
            {
                double roll = Rng.NextDouble() * 100.0;
                return roll < threshold;
            }
            return false;
        }

        private static bool TryParseExpression(string expr, out string field, out string op, out string value)
        {
            field = string.Empty;
            op = string.Empty;
            value = string.Empty;

            // Two-character operators first
            string[] twoCharOps = { "<=", ">=", "!=", "==" };
            foreach (string candidate in twoCharOps)
            {
                int idx = expr.IndexOf(candidate, StringComparison.Ordinal);
                if (idx > 0)
                {
                    field = expr.Substring(0, idx).Trim().ToLowerInvariant();
                    op = candidate;
                    value = expr.Substring(idx + 2).Trim();
                    return !string.IsNullOrEmpty(field) && !string.IsNullOrEmpty(value);
                }
            }

            // Single-character operators
            string[] oneCharOps = { "<", ">" };
            foreach (string candidate in oneCharOps)
            {
                int idx = expr.IndexOf(candidate, StringComparison.Ordinal);
                if (idx > 0)
                {
                    field = expr.Substring(0, idx).Trim().ToLowerInvariant();
                    op = candidate;
                    value = expr.Substring(idx + 1).Trim();
                    return !string.IsNullOrEmpty(field) && !string.IsNullOrEmpty(value);
                }
            }

            return false;
        }

        private static bool EvaluateField(string field, string op, string value, IServerPlayer target, ICoreServerAPI sapi, KarmaManager karmaManager)
        {
            switch (field)
            {
                case "health":
                    return EvaluateNumeric(ResolveHealth(target), op, value);

                case "stability":
                    return EvaluateNumeric(TemporalStabilityHelper.GetCurrentStability(target), op, value);

                case "time":
                    return EvaluateTime(sapi, op, value);

                case "karma":
                    double karmaValue = karmaManager?.GetKarma(target?.PlayerName ?? string.Empty) ?? 0;
                    return EvaluateNumeric(karmaValue, op, value);

                case "holding":
                    return EvaluateHolding(target, op, value);

                default:
                    sapi.Logger.Warning("[ConditionEvaluator] Unknown field: '{0}'", field);
                    return false;
            }
        }

        private static double ResolveHealth(IServerPlayer target)
        {
            try
            {
                var entity = target?.Entity;
                if (entity == null) return 0;

                var healthTree = entity.WatchedAttributes.GetTreeAttribute("health");
                if (healthTree == null) return 0;

                float current = healthTree.GetFloat("currenthealth", 0);
                float max = healthTree.GetFloat("maxhealth", 15);

                if (max <= 0) return 0;
                return (current / max) * 100.0;
            }
            catch
            {
                return 0;
            }
        }

        private static bool EvaluateNumeric(double fieldValue, string op, string rawValue)
        {
            if (!double.TryParse(rawValue, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double target))
                return false;

            return op switch
            {
                "<" => fieldValue < target,
                ">" => fieldValue > target,
                "<=" => fieldValue <= target,
                ">=" => fieldValue >= target,
                "==" => Math.Abs(fieldValue - target) < 0.001,
                "!=" => Math.Abs(fieldValue - target) >= 0.001,
                _ => false
            };
        }

        private static bool EvaluateTime(ICoreServerAPI sapi, string op, string rawValue)
        {
            double hour = sapi.World.Calendar.HourOfDay;

            // Map symbolic values to numeric checks
            string lower = rawValue.ToLowerInvariant();
            switch (lower)
            {
                case "night":
                    // 20:00–06:00
                    bool isNight = hour >= 20.0 || hour < 6.0;
                    return op == "==" ? isNight : op == "!=" ? !isNight : false;

                case "day":
                    // 06:00–20:00
                    bool isDay = hour >= 6.0 && hour < 20.0;
                    return op == "==" ? isDay : op == "!=" ? !isDay : false;

                case "dawn":
                    // 05:00–08:00
                    bool isDawn = hour >= 5.0 && hour < 8.0;
                    return op == "==" ? isDawn : op == "!=" ? !isDawn : false;

                case "dusk":
                    // 17:00–20:00
                    bool isDusk = hour >= 17.0 && hour < 20.0;
                    return op == "==" ? isDusk : op == "!=" ? !isDusk : false;

                default:
                    // Numeric hour comparison
                    return EvaluateNumeric(hour, op, rawValue);
            }
        }

        private static bool EvaluateHolding(IServerPlayer target, string op, string rawValue)
        {
            try
            {
                string heldPath = target?.Entity?.RightHandItemSlot?.Itemstack?.Collectible?.Code?.Path ?? string.Empty;
                string search = rawValue.ToLowerInvariant();

                bool contains = heldPath.Contains(search, StringComparison.OrdinalIgnoreCase);

                return op switch
                {
                    "==" => contains,
                    "!=" => !contains,
                    _ => false
                };
            }
            catch
            {
                return false;
            }
        }
    }
}
