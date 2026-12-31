# INTEGRATION.md — Google Mobile Ads

How the ad SDK got into All Aboard!, step by step, so that anyone can repeat it or check it.

## Versions

| | |
|---|---|
| Plugin | Google Mobile Ads for Unity, `com.google.ads.mobile` **11.8.0**, from OpenUPM |
| Installed with it | External Dependency Manager, `com.unity.external-dependency-manager` 2.1.1 |
| Android library | `com.google.android.gms:play-services-ads:25.6.0` |
| Unity | 6000.6.7f1 |
| Installed on | 2026-12-25, branch `feature/rewarded-ad` |
| Docs we used | [Quick start](https://developers.google.com/admob/unity/quick-start), [Rewarded ads](https://developers.google.com/admob/unity/rewarded), [Test ads](https://developers.google.com/admob/unity/test-ads) (read on 2026-12-25) |

**Test IDs only.** Both IDs in the repo are Google's samples: the app ID `ca-app-pub-3940256099942544~3347511713` and the rewarded unit `ca-app-pub-3940256099942544/5224354917`. We have no AdMob account. Never put a real ID in this repo.

## Steps we did

1. **Registry.** Edit → Project Settings → Package Manager → Scoped Registries: name `OpenUPM`, URL `https://package.openupm.com`, scope `com.google`.
2. **Plugin.** Window → Package Management → Package Manager → My Registries → Google Mobile Ads for Unity 11.8.0 → Install.
3. **App ID.** Assets → Google Mobile Ads → Settings, and paste the sample Android app ID. It is saved in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`.
4. **Commit** `manifest.json`, `packages-lock.json` and the files the plugin wrote: `Assets/GoogleMobileAds`, `Assets/Plugins/Android`, `Assets/StreamingAssets/GoogleMobileAds` and the resolver files in `ProjectSettings`.
5. **Service.** `IAdsService` with two classes. `AdMobAdsService` is the only file with a Google `using`; `DummyAdsService` pretends to show an ad in the Editor. Bootstrap picks one in `StartAds()`.
6. **Placement.** A "Watch ad" button on the result screen. Why there: [`DECISIONS.md`](DECISIONS.md) (2026-12-25).
7. **Manifest.** We read the merged manifest and updated [`PERMISSIONS.md`](PERMISSIONS.md).

Our Android levels (minimum 29, target 36) already pass what the plugin needs (24 and 35), so we changed no Player Settings.

## Steps the docs did not mention

- **The settings folder is not there after the install.** `Assets/GoogleMobileAds` is created the first time you open Assets → Google Mobile Ads → Settings.
- **The SDK took a permission away from us.** The manifest of `play-services-ads-api` 25.6.0 removes `RECEIVE_BOOT_COMPLETED` from the other libraries' manifests. Our reminder needs it after a phone restart. We found it by comparing the merged manifest before and after the install, and `AddVibratePermission.cs` now puts it back.
- **An ad did not open over the lock screen.** The first time we tapped Watch ad on the phone, nothing happened. The log showed that the game had been started on top of the lock screen, and that the SDK treated it as an app in the background. With the phone unlocked the ad opened. We think this was the cause, but we did not repeat the failure on purpose. The game now writes a warning with Google's reason when an ad does not open.

## What a tutorial got wrong

**The mistake:** the load code we started from, on the lesson slides, loads one ad and keeps it until the player taps. It never checks how old the ad is. A run takes minutes, but a player can leave the game open for much longer, and then the button would offer an ad that is no longer valid.

**The doc line that fixed it:** "ads expire after an hour" ([Rewarded ads](https://developers.google.com/admob/unity/rewarded), section "Load the rewarded ad").

**What we changed:** `AdMobAdsService` remembers when each ad was loaded and loads a new one after 55 minutes (`AdLifetimeMinutes`).

## How to check it on another computer

1. Clone the repo and open it in Unity 6000.6.7f1. The first resolve and the first build need the internet.
2. Build And Run on an **unlocked** Android phone. Use a development build, which has the debug WIN button.
3. Press PLAY, then WIN, then **Watch ad**. Watch to the end: the coins of the run are added once.
4. If the build says a Google class was not found: Assets → External Dependency Manager → Android Resolver → Force Resolve, and build again.

## What we tested

| Check | Result |
|---|---|
| Editor, dummy ad: paid once, only after the ad, off when no ad is ready | Passed (2026-12-25) |
| Phone: the ad opens, the coins are paid once, the next ad loads | Passed (2026-12-25) |
| Phone (Dor, 2026-12-28): a full run paid 65 more coins once (393 to 458), and the next ad was ready in a later run | Passed |
| Phone (Dor, 2026-12-28): leaving the game twice during an ad and coming back, paid once (478 to 498), and the coins were still there after a restart | Passed |
| Phone: closing the ad before the reward pays nothing | Not tested yet. In our test ads the X appeared only with "Reward granted" |
| Phone (Dor, 2026-12-28): opened in airplane mode, the button stays grey and taps do nothing. The run bonus is still paid. Back online, the button turned on without a restart | Passed |
| Phone (Dor, 2026-12-28): the game was closed from the recent apps after "Reward granted", before closing the ad | The 20 coins of the ad were **not** paid. Known limit: Unity is paused during the ad, so the reward waits until the ad closes |
| Clean pull and build on a second computer | Passed (2026-12-28): fresh clone of `fadf125` on Dor's Windows PC, Unity 6000.6.7f1, development build, installed and opened on a Samsung SM-S936B |
