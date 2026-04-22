using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public class CooldownManager
    {
        private readonly Dictionary<string, DateTime> actionCooldowns = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> viewerCooldowns = new(StringComparer.OrdinalIgnoreCase);
        private DateTime globalCooldownExpiry = DateTime.MinValue;

        public double DefaultActionCooldown { get; set; } = 5.0;
        public double DefaultViewerCooldown { get; set; } = 10.0;
        public double GlobalCooldown { get; set; } = 2.0;
        public bool EnableCooldowns { get; set; } = true;
        public Dictionary<string, double> ActionCooldownOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public CooldownResult CheckCooldown(string actionId, string viewerName)
        {
            if (!EnableCooldowns)
                return CooldownResult.Allowed;

            var now = DateTime.UtcNow;

            if (now < globalCooldownExpiry)
            {
                double remaining = (globalCooldownExpiry - now).TotalSeconds;
                return CooldownResult.OnGlobalCooldown(remaining);
            }

            string actionKey = actionId.ToLowerInvariant();
            if (actionCooldowns.TryGetValue(actionKey, out var actionExpiry) && now < actionExpiry)
            {
                double remaining = (actionExpiry - now).TotalSeconds;
                return CooldownResult.OnActionCooldown(actionId, remaining);
            }

            string viewerKey = $"{viewerName?.ToLowerInvariant()}";
            if (!string.IsNullOrWhiteSpace(viewerName) &&
                viewerCooldowns.TryGetValue(viewerKey, out var viewerExpiry) && now < viewerExpiry)
            {
                double remaining = (viewerExpiry - now).TotalSeconds;
                return CooldownResult.OnViewerCooldown(viewerName, remaining);
            }

            return CooldownResult.Allowed;
        }

        public void ApplyCooldown(string actionId, string viewerName)
        {
            if (!EnableCooldowns) return;

            var now = DateTime.UtcNow;

            if (GlobalCooldown > 0)
                globalCooldownExpiry = now.AddSeconds(GlobalCooldown);

            string actionKey = actionId.ToLowerInvariant();
            double actionCd = ActionCooldownOverrides.TryGetValue(actionKey, out var overrideCd)
                ? overrideCd
                : DefaultActionCooldown;

            if (actionCd > 0)
                actionCooldowns[actionKey] = now.AddSeconds(actionCd);

            if (!string.IsNullOrWhiteSpace(viewerName) && DefaultViewerCooldown > 0)
            {
                string viewerKey = viewerName.ToLowerInvariant();
                viewerCooldowns[viewerKey] = now.AddSeconds(DefaultViewerCooldown);
            }
        }

        public void ResetAll()
        {
            actionCooldowns.Clear();
            viewerCooldowns.Clear();
            globalCooldownExpiry = DateTime.MinValue;
        }

        public void ResetAction(string actionId)
        {
            actionCooldowns.Remove(actionId.ToLowerInvariant());
        }

        public void ResetViewer(string viewerName)
        {
            if (!string.IsNullOrWhiteSpace(viewerName))
                viewerCooldowns.Remove(viewerName.ToLowerInvariant());
        }

        public int ActiveCooldownCount()
        {
            var now = DateTime.UtcNow;
            int count = 0;
            foreach (var kvp in actionCooldowns)
                if (now < kvp.Value) count++;
            foreach (var kvp in viewerCooldowns)
                if (now < kvp.Value) count++;
            if (now < globalCooldownExpiry) count++;
            return count;
        }

        public void CleanupExpired()
        {
            var now = DateTime.UtcNow;
            var expiredActions = new List<string>();
            foreach (var kvp in actionCooldowns)
                if (now >= kvp.Value) expiredActions.Add(kvp.Key);
            foreach (var key in expiredActions)
                actionCooldowns.Remove(key);

            var expiredViewers = new List<string>();
            foreach (var kvp in viewerCooldowns)
                if (now >= kvp.Value) expiredViewers.Add(kvp.Key);
            foreach (var key in expiredViewers)
                viewerCooldowns.Remove(key);
        }
    }

    public class CooldownResult
    {
        public bool IsAllowed { get; private set; }
        public string Reason { get; private set; }
        public double RemainingSeconds { get; private set; }

        public static CooldownResult Allowed => new() { IsAllowed = true, Reason = string.Empty, RemainingSeconds = 0 };

        public static CooldownResult OnGlobalCooldown(double remaining) => new()
        {
            IsAllowed = false,
            Reason = $"Global cooldown active ({remaining:F1}s remaining)",
            RemainingSeconds = remaining
        };

        public static CooldownResult OnActionCooldown(string actionId, double remaining) => new()
        {
            IsAllowed = false,
            Reason = $"Action '{actionId}' is on cooldown ({remaining:F1}s remaining)",
            RemainingSeconds = remaining
        };

        public static CooldownResult OnViewerCooldown(string viewer, double remaining) => new()
        {
            IsAllowed = false,
            Reason = $"Viewer '{viewer}' is on cooldown ({remaining:F1}s remaining)",
            RemainingSeconds = remaining
        };
    }
}
