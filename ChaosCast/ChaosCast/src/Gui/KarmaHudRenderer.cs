using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace ChaosCast.Gui
{
    public class KarmaHudElement : HudElement
    {
        private int currentKarma;
        private string currentTier = "Neutral";
        private string currentEffects = "";
        private bool autoHide = true;
        private long pulseExpiry;
        private int previousKarma;
        private bool isDragging;
        private double dragOffsetX;
        private double dragOffsetY;
        private double hudX;
        private double hudY;

        private const double HudWidth = 220;
        private const int KarmaMax = 15;
        private const long PulseDurationMs = 1200;
        private const double MinimapClearance = 350;

        public override string ToggleKeyCombinationCode => null;

        public KarmaHudElement(ICoreClientAPI capi, bool autoHideAtNeutral, string hudPosition) : base(capi)
        {
            autoHide = autoHideAtNeutral;

            if (!TryLoadSavedPosition())
            {
                InitDefaultPosition(hudPosition ?? "top-right");
            }

            ComposeHud();
        }

        private void InitDefaultPosition(string position)
        {
            double screenW = capi.Render.FrameWidth / RuntimeEnv.GUIScale;
            double screenH = capi.Render.FrameHeight / RuntimeEnv.GUIScale;

            switch (position.ToLowerInvariant())
            {
                case "top-left":
                    hudX = 10;
                    hudY = 10;
                    break;
                case "bottom-left":
                    hudX = 10;
                    hudY = screenH - 100;
                    break;
                case "bottom-right":
                    hudX = screenW - HudWidth - 10;
                    hudY = screenH - 100;
                    break;
                case "top-right":
                default:
                    hudX = screenW - HudWidth - 15;
                    hudY = MinimapClearance;
                    break;
            }
        }

        private bool TryLoadSavedPosition()
        {
            if (HudPositionManager.TryGetPosition("karma", out double x, out double y))
            {
                hudX = x;
                hudY = y;
                return true;
            }
            return false;
        }

        private void SavePosition()
        {
            HudPositionManager.SetPosition("karma", hudX, hudY);
        }

        private void ComposeHud()
        {
            bool hasEffects = !string.IsNullOrEmpty(currentEffects);
            double hudHeight = hasEffects ? 78 : 58;

            var dialogBounds = ElementBounds.Fixed(EnumDialogArea.None, hudX, hudY, HudWidth, hudHeight);
            dialogBounds.BothSizing = ElementSizing.Fixed;

            var bgBounds = ElementBounds.Fixed(0, 0, HudWidth, hudHeight).WithFixedPadding(0);
            bgBounds.BothSizing = ElementSizing.Fixed;

            double innerW = HudWidth - 20;

            var tierTextBounds   = ElementBounds.Fixed(10, 6, innerW, 18);
            var barBounds        = ElementBounds.Fixed(10, 26, innerW, 12);
            var karmaTextBounds  = ElementBounds.Fixed(10, 42, innerW, 14);

            double[] darkColor = { 0.55, 0.2, 0.7, 0.9 };
            double[] lightColor = { 0.94, 0.82, 0.24, 0.9 };

            double darkFill = currentKarma < 0 ? Math.Min(1.0, Math.Abs(currentKarma) / (double)KarmaMax) : 0;
            double lightFill = currentKarma > 0 ? Math.Min(1.0, currentKarma / (double)KarmaMax) : 0;

            var tierFont = CairoFont.WhiteSmallText();
            tierFont.FontWeight = Cairo.FontWeight.Bold;
            tierFont.UnscaledFontsize = 15;
            ApplyTierColor(tierFont);

            var karmaFont = CairoFont.WhiteSmallText();
            karmaFont.UnscaledFontsize = 12;
            karmaFont.Color = new double[] { 0.85, 0.85, 0.85, 1.0 };

            string karmaSign = currentKarma > 0 ? "+" : "";
            string karmaDisplay = $"Karma: {karmaSign}{currentKarma}";

            SingleComposer = capi.Gui.CreateCompo("karmaHud", dialogBounds)
                .AddDialogBG(bgBounds, false)
                .AddDynamicText(currentTier, tierFont, tierTextBounds, "tierText")
                .AddStatbar(barBounds, currentKarma >= 0 ? lightColor : darkColor, false, "karmaBar")
                .AddDynamicText(karmaDisplay, karmaFont, karmaTextBounds, "karmaText");

            if (hasEffects)
            {
                var effectsFont = CairoFont.WhiteSmallText();
                effectsFont.UnscaledFontsize = 9;
                effectsFont.Color = currentKarma < 0
                    ? new double[] { 0.75, 0.45, 0.85, 0.8 }
                    : new double[] { 0.85, 0.8, 0.5, 0.8 };

                var effectsBounds = ElementBounds.Fixed(10, 58, innerW, 14);
                SingleComposer.AddDynamicText(currentEffects, effectsFont, effectsBounds, "effectsText");
            }

            SingleComposer.Compose();

            var bar = SingleComposer.GetStatbar("karmaBar");
            if (bar != null)
            {
                bar.SetLineInterval(1f / 3f);
                bar.SetValues(currentKarma >= 0 ? (float)lightFill : (float)darkFill, 0f, 1f);
            }
        }

        public void UpdateKarma(int karma, string tier, string effects = "")
        {
            previousKarma = currentKarma;
            currentKarma = karma;
            currentTier = tier ?? "Neutral";
            currentEffects = effects ?? "";

            if (karma != previousKarma)
            {
                pulseExpiry = capi.ElapsedMilliseconds + PulseDurationMs;
            }

            ComposeHud();

            if (autoHide && currentKarma == 0)
            {
                TryClose();
            }
            else if (!IsOpened())
            {
                TryOpen();
            }
        }

        private void ApplyTierColor(CairoFont font)
        {
            switch (currentTier)
            {
                case "Void-Touched":
                    font.Color = new double[] { 0.6, 0.1, 0.8, 1.0 };
                    break;
                case "Corrupted":
                    font.Color = new double[] { 0.8, 0.15, 0.15, 1.0 };
                    break;
                case "Unsettled":
                    font.Color = new double[] { 0.85, 0.4, 0.2, 1.0 };
                    break;
                case "Blessed":
                    font.Color = new double[] { 0.9, 0.85, 0.3, 1.0 };
                    break;
                case "Radiant":
                    font.Color = new double[] { 1.0, 0.9, 0.4, 1.0 };
                    break;
                case "Ascended":
                    font.Color = new double[] { 1.0, 1.0, 0.85, 1.0 };
                    break;
                default:
                    font.Color = new double[] { 0.7, 0.7, 0.7, 1.0 };
                    break;
            }
        }

        public override bool ShouldReceiveMouseEvents() => true;
        public override bool ShouldReceiveKeyboardEvents() => false;
        public override bool ShouldReceiveRenderEvents() => true;
        public override bool Focusable => false;

        private double GetCurrentHudHeight()
        {
            return !string.IsNullOrEmpty(currentEffects) ? 78 : 58;
        }

        public override void OnMouseDown(MouseEvent args)
        {
            if (autoHide && currentKarma == 0) return;

            double mouseX = args.X / RuntimeEnv.GUIScale;
            double mouseY = args.Y / RuntimeEnv.GUIScale;
            double hudHeight = GetCurrentHudHeight();

            if (mouseX >= hudX && mouseX <= hudX + HudWidth &&
                mouseY >= hudY && mouseY <= hudY + hudHeight)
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
                double hudHeight = GetCurrentHudHeight();
                hudX = Math.Clamp(hudX, 0, screenW - HudWidth);
                hudY = Math.Clamp(hudY, 0, screenH - hudHeight);

                ComposeHud();
                args.Handled = true;
            }
        }

        public override void OnRenderGUI(float deltaTime)
        {
            if (autoHide && currentKarma == 0) return;

            long now = capi.ElapsedMilliseconds;
            bool isPulsing = now < pulseExpiry;

            if (isPulsing && SingleComposer != null)
            {
                double remaining = (pulseExpiry - now) / (double)PulseDurationMs;
                float pulseAlpha = (float)(0.5 + 0.5 * Math.Sin(remaining * Math.PI * 3));

                var tierText = SingleComposer.GetDynamicText("tierText");
                if (tierText != null)
                {
                    var font = tierText.Font;
                    if (font?.Color != null && font.Color.Length >= 4)
                    {
                        font.Color[3] = 0.4 + 0.6 * pulseAlpha;
                    }
                    tierText.RecomposeText();
                }

                var karmaText = SingleComposer.GetDynamicText("karmaText");
                if (karmaText != null)
                {
                    var font = karmaText.Font;
                    if (font?.Color != null && font.Color.Length >= 4)
                    {
                        font.Color[3] = 0.4 + 0.6 * pulseAlpha;
                    }
                    karmaText.RecomposeText();
                }
            }

            base.OnRenderGUI(deltaTime);
        }
    }
}
