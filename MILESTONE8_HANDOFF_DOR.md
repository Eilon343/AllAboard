# Milestone 8 — handoff to Dor

Eilon's three tasks are done (2026-12-21) on `feature/return-reminder`: the return reminder, saving on
focus loss and pause, and the DECISIONS.md entry. This page is what you need to start your three:
haptics, the pause screen, and PERMISSIONS.md. Tickets: [`MILESTONE8_TASKS.md`](MILESTONE8_TASKS.md).

## 1. Start here

- Wait until `feature/return-reminder` is merged into `develop` (or branch from it), then branch
  `feature/haptics-pause` from `develop`. Your work touches files Eilon changed (`Services.cs`,
  `Bootstrap.cs`), so starting from his work avoids a conflict later.
- The **Mobile Notifications** package (2.5.0) is now installed. Open the project once and let Unity import it.
- Read the new DECISIONS.md entry (2026-12-21) and the "Milestone 8" part of the README.

## 2. What Eilon added (so you know what is already there)

| What | Where | Why it matters to you |
|---|---|---|
| `IReminderService` → `AndroidReminderService` / `DebugReminderService` | `Assets/Scripts/Services` | Same pattern you need for `IHapticsService`: one Android class, one log-only class, chosen in Bootstrap by `Application.platform`. |
| `Services.Reminders` + 2 lines in Bootstrap, right after `Services.Settings` | `Services.cs`, `Bootstrap.cs` | Put `Services.Haptics` after these lines, so Git sees no overlap. |
| `ReminderScheduler` (added by Bootstrap with `AddComponent`, lives on Bootstrap) | `Assets/Scripts/Game/Reminder` | It has its own `OnApplicationPause`. Your pause screen can have its own too: Unity calls it on every script, they don't interfere. |
| `OnApplicationFocus(false)` → push the save | `Bootstrap.cs` | Nothing to do; don't remove it. |
| `ScreenFlow.LevelsFinishedKey` (`levels.finished`) | `ScreenFlow.cs` | Counts levels that ended with a result. Free to use. |
| `PNL_Reminder` popup + `ReminderPromptUI` on the Canvas | `Home.unity` | Home is done for M8. Tell Eilon before you edit `Home.unity`. |
| `Unity.Notifications.Android` reference | `Services.asmdef` | If you add a reference for haptics, keep this one. |
| `ReminderRuleTests` | `Assets/Scripts/Tests/EditMode` | Example of a pure rule tested in Edit Mode, if you want to test yours. |

## 3. Your tasks

### Haptics through a native call (20)

Assignment: `IHapticsService`, an Android class that calls `VibrationEffect` through `AndroidJavaObject`,
used on at least 3 moments, plus a Vibration toggle in Settings.

- **Service:** `IHapticsService` in `Assets/Scripts/Services`, `AndroidHapticsService` (the native call)
  and `DebugHapticsService` (log only, for the Editor). Property in `Services.cs`, one line in Bootstrap.
  Same shape as the reminder service.
- **Native call, the pieces:** get `UnityPlayer.currentActivity`, then the `"vibrator"` system service,
  then `VibrationEffect.createOneShot(milliseconds, amplitude)` and `vibrator.vibrate(effect)`.
  `VibrationEffect` exists from API 26; our minimum is 29, so no fallback is needed. Check the exact
  Java names in the Android docs (`android.os.Vibrator`, `android.os.VibrationEffect`) before you type them.
- **⚠ The VIBRATE permission:** Unity adds `android.permission.VIBRATE` only when a script calls
  `Handheld.Vibrate`. A JNI call does not count, so without it Android throws a `SecurityException`.
  You need to add it yourself, for example with a custom main manifest (Player Settings ▸ Publishing
  Settings ▸ Custom Main Manifest). That changes Player Settings, so agree on it first and write it in
  DECISIONS.md. It is also a row in PERMISSIONS.md ("added by our game").
