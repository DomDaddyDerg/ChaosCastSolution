using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class ForgeHelper
    {
        public static string[] ValidateModdedPool(string[] pool, ICoreServerAPI sapi, string poolName)
        {
            if (pool == null || pool.Length == 0) return Array.Empty<string>();

            var validItems = new List<string>();
            foreach (string itemCode in pool)
            {
                var assetLoc = new AssetLocation(itemCode);
                var item = sapi.World.GetItem(assetLoc);
                var block = sapi.World.GetBlock(assetLoc);
                if (item != null || block != null)
                {
                    validItems.Add(itemCode);
                }
                else
                {
                    sapi.Logger.Warning("[ChaosCast] {0} pool: '{1}' not found — mod not installed, skipping", poolName, itemCode);
                }
            }
            return validItems.ToArray();
        }
    }
}
