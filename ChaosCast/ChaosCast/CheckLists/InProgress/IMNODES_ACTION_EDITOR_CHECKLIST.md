# ImNodes Visual Action Editor Checklist (Phase 32 — Part B)

**Status:** Code complete — runtime verification pending
**Last Updated:** 2025
**Prerequisite:** ImGui Streamer Dashboard (vsimgui) — working in-game
**Library:** ImNodes.NET (bundled in vsimgui ZIP, already referenced in `.csproj` with `Private=False`)
**Soft Dependency:** vsimgui (ImGuiModSystem) — editor only loads when vsimgui is installed
**Output Format:** `ActionDefinition` JSON matching `ActionDefinitions.json` schema
**Hotkey:** F8 (separate from F7 dashboard toggle)

> **Scope:** Visual node-graph editor for building `ActionDefinitions.json` entries. Streamers drag-and-drop effect nodes, connect them into pipelines, configure parameters inline, and export valid JSON — no hand-editing required.
> **Companion checklist:** `IMGUI_DASHBOARD_ENHANCEMENT_CHECKLIST.md` covers graphs, toasts, and config GUI.

---

## Section 1: Architecture & Data Model — COMPLETE

1. - [x] Design `NodeGraph` class — holds full graph state for one action
   - Fields: `ActionId`, `DisplayName`, `Category`, `Karma`, `Cooldown`, `Cost`, `RequiredMod`, `Enabled`
   - Contains `List<EffectNode>` and `List<NodeLink>`
2. - [x] Design `EffectNode` class — one node per effect in the chain
   - Fields: `NodeId` (ImNodes unique ID), `EffectType`, `Dictionary<string, object> Parameters`, `InputPinId`, `OutputPinId`, `Vector2 Position`
3. - [x] Design `NodeLink` class — edge between two nodes
   - Fields: `LinkId`, `StartPinId`, `EndPinId`
4. - [x] Design `ActionStartNode` — special entry-point node (no input pin)
   - Holds all action metadata fields, single output pin connects to first effect
5. - [x] Design `ActionEndNode` — optional terminal node (no output pin) for visual clarity
6. - [x] Define graph traversal order: walk links from `ActionStartNode` output in sequence -> maps to `ActionDefinition.Effects` list
7. - [x] Validate graph: no cycles, no orphan nodes, single linear chain (v1)

---

## Section 2: ImNodes Integration Scaffold — MOSTLY COMPLETE

1. - [x] Create `src/Gui/ActionNodeEditor.cs`
   - Isolated class, same soft-dep pattern as `ImGuiStreamerDashboard`
   - Constructor: `(ICoreClientAPI capi, ILogger logger)`
   - `TryInitialize()` — get `ImGuiModSystem`, subscribe to `Draw` event
   - `Shutdown()` — unsubscribe
2. - [x] Call `imnodes.CreateContext()` during init, `imnodes.DestroyContext()` during shutdown
   - Namespace: `imnodesNET`, class: `imnodes` (confirmed via IL reflection of bundled DLL)
3. - [x] Register hotkey F8 (separate from F7 dashboard toggle)
4. - [x] Wire into `ModSystem.StartClientSide` — detect vsimgui, instantiate `ActionNodeEditor`
5. - [x] Add `ActionNodeEditor` field + init/shutdown to ModSystem alongside `ImGuiStreamerDashboard`
6. - [ ] Verify ImNodes renders a blank canvas with no nodes — **runtime verification needed**

---

## Section 3: Node Rendering — Effect Type Nodes — COMPLETE

1. - [x] Create `EffectNodeRenderer` static helper with `RenderNode(EffectNode node)` method
2. - [x] `DefaultParameters()` factory method — pre-fills defaults when a node is spawned

### 3.1 Core Effects (10)
1. - [x] `ModifyHealth` — float input (amount), dropdown (mode: add/set)
2. - [x] `ModifyTemporalStability` — float input (amount)
3. - [x] `ModifySaturation` — float input (amount), dropdown (mode: add/set)
4. - [x] `ModifySpeed` — float input (multiplier), int input (duration)
5. - [x] `DamagePlayer` — float input (amount), text input (damageType)
6. - [x] `PlaySound` — dropdown (12 sound aliases), checkbox (atPlayer)
7. - [x] `SpawnParticles` — dropdown (13 particle types), checkbox (atPlayer)
8. - [x] `SendChatMessage` — multiline text (with `{viewer}`/`{target}` placeholders), dropdown (chatType)
9. - [x] `BroadcastMessage` — multiline text, dropdown (chatType)
10. - [x] `SpawnEntity` — text input (entityCode), int input (count), float input (radius)

