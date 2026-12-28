# Milestone 9 - handoff

For Eilon and Dor. State on 2026-12-28.

**In short:** Eilon's rewarded ad builds from a clean clone on Dor's computer and runs on Dor's phone. No code or scene was changed in this check, only documents.

## 1. What Milestone 9 added (Eilon, 2026-12-25)

About 340 lines of C#, on `feature/rewarded-ad`.

| File | What | Why |
|---|---|---|
| `IAdsService.cs` | Is an ad ready, start, show | Screens do not need to know Google |
| `AdMobAdsService.cs` | Loads, shows and reloads the ad | The only file with a Google `using`. Test IDs only |
| `DummyAdsService.cs` | Pretends to show an ad | Works in the Editor without a phone |
| `Services.cs`, `Bootstrap.cs` | Register the service | AdMob on Android, the dummy in the Editor |
| `RunManager.cs`, `RunResultUI.cs` | "Watch ad" on the result screen | Pays only in the reward callback, once per run |
| `EconomyConfig.cs` | `adCoinMultiplier` = 2 | The size of the reward in one place |
| `AddVibratePermission.cs` | Also adds `RECEIVE_BOOT_COMPLETED` | The ad SDK removes it and the reminder needs it |
| `RunDebug.cs` | WIN and LOSE buttons | Quick tests. Not in release builds |

`Level.unity` has the new button. The packages, Gradle templates and ad settings came with the plugin: see `INTEGRATION.md`.

## 2. What was done on 2026-12-28 (Dor, with Claude)

- Updated Dor's project, `AllAboard`, to `fadf125`.
- Made a fresh clone in a separate folder, built it and installed it on the phone.
- Compared the merged manifest with `PERMISSIONS.md`: the same twelve permissions.
- Updated `INTEGRATION.md` and `PERMISSIONS.md`, and added this file.

### Why a separate clone?

The milestone asks that the game builds after a clean pull on a second computer. Dor's normal folder has an old `Library` and local files that are not in Git. If a file were missing from GitHub, the build could still work there and fail for everyone else. The clone has only what is in GitHub, so it proves the repo is complete.

It is not a new project. It is a temporary copy, nobody edits it, and it can be deleted after the submission. Work continues in `AllAboard`.

## 3. Test results

| Check | Result |
|---|---|
| Fresh clone and Android build | Passed, 5 min 34 s |
| Google Mobile Ads 11.8.0 installs from `manifest.json` | Passed |
| Install and open on a Samsung SM-S936B | Passed |
| Twelve permissions, Google's sample app ID | Passed |
| Phone: full run, ad, 65 coins paid once (393 to 458) | Passed |
| Phone: the next ad was ready in a later run | Passed |
| Phone: left the game twice during the ad, paid once (478 to 498) | Passed |
| Phone: the coins are still there after closing and opening the game (498) | Passed |
| Phone: a defeat with 0 coins offers no ad | Passed |
| Phone: closing the ad before the reward pays nothing | Not tested. In our test ads the X appeared only with "Reward granted" |
| Phone: airplane mode, the button stays off, and turns on again when back online | Passed |
| Release build with the ads | Not tested |

## 4. Two small issues, not urgent

**Seen on the phone:** the game was closed from the recent apps after "Reward granted" but before closing the ad, and the coins were not paid. Unity is paused during the ad, so the reward waits until the ad closes.

**Found by reading the code, not reproduced:** tap Watch ad and leave to Home before the reward arrives. The reward then runs on a screen that no longer exists, so the coins may be lost. On a phone the window is very short. With the dummy ad it is one second.

## 5. To submit

1. Merge the PR `feature/m9-verification` -> `develop`. It contains `feature/rewarded-ad` too.
2. Cut `milestone-9` from `develop` and push it.
3. Submit the team name and the repo link on Moodle.

## 6. Next: Shipyard and ship parts

Suggested order: HP stays between runs (SCRUM-23), Shipyard (SCRUM-27), then Pimp My Ship with the Classic ship only (SCRUM-28).

**We need Eilon's answer:**
- What happens after sinking? Suggestion: a free tow home with 30% HP.
- What does a full repair cost? Suggestion: up to 30 coins. A full run pays 65.
