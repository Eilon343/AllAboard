# Milestone 8 - handoff to Eilon

All seven M8 tasks are built and tested. What is left is to **merge, cut the branch and submit**.
Deadline: **2026-12-24**.

## 1. Submit (about 15 minutes)

1. **Review and merge the PR** `feature/haptics-pause` → `develop`.
   It is built on your `feature/return-reminder`, so this one PR brings in both parts. You don't need to merge yours first.
2. **Cut the milestone branch** from the updated `develop`:
   ```
   git fetch origin
   git push origin origin/develop:refs/heads/milestone-8
   ```
3. **Check on GitHub** that `milestone-8` has `PERMISSIONS.md` and the Milestone 8 part of the README.
4. **Submit on Moodle:** team name and repo link. Then tell Dor it is done.

⚠ **Don't merge `feature/run-waves` before step 2.** See part 5.
⚠ **Close Unity before you switch branches.** With Unity open, new `.meta` files were deleted once during the switch.

## 2. Where we stand

| Task | Who | Points | Status |
|---|---|---|---|
| Return reminder | Eilon | 25 | ✅ |
| Save on focus loss and pause | Eilon | 20 | ✅ |
| Notification decision | Eilon | 10 | ✅ |
| Haptics with a native Android call | Dor | 20 | ✅ tested on a phone |
| Pause on return, game-time timers | Dor | 10 | ✅ tested on a phone |
| PERMISSIONS.md | Dor | 15 | ✅ from the build of 2026-12-23 |
| Merge and submit | Eilon | - | ⬜ **next** |

## 3. What Dor added, and how it works

| What | How | Where |
|---|---|---|
| **Haptics** | Combat events → `CombatHaptics` → `Services.Haptics` → Android's `VibrationEffect`. Three moments: player hit, enemy sunk, player sunk. In the Editor it only writes `Haptics (local)` to the Console. | `Services/*Haptics*`, `HapticPattern`, `Combat/CombatHaptics` |
| **VIBRATE permission** | A build step adds it to the manifest, like `DisableAndroidBackup`. Player Settings are unchanged. | `Assets/Editor/AddVibratePermission.cs` |
| **Pause menu** | Leaving the app during a level, or tapping MENU (it was Back), sets `Time.timeScale = 0`. RESUME, SETTINGS, and QUIT with a question first. Leaving Level always resets the time to 1. | `UI/PauseScreenUI`, `PNL_PauseScreen` in `Level.unity` |
| **Shared settings** | Sound and Vibration rows are one prefab, used in Home and in the pause menu. Change it in one place. | `Prefabs/UI/PNL_GameSettings.prefab`, `UI/VibrationToggleUI` |
| **Haptics Lab** | Sliders to tune the vibrations on a phone. It exists only in the Editor and in Development Builds. | `Debug/HapticsLab` |
| **Reference Checker** | Tools ▸ All Aboard ▸ Check References: finds empty Inspector fields and missing scripts. It changes nothing. | `Assets/Editor/ReferenceChecker.cs` |

Why we chose each of these: `DECISIONS.md` (2026-12-23). Permissions: `PERMISSIONS.md`.

## 4. What was tested

- **Editor:** a full fight, MENU, SETTINGS, QUIT with NO and YES, a new level after quitting, the same settings in Home and Pause.
- **Phone (Dor):** all three vibrations; Vibration off, also after a restart; leaving during a fight and returning.
- **Git:** the branch merges into `develop` without conflicts.

If you have five minutes before merging, play one fight and try MENU.

## 5. After the submission: your waves are already joined

Dor is preparing `feature/waves-m8`: your `feature/run-waves` together with M8, with the conflicts solved.
After you cut `milestone-8`, merge its PR into `develop`. You don't need to solve anything by hand.

| Problem | Solved by |
|---|---|
| 69 Git conflicts in `Home.unity`, `Level.unity` and `ScreenFlow.cs` | Only two were real. All objects of both branches are kept. |
| `PauseScreenUI` used `CombatEncounter.IsRunOver`, which moved | It now reads `RunManager.IsRunOver`. |
| RESUME started the game behind the booster cards | It returns to the speed from before the pause. |

Please **don't merge `feature/run-waves` directly**, or the conflicts come back.
Details, the plan for later and the questions for you: `POST_M8_HANDOFF_EILON.md` on that branch.
