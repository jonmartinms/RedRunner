# RedRunner — GDK Port Summary

## Overview
- **Platform Strategy:** #if Conditional Compilation (`MICROSOFT_GDK_SUPPORT`)
- **GDK Version:** October 2025 GDK Update 1 (251001)
- **Unity Version:** 6000.2.14f1
- **Branch:** `feature/gdk_take1`
- **Xbox Title ID:** 663631AC
- **Sandbox:** LYKHVW.0
- **SCID:** 00000000-0000-0000-0000-0000663631ac

## Work Completed

### Phase 1: GDK Project Setup
- Added `com.unity.microsoft.gdk`, `com.unity.microsoft.gdk.tools`, `com.unity.microsoft.gdk.discovery` packages
- Updated `.vsconfig` with C++ workload for GDK
- Created GDK Settings asset and Microsoft Game Config
- Generated `GdkPlatformSettings.cs`

### Phase 2: Runtime Foundation
- **GDKGameRuntime.cs** — Singleton handling XGameRuntime init, Xbox Live init, task queue dispatch
  - Uses `Awaitable.NextFrameAsync()` for dispatch loop (timeScale-safe)
  - Editor re-entry safe (tolerates `E_GAMERUNTIME_ALREADY_INITIALIZED`)
  - Skips native cleanup in editor to prevent stale state across Play sessions
- **XboxManager.cs** — Xbox user sign-in, gamertag, XUID, XblContext management
- **XboxBootstrap.cs** — Creates all managers, initiates sign-in flow

### Phase 3: Achievements
- **XboxAchievementManager.cs** — Tracks 3 achievements:
  1. First death (any run)
  2. Collect 10 coins (cumulative)
  3. Reach 100m in a single run
- Per-run tracking avoids false triggers from loaded save data
- `HTTP_E_STATUS_NOT_MODIFIED` (already unlocked) treated as success

### Phase 4: Leaderboards & Stats
- **XboxStatsManager.cs** — Emits `RunCompleted` events with distance on death
- Leaderboard queries (global top-N and around-player)
- **EndScreen.cs** — Shows top 3 leaderboard entries on death screen
- Partner Center config required: event → stat rule → leaderboard

### Phase 5: Cloud Saves
- **XboxCloudSaveManager.cs** — Syncs save files via XGameSaveFiles
  - Cloud → local on startup (after sign-in)
  - Local → cloud on quit and focus lost
- Save files: `coin`, `lastScore`, `highScore`, `audioEnabled`
- Fixed pre-existing bug: `audioEnabled` was never persisted

### Phase 6: App Lifecycle
- `Application.focusChanged` handler in GDKGameRuntime
- On focus lost: immediate cloud save sync
- On focus regained: logged for future state refresh

### Additional
- Gamertag display on StartScreen after sign-in

## Architecture Decisions

| Decision | Rationale |
|----------|-----------|
| `Awaitable.NextFrameAsync()` for dispatch | `WaitForSecondsAsync` uses scaled time — hangs when `Time.timeScale = 0` (RedRunner pauses at startup) |
| Skip native GDK cleanup in editor | DLL stays loaded across Play sessions; destroying native state causes all XBL APIs to fail on subsequent runs |
| Per-run tracking in achievements/stats | GameManager loads highScore/lastScore from save on Awake — naive checks against persisted values trigger immediately |
| Death detection via `newScore == lastScore` | DeathCrt sets `m_LastScore = m_Score` then fires OnScoreChanged — this is the only time they're equal |
| File copy approach for cloud saves | SaveGameFree writes to persistentDataPath; XGameSaveFiles provides a cloud-synced folder — copy between them is simplest |
| Event-based stats | Recommended by Xbox for new configurations; decouples game code from stat logic |

## Files Created/Modified

### New Files (Assets/Scripts/RedRunner/Xbox/)
| File | Purpose |
|------|---------|
| `GDKGameRuntime.cs` | GDK initialization singleton, dispatch loop, lifecycle |
| `XboxManager.cs` | User sign-in, XblContext, gamertag |
| `XboxBootstrap.cs` | Bootstrap all managers, wire sign-in flow |
| `XboxAchievementManager.cs` | Achievement tracking and unlock |
| `XboxStatsManager.cs` | Event submission and leaderboard queries |
| `XboxCloudSaveManager.cs` | Cloud save sync via XGameSaveFiles |

### Modified Files
| File | Change |
|------|--------|
| `Packages/manifest.json` | Added GDK packages |
| `.vsconfig` | Added C++ workload |
| `Assets/Scripts/RedRunner/GameManager.cs` | Cloud sync on quit, audio save fix |
| `Assets/Scripts/RedRunner/UI/UIScreen/EndScreen.cs` | Leaderboard display |
| `Assets/Scripts/RedRunner/UI/UIScreen/StartScreen.cs` | Gamertag display |

## Partner Center Configuration Required

| Item | Details |
|------|---------|
| **Achievements** | 3 achievements (IDs: 1, 2, 3) — First Death, 10 Coins, 100m Run |
| **Event** | `RunCompleted` with measurement `Distance` (integer) |
| **Stat** | `BestDistance` — rule: MAX(RunCompleted.Distance) |
| **Leaderboard** | `BestDistance` backed by BestDistance stat, descending |
| **Sandbox** | Set PC sandbox to `LYKHVW.0` via `XblPCSandbox.exe` |

## Known Limitations
- Leaderboard is empty until Partner Center event/stat/leaderboard are configured
- Cloud saves use file copy (not streaming) — large save files would need optimization
- `Coin.ReturnToPool` NullRef is a pre-existing bug unrelated to GDK work
- GDK version warning (251001 vs recommended 250400) — no actual issues observed

## Relevant Documentation
- [Microsoft GDK for Unity](https://docs.unity3d.com/Packages/com.unity.microsoft.gdk@1.5/manual/index.html)
- [GDK Tools — Play Mode Testing](https://docs.unity3d.com/Packages/com.unity.microsoft.gdk.tools@1.5/manual/editor-play-mode.html)
- [Xbox Live Achievements](https://learn.microsoft.com/gaming/gdk/_content/gc/live/features/player-data/achievements/live-achievements-nav)
- [Xbox Live Event-Based Stats](https://learn.microsoft.com/gaming/gdk/_content/gc/live/features/player-data/stats-leaderboards/live-stats-eb-nav)
- [XGameSaveFiles](https://learn.microsoft.com/gaming/gdk/_content/gc/reference/system/xgamesavefiles/xgamesavefiles_members)
- [Partner Center](https://partner.microsoft.com/dashboard)
