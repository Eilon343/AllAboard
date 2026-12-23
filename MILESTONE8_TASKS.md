# Milestone 8 – When the phone interrupts: tasks

Each task below is one Jira ticket: the heading is the Summary, the rest is the Description.

**Epic:** Milestone 8 – When the phone interrupts
Goal: the game survives interruptions (kill, background, return), reminds the player to come back,
and gives haptic feedback. Submit on a `milestone-8` branch cut from `develop`.

| Ticket | Assignee | Points | Status |
|---|---|---|---|
| [M8] Return reminder notification | Eilon | 25 | ✅ Done (2026-12-21), tested on a Galaxy |
| [M8] Save progress on focus loss and pause | Eilon | 20 | ✅ Done (2026-12-21), video in README |
| [M8] DECISIONS.md – notification permission and reminder rule | Eilon | 10 | ✅ Done (2026-12-21) |
| [M8] Haptics service with native Android call | Dor | 20 | ✅ Done (2026-12-23), tested on an Android phone |
| [M8] Pause screen on return + game-time timers | Dor | 10 | ✅ Done (2026-12-23), tested on an Android phone |
| [M8] PERMISSIONS.md | Dor | 15 | ✅ Done (2026-12-23), from a build with both parts |
| [M8] Merge and submit milestone-8 | Eilon + Dor | – | To do |

Eilon's part is done on `feature/return-reminder`. Dor's haptics and pause work is on `feature/haptics-pause`: a pause menu with settings and a quit question, a shared settings prefab and a debug Haptics Lab were added on top of the tickets. Handoffs: [to Dor](MILESTONE8_HANDOFF_DOR.md), [to Eilon, with the submission steps](MILESTONE8_HANDOFF_EILON.md).

## Working apart

- Eilon works on leaving/returning (`Bootstrap`, Home) and the reminder popup.
- Dor works on Level, the Settings screen and `SettingsService`.
- No scene is edited by both. Tell each other before editing a scene.
- `Services.cs` and `Bootstrap.cs` may conflict by a line or two: whoever merges second resolves it.
- PERMISSIONS.md waits for both PRs; it is the last task anyway.
- Phone results (video, screenshot, notification, vibration) come from a real phone, not the Device Simulator.

---

## Eilon

### [M8] Return reminder notification

Assignee: Eilon | Points: 25 | Branch: `feature/return-reminder`

Add a local reminder that brings the player back, using the Mobile Notifications package.

Acceptance criteria:
- Mobile Notifications package installed
- One notification channel registered at startup
- Our own "Want a reminder?" popup (separate prefab, not in Settings), shown at the moment chosen in DECISIONS.md, not at launch
- Android permission requested only after the player taps Yes
- One reminder scheduled when the player leaves the game, inside awake hours
- The reminder is cancelled when the player comes back
- Logic lives in its own script, not inside Bootstrap
- Tested on a real phone
- Phone screenshot of the notification added to README

Depends on: [M8] DECISIONS.md (write it first)

### [M8] Save progress on focus loss and pause

Assignee: Eilon | Points: 20 | Branch: `feature/return-reminder`

Progress must survive the player swiping the game away, not only a normal quit.

Acceptance criteria:
- Save/sync on `OnApplicationFocus(false)` as well as the existing `OnApplicationPause`
- Check for mid-level progress (coins, HP) that is not saved until level end; save it if so
- Tested on a real phone: play, swipe the game away, reopen, progress is there
- 20–30 s phone video of that flow added to README

### [M8] DECISIONS.md – notification permission and reminder rule

Assignee: Eilon | Points: 10

Dated DECISIONS.md entry, written before the reminder code.

Acceptance criteria:
- When we ask "Want a reminder?" and why (not at launch)
- When the system permission is requested
- Reminder rule: delay after leaving, text, how often, awake hours (e.g. 10:00–21:00)

---

## Dor

### [M8] Haptics service with native Android call

Assignee: Dor | Points: 20 | Branch: `feature/haptics-pause`

Vibration feedback through a native Android call, behind a service.

Acceptance criteria:
- `IHapticsService` in `Assets/Scripts/Services`
- Android implementation calling `VibrationEffect` through `AndroidJavaObject`
- Empty/log implementation for the Editor
- Property in `Services.cs` and one line in Bootstrap
- Used on at least 3 moments (e.g. player hit, enemy sunk, player sunk)
- `VibrationOn` in `SettingsService` (own save key) + Vibration toggle in the Settings screen
- When the toggle is off, nothing vibrates
- Tested on a real phone

### [M8] Pause screen on return + game-time timers

Assignee: Dor | Points: 10 | Branch: `feature/haptics-pause`

Coming back to the game during a level shows a pause screen.

Acceptance criteria:
- Returning from background during a level opens a pause screen (`Time.timeScale = 0`) with a Resume button
- Every level timer (reload, `BroadsideWarning` blink, `EnemyPilot` manoeuvres, etc.) uses `Time.deltaTime`, not wall-clock time
- Pause screen UI works while `timeScale` is 0
- Tested on a real phone

### [M8] PERMISSIONS.md

Assignee: Dor | Points: 15

Document every permission in the final merged Android manifest.

Acceptance criteria:
- Build an APK after both M8 PRs are merged into `develop`
- List every permission in the merged manifest
- For each: who added it (our game, Unity, or which package) and why

Depends on: [M8] Return reminder notification, [M8] Haptics service

---

## Shared

### [M8] Merge and submit milestone-8

Assignee: Eilon + Dor

Acceptance criteria:
- Both feature PRs merged into `develop`
- PERMISSIONS.md done
- `milestone-8` branch cut from `develop` and pushed
- Team name and repo link submitted
