using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using ChaosCast.Config;
using Vintagestory.API.Config;

namespace ChaosCast.Helpers
{
    /// <summary>
    /// Loads, caches, and manages action definitions from ActionDefinitions.json.
    /// Supports hot-reload for runtime action updates without server restart.
    /// </summary>
    public class ActionRegistry
    {
        private ICoreServerAPI sapi;
        private string definitionsPath;
        private Dictionary<string, ActionDefinition> actions;
        private DateTime lastLoadTime;

        /// <summary>
        /// Total number of loaded actions.
        /// </summary>
        public int Count => actions.Count;

        /// <summary>
        /// Initializes the action registry and loads action definitions from JSON.
        /// </summary>
        /// <param name="api">Server API reference</param>
        /// <param name="jsonPath">Path to ActionDefinitions.json (default: "ActionDefinitions.json")</param>
        public void Initialize(ICoreServerAPI api, string jsonPath = "ActionDefinitions.json")
        {
            sapi = api;
            // Same subfolder as ChaosCastConfig.json
            definitionsPath = Path.Combine(api.GetOrCreateDataPath(Path.Combine("ModConfig", "ChaosCast")), jsonPath);
            actions = new Dictionary<string, ActionDefinition>(StringComparer.OrdinalIgnoreCase);

            LoadDefinitions();
        }

        /// <summary>
        /// Loads or reloads action definitions from JSON file.
        /// </summary>
        public void LoadDefinitions()
        {
            try
            {
                if (!File.Exists(definitionsPath))
                {
                    sapi.Logger.Warning("[ChaosCast] ActionDefinitions.json not found at: {0}", definitionsPath);
                    sapi.Logger.Notification("[ChaosCast] Seeding ActionDefinitions.json from bundled defaults...");
                    CreateEmptyTemplate();

                    // After seeding, try to load the newly created file
                    if (File.Exists(definitionsPath))
                    {
                        LoadDefinitionsFromFile();
                    }
                    return;
                }

                LoadDefinitionsFromFile();

                // If loaded file has 0 actions, try to seed from bundled defaults
                if (actions.Count == 0)
                {
                    sapi.Logger.Warning("[ChaosCast] ActionDefinitions.json exists but contains 0 actions — attempting to seed from bundled defaults");
                    try { File.Delete(definitionsPath); } catch { }
                    CreateEmptyTemplate();

                    if (File.Exists(definitionsPath))
                    {
                        LoadDefinitionsFromFile();
                    }
                }
            }
            catch (JsonException ex)
            {
                sapi.Logger.Error("[ChaosCast] Failed to parse ActionDefinitions.json: {0}", ex.Message);
                sapi.Logger.Error(ex.StackTrace);
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Failed to load ActionDefinitions.json: {0}", ex.Message);
                sapi.Logger.Error(ex.StackTrace);
            }
        }

        /// <summary>
        /// Internal helper that reads and parses the definitions file.
        /// </summary>
        private void LoadDefinitionsFromFile()
        {
            var json = File.ReadAllText(definitionsPath);
            var collection = JsonConvert.DeserializeObject<ActionDefinitionCollection>(json);

            if (collection == null || collection.Actions == null)
            {
                sapi.Logger.Warning("[ChaosCast] ActionDefinitions.json is empty or invalid");
                actions.Clear();
                return;
            }

            actions = new Dictionary<string, ActionDefinition>(collection.Actions, StringComparer.OrdinalIgnoreCase);
            lastLoadTime = DateTime.UtcNow;

            sapi.Logger.Notification("[ChaosCast] ActionRegistry loaded {0} action definitions from JSON", actions.Count);

            // Validate definitions
            ValidateDefinitions();
        }

        /// <summary>
        /// Validates all loaded action definitions and logs warnings for issues.
        /// </summary>
        private void ValidateDefinitions()
        {
            foreach (var kvp in actions)
            {
                var action = kvp.Value;

                // Check for required fields
                if (string.IsNullOrEmpty(action.ActionId))
                {
                    sapi.Logger.Warning("[ChaosCast] Action definition missing ActionId");
                    continue;
                }

                if (action.Effects == null || action.Effects.Count == 0)
                {
                    sapi.Logger.Warning("[ChaosCast] Action '{0}' has no effects defined", action.ActionId);
                }

                // Validate category
                if (!string.IsNullOrEmpty(action.Category))
                {
                    var category = action.Category.ToLower();
                    if (category != "dark" && category != "light" && category != "neutral")
                    {
                        sapi.Logger.Warning("[ChaosCast] Action '{0}' has invalid category '{1}' (expected: dark|light|neutral)", action.ActionId, action.Category);
                    }
                }

                // Validate required mod (if set)
                if (!string.IsNullOrEmpty(action.RequiredMod))
                {
                    if (!sapi.ModLoader.IsModEnabled(action.RequiredMod))
                    {
                        sapi.Logger.Debug("[ChaosCast] Action '{0}' requires mod '{1}' which is not loaded", action.ActionId, action.RequiredMod);
                    }
                }
            }
        }

        /// <summary>
        /// Seeds ActionDefinitions.json from the bundled default in the mod's directory,
        /// or creates an empty template if no bundled file is found.
        /// </summary>
        private void CreateEmptyTemplate()
        {
            try
            {
                var directory = Path.GetDirectoryName(definitionsPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Try to seed from the bundled defaults file shipped with the mod
                string bundledPath = Path.Combine(
                    Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "ActionDefinitions.defaults.json");

                if (File.Exists(bundledPath))
                {
                    File.Copy(bundledPath, definitionsPath, false);
                    sapi.Logger.Notification("[ChaosCast] Seeded ActionDefinitions.json from bundled defaults at: {0}", definitionsPath);
                    return;
                }

                // Fallback: create empty template if no bundled file found
                var template = new ActionDefinitionCollection
                {
                    Actions = new Dictionary<string, ActionDefinition>()
                };

                var json = JsonConvert.SerializeObject(template, Formatting.Indented);
                File.WriteAllText(definitionsPath, json);

                sapi.Logger.Notification("[ChaosCast] Created empty ActionDefinitions.json template at: {0} (no bundled defaults found)", definitionsPath);
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Failed to create ActionDefinitions.json template: {0}", ex.Message);
            }
        }

        /// <summary>
        /// Retrieves an action definition by action ID.
        /// </summary>
        /// <param name="actionId">Action identifier (case-insensitive)</param>
        /// <param name="action">Output action definition if found</param>
        /// <returns>True if action found, false otherwise</returns>
        public bool TryGetAction(string actionId, out ActionDefinition action)
        {
            if (actions.TryGetValue(actionId, out action))
            {
                // Check if action is enabled
                if (!action.Enabled)
                {
                    action = null;
                    return false;
                }

                // Check if required mod is loaded (if specified)
                if (!string.IsNullOrEmpty(action.RequiredMod))
                {
                    if (!sapi.ModLoader.IsModEnabled(action.RequiredMod))
                    {
                        action = null;
                        return false;
                    }
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets all enabled action IDs.
        /// </summary>
        public List<string> GetAllActionIds()
        {
            var ids = new List<string>();
            foreach (var kvp in actions)
            {
                if (kvp.Value.Enabled)
                {
                    // Check mod requirement
                    if (!string.IsNullOrEmpty(kvp.Value.RequiredMod))
                    {
                        if (!sapi.ModLoader.IsModEnabled(kvp.Value.RequiredMod))
                        {
                            continue;
                        }
                    }

                    ids.Add(kvp.Key);
                }
            }
            return ids;
        }

        /// <summary>
        /// Gets detailed information about a specific action.
        /// </summary>
        public string GetActionInfo(string actionId)
        {
            if (TryGetAction(actionId, out var action))
            {
                return $"Action: {action.ActionId}\n" +
                       $"  Display Name: {action.DisplayName}\n" +
                       $"  Category: {action.Category}\n" +
                       $"  Karma: {action.Karma}\n" +
                       $"  Cooldown: {action.Cooldown}s\n" +
                       $"  Cost: {action.Cost}\n" +
                       $"  Effects: {action.Effects.Count}\n" +
                       $"  Required Mod: {(string.IsNullOrEmpty(action.RequiredMod) ? "None" : action.RequiredMod)}\n" +
                       $"  Enabled: {action.Enabled}";
            }

            return $"Action '{actionId}' not found";
        }

        /// <summary>
        /// Returns the time when definitions were last loaded.
        /// </summary>
        public DateTime GetLastLoadTime()
        {
            return lastLoadTime;
        }
    }
}
