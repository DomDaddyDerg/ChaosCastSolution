using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public class StatisticsManager
    {
        private const string SaveKey = "twitchvs_statistics";

        private ICoreServerAPI sapi;

        public long TotalActionsProcessed { get; set; }
        public Dictionary<string, long> ActionCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, long> ViewerCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, long> TargetCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public DateTime SessionStartTime { get; set; } = DateTime.UtcNow;

        public void Initialize(ICoreServerAPI serverApi)
        {
            sapi = serverApi;
            LoadFromWorld();
            SessionStartTime = DateTime.UtcNow;
        }

        public void RecordAction(string action, string viewer, string target)
        {
            TotalActionsProcessed++;

            if (!string.IsNullOrWhiteSpace(action))
            {
                string key = action.ToLowerInvariant();
                ActionCounts.TryGetValue(key, out long count);
                ActionCounts[key] = count + 1;
            }

            if (!string.IsNullOrWhiteSpace(viewer))
            {
                ViewerCounts.TryGetValue(viewer, out long count);
                ViewerCounts[viewer] = count + 1;
            }

            if (!string.IsNullOrWhiteSpace(target))
            {
                TargetCounts.TryGetValue(target, out long count);
                TargetCounts[target] = count + 1;
            }
        }

        public (string Name, long Count) GetMostTriggeredAction()
        {
            if (ActionCounts.Count == 0) return ("none", 0);
            var top = ActionCounts.OrderByDescending(kvp => kvp.Value).First();
            return (top.Key, top.Value);
        }

        public (string Name, long Count) GetMostActiveViewer()
        {
            if (ViewerCounts.Count == 0) return ("none", 0);
            var top = ViewerCounts.OrderByDescending(kvp => kvp.Value).First();
            return (top.Key, top.Value);
        }

        public (string Name, long Count) GetMostTargetedPlayer()
        {
            if (TargetCounts.Count == 0) return ("none", 0);
            var top = TargetCounts.OrderByDescending(kvp => kvp.Value).First();
            return (top.Key, top.Value);
        }

        public List<string> GetTopActions(int count = 10)
        {
            return ActionCounts
                .OrderByDescending(kvp => kvp.Value)
                .Take(count)
                .Select(kvp => $"  {kvp.Key}: {kvp.Value}")
                .ToList();
        }

        public List<string> GetTopViewers(int count = 10)
        {
            return ViewerCounts
                .OrderByDescending(kvp => kvp.Value)
                .Take(count)
                .Select(kvp => $"  {kvp.Key}: {kvp.Value}")
                .ToList();
        }

        public List<string> GetTopTargets(int count = 10)
        {
            return TargetCounts
                .OrderByDescending(kvp => kvp.Value)
                .Take(count)
                .Select(kvp => $"  {kvp.Key}: {kvp.Value}")
                .ToList();
        }

        public TimeSpan GetUptime()
        {
            return DateTime.UtcNow - SessionStartTime;
        }

        public void ResetAll()
        {
            TotalActionsProcessed = 0;
            ActionCounts.Clear();
            ViewerCounts.Clear();
            TargetCounts.Clear();
            SessionStartTime = DateTime.UtcNow;
        }

        public void SaveToWorld()
        {
            try
            {
                if (sapi == null) return;

                var data = new StatsData
                {
                    TotalActionsProcessed = TotalActionsProcessed,
                    ActionCounts = ActionCounts,
                    ViewerCounts = ViewerCounts,
                    TargetCounts = TargetCounts
                };

                string json = JsonConvert.SerializeObject(data);
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                sapi.WorldManager.SaveGame.StoreData(SaveKey, bytes);
            }
            catch { }
        }

        private void LoadFromWorld()
        {
            try
            {
                byte[] bytes = sapi.WorldManager.SaveGame.GetData(SaveKey);
                if (bytes == null || bytes.Length == 0) return;

                string json = Encoding.UTF8.GetString(bytes);
                var data = JsonConvert.DeserializeObject<StatsData>(json);
                if (data == null) return;

                TotalActionsProcessed = data.TotalActionsProcessed;
                ActionCounts = data.ActionCounts ?? new(StringComparer.OrdinalIgnoreCase);
                ViewerCounts = data.ViewerCounts ?? new(StringComparer.OrdinalIgnoreCase);
                TargetCounts = data.TargetCounts ?? new(StringComparer.OrdinalIgnoreCase);

                sapi.Logger.Notification("[ChaosCast] Statistics loaded from world save: {0} total actions", TotalActionsProcessed);
            }
            catch { }
        }

        private class StatsData
        {
            public long TotalActionsProcessed { get; set; }
            public Dictionary<string, long> ActionCounts { get; set; }
            public Dictionary<string, long> ViewerCounts { get; set; }
            public Dictionary<string, long> TargetCounts { get; set; }
        }
    }
}
