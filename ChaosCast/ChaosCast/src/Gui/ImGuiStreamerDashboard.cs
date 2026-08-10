#if VSIMGUI
using System;
using System.Linq;
using System.Numerics;
using ImGuiNET;
using VSImGui;
using VSImGui.API;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChaosCast.Gui
{
    /// <summary>
    /// ImGui-powered Streamer Dashboard — soft dependency on vsimgui.
    /// Uses direct compile-time references to VSImGui and ImGuiNET
    /// (DLLs referenced with Private=false so they are not shipped).
    ///
    /// Lifecycle:
    ///   1. TryInitialize() — called from StartClientSide after detecting vsimgui
    ///   2. Each frame vsimgui fires Draw → OnDraw() renders the tabbed window
    ///   3. Shutdown() — unsubscribes from the draw event on Dispose
    /// </summary>
    public class ImGuiStreamerDashboard
    {
        private readonly ICoreClientAPI capi;
        private readonly ImGuiDashboardData data;
        private readonly ILogger logger;

        private bool isInitialized;
        // Starts closed — the dashboard initializes on every world load (see TryInitialize), but should
        // only actually appear when summoned via the F7 hotkey below, not pop up automatically every time.
        private bool windowOpen = false;

        private ImGuiModSystem imguiModSystem;

        public bool IsInitialized => isInitialized;

        public ImGuiStreamerDashboard(ICoreClientAPI capi, ImGuiDashboardData data, ILogger logger)
        {
            this.capi = capi;
            this.data = data;
            this.logger = logger;
        }

        /// <summary>
        /// Obtain the vsimgui mod system, subscribe to Draw, and show the window.
        /// Returns false if vsimgui is not available.
        /// </summary>
        public bool TryInitialize()
        {
            try
            {
                imguiModSystem = capi.ModLoader.GetModSystem<ImGuiModSystem>();
                if (imguiModSystem == null)
                {
                    logger.Warning("[ChaosCast] ImGui dashboard: could not find vsimgui mod system");
                    return false;
                }

                imguiModSystem.Draw += OnDraw;
                imguiModSystem.Closed += OnImGuiClosed;
                imguiModSystem.Show();

                capi.Input.RegisterHotKey("streamerdashboard", "Toggle Streamer Dashboard", GlKeys.F7);
                capi.Input.SetHotKeyHandler("streamerdashboard", _ =>
                {
                    windowOpen = !windowOpen;
                    if (windowOpen) imguiModSystem.Show();
                    return true;
                });

                isInitialized = true;
                logger.Notification("[ChaosCast] ImGui Streamer Dashboard initialized (vsimgui detected) — press F7 to toggle");
                return true;
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] ImGui dashboard init failed: {0}", ex.Message);
                return false;
            }
        }

        public void Shutdown()
        {
            if (imguiModSystem != null)
            {
                try
                {
                    imguiModSystem.Draw -= OnDraw;
                    imguiModSystem.Closed -= OnImGuiClosed;
                }
                catch { /* best effort */ }
            }

            isInitialized = false;
        }

        private void OnImGuiClosed()
        {
            windowOpen = false;
        }

        // ═══════════════════════════════════════════════════════
        //  RENDERING
        // ═══════════════════════════════════════════════════════

        private CallbackGUIStatus OnDraw(float dt)
        {
            if (!windowOpen) return CallbackGUIStatus.Closed;

            try
            {
                ImGui.SetNextWindowSize(new Vector2(420, 340), ImGuiCond.FirstUseEver);

                if (ImGui.Begin("Streamer Dashboard", ref windowOpen))
                {
                    if (ImGui.BeginTabBar("DashTabs"))
                    {
                        DrawOverviewTab();
                        DrawKarmaTab();
                        DrawEscalationTab();
                        DrawBountyTab();
                        DrawFeedTab();
                        ImGui.EndTabBar();
                    }
                }

                ImGui.End();
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] ImGui render error: {0}", ex.Message);
            }

            return windowOpen ? CallbackGUIStatus.GrabMouse : CallbackGUIStatus.Closed;
        }

        // ── Overview ──────────────────────────────────────────
        private void DrawOverviewTab()
        {
            if (!ImGui.BeginTabItem("Overview")) return;

            ImGui.Text("=== Twitch Vs Integration ===");
            ImGui.Separator();

            var karmaColor = data.KarmaValue < 0
                ? new Vector4(1f, 0.3f, 0.3f, 1f)
                : data.KarmaValue > 0
                    ? new Vector4(1f, 0.84f, 0f, 1f)
                    : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(karmaColor, $"Karma: {data.KarmaValue} ({data.KarmaTier})");

            float escalFrac = (float)(data.EscalationMeter / 100.0);
            var escalColor = EscalationColor(escalFrac);
            ImGui.TextColored(escalColor, $"Doom Meter: {data.EscalationMeter:F1}%  ({data.EscalationThresholdName})");
            ImGui.ProgressBar(escalFrac, new Vector2(-1, 14), $"{data.EscalationMeter:F1}%");

            if (data.BountyCount > 0)
            {
                float bountyFrac = (float)data.BountyCount / Math.Max(data.BountyThreshold, 1);
                var bountyColor = bountyFrac >= 0.8f
                    ? new Vector4(1f, 0.2f, 0.2f, 1f)
                    : new Vector4(1f, 0.65f, 0f, 1f);
                ImGui.TextColored(bountyColor, $"Bounty: {data.BountyCount}/{data.BountyThreshold}");
                ImGui.ProgressBar(Math.Min(bountyFrac, 1f), new Vector2(-1, 14), $"{data.BountyCount}/{data.BountyThreshold}");
            }
            else
            {
                ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1f), "Bounty: none");
            }

            ImGui.Separator();

            ImGui.Text("Recent Actions:");
            int shown = 0;
            foreach (var entry in data.ActionFeed.Reverse().Take(5))
            {
                ImGui.Text($"  {entry}");
                shown++;
            }
            if (shown == 0)
                ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1f), "  (none yet)");

            ImGui.EndTabItem();
        }

        // ── Karma ─────────────────────────────────────────────
        private void DrawKarmaTab()
        {
            if (!ImGui.BeginTabItem("Karma")) return;

            ImGui.Text($"Current Karma: {data.KarmaValue}");
            ImGui.Text($"Tier: {data.KarmaTier}");

            float normalized = (data.KarmaValue + 15f) / 30f;
            ImGui.ProgressBar(Math.Clamp(normalized, 0f, 1f), new Vector2(-1, 20), $"{data.KarmaValue}");

            ImGui.Separator();

            if (!string.IsNullOrEmpty(data.KarmaEffects))
            {
                ImGui.Text("Active Effects:");
                ImGui.TextColored(new Vector4(0.8f, 0.8f, 0.2f, 1f), $"  {data.KarmaEffects}");
            }
            else
            {
                ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1f), "No active karma effects");
            }

            ImGui.EndTabItem();
        }

        // ── Escalation ────────────────────────────────────────
        private void DrawEscalationTab()
        {
            if (!ImGui.BeginTabItem("Doom Meter")) return;

            ImGui.Text($"Meter: {data.EscalationMeter:F1}%");
            ImGui.Text($"Threshold: {data.EscalationThreshold}% — {data.EscalationThresholdName}");

            float frac = (float)(data.EscalationMeter / 100.0);
            ImGui.ProgressBar(frac, new Vector2(-1, 24), $"{data.EscalationMeter:F1}%");

            ImGui.Separator();

            ImGui.Text("Thresholds:");
            DrawThresholdLine(25, "Unease", data.EscalationMeter);
            DrawThresholdLine(50, "Dread", data.EscalationMeter);
            DrawThresholdLine(75, "Terror", data.EscalationMeter);
            DrawThresholdLine(100, "Cataclysm", data.EscalationMeter);

            ImGui.EndTabItem();
        }

        private void DrawThresholdLine(int threshold, string name, double current)
        {
            bool active = current >= threshold;
            var color = active
                ? new Vector4(1f, 0.3f, 0.3f, 1f)
                : new Vector4(0.5f, 0.5f, 0.5f, 1f);
            string marker = active ? "[X]" : "[ ]";
            ImGui.TextColored(color, $"  {marker} {threshold}% — {name}");
        }

        // ── Bounty ────────────────────────────────────────────
        private void DrawBountyTab()
        {
            if (!ImGui.BeginTabItem("Bounty")) return;

            ImGui.Text($"Your Bounty: {data.BountyCount}");
            ImGui.Text($"Threshold: {data.BountyThreshold}");

            float frac = (float)data.BountyCount / Math.Max(data.BountyThreshold, 1);
            ImGui.ProgressBar(Math.Min(frac, 1f), new Vector2(-1, 18), $"{data.BountyCount}/{data.BountyThreshold}");

            ImGui.Separator();

            if (data.BountyCount == 0)
            {
                ImGui.TextColored(new Vector4(0.4f, 0.8f, 0.4f, 1f), "No active bounty — you're safe... for now.");
            }
            else if (data.BountyCount >= data.BountyThreshold - 1)
            {
                ImGui.TextColored(new Vector4(1f, 0.2f, 0.2f, 1f), "!! ONE MORE BOUNTY AND YOU'RE DONE !!");
            }
            else
            {
                ImGui.TextColored(new Vector4(1f, 0.65f, 0f, 1f), "Viewers are targeting you...");
            }

            ImGui.EndTabItem();
        }

        // ── Action Feed ───────────────────────────────────────
        private void DrawFeedTab()
        {
            if (!ImGui.BeginTabItem("Feed")) return;

            ImGui.Text("Action History (newest first):");
            ImGui.Separator();

            int count = 0;
            foreach (var entry in data.ActionFeed.Reverse())
            {
                ImGui.Text(entry.ToString());
                count++;
                if (count >= 30) break;
            }

            if (count == 0)
                ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1f), "(no actions recorded yet)");

            ImGui.EndTabItem();
        }

        // ── Helpers ───────────────────────────────────────────

        private static Vector4 EscalationColor(float fraction)
        {
            if (fraction < 0.25f) return new Vector4(0.3f, 0.9f, 0.3f, 1f);
            if (fraction < 0.50f) return new Vector4(1f, 1f, 0.2f, 1f);
            if (fraction < 0.75f) return new Vector4(1f, 0.5f, 0.1f, 1f);
            return new Vector4(1f, 0.2f, 0.2f, 1f);
        }

        // ═══════════════════════════════════════════════════════
        //  PUBLIC CONTROLS
        // ═══════════════════════════════════════════════════════

        public void ToggleVisibility()
        {
            windowOpen = !windowOpen;
        }

        public void Show() => windowOpen = true;
        public void Hide() => windowOpen = false;
    }
}
#endif