### 3.2 Advanced Effects (14)
1. - [x] `SpawnItemEntity` — text input (itemCode), int input (count), float input (radius)
2. - [x] `TeleportPlayer` — checkbox (random), float input (randomRadius), float inputs (x/y/z for fixed mode)
3. - [x] `SetWeather` — dropdown (clear/rain/storm)
4. - [x] `SetTime` — dropdown (dawn/sunrise/noon/day/dusk/sunset/midnight/night)
5. - [x] `ModifyForgeTemperature` — dropdown (mode: add/optimal), float input (amount), float input (searchRadius)
6. - [x] `ModifyHeldItemDurability` — int input (amount), dropdown (mode: add/set)
7. - [x] `DropHeldItem` — no parameters (empty node body)
8. - [x] `BreakHeldItem` — float input (chance 0.0-1.0)
9. - [x] `PlaceBlock` — text input (blockCode), int inputs (offsetX/offsetY/offsetZ)
10. - [x] `RemoveBlock` — int inputs (offsetX/offsetY/offsetZ)
11. - [x] `SpawnItemEntityRandom` — text list input (itemPool, comma-separated), int input (count), float input (radius)
12. - [x] `SpawnEntityRandom` — text list input (entityPool, comma-separated), int input (count), float input (radius)
13. - [x] `SpawnEntityMultipleTypes` — paired list inputs (entityTypes + countsPerType, comma-separated), float input (radius)
14. - [x] `SpawnFallingBlock` — text input (blockCode), int input (count), float input (radius), float input (heightOffset)

### 3.3 Conditional & Stub Effects
1. - [x] `ConditionalEffect` — condition type text, threshold float, inline trueEffectType/falseEffectType text fields
2. - [x] `ExecuteRandomActions` — greyed node with "Not Yet Implemented" label
3. - [x] `ExecuteActionSequence` — greyed node with "Not Yet Implemented" label
4. - [x] `Delay` — greyed node with "Not Yet Implemented" label

---

## Section 4: Node Palette & Drag-to-Add — MOSTLY COMPLETE

1. - [x] Create categorized node palette panel (left sidebar, collapsible tree)
   - Categories: Core, Sound/Visual, Chat, Entities, Items, Teleport, World, Forge, Logic, Radius, Stubs (greyed)
2. - [x] Clicking a palette item spawns a new `EffectNode` at a default canvas position
3. - [x] Node spawns with default parameters pre-filled via `DefaultParameters()`
4. - [x] Delete node: select + Delete key
5. - [ ] Duplicate node: right-click -> Duplicate — **not yet implemented (v2)**

---

## Section 5: Link Management & Execution Order — COMPLETE

1. - [x] `ActionStartNode` output pin -> first `EffectNode` input pin
2. - [x] Each `EffectNode` output pin -> next `EffectNode` input pin
3. - [x] Allow link creation via ImNodes drag-from-pin gesture (`imnodes.IsLinkCreated`)
4. - [x] Validate: reject links that create cycles (same-node self-link check)
5. - [x] Validate: reject multiple inputs to same pin (existing link removed on re-link)
6. - [x] Delete link: select link + Delete key (`imnodes.IsLinkDestroyed` + Delete key handler)
7. - [x] Color-coded node title bars (Start=green, End=red, stub=grey, normal=blue)
8. - [x] Display execution order numbers on nodes `[1]`, `[2]`, `[3]` based on graph traversal

---

## Section 6: Action Metadata Panel — COMPLETE

1. - [x] Render metadata panel above the node canvas
2. - [x] Text input: `ActionId` (auto-lowercased, spaces stripped)
3. - [x] Text input: `DisplayName`
4. - [x] Dropdown: `Category` (dark / light / neutral)
5. - [x] Int input: `Karma` (with +/- step buttons)
6. - [x] Float input: `Cooldown` (seconds)
7. - [x] Int input: `Cost` (channel points)
8. - [x] Text input: `RequiredMod` (optional)
9. - [x] Checkbox: `Enabled`
10. - [x] Live preview: collapsible JSON preview (read-only `InputTextMultiline`)

---

## Section 7: JSON Export (Graph -> ActionDefinitions.json) — MOSTLY COMPLETE

1. - [x] Implement `NodeGraph.ToActionDefinition()` -> `ActionDefinition` object
   - Walks link chain from `ActionStartNode` to build ordered `Effects` list
   - Each `EffectNode` -> `EffectDefinition { Type, Parameters }`
