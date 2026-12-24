# All Aboard! - Android permissions

Every permission in the final Android manifest of the game: who added it, why we need it, and how we checked.

**Summary:** the game has five permissions. Only one, `POST_NOTIFICATIONS`, needs the player's approval, and the game asks for it only after the player taps Yes on our own reminder question. There is no access to location, camera, microphone, contacts, files or advertising ID.

## Build used for this document

| | |
|---|---|
| Date | 2026-12-23, 22:53 (Israel time) |
| Branch and commit | `feature/haptics-pause`, `c4bce6c` (includes `feature/return-reminder`) |
| Build type | Release (Gradle `release` variant), IL2CPP, ARM64 |
| Android versions | minimum API 29 (Android 10), target API 36 |
| Merged manifest | `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/merged_manifests/release/processReleaseManifest/AndroidManifest.xml` |
| Merger report | `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/outputs/logs/manifest-merger-release-report.txt` |

`Library` is not in Git. To check again, make an Android build and open these two files.

## How the manifest is built

An Android app has one final `AndroidManifest.xml`, but several parts of the project write their own:

1. Unity creates a manifest for its main module, `unityLibrary`.
2. Our build script `AddVibratePermission.cs` edits that file before Gradle starts.
3. Each Android library, such as the Mobile Notifications package or `androidx.core`, brings its own manifest.
4. Gradle merges all of them into the final manifest, and writes a report that names the source of every line.

This is why the final manifest contains permissions that we did not write ourselves.

## Permissions

| Permission | Added by | Player approval | Needed? |
|---|---|---|---|
| `android.permission.INTERNET` | Unity | No | Essential for the online services |
| `android.permission.VIBRATE` | **Our game** | No | Essential for haptics |
| `android.permission.POST_NOTIFICATIONS` | Mobile Notifications package | **Yes**, on Android 13 and above | Essential for the reminder |
| `android.permission.RECEIVE_BOOT_COMPLETED` | Mobile Notifications package | No | Useful, not essential |
| `com.eilondor.allaboard.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | `androidx.core` library | No | Internal, added automatically |

### `android.permission.INTERNET`

- **Added by:** Unity, in the `unityLibrary` manifest.
- **Why:** Unity Gaming Services: sign-in, Cloud Save, Remote Config and Analytics. The game can still be played offline, using the local save and the local config.
- **Approval:** not needed. It is a normal permission, granted when the game is installed.
- **Evidence:** merged manifest, line 19. The report says `ADDED from [:unityLibrary]`. It is line 3 of the manifest that Unity generated.

### `android.permission.VIBRATE`

- **Added by:** our own build script, `Assets/Editor/AddVibratePermission.cs`.
- **Why:** the phone vibrates when the player is hit, when an enemy sinks and when the player sinks. The game calls Android's `VibrationEffect` directly. Unity adds this permission by itself only when a script uses `Handheld.Vibrate`, so we have to add it.
- **Approval:** not needed. It is a normal permission. The player can turn vibration off in the game's settings.
- **Evidence:** merged manifest, line 35. The report says `ADDED from [:unityLibrary]`, because our script writes into Unity's manifest before the merge. In that file the permission is on line 33, after `</application>`, which is where our script adds it. The Milestone 6 build of 2026-12-09, made before the script existed, did not have this permission.

### `android.permission.POST_NOTIFICATIONS`

- **Added by:** the Mobile Notifications package (`com.unity.mobile.notifications` 2.5.0).
- **Why:** one local reminder that invites the player back to the game.
- **Approval:** yes, on Android 13 (API 33) and above. The game first shows its own question, "Want a reminder?", after the first finished level. The Android dialog appears only if the player taps Yes. If the player taps No, we do not ask again.
- **Evidence:** merged manifest, line 37. The report says `ADDED from [:unityLibrary:mobilenotifications.androidlib]`.

### `android.permission.RECEIVE_BOOT_COMPLETED`

- **Added by:** the Mobile Notifications package.
- **Why:** Android removes scheduled reminders when the phone restarts. With this permission the package can schedule our reminder again after a restart.
- **Approval:** not needed. It is a normal permission.
- **Could we remove it?** Probably. It belongs to the package setting "Reschedule Notifications on Device Restart", which is on in our project. Without it, a player who restarts the phone would not get the reminder. We keep it for that reason.
- **Evidence:** merged manifest, line 36. The report says `ADDED from [:unityLibrary:mobilenotifications.androidlib]`. The package's manifest also has a receiver for `BOOT_COMPLETED`.

### `com.eilondor.allaboard.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`

- **Added by:** the `androidx.core` library, version 1.9.0.
- **Why:** it stops other apps from sending messages to receivers that belong only to our app. It protects the game and gives no access to the player's data.
- **Approval:** not needed. It is a signature permission: only apps signed with our own key can hold it. The player never sees it.
- **Note:** it appears twice in the manifest, once as `<permission>` (the library defines it) and once as `<uses-permission>` (our app holds it).
- **Evidence:** merged manifest, lines 39-43. The report says `ADDED from [androidx.core:core:1.9.0]`. It was already in the Milestone 6 build, before we added notifications.

## What we checked

- **Return reminder:** its two permissions come from the Mobile Notifications package. Exact alarms are off, so there is no `SCHEDULE_EXACT_ALARM` permission.
- **Cloud services and analytics:** Authentication, Cloud Save, Remote Config and Analytics did not add any permission of their own. They use only `INTERNET`. Analytics sends nothing in a release build until there is a consent screen.
- **Haptics:** `VIBRATE` is in the final manifest, so the build script worked.
- **Unexpected permissions:** none.

## References

- [Permissions on Android](https://developer.android.com/training/permissions)
- [Notification runtime permission](https://developer.android.com/guide/topics/ui/notifiers/notification-permission)
