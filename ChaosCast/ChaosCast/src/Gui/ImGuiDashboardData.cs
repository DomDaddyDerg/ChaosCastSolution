using System;
using System.Collections.Generic;
namespace ChaosCast.Gui
{
    /// <summary>
    /// Plain data holder for the ImGui Streamer Dashboard.
    /// Stores the latest values received from server-side packets so the
    /// dashboard renderer can read them each frame without touching the
    /// network layer. No ImGui dependency — safe to instantiate even when
    /// vsimgui is not installed.
    /// </summary>
    public class ImGuiDashboardData
    {
        // ── Karma ──────────────────────────────────────────────
        public int KarmaValue { get; set; }
        public string KarmaTier { get; set; } = "Neutral";
        public string KarmaEffects { get; set; } = "";

        // ── Escalation / Doom Meter ────────────────────────────
        public double EscalationMeter { get; set; }
        public int EscalationThreshold { get; set; }
        public string EscalationThresholdName { get; set; } = "Peaceful";

        // ── Bounty ─────────────────────────────────────────────
        public int BountyCount { get; set; }
        public int BountyThreshold { get; set; } = 5;

        // ── Action Feed (circular buffer of recent events) ────
        public const int MaxFeedEntries = 50;
        private readonly Queue<ActionFeedEntry> actionFeed = new();

        public IReadOnlyCollection<ActionFeedEntry> ActionFeed => actionFeed;

        public void PushAction(string actionId, string viewer, string target)
        {
            actionFeed.Enqueue(new ActionFeedEntry
            {
                Timestamp = DateTime.Now,
                ActionId = actionId,
                Viewer = viewer ?? "",
                Target = target ?? ""
            });

            while (actionFeed.Count > MaxFeedEntries)
                actionFeed.Dequeue();
        }

        // ── Helpers ────────────────────────────────────────────

        public void UpdateKarma(int value, string tier, string effects)
        {
            KarmaValue = value;
            KarmaTier = tier ?? "Neutral";
            KarmaEffects = effects ?? "";
        }

        public void UpdateEscalation(double meter, int threshold, string thresholdName)
        {
            EscalationMeter = meter;
            EscalationThreshold = threshold;
            EscalationThresholdName = thresholdName ?? "Peaceful";
        }

        public void UpdateBounty(int count, int threshold)
        {
            BountyCount = count;
            BountyThreshold = threshold;
        }
    }

    public class ActionFeedEntry
    {
        public DateTime Timestamp { get; set; }
        public string ActionId { get; set; } = "";
        public string Viewer { get; set; } = "";
        public string Target { get; set; } = "";

        public override string ToString()
        {
            string ts = Timestamp.ToString("HH:mm:ss");
            if (!string.IsNullOrEmpty(Viewer) && !string.IsNullOrEmpty(Target))
                return $"[{ts}] {Viewer} > {ActionId} > {Target}";
            if (!string.IsNullOrEmpty(Viewer))
                return $"[{ts}] {Viewer} > {ActionId}";
            return $"[{ts}] {ActionId}";
        }
    }
}
