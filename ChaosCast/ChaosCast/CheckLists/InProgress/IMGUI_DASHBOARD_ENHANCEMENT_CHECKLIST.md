# ImGui Dashboard Enhancement Checklist (Phase 32 — Part A)

**Status:** Not Started
**Last Updated:** 2025
**Prerequisite:** ImGui Streamer Dashboard (vsimgui) — working in-game
**Libraries:** ImPlot.NET, Toastlib, ConfigLib, AutoConfigLib (all soft dependencies, `Private=False` in `.csproj`)

> **Scope:** This checklist covers ImPlot graphs, action feed wiring, Toastlib notifications, and ConfigLib in-game config GUI.
> **Companion checklist:** `IMNODES_ACTION_EDITOR_CHECKLIST.md` covers the visual node editor.

---

## Section 1: ImGuiDashboardData — Time-Series History Buffers

> Add rolling history arrays to `ImGuiDashboardData` so ImPlot has data to graph.

1. - [ ] Add `RollingBuffer` helper (fixed-size `float[]` with head pointer and count)
2. - [ ] Add `KarmaHistory` rolling buffer (default: 300 samples, ~5 min at 1/sec)
3. - [ ] Add `EscalationHistory` rolling buffer (same size)
4. - [ ] Add `ActionsPerMinute` rolling buffer (computed from action feed timestamps)
5. - [ ] Push a sample in `UpdateKarma()` to `KarmaHistory`
6. - [ ] Push a sample in `UpdateEscalation()` to `EscalationHistory`
7. - [ ] Push a sample in `PushAction()` and recalculate actions-per-minute
8. - [ ] Add `HistoryMaxSamples` property (read from config, default: 300)

---

## Section 2: Wire PushAction into the Action Dispatch Pipeline

> `PushAction` is defined on `ImGuiDashboardData` but never called — the Feed tab is always empty.

1. - [ ] Identify the server-side action dispatch point in `HandleStreamerbotAction` (after `ExecuteAction` + stats/karma/escalation recording)
2. - [ ] Create `ActionFeedPacket` (protobuf) with fields: `ActionId`, `Viewer`, `Target`
3. - [ ] Register `ActionFeedPacket` on the network channel in `StartPre`
4. - [ ] Server: send `ActionFeedPacket` to the streamer client after each non-ping action
5. - [ ] Client: `SetMessageHandler<ActionFeedPacket>` -> call `imguiDashboardData.PushAction()`
6. - [ ] Verify Feed tab populates in-game

---

## Section 3: ImPlot Graphs in Dashboard

> Replace static text with real-time plots using `ImPlotNET`.

1. - [ ] Add `using ImPlotNET;` to `ImGuiStreamerDashboard.cs` (compile-time only, guarded at runtime)
2. - [ ] **Karma tab:** Line plot of karma value over time from `KarmaHistory`
   - X-axis = sample index (or elapsed seconds), Y-axis = karma value
   - Color: gold for positive region, red for negative
3. - [ ] **Escalation tab:** Line plot of doom meter % over time from `EscalationHistory`
   - Horizontal threshold lines at 25%, 50%, 75%, 100%
   - Color gradient: green -> yellow -> orange -> red
4. - [ ] **Overview tab:** Actions-per-minute sparkline or bar chart
5. - [ ] Wrap all ImPlot calls in `try-catch` so missing ImPlot DLL at runtime does not crash
6. - [ ] Guard ImPlot initialization behind config toggle (`EnableImPlotGraphs`)

---

## Section 4: Toastlib Integration — Toast Notification Helper

> Client-side toast notifications for dramatic in-game moments using Toastlib soft dependency.

1. - [ ] Create `src/Gui/ToastNotificationHelper.cs`
   - Isolated class, only instantiated after `capi.ModLoader.IsModEnabled("toastlib")` check
   - Constructor takes `ICoreClientAPI`
2. - [ ] Discover Toastlib API (method signatures for showing toasts)
3. - [ ] Implement `ShowActionToast(string actionId, string viewer, string target, string category)`
   - Dark actions: red-tinted toast
   - Light actions: gold-tinted toast
   - Neutral: white/grey toast
4. - [ ] Implement `ShowComboToast(string comboType, string effectAction)`
   - "DARK COMBO!" / "LIGHT COMBO!" with effect name
