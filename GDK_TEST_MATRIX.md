# RedRunner — GDK Port Test Matrix

## Test Environment
- **Unity Version:** 6000.2.14f1
- **GDK Version:** October 2025 GDK Update 1 (251001)
- **Sandbox:** LYKHVW.0
- **Test Account:** (your dev account gamertag)

---

## Runtime Foundation

### TC-001: GDK Runtime Initialization
- **Steps:** Launch the game in Play Mode.
- **Expected:** Console shows "GDK Initialized, titleId: 663631AC, sandboxId: LYKHVW.0". No errors.
- **Pass/Fail:** [ ]

### TC-002: Xbox User Sign-In (Silent)
- **Steps:** Launch game with Xbox App already signed in.
- **Expected:** "Xbox user signed in: [gamertag] (XUID: [id])" in console. No UI prompt.
- **Pass/Fail:** [ ]

### TC-003: Xbox User Sign-In (UI Prompt)
- **Steps:** Launch game with no signed-in account (or sign out first).
- **Expected:** Sign-in UI appears. After completing sign-in, gamertag is logged.
- **Pass/Fail:** [ ]

### TC-004: Sign-In Cancelled (Negative)
- **Steps:** Launch game, cancel the sign-in UI when it appears.
- **Expected:** Warning logged ("XUserAddAsync failed"), game continues without crashing.
- **Pass/Fail:** [ ]

### TC-005: Editor Re-Entry
- **Steps:** Play, stop, play again in the editor (multiple times).
- **Expected:** GDK initializes successfully each time. No stale state errors.
- **Pass/Fail:** [ ]

---

## Achievements

### TC-010: First Death Achievement
- **Steps:** Start a run. Die (fall into water, hit enemy).
- **Expected:** "Unlocking achievement '1'..." then "Achievement '1' unlocked successfully!" in console.
- **Pass/Fail:** [ ]

### TC-011: Collect 10 Coins Achievement
- **Steps:** Collect 10+ coins across any number of runs.
- **Expected:** "Unlocking achievement '2'..." after the 10th coin.
- **Pass/Fail:** [ ]

### TC-012: Reach 100m Achievement
- **Steps:** Run 100+ distance units in a single run.
- **Expected:** "Unlocking achievement '3'..." when passing 100m.
- **Pass/Fail:** [ ]

### TC-013: Already Unlocked (Idempotent)
- **Steps:** Trigger an achievement that's already unlocked.
- **Expected:** "Achievement 'X' unlocked successfully!" (treated as success, NOT LogError).
- **Pass/Fail:** [ ]

---

## Leaderboards & Stats

### TC-020: Event Submission on Death
- **Steps:** Run and die.
- **Expected:** "[XboxStats] Submitting event 'RunCompleted' with Distance=XX" in console.
- **Pass/Fail:** [ ]

### TC-021: Leaderboard Query
- **Steps:** Die and observe end screen.
- **Expected:** "[XboxStats] Querying leaderboard 'BestDistance'..." followed by loaded entries (or "0 entries" if not yet configured in Partner Center).
- **Pass/Fail:** [ ]

### TC-022: Leaderboard Display on End Screen
- **Steps:** Die with leaderboard configured in Partner Center.
- **Expected:** Top 3 entries displayed as "#1 Gamertag — XXm" on end screen.
- **Pass/Fail:** [ ]

### TC-023: No Stats Before First Run
- **Steps:** Launch game, observe console before playing.
- **Expected:** No stat submission logs until after the first death.
- **Pass/Fail:** [ ]

---

## Cloud Saves

### TC-030: Cloud Folder Initialization
- **Steps:** Sign in and observe console.
- **Expected:** "[CloudSave] Cloud save folder: [path]" after sign-in.
- **Pass/Fail:** [ ]

### TC-031: Sync to Cloud on Quit
- **Steps:** Play, collect coins, quit the game.
- **Expected:** "[CloudSave] Synced X file(s) from local → cloud."
- **Pass/Fail:** [ ]

### TC-032: Sync from Cloud on Startup
- **Steps:** Delete local saves (persistentDataPath), relaunch.
- **Expected:** "[CloudSave] Synced X file(s) from cloud → local." Data restored.
- **Pass/Fail:** [ ]

### TC-033: Audio Setting Persistence
- **Steps:** Toggle audio off, quit, relaunch.
- **Expected:** Audio remains off after relaunch.
- **Pass/Fail:** [ ]

### TC-034: Cross-Device Sync
- **Steps:** Play on device A, build high score, launch on device B.
- **Expected:** High score and coins appear on device B.
- **Pass/Fail:** [ ]

---

## App Lifecycle

### TC-040: Focus Lost Sync
- **Steps:** While playing, Alt-Tab away from the game.
- **Expected:** "[GDK Lifecycle] App lost focus — syncing saves." in console.
- **Pass/Fail:** [ ]

### TC-041: Focus Regained
- **Steps:** Alt-Tab back to the game.
- **Expected:** "[GDK Lifecycle] App regained focus." in console. Game resumes normally.
- **Pass/Fail:** [ ]

---

## UI Integration

### TC-050: Gamertag on Start Screen
- **Steps:** Launch game, wait for sign-in.
- **Expected:** Gamertag text appears on start screen after sign-in completes.
- **Pass/Fail:** [ ]

### TC-051: Leaderboard Text Hidden When Not Active
- **Steps:** Observe leaderboard text during gameplay (not on end screen).
- **Expected:** Leaderboard text is not visible during gameplay or on start screen.
- **Pass/Fail:** [ ]

---

## Negative Tests

### TC-060: No Network
- **Steps:** Disconnect network, launch game, play and die.
- **Expected:** Sign-in may fail gracefully. Stats/achievements log warnings. Game doesn't crash.
- **Pass/Fail:** [ ]

### TC-061: Sign Out During Gameplay
- **Steps:** Sign out via Xbox App while game is running.
- **Expected:** XboxManager detects sign-out, attempts re-sign-in with UI.
- **Pass/Fail:** [ ]

### TC-062: Cloud Save Folder Unavailable
- **Steps:** If XGameSaveFiles fails (e.g., service unavailable).
- **Expected:** Error logged, game continues using local saves only.
- **Pass/Fail:** [ ]
