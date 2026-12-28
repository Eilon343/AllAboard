# All Aboard! - Android permissions

Every permission in the final Android manifest of the game: who added it, why we need it, and how we checked.

**Summary:** the game has twelve permissions. Five were there before the ads, and seven came with Google's ad SDK in Milestone 9. Only one, `POST_NOTIFICATIONS`, needs the player's approval, and the game asks for it only after the player taps Yes on our own reminder question. There is no access to location, camera, microphone, contacts or files. **New since the ads:** the ad SDK can read the phone's advertising ID.

## Build used for this document

| | |
|---|---|
| Date | 2026-12-25, 19:41 (Israel time) |
| Branch and commit | `feature/rewarded-ad`, `1ea8d46` (built from the same code just before the commit) |
| Build type | Development (Gradle `debug` variant), IL2CPP, ARM64. A release build with the ads was not checked yet |
| Android versions | minimum API 29 (Android 10), target API 36 |
| Merged manifest | `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/merged_manifests/debug/processDebugManifest/AndroidManifest.xml` |
| Merger report | `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/outputs/logs/manifest-merger-debug-report.txt` |

The build before the ads was a release build of 2026-12-23 (`feature/haptics-pause`, `c4bce6c`), with five permissions.

**Checked again on 2026-12-28:** a development build from a fresh clone of `fadf125`, on Dor's computer. Its merged manifest has the same twelve permissions, on the same lines.

`Library` is not in Git. To check again, make an Android build and open these two files.

## How the manifest is built

An Android app has one final `AndroidManifest.xml`, but several parts of the project write their own:

1. Unity creates a manifest for its main module, `unityLibrary`.
2. Our build script `AddVibratePermission.cs` edits that file before Gradle starts.
3. Each Android library, such as the Mobile Notifications package, `androidx.core` or Google's ad SDK, brings its own manifest.
4. Gradle merges all of them into the final manifest, and writes a report that names the source of every line.

This is why the final manifest contains permissions that we did not write ourselves. A library can also **remove** a permission that another library added: see `RECEIVE_BOOT_COMPLETED`.

## Permissions