2. - [x] Implement `ActionDefinition` -> JSON string (`JsonConvert.SerializeObject` with `Formatting.Indented`)
3. - [x] "Export to Clipboard" button — copies single action JSON to system clipboard
4. - [x] "Save to ActionDefinitions.json" button — merge into existing file by `ActionId` (add or overwrite)
5. - [x] Validate before export: detect orphan nodes, broken links, and missing required fields
6. - [ ] Warn if overwriting an existing action (confirmation dialog) — **v2**
7. - [ ] "Export All" — export entire canvas as complete `ActionDefinitions.json` — **v2**

---

## Section 8: JSON Import (ActionDefinitions.json -> Graph) — COMPLETE

1. - [x] "Load from ActionDefinitions.json" (menu bar File -> Load) — auto-detects ModConfig path
2. - [x] Parse `ActionDefinition` -> `NodeGraph` via `NodeGraph.LoadFromDefinition()`
   - Creates `ActionStartNode` with all metadata
   - Creates one `EffectNode` per `EffectDefinition` in `Effects` list
   - Auto-links nodes in sequence order
   - Auto-layout: horizontal cascade with 280px spacing
3. - [x] Action selector — Import menu lists all loaded actions by `ActionId -- DisplayName`
4. - [x] "New Action" button — resets canvas to blank `ActionStartNode`
5. - [x] Handle unknown effect types gracefully (generic fallback renders raw parameter text fields)

---

## Section 9: Graph Persistence & Undo — COMPLETE

1. - [x] Serialize `NodeGraph` to `ModConfig/ChaosCast/NodeEditorState.json`
   - Saves node positions, link IDs, and parameter values
2. - [x] Auto-save on close (vsimgui `Closed` event -> `TrySaveEditorState()`)
3. - [x] Auto-load on open (`TryLoadEditorState()` called during `TryInitialize()`)
4. - [x] Undo/Redo stack (Ctrl+Z / Ctrl+Y)
   - State snapshots pushed on: add node, delete node, add link, delete link, import action, parameter change
   - Max 50 undo levels
   - Both keyboard shortcuts and Edit menu entries

---

## Section 10: Config & Integration — COMPLETE

1. - [x] Add to `ImGuiDashboardConfig`:
   - `EnableNodeEditor` (bool, default: `true`)
   - `NodeEditorHotkey` (string, default: `"F8"`)
   - `AutoSaveNodeEditorState` (bool, default: `true`)
   - `NodeEditorGridSnap` (bool, default: `false`)
2. - [x] Null-coalesce defaults in `LoadConfiguration` for old config files
3. - [x] Wire `ActionNodeEditor` init into `StartClientSide` (alongside dashboard)
4. - [x] Wire `ActionNodeEditor` shutdown into `Dispose`
5. - [x] Hot-reload integration: "Save to ActionDefinitions.json" sends `ReloadActionsPacket` to server -> server calls `ActionRegistry.LoadDefinitions()` on main thread

---

## Section 11: Build & Runtime Verification

1. - [x] Code compiles without new errors
2. - [ ] Verify node editor skips gracefully when vsimgui not installed — **runtime**
3. - [ ] Verify blank canvas renders with ImNodes — **runtime**
4. - [ ] Verify effect nodes render with correct parameter inputs — **runtime**
5. - [ ] Verify link creation between nodes works — **runtime**
6. - [ ] Verify JSON export produces valid `ActionDefinition` matching schema — **runtime**
7. - [ ] Verify JSON import loads existing action and recreates graph — **runtime**
8. - [ ] Verify round-trip: import -> no changes -> export produces identical JSON — **runtime**
9. - [ ] Verify node editor and dashboard can coexist (F7 + F8 both work) — **runtime**

---

## Section 12: Future Enhancements (v2 — Out of Scope)

1. - [ ] Sub-graphs for `ConditionalEffect` — expand trueEffect/falseEffect as inline sub-canvases
2. - [ ] Branching chains — support parallel effect execution (multiple outputs from one node)
3. - [ ] Template library — pre-built common patterns (heal combo, spawn + announce, forge manipulation)
4. - [ ] Implement stub effects (`ExecuteRandomActions`, `ExecuteActionSequence`, `Delay`) to unlock sequencing nodes
5. - [ ] Minimap — ImNodes minimap for large graphs
6. - [ ] Search/filter — find nodes by type or parameter value
7. - [ ] Color themes — per-category node coloring (dark=red border, light=gold border, neutral=grey)
8. - [ ] Validation overlay — highlight nodes with missing required parameters in red
9. - [ ] Drag-and-drop from ActionDefinitions.json explorer panel
10. - [ ] Multi-action workspace — tabs for editing multiple actions simultaneously
11. - [ ] Duplicate node: right-click -> Duplicate
12. - [ ] Confirmation dialog when overwriting existing action on export
13. - [ ] "Export All" — export entire canvas as complete `ActionDefinitions.json`
