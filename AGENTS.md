# AGENTS.md — context for AI coding tools

AI tools read this file before working on the repo. Keep it short, true and up to date.

## The game
All Aboard! is a hybrid-casual ship game for Android: portrait, one thumb, 1–3 minute runs.
The player steers a ship through a run of five waves, fights the enemy ships one at a time, picks a
booster between waves, and spends the coins on ship upgrades between runs.
Built so far: Home and Level screens, a small services architecture, wheel steering, an endless ocean,
HP upgrades, Combat V2 (broadside auto-fire against an enemy that aims, warns before each volley and
manoeuvres), the run (waves, enemy types, boosters, coins for every sunk ship, Victory / Defeat and one
Continue), vibration, a pause menu, music and one rewarded ad (Google test ads). There is no escape from a fight. Every encounter is a
fight: the Friendly popup is kept off. Permanent damage and reload upgrades are postponed.
Sailing physics, modular ship parts, more encounter types and most sound effects are planned, not built.

## Tech
- Unity 6000.6.7f1, C#, URP 2D
- Android, portrait only, minimum API 29, IL2CPP / ARM64, package `com.eilondor.allaboard`
- UI: uGUI + TextMeshPro, built for 1080×1920 (Canvas Scaler: Scale With Screen Size, Match 0.5)
- Input System, Device Simulator devices
- Unity Pipeline package (`com.unity.pipeline`): lets the Unity CLI and agents drive the Editor

## Architecture
- **Scenes:** Bootstrap (scene 0, no UI) → Home (scene 1) ⇄ Level (scene 2).
  Bootstrap is first in the Scene List and runs once; after that only Home and Level load.
