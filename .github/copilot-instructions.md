# Vintage Story 1.21 Streamer.bot Integration Rules

## Core Architecture & Environment
- **Project Context:** This is a custom server-side and client-side mod for Vintage Story (Version 1.21) using C# and .NET 8.
- **The Goal:** Integrate a local Streamer.bot instance with a remote multiplayer server (hosted on BisectHosting) without opening custom firewall ports. The mod is deployed per-streamer; `AuthorizedStreamerName` in `StreamerBotConfig.json` is set to whoever is running the streamer client for that deployment.
- **Network Relay:** The mod uses a split Client-to-Server relay architecture. 
  - `StartClientSide` runs a local background `HttpListener` to catch JSON payloads from Streamer.bot on `localhost`. 
  - The client packages these payloads and sends them to the server via `IClientNetworkChannel` and `IServerNetworkChannel`.
- **Serialization:** All data packets sent over the network must be serialized using `protobuf-net` attributes (`[ProtoContract]`, `[ProtoMember]`).
- **Action Targeting:** Action targets must always be fully dynamic — resolved via `PlayerResolver.ResolveTarget()` from the `TargetPlayer` field in the packet payload. No player name (including the streamer's name) should ever be hardcoded as an action target. `AuthorizedStreamerName` is a **security gate only** (controls which client can relay packets), not an action target.
- **Security:** The server-side packet handler must validate player identification by resolving players using their in-game username rather than `PlayerUID`. This ensures that any player on the multiplayer server can be targeted by name.

## Vintage Story Engine & Threading Rules (CRITICAL)
- **Thread Safety:** Network listeners (`HttpListener`, `WebSocket`) run on background threads. Vintage Story's `ICoreServerAPI` (sapi) and `ICoreClientAPI` (capi) are strictly synchronous.
- **Task Delegation:** Any code that modifies the game world, spawns entities, changes temporal stability, or interacts with blocks MUST be pushed to the main thread.
- **Delegation Syntax:** Always use `sapi.Event.EnqueueMainThreadTask(() => { /* logic */ }, "taskName");` when bridging from a network event to game logic.
- **Code Style:** Assume the developer is highly experienced in C#. Skip basic C# syntax explanations and focus entirely on the specific Vintage Story API methods (`sapi.World.BlockAccessor`, `sapi.World.PlayerByUid`, etc.). Always include `try-catch` blocks around JSON parsing and network stream reading.

## Feature Implementation Focus
**Action Architecture (current):** New viewer interactions are handled by the JSON-driven data pipeline: `ActionDefinitions.json` → `ActionRegistry` → `EffectExecutor`. When adding a new action, define it in `ActionDefinitions.json` using `EffectDefinition` entries. The hardcoded `switch` statement in `ExecuteAction` is a legacy fallback for the small number of stateful/complex actions that cannot be expressed in JSON (e.g., `temporalsanctuary`, voting actions, karma actions, `bounty`). Do **not** add new cases to the switch — use the JSON system instead.

Key features to prioritize include:
- **Void & Astral Mechanics:** Manipulating the `EntityBehaviorTemporalStabilityAffected` behavior to simulate void rifts (draining stability) or astral blessings (restoring it). Include custom sound effects using `AssetLocation`.
- **Blacksmithing Chaos:** Accessing the player's active target or nearby blocks to manipulate forge temperatures (`!stoke`, `!quench`), or dropping specific items like meteoric iron, ingots, or useless slag near an anvil.
- **Entity Management:** Using `sapi.World.SpawnEntity()` with valid `AssetLocation` paths to drop aggressive survival mobs or resource drops around the targeted player.
- **Viewer Interaction Dynamics:** Design features to empower Twitch chat viewers to trigger actions that affect in-game players, creating dramatic reactions and enhancing the entertainment value. Viewers act as puppeteers, while players are the entertainment.
- **Visual Action Node System:** Keep ImNodes.NET as a soft dependency reference for building a visual action node system to design action chains/effect pipelines.

## Documentation & File Management Rules
- **Allowed Files:** You may only create or update `.md` files that follow this naming convention: `DOCS-*.md` or `ARCHITECTURE.md`.
- **Forbidden Files:** Never create files like `summary.md`, `session.md`, `chat-log.md`, or any `.md` file in the project root that isn't explicitly requested.
- **Location:** Place all architectural or feature documentation in the `/docs` folder.

# Checklist Rules
- **Allowed:** Checklist `.md` files in the `CheckLists/` folder (and its subfolders) are permitted and should be actively maintained.
- **Master Index:** `ChaosCast/ChaosCast/CheckLists/MASTER_CHECKLIST.md` is the central index of all checklists. It **must** be updated whenever a checklist is created, renamed, deleted, moved, or has its status changed. See `.github/instructions/checklists.instructions.md` for detailed rules.
- **Folder Structure:**
  - `ChaosCast/ChaosCast/CheckLists/MASTER_CHECKLIST.md` - Always stays here. Never move it to a subfolder.
  - `ChaosCast/ChaosCast/CheckLists/InProgress/` - Active, in progress, or not-yet-started checklists with open items.
  - `ChaosCast/ChaosCast/CheckLists/Complete/` - Finished, superseded, abandoned, or reference-only checklists.
- **Lifecycle:** New checklists are created in `InProgress/`. When all items are done, move the file to `Complete/`, update its row in the Master Checklist (move from "In Progress" table to "Complete" table), and update the status.
- **Maintenance:** After implementing a feature, fixing a bug, or completing a task that relates to a checklist item, update the relevant checklist(s) to reflect the current status (e.g., mark items as complete, add notes, update dates).
- **Refinement:** Periodically refine checklists by removing outdated items, adding newly discovered tasks, clarifying descriptions, and reorganizing for clarity.
- **Naming:** Checklist files should use `SCREAMING_SNAKE_CASE` with a `_CHECKLIST.md` suffix (e.g., `ROLE_BASED_IMPLEMENTATION_CHECKLIST.md`).
- **Location:** All checklists must reside in `ChaosCast/ChaosCast/CheckLists/` or its `InProgress/` / `Complete/` subfolders.
- **Format:** Use GitHub-flavored markdown task lists (`- [ ]` / `- [x]`) for trackable items.