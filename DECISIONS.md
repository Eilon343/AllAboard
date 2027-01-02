# Decision log
### - Dor && Eilon -

A few decisions we made while putting together the first version of **All Aboard!**. We're keeping this log short and adding to it as we actually make choices.

## 2027-01-02 — Game feel: the wake, hits, misses and sinking

**Problem:** the fights worked but felt flat. A ball that hit and a ball that missed looked almost the same, a sunk ship only faded away, and the ships did not seem to touch the water.

**Options for the wake:** a white line behind the ship / foam particles / a trail that bends the sea itself.

**Chose:**
- **The wake bends the sea.** A Trail Renderer with our own shader, which draws the sea tile again, slightly moved, with two soft lines. Our first version was a white ribbon and looked bad; the second was too strong, so this is the calm one.
- **Every ball says what it did.** Wood chips and a knock on a hit, a ring, drops and a quieter splash on a miss. One set of particle systems on `CannonBallPool` serves all the balls.
- **Sinking is a moment.** Planks, rings, a crack and a slow turn, and the camera stays on the ship for 1.6 seconds.
- **The compass shows an enemy.** A skull in the middle of the needle.
- **No slow motion.** It would share `Time.timeScale` with the pause menu and the cards, and the sinking already felt complete.

**Why:** the player should read the fight without looking at numbers.

**Status:** tested in the Editor. The wake, the compass and the hit and miss effects were also checked on a phone by Eilon. Not checked on a phone yet: the three new sounds, the sinking effect and the camera that stays on the sunk ship. Before a store release, confirm that the ElevenLabs plan allows commercial use.

**AI:** Claude wrote the wake shader, built the sinking particles and the splash sprites, cut the sounds and wrote the tests and this entry. Eilon wrote the game code, built the other particles, made the skull and the sounds with AI tools, did the wiring and chose the look.

**Who:** Eilon.

## 2026-12-25 — The rewarded ad: double the coins of the run

**Problem:** Milestone 9 asks for one rewarded ad that pays coins. The player should choose it, and it must not get in the way of a run that lasts one to three minutes.

**Options:** double the coins after a run / watch an ad for a Continue / an ad on Home for a fixed number of coins.

**Chose:**
- **Where.** A "Watch ad" button on the result screen, after Victory and after Defeat. The button says how many coins it adds.
- **How much.** The coins of the run once more: `adCoinMultiplier` (2) in `EconomyConfig`. A full run pays 65, and 130 with the ad.
- **Once per run,** also when the player continues and the run ends again. A run that earned nothing offers no ad.
- **When it pays.** Only in Google's reward callback, never on the tap. The button is off until an ad is ready.
- **One door to Google.** `IAdsService`, with `AdMobAdsService` on Android and `DummyAdsService` in the Editor. Google's test IDs only.
- **The reminder's permission stays.** Google's SDK removes `RECEIVE_BOOT_COMPLETED` from the merged manifest, so our build script adds it back.

**Why:** the run is over, so the ad interrupts nothing, and the player knows exactly what they get. The reward grows with how well they played. Continue already costs 50 coins, and a free one for an ad would take away the main reason to save coins during a run. After a defeat the extra coins can even pay for that Continue.

**Status:** tested in the Editor with the dummy ad, and on an Android phone with Google's test ad: it opens, pays once, and the next ad loads. Airplane mode passed on 2026-12-28. Not tested yet: closing the ad before the reward, and the reminder after a phone restart. Before a store release we need a consent screen and our own AdMob IDs.

**AI:** Claude presented the common ways to do it, wrote the tests and the debug WIN and LOSE buttons, and wrote this entry. We wrote the code, chose what to do, and tested it ourselves on a phone.

**Who:** Eilon and Dor, together.

## 2026-12-25 — The run: five waves, coins for every ship, one Continue

**Problem:** a level was one fight against one ship. We wanted a run of a few minutes with fight after fight and a ship that gets stronger, a reason to keep going after a defeat, and coins the player notices.

**Options:** for the fights: one ship with more HP / several ships at once / waves with one ship at a time. For coins: at the end of the run / per finished wave / per sunk ship. For a defeat: back to Home / Continue for coins. For permanent damage and reload upgrades: now / later, as part of a bigger system.

**Chose:**
- **Waves.** Five waves, nine ships, one at a time, the last one a Warship. The enemy appears outside the view, ahead of the player, and hunts. There is no escape. Waves and enemy types are assets (`RunConfig`, `EnemyType`), so a new wave needs no code.
- **Boosters.** Between waves the game stops and offers three different cards out of Repair, Damage, Reload, Speed and Range. They last for this run and add up.
- **Coins per ship.** Every sunk ship pays `plunderReward` (5) at once and winning the run adds `coinsPerLevel` (20): 65 for a full run. This replaces the per-wave pay of 2026-12-24; the numbers stay. The coins fly from the ship to the counter.
- **Continue.** Once per run, for `continuePrice` (50): full HP, the same wave from its first ship, boosters kept. The repeated ships pay again, but that is at most 10 coins, less than the price.
- **HP** carries over between waves and is full at the start of every run.
- **Aim and camera.** The player's broadside fires only when the aimed shot can hit, and the camera stays on the player when the two ships do not fit on screen.
- **Permanent damage and reload upgrades are postponed.** They will be designed later as one bigger, more organized system.

**Why:** one enemy at a time is readable on a small screen and keeps the dodging fair. Paying per ship rewards every win at the moment it happens, and it is saved at once, so quitting or sinking never takes it back. Only one Continue means a run still ends.

**Status:** tested in the Editor with the Unity CLI (waves, boosters, coins, Continue, both ships sinking together, music). Not yet tested on a phone. The Analytics Lab still expects one enemy per level and has to be updated.

**AI:** Claude laid out the options, wrote the plan and the tests, explained the code, edited some of the scripts and the Level UI, and wrote this entry. I typed most of the code and did most of the wiring. The choices are mine.

**Who:** Eilon. Dor chose the coin numbers.

## 2026-12-24 — Run rewards: every finished wave pays

**Changed on 2026-12-25:** coins are now paid for every sunk ship, not for every finished wave. The numbers are the same.

**Problem:** since the waves came in, a run paid nothing: the result showed +0 coins, even after winning all five waves.

**Options:** pay everything at the end of the run / pay for every ship that sinks / pay when a wave is finished.

**Chose:** pay when a wave is finished: `plunderReward` for each of its ships, saved at once. Finishing the whole run adds `coinsPerLevel`. With today's numbers (5 and 20) a full run pays 65 coins. No new numbers: both already come from `EconomyConfig` and Remote Config.

**Why:** the player keeps what they earned when they quit or sink later, and an unfinished wave pays nothing. Because the coins are saved when the wave ends, quitting has nothing to pay and cannot pay twice.

**Status:** checked with a small simulation of whole runs. Not yet tested on a phone. The numbers still need Eilon's agreement.

**AI:** Claude wrote the code and this entry. The rule is mine.

**Who:** Dor.

## 2026-12-23 — Haptics: a native call, three moments, VIBRATE added at build time

**Problem:** Milestone 8 asks for vibration through a native Android call, on at least three moments, with a way to turn it off. Unity's `Handheld.Vibrate` has one fixed buzz with no length or strength. Unity also adds `android.permission.VIBRATE` only when a script calls `Handheld.Vibrate`. A JNI call does not count, so without the permission Android throws a `SecurityException`.

**Options:** for the call: `Handheld.Vibrate` / Android's `Vibrator` with `VibrationEffect` through `AndroidJavaObject`. For the permission: a dummy `Handheld.Vibrate` call that never runs / our own `AndroidManifest.xml` in `Plugins/Android` / a build step that adds the permission to the generated Gradle manifest. For the moments: every hit of both ships / player hit, enemy sunk, player sunk.

**Chose:**
- **The native call.** `AndroidHapticsService` gets the `vibrator` system service once and plays `VibrationEffect.createWaveform(timings, amplitudes, -1)`. Our minimum is API 29 and `VibrationEffect` exists from API 26, so no fallback. If anything fails, the game goes on without vibration. `DebugHapticsService` writes "Haptics (local)" to the Console in the Editor.
- **Three moments** (`HapticType`, played by `CombatHaptics`): player hit (short and light, at most one every 0.2 s because one volley lands almost at once), enemy sunk (two rising beats, a reward) and player sunk (a long rumble that fades, a loss). The sinking hit plays only the sinking vibration.
- **The setting.** `VibrationOn` in `SettingsService` (key `settings.vibrationOn`, on by default). Both services check it before every vibration. The toggle sits next to Sound.
- **The permission.** `AddVibratePermission` (an `IPostGenerateGradleAndroidProject` step, like `DisableAndroidBackup`) adds VIBRATE to the generated manifest. Player Settings and `Plugins/Android` stay unchanged.
- **Tuning.** A Haptics Lab (sliders, Editor and development builds only) tunes each pattern on a real phone; the copied values go into `HapticPattern`.

**Why:** the native call lets each moment feel different: a hit is light, a win is a reward, a loss is heavy. Enemy hits do not vibrate, because the player feels what happens to their own ship and a vibration on every cannonball would be noise. The build step makes the permission visible in one small script, needs no dead code, and does not touch a manifest that Unity and the packages also write.

**Status:** built and tested in the Editor (Console lines for each moment, none with Vibration off, the toggle saves). Confirmed on an Android phone (2026-12-23): the three moments vibrate, and nothing vibrates with Vibration off, also after a restart. The pattern values are the first ones; fine tuning comes later.

**AI:** Claude wired the scenes with temporary Editor scripts, checked the scene diffs and wrote this entry. The scripts from our handoff folder were copied unchanged. The choices are mine.

**Who:** Dor.

## 2026-12-23 — Pause menu, quit question and shared settings

**Problem:** coming back to the game during a fight must not cost the player the fight, and the player needs a way to pause, change sound and vibration, and leave a level on purpose. Leaving mid-fight loses the fight, so it should not happen by one accidental tap.

**Options:** for pausing: only when the app leaves the screen / also a MENU button in the HUD. For quitting: a Quit button that goes Home at once / a question first. For settings in the pause menu: none / a copy of the Settings rows / one shared prefab / the whole Settings screen, account included.

**Chose:**
- **Pause.** `PauseScreenUI` opens the pause screen when the app leaves the screen (`OnApplicationPause`), so it is already there on return, and from `BTN_Menu`. It sets `Time.timeScale` to 0 and resets it on every exit from Level. Every level timer uses game time (`Time.time`, `Time.timeSinceLevelLoad`, `Time.deltaTime`), so reloads, the broadside warning and the enemy's manoeuvres freeze too.
- **Quit question.** QUIT asks "ARRRRE YOU SURE YOU WANT TO QUIT, PIRATE? This fight will be lost." NO returns to the menu, YES goes Home. After a win or loss MENU goes straight Home, because there is nothing left to lose.
- **Shared settings.** The sound and vibration rows are one prefab, `PNL_GameSettings`, used by Home's Settings and by the pause menu. Both use the same toggles and the same save keys, so a change in one shows in the other.
- **Account and developer panels stay out of the pause menu.** Sign-in and log-out go through `AccountTransition`, which swaps the save and works from Home. Doing it mid-fight would change the coins and HP under a running level. The developer panel is information for us, not the player.

**Why:** pausing on the way out is what keeps a phone call from costing a fight. A question costs one tap and protects the player from losing a fight by mistake. One prefab means one place to change the settings rows, so the two screens cannot drift apart.

**Status:** built and tested in the Editor (MENU, SETTINGS, BACK, QUIT, NO, YES, a new level after quitting is not frozen, MENU after a result goes Home, the same values in Home and Pause, Check References clean on both scenes). Confirmed on an Android phone (2026-12-23): leaving during a fight and returning shows PAUSED, the enemy is frozen, and RESUME works.

**AI:** Claude wired the scenes with temporary Editor scripts (deleted after use), checked the scene diffs and wrote this entry. The choices are mine.

**Who:** Dor.

## 2026-12-21 — Return reminder: when we ask, and the reminder rule

**Problem:** Milestone 8 adds a local notification that brings the player back. Since Android 13 a game needs the player's permission to show notifications. If the system dialog appears at launch, before the player knows the game, most players refuse it.

**Options:** for when to ask: at launch / when back on Home after the first finished level / after the first upgrade / after the third level. For the delay: 8 h / 24 h / 48 h. If the player says No: never ask again / ask once more later.

