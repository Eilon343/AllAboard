# All Aboard! 🚢

**Team:** Eilon Grinberg & Dor Mandel  
**Course:** Mobile Game Development, Shenkar  
**Engine:** Unity 6000.6.7f1 · **Platform:** Android, Portrait, API 29+, IL2CPP/ARM64

## The game

A one-thumb, hybrid-casual sailing game. Players steer a ship through a short run of enemy waves, pick a booster between waves, and use the coins to upgrade their ship between runs.
The current build features a run of five waves with five enemy types, broadside combat, boosters, coins for every sunk ship, one Continue per run, HP upgrades, music and vibration. Advanced sailing physics and procedural world generation are planned for future milestones.

## The run

- Five waves, nine enemy ships, one at a time. The last one is a Warship.
- After each wave the player picks one of three boosters: Repair, Damage, Reload, Speed or Range.
- Every sunk ship pays 5 coins at once, and winning the run adds 20.
- After a defeat the player can continue once, for 50 coins, from the start of the same wave.
- Waves, enemies and prices are assets in `Assets/Config`. Why it works this way: [`DECISIONS.md`](DECISIONS.md) (2026-12-25).

## Milestone 9 — A rewarded ad

On the Victory and Defeat screens the player can watch one ad per run to double the coins of that run.

[Phone recording: tap, ad, coins (25 s)](Assets/Docs/Videos/m9-rewarded-ad.mp4). The counter goes from 265 to 285. The ad is one of Google's test ads, and the run was ended with the debug WIN button, which exists only in development builds.

- **Off until ready:** the button works only while an ad is loaded. With no ad loaded it stays grey and cannot be tapped.
- **Paid only in the reward callback:** not on the tap and not when the ad closes.
- **The next ad** loads after the last one closes.
- **One file knows Google:** screens use `IAdsService` (`Services.Ads`). Bootstrap picks `AdMobAdsService` on Android and `DummyAdsService` in the Editor.

How we installed it and what the docs did not say: [`INTEGRATION.md`](INTEGRATION.md). Why the ad sits there: [`DECISIONS.md`](DECISIONS.md) (2026-12-25). What the SDK added to the manifest: [`PERMISSIONS.md`](PERMISSIONS.md).

## Milestone 8 — When the phone interrupts

### Survives a kill

Play a level and win (155 → 180 coins), swipe the game away, open it again: the coins are still 180.

[Phone recording: survives a kill (29 s)](Assets/Docs/Videos/m8-survives-kill.mp4)

Why it works:
- **Every change is written to the phone at once.** `PlayerPrefsSaveService` calls `PlayerPrefs.Save()` on every `SetInt`, so coins are saved the moment a fight is won, not when the player leaves.
- **Leaving pushes to the cloud.** `Bootstrap` pushes the save when the game is paused (`OnApplicationPause`) and when it loses focus (`OnApplicationFocus`), not only on quit.
- **A push that did not finish is sent again.** `CloudSaveService` keeps the save marked dirty until Cloud Save confirms it, so a game killed mid-upload pushes again on the next start.

### Return reminder

One local notification, 24 hours after the player leaves, moved into 10:00–21:00, and cancelled when the player comes back. We ask with our own popup after the first finished level, and the Android permission dialog appears only after **Yes**. The rule and why: [`DECISIONS.md`](DECISIONS.md) (2026-12-21).

| Our question (after the first level) | The reminder on the phone |
|---|---|
| ![Our "Want a reminder?" popup](Assets/Docs/Images/m8-reminder-popup.jpg) | ![The return reminder notification on a Samsung Galaxy](Assets/Docs/Images/m8-reminder-notification.jpg) |

### Haptics

The phone vibrates on three moments of a fight, through Android's own `VibrationEffect` (a native call through `AndroidJavaObject`, behind `IHapticsService`):

| Moment | Feel |
|---|---|
| Player hit | short and light, at most one every 0.2 s |
| Enemy sunk | two rising beats |
| Player sunk | a long rumble that fades out |

A **Vibration** toggle next to Sound turns it off (saved, on by default). `android.permission.VIBRATE` is added at build time by `AddVibratePermission`, because Unity adds it only for `Handheld.Vibrate`. Development builds have a **Haptics Lab** (HAPTICS button) for tuning the patterns on a phone. Why: [`DECISIONS.md`](DECISIONS.md) (2026-12-23).

