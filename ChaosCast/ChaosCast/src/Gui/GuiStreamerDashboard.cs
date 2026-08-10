// DISABLED: ripls' Gui dashboard - enable when Gui.dll reference issues are resolved
// To enable: add ENABLE_GUI_DASHBOARD to project DefineConstants
#if ENABLE_GUI_DASHBOARD
using System;
using System.Linq;
using Gui;
using Gui.Widgets;
using Gui.Rendering.Text;
using OpenTK.Mathematics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChaosCast.Gui
{
    /// <summary>
    /// Modern ripls' Gui-powered Streamer Dashboard.
    /// Replaces the legacy ImGui dashboard with a sleek, themed interface.
    ///
    /// Lifecycle:
    ///   1. TryInitialize() — called from StartClientSide
    ///   2. Dashboard is shown/hidden via F7 hotkey
    ///   3. Shutdown() — cleans up resources on Dispose
    /// </summary>
    public class GuiStreamerDashboard
    {
        private readonly ICoreClientAPI capi;
        private readonly ImGuiDashboardData data;
        private readonly ILogger logger;

        private StreamerDashboardGui? dashboardGui;
        private bool isInitialized;

        public bool IsInitialized => isInitialized;

        public GuiStreamerDashboard(ICoreClientAPI capi, ImGuiDashboardData data, ILogger logger)
        {
            this.capi = capi;
            this.data = data;
            this.logger = logger;
        }

        /// <summary>
        /// Initialize the Gui-based streamer dashboard and register hotkey.
        /// </summary>
        public bool TryInitialize()
        {
            try
            {
                // Check if the Gui mod is available
                if (!capi.ModLoader.IsModEnabled("gui"))
                {
                    logger.Warning("[ChaosCast] Streamer Dashboard: ripls' Gui mod not detected - dashboard disabled");
                    return false;
                }

                // Register F7 hotkey to toggle dashboard
                capi.Input.RegisterHotKey("streamerdashboard", "Toggle Streamer Dashboard", GlKeys.F7);
                capi.Input.SetHotKeyHandler("streamerdashboard", _ =>
                {
                    ToggleVisibility();
                    return true;
                });

                isInitialized = true;
                logger.Notification("[ChaosCast] Gui Streamer Dashboard initialized — press F7 to toggle");
                return true;
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] Gui dashboard init failed: {0}", ex.Message);
                return false;
            }
        }

        public void Shutdown()
        {
            try
            {
                dashboardGui?.TryClose();
                dashboardGui = null;
            }
            catch { /* best effort */ }

            isInitialized = false;
        }

        public void ToggleVisibility()
        {
            if (dashboardGui == null || !dashboardGui.IsOpened())
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        public void Show()
        {
            if (dashboardGui == null)
            {
                dashboardGui = new StreamerDashboardGui(capi, data, logger);
            }

            if (!dashboardGui.IsOpened())
            {
                dashboardGui.TryOpen();
            }
        }

        public void Hide()
        {
            dashboardGui?.TryClose();
        }
    }

    /// <summary>
    /// The actual Gui window implementation.
    /// </summary>
    internal class StreamerDashboardGui : GuiBase
    {
        private readonly ImGuiDashboardData data;
        private readonly ILogger logger;

        public StreamerDashboardGui(ICoreClientAPI capi, ImGuiDashboardData data, ILogger logger) : base(capi)
        {
            this.data = data;
            this.logger = logger;
        }

        protected override WindowConfig CreateWindowConfig() => new()
        {
            Size = new Vector2(480, 400),
            Draggable = true,
            Resizable = true,
            MinSize = new Vector2(400, 350),
        };

        protected override Widget Build()
        {
            return new Theme(
                data: LoadVoidTheme(),
                child: new WindowFrame(
                    title: "🎮 ChaosCast Dashboard",
                    onClose: () => TryClose(),
                    child: new _DashboardContent(data, logger)
                )
            );
        }

        private ThemeData LoadVoidTheme()
        {
            // "void" theme colors - dark, mysterious, fitting for void mechanics
            var colorScheme = new ColorScheme
            {
                Primary = new Vector4(0.5f, 0.2f, 0.8f, 1f),        // Deep purple
                OnPrimary = new Vector4(1f, 1f, 1f, 1f),            // White text
                Surface = new Vector4(0.12f, 0.12f, 0.15f, 1f),     // Very dark blue-black
                OnSurface = new Vector4(0.85f, 0.85f, 0.9f, 1f),    // Light gray text
                Background = new Vector4(0.08f, 0.08f, 0.1f, 1f),   // Near black
                OnBackground = new Vector4(0.8f, 0.8f, 0.85f, 1f),  // Gray text
                Border = new Vector4(0.3f, 0.2f, 0.4f, 1f),         // Dark purple border
                Error = new Vector4(0.9f, 0.2f, 0.3f, 1f),          // Red
                OnError = new Vector4(1f, 1f, 1f, 1f)               // White
            };

            var textTheme = new TextTheme
            {
                Headline = new TextStyle { FontSize = 20, Color = colorScheme.OnSurface },
                Body = new TextStyle { FontSize = 14, Color = colorScheme.OnSurface },
                Label = new TextStyle { FontSize = 12, Color = new Vector4(0.6f, 0.6f, 0.65f, 1f) }
            };

            return new ThemeData(colorScheme, textTheme);
        }
    }

    /// <summary>
    /// Main dashboard content with tabbed interface.
    /// </summary>
    internal class _DashboardContent : StatefulWidget
    {
        public ImGuiDashboardData Data { get; }
        public ILogger Logger { get; }

        public _DashboardContent(ImGuiDashboardData data, ILogger logger)
        {
            Data = data;
            Logger = logger;
        }

        public override State CreateState() => new _DashboardContentState();
    }

    internal class _DashboardContentState : State<_DashboardContent>
    {
        private int _selectedTab = 0;

        public override Widget Build(BuildContext ctx)
        {
            var theme = Theme.Of(ctx);

            return new Column(
                mainAxisSize: MainAxisSize.Max,
                crossAxisAlignment: CrossAxisAlignment.Stretch,
                spacing: 0,
                children:
                [
                    // Tab buttons
                    BuildTabBar(theme),
                    // Tab content
                    new Expanded(
                        child: new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Background,
                                Padding = EdgeInsets.All(16)
                            },
                            child: BuildTabContent(theme)
                        )
                    )
                ]
            );
        }

        private Widget BuildTabBar(ThemeData theme)
        {
            var tabs = new[] { "Overview", "Karma", "Doom Meter", "Bounty", "Feed" };

            return new Container(
                style: new BoxStyle
                {
                    Color = theme.ColorScheme.Surface,
                    Border = new Border(bottom: new BorderSide(theme.ColorScheme.Border, 2))
                },
                child: new Row(
                    mainAxisSize: MainAxisSize.Max,
                    spacing: 0,
                    children: tabs.Select((tab, index) => BuildTabButton(theme, tab, index)).ToArray()
                )
            );
        }

        private Widget BuildTabButton(ThemeData theme, string label, int index)
        {
            bool isSelected = _selectedTab == index;
            var bgColor = isSelected ? theme.ColorScheme.Primary : new Vector4(0, 0, 0, 0);
            var textColor = isSelected ? theme.ColorScheme.OnPrimary : theme.ColorScheme.OnSurface;

            return new GestureDetector(
                onTap: _ => SetState(() => _selectedTab = index),
                child: new Container(
                    style: new BoxStyle
                    {
                        Color = bgColor,
                        Padding = EdgeInsets.Symmetric(horizontal: 16, vertical: 10),
                        Border = isSelected ? null : new Border(bottom: new BorderSide(theme.ColorScheme.Border, 2))
                    },
                    child: new Text(label, new TextStyle { FontSize = 14, Color = textColor })
                )
            );
        }

        private Widget BuildTabContent(ThemeData theme)
        {
            return _selectedTab switch
            {
                0 => BuildOverviewTab(theme),
                1 => BuildKarmaTab(theme),
                2 => BuildEscalationTab(theme),
                3 => BuildBountyTab(theme),
                4 => BuildFeedTab(theme),
                _ => new Center(child: new Text("Unknown tab"))
            };
        }

        // ══════════════════════════════════════════════════════════
        //  TAB IMPLEMENTATIONS
        // ══════════════════════════════════════════════════════════

        private Widget BuildOverviewTab(ThemeData theme)
        {
            var data = widget.Data;

            var karmaColor = data.KarmaValue < 0
                ? new Vector4(1f, 0.3f, 0.3f, 1f)      // Red for negative
                : data.KarmaValue > 0
                    ? new Vector4(1f, 0.84f, 0f, 1f)    // Gold for positive
                    : new Vector4(0.7f, 0.7f, 0.7f, 1f); // Gray for neutral

            var escalFrac = (float)(data.EscalationMeter / 100.0);
            var escalColor = EscalationColor(escalFrac);

            return new SingleChildScrollView(
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 16,
                    children:
                    [
                        new Text("Twitch Integration Status", theme.TextTheme.Headline),

                        // Karma display
                        new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Surface,
                                CornerRadius = new Vector4(8),
                                Padding = EdgeInsets.All(12)
                            },
                            child: new Column(
                                crossAxisAlignment: CrossAxisAlignment.Stretch,
                                spacing: 8,
                                children:
                                [
                                    new Text($"Karma: {data.KarmaValue} ({data.KarmaTier})", new TextStyle { Color = karmaColor, FontSize = 16 })
                                ]
                            )
                        ),

                        // Doom Meter display
                        new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Surface,
                                CornerRadius = new Vector4(8),
                                Padding = EdgeInsets.All(12)
                            },
                            child: new Column(
                                crossAxisAlignment: CrossAxisAlignment.Stretch,
                                spacing: 8,
                                children:
                                [
                                    new Text($"Doom Meter: {data.EscalationMeter:F1}% ({data.EscalationThresholdName})", new TextStyle { Color = escalColor, FontSize = 16 }),
                                    BuildProgressBar(theme, escalFrac, escalColor)
                                ]
                            )
                        ),

                        // Bounty display
                        data.BountyCount > 0 ? BuildBountyDisplay(theme, data) : BuildNoBountyDisplay(theme),

                        // Recent actions
                        new Text("Recent Actions", theme.TextTheme.Body),
                        BuildRecentActionsList(theme, data)
                    ]
                )
            );
        }

        private Widget BuildBountyDisplay(ThemeData theme, ImGuiDashboardData data)
        {
            var bountyFrac = (float)data.BountyCount / Math.Max(data.BountyThreshold, 1);
            var bountyColor = bountyFrac >= 0.8f
                ? new Vector4(1f, 0.2f, 0.2f, 1f)
                : new Vector4(1f, 0.65f, 0f, 1f);

            return new Container(
                style: new BoxStyle
                {
                    Color = theme.ColorScheme.Surface,
                    CornerRadius = new Vector4(8),
                    Padding = EdgeInsets.All(12)
                },
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 8,
                    children:
                    [
                        new Text($"Bounty: {data.BountyCount}/{data.BountyThreshold}", new TextStyle { Color = bountyColor, FontSize = 16 }),
                        BuildProgressBar(theme, Math.Min(bountyFrac, 1f), bountyColor)
                    ]
                )
            );
        }

        private Widget BuildNoBountyDisplay(ThemeData theme)
        {
            return new Container(
                style: new BoxStyle
                {
                    Color = theme.ColorScheme.Surface,
                    CornerRadius = new Vector4(8),
                    Padding = EdgeInsets.All(12)
                },
                child: new Text("Bounty: none", new TextStyle { Color = new Vector4(0.5f, 0.5f, 0.5f, 1f), FontSize = 16 })
            );
        }

        private Widget BuildRecentActionsList(ThemeData theme, ImGuiDashboardData data)
        {
            var recentActions = data.ActionFeed.Reverse().Take(5).ToList();

            if (recentActions.Count == 0)
            {
                return new Text("(no actions yet)", new TextStyle { Color = new Vector4(0.5f, 0.5f, 0.5f, 1f) });
            }

            return new Column(
                crossAxisAlignment: CrossAxisAlignment.Stretch,
                spacing: 4,
                children: recentActions.Select(entry =>
                    new Text($"  • {entry}", theme.TextTheme.Label)
                ).ToArray()
            );
        }

        private Widget BuildKarmaTab(ThemeData theme)
        {
            var data = widget.Data;
            var normalized = (data.KarmaValue + 15f) / 30f;
            var karmaColor = data.KarmaValue < 0
                ? new Vector4(1f, 0.3f, 0.3f, 1f)
                : data.KarmaValue > 0
                    ? new Vector4(1f, 0.84f, 0f, 1f)
                    : new Vector4(0.7f, 0.7f, 0.7f, 1f);

            return new SingleChildScrollView(
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 16,
                    children:
                    [
                        new Text("Karma System", theme.TextTheme.Headline),

                        new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Surface,
                                CornerRadius = new Vector4(8),
                                Padding = EdgeInsets.All(12)
                            },
                            child: new Column(
                                crossAxisAlignment: CrossAxisAlignment.Stretch,
                                spacing: 8,
                                children:
                                [
                                    new Text($"Current Karma: {data.KarmaValue}", new TextStyle { Color = karmaColor, FontSize = 18 }),
                                    new Text($"Tier: {data.KarmaTier}", theme.TextTheme.Body),
                                    BuildProgressBar(theme, Math.Clamp(normalized, 0f, 1f), karmaColor)
                                ]
                            )
                        ),

                        !string.IsNullOrEmpty(data.KarmaEffects)
                            ? BuildKarmaEffectsDisplay(theme, data.KarmaEffects)
                            : new Text("No active karma effects", new TextStyle { Color = new Vector4(0.5f, 0.5f, 0.5f, 1f) })
                    ]
                )
            );
        }

        private Widget BuildKarmaEffectsDisplay(ThemeData theme, string effects)
        {
            return new Container(
                style: new BoxStyle
                {
                    Color = theme.ColorScheme.Surface,
                    CornerRadius = new Vector4(8),
                    Padding = EdgeInsets.All(12)
                },
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 8,
                    children:
                    [
                        new Text("Active Effects:", theme.TextTheme.Body),
                        new Text(effects, new TextStyle { Color = new Vector4(0.8f, 0.8f, 0.2f, 1f), FontSize = 14 })
                    ]
                )
            );
        }

        private Widget BuildEscalationTab(ThemeData theme)
        {
            var data = widget.Data;
            var frac = (float)(data.EscalationMeter / 100.0);
            var escalColor = EscalationColor(frac);

            return new SingleChildScrollView(
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 16,
                    children:
                    [
                        new Text("Doom Meter", theme.TextTheme.Headline),

                        new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Surface,
                                CornerRadius = new Vector4(8),
                                Padding = EdgeInsets.All(12)
                            },
                            child: new Column(
                                crossAxisAlignment: CrossAxisAlignment.Stretch,
                                spacing: 8,
                                children:
                                [
                                    new Text($"Meter: {data.EscalationMeter:F1}%", new TextStyle { Color = escalColor, FontSize = 18 }),
                                    new Text($"Threshold: {data.EscalationThreshold}% — {data.EscalationThresholdName}", theme.TextTheme.Body),
                                    BuildProgressBar(theme, frac, escalColor)
                                ]
                            )
                        ),

                        new Text("Thresholds:", theme.TextTheme.Body),
                        BuildThresholdLine(theme, 25, "Unease", data.EscalationMeter),
                        BuildThresholdLine(theme, 50, "Dread", data.EscalationMeter),
                        BuildThresholdLine(theme, 75, "Terror", data.EscalationMeter),
                        BuildThresholdLine(theme, 100, "Cataclysm", data.EscalationMeter)
                    ]
                )
            );
        }

        private Widget BuildThresholdLine(ThemeData theme, int threshold, string name, double current)
        {
            bool active = current >= threshold;
            var color = active
                ? new Vector4(1f, 0.3f, 0.3f, 1f)
                : new Vector4(0.5f, 0.5f, 0.5f, 1f);
            string marker = active ? "✓" : "○";

            return new Container(
                style: new BoxStyle
                {
                    Color = theme.ColorScheme.Surface,
                    CornerRadius = new Vector4(4),
                    Padding = EdgeInsets.Symmetric(horizontal: 12, vertical: 8),
                    Margin = EdgeInsets.Only(bottom: 4)
                },
                child: new Text($"{marker} {threshold}% — {name}", new TextStyle { Color = color, FontSize = 14 })
            );
        }

        private Widget BuildBountyTab(ThemeData theme)
        {
            var data = widget.Data;
            var frac = (float)data.BountyCount / Math.Max(data.BountyThreshold, 1);
            var bountyColor = frac >= 0.8f
                ? new Vector4(1f, 0.2f, 0.2f, 1f)
                : new Vector4(1f, 0.65f, 0f, 1f);

            string statusMessage;
            Vector4 statusColor;

            if (data.BountyCount == 0)
            {
                statusMessage = "No active bounty — you're safe... for now.";
                statusColor = new Vector4(0.4f, 0.8f, 0.4f, 1f);
            }
            else if (data.BountyCount >= data.BountyThreshold - 1)
            {
                statusMessage = "⚠️ ONE MORE BOUNTY AND YOU'RE DONE ⚠️";
                statusColor = new Vector4(1f, 0.2f, 0.2f, 1f);
            }
            else
            {
                statusMessage = "Viewers are targeting you...";
                statusColor = new Vector4(1f, 0.65f, 0f, 1f);
            }

            return new SingleChildScrollView(
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 16,
                    children:
                    [
                        new Text("Bounty System", theme.TextTheme.Headline),

                        new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Surface,
                                CornerRadius = new Vector4(8),
                                Padding = EdgeInsets.All(12)
                            },
                            child: new Column(
                                crossAxisAlignment: CrossAxisAlignment.Stretch,
                                spacing: 8,
                                children:
                                [
                                    new Text($"Your Bounty: {data.BountyCount}", new TextStyle { Color = bountyColor, FontSize = 18 }),
                                    new Text($"Threshold: {data.BountyThreshold}", theme.TextTheme.Body),
                                    BuildProgressBar(theme, Math.Min(frac, 1f), bountyColor)
                                ]
                            )
                        ),

                        new Container(
                            style: new BoxStyle
                            {
                                Color = theme.ColorScheme.Surface,
                                CornerRadius = new Vector4(8),
                                Padding = EdgeInsets.All(12)
                            },
                            child: new Text(statusMessage, new TextStyle { Color = statusColor, FontSize = 14 })
                        )
                    ]
                )
            );
        }

        private Widget BuildFeedTab(ThemeData theme)
        {
            var data = widget.Data;
            var actionHistory = data.ActionFeed.Reverse().Take(30).ToList();

            return new SingleChildScrollView(
                child: new Column(
                    crossAxisAlignment: CrossAxisAlignment.Stretch,
                    spacing: 16,
                    children:
                    [
                        new Text("Action History", theme.TextTheme.Headline),
                        new Text("(newest first)", theme.TextTheme.Label),

                        actionHistory.Count > 0
                            ? new Column(
                                crossAxisAlignment: CrossAxisAlignment.Stretch,
                                spacing: 2,
                                children: actionHistory.Select(entry =>
                                    new Container(
                                        style: new BoxStyle
                                        {
                                            Color = theme.ColorScheme.Surface,
                                            CornerRadius = new Vector4(4),
                                            Padding = EdgeInsets.Symmetric(horizontal: 8, vertical: 6),
                                            Margin = EdgeInsets.Only(bottom: 2)
                                        },
                                        child: new Text(entry.ToString(), theme.TextTheme.Label)
                                    )
                                ).ToArray()
                            )
                            : new Text("(no actions recorded yet)", new TextStyle { Color = new Vector4(0.5f, 0.5f, 0.5f, 1f) })
                    ]
                )
            );
        }

        // ══════════════════════════════════════════════════════════
        //  HELPER METHODS
        // ══════════════════════════════════════════════════════════

        private Widget BuildProgressBar(ThemeData theme, float fraction, Vector4 color)
        {
            return new Container(
                style: new BoxStyle
                {
                    Color = new Vector4(0.2f, 0.2f, 0.2f, 1f),
                    CornerRadius = new Vector4(4),
                    Height = 20
                },
                child: new Align(
                    alignment: Alignment.CenterLeft,
                    child: new FractionallySizedBox(
                        widthFactor: fraction,
                        child: new Container(
                            style: new BoxStyle
                            {
                                Color = color,
                                CornerRadius = new Vector4(4)
                            }
                        )
                    )
                )
            );
        }

        private static Vector4 EscalationColor(float fraction)
        {
            if (fraction < 0.25f) return new Vector4(0.3f, 0.9f, 0.3f, 1f);  // Green
            if (fraction < 0.50f) return new Vector4(1f, 1f, 0.2f, 1f);      // Yellow
            if (fraction < 0.75f) return new Vector4(1f, 0.5f, 0.1f, 1f);    // Orange
            return new Vector4(1f, 0.2f, 0.2f, 1f);                           // Red
        }
    }
}
#endif // ENABLE_GUI_DASHBOARD
