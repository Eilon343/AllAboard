# AGENTS.md — context for AI coding tools

AI tools read this file before working on the repo. Keep it short, true and up to date.

## The game
All Aboard! is a hybrid-casual ship game for Android: portrait, one thumb, 1–3 minute runs.
The player will steer a ship, meet passing vessels and choose quickly between Friendly
(befriend) and Aggressive (plunder), then spend rewards on ship upgrades between runs.
Built so far: Home and Level screens, a small services architecture, wheel steering, an endless
ocean, Friendly encounters, HP upgrades, and Combat V1 (broadside auto-fire against one enemy ship
per level; sink it, or escape by staying out of range). Sailing physics, modular ship parts, more
encounter types and full audio are planned, not built.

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
  1. `Services.Config = new UgsConfigService(economyConfig, combatConfig)` (local defaults: the assets
     from Bootstrap's fields in the Bootstrap scene)
  2. `Services.Auth = new UgsAuthService()`, `await StartAsync()` (UGS `development`, anonymous or cached session)
  3. `StartAnalytics()`: consent (granted in the Editor and development builds only), then
     `Services.Analytics` = `UgsAnalytics`, or `DebugAnalytics` when UGS did not initialize
  4. `Services.Save = new CloudSaveService(...)`, `await LoadAsync()` (before anyone reads the save)
  5. `await config.FetchAsync(...)` (Remote Config, only when signed in, 3 s max), then `config_assigned`
     if the config is Remote
  6. `Services.Settings = new SettingsService(Services.Save)`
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
  - `ISettingsService` (SoundOn) → `SettingsService`. Saves `SoundOn` through `ISaveService`
    (key `settings.soundOn`, on by default) and mutes or unmutes the game with `AudioListener.volume`.
  - `IConfigService` (Economy) → `UgsConfigService` (Remote Config overrides `coins_per_level`,
    `upgrade_base_cost` and `plunder_reward` on a runtime copy; the assets stay the defaults). Hands out `EconomyConfig`, a
    ScriptableObject with every economy number (rewards, prices, upgrade curve, `UpgradeCost(level)`).
    Values live in `Assets/Config/EconomyConfig.asset` and match our economy sheet (linked in the README).
    It also hands out `CombatConfig` (`Assets/Config/CombatConfig.asset`): every combat tuning number
    (ranges, reload, damage, enemy HP, aim assist).
  - `IAnalyticsService` → `UgsAnalytics` (UGS Analytics) or `DebugAnalytics` (log only): one method per
    event in `EVENTS.md`. Nobody else calls the Analytics SDK. Names and types must match Event Manager.
  - `ShipHealth` (`Services.PlayerHealth`): the player's HP, kept across scenes.
  - `Services`: the static class where every script finds them.
- **Combat V1** (`Assets/Scripts/Game/Combat`): `CombatEncounter` in Level runs the fight
  (Idle → Fighting → OutOfRange → Over). `ShipCombatant` sits on both ships, a `Broadside` per side
  auto-fires when the target is beside it and in range, `CannonBall`s are pooled, and `EnemyPilot`
  steers the enemy (`Assets/Prefabs/Combat/EncounterShip.prefab`). `EncounterShip` handles only the
  Friendly choice; Aggressive mode is the fight. `EncounterResultUI` shows every result.
  `ShipCameraFollow.Focus` zooms out to keep both ships on screen. Design: `COMBAT_DESIGN.md`.
- **Screens use `Services`, never `PlayerPrefs`.**
  - `CoinCounter` (Home) adds and shows coins through `Services.Save` (key `coins`).
  - `SoundToggleUI` (`Assets/Scripts/Game/UI`) on the reusable prefab
    `Assets/Prefabs/UI/SoundToggle.prefab` reads and sets `Services.Settings.SoundOn` and swaps the
    sound on/off sprite (`Assets/Sprites/UI/SoundToggle`).
- **Two assemblies:** `Game.asmdef` (`Assets/Scripts/Game`) references `Services`,
  `Unity.TextMeshPro` and `Unity.InputSystem`. `Services.asmdef` references only the UGS packages
  (Core, Environments, Authentication, Cloud Save, Remote Config, Analytics): Services never references Game.
  Edit-mode tests: `Assets/Scripts/Tests/EditMode` (`Tests.EditMode.asmdef`), run from the Test Runner.
- **Editor only** (`Assets/Editor/PlayFromBootstrap.cs`): Tools ▸ Play From Bootstrap makes Play
  start in Bootstrap, then return to the scene you were editing. Not in builds.
- **Analytics Lab** (`Assets/Editor/AnalyticsLab`, Tools ▸ All Aboard ▸ Analytics Lab): plays the real scenes
  automatically and compares the events sent with what the game state says. Not in builds. It runs on the
  `automated-test` profile (`UgsAuthService.TestProfile`): its own player, Cloud Save, local save prefix and
  analytics `userID`. Rules: it never sends an event itself and never writes to the developer's save.
- **Economy Debug** (`Assets/Editor/EconomyDebug.cs`, Tools ▸ All Aboard ▸ Economy Debug): one Play on the
  `automated-test` profile where F12 adds 1000 coins (`CoinDebug`, Editor only). Analytics is log only for
  that Play, so neither the coins nor what they buy reach UGS. Debug keys: F6–F8 HP, F12 coins.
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
  safe area), `Ship` (motor, wheel, camera), `World` (ocean), `Encounter`, `Combat`, `UI`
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