Phone test (2026-12-23, Android phone): all three moments vibrate, and with Vibration off nothing vibrates, also after a restart. Fine tuning of the patterns comes later.

### Pause menu

**MENU** in the HUD, or leaving the app during a level, freezes the game (`Time.timeScale = 0`) and opens the pause menu: **RESUME**, **SETTINGS** (the same sound and vibration toggles as Home, one shared prefab) and **QUIT**, which asks first because the fight will be lost. After a win or loss MENU goes straight Home.

Phone test (2026-12-23, Android phone): leaving during a fight and returning shows PAUSED, the enemy is frozen, and RESUME continues the fight.

### Permissions

In Milestone 8 the final manifest had five permissions; the ads of Milestone 9 added seven more. Only the notification one needs the player's approval. What each one is, who added it and why: [`PERMISSIONS.md`](PERMISSIONS.md).

## Milestone 7 — Measure it, then test it

UGS Analytics in the **development** environment: seven custom events sent from the game, one funnel, and a Game Override on a Remote Config key.

- **Event plan:** [`EVENTS.md`](EVENTS.md) lists every event with its parameters and types, the question it answers, and the funnel.
- **Consent and wrapper:** Bootstrap sets analytics consent right after UGS initializes: Granted in the Editor and development builds only, so a release build sends nothing until there is a consent screen. Analytics sits behind `IAnalyticsService` (`Services.Analytics`), with `UgsAnalytics` for UGS and `DebugAnalytics` as a log-only fallback when UGS did not start. Screens never call the Analytics SDK directly.
- **Events recorded:** `level_started`, `encounter_started`, `encounter_completed`, `coins_earned`, `upgrade_bought`, `level_quit` and `config_assigned`. All seven are defined and enabled in Event Manager (`development`) and arrive as valid events.
- **Added since then:** `run_ended`, sent when the Victory or Defeat screen shows, with `won`, `wave`, `time_sec` and `continue_used`. `coins_earned` also has a new `source`, `ad_double`, for the coins of a watched ad.
- **Game Override:** "Coins per level 20 vs 40" on the Remote Config key `coins_per_level`. Half of all players get 40 instead of the default 20. After a fresh Remote Config fetch, the game sends `config_assigned` with the `assignmentId` and the value the player received.
- **Decision:** the override's hypothesis, goal number and guard number are in [`DECISIONS.md`](DECISIONS.md) (2026-12-16).

### Event Browser

Custom events from the game under **Valid Events** (`development`):

![Event Browser: valid custom events sent from the game](Assets/Docs/Images/m7-event-browser.png)

### Funnel: First upgrade

`level_started` → `encounter_started` → `encounter_completed` → `coins_earned` → `upgrade_bought`. It asks whether players get from starting a run to their first upgrade, and it is the number the Game Override is meant to move. The screenshot shows our own test data (one player), not real players.

![First upgrade funnel in the Analytics Dashboard](Assets/Docs/Images/m7-funnel.png)

## Milestone 6 — Online services (UGS)

Unity Gaming Services, **development** environment: anonymous sign-in, username/password accounts, Cloud Save and Remote Config. The game stays playable offline on the local save and the local config.

