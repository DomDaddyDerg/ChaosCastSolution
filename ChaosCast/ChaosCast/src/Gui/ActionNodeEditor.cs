#if VSIMGUI
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using ImGuiNET;
using imnodesNET;
using VSImGui;
using VSImGui.API;
using Newtonsoft.Json;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using ChaosCast.Config;
using ChaosCast.Gui.NodeGraph;

namespace ChaosCast.Gui
{
    /// <summary>
    /// Visual action node editor — builds <c>ActionDefinitions.json</c> entries via a drag-and-drop
    /// ImNodes canvas. Soft dependency on vsimgui: gracefully skips when the mod is absent.
    ///
    /// Lifecycle:
    ///   1. <see cref="TryInitialize"/> — called from StartClientSide after vsimgui is detected.
    ///   2. vsimgui Draw event → <see cref="OnDraw"/> renders the editor window each frame.
    ///   3. <see cref="Shutdown"/> — unsubscribes and destroys the ImNodes context on Dispose.
    /// </summary>
    public class ActionNodeEditor
    {
        // ── Infrastructure ────────────────────────────────────────────────────────
        private readonly ICoreClientAPI capi;
        private readonly ILogger logger;
        private ImGuiModSystem? imguiModSystem;
        private bool isInitialized;
        private bool windowOpen = false;

        // ── Graph State ───────────────────────────────────────────────────────────
        private NodeGraph.NodeGraph graph = new();

        // ── Undo Stack ────────────────────────────────────────────────────────────
        private readonly List<string> undoStack = new();
        private readonly List<string> redoStack = new();
        private const int MaxUndoLevels = 50;

        // ── Action Definitions (for the import list) ──────────────────────────────
        private List<ActionDefinition> loadedDefinitions = new();
        private int selectedActionIndex = -1;
        private ActionDefinitionCollection loadedCollection = new();
        private string actionDefsPath = "";

        // ── UI State ──────────────────────────────────────────────────────────────
        private string statusMessage = "";
        private float statusTimer = 0f;
        private string? validationMessage = null;
        private bool showValidationPopup = false;
        private string jsonPreview = "";
        private bool jsonPreviewDirty = true;

        // ── Layout (adjustable via View menu, persisted to state file) ────────────
        private float paletteWidth = 220f;
        private float metaHeight   = 220f;

        // ── Palette (categorized effect types) ───────────────────────────────────
        private static readonly (string Category, string[] Types)[] Palette =
        {
            ("Core", new[] { "ModifyHealth", "ModifyTemporalStability", "ModifySaturation", "ModifySpeed", "DamagePlayer" }),
            ("Sound / Visual", new[] { "PlaySound", "SpawnParticles" }),
            ("Chat", new[] { "SendChatMessage", "BroadcastMessage" }),
            ("Entities", new[] { "SpawnEntity", "SpawnEntityRandom", "SpawnEntityMultipleTypes" }),
            ("Items", new[] { "SpawnItemEntity", "SpawnItemEntityRandom", "SpawnFallingBlock" }),
            ("Teleport", new[] { "TeleportPlayer" }),
            ("World", new[] { "SetWeather", "SetTime", "PlaceBlock", "RemoveBlock" }),
            ("Forge", new[] { "ModifyForgeTemperature", "ModifyHeldItemDurability", "BreakHeldItem", "DropHeldItem" }),
            ("Logic", new[] { "ConditionalEffect" }),
            ("Radius", new[] { "ModifyTemporalStabilityRadius" }),
            ("Stubs", new[] { "ExecuteRandomActions", "ExecuteActionSequence", "Delay" }),
        };