**Chose:**
- **When we ask.** Our own "Want a reminder?" popup appears when the player is back on Home after their first finished level. The Android permission dialog appears only after the player taps Yes. Never at launch.
- **If the player says No,** we save the answer and never ask again, and no reminder is scheduled.
- **When it fires.** One reminder is scheduled when the player leaves the game, 24 hours later. If that time falls outside awake hours (10:00–21:00 on the phone's clock), it moves to the next 10:00.
- **How often.** At most one reminder is waiting at a time. Coming back to the game cancels it, and leaving again schedules a new one.
- **Text.** Title: "Ships on the horizon!" Body: "Your crew is ready, Captain. Set sail and claim your plunder."

**Why:** after one finished level the player has seen the game and has a reason to come back, so a Yes means something. Our own question first explains why we ask, and a No to our popup keeps the system dialog unused. One reminder a day, only in awake hours, brings players back without being annoying or waking anyone up.

**Status:** built (`IReminderService`, `ReminderPromptUI`, `ReminderScheduler`, `ReminderRule`). The time rule has edit-mode tests. Tested in Play on the `automated-test` profile, and on a Samsung Galaxy: our popup, then the Android permission dialog, then the notification, with a temporary 2-minute delay for the test.

**AI:** Claude suggested the options and wrote this entry. The choices are mine.

**Who:** Eilon.

## 2026-12-18 — Combat V2: a fair 1-v-1 fight

**Problem:** in Combat V1 a fight could be won without steering, and the enemy almost never hit. Its broadsides fired with no aim assist at where the player was, the ships were slow (top speed 1.85) and the player's hit circle was wide, so a fight had a "magic path" and nothing to dodge.

**Options:** for the enemy: aim better and warn before each volley / chase harder / both, with set manoeuvres. For the camera: zoom out more / frame the part of the screen the HUD and wheel leave free. For hit feel: damage numbers, screen shake, haptics, sound.

**Chose:**
- **The enemy aims and warns.** It leads its shot with 25° aim assist and its broadside blinks for 0.6 s first (`BroadsideWarning`). The aim is locked when the warning starts, so steering away during the warning dodges the volley. It switches between Orbit, Cross and Pull back every 3–6 s, never the same twice in a row (`EnemyPilot`).
- **Faster ships, fairer hits.** The player's top speed is 3, the enemy's 2.6. Both have capsule colliders that match the hull, not a wide circle. Enemy HP is 160, so a fight lasts about 20–40 s.
- **Camera.** Size 6.5. In a fight it zooms out until both ships fit in the free area between the top HUD and the wheel. While escaping it follows the player, and the compass shows the enemy.
- **Compass.** A fixed HUD compass whose needle points at the nearest ship that still matters (`CompassTarget`, `CompassUI`). No distance text.
- **Hit feedback.** `ShipCombatant.Damaged` reports the HP each hit took. Damage numbers (pooled), a short screen shake on player hits and the hull flash all listen to it.
- **Every encounter is a fight.** The Friendly/Aggressive toggle is removed from Level. The Friendly popup code stays in `EncounterShip` behind a `_friendly` flag that is off.
- **Put off:** haptics and sound effects.

**Why:** the player must steer and dodge to win: a fight with no steering now ends in a loss, a badly damaged ship, or an escape with no reward. A warning gives the player a fair moment to react on a small screen. One event for "this ship was hit" replaced three copies of the same "remember HP and compare" code, and it no longer breaks when the player's `ShipHealth` survives a scene change. We are polishing one system fully before adding more, so the toggle came out for now.

**Status:** tested in the Editor with the Unity CLI (enemy accuracy with and without assist, warning edge cases, manoeuvre switching, fight length, camera framing, compass from 8 directions, damage numbers pool, shake, Home round trip; console clean). Not yet tested on a phone.

**AI:** Claude laid out the options, wrote the design and plan, explained each change, ran the Editor checks and fixed scripts when I asked. I wrote most of the code and did the Editor work. The compass, health bar and enemy ship art were generated by me with Nano Banana (see `CREDITS.md`).

**Who:** Eilon.

## 2026-12-16 - Analytics Lab: automated runs on their own profile

**Problem:** checking seven events by hand after every change is slow, and repeated test runs would change our own coins, Cloud Save and analytics history.

**Decision:** an Editor window plays the real scenes through the real buttons and wheel, then compares each event with the save, the config and the fight result. It never sends an event itself.

**Isolation:** for one Play, Bootstrap signs in under the Authentication profile `automated-test`. That gives a separate player and Cloud Save, a prefix on the local save keys, and `automated-test` as the analytics `userID`. The batch stops if any of these is not in place or if our own save changes.

**Limits:** Defeat sinks the player with `ShipCombatant.TakeHit` (what a cannonball calls) instead of waiting to lose. The SDK does not report upload results, so Event Browser is still the proof that events arrived.

**Who:** Dor. **AI assistance:** Claude wrote the tool; testing is Dor's.

## 2026-12-16 - Analytics behind an interface, consent only in development

**Decision:** screens send events through `IAnalyticsService`. `UgsAnalytics` sends to UGS; `DebugAnalytics` only logs, and is used when UGS did not initialize. If UGS comes up later in the session, Bootstrap switches to `UgsAnalytics`.

**Consent:** Bootstrap grants `AnalyticsIntent` only in the Editor and development builds. A release build leaves it unspecified, so it collects nothing until a real consent screen exists. Phone tests for Event Browser therefore need a **Development Build**.

**Friendly is not instrumented:** it is being removed. A Friendly win sends no `coins_earned`, and going Home after a Friendly result is not a `level_quit`.

**Who:** Eilon (event plan) and Dor (implementation). **AI assistance:** Claude wrote the event plan draft and the code; testing is Dor's.

## 2026-12-16 - Game Override: coins per level 20 vs 40

**Key:** `coins_per_level` (Remote Config, `development`). The game already reads it in `UgsConfigService`; it is the stage reward for winning an encounter.

**Values and who gets them:** Game Override "Coins per level 20 vs 40". Targeting JEXL `true` (all players), rollout 50%, so half the players get **40** and the other half keep the Remote Config default **20** (also the `EconomyConfig.asset` default). Started 2026-12-16 19:06 UTC, no end date, priority Medium. Plain override, not an A/B test with significance tracking: a class game will never have enough players for it.

**Why:** the first upgrade costs 150 (`upgrade_base_cost`). With 20 coins per level plus 5 plunder, a win is worth 25, so the first upgrade comes after 6 wins. With 40 it is worth 45, so after 4 wins. Upgrades are the meta loop that should bring players back; if the first one comes too late, players may stop before they ever see it.

**Hypothesis:** if `coins_per_level` goes from 20 to 40, more players reach their first upgrade, because it comes after 4 wins instead of 6.

**Number to watch (goal):** the share of players who reach `upgrade_bought` after `level_started`, split by `config_assigned.coins_per_level` (20 or 40; the last step of the funnel in `EVENTS.md`).

**Guard number (must not drop):** `level_started` per player. Faster upgrades must not mean players run out of reasons to play: if the 40 group starts fewer runs than the 20 group, the extra coins are hurting the loop.

**How the group is recorded:** after a fresh Remote Config fetch, Bootstrap sends `config_assigned` with `assignment_id` (`RuntimeConfig.assignmentId`) and the `coins_per_level` the player received. It is not sent when the game falls back to local defaults (offline or timeout), so those sessions are not counted in either group. Per the Unity docs, a player keeps the same rollout result across sessions while the override is enabled; a new anonymous player (reinstall) is assigned again.

**Decision rule:** decide only after the data is in, not on the first day one group looks ahead. With our handful of test devices the numbers will not be significant; the goal here is the flow. If 40 wins on the goal and the guard holds, make 40 the Remote Config default and end the override.

**Correction:** compare the groups by `config_assigned.coins_per_level` (20 or 40). The SDK describes `assignmentId` as a unique ID generated for the assignment, so it does not name a group. Event Browser confirms it: the same device sent three different `assignment_id` values in a few minutes, all with `coins_per_level` 40.

**Status (2026-12-16):** override enabled in the dashboard. `config_assigned` arrives as a valid event in Event Browser with an `assignment_id` and `coins_per_level` 40, and a win paid 45 coins (40 + 5 plunder), so the override value reaches the game. Every run so far landed in the 40 group; a device in the 20 group (for example after a reinstall) is still to be seen.

**Who:** Eilon and Dor. **AI assistance:** Claude proposed the values and the guard number and set up the override in the dashboard with Eilon.

## 2026-12-09 - Android Auto Backup off

**Problem (seen on device):** after uninstalling and reinstalling, the game started as an old guest with 47 coins and HP level 4 instead of an empty guest. Android Auto Backup (on by default) had restored old PlayerPrefs, including an old UGS session. Sign-in is only offered to an empty guest, so the reinstalled game showed only Create Account and the reinstall recovery flow could not start.

**Chose:** turn Auto Backup off with `android:allowBackup="false"`. `Assets/Editor/DisableAndroidBackup.cs` (`IPostGenerateGradleAndroidProject`) adds it to the generated `unityLibrary` manifest on every Android build, so Player Settings and the manifest templates stay untouched.

**Why:** progress lives in Cloud Save and is restored by signing in, so a device backup is not needed. A restored stale session makes "reinstall" ambiguous and can bring back an old guest's progress.

**Status:** compiles in the Editor. Pending: rebuild, check the build log for `DisableAndroidBackup`, then uninstall and reinstall on the device and confirm the game starts as an empty guest with Sign In visible.

**Note:** the `d3d12: Attempting to bind a NULL or empty texture` errors in the Editor Console are not related to these changes. They appeared after the Android build: the TextMesh Pro fallback font is dynamic with "Clear Dynamic Data on Build", so its atlas texture is emptied by the build. Editor only; restarting the Editor clears them.

**Who:** Dor. **Related Jira:** SCRUM-19 (M6-5, M6-14). **AI assistance:** Claude found the cause in the screen recording and wrote the build script.

## 2026-12-09 - Save safety and offline reconnect

Three fixes to the known limitations of the account transitions entry below. They keep its rules (sign-in only from an empty guest, local progress cleared on every identity change) and the conflict policy.

### 1. Never play on an account that did not load

**Problem:** if the Cloud Save load failed right after a successful username/password sign-in, the game went on with the cleared (empty) local save. The next reward marked it dirty, and the next push overwrote the account's real progress.

**Fix:** `ISaveService.LoadAsync()` now returns `Task<bool>`: true when the device holds the signed-in player's progress, false when offline or the load failed. When it is false after a sign-in, `AccountTransition` signs out, starts a new empty guest and the sign-in panel shows the error. Nothing is lost: sign-in is only offered to an empty guest. Sign-in also waits for a push already in flight before clearing the local save.

### 2. The dirty flag is cleared only after the server confirms

**Problem:** `save.dirty` was cleared before the upload. If Android killed the app during the upload, the next start was not dirty and the older cloud record overwrote the device.

**Fix:** the flag stays set during the upload and is cleared only after Cloud Save confirms it, and only if no synced key changed meanwhile (`_changedDuringPush`). A failed or interrupted push is retried at the next checkpoint.

### 3. Sync when back online, without a restart

**Problem:** a game started offline stayed signed out until the next launch.

**Fix:** `Bootstrap.SyncAsync()` runs at checkpoints: back to Home (`ScreenFlow.Home`) and back from the background (`OnApplicationPause(false)`). Signed in: push. Signed out: try `Auth.StartAsync()` again, at most every 30 seconds, then `Save.LoadAsync()`. Offline changes are dirty, so the device wins and they are pushed. The cached session is resumed, so it is the same player who owns the progress on the device. Remote Config is not fetched again; a session that started offline keeps the local defaults until the next launch.

### Verification

- Unity compilation: no errors.
- 18 edit-mode tests (`Assets/Scripts/Tests/EditMode`) passed in the Unity Test Runner: CloudSaveService local behaviour while signed out (dirty flag, failed load, offline push, clearing progress keeps device preferences) and Remote Config validation and fallback (including that `EconomyConfig.asset` is not modified).
- Manual Editor test by Dor: create account, log out, sign in, log out and sign in again with a second account; the right progress was shown each time.
- Pending: airplane mode and reconnect on a physical Android device, reinstall recovery.

**Who:** Dor. Eilon to review: the fixes touch `CloudSaveService`, `AccountTransition` and `Bootstrap`.

**Related Jira:** SCRUM-19 (M6-8, M6-9).

**AI assistance:** Claude found the three issues in a source review, wrote the fixes and the edit-mode tests, and ran the tests in Dor's Unity Editor. Dor tested the account flow manually.

## 2026-12-09 - Remote Config with ScriptableObject defaults

**Options:** Change the values inside the EconomyConfig asset at runtime / wrap the existing `IConfigService` and hand out a runtime copy / read Remote Config directly from gameplay scripts.

**Chose:** `UgsConfigService : IConfigService` in `Assets/Scripts/Services`. It starts with the Bootstrap ScriptableObjects (`EconomyConfig`, `CombatConfig`) as the active config, so the game works offline from the first frame. After sign-in and the Cloud Save load, Bootstrap calls `FetchAsync` once. On success it creates a runtime copy of `EconomyConfig` (`Object.Instantiate`) and sets three fields on the copy:
- `coins_per_level` → `coinsPerLevel` (0-1000)
- `upgrade_base_cost` → `upgradeBaseCost` (1-100000)
- `plunder_reward` → `plunderReward` (0-1000)

**Init order:** local config defaults → Auth → Cloud Save load → Remote Config fetch → Settings → PlayerHealth → Home. PlayerHealth comes after the fetch, so max HP uses the final config.

**Fallback policy:** the local ScriptableObject values stay active, and `Source` reports `Local SO`, when:
- the player is not signed in;
- the request fails or takes longer than 3 seconds (a late answer is ignored);
- the SDK answers with cached or default values instead of a fresh remote response;
- any of the three keys is missing, not an integer or outside its range (all three or none).

Only a fresh, valid response sets `Source` to `Remote`, shown in Settings as `Config: Remote`. Combat tuning stays local. Values are fetched once per app start; a dashboard change takes effect after a restart.

**Why:** Gameplay already reads every number through `Services.Config.Economy` (`CombatEncounter`, `EncounterShip`, `UpgradeButton`, `Bootstrap`, `AccountTransition`), so nothing outside Services and Bootstrap changes. The assets on disk are never modified, so the economy sheet and git stay the source of the defaults. Ignoring cached values keeps the reported source honest for this milestone.

**Assembly reference:** `Services.asmdef` now references `Unity.Services.RemoteConfig` (from `com.unity.remote-config-runtime` 4.0.4, installed by `com.unity.remote-config` 4.3.1). SDK calls stay inside the Services assembly.

**Status:** Implemented. Unity compilation and runtime tests (online `Config: Remote`, a changed value affecting gameplay after restart, offline defaults, asset unchanged) are pending.

**Who:** Dor. Bootstrap change coordinated with Eilon.

**Related Jira:** SCRUM-19 / M6-10.

**AI assistance:** Claude read the installed SDK source to confirm the API and its failure behaviour, and wrote the implementation for review.

## 2026-12-09 - Account transitions and cloud save conflict policy

### Account transitions

- Account creation links credentials to the existing anonymous player.
- Sign-in to an existing account is currently restricted to guests without coins or HP upgrades.
- Registered players can log out after their pending progress has been successfully synchronized.
- Local gameplay progress is cleared when changing player identity.
- Device preferences, including sound settings, are preserved.

### Cloud save conflict policy

- Progress is synchronized as a complete record.
- Local progress wins when unsynchronized local changes exist.
- Cloud progress wins when no unsynchronized local changes exist.
- The current implementation uses last-write-wins for competing cloud writes.
- Multi-device offline progress merging is not supported.

### Verification

Account creation, logout, invalid credentials, sign-in and progress restoration were tested successfully in the Unity Editor.

### Known limitations

- ~~Failed cloud loading after successful authentication requires additional protection.~~ Resolved: see "Save safety and offline reconnect".
- ~~Dirty flags must remain reliable until server acknowledgment.~~ Resolved: see "Save safety and offline reconnect".
- ~~Offline reconnection requires further validation and implementation.~~ Implemented: see "Save safety and offline reconnect". Device validation pending.
- An intermittent logout failure was observed after changing the Device Simulator scale.
- Physical Android testing and reinstall recovery remain pending.

**Who:** Dor and Eilon.

**Related Jira:** SCRUM-19.

**AI assistance:** ChatGPT and Claude assisted with architecture, implementation guidance and source review.

## 2026-12-09 - Authentication checkpoint and account state management

### Verified implementation

- Enabled Unity Username & Password authentication.
- Successfully linked credentials to an existing anonymous player.
- Preserved the original Player ID and cloud progress.
- Displayed the authenticated username in Settings.
- Reused the Settings design for the shared Authentication panel.
- Verified development environment initialization and Cloud Save loading.

### Decisions

- Use Unity Authentication instead of Google Sign-In for Milestone 6.
- Keep authentication and save responsibilities separated.
- Reuse one authentication panel for registration and sign-in.
- Use uGUI components consistently for Canvas-based UI.
- Registered accounts display Log Out instead of Create Account and hide Sign In.
- Keep logout disabled until safe account switching is implemented.
- Preserve responsive layouts and SafeAreaPanel anchoring.

### Known limitations and technical debt

- Explicit username/password sign-in and safe logout are pending.
- Account-scoped local saves and conflict handling require integration review.
- Guest and unavailable account information must be distinguished.
- Player ID alignment requires improvement.
- Physical device and keyboard testing are pending.
- Investigate the previously observed destroyed Image exception during scene transitions.
- Sound toggle synchronization currently uses a temporary polling approach.
- Remote Config is not yet integrated.

### Status

Authentication registration checkpoint verified. Full account recovery and milestone acceptance testing remain pending.

Related Jira: SCRUM-19.

### Deferred systems

Preserve existing design and implementation plans for sound, water, anchor, wind, sails, compass, modular ships, UI atlas and performance improvements.


## 2026-12-09 - Authentication UI architecture

**Decision:** Use one reusable authentication panel for account creation and sign-in, based on the existing Settings UI, reusing its wooden frame, buttons, layout conventions and visual assets.

**Architecture:** Authentication buttons → AccountScreenUI → IAuthService → UgsAuthService → Unity Authentication SDK.

Cloud progress synchronization remains the responsibility of ISaveService and CloudSaveService, coordinated with authentication when the active player changes.

**Rationale:** Avoid duplicate UI implementations and assets; maintain visual consistency; keep SDK calls outside UI components; preserve anonymous player progress when linking credentials; prevent mixing progress between accounts.

**Implementation requirements:**
- Shared username and password form with Create Account and Sign In modes.
- Password visibility control, loading state and readable validation errors.
- Safe account switching and progress restoration.
- No password storage or logging.
- Responsive anchors under SafeAreaPanel, with nested layout groups and device testing.

**Status:** Dor approved the architecture and created the panel foundation. Backend integration and runtime validation pending.

**Who:** Dor. Eilon integration review pending.

## 2026-12-08 - Settings UI and sound synchronization

**Chose:** Reuse existing wooden UI sprites and a shared SettingsService for both sound controls. Keep Settings Content offsets Left 90, Right 90, Top 240, Bottom 110. Display Player ID and developer diagnostics from service data.

**Temporary implementation:** SoundToggleUI polls the shared sound state and refreshes only when it changes. An initial event-based UI implementation caused a runtime exception and was reverted. The cause has not been established.

**Deferred:** Lifecycle-safe event subscriptions, wheel animation, atlas optimization and remaining cosmetic polish. Settings changes were pushed for review according to Dor; clean-checkout validation remains pending.

**Who:** Dor.

## 2026-12-06 — Cloud Save: local first, pushed at checkpoints

**Options:** Make `ISaveService` async everywhere / keep it synchronous and sync the cloud behind it (local first) / write to the cloud on every `SetInt`.

**Chose:** Local first. `CloudSaveService` wraps `PlayerPrefsSaveService`: `GetInt` and `SetInt` stay instant and local, and `SetInt` marks the save dirty. `ISaveService` gets two new methods: `LoadAsync()` (pull from the cloud at start, in Bootstrap, before Settings and PlayerHealth read the save) and `PushAsync()` (send to the cloud). `PlayerPrefsSaveService` implements both as no-ops.
- **One cloud key, `progress`:** a JSON object with `version`, `savedAt` and a `values` dictionary of the synced keys.
- **Which keys:** Bootstrap passes the list (`coins`, `upgrade.hp`). `settings.soundOn` stays on the phone: it's a device preference, not progress.
- **When to push:** back to Home after a run, after an upgrade is bought, and when the app goes to the background (`OnApplicationPause(true)` on Bootstrap). Never on every coin.
- **Signed in?** `CloudSaveService` gets `IAuthService` and skips the cloud while `IsSignedIn` is false.
- **Dirty flag and `savedAt`** are saved in PlayerPrefs, so changes made offline survive an app restart and are pushed later.

**Why:** Screens already save through `Services.Save`, so nothing outside Bootstrap and the services changes. Reads stay instant and work offline. A list of keys from Bootstrap keeps Services free of Game references (the key names live in `CoinCounter` and `UpgradeButton`). One key means one write per push; pushing at checkpoints keeps us far inside the free tier (1M writes a month). A persisted dirty flag is what makes offline play sync later.

**AI:** Claude mapped every save key, laid out the options and recommended this design. I agreed. The conflict rule is a separate decision.

**Who:** Eilon and Dor.

## 2026-12-06 — Services references the UGS packages

**Options:** Put the UGS code in `Game` / give `Services.asmdef` references to the UGS assemblies.

**Chose:** `Services.asmdef` references `Unity.Services.Core`, `Unity.Services.Core.Environments` and `Unity.Services.Authentication` (and later Cloud Save and Remote Config). `IAuthService` and `UgsAuthService` live in `Assets/Scripts/Services`.

**Why:** Our rule is that every service sits behind an interface in `Services`. `SetEnvironmentName` lives in its own assembly (`Unity.Services.Core.Environments`), so it needs its own reference. Services still never references Game.

**AI:** Claude found the missing `Environments` assembly in the package source when `SetEnvironmentName` didn't compile.

**Who:** Eilon and Dor.

## 2026-12-05 — Combat V1: broadside auto-fire

**Options:** A fire button / broadsides that fire on their own when the enemy is beside the ship / keep the old chance roll (`aggressiveWinChance`).

**Chose:** Auto-fire broadsides. Each side fires when the enemy is inside its arc and in range, so the player's job is steering. Cannonballs are real, pooled objects; the player gets a small aim assist (10°), the enemy none. One fight per level. Escape is a real outcome: stay out of range for 5 seconds and the fight ends with no reward. The enemy sails a bit slower than the player (3.5 vs 4) so escape is possible. The camera zooms out during a fight to keep both ships on screen, and the ocean covers the widest zoom. We tried firing-arc markers on the water (lines, then a filled wedge) and dropped them: they cluttered the screen. `EncounterShip` now handles only Friendly, and `aggressiveWinChance` is removed.

**Why:** The game is one thumb on the wheel. A fire button needs a second thumb, and a chance roll gave the player nothing to do. Steering into position is a skill that fits the controls. Aim assist keeps hits fair on a small screen. Escape gives a weak ship a way out instead of a forced loss. A profiler capture on the phone showed combat costs under 0.03 ms a frame with no garbage, so pooling paid off.

**AI:** Claude laid out the options, wrote the plan (`COMBAT_PLAN.md`, now only in git history) and reviewed each task. I wrote most of the code; Claude fixed scripts when I asked, ran the Editor checks and read the profiler capture.

**Who:** Eilon.

## 2026-12-05 — One folder per system for game scripts

**Options:** Keep every game script flat in `Assets/Scripts/Game` / one folder per system inside `Game` / a separate assembly per system.

**Chose:** One folder per system inside `Game`: `Core`, `Ship`, `World`, `Encounter`, `Combat`, `UI` and `Debug`. `Boostrap.cs` is renamed to `Bootstrap.cs` to match its class. The empty `Assets/Scripts/Wheel_Interaction` folder is removed.

**Why:** Combat adds about ten scripts, and a flat folder was already hard to read. Folders inside `Game` keep one assembly, so no references change. Scripts were moved with their `.meta` files, so scenes and prefabs keep every link; we checked all scenes and prefabs for missing scripts and played Home and Level. Separate assemblies per system would be more setup than a game this size needs.

**AI:** Claude proposed the layout, moved the files and checked the scenes. I approved it.

**Who:** Eilon.

## 2026-12-05 — Combat tuning in its own CombatConfig

**Options:** Add the combat numbers to `EconomyConfig` / a new `CombatConfig` ScriptableObject / serialized fields on each combat component (`Broadside`, the enemy prefab).

**Chose:** A new **`CombatConfig`** (`Assets/Config/CombatConfig.asset`), read through `Services.Config.Combat` like `EconomyConfig`. It holds ranges, cannon, player and enemy values (engage range, reload, damage, enemy HP, aim assist). Win rewards stay in `EconomyConfig` (`coinsPerLevel`, `plunderReward`).

**Why:** `EconomyConfig` matches our economy sheet: rewards, prices and the upgrade curve. Combat numbers are tuning, not economy, and would make it hard to compare the asset with the sheet. One asset for all combat values keeps tuning in one place, with no code changes. Fields on each component would scatter the numbers across prefabs and make a fight hard to balance. Trade-off: one more asset to assign in the Bootstrap scene.

**AI:** Claude pointed out that the plan had put combat numbers in `EconomyConfig` and laid out the three options. I chose `CombatConfig`.

**Who:** Eilon.

## 2026-12-05 — One working branch: develop

**Options:** Keep merging features into each `milestone-N` / work on `main` / work on `develop` and keep `main` stable.

**Chose:** **`develop`** is the working branch. Features branch off `develop` and merge back through pull requests. `main` gets `develop` when a milestone is done. Each `milestone-N` is cut from `develop` before its deadline and never changes after.

**Why:** Milestone 5 was built on `milestone-4` while Dor's HP and encounter UI went to `develop`, so neither branch had all the game. One working branch keeps us on the same code. We deleted the feature branches that were already merged, and `feature/core-ship-controls`, which was replaced by the wheel in Milestone 4.

**Who:** Eilon.

## 2026-12-01 — Run at 60 fps

**Options:** Leave Android's default (30 fps) / set `Application.targetFrameRate` to 30 / set it to 60

**Chose:** **60 fps**, set once in `Bootstrap.Awake()` (`Application.targetFrameRate = 60`).

**Why:** The game is all motion: steering the wheel, sailing, the ship bobbing on Home. At 30 fps that movement looks choppy. On our test phone (Samsung Galaxy S22 Ultra) the Profiler showed only about 5 ms of real work per frame; the rest of the 33 ms frame was spent waiting, so there is plenty of room for 60. We didn't go higher (90/120 Hz screens) because it costs more battery and heat and a casual 1–3 minute game doesn't need it. Trade-off: 60 fps uses more battery than 30. If weaker phones can't hold 60, we'll revisit this.

**AI:** Read the Profiler numbers from the phone and explained the 30 fps default on Android. We chose 60.

**Who:** Eilon and Dor.

## 2026-11-27 — Shared Ship Health and Hull-Based HUD

**Options:** Display maximum HP only / use a conventional health bar / use the equipped ship hull as a dynamic health indicator.

**Chose:** Separate ship health logic from its visual representation. Track current and maximum HP through ShipHealth and display both through a reusable HealthBox prefab.

The hull meter uses two overlapping UI Images:

- Hull background: represents the damaged or empty portion.
- Hull fill: represents remaining health.
- TextMeshPro label: displays CurrentHP/MaxHP.

The fill ratio is calculated as:

`NormalizedHP = CurrentHP / MaxHP`

**Why:** This creates a health indicator that fits the game's visual identity while keeping health logic independent from artwork and UI.

**Debug controls:** F6 for damage, F7 for repair and F8 for restoring full health. Developer controls are restricted to Editor and Development Builds.

**Future expansion:** Dynamically bind the HUD to the equipped hull sprite, support interchangeable hulls, and introduce damage animations, flooding, wreckage and combat feedback.

**Validation:** Health changes, debug controls and hull filling were tested locally in Unity. Additional hull variants and Android regression testing remain pending.

**AI:** ChatGPT assisted with architecture, implementation guidance, debugging and UI configuration.

**Who:** Dor.

## 2026-11-27 — Responsive UI and Encounter Mode Protection

**Options:** Independently position UI elements / organize UI into responsive containers with reusable components.

**Chose:** Organize the Level UI into RectTransform-based containers: TopBar, ButtonBar and PopUps, under SafeAreaPanel.

Reuse CurrencyBox and HealthBox prefabs across screens.

The encounter mode UI dynamically changes its text, color and icon between Friendly and Aggressive. The interaction button reflects the selected action.

Lock the encounter mode during resolution to prevent changing the selected action after committing to an encounter.

**Why:** Responsive containers improve maintainability and screen alignment. Encounter locking prevents inconsistent gameplay states.

**Future expansion:** Navigation back stack, reusable screen management, customization panels and device-specific layout validation.

**AI:** ChatGPT assisted with UI architecture, Inspector configuration, event handling and debugging.

**Who:** Dor.

## 2026-11-27 — Responsive UI and Reusable HUD Components

**Options:** Use independent UI elements with manually adjusted positions in each scene / organize the UI into responsive RectTransform containers and reusable prefabs.

**Chose:** Organize the gameplay UI into three main RectTransform containers under SafeAreaPanel:

- `TopBar` — currency, health and navigation.
- `ButtonBar` — steering and interaction controls.
- `PopUps` — encounter and result panels.

Reuse `CurrencyBox.prefab` and `HealthBox.prefab` across screens rather than duplicating their implementations.

**Why:** Responsive containers simplify alignment across screen sizes, while shared prefabs maintain consistent appearance and behavior across Home, Level and future Shipyard screens.

**Trade-off:** Anchors, pivots, parent dimensions and prefab overrides must be managed carefully. Visual animations should affect child objects rather than layout containers.

**AI:** ChatGPT assisted with RectTransform troubleshooting, prefab architecture and UI alignment. Dor implemented and tested the changes in Unity.

**Who:** Dor.

## 2026-11-27 — Dynamic Encounter Mode and Health Indicators

**Options:** Static text and colored checkmarks / dynamic labels, icons and colors driven by the current interaction state.

**Chose:** Use `EncounterModeUI` to synchronize the Friendly/Aggressive toggle with its visual representation. Friendly uses a handshake icon and green background; Aggressive uses crossed swords and a red background.

Use transparent white UI sprites so their colors can be controlled through Unity without generating separate textures for every color.

Replace the textual HP prefix with a red heart icon and numeric health value inside the reusable HealthBox.

**Why:** Icons, text and colors communicate the selected state clearly and provide consistent visual feedback.

**Current limitation:** Health currently represents upgrade-derived maximum HP. Actual combat damage, current run health, hull-specific health visualization and impact effects are not implemented yet.

**AI:** ChatGPT assisted with icon conversion, UI scripting, alignment and debugging. Dor integrated and tested the components in Unity.

**Who:** Dor.

## 2026-11-25 — Shared Economy and Persistent Ship Upgrades

**Options:** Maintain separate economy configurations for gameplay and upgrades / hardcode economy values in gameplay scripts / use one shared `EconomyConfig` through `IConfigService`.

**Chose:** Use a single `EconomyConfig` ScriptableObject, accessed through `Services.Config.Economy`, with values defined according to our agreed economy sheet.

- Stage completion: 20 coins.
- Successful ship plunder: 5 additional coins.
- Befriending a ship alone: no coin reward.
- Failed encounters: no reward.
- Base upgrade cost: 150 coins.
- Upgrade growth multiplier: 1.5.
- Base ship HP: 100.
- HP per upgrade: 10.
- Maximum upgrade level: 10.

Upgrade prices follow the exponential curve:

`Cost(level) = RoundToInt(150 × 1.5^level)`

Maximum ship health follows:

`MaxHP(level) = 100 + 10 × level`

Both coins and upgrade levels are persisted through `Services.Save`. The Home and Level scenes display the same saved values.

**Why:** Keeping economy values in one configuration prevents inconsistencies between gameplay, rewards and upgrades. The exponential price curve makes early upgrades accessible while providing longer-term progression. Separating stage completion rewards from plunder rewards allows us to expand the encounter system without redesigning the economy.

**Current limitations:** Encounters currently use fixed success probabilities of 70% for Friendly and 45% for Aggressive. These are configurable but do not yet depend on ship strength, HP or upgrades. HP upgrades currently increase maximum health; actual combat damage is not implemented.

**Future expansion:** Friendly encounters may recruit allied ships that assist in combat or escort missions. A candidate dynamic combat probability model is:

`P(win) = PlayerFleetStrength / (PlayerFleetStrength + EnemyFleetStrength)`

This model assumes positive combined fleet strength and may incorporate HP, cannons, upgrades and allied ships. It requires further balancing and testing before implementation.

**AI:** Claude assisted Eilon with the economy configuration, Home UI and HP upgrade implementation. ChatGPT assisted Dor with merge-conflict resolution, gameplay integration, reward calculations, reusable UI components and debugging. We selected the shared economy rules and manually integrated and tested the systems in Unity.

**Who:** Dor and Eilon.

## 2026-11-25 — Reuse shared UI through prefabs

**Options:** Maintain separate copies of UI elements in every scene / use reusable Unity Prefabs.

**Chose:** Convert the `CurrencyBox` into a shared Prefab used by both Home and Level. Organize the Level UI into TopBar, ButtonBar and PopUps containers.

**Why:** Shared prefabs reduce duplicated UI components, maintain consistent visual design and simplify future changes. Both scenes read the saved currency balance through `CoinCounter`, and the encounter system refreshes the Level HUD immediately after awarding coins.

**Trade-off:** Scene-specific references and prefab overrides must be managed carefully. In the future, an event-driven currency system could remove the direct dependency between encounter logic and the HUD.

**AI:** Helped explain prefab reuse, identify incorrect Inspector references, and troubleshoot live currency updates and popup alignment.

**Who:** Dor.

## 2026-11-18 — Save through an interface, not PlayerPrefs

**Options:** Call `PlayerPrefs` directly from each screen / put saving behind an `ISaveService` interface

**Chose:** Every script saves through **`Services.Save`** (`ISaveService`). Today the only implementation is `PlayerPrefsSaveService`; screens like `CoinCounter` and the sound toggle never touch `PlayerPrefs`.

**Why:** All saving goes through one place, so every save key lives in one class. The `"Coins"` vs `"coins"` bug happened because a screen wrote its own key. If we ever change how we save (a JSON file instead of PlayerPrefs, for example), we write one new class and change one line in Bootstrap, and no screen has to change. It also let us build `SettingsService` on top of Save without touching how saving works.

**AI:** Explained the pattern from the lesson and found the `"Coins"`/`"coins"` key bug in CoinCounter. We chose to keep every screen behind `Services`.

**Who:** Dor and Eilon.

## 2026-11-17 — Minimum Android API 29 (Android 10)

**Options:** API 26 (Android 8) / API 29 (Android 10) / higher

**Chose:** Set the minimum API level to **29 (Android 10)**, and lock the game to **Portrait**.

**Why:** Only very old phones are left out, and the casual players we're aiming for mostly use newer ones. From Android 9 the system reports the notch (DisplayCutout), so our SafeAreaFitter behaves the same on every phone that can install the game. Supporting fewer old Android versions also means less to test and no very weak devices running our effects. The trade-off: players still on Android 8–9 can't install the game.

**AI:** Explained what the minimum API controls and the trade-off. We made the choice and changed it in Player Settings.

**Who:** Dor and Eilon.

## 2026-11-17 — Android package name: com.eilondor.allaboard

**Options:** Keep Unity's default (com.DefaultCompany…) / com.eilondor.allaboard / a name tied to a domain we don't own

**Chose:** **com.eilondor.allaboard**: our team name plus the game name, all lowercase.

**Why:** The package name is the game's permanent ID on Google Play. Once the game is published it can't be changed, so we picked it now instead of shipping Unity's default. Using our names keeps it unique without needing a website domain.

**AI:** Explained what the package name is used for and why it can't change after publishing. We picked the name.

**Who:** Dor and Eilon.

## 2026-11-11 — Put the controls where they feel natural

**Options:** Spread the controls evenly around the screen / group them around how someone actually holds a phone

**Chose:** Design the Level screen around one-thumb play, starting with a right-handed layout:

- **Steering wheel:** Bottom-center, so it's easy to grab and turn without covering the ship.
- **Friendly/Aggressive toggle:** Lower-right, close to the thumb for quick decisions.
- **Back button:** Top-right, easy to find and separate from the controls used during play.

**Why:** We want steering and changing modes to feel quick, not like the player has to hunt for buttons. It's our first pass at the *rule of thumb* 😄, not the final layout. We still need to test actual reach on different phone sizes and think about a mirrored layout for left-handed players.

**AI:** Helped us troubleshoot the phone layout. We chose the control positions while testing the scene.

**Who:** Dor (current Level layout).

## 2026-11-11 — Use simple Unity UI to show the gameplay idea

**Options:** Build custom controls immediately / use Unity's existing UI components first

**Chose:** Use a regular **Toggle** with red and green images for Friendly/Aggressive mode, and a **UI Image** for the ship's wheel. We also kept a simple ship shape in the Level scene.

**Why:** We can already show what the player is supposed to do without getting stuck making art or a complicated control system. The toggle visibly switches states; the wheel is placed in the UI, but it doesn't steer the ship yet. We'll add proper steering and ship behavior after the assignment.

**AI:** Helped us understand the UI components and discussed a possible wheel-drag script. We kept this version simple on purpose.

**Who:** Dor (Level controls).

## 2026-11-11 — Keep the HUD basic, but leave room to grow

**Options:** Put every planned indicator on screen now / begin with only the essentials

**Chose:** Start with **HP, Score, and Coins** as simple HUD elements. We'll decide later where to put the compass, minimap, speed, wind, and other information.

**Why:** We want players to see the most important information without the top of the screen becoming crowded. Right now these are placeholders, not a finished health, scoring, or currency system. We can adjust the HUD once the sailing mechanics are real.

**AI:** Helped with UI layout, screen scaling, and safe-area placement.

**Who:** Dor (Level HUD); Eilon worked on the Home-screen foundation.

## 2026-11-11 — Get the two screens working on a real phone first

**Options:** Start with ship physics and combat / build the Home and Level screens as a greybox first

**Chose:** Finish **Home → Level → Home** navigation using `ScreenFlow`, keep the graphics simple, and test the layout in Unity's Device Simulator and on Android.

**Why:** It gives us a working starting point we can build on. We can check the phone layout and basic navigation before spending time on movement, encounters, and upgrades.

**AI:** Helped us troubleshoot scene navigation, Canvas scaling, and Android setup. We built and tested the scenes in Unity.

**Who:** Dor and Eilon.

## 2026-10-31 — Build the game around steering and quick choices

**Options:** A more involved sailing game / a short mobile game with simple steering and encounters

**Chose:** A portrait, one-thumb ship game where the player will steer, meet other ships, and choose between attacking and befriending them. Rewards and ship upgrades are part of the plan.

**Why:** We liked the idea of short 1–3 minute runs that are easy to start but still give players something to work toward.

**AI:** Helped us brainstorm and refine the pitch. The game idea came from our team discussions.

**Who:** Dor and Eilon.


---

## Still to decide (not implemented yet)

- **Steering:** How much the wheel can rotate, how it returns to center, and how it affects the ship.
- **Left-handed support:** Whether to mirror controls or offer customizable positions.
- **HUD:** Where the compass, minimap, timer, speed, and wind indicators should go without blocking gameplay.
- **Sea and wind:** How to create convincing movement and ship wakes while keeping Android performance smooth.
- **Game systems:** How HP, scores, coins, encounters, bonuses, and ship upgrades will work together.

We'll add new dated entries when we make these decisions, rather than treating the plans as finished features.
