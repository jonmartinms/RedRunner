# RedRunner — GDK Integration Plan

## Overview
- **Project:** RedRunner (Unity 6000.2.14f1)
- **Platform Strategy:** #if Conditional Compilation (`MICROSOFT_GDK_SUPPORT`)
- **Online Services:** PlayFab (Title ID: 3E778)
- **Xbox Title ID:** 7D38E588
- **MSA App ID:** 0000000044603420
- **Store ID:** 9NX6K9HN4F4K
- **SCID:** 00000000-0000-0000-0000-00007d38e588
- **Sandbox:** LYKHVW.0
- **Code Location:** `Assets/Scripts/RedRunner/Xbox/`
- **Namespace:** `RedRunner`
- **Naming:** `m_` prefix for private fields

## Phase 1: GDK Project Setup ⬜
- Install Unity GDK packages (`com.unity.microsoft.gdk`, `com.unity.microsoft.gdk.tools`, `com.unity.microsoft.gdk.discovery`)
- Create GDK Settings asset and Microsoft Game Config (MGC)
- Configure MGC with Title ID, SCID, MSA App ID, Store ID
- Enable "Build for Microsoft GDK" in Project Settings
- Generate `GdkPlatformSettings.cs`
- **Expected outcome:** Project compiles with GDK packages, `MICROSOFT_GDK_SUPPORT` define active

## Phase 2: Runtime Foundation ⬜
- Create `Assets/Scripts/RedRunner/Xbox/GDKGameRuntime.cs` — GDK initialization singleton
  - `XGameRuntimeInitialize`, task queue creation, `XblInitialize`, dispatch loop
  - Editor Play Mode re-entry safe (skip native cleanup in editor)
- Create `Assets/Scripts/RedRunner/Xbox/XboxManager.cs` — User sign-in singleton
  - Silent sign-in with fallback to UI prompt
  - User change event handling (sign-out → re-sign-in)
- **Expected outcome:** GDK runtime initializes, Xbox user signs in, gamertag available

## Phase 3: Achievements ⬜
- Create `Assets/Scripts/RedRunner/Xbox/XboxAchievementManager.cs`
- Define achievement milestones:
  - First run completed
  - Collect N coins (e.g., 10, 50, 100)
  - Reach distance milestones (e.g., 100m, 500m, 1000m)
- Hook into `GameManager` death/score events to trigger unlocks
- **Expected outcome:** Achievements unlock when milestones are reached

## Phase 4: Leaderboards & Stats ⬜
- Create `Assets/Scripts/RedRunner/Xbox/XboxStatsManager.cs`
- Write score events via `XblEventsWriteInGameEvent` on game over
- Query global leaderboard for high scores
- Integrate leaderboard display into UI (or log for now)
- **Expected outcome:** Scores submitted to Xbox Live, leaderboard queryable

## Phase 5: Cloud Saves ⬜
- Create `Assets/Scripts/RedRunner/Xbox/XboxCloudSaveManager.cs`
- Use `XGameSaveFiles` for cloud-synced save folder
- Modify `GameManager` to save/load via cloud path when on GDK
- Sync: high score, last score, coins, audio preference
- Keep local `SaveGame` as fallback for non-GDK builds (`#if` guards)
- **Expected outcome:** Save data syncs across devices via Xbox cloud

## Phase 6: App Lifecycle ⬜
- Add suspend/resume handling (`Application.focusChanged`)
- Auto-save on suspend
- **Expected outcome:** Game saves state on suspend, resumes cleanly

## Phase 7: Build & Validation ⬜
- Full build verification (GDK build + standard build)
- Play Mode testing checklist
- Generate test matrix document
- **Expected outcome:** Both builds work, all features tested

## Phase 8: Summary Document ⬜
- Produce final summary of all work done
- Document architecture decisions and known limitations
