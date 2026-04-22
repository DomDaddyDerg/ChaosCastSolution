using System.Globalization;
using Vintagestory.API.Client;

namespace ChaosCast.Gui
{
    /// <summary>
    /// Shared manager for all HUD element positions.
    /// Persists positions via the game's native client settings (clientsettings.json) —
    /// the same mechanism Vintage Story uses for its own dialog/HUD positions.
    /// </summary>
    public static class HudPositionManager
    {
        private const string SettingsPrefix = "twitchvs_hud_";

        private static ICoreClientAPI clientApi;

        public static void Initialize(ICoreClientAPI capi)
        {
            clientApi = capi;
        }

        public static bool TryGetPosition(string hudKey, out double x, out double y)
        {
            x = 0;
            y = 0;

            if (clientApi == null) return false;

            string xKey = SettingsPrefix + hudKey + "_x";
            string yKey = SettingsPrefix + hudKey + "_y";

            string xVal = clientApi.Settings.String.Get(xKey);
            string yVal = clientApi.Settings.String.Get(yKey);

            if (string.IsNullOrEmpty(xVal) || string.IsNullOrEmpty(yVal)) return false;

            if (double.TryParse(xVal, NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                double.TryParse(yVal, NumberStyles.Float, CultureInfo.InvariantCulture, out y))
            {
                return true;
            }

            return false;
        }

        public static void SetPosition(string hudKey, double x, double y)
        {
            if (clientApi == null) return;

            string xKey = SettingsPrefix + hudKey + "_x";
            string yKey = SettingsPrefix + hudKey + "_y";

            clientApi.Settings.String[xKey] = x.ToString("R", CultureInfo.InvariantCulture);
            clientApi.Settings.String[yKey] = y.ToString("R", CultureInfo.InvariantCulture);
        }
    }
}