- **Moments (pick 3+):** the player is hit (`ShipCombatant.Damaged` on the player, the same event
  `ShakeOnHit` listens to), the enemy sinks (`ShipCombatant.Sunk` on the enemy), the player sinks,
  a win on the result screen. Listen to the events; don't edit `ShipCombatant`.
- **Toggle:** `ISettingsService` already has the comment `// bool HapticsOn { get; set; }`. Add it to
  `SettingsService` with its own save key constant (like `settings.soundOn`), on by default.
  In Home, `PNL_Settings ▸ IMG_Frame ▸ Content ▸ PNL_Game` has `ROW_Sound`; duplicate it as
  `ROW_Vibration` (toggle prefix `TGL_`). The haptics service checks the setting before vibrating.
  This is inside `Home.unity`, so tell Eilon first.
- **Test:** a real phone only (the Editor has no vibration). Toggle off → nothing vibrates.

### Pause on return (10)

Assignment: coming back during a level shows a pause screen, and level timers use game time.

- **Pause screen:** a panel in `Level.unity` (Resume button, maybe Home). A script in Level with
  `OnApplicationPause(false)` (back from background) shows it and sets `Time.timeScale = 0`;
  Resume sets it back to 1. Only during a level, and not over the result screen
  (`CombatEncounter.IsRunOver`).
- **UI while paused:** uGUI buttons work at `timeScale = 0`. Anything animated on the panel needs
  unscaled time.
- **Timers:** we searched `Assets/Scripts/Game` and found no wall-clock time in level code
  (`Time.realtimeSinceStartup` is only in Bootstrap's reconnect timer, which is meant to be real time).
  Still check the level timers by hand: broadside reload, the `BroadsideWarning` blink, the
  `EnemyPilot` manoeuvre switch and the escape timer in `CombatEncounter`. They must use
  `Time.deltaTime` / `Time.time`, so they stop while paused.
- **Test:** on a phone: start a level, go to the home screen, come back → paused; enemies and timers frozen.

### PERMISSIONS.md (15)

Assignment: every permission in the final merged manifest, who added it, and why. Do it **last**,
after haptics is merged, because VIBRATE will be new.

What Eilon's development build (2026-12-21) already contains, from Gradle's merge report:

| Permission | Added by | Why |
|---|---|---|
| `android.permission.INTERNET` | Unity (`unityLibrary`) | Network access: UGS sign-in, Cloud Save, Remote Config, Analytics. |
| `android.permission.POST_NOTIFICATIONS` | Mobile Notifications package (`mobilenotifications.androidlib`) | Showing notifications on Android 13+; asked at runtime only after the player taps Yes. |
| `android.permission.RECEIVE_BOOT_COMPLETED` | Mobile Notifications package | "Reschedule Notifications on Device Restart" is on, so the reminder survives a phone restart. |
| `com.eilondor.allaboard.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | `androidx.core` 1.9.0 (pulled in by the notifications package) | Internal: keeps the app's own broadcast receivers private. Not shown to the player. |

Where to read it after your build:
- Merged manifest: `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/merged_manifests/<debug|release>/process…Manifest/AndroidManifest.xml`
- Who added each line: `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/outputs/logs/manifest-merger-<debug|release>-report.txt`
  (search for `uses-permission#`, the `ADDED from [...]` line names the source).
- These are from a **development** build. Check the final release build too; it should match.

## 4. Things to avoid

- Don't load the Bootstrap scene again, and don't call `PlayerPrefs` from game code (use `Services.Save`).
- Don't change the reminder files or `ReminderRule` without telling Eilon; its tests guard the rule.
- One `DECISIONS.md` entry per real decision (e.g. the VIBRATE permission, which moments vibrate).
- Phone results only count from a real phone, not the Device Simulator.

## 5. Finishing together

1. Both PRs merged into `develop`.
2. PERMISSIONS.md written from the final merged manifest.
3. Cut `milestone-8` from `develop`, push, submit team name + repo link.