5. - [ ] Implement `ShowBountyWarningToast(int currentBounty, int threshold)`
   - Warning when bounty is at threshold - 1
   - Critical when threshold is reached
6. - [ ] Implement `ShowKarmaTierTransitionToast(string playerName, string oldTier, string newTier)`
   - "You have become [tier name]!"
7. - [ ] Implement `ShowEscalationThresholdToast(string thresholdName, double meterValue)`
   - "Doom Meter reached Dread (50%)"

---

## Section 5: Wire Toasts into ModSystem Client-Side Handlers

> Hook the toast helper into the existing packet handlers on the client side.

1. - [ ] Add `toastHelper` field to ModSystem (nullable, soft-dep)
2. - [ ] Initialize `toastHelper` in `StartClientSide` after toastlib detection
3. - [ ] `OnClientReceivedKarmaUpdate` -> detect tier transitions -> `ShowKarmaTierTransitionToast`
   - Requires tracking previous tier on client side
4. - [ ] `OnClientReceivedEscalationUpdate` -> detect threshold crossings -> `ShowEscalationThresholdToast`
   - Requires tracking previous threshold on client side
5. - [ ] `OnClientReceivedBountyUpdate` -> near-threshold check -> `ShowBountyWarningToast`
6. - [ ] New `ActionFeedPacket` handler -> `ShowActionToast` for each action
7. - [ ] Combo toast: requires new `ComboFiredPacket` or piggyback on existing chat messages
8. - [ ] Add config toggle: `EnableToastNotifications`

---

## Section 6: Config Additions

> New config options for all features above.

1. - [ ] Add to `ImGuiDashboardConfig` (or new `ToastConfig` section if cleaner):
   - `EnableImPlotGraphs` (bool, default: `true`)
   - `HistorySampleCount` (int, default: `300`)
   - `EnableToastNotifications` (bool, default: `true`)
   - `ToastDurationSeconds` (float, default: `4.0`)
   - `ShowActionToasts` (bool, default: `true`)
   - `ShowComboToasts` (bool, default: `true`)
   - `ShowBountyToasts` (bool, default: `true`)
   - `ShowKarmaToasts` (bool, default: `true`)
   - `ShowEscalationToasts` (bool, default: `true`)
2. - [ ] Add null-coalesce defaults in `LoadConfiguration` for old config files
3. - [ ] Document all new config fields in `DOCS-CONFIGURATION.md`

---

## Section 7: ConfigLib / AutoConfigLib — In-Game Config GUI

> Let streamers edit `StreamerBotConfig` settings from an in-game menu instead of hand-editing JSON.

1. - [ ] Discover ConfigLib API — how to register a mod config screen
2. - [ ] Discover AutoConfigLib API — does it auto-generate UI from a config class?
3. - [ ] Create `src/Config/ConfigLibIntegration.cs`
   - Isolated class, only instantiated after `api.ModLoader.IsModEnabled("configlib")` check
   - Same soft-dep pattern as vsimgui/toastlib
4. - [ ] Register `StreamerBotConfig` sections with ConfigLib
   - Group by section: Security, Http, Karma, Escalation, Bounties, Cooldowns, etc.
   - Read-only display for complex nested types (dictionaries, arrays)
   - Editable for simple toggles and numeric values
5. - [ ] Wire config changes back to the live `config` instance
   - Decision needed: hot-reload in-memory vs write JSON + reload on next startup
6. - [ ] Add `EnableInGameConfig` toggle to `StreamerBotConfig` (default: `true`)
7. - [ ] Test: open config GUI in-game, change a value, verify it persists

---

## Section 8: Build & Verification

1. - [ ] Clean build with no errors
2. - [ ] Verify dashboard works without vsimgui installed (soft-dep graceful skip)
3. - [ ] Verify dashboard works without toastlib installed (soft-dep graceful skip)
4. - [ ] Verify dashboard works without configlib installed (soft-dep graceful skip)
5. - [ ] Verify ImPlot graphs render when vsimgui + ImPlot DLL are present
6. - [ ] Verify toasts fire on karma tier transitions
7. - [ ] Verify toasts fire on escalation threshold crossings
8. - [ ] Verify toasts fire on bounty warnings
9. - [ ] Verify Feed tab populates from live action packets
10. - [ ] Verify in-game config GUI appears when configlib/AutoConfigLib is present