- **Init order** (`Assets/Scripts/Game/Core/Bootstrap.cs`): `Awake` calls `DontDestroyOnLoad`, then the async `Start`:
  1. `Services.Config = new UgsConfigService(economyConfig, combatConfig, runConfig)` (local defaults: the assets
     from Bootstrap's fields in the Bootstrap scene)
  2. `Services.Auth = new UgsAuthService()`, `await StartAsync()` (UGS `development`, anonymous or cached session)
  3. `StartAnalytics()`: consent (granted in the Editor and development builds only), then
     `Services.Analytics` = `UgsAnalytics`, or `DebugAnalytics` when UGS did not initialize
  4. `Services.Save = new CloudSaveService(...)`, `await LoadAsync()` (before anyone reads the save)
  5. `await config.FetchAsync(...)` (Remote Config, only when signed in, 3 s max), then `config_assigned`
     if the config is Remote
  6. `Services.Settings = new SettingsService(Services.Save)`, then `Services.Reminders`
     (`AndroidReminderService` on a phone, `DebugReminderService` elsewhere) and `ReminderScheduler`,
     then `Services.Haptics` (`AndroidHapticsService` on a phone, `DebugHapticsService` elsewhere),
     then `Services.Music` (`MusicPlayer`) and `MusicDirector`,
     then `Services.Ads` (`AdMobAdsService` on Android, `DummyAdsService` in the Editor)
  7. `Services.PlayerHealth = new ShipHealth(maxHp)` (max HP from the saved upgrade level and the final config)
  8. load Home
  `Bootstrap.SyncAsync()` runs at checkpoints (back to Home, back from the background): push when signed in,
  otherwise try to sign in again (at most every 30 s) and sync. Rules and fallbacks: `DECISIONS.md` (2026-12-09).
- **Services** (`Assets/Scripts/Services`), each behind an interface:
  - `IAuthService` → `UgsAuthService`: anonymous sign-in, username/password sign-up (links the guest) and
    sign-in, sign-out. `AccountTransition` (Home) coordinates sign-in and log-out with the save.
  - `ISaveService` (GetInt / SetInt, LoadAsync / PushAsync) → `CloudSaveService`: local first on
    `PlayerPrefsSaveService` (the only class that touches PlayerPrefs), synced as one Cloud Save `progress`
    record (`coins`, `upgrade.hp`) at checkpoints.
  - `ISettingsService` (SoundOn, VibrationOn) → `SettingsService`. Saves `SoundOn` through `ISaveService`
    (key `settings.soundOn`, on by default) and mutes or unmutes the game with `AudioListener.volume`.
    Saves `VibrationOn` (key `settings.vibrationOn`, on by default).
  - `IConfigService` (Economy) → `UgsConfigService` (Remote Config overrides `coins_per_level`,
    `upgrade_base_cost` and `plunder_reward` on a runtime copy; the assets stay the defaults). Hands out `EconomyConfig`, a
    ScriptableObject with every economy number (rewards, prices, upgrade curve, `UpgradeCost(level)`).
    Values live in `Assets/Config/EconomyConfig.asset` and match our economy sheet (linked in the README).
    It also hands out `CombatConfig` (`Assets/Config/CombatConfig.asset`): every combat tuning number
    (range, player reload and damage, aim assist, firing arcs, enemy manoeuvres), and `RunConfig`
    (`Assets/Config/RunConfig.asset`): the waves, spawning, pauses and booster sizes. Each enemy's own numbers
    (HP, damage, reload, aim, warning, speed, sprite) are an `EnemyType` asset in `Assets/Config/Enemies`.
  - `IAnalyticsService` → `UgsAnalytics` (UGS Analytics) or `DebugAnalytics` (log only): one method per
    event in `EVENTS.md`. Nobody else calls the Analytics SDK. Names and types must match Event Manager.
  - `IReminderService` (`Services.Reminders`) → `AndroidReminderService` (Mobile Notifications package)
    or `DebugReminderService` (log only). `ReminderRule` holds the reminder text and time rule.
    `ReminderPromptUI` (Home) asks "Want a reminder?" after the first finished level;
    `ReminderScheduler` (`Game/Reminder`, on Bootstrap) schedules on leave and cancels on return.
  - `IHapticsService` (`Services.Haptics`, `Play(HapticType)`) → `AndroidHapticsService` (Android's
    `Vibrator` and `VibrationEffect.createWaveform` through `AndroidJavaObject`) or `DebugHapticsService`
    (log only, "Haptics (local)"). Both do nothing when `VibrationOn` is off. `HapticPattern` holds the
    timings and strengths of each moment. `Assets/Editor/AddVibratePermission.cs` adds
    `android.permission.VIBRATE` to the Gradle manifest at build time (Player Settings unchanged), and
    `RECEIVE_BOOT_COMPLETED`, which the ad SDK removes and the reminder needs.
  - `IMusicService` (`Services.Music`, `Play(MusicTrack)`) → `MusicPlayer`: crossfades between songs. Songs, volume
    and fade times live in `Assets/Config/MusicConfig.asset`. `MusicDirector` (`Game/Audio`, on Bootstrap)
    chooses the track from the scene, the fight and `RunManager.IsLost`.
  - `IAdsService` (`Services.Ads`: `IsRewardedReady`, `ShowRewarded(onReward)`) → `AdMobAdsService` (Google Mobile Ads
    11.8.0) or `DummyAdsService` (Editor). `AdMobAdsService` is the only file with a Google `using`. Google calls back on
    a background thread, so it queues the work for `Update`. Coins are paid only in `onReward`. **Test IDs only**, never a
    real AdMob ID. Setup and pitfalls: `INTEGRATION.md`.
  - `ShipHealth` (`Services.PlayerHealth`): the player's HP, kept across scenes.
  - `Services`: the static class where every script finds them.
- **Combat V2** (`Assets/Scripts/Game/Combat`): `CombatEncounter` in Level runs one fight
  (Idle → Fighting → Over). `RunManager` starts it with `Begin(enemy)` and hears the result through `Ended`.
  `ShipCombatant` sits on both ships, a `Broadside` per side auto-fires when the target is beside it
  and in range (the player's only when the aimed shot can hit: `playerArcDegrees`), `CannonBall`s are pooled, and `EnemyPilot` steers the enemy through Orbit / Cross /
  Pull back manoeuvres (`Assets/Prefabs/Combat/EncounterShip.prefab`). Enemy broadsides lock their
  aim and blink (`BroadsideWarning`) before firing. `ShipCombatant.Damaged` reports each hit;
  `HitFlash`, `DamageNumbers` (pooled by `DamageNumberPool`) and `ShakeOnHit` listen to it.
  `CannonBallPool` also plays what a ball does at its end: `PlayHit` (wood chips, sound) and `PlaySplash` (ring, drops, sound).
  `SinkEffect` plays the ship's own `SinkBurst.prefab` (planks, rings, drops, sound) and turns the ship as it fades; the
  camera stays on a sunk enemy until `RunManager` calls `CombatEncounter.ReleaseCamera()`.
  `ShipTrail` (`Game/Ship`, prefab `ShipTrail`) is the wake behind both ships: a Trail Renderer whose shader
  (`ShipTrail.shader`) redraws the sea tile bent, so its tile and size must match the ocean's.
  `EncounterShip` keeps the Friendly popup and its `EncounterResultUI` behind `_friendly` (off).
  `ShipCameraFollow` frames the free area between the HUD and the wheel: `Focus`
  zooms out to keep both ships on screen in a fight, and stays on the player when both do not fit; `Shake` adds
  a short shake on top. `CompassUI` (HUD) points at the nearest `CompassTarget`.
  `CombatHaptics` (on `Scripts/Combat`) vibrates on hits (0.2 s cooldown) and when a ship sinks.
  Decisions: `DECISIONS.md` (V1 2026-12-05, V2 2026-12-18).
- **The run** (`Assets/Scripts/Game/Run`): `RunManager` is the Level's game manager. It takes enemies from
  `EnemyPool` (one pooled ship, dressed from an `EnemyType`), sends each wave's ships one at a time, shows
  the cards between waves (`BoosterChoiceUI`, game stopped) and ends the run. `PlayerRunStats` (on the
  player's ship) holds the boosters of this run on top of `CombatConfig`. Every sunk ship pays
  `plunderReward` at once, winning the run adds `coinsPerLevel`; `CoinFly` shows the coins flying to the
  counter. `RunResultUI` shows Victory or Defeat; `Continue()`, once per run for `continuePrice`, heals and
  repeats the wave. Its "Watch ad" button (`OfferAd`) pays the coins of the run again, once per run
  (`adCoinMultiplier`). HP carries over between waves and is full at the start of a run.
  Decision: `DECISIONS.md` (2026-12-25).
- **Screens use `Services`, never `PlayerPrefs`.**
  - `CoinCounter` (Home and Level) adds and shows coins through `Services.Save` (key `coins`).
  - `SoundToggleUI` (`Assets/Scripts/Game/UI`) on the reusable prefab
    `Assets/Prefabs/UI/SoundToggle.prefab` reads and sets `Services.Settings.SoundOn` and swaps the
    sound on/off sprite (`Assets/Sprites/UI/SoundToggle`).
  - `VibrationToggleUI` (`TGL_Vibration`) does the same for `Services.Settings.VibrationOn`.
    Sound and vibration share `Assets/Prefabs/UI/PNL_GameSettings.prefab`, used in Home's Settings
    and in the pause menu. The account and developer panels stay in Home only.
  - `PauseScreenUI` (Level, on `PopUps`): `PNL_PauseScreen` with menu, settings and quit question.
    Opens from `BTN_Menu` and when the app leaves the screen, sets `Time.timeScale` to 0 and resets it
    on every exit. After the run ended, MENU goes straight Home.
- **Two assemblies:** `Game.asmdef` (`Assets/Scripts/Game`) references `Services`,
  `Unity.TextMeshPro` and `Unity.InputSystem`. `Services.asmdef` references only the UGS packages
  (Core, Environments, Authentication, Cloud Save, Remote Config, Analytics): Services never references Game.
  Edit-mode tests: `Assets/Scripts/Tests/EditMode` (`Tests.EditMode.asmdef`), run from the Test Runner.
- **Editor only** (`Assets/Editor/PlayFromBootstrap.cs`): Tools ▸ Play From Bootstrap makes Play
  start in Bootstrap, then return to the scene you were editing. Not in builds.
- **Analytics Lab** (`Assets/Editor/AnalyticsLab`, Tools ▸ All Aboard ▸ Analytics Lab): plays the real scenes
  automatically and compares the events sent with what the game state says. Not in builds. **Out of date:** its Level
  scenarios still expect one enemy, the Friendly/Aggressive toggle and an escape, so they fail on the run. It runs on the
  `automated-test` profile (`UgsAuthService.TestProfile`): its own player, Cloud Save, local save prefix and
  analytics `userID`. Rules: it never sends an event itself and never writes to the developer's save.
- **Reference Checker** (`Assets/Editor/ReferenceChecker.cs`, Tools ▸ All Aboard ▸ Check References): lists
  missing scripts and empty references in our scripts in the open scenes. Read-only.
- **Haptics Lab** (`Assets/Scripts/Game/Debug/HapticsLab.cs`, added by Bootstrap in the Editor and development
  builds only): a HAPTICS button opens sliders to tune each vibration on a phone; COPY gives the values for
  `HapticPattern`. Tuning lives in memory only, and the whole file is compiled out of release builds.
- **Run Debug** (`Assets/Scripts/Game/Debug/RunDebug.cs`, same rule): WIN and LOSE buttons in Level that end the run.
  Their analytics events are real.
- **Screen fit:** each screen has `SafeAreaFitter` on its main panel only, never on the Canvas.
  Buttons are at least 140×140.
- Diagram: `Assets/Docs/Images/architecture.png`, shown in the README.

## Rules for AI
- Read AGENTS.md, README.md and DECISIONS.md before you start.
- Follow the existing folder structure and naming. Don't create new top-level folders
  (`Assets/Config` exists because the course asks for it).
- Economy numbers (rewards, prices, curves) live in `EconomyConfig`, never in scripts. Read them with
  `Services.Config.Economy`. A new number is a new field in `EconomyConfig`, filled in on the asset.
- Don't invent APIs. If unsure about an SDK or Unity API, say so and point to the docs.
- Don't change Player Settings, ProjectSettings, Build Profiles, the package name, API levels or
  assembly references unless asked, and say how to test the change.
- Keep changes small, explain each one, and change nothing you weren't asked to.
- Screens never call `PlayerPrefs`; save through `Services.Save`. Services never references Game.
- A new service: an interface and a class in `Assets/Scripts/Services`, a property in
  `Services.cs`, and one line in Bootstrap, after the services it needs.
- Never load the Bootstrap scene again after start.
- Treat planned systems as proposals, not existing code.
- Keep `.meta` files with their assets. Prefer driving the open Editor with the Unity CLI over
  hand-editing `.unity` / `.prefab` YAML.
- Don't mark real-device testing as done from Editor or Device Simulator results.
- Never commit secrets (keystores, passwords, API keys) or media we don't have the rights to.

## Conventions
- Code and comments in English.
- Game code in `Assets/Scripts/Game`, one folder per system: `Core` (Bootstrap, screen flow,
  safe area), `Run`, `Audio`, `Reminder`, `Ship` (motor, wheel, camera), `World` (ocean), `Encounter`, `Combat`, `UI`
  (screen and HUD scripts) and `Debug` (Editor and dev-build helpers). A new script goes in its
  system's folder; a new system gets a new folder inside `Game`.
- Services in `Assets/Scripts/Services`, editor tools in `Assets/Editor`, prefabs in
  `Assets/Prefabs`. Move scripts inside Unity or together with their `.meta` files.
- One MonoBehaviour per file, named after its class.
- UI objects: `BTN_` for buttons, `TGL_` for toggles.
- Save keys live in the class that owns them, as constants.
- Work on a branch (`feature/…`, `fix/…`) and merge through a pull request. A PR made with AI ends
  with "What the AI did / what I checked"; one written by hand ends with "What I wrote / how I tested it".
- Every real decision gets a `DECISIONS.md` entry.
- Branches: `develop` is where we work. Feature branches start from `develop` and merge back into it
  through pull requests. `main` is the stable branch: `develop` merges into it when a milestone is done.
- Milestones: before a deadline, cut `milestone-N` from `develop` and submit it.
  After the deadline it never changes.
