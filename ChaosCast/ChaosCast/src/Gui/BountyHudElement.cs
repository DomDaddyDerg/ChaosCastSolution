using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace ChaosCast.Gui
{
    /// <summary>
    /// Client-side HUD element showing bounty count on targeted player.
    /// Visual style matches KarmaHudElement: bold threat label, stat bar, count readout.
    /// Draggable with position persistence. Only visible when player has active bounty.
    /// </summary>
    public class BountyHudElement : HudElement
    {
        private int bountyCount;
        private int threshold;
        private bool isVisible;

        private bool isDragging;
        private double dragOffsetX;
        private double dragOffsetY;
        private double hudX;
        private double hudY;

        private const double HudWidth = 220;
        private const double HudHeight = 58;

        public override string ToggleKeyCombinationCode => null;

        public BountyHudElement(ICoreClientAPI capi) : base(capi)
        {
            bountyCount = 0;
            threshold = 5;
            isVisible = false;

            if (!TryLoadSavedPosition())
            {
                InitDefaultPosition();
            }
        }

        private void InitDefaultPosition()
        {
            double screenW = capi.Render.FrameWidth / RuntimeEnv.GUIScale;
            hudX = screenW - HudWidth - 15;
            hudY = 496;
        }

        private bool TryLoadSavedPosition()
        {
            if (HudPositionManager.TryGetPosition("bounty", out double x, out double y))
            {
                hudX = x;
                hudY = y;
                return true;
            }
            return false;
        }

        private void SavePosition()
        {
            HudPositionManager.SetPosition("bounty", hudX, hudY);
        }

        private void ComposeHud()
        {
            var dialogBounds = ElementBounds.Fixed(EnumDialogArea.None, hudX, hudY, HudWidth, HudHeight);
            dialogBounds.BothSizing = ElementSizing.Fixed;

            var bgBounds = ElementBounds.Fixed(0, 0, HudWidth, HudHeight).WithFixedPadding(0);
            bgBounds.BothSizing = ElementSizing.Fixed;

            double innerW = HudWidth - 20;

            var tierTextBounds  = ElementBounds.Fixed(10, 6, innerW, 18);
            var barBounds       = ElementBounds.Fixed(10, 26, innerW, 12);
            var valueTextBounds = ElementBounds.Fixed(10, 42, innerW, 14);

            double ratio = threshold > 0 ? (double)bountyCount / threshold : 0;

            var tierFont = CairoFont.WhiteSmallText();
            tierFont.FontWeight = Cairo.FontWeight.Bold;
            tierFont.UnscaledFontsize = 15;
            tierFont.Color = GetThreatColor(ratio);

            var valueFont = CairoFont.WhiteSmallText();
            valueFont.UnscaledFontsize = 12;
            valueFont.Color = new double[] { 0.85, 0.85, 0.85, 1.0 };

            double[] barColor = GetBarColor(ratio);
            float barFill = (float)Math.Clamp(ratio, 0, 1);

            string threatLabel = GetThreatLabel(ratio);

            SingleComposer = capi.Gui.CreateCompo("bountyhud", dialogBounds)
                .AddDialogBG(bgBounds, false)
                .AddDynamicText(threatLabel, tierFont, tierTextBounds, "tierText")
                .AddStatbar(barBounds, barColor, false, "bountyBar")
                .AddDynamicText($"Bounty: {bountyCount}/{threshold}", valueFont, valueTextBounds, "valueText")
                .Compose();

            var bar = SingleComposer.GetStatbar("bountyBar");
            if (bar != null)
            {
                bar.SetLineInterval(1f / Math.Max(threshold, 1));
                bar.SetValues(barFill, 0f, 1f);
            }
        }

        private string GetThreatLabel(double ratio)
        {
            if (ratio >= 1.0) return "WANTED";
            if (ratio >= 0.8) return "High Bounty";
            if (ratio >= 0.5) return "Bounty Active";
            return "Bounty Placed";
        }

        private double[] GetThreatColor(double ratio)
        {
            if (ratio >= 1.0) return [1.0, 0.1, 0.1, 1.0];
            if (ratio >= 0.8) return [1.0, 0.4, 0.1, 1.0];
            if (ratio >= 0.5) return [1.0, 0.7, 0.2, 1.0];
            return [0.95, 0.9, 0.4, 1.0];
        }

        private double[] GetBarColor(double ratio)
        {
            if (ratio >= 0.8) return [0.9, 0.2, 0.1, 0.9];
            if (ratio >= 0.5) return [1.0, 0.55, 0.0, 0.9];
            return [0.95, 0.85, 0.2, 0.9];
        }

        public void UpdateBounty(int count, int thresholdValue)
        {
            bool wasVisible = isVisible;
            bountyCount = count;
            threshold = thresholdValue;
            isVisible = (count > 0);

            ComposeHud();

            if (isVisible && !wasVisible)
            {
                TryOpen();
            }
            else if (!isVisible && wasVisible)
            {
                TryClose();
            }
        }

        public override bool ShouldReceiveMouseEvents() => true;
        public override bool ShouldReceiveKeyboardEvents() => false;
        public override bool ShouldReceiveRenderEvents() => true;
        public override bool Focusable => false;

        public override void OnMouseDown(MouseEvent args)
        {
            if (!isVisible) return;

            double mouseX = args.X / RuntimeEnv.GUIScale;
            double mouseY = args.Y / RuntimeEnv.GUIScale;

            if (mouseX >= hudX && mouseX <= hudX + HudWidth &&
                mouseY >= hudY && mouseY <= hudY + HudHeight)
            {
                isDragging = true;
                dragOffsetX = mouseX - hudX;
                dragOffsetY = mouseY - hudY;
                args.Handled = true;
            }
        }

        public override void OnMouseUp(MouseEvent args)
        {
            if (isDragging)
            {
                isDragging = false;
                SavePosition();
                args.Handled = true;
            }
        }

        public override void OnMouseMove(MouseEvent args)
        {
            if (isDragging)
            {
                double mouseX = args.X / RuntimeEnv.GUIScale;
                double mouseY = args.Y / RuntimeEnv.GUIScale;

                hudX = mouseX - dragOffsetX;
                hudY = mouseY - dragOffsetY;

                double screenW = capi.Render.FrameWidth / RuntimeEnv.GUIScale;
                double screenH = capi.Render.FrameHeight / RuntimeEnv.GUIScale;
                hudX = Math.Clamp(hudX, 0, screenW - HudWidth);
                hudY = Math.Clamp(hudY, 0, screenH - HudHeight);

                ComposeHud();
                args.Handled = true;
            }
        }

        public override void OnRenderGUI(float deltaTime)
        {
            if (isVisible)
            {
                base.OnRenderGUI(deltaTime);
            }
        }

        public override bool TryClose()
        {
            if (isVisible && bountyCount > 0)
            {
                return false;
            }
            return base.TryClose();
        }
    }
}
