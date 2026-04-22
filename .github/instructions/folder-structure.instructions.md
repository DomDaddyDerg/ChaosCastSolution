---
applyTo: "**/*"
---
# Vintage Story Mod Folder Structure Rules

This document defines the canonical folder structure for this Vintage Story mod and the strict rules Copilot must follow for generating, modifying, and maintaining files. 

Vintage Story requires a very specific separation between data-driven assets (JSON/PNG) and code logic (C#). Do NOT deviate from these patterns.

## Root-Level Structure

```text
VintageStoryMod/
├── assets/                      # Game assets (JSON definitions, models, textures, lang)
│   └── [modid]/                # Must match modid from modinfo.json
│       ├── blocktypes/         # Block definitions (if any)
│       ├── itemtypes/          # Item definitions (if any)
│       ├── entities/           # Entity definitions (if any)
│       ├── textures/           # PNG/JPG texture files (if any)
│       ├── shapes/             # JSON shape definitions (if any)
│       └── lang/               # Localization files
│           └── en.json         # English translations
│
├── src/                         # ALL C# source code must be in subfolders here
│   ├── ModSystems/             # Main mod entry points (ModSystem classes)
│   ├── Network/                # Network packet definitions
│   ├── Config/                 # Configuration classes
│   ├── Helpers/                # Helper/utility classes
│   ├── Behaviors/              # Block/Entity behaviors (if any)
│   └── (Other organized folders as needed)
│
├── modinfo.json                 # Mod metadata (required)
├── [ModName].csproj             # C# project file (required)
├── StreamerBotConfig.json       # Data/config files (optional, in root)
├── modicon.png                  # Mod icon (optional)
│
├── CheckLists/                  # Development checklists (optional, not compiled)
├── docs/                        # Documentation (optional, not compiled)
└── README.md                    # Repo readme (optional)
```

## Critical Rules

### 1. Source Code Organization
**RULE:** ALL C# files MUST be in the `/src` folder or subfolders.
- ✅ `src/ModSystems/MyModSystem.cs`
- ✅ `src/Helpers/ForgeHelper.cs`
- ❌ `MyModSystem.cs` (root level - WRONG)
- ❌ `Helpers/ForgeHelper.cs` (missing src/ prefix - WRONG)

### 2. Asset Organization
**RULE:** ALL game assets MUST be in `/assets/[modid]/` folders.
- ✅ `assets/chaoscast/lang/en.json`
- ✅ `assets/chaoscast/textures/blocks/myblock.png`
- ❌ `assets/lang/en.json` (missing modid folder - WRONG)
- ❌ `lang/en.json` (not in assets/ - WRONG)

### 3. Root Level Files
**ALLOWED in root:**
- `modinfo.json` (required)
- `[ModName].csproj` (required)
- `modicon.png` (optional)
- `*.json` data/config files (e.g., `StreamerBotConfig.json`)
- `README.md` (optional)

**NOT ALLOWED in root:**
- Any `.cs` files (must be in `/src`)
- Any `.png` game assets (must be in `/assets`)
- Loose `.md` files except `README.md` (use `/docs` instead)

### 4. ModId Consistency
**RULE:** The folder name under `/assets/` MUST exactly match the `modid` in `modinfo.json`.

Example:
```json
// modinfo.json
{
  "modid": "chaoscast"
}
```
```text
// Folder structure
assets/
└── chaoscast/  ← MUST match modid exactly
    └── lang/
        └── en.json
```

### 5. Build Output
**RULE:** The `.csproj` must copy all necessary files to output:
```xml
<ItemGroup>
  <Content Include="modinfo.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
  <Content Include="*.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
  <Content Include="modicon.png" Condition="Exists('modicon.png')">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
  <Content Include="assets\**\*.*">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

### 6. Namespace Organization
**RULE:** C# namespaces should match folder structure:
```csharp
// src/ModSystems/MyModSystem.cs
namespace MyMod.ModSystems { ... }

// src/Helpers/ForgeHelper.cs
namespace MyMod.Helpers { ... }

// src/Network/MyPacket.cs
namespace MyMod.Network { ... }
```

## This Project's Structure (ChaosCast)

```text
ChaosCast/
├── assets/
│   └── chaoscast/
│       └── lang/
│           └── en.json
│
├── src/
│   ├── ModSystems/
│   │   └── ChaosCastModSystem.cs
│   ├── Network/
│   │   └── StreamerBotEventPacket.cs
│   ├── Config/
│   │   └── StreamerBotConfig.cs
│   └── Helpers/
│       ├── ForgeHelper.cs
│       ├── PlayerResolver.cs
│       └── TemporalStabilityHelper.cs
│
├── CheckLists/
│   └── FULL_FEATURE_IMPLEMENTATION_CHECKLIST.md
│
├── docs/
│   ├── DOCS-ACTION-FRAMEWORK.md
│   ├── DOCS-ARCHITECTURE.md
│   ├── DOCS-CONFIGURATION.md
│   └── DOCS-SETUP-GUIDE.md
│
├── modinfo.json
├── StreamerBotConfig.json
├── ChaosCast.csproj
└── README.md (optional)
```

## Common Mistakes to Avoid

❌ **WRONG:**
```text
VintageStoryMod/
├── MyModSystem.cs              ← Code in root (WRONG!)
├── Helpers/
│   └── MyHelper.cs             ← Code not in /src (WRONG!)
├── assets/
│   └── lang/                   ← Missing modid folder (WRONG!)
│       └── en.json
└── modinfo.json
```

✅ **CORRECT:**
```text
VintageStoryMod/
├── src/
│   ├── ModSystems/
│   │   └── MyModSystem.cs      ← Code in /src subfolder (CORRECT!)
│   └── Helpers/
│       └── MyHelper.cs         ← Code in /src subfolder (CORRECT!)
├── assets/
│   └── mymod/                  ← Has modid folder (CORRECT!)
│       └── lang/
│           └── en.json
└── modinfo.json
```

## Why This Structure?

1. **Vintage Story Standards:** The game expects assets in `assets/[modid]/` format
2. **Code Organization:** `/src` keeps code separate from data files
3. **Build System:** Clear separation makes build/publish easier
4. **Collaboration:** Standard structure helps other devs understand the mod
5. **Mod Loading:** Vintage Story scans for `modinfo.json` and `assets/[modid]/` folders

## Enforcement

**When creating new files:**
- If creating a `.cs` file → MUST go in `/src/[appropriate subfolder]/`
- If creating game asset → MUST go in `/assets/[modid]/[appropriate subfolder]/`
- If creating documentation → MUST go in `/docs/` with `DOCS-*` prefix
- If creating checklist → MUST go in `/CheckLists/` with `*_CHECKLIST.md` suffix

**Never:**
- Place `.cs` files in project root
- Place game assets outside `/assets/[modid]/`
- Create loose `.md` files in root (except `README.md`)

## Verification Checklist

Before committing code, verify:
- [ ] All `.cs` files are in `/src/` subfolders
- [ ] All game assets are in `/assets/[modid]/` subfolders
- [ ] `modid` in `modinfo.json` matches assets folder name
- [ ] `.csproj` includes `<Content>` tags for all data files
- [ ] No loose code files in project root
- [ ] Documentation in `/docs/` with proper naming
- [ ] Checklists in `/CheckLists/` with proper naming