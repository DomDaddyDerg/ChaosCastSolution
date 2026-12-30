# ChaosCast GUI System - Hybrid Setup

## Current Status (Hybrid Mode)

ChaosCast uses a **hybrid GUI approach** that supports multiple GUI libraries:

### Active GUI Systems

1. **VSImGui** (Currently Active)
   - **Streamer Dashboard** (F7) - Shows karma, escalation, bounty, and action feed
   - **Action Node Editor** (F8) - Visual editor for creating custom actions
   - **Dependencies**: Requires the `vsimgui` mod to be installed
   - **Status**: ✅ Fully functional

2. **ripls' Gui Library** (Prepared for Future)
   - **Streamer Dashboard** - Modern, CSS-styled replacement for VSImGui dashboard
   - **Status**: ⚠️ Code ready but disabled (compile-time issues with Gui.dll reference)
   - **Location**: `src/Gui/GuiStreamerDashboard.cs` (wrapped in `#if ENABLE_GUI_DASHBOARD`)

---

## Why Hybrid?

- **VSImGui** is proven and works reliably for both dashboard and node editor
- **ripls' Gui** offers better visual styling and modern UI features
- Keep both systems available for flexibility and future migration

---

## Current Setup

### Active Components

| Component | Library | Status | Hotkey |
|-----------|---------|--------|--------|
| Streamer Dashboard | VSImGui | ✅ Active | F7 |
| Action Node Editor | VSImGui | ✅ Active | F8 |
| Karma HUD | Native VS | ✅ Active | - |
| Escalation HUD | Native VS | ✅ Active | - |
| Bounty HUD | Native VS | ✅ Active | - |

### Disabled Components

| Component | Library | Status | Reason |
|-----------|---------|--------|--------|
| Gui Streamer Dashboard | ripls' Gui | ⚠️ Disabled | Compile-time DLL reference issues |

---

## How to Enable ripls' Gui Dashboard (Future)

When the Gui.dll reference issues are resolved:

### Step 1: Add Compile Flag

In `ChaosCast.csproj`, add the `ENABLE_GUI_DASHBOARD` flag:

```xml
<PropertyGroup>
  <DefineConstants>$(DefineConstants);VSIMGUI;ENABLE_GUI_DASHBOARD</DefineConstants>
</PropertyGroup>
```

### Step 2: Add Gui Mod Dependency

In `modinfo.json`, add the Gui mod dependency:

```json
"dependencies": {
	"game": "1.22.0",
	"gui": "3.1.0"
}
```

### Step 3: Update ModSystem

In `ChaosCastModSystem.cs`, replace the VSImGui dashboard initialization with:

```csharp
#if ENABLE_GUI_DASHBOARD
if (config.ImGuiDashboard.EnableImGuiDashboard)
{
	bool guiModDetected = api.ModLoader.IsModEnabled("gui");
	if (guiModDetected)
	{
		guiDashboard = new GuiStreamerDashboard(api, imguiDashboardData, Mod.Logger);
		// ...
	}
}
#elif VSIMGUI
// Fallback to VSImGui dashboard
#endif
```

### Step 4: Resolve DLL Reference

Fix the Gui.dll compile-time reference by either:
- Copying `Modlist/gui_3.1.0/Gui.dll` to `lib/gui/`
- Adding proper `OpenTK.Mathematics` reference path
- Using NuGet packages for OpenTK dependencies

---

## File Structure

```
ChaosCast/
├── src/Gui/
│   ├── ImGuiStreamerDashboard.cs      # VSImGui dashboard (ACTIVE)
│   ├── GuiStreamerDashboard.cs        # ripls' Gui dashboard (DISABLED)
│   ├── ActionNodeEditor.cs            # VSImGui node editor (ACTIVE)
│   ├── ImGuiDashboardData.cs          # Shared data model
│   └── NodeGraph/                     # Node editor components
├── lib/
│   ├── vsimgui/                       # VSImGui DLLs (compile-time only)
│   └── gui/                           # (Future) ripls' Gui DLLs
└── Modlist/
	└── gui_3.1.0/                     # ripls' Gui mod files
		├── Gui.dll
		├── modinfo.json
		└── assets/
```

---

## Configuration

Both GUI systems share the same configuration in `ModConfig/ChaosCast/ChaosCastConfig.json`:

```json
{
  "ImGuiDashboard": {
	"EnableImGuiDashboard": true,     // Enable streamer dashboard
	"EnableNodeEditor": true,          // Enable action node editor
	"NodeEditorHotkey": "F8",
	"AutoSaveNodeEditorState": true,
	"NodeEditorGridSnap": true,
	"NodeEditorGridSize": 20
  }
}
```

---

## Backup & Rollback

A backup was created before GUI migration:

- **Branch**: `backup-before-gui-migration`
- **Purpose**: Complete state before attempting Gui library migration
- **Restore**: `git checkout backup-before-gui-migration -- <file>`

---

## Dependencies

### VSImGui (Current - Required for Dashboard & Node Editor)
- **Mod**: vsimgui v3.3.0+
- **DLLs**: ImGui.NET.dll, VSImGui.dll, ImNodes.NET.dll, ImPlot.NET.dll
- **Private**: false (not shipped with ChaosCast)
- **Detection**: Runtime check via `api.ModLoader.IsModEnabled("vsimgui")`

### ripls' Gui (Future - Prepared but Disabled)
- **Mod**: gui v3.1.0
- **DLLs**: Gui.dll, OpenTK.Mathematics.dll
- **Private**: false (not shipped with ChaosCast)
- **Status**: Code ready, compile issues to resolve
- **Detection**: Runtime check via `api.ModLoader.IsModEnabled("gui")`

---

## Future Plans

1. ✅ Keep VSImGui fully functional (dashboard + node editor)
2. ⏳ Resolve Gui.dll compile-time reference issues
3. ⏳ Test GuiStreamerDashboard in-game with Gui mod installed
4. ⏳ Decide on long-term GUI strategy:
   - Option A: Dual support (VSImGui + Gui)
   - Option B: Full migration to Gui (port node editor)
   - Option C: Keep VSImGui only

---

## Testing

### To Test VSImGui Dashboard (Current)
1. Install `vsimgui` mod
2. Launch game with ChaosCast mod
3. Press **F7** to open Streamer Dashboard
4. Press **F8** to open Action Node Editor

### To Test Gui Dashboard (When Enabled)
1. Enable `ENABLE_GUI_DASHBOARD` flag
2. Resolve compile errors
3. Install `gui` mod v3.1.0
4. Build and deploy ChaosCast
5. Press **F7** - should show new styled dashboard

---

## Known Issues

### Gui.dll Compile-Time Reference
- **Error**: `CS0246: The type or namespace name 'Widget' could not be found`
- **Cause**: Gui.dll types not resolving at compile time
- **Possible Solutions**:
  - Copy Gui.dll to `lib/gui/` folder with proper HintPath
  - Add explicit OpenTK.Mathematics reference
  - Use runtime reflection/dynamic loading instead of compile-time reference
  - Wait for official NuGet package from ripls

---

## Contact & Support

- **Developer**: DomDaddyDerg
- **Repository**: https://github.com/DomDaddyDerg/ChaosCastSolution
- **Branch**: dev
- **Backup Branch**: backup-before-gui-migration
