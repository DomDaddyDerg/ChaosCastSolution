using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace ChaosCast.Gui
{
    /// <summary>
    /// Client-side HUD element displaying the global Escalation/Doom Meter.
    /// Visual style matches KarmaHudElement: bold tier label, stat bar, value readout.
    /// Draggable with position persistence.
    /// </summary>
    public class EscalationHudElement : HudElement
    {
        private double meterValue;
        private int currentThreshold;
        private string thresholdName;

        private bool isDragging;
        private double dragOffsetX;
        private double dragOffsetY;
        private double hudX;
        private double hudY;

        private const double HudWidth = 220;
        private const double HudHeight = 58;

        public override string ToggleKeyCombinationCode => null;

        public EscalationHudElement(ICoreClientAPI capi) : base(capi)
        {
            meterValue = 0;
            currentThreshold = 0;
            thresholdName = "Peaceful";

            if (!TryLoadSavedPosition())
            {
                InitDefaultPosition();
            }
        }

        private void InitDefaultPosition()
        {
            double screenW = capi.Render.FrameWidth / RuntimeEnv.GUIScale;
            hudX = screenW - HudWidth - 15;
            hudY = 430;
        }

        private bool TryLoadSavedPosition()
        {
            if (HudPositionManager.TryGetPosition("escalation", out double x, out double y))
            {
                hudX = x;
                hudY = y;
                return true;
            }
            return false;
        }

        private void SavePosition()
        {
            HudPositionManager.SetPosition("escalation", hudX, hudY);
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

            var tierFont = CairoFont.WhiteSmallText();
            tierFont.FontWeight = Cairo.FontWeight.Bold;
            tierFont.UnscaledFontsize = 15;
            tierFont.Color = GetThresholdColor(currentThreshold);

            var valueFont = CairoFont.WhiteSmallText();
            valueFont.UnscaledFontsize = 12;
            valueFont.Color = new double[] { 0.85, 0.85, 0.85, 1.0 };

            double[] barColor = GetBarColor(meterValue);
            float barFill = (float)Math.Clamp(meterValue / 100.0, 0, 1);

            SingleComposer = capi.Gui.CreateCompo("escalationhud", dialogBounds)
                .AddDialogBG(bgBounds, false)
                .AddDynamicText(thresholdName, tierFont, tierTextBounds, "tierText")
                .AddStatbar(barBounds, barColor, false, "doomBar")
                .AddDynamicText($"Doom: {meterValue:F0}%", valueFont, valueTextBounds, "valueText")
                .Compose();

            var bar = SingleComposer.GetStatbar("doomBar");
            if (bar != null)
            {
                bar.SetLineInterval(0.25f);
                bar.SetValues(barFill, 0f, 1f);
            }
        }

        private double[] GetThresholdColor(int threshold)
        {
            return threshold switch
            {
                0 => [0.4, 0.9, 0.4, 1.0],
                1 => [0.9, 0.9, 0.3, 1.0],
                2 => [1.0, 0.65, 0.0, 1.0],
                3 => [1.0, 0.3, 0.1, 1.0],
                4 => [1.0, 0.0, 0.0, 1.0],
                _ => [0.7, 0.7, 0.7, 1.0]
            };
        }

        private double[] GetBarColor(double value)
        {
            if (value >= 75.0) return [0.9, 0.15, 0.1, 0.9];
            if (value >= 50.0) return [1.0, 0.55, 0.0, 0.9];
            if (value >= 25.0) return [0.95, 0.85, 0.2, 0.9];
            return [0.3, 0.8, 0.3, 0.9];
        }

        public void UpdateMeter(double value, int threshold, string name)
        {
            meterValue = value;
            currentThreshold = threshold;
            thresholdName = name;

            ComposeHud();

            if (!IsOpened())
            {
                TryOpen();
            }
        }

        public override bool ShouldReceiveMouseEvents() => true;
        public override bool ShouldReceiveKeyboardEvents() => false;
        public override bool ShouldReceiveRenderEvents() => true;
        public override bool Focusable => false;

        public override void OnMouseDown(MouseEvent args)
        {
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
            base.OnRenderGUI(deltaTime);
        }

        public override bool TryClose()
        {
            return false;
        }
    }
}