- **Authentication:** every install starts as an anonymous player. Create Account links a username and password to that player and keeps the Player ID. Sign In is offered on an empty guest, for example after a reinstall. Log Out is offered once the progress has reached the cloud.
- **Cloud Save:** local first. Screens read and write `Services.Save` instantly. Coins and the HP upgrade level are pushed as one `progress` record when returning Home, after an upgrade and when the app goes to the background. Conflict rule: see `DECISIONS.md` (2026-12-09).
- **Remote Config:** `coins_per_level`, `upgrade_base_cost` and `plunder_reward` are fetched once after sign-in (3 s max) into a runtime copy of `EconomyConfig`. Offline, or on any failure, the ScriptableObject defaults are used. Settings shows `Config: Remote` or `Config: Local SO`.
- **Reinstall recovery video:** [watch on Google Drive](https://drive.google.com/file/d/1B7vPNtgrs9VvhDJaLrxAAEqBa-QeRO5q/view?usp=drive_link). Log out, sign in, uninstall, reinstall and sign in again: the same Player ID, coins and HP upgrade come back.

### Data Flow v2

```mermaid
flowchart TB
    subgraph Startup["Bootstrap (runs once)"]
        B1["1. Config defaults<br/>UgsConfigService + EconomyConfig / CombatConfig SO"] --> B2["2. Auth<br/>UgsAuthService.StartAsync"]
        B2 --> B3["3. Save<br/>CloudSaveService.LoadAsync"]
        B3 --> B4["4. Remote Config<br/>FetchAsync, 3 s, only if signed in"]
        B4 --> B5["5. SettingsService"] --> B6["6. ShipHealth (max HP from config)"] --> B7["7. Load Home"]
    end

    subgraph UGS["Unity Gaming Services (development)"]
        UA[("Authentication<br/>anonymous + username/password")]
        UCS[("Cloud Save<br/>player record: progress")]
        URC[("Remote Config<br/>coins_per_level, upgrade_base_cost, plunder_reward")]
    end

    subgraph Device["Device"]
        PP[("PlayerPrefs<br/>coins, upgrade.hp, save.dirty,<br/>settings.soundOn, UGS session")]
        SO[("EconomyConfig / CombatConfig<br/>ScriptableObject defaults")]
    end

    subgraph UI["Home screens"]
        Settings["SettingsScreenUI<br/>Player ID, username, Config source"]
        AuthPanel["AccountScreenUI<br/>create account / sign in"]
    end

    AT["AccountTransition<br/>sign in: clear local, sign in, load<br/>log out: push, clear local, new guest"]
    Auth["IAuthService → UgsAuthService"]
    Save["ISaveService → CloudSaveService"]
    Config["IConfigService → UgsConfigService<br/>runtime copy of EconomyConfig"]
    Game["Gameplay<br/>CoinCounter, UpgradeButton,<br/>CombatEncounter, EncounterShip"]

    B2 -.-> Auth
    B3 -.-> Save
    B4 -.-> Config

    Settings --> AuthPanel
    Settings -->|Log Out| AT
    AuthPanel -->|Create Account| Auth
    AuthPanel -->|Sign In| AT
    AT --> Auth
    AT --> Save
    Auth <--> UA

    Game -->|GetInt / SetInt| Save
    Save -->|instant| PP
    Save -->|load at start, push at checkpoints| UCS

    Game -->|rewards, upgrade cost, max HP| Config
    Config -->|fresh valid values| URC
    Config -->|offline / failure / timeout| SO
```

## Mechanics Lab — Research & Prototyping

All Aboard! has a separate web-based Mechanics Lab for experimenting with gameplay systems before integrating them into Unity.

The lab supports our iterative development process through interactive prototypes, configurable parameters and visual demonstrations.

- [All Aboard! — Mechanics Lab](https://dormandel.github.io/AllAboard/preview/v0.11)
- [Mechanics Lab source repository](https://github.com/DorManDel/AllAboard)

Experimental systems include ship steering, sailing, wind interaction, encounters, health, modular ship components and ocean rendering.

The Mechanics Lab is a separate experimental environment. Not all demonstrated mechanics are implemented in the current Unity build.

## Milestone 4 — Playable Loop and Progression

- Playable sailing with a temporary encounter system.
- Friendly and Aggressive interactions with configurable success probabilities.
- Stage completion and plunder rewards read from `Services.Config.Economy`.
- Persistent HP upgrades with an exponential price curve.
- Shared CurrencyBox prefab and live currency updates.
- Synchronized HP and currency displays between Home and Level.
- Encounter and result popups using the shared visual style.

**Documentation:** [Decisions](DECISIONS.md) · [Credits](CREDITS.md)

**Integration:** [Milestone 4 gameplay PR #6](https://github.com/Eilon343/AllAboard/pull/6).

## Combat V1

- Aggressive mode starts a real fight with one enemy ship per level.
- Both ships fire broadsides automatically; the player wins by steering so the enemy is beside them.
- Real cannonballs, with a small aim assist for the player.
- Sink the enemy for coins, or escape by staying out of range for a few seconds.
- The camera zooms out to keep both ships on screen; hit flash, sinking effect and an enemy health bar.
- Ships leave a wake in the sea, hits throw wood chips, misses splash, and a sinking ship breaks apart, each with its sound.
- Every combat number lives in `CombatConfig`. Combat decisions: [`DECISIONS.md`](DECISIONS.md) (2026-12-05, 2026-12-18).

## Post-Milestone 4 — Active Development

### Encounter UI and Hull Health V1

- Dynamic Friendly/Aggressive labels, colors and icons.
- Dynamic Befriend/Attack interaction labels.
- Encounter mode locking during resolution.
- Shared HealthBox prefab.
- Current and maximum ship HP.
- Hull-shaped health meter.
- Developer damage, repair and restore controls.
- Responsive UI containers using RectTransform and Safe Area.

### Developer controls

| Key | Action |
|---|---|
| F6 | Damage ship |
| F7 | Repair ship |
| F8 | Restore full health |

Available in Unity Editor and Development Builds only.

### Upcoming systems

- Dynamic equipped hull and synchronized hull HUD.
- Modular ship parts and persistent equipment.
- Ship upgrade and purchase mechanics.
- Pimp My Ship customization screen.
- Navigation back stack.
- Compass and minimap.
- Seeded procedural world generation.
- Wind, sail physics and water rendering.
- Combat sounds and pirate soundtrack.

Development continues through feature branches merged into `develop`. Submitted milestone branches remain unchanged.

## Post-Milestone 4 — UI Improvements V1

- Responsive RectTransform-based UI containers.
- Reusable CurrencyBox and HealthBox prefabs.
- Numeric health display with a heart icon.
- Dynamic Friendly/Aggressive labels, colors and icons.
- Improved encounter and result popup alignment.
- Tintable transparent UI sprites.

Future mechanics are tracked separately in Jira and prototyped in the Mechanics Lab. The submitted milestone-4 branch remains separate from ongoing development.

## Milestone 4 — Economy

**[Economy sheet](https://docs.google.com/spreadsheets/d/1MK3pVl9tQjG8-5nP4lOEgUonI_AhnZWor8q7vUXKwgg/edit?usp=sharing)**: one currency (coins). Per session (~3 runs): 320 coins in (stages cleared, daily gift, plundered ships), 50 out (Continue), 270 left for upgrades. Upgrade price = 150 × 1.5^(upgrade − 1). Both checks: **Yes**.

## Milestone 3 — Built to change

![All Aboard! architecture — scenes, services and initialization order](Assets/Docs/Images/architecture.png)

- **Bootstrap:** The first scene initializes `Services.Save`, then `Services.Settings`, before opening `Home`.
- **Scenes:** `Home` and `Level` navigate through `ScreenFlow`.
- **Save service:** `ISaveService` + `PlayerPrefsSaveService` persist coins; screens access storage through `Services.Save`.
- **Settings service:** `ISettingsService` + `SettingsService` persist `SoundOn` through the save interface. A reusable `SoundToggleUI` prefab displays mute/unmute sprites.
- **Assemblies:** `Game.asmdef` references `Services.asmdef`; Services never references Game. Screens never call `PlayerPrefs` directly.
- **Documentation:** `DECISIONS.md` records design choices; Eilon is completing `AGENTS.md` for the final architecture.

**Second-service PR:** Add the link here after the PR is reviewed and merged.

## Run the project

Open in **Unity 6000.6.7f1**, choose the **Android** Build Profile, and verify the enabled Scene List is `Bootstrap → Home → Level`. Run from Bootstrap or build to an Android device.

## Milestone 2 — Mobile greybox

Built phone-oriented `Home` and `Level` screens, including the HUD, ship placeholder, steering-wheel UI and Friendly/Aggressive toggle. Applied lecturer feedback to Android orientation/API, Level Canvas scaling, Back button size and Safe Area handling.

**Evidence:** [Phone recording](Assets/Docs/Videos/VID-20261111-WA0008.mp4) · [Simulator screenshot 1](Assets/Docs/Images/SimulatorScreenshot1.png) · [Simulator screenshot 2](Assets/Docs/Images/SimulatorScreenshot2.png)

## Links

[Game pitch](pitch.md) · [Decisions](DECISIONS.md) · [Economy sheet](https://docs.google.com/spreadsheets/d/1MK3pVl9tQjG8-5nP4lOEgUonI_AhnZWor8q7vUXKwgg/edit?usp=sharing) · [Agent guidelines](AGENTS.md) · [Milestone 3 branch](https://github.com/Eilon343/AllAboard/tree/milestone-3)