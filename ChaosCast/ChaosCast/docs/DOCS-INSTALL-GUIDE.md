# DOCS-INSTALL-GUIDE — Server & Client Installation

**Last Updated:** 2025

---

## Requirements

- Vintage Story **1.21.0** or newer
- The mod must be installed on **both** the server and the streamer's client
- Streamer.bot installed on the streamer's PC (same machine as the game client)

---

## Installation

### For Server Admins (BisectHosting / Dedicated Server)

1. Get `chaoscast.zip` from the GitHub release
2. Upload the `.zip` to the server's `Mods/` folder — **do not extract it**
   - BisectHosting: File Manager → `Mods/` → Upload
   - Dedicated server: place in `VintageStoryData/Mods/`
3. Restart the server
4. The mod generates `ModConfig/ChaosCast/ChaosCastConfig.json` on first run
5. No firewall or port changes needed — the mod uses the existing game connection

### For the Streamer (Client)

1. Place the same `chaoscast.zip` in your local `Mods/` folder
   - Windows: `%APPDATA%/VintageStoryData/Mods/`
2. Start Vintage Story and connect to the server
3. The client starts an HTTP listener on `http://localhost:8081/vs/` automatically
4. Configure Streamer.bot to send HTTP POSTs to that URL (see `DOCS-SETUP-GUIDE.md`)

### For Other Players

- The mod installs on the server and loads for all players automatically
- Non-streamer players see action effects (chat messages, particles, spawns) but cannot trigger actions
- The Karma HUD appears for any player who receives karma

---

## Configuration

After first run, edit `ModConfig/ChaosCast/ChaosCastConfig.json`:

```json
{
  "AuthorizedStreamerName": "YourInGameName",
  "EnableSecurity": true
}
```

Set `AuthorizedStreamerName` to the streamer's exact in-game username. All other settings have sensible defaults.

For the full config reference, see `DOCS-CONFIGURATION.md`.

---

## Verify Installation

1. Join the server as the authorized player
2. Run `/cast status` — you should see the system overview
3. From PowerShell (on the streamer's PC):

```powershell
Invoke-RestMethod -Uri "http://localhost:8081/vs/" -Method POST -ContentType "application/json" -Body '{"action":"ping","target":"YourName","viewer":"Test"}'
```

4. You should see a chat message in-game confirming the ping

---

## Building from Source

### Prerequisites
- .NET 10 SDK
- `VINTAGE_STORY` environment variable pointing to your Vintage Story install folder
  - Example: `C:\Program Files\Vintage Story`

### Debug Build (auto-deploys to local Mods folder)
```powershell
dotnet build
```

### Release Build (creates distributable .zip)
```powershell
dotnet build -c Release
```

The release .zip is created at `bin/Release/chaoscast.zip`.

---

## Updating

1. Replace the `.zip` in the `Mods/` folder (server and client)
2. Restart the server
3. Existing config, karma data, and statistics are preserved — the mod only adds new fields to config on upgrade

---

## Uninstalling

1. Remove `chaoscast.zip` from the server and client `Mods/` folders
2. Optionally delete from `ModConfig/ChaosCast/`:
   - `ChaosCastConfig.json`
   - `KarmaData.json`
   - `StreamerBotStats.json`
3. Restart the server

---

## Troubleshooting

See `DOCS-SETUP-GUIDE.md` for common issues and solutions.
