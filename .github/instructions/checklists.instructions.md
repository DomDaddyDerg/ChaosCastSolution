---
applyTo: "**/*CHECKLIST*.md"
---
# Checklist Management Rules
- **Status:** These are approved development tracking files for the ChaosCast mod workspace. Do not delete them.
- **Content:** When updating checklists, reference Vintage Story JSON conventions (blocktypes, itemtypes, recipes) or Vintage Story C# API conventions (ModSystem, BlockBehavior, EntityBehavior, Harmony patches) where code snippets are provided.
- **Formatting:** Keep the `[ ]` markdown task list syntax consistent.
- **Context:** Before implementing a new feature (Block, Item, Entity, Harmony patch, or asset override), check the corresponding `*_CHECKLIST.md` in `ChaosCast/ChaosCast/CheckLists/` for any pending tasks related to that feature.
- **Mod List Awareness:** When a checklist item involves patching or tweaking another mod, verify the target mod exists in `ChaosCast/Modlist/modlist.json` and use its exact `ModId`.

# Master Checklist Rule
- **Location:** `ChaosCast/ChaosCast/CheckLists/MASTER_CHECKLIST.md` is the central index of all checklists.
- **Mandatory sync:** Whenever you **create**, **rename**, **delete**, or **change the status** of any checklist file in `ChaosCast/ChaosCast/CheckLists/`, you **must** also update `MASTER_CHECKLIST.md` to reflect the change.
- **New checklists:** Add a row to the Active Checklists table with the file name, focus description, and initial status.
- **Completed checklists:** Move the row from Active Checklists to Reference Checklists and update its status.
- **Deleted checklists:** Remove the row from `MASTER_CHECKLIST.md`.
- **Status changes:** Update the Status column whenever a checklist's overall status changes (e.g., Not Started to In Progress to Complete).