        // ── Node colors by category ───────────────────────────────────────────────
        private static uint ColorFromVec(float r, float g, float b, float a = 1f)
            => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));

        private static readonly uint ColHeader     = ColorFromVec(0.22f, 0.47f, 0.72f);
        private static readonly uint ColHeaderHov  = ColorFromVec(0.30f, 0.58f, 0.85f);
        private static readonly uint ColHeaderSel  = ColorFromVec(0.40f, 0.68f, 0.95f);
        private static readonly uint ColStart      = ColorFromVec(0.10f, 0.55f, 0.15f);
        private static readonly uint ColEnd        = ColorFromVec(0.55f, 0.10f, 0.10f);
        private static readonly uint ColStub       = ColorFromVec(0.35f, 0.35f, 0.35f);

        // ── Hot-reload callback ───────────────────────────────────────────────────
        private Action? onSaved;

        // ─────────────────────────────────────────────────────────────────────────

        public ActionNodeEditor(ICoreClientAPI capi, ILogger logger, Action? onSaved = null)
        {
            this.capi = capi;
            this.logger = logger;
            this.onSaved = onSaved;
        }

        public bool IsInitialized => isInitialized;

        /// <summary>
        /// Obtain the vsimgui mod system, create the ImNodes context, and subscribe to Draw.
        /// Returns false if vsimgui is unavailable.
        /// </summary>
        public bool TryInitialize()
        {
            try
            {
                imguiModSystem = capi.ModLoader.GetModSystem<ImGuiModSystem>();
                if (imguiModSystem == null)
                {
                    logger.Warning("[ChaosCast] ActionNodeEditor: vsimgui mod system not found");
                    return false;
                }

                imnodes.CreateContext();
                imnodes.StyleColorsDark();

                imguiModSystem.Draw += OnDraw;
                imguiModSystem.Closed += OnImGuiClosed;

                capi.Input.RegisterHotKey("actionnodeeditor", "Toggle Action Node Editor", GlKeys.F8);
                capi.Input.SetHotKeyHandler("actionnodeeditor", _ =>
                {
                    windowOpen = !windowOpen;
                    if (windowOpen) imguiModSystem.Show();
                    return true;
                });

                // Resolve ActionDefinitions.json path
                actionDefsPath = ResolveActionDefsPath();

                // Initialize graph with a blank action
                graph.Reset();

                // Try to restore saved state
                TryLoadEditorState();

                isInitialized = true;
                logger.Notification("[ChaosCast] Action Node Editor initialized — press F8 to open");
                return true;
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] ActionNodeEditor init failed: {0}", ex.Message);
                return false;
            }
        }

        public void Shutdown()
        {
            if (imguiModSystem != null)
            {
                try
                {
                    TrySaveEditorState();
                    imguiModSystem.Draw -= OnDraw;
                    imguiModSystem.Closed -= OnImGuiClosed;
                }
                catch { /* best effort */ }
            }

            try { imnodes.DestroyContext(); }
            catch { /* best effort */ }

            isInitialized = false;
        }

        private void OnImGuiClosed()
        {
            windowOpen = false;
            TrySaveEditorState();
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  MAIN DRAW
        // ─────────────────────────────────────────────────────────────────────────

        private CallbackGUIStatus OnDraw(float dt)
        {
            if (!windowOpen) return CallbackGUIStatus.Closed;

            // Tick status message timer
            if (statusTimer > 0f)
                statusTimer -= dt;

            try
            {
                ImGui.SetNextWindowSize(new Vector2(1200, 750), ImGuiCond.FirstUseEver);
                ImGui.SetNextWindowPos(new Vector2(50, 50), ImGuiCond.FirstUseEver);

                if (ImGui.Begin("Action Node Editor — ChaosCast", ref windowOpen,
                    ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.MenuBar))
                {
                    DrawMenuBar();

                    // ── Horizontal layout: [palette] [splitter] [canvas+metadata] ──
                    float splitterW = 6f;
                    float availH = ImGui.GetContentRegionAvail().Y;

                    // Palette
                    ImGui.BeginChild("##Palette", new Vector2(paletteWidth, availH), true);
                    DrawPalette();
                    ImGui.EndChild();

                    ImGui.SameLine();

                    // Drag splitter
                    ImGui.PushStyleColor(ImGuiCol.Button,        new Vector4(0.3f, 0.3f, 0.3f, 0.4f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.5f, 0.7f, 1.0f, 0.8f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonActive,  new Vector4(0.5f, 0.7f, 1.0f, 1.0f));
                    ImGui.Button("##Splitter", new Vector2(splitterW, availH));
                    ImGui.PopStyleColor(3);
                    if (ImGui.IsItemActive())
                    {
                        paletteWidth += ImGui.GetIO().MouseDelta.X;
                        paletteWidth  = Math.Clamp(paletteWidth, 120f, 500f);
                    }
                    if (ImGui.IsItemHovered())
                        ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEW);

                    ImGui.SameLine();

                    ImGui.BeginGroup();
                    {
                        // Metadata panel (top)
                        ImGui.BeginChild("##Metadata", new Vector2(0, metaHeight), true);
                        DrawMetadataPanel();
                        ImGui.EndChild();

                        // ── Vertical drag splitter (NS) between metadata and canvas ──
                        float splitterH = 6f;
                        ImGui.PushStyleColor(ImGuiCol.Button,        new Vector4(0.3f, 0.3f, 0.3f, 0.4f));
                        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.5f, 0.7f, 1.0f, 0.8f));
                        ImGui.PushStyleColor(ImGuiCol.ButtonActive,  new Vector4(0.5f, 0.7f, 1.0f, 1.0f));
                        ImGui.Button("##MetaSplitter", new Vector2(-1f, splitterH));
                        ImGui.PopStyleColor(3);
                        if (ImGui.IsItemActive())
                        {
                            metaHeight += ImGui.GetIO().MouseDelta.Y;
                            metaHeight  = Math.Clamp(metaHeight, 80f, availH - 120f);
                        }
                        if (ImGui.IsItemHovered())
                            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNS);

                        // Node canvas (fills remaining space)
                        float canvasH = ImGui.GetContentRegionAvail().Y - (statusTimer > 0 ? 26f : 0f);
                        ImGui.BeginChild("##Canvas", new Vector2(0, canvasH), false, ImGuiWindowFlags.NoScrollbar);
                        DrawNodeCanvas();
                        ImGui.EndChild();

                        // Status bar
                        if (statusTimer > 0f)
                        {
                            ImGui.TextColored(new Vector4(0.3f, 1f, 0.4f, 1f), statusMessage);
                        }
                    }
                    ImGui.EndGroup();
                }
                ImGui.End();

                // Validation popup
                if (showValidationPopup)
                {
                    ImGui.OpenPopup("Validation Errors");
                    showValidationPopup = false;
                }
                DrawValidationPopup();
            }
            catch (Exception ex)
            {
                logger.Error("[ChaosCast] ActionNodeEditor render error: {0}", ex.Message);
            }

            return windowOpen ? CallbackGUIStatus.GrabMouse : CallbackGUIStatus.Closed;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  MENU BAR
        // ─────────────────────────────────────────────────────────────────────────

        private void DrawMenuBar()
        {
            if (!ImGui.BeginMenuBar()) return;

            if (ImGui.BeginMenu("File"))
            {
                if (ImGui.MenuItem("New Action"))            NewAction();
                if (ImGui.MenuItem("Load from JSON..."))     LoadActionDefsFromFile();
                ImGui.Separator();
                if (ImGui.MenuItem("Save to JSON"))          SaveCurrentAction();
                if (ImGui.MenuItem("Export to Clipboard"))   ExportToClipboard();
                ImGui.Separator();
                if (ImGui.MenuItem("Close"))                 windowOpen = false;
                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu("Edit"))
            {
                if (ImGui.MenuItem("Undo", "Ctrl+Z", false, undoStack.Count > 0)) Undo();
                if (ImGui.MenuItem("Redo", "Ctrl+Y", false, redoStack.Count > 0)) Redo();
                ImGui.Separator();
                if (ImGui.MenuItem("Validate Graph")) ValidateAndShow();
                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu("View"))
            {
                ImGui.Text("Palette Width");
                ImGui.SetNextItemWidth(160f);
                ImGui.SliderFloat("##PaletteW", ref paletteWidth, 140f, 400f, "%.0f px");

                ImGui.Text("Metadata Panel Height");
                ImGui.SetNextItemWidth(160f);
                ImGui.SliderFloat("##MetaH", ref metaHeight, 140f, 400f, "%.0f px");

                ImGui.Separator();
                bool snap = graph.GridSnap;
                if (ImGui.Checkbox("Grid Snap", ref snap))
                    graph.GridSnap = snap;

                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu("Import"))
            {
                if (loadedDefinitions.Count == 0)
                {
                    ImGui.TextDisabled("(load JSON file first)");
                }
                else
                {
                    for (int i = 0; i < loadedDefinitions.Count; i++)
                    {
                        var def = loadedDefinitions[i];
                        if (ImGui.MenuItem($"{def.ActionId} — {def.DisplayName}"))
                        {
                            PushUndo();
                            graph.LoadFromDefinition(def);
                            jsonPreviewDirty = true;
                            SetStatus($"Loaded: {def.ActionId}");
                        }
                    }
                }
                ImGui.EndMenu();
            }

            // Undo/Redo keyboard shortcuts (handled each frame)
            if (ImGui.IsKeyDown(ImGuiKey.LeftCtrl) || ImGui.IsKeyDown(ImGuiKey.RightCtrl))
            {
                if (ImGui.IsKeyPressed(ImGuiKey.Z) && undoStack.Count > 0) Undo();
                if (ImGui.IsKeyPressed(ImGuiKey.Y) && redoStack.Count > 0) Redo();
            }

            ImGui.EndMenuBar();
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  PALETTE (left sidebar)
        // ─────────────────────────────────────────────────────────────────────────

        private void DrawPalette()
        {
            ImGui.Text("Effect Palette");
            ImGui.Separator();
            ImGui.TextDisabled("Click to add node");
            ImGui.Spacing();

            foreach (var (cat, types) in Palette)
            {
                if (!ImGui.TreeNodeEx(cat, ImGuiTreeNodeFlags.DefaultOpen)) continue;

                foreach (var type in types)
                {
                    bool isStub = type is "ExecuteRandomActions" or "ExecuteActionSequence" or "Delay";
                    if (isStub)
                        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.5f, 0.5f, 0.5f, 1f));

                    if (ImGui.Selectable(type))
                    {
                        PushUndo();
                        SpawnEffectNode(type);
                    }

                    if (isStub)
                        ImGui.PopStyleColor();
                }

                ImGui.TreePop();
            }
        }

        private void SpawnEffectNode(string effectType)
        {
            var node = new EffectNode
            {
                NodeId      = graph.NextId(),
                InputPinId  = graph.NextId(),
                OutputPinId = graph.NextId(),
                EffectType  = effectType,
                Parameters  = EffectNodeRenderer.DefaultParameters(effectType),
                Position    = new Vector2(400, 300)
            };
            graph.EffectNodes.Add(node);
            jsonPreviewDirty = true;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  METADATA PANEL
        // ─────────────────────────────────────────────────────────────────────────

        private static readonly string[] CategoryItems = { "dark", "light", "neutral" };

        private void DrawMetadataPanel()
        {
            ImGui.Text("Action Metadata");
            ImGui.Separator();

            var s = graph.StartNode;

            // ── Row 1: ActionId | DisplayName ────────────────────────────────────
            if (ImGui.BeginTable("##MetaRow1", 4, ImGuiTableFlags.None))
            {
                ImGui.TableSetupColumn("lbl1", ImGuiTableColumnFlags.WidthFixed, 80f);
                ImGui.TableSetupColumn("val1", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("lbl2", ImGuiTableColumnFlags.WidthFixed, 100f);
                ImGui.TableSetupColumn("val2", ImGuiTableColumnFlags.WidthStretch);

                ImGui.TableNextRow();

                ImGui.TableSetColumnIndex(0); ImGui.AlignTextToFramePadding(); ImGui.Text("ActionId:");
                ImGui.TableSetColumnIndex(1);
                ImGui.SetNextItemWidth(-1f);
                var actionId = s.ActionId;
                if (ImGui.InputText("##ActionId", ref actionId, 128))
                { s.ActionId = actionId.ToLowerInvariant().Replace(" ", ""); jsonPreviewDirty = true; }

                ImGui.TableSetColumnIndex(2); ImGui.AlignTextToFramePadding(); ImGui.Text("DisplayName:");
                ImGui.TableSetColumnIndex(3);
                ImGui.SetNextItemWidth(-1f);
                var displayName = s.DisplayName;
                if (ImGui.InputText("##DisplayName", ref displayName, 128))
                { s.DisplayName = displayName; jsonPreviewDirty = true; }

                ImGui.EndTable();
            }

            // ── Row 2: Category | Karma | Cooldown | Cost ────────────────────────
            // Labels are WidthFixed (just wide enough), values WidthStretch so they share remaining space evenly.
            // step=0 on InputInt/InputFloat hides the +/- buttons, reclaiming ~40px per field.
            if (ImGui.BeginTable("##MetaRow2", 8, ImGuiTableFlags.None))
            {
                ImGui.TableSetupColumn("lbl1", ImGuiTableColumnFlags.WidthFixed,   72f);  // "Category:"
                ImGui.TableSetupColumn("val1", ImGuiTableColumnFlags.WidthFixed,  110f);  // combo fixed so dropdown isn't tiny
                ImGui.TableSetupColumn("lbl2", ImGuiTableColumnFlags.WidthFixed,   52f);  // "Karma:"
                ImGui.TableSetupColumn("val2", ImGuiTableColumnFlags.WidthStretch, 1f);
                ImGui.TableSetupColumn("lbl3", ImGuiTableColumnFlags.WidthFixed,   95f);  // "Cooldown(s):"
                ImGui.TableSetupColumn("val3", ImGuiTableColumnFlags.WidthStretch, 1f);
                ImGui.TableSetupColumn("lbl4", ImGuiTableColumnFlags.WidthFixed,   42f);  // "Cost:"
                ImGui.TableSetupColumn("val4", ImGuiTableColumnFlags.WidthStretch, 1f);

                ImGui.TableNextRow();

                ImGui.TableSetColumnIndex(0); ImGui.AlignTextToFramePadding(); ImGui.Text("Category:");
                ImGui.TableSetColumnIndex(1);
                int catIdx = Array.IndexOf(CategoryItems, s.Category);
                if (catIdx < 0) catIdx = 2;
                ImGui.SetNextItemWidth(-1f);
                if (ImGui.Combo("##Category", ref catIdx, CategoryItems, CategoryItems.Length))
                { s.Category = CategoryItems[catIdx]; jsonPreviewDirty = true; }

                ImGui.TableSetColumnIndex(2); ImGui.AlignTextToFramePadding(); ImGui.Text("Karma:");
                ImGui.TableSetColumnIndex(3);
                ImGui.SetNextItemWidth(-1f);
                int karma = s.Karma;
                if (ImGui.InputInt("##Karma", ref karma, 0))  // step=0 hides +/- buttons
                { s.Karma = karma; jsonPreviewDirty = true; }

                ImGui.TableSetColumnIndex(4); ImGui.AlignTextToFramePadding(); ImGui.Text("Cooldown(s):");
                ImGui.TableSetColumnIndex(5);
                ImGui.SetNextItemWidth(-1f);
                float cooldown = s.Cooldown;
                if (ImGui.InputFloat("##Cooldown", ref cooldown, 0f, 0f, "%.1f"))  // step=0 hides +/- buttons
                { s.Cooldown = Math.Max(0f, cooldown); jsonPreviewDirty = true; }

                ImGui.TableSetColumnIndex(6); ImGui.AlignTextToFramePadding(); ImGui.Text("Cost:");
                ImGui.TableSetColumnIndex(7);
                ImGui.SetNextItemWidth(-1f);
                int cost = s.Cost;
                if (ImGui.InputInt("##Cost", ref cost, 0))  // step=0 hides +/- buttons
                { s.Cost = Math.Max(0, cost); jsonPreviewDirty = true; }

                ImGui.EndTable();
            }

            // ── Row 3: RequiredMod | Enabled | Validate | Export | Save | New ──
            // Buttons use WidthStretch so they share remaining space — no fixed px that clips at smaller widths.
            if (ImGui.BeginTable("##MetaRow3", 7, ImGuiTableFlags.None))
            {
                ImGui.TableSetupColumn("lbl1",    ImGuiTableColumnFlags.WidthFixed,    98f);  // "RequiredMod:"
                ImGui.TableSetupColumn("val1",    ImGuiTableColumnFlags.WidthStretch,   3f);  // input stretches most
                ImGui.TableSetupColumn("enabled", ImGuiTableColumnFlags.WidthFixed,    85f);  // checkbox + label
                ImGui.TableSetupColumn("btn1",    ImGuiTableColumnFlags.WidthStretch,  1f);   // Validate
                ImGui.TableSetupColumn("btn2",    ImGuiTableColumnFlags.WidthStretch,  1.6f); // Export Clipboard
                ImGui.TableSetupColumn("btn3",    ImGuiTableColumnFlags.WidthStretch,  1.4f); // Save to JSON
                ImGui.TableSetupColumn("btn4",    ImGuiTableColumnFlags.WidthStretch,  0.7f); // New

                ImGui.TableNextRow();

                ImGui.TableSetColumnIndex(0); ImGui.AlignTextToFramePadding(); ImGui.Text("RequiredMod:");
                ImGui.TableSetColumnIndex(1);
                ImGui.SetNextItemWidth(-1f);
                var requiredMod = s.RequiredMod;
                if (ImGui.InputText("##RequiredMod", ref requiredMod, 128))
                { s.RequiredMod = requiredMod; jsonPreviewDirty = true; }

                ImGui.TableSetColumnIndex(2);
                bool enabled = s.Enabled;
                if (ImGui.Checkbox("Enabled##meta", ref enabled))
                { s.Enabled = enabled; jsonPreviewDirty = true; }

                ImGui.TableSetColumnIndex(3);
                if (ImGui.Button("Validate", new Vector2(-1, 0)))      ValidateAndShow();
                ImGui.TableSetColumnIndex(4);
                if (ImGui.Button("Export Clipboard", new Vector2(-1, 0))) ExportToClipboard();
                ImGui.TableSetColumnIndex(5);
                if (ImGui.Button("Save to JSON", new Vector2(-1, 0)))  SaveCurrentAction();
                ImGui.TableSetColumnIndex(6);
                if (ImGui.Button("New", new Vector2(-1, 0)))           NewAction();

                ImGui.EndTable();
            }

            // JSON preview (collapsed, read-only)
            if (ImGui.CollapsingHeader("JSON Preview"))
            {
                if (jsonPreviewDirty) RebuildJsonPreview();
                ImGui.SetNextItemWidth(-1f);
                ImGui.InputTextMultiline("##JsonPreview",
                    ref jsonPreview, (uint)(jsonPreview.Length + 1),
                    new Vector2(-1, 80),
                    ImGuiInputTextFlags.ReadOnly);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  NODE CANVAS
        // ─────────────────────────────────────────────────────────────────────────

        private void DrawNodeCanvas()
        {
            imnodes.BeginNodeEditor();

            // ── Draw StartNode ──────────────────────────────────────────────────
            {
                var sn = graph.StartNode;
                imnodes.PushColorStyle(ImNodesCol.TitleBar, ColStart);
                imnodes.PushColorStyle(ImNodesCol.TitleBarHovered, ColStart);
                imnodes.PushColorStyle(ImNodesCol.TitleBarSelected, ColStart);
                imnodes.BeginNode(sn.NodeId);
                imnodes.BeginNodeTitleBar();
                ImGui.Text($"START — {(string.IsNullOrEmpty(sn.ActionId) ? "(unnamed)" : sn.ActionId)}");
                imnodes.EndNodeTitleBar();
                ImGui.Dummy(new Vector2(180, 4));
                imnodes.BeginOutputAttribute(sn.OutputPinId);
                ImGui.Text(">>");
                imnodes.EndOutputAttribute();
                imnodes.EndNode();
                imnodes.PopColorStyle();
                imnodes.PopColorStyle();
                imnodes.PopColorStyle();
                imnodes.SetNodeGridSpacePos(sn.NodeId, sn.Position);
            }

            // ── Draw EndNode ────────────────────────────────────────────────────
            {
                var en = graph.EndNode;
                imnodes.PushColorStyle(ImNodesCol.TitleBar, ColEnd);
                imnodes.PushColorStyle(ImNodesCol.TitleBarHovered, ColEnd);
                imnodes.PushColorStyle(ImNodesCol.TitleBarSelected, ColEnd);
                imnodes.BeginNode(en.NodeId);
                imnodes.BeginNodeTitleBar();
                ImGui.Text("END");
                imnodes.EndNodeTitleBar();
                ImGui.Dummy(new Vector2(80, 4));
                imnodes.BeginInputAttribute(en.InputPinId);
                ImGui.Text("<<");
                imnodes.EndInputAttribute();
                imnodes.EndNode();
                imnodes.PopColorStyle();
                imnodes.PopColorStyle();
                imnodes.PopColorStyle();
                imnodes.SetNodeGridSpacePos(en.NodeId, en.Position);
            }

            // ── Draw Effect Nodes ───────────────────────────────────────────────
            var orderedEffects = graph.GetOrderedEffects();
            int executionOrder = 1;

            foreach (var node in graph.EffectNodes)
            {
                bool isStub = node.EffectType is "ExecuteRandomActions" or "ExecuteActionSequence" or "Delay";
                uint headerCol = isStub ? ColStub : ColHeader;
                uint headerHov = isStub ? ColStub : ColHeaderHov;
                uint headerSel = isStub ? ColStub : ColHeaderSel;

                imnodes.PushColorStyle(ImNodesCol.TitleBar, headerCol);
                imnodes.PushColorStyle(ImNodesCol.TitleBarHovered, headerHov);
                imnodes.PushColorStyle(ImNodesCol.TitleBarSelected, headerSel);

                imnodes.BeginNode(node.NodeId);
                imnodes.BeginNodeTitleBar();
                int order = orderedEffects?.IndexOf(node) ?? -1;
                string orderTag = order >= 0 ? $" [{order + 1}]" : "";
                ImGui.Text($"{node.EffectType}{orderTag}");
                imnodes.EndNodeTitleBar();

                // Input pin
                imnodes.BeginInputAttribute(node.InputPinId);
                ImGui.Text("In");
                imnodes.EndInputAttribute();

                // Parameters
                ImGui.Spacing();
                EffectNodeRenderer.RenderNode(node);
                ImGui.Spacing();

                // Output pin
                imnodes.BeginOutputAttribute(node.OutputPinId);
                ImGui.Text("Out");
                imnodes.EndOutputAttribute();

                imnodes.EndNode();
                imnodes.PopColorStyle();
                imnodes.PopColorStyle();
                imnodes.PopColorStyle();

                imnodes.SetNodeGridSpacePos(node.NodeId, node.Position);
            }

            // ── Draw Links ──────────────────────────────────────────────────────
            foreach (var link in graph.Links)
            {
                imnodes.Link(link.LinkId, link.StartPinId, link.EndPinId);
            }

            imnodes.EndNodeEditor();

            // ── Sync node positions back to data model ──────────────────────────
            graph.StartNode.Position = imnodes.GetNodeGridSpacePos(graph.StartNode.NodeId);
            graph.EndNode.Position   = imnodes.GetNodeGridSpacePos(graph.EndNode.NodeId);
            foreach (var node in graph.EffectNodes)
                node.Position = imnodes.GetNodeGridSpacePos(node.NodeId);

            // ── Handle new link ─────────────────────────────────────────────────
            int startPin = 0, endPin = 0;
            if (imnodes.IsLinkCreated(ref startPin, ref endPin))
            {
                // Validate: prevent cycles by checking the graph would still be acyclic
                bool wouldCycle = WouldCreateCycle(startPin, endPin);
                if (!wouldCycle)
                {
                    // Remove any existing link that already ends at endPin
                    graph.Links.RemoveAll(l => l.EndPinId == endPin);
                    PushUndo();
                    graph.Links.Add(new NodeLink
                    {
                        LinkId     = graph.NextId(),
                        StartPinId = startPin,
                        EndPinId   = endPin
                    });
                    jsonPreviewDirty = true;
                }
                else
                {
                    SetStatus("Cannot create link: would create a cycle.");
                }
            }

            // ── Handle link deletion ────────────────────────────────────────────
            int destroyedLinkId = 0;
            if (imnodes.IsLinkDestroyed(ref destroyedLinkId))
            {
                PushUndo();
                graph.Links.RemoveAll(l => l.LinkId == destroyedLinkId);
                jsonPreviewDirty = true;
            }

            // ── Handle node deletion (Delete key) ───────────────────────────────
            if (ImGui.IsKeyPressed(ImGuiKey.Delete))
            {
                int numSel = imnodes.NumSelectedNodes();
                if (numSel > 0)
                {
                    var selIds = new int[numSel];
                    imnodes.GetSelectedNodes(ref selIds[0]);
                    PushUndo();
                    foreach (int id in selIds)
                    {
                        // Don't delete start or end nodes
                        if (id == graph.StartNode.NodeId || id == graph.EndNode.NodeId) continue;
                        var nodeToRemove = graph.EffectNodes.FirstOrDefault(n => n.NodeId == id);
                        if (nodeToRemove != null)
                        {
                            graph.EffectNodes.Remove(nodeToRemove);
                            graph.Links.RemoveAll(l =>
                                l.StartPinId == nodeToRemove.OutputPinId ||
                                l.EndPinId   == nodeToRemove.InputPinId);
                        }
                    }
                    jsonPreviewDirty = true;
                }

                int numSelLinks = imnodes.NumSelectedLinks();
                if (numSelLinks > 0)
                {
                    var selLinks = new int[numSelLinks];
                    imnodes.GetSelectedLinks(ref selLinks[0]);
                    PushUndo();
                    foreach (int id in selLinks)
                        graph.Links.RemoveAll(l => l.LinkId == id);
                    jsonPreviewDirty = true;
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  VALIDATION POPUP
        // ─────────────────────────────────────────────────────────────────────────

        private void DrawValidationPopup()
        {
            if (!ImGui.BeginPopupModal("Validation Errors", ref showValidationPopup,
                ImGuiWindowFlags.AlwaysAutoResize)) return;

            ImGui.Text(validationMessage ?? "");
            ImGui.Spacing();
            if (ImGui.Button("OK", new Vector2(120, 0)))
                ImGui.CloseCurrentPopup();

            ImGui.EndPopup();
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  ACTIONS
        // ─────────────────────────────────────────────────────────────────────────

        private void NewAction()
        {
            PushUndo();
            graph.Reset();
            jsonPreviewDirty = true;
            SetStatus("New action created.");
        }

        private void ValidateAndShow()
        {
            var errors = graph.Validate();
            if (errors.Count == 0)
            {
                SetStatus("Graph is valid ✓");
            }
            else
            {
                validationMessage = "Graph has errors:\n\n" + string.Join("\n• ", errors.Prepend(""));
                showValidationPopup = true;
            }
        }

        private void ExportToClipboard()
        {
            var errors = graph.Validate();
            if (errors.Count > 0)
            {
                validationMessage = "Fix validation errors before exporting:\n\n" + string.Join("\n• ", errors.Prepend(""));
                showValidationPopup = true;
                return;
            }

            var def = graph.ToActionDefinition();
            if (def == null)
            {
                SetStatus("Export failed: graph traversal error.");
                return;
            }

            string json = JsonConvert.SerializeObject(def, Formatting.Indented);
            ImGui.SetClipboardText(json);
            SetStatus("Copied to clipboard!");
        }

        private void SaveCurrentAction()
        {
            var errors = graph.Validate();
            if (errors.Count > 0)
            {
                validationMessage = "Fix validation errors before saving:\n\n" + string.Join("\n• ", errors.Prepend(""));
                showValidationPopup = true;
                return;
            }

            var def = graph.ToActionDefinition();
            if (def == null)
            {
                SetStatus("Save failed: graph traversal error.");
                return;
            }

            try
            {
                ActionDefinitionCollection collection;
                if (File.Exists(actionDefsPath))
                {
                    string existing = File.ReadAllText(actionDefsPath);
                    collection = JsonConvert.DeserializeObject<ActionDefinitionCollection>(existing) ?? new();
                    collection.Actions ??= new();
                }
                else
                {
                    collection = new();
                }

                collection.Actions[def.ActionId] = def;

                Directory.CreateDirectory(Path.GetDirectoryName(actionDefsPath)!);
                File.WriteAllText(actionDefsPath, JsonConvert.SerializeObject(collection, Formatting.Indented));
                loadedCollection = collection;
                loadedDefinitions = collection.Actions.Values.ToList();
                SetStatus($"Saved '{def.ActionId}' to ActionDefinitions.json");

                // Notify server to hot-reload ActionDefinitions.json
                onSaved?.Invoke();
            }
            catch (Exception ex)
            {
                SetStatus($"Save error: {ex.Message}");
                logger.Error("[ChaosCast] NodeEditor save error: {0}", ex.Message);
            }
        }

        private void LoadActionDefsFromFile()
        {
            try
            {
                if (!File.Exists(actionDefsPath))
                {
                    SetStatus($"File not found: {actionDefsPath}");
                    return;
                }

                string json = File.ReadAllText(actionDefsPath);
                loadedCollection = JsonConvert.DeserializeObject<ActionDefinitionCollection>(json) ?? new();
                loadedCollection.Actions ??= new();
                loadedDefinitions = loadedCollection.Actions.Values.ToList();
                SetStatus($"Loaded {loadedDefinitions.Count} actions — use Import menu to select one.");
            }
            catch (Exception ex)
            {
                SetStatus($"Load error: {ex.Message}");
                logger.Error("[ChaosCast] NodeEditor load error: {0}", ex.Message);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  UNDO / REDO
        // ─────────────────────────────────────────────────────────────────────────

        private void PushUndo()
        {
            string snapshot = JsonConvert.SerializeObject(graph);
            undoStack.Add(snapshot);
            if (undoStack.Count > MaxUndoLevels)
                undoStack.RemoveAt(0);
            redoStack.Clear();
        }

        private void Undo()
        {
            if (undoStack.Count == 0) return;
            string current = JsonConvert.SerializeObject(graph);
            redoStack.Add(current);
            string prev = undoStack[^1];
            undoStack.RemoveAt(undoStack.Count - 1);
            graph = JsonConvert.DeserializeObject<NodeGraph.NodeGraph>(prev) ?? new();
            jsonPreviewDirty = true;
        }

        private void Redo()
        {
            if (redoStack.Count == 0) return;
            string current = JsonConvert.SerializeObject(graph);
            undoStack.Add(current);
            string next = redoStack[^1];
            redoStack.RemoveAt(redoStack.Count - 1);
            graph = JsonConvert.DeserializeObject<NodeGraph.NodeGraph>(next) ?? new();
            jsonPreviewDirty = true;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  PERSISTENCE
        // ─────────────────────────────────────────────────────────────────────────

        private string ResolveEditorStatePath()
        {
            return Path.Combine(
                capi.GetOrCreateDataPath(Path.Combine("ModConfig", "ChaosCast")),
                "NodeEditorState.json");
        }

        private string ResolveActionDefsPath()
        {
            return Path.Combine(
                capi.GetOrCreateDataPath(Path.Combine("ModConfig", "ChaosCast")),
                "ActionDefinitions.json");
        }

        private void TrySaveEditorState()
        {
            try
            {
                string path = ResolveEditorStatePath();
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var state = new EditorStateFile
                {
                    Graph        = graph,
                    PaletteWidth = paletteWidth,
                    MetaHeight   = metaHeight
                };
                File.WriteAllText(path, JsonConvert.SerializeObject(state, Formatting.Indented));
            }
            catch (Exception ex)
            {
                logger.Warning("[ChaosCast] NodeEditor: could not save state: {0}", ex.Message);
            }
        }

        private void TryLoadEditorState()
        {
            try
            {
                string path = ResolveEditorStatePath();
                if (!File.Exists(path)) return;
                string json = File.ReadAllText(path);

                // Try new wrapper format first
                var state = JsonConvert.DeserializeObject<EditorStateFile>(json);
                if (state?.Graph != null)
                {
                    graph        = state.Graph;
                    paletteWidth = state.PaletteWidth > 0 ? state.PaletteWidth : 220f;
                    metaHeight   = state.MetaHeight   > 0 ? state.MetaHeight   : 220f;
                    jsonPreviewDirty = true;
                    return;
                }

                // Fallback: old format was a bare NodeGraph
                var loaded = JsonConvert.DeserializeObject<NodeGraph.NodeGraph>(json);
                if (loaded != null)
                {
                    graph = loaded;
                    jsonPreviewDirty = true;
                }
            }
            catch (Exception ex)
            {
                logger.Warning("[ChaosCast] NodeEditor: could not restore state: {0}", ex.Message);
            }
        }

        /// <summary>Wrapper so layout prefs are persisted alongside the graph.</summary>
        private class EditorStateFile
        {
            public NodeGraph.NodeGraph? Graph        { get; set; }
            public float               PaletteWidth  { get; set; } = 220f;
            public float               MetaHeight    { get; set; } = 220f;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  HELPERS
        // ─────────────────────────────────────────────────────────────────────────

        private bool WouldCreateCycle(int startPin, int endPin)
        {
            // Build a temporary adjacency map (output pin → input pin)
            // and check if adding this edge creates a cycle.
            var pinToNode = new Dictionary<int, int>(); // pinId → nodeId
            foreach (var n in graph.EffectNodes)
            {
                pinToNode[n.InputPinId]  = n.NodeId;
                pinToNode[n.OutputPinId] = n.NodeId;
            }
            pinToNode[graph.StartNode.OutputPinId] = graph.StartNode.NodeId;
            pinToNode[graph.EndNode.InputPinId]    = graph.EndNode.NodeId;

            // If start and end pin belong to same node → cycle
            if (pinToNode.TryGetValue(startPin, out var srcNode) &&
                pinToNode.TryGetValue(endPin,   out var dstNode) &&
                srcNode == dstNode)
                return true;

            return false; // simplified check — full traversal via GetOrderedEffects post-add
        }

        private void RebuildJsonPreview()
        {
            try
            {
                var def = graph.ToActionDefinition();
                jsonPreview = def != null
                    ? JsonConvert.SerializeObject(def, Formatting.Indented)
                    : "(invalid graph — check validation)";
            }
            catch
            {
                jsonPreview = "(serialization error)";
            }
            jsonPreviewDirty = false;
        }

        private void SetStatus(string msg, float duration = 3f)
        {
            statusMessage = msg;
            statusTimer   = duration;
        }
    }
}
#endif