| Permission | Added by | Player approval | Needed? |
|---|---|---|---|
| `android.permission.INTERNET` | Unity | No | Essential for the online services |
| `android.permission.VIBRATE` | **Our game** | No | Essential for haptics |
| `android.permission.POST_NOTIFICATIONS` | Mobile Notifications package | **Yes**, on Android 13 and above | Essential for the reminder |
| `android.permission.RECEIVE_BOOT_COMPLETED` | **Our game** (also the Mobile Notifications package) | No | Useful, not essential |
| `com.eilondor.allaboard.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | `androidx.core` library | No | Internal, added automatically |
| `android.permission.ACCESS_NETWORK_STATE` | Unity's manifest and the ad SDK | No | Came with the ads |
| `com.google.android.gms.permission.AD_ID` | **Ad SDK** | No | Came with the ads |
| `android.permission.ACCESS_ADSERVICES_AD_ID` | **Ad SDK** | No | Came with the ads |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | **Ad SDK** | No | Came with the ads |
| `android.permission.ACCESS_ADSERVICES_TOPICS` | **Ad SDK** | No | Came with the ads |
| `android.permission.WAKE_LOCK` | **Ad SDK** (its libraries) | No | Came with the ads |
| `android.permission.FOREGROUND_SERVICE` | **Ad SDK** (its libraries) | No | Came with the ads |

### `android.permission.INTERNET`

- **Added by:** Unity, in the `unityLibrary` manifest.
- **Why:** loading ads, and Unity Gaming Services: sign-in, Cloud Save, Remote Config and Analytics. The game can still be played offline, using the local save and the local config.
- **Approval:** not needed. It is a normal permission, granted when the game is installed.
- **Evidence:** merged manifest, line 19. The report says `ADDED from [:unityLibrary]`. It is line 3 of the manifest that Unity generated.

### `android.permission.VIBRATE`

- **Added by:** our own build script, `Assets/Editor/AddVibratePermission.cs`.
- **Why:** the phone vibrates when the player is hit, when an enemy sinks and when the player sinks. The game calls Android's `VibrationEffect` directly. Unity adds this permission by itself only when a script uses `Handheld.Vibrate`, so we have to add it.
- **Approval:** not needed. It is a normal permission. The player can turn vibration off in the game's settings.
- **Evidence:** merged manifest, line 36. The report says `ADDED from [:unityLibrary]`, because our script writes into Unity's manifest before the merge. The Milestone 6 build of 2026-12-09, made before the script existed, did not have this permission.

### `android.permission.POST_NOTIFICATIONS`

- **Added by:** the Mobile Notifications package (`com.unity.mobile.notifications` 2.5.0).
- **Why:** one local reminder that invites the player back to the game.
- **Approval:** yes, on Android 13 (API 33) and above. The game first shows its own question, "Want a reminder?", after the first finished level. The Android dialog appears only if the player taps Yes. If the player taps No, we do not ask again.
- **Evidence:** merged manifest, line 86. The report says `ADDED from [:unityLibrary:mobilenotifications.androidlib]`.

### `android.permission.RECEIVE_BOOT_COMPLETED`

- **Added by:** our own build script, `AddVibratePermission.cs`, since Milestone 9. The Mobile Notifications package also asks for it, but Google's ad SDK removes it: the manifest of `play-services-ads-api` 25.6.0 has this permission with `tools:node="remove"`. In our first build with ads it was gone, so the reminder would have been lost after a phone restart.
- **Why:** Android removes scheduled reminders when the phone restarts. With this permission the package can schedule our reminder again after a restart.
- **Approval:** not needed. It is a normal permission.
- **Could we remove it?** Probably. It belongs to the package setting "Reschedule Notifications on Device Restart", which is on in our project. Without it, a player who restarts the phone would not get the reminder. We keep it for that reason.
- **Evidence:** merged manifest, line 37. The report says `ADDED from [:unityLibrary]`, and lists the ad SDK's and the package's entries as `REJECTED`. On the phone the permission is granted. We have not restarted a phone to see the reminder come back. The package's manifest also has a receiver for `BOOT_COMPLETED`.

### `com.eilondor.allaboard.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`

- **Added by:** the `androidx.core` library, version 1.10.1 (1.9.0 before the ads).
- **Why:** it stops other apps from sending messages to receivers that belong only to our app. It protects the game and gives no access to the player's data.
- **Approval:** not needed. It is a signature permission: only apps signed with our own key can hold it. The player never sees it.
- **Note:** it appears twice in the manifest, once as `<permission>` (the library defines it) and once as `<uses-permission>` (our app holds it).
- **Evidence:** merged manifest, lines 81-85. The report says `ADDED from [androidx.core:core:1.10.1]`. It was already in the Milestone 6 build, before we added notifications.

## What Google's ad SDK added

Google Mobile Ads for Unity 11.8.0 (`play-services-ads` 25.6.0). We found these entries by comparing the merged manifest before and after the install. All of these permissions are granted at install, and the player sees no dialog.

### `android.permission.ACCESS_NETWORK_STATE`

- **Added by:** the report names `[:unityLibrary]` first, and the ad SDK (`play-services-ads-api` 25.6.0) asks for it too. It was not in our build before the ads.
- **What it allows:** checking whether the phone is connected, and how.
- **Evidence:** merged manifest, line 20.

### `com.google.android.gms.permission.AD_ID`

- **Added by:** `play-services-ads-api` 25.6.0.
- **What it allows:** reading the advertising ID, an ID that belongs to the phone and that the player can reset or delete in Android's settings. Ad networks use it to choose and measure ads.
- **For us:** our own code never reads it. Google's page lists it as data the SDK collects, and says the collection is optional. Before a store release we have to decide whether to keep it, ask for consent, and declare it in Google Play's Data safety form.
- **Evidence:** merged manifest, line 38.

### `android.permission.ACCESS_ADSERVICES_AD_ID`, `_ATTRIBUTION` and `_TOPICS`

- **Added by:** `play-services-ads-api` 25.6.0.
- **What they allow:** using Android's own ad services (Privacy Sandbox): the advertising ID, measuring whether an ad led to an action, and general topics of interest for choosing ads.
- **For us:** we never call them. Only the SDK can use them.
- **Evidence:** merged manifest, lines 39-41.

### `android.permission.WAKE_LOCK`

- **Added by:** `play-services-measurement-sdk-api` 20.1.2, a library that comes with the ad SDK. `androidx.work` asks for it too.
- **What it allows:** keeping the phone awake for a moment to finish background work.
- **Evidence:** merged manifest, line 78.

### `android.permission.FOREGROUND_SERVICE`

- **Added by:** `androidx.work:work-runtime` 2.7.0, a background work library that comes with the ad SDK.
- **What it allows:** running a service that shows a notification. Our game starts none.
- **Evidence:** merged manifest, line 79.

### Other entries

| Entry | Added by | What it is |
|---|---|---|
| `com.google.android.gms.ads.APPLICATION_ID` (`meta-data`) | the plugin, from our ad settings | The AdMob app ID. Ours is Google's sample ID. Without it the app crashes at launch |
| `com.google.unity.ads.UNITY_VERSION` (`meta-data`) | the plugin | The Unity version |
| `OPTIMIZE_INITIALIZATION`, `OPTIMIZE_AD_LOADING` (`meta-data`) | `play-services-ads-api` | Ad SDK settings, both on |
| `AdActivity` | `play-services-ads-api` | The full-screen window that shows the ad |
| `OutOfContextTestingActivity`, `NotificationHandlerActivity`, `AdService`, `MobileAdsInitProvider` | `play-services-ads-api` | Internal parts of the ad SDK |
| `<queries>`: web links, Custom Tabs, calendar, SMS, dialer | `play-services-ads-api` | Lets the SDK check which apps can open a link from an ad. It does not give access to messages, calls or the calendar |
| `<queries>`: `com.android.vending`, and `HsdpShimActivity` | `com.google.android.play:hsdp` 2.2.0 | The Google Play app |
| `GoogleApiActivity`, `com.google.android.gms.version` | Google Play services base libraries | Internal parts of Play services |
| `androidx.work.*` services and receivers, `InitializationProvider`, `MultiInstanceInvalidationService` | `androidx.work` 2.7.0, `androidx.room` 2.2.5 and other AndroidX libraries | Background work for the SDK |
| `android.ext.adservices`, `org.apache.http.legacy` (`uses-library`, not required) | `ads-adservices`, the plugin | Optional system libraries |

No activity from the ad SDK is open to other apps (`exported="false"`).

## What we checked

- **Return reminder:** its two permissions come from the Mobile Notifications package. Exact alarms are off, so there is no `SCHEDULE_EXACT_ALARM` permission.
- **Cloud services and analytics:** Authentication, Cloud Save, Remote Config and Analytics did not add any permission of their own. They use only `INTERNET`. Analytics sends nothing in a release build until there is a consent screen.
- **Haptics:** `VIBRATE` is in the final manifest, so the build script worked.
- **Ads:** seven new permissions, all from the ad SDK and its libraries. The ad ID in the manifest is Google's sample.
- **Unexpected:** the ad SDK removed `RECEIVE_BOOT_COMPLETED`, and we put it back.

## References

- [Permissions on Android](https://developer.android.com/training/permissions)
- [Google Mobile Ads SDK: data disclosure](https://developers.google.com/admob/android/privacy/play-data-disclosure)
- [Notification runtime permission](https://developer.android.com/guide/topics/ui/notifiers/notification-permission)
