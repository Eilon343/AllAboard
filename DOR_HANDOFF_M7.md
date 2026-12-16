# Handoff for Dor: Milestone 7 analytics (2026-12-16)

Dor, Eilon has no Unity right now (power cut at home), so everything that could be done without
Unity is done. What is left is the code, and only you can compile and run it. **Due: Thursday
17.12, 23:59.** Branch: `feature/m7-analytics` (from `develop`).

> **Update, 2026-12-16:** Dor now owns the whole milestone. Sections 0–2 are implemented in code, with
> fixes, so the repository is the reference and not the snippets below. Continue from **section 5**.

Read `EVENTS.md` and the top entry of `DECISIONS.md` first. This page says what is done, then
exactly what to write, file by file.

**The code below was written by Claude without Unity, so it has never been compiled.** It follows
the lecture slides and our existing code, but check every line. If an SDK name does not compile
(`SetParameter(string, bool)`, `RuntimeConfig.assignmentId`, `EndUserConsent`), look it up in the
package docs, don't guess, and note it in the PR.

## 1. What is already done

| Milestone item | Points | State |
|---|---|---|
| Event plan: `EVENTS.md` | 15 | ✅ Done, pushed |
| 7 custom events in Event Manager (`development`) | part of 25 | ✅ Done: all 7 enabled, parameters and types set |
| Game Override on a Remote Config key | part of 25 | ✅ Created and **enabled** |
| `DECISIONS.md` entry for the override | 10 | ✅ Written (commit with your code) |
| Funnel in the Dashboard | 10 | 🟡 Saved as "First upgrade funnel" (Analytics ▸ Funnels); the screenshot needs data |
| Consent + `IAnalyticsService` wrapper | 15 | ❌ **Your part** |
| Events sent from the game + Event Browser screenshot | rest of 25 | ❌ **Your part** |
| `config_assigned` with `assignmentId` | rest of 25 | ❌ **Your part** |

### The events (exact names and types: they must match letter by letter)

| Event | Parameters (C# type → Dashboard type) |
|---|---|
| `level_started` | `upgrade_level` int, `coins` int |
| `encounter_started` | `time_sec` int |
| `encounter_completed` | `won` bool, `time_sec` int, `player_hp_left` int, `upgrade_level` int |
| `coins_earned` | `amount` int, `source` string |
| `upgrade_bought` | `upgrade_id` string, `new_level` int, `price` int, `coins_left` int |
| `level_quit` | `time_sec` int, `had_encounter` bool |
| `config_assigned` | `assignment_id` string, `coins_per_level` int |

A wrong name or type sends the event to **Invalid events** in Event Browser and it shows up in no
chart. int → Integer, string → String, bool → Boolean.

Friendly is being removed until combat is polished, so **send nothing from `EncounterShip`**.
Every encounter event comes from `CombatEncounter`.

### The Game Override

"Coins per level 20 vs 40": `coins_per_level` (Remote Config default **20**), 50% of all players
get **40**. Already live in `development`. The game already reads the key (`UgsConfigService`), so
no change is needed for the value itself; you only add `config_assigned` so we can tell the groups
apart in Analytics. A player keeps the same group across sessions; a reinstall (new anonymous
player) is assigned again.

### Funnel

`level_started` → `encounter_started` → `encounter_completed` → `coins_earned` →
`upgrade_bought`

## 2. What to do, in order

### Step 0: package and assembly (needs Unity)

1. Window ▸ Package Management ▸ Package Manager ▸ Unity Registry ▸ search **Analytics** ▸
   install **Analytics** (`com.unity.services.analytics`). It may already be there as a dependency.
2. Select `Assets/Scripts/Services/Services.asmdef` ▸ Assembly Definition References ▸ **+** ▸
   `Unity.Services.Analytics` ▸ Apply. This is an assembly-reference change: say it in the PR.
3. Let it compile before writing code.

### Step 1: the service (Services assembly, no Game references)

**New file `Assets/Scripts/Services/IAnalyticsService.cs`:**

```csharp
// One method per event in EVENTS.md. Screens call these; nobody else calls the Analytics SDK.
public interface IAnalyticsService
{
    void LevelStarted(int upgradeLevel, int coins);
    void EncounterStarted(int timeSec);
    void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel);
    void CoinsEarned(int amount, string source);
    void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft);
    void LevelQuit(int timeSec, bool hadEncounter);
    void ConfigAssigned(string assignmentId, int coinsPerLevel);
}
```

**New file `Assets/Scripts/Services/AnalyticsEvents.cs`:** one class per event. Write
`Unity.Services.Analytics.Event` in full: `UnityEngine.Event` also exists.

```csharp
using Unity.Services.Analytics;

// Event names and parameter names must match Event Manager (development) exactly. See EVENTS.md.
public static class AnalyticsEventNames
{
    public const string LevelStarted = "level_started";
    public const string EncounterStarted = "encounter_started";
    public const string EncounterCompleted = "encounter_completed";
    public const string CoinsEarned = "coins_earned";
    public const string UpgradeBought = "upgrade_bought";
    public const string LevelQuit = "level_quit";
    public const string ConfigAssigned = "config_assigned";
}

public class LevelStartedEvent : Unity.Services.Analytics.Event
{
    public LevelStartedEvent() : base(AnalyticsEventNames.LevelStarted) { }
    public int UpgradeLevel { set => SetParameter("upgrade_level", value); }
    public int Coins { set => SetParameter("coins", value); }
}

public class EncounterStartedEvent : Unity.Services.Analytics.Event
{
    public EncounterStartedEvent() : base(AnalyticsEventNames.EncounterStarted) { }
    public int TimeSec { set => SetParameter("time_sec", value); }
}

public class EncounterCompletedEvent : Unity.Services.Analytics.Event
{
    public EncounterCompletedEvent() : base(AnalyticsEventNames.EncounterCompleted) { }
    public bool Won { set => SetParameter("won", value); }
    public int TimeSec { set => SetParameter("time_sec", value); }
    public int PlayerHpLeft { set => SetParameter("player_hp_left", value); }
    public int UpgradeLevel { set => SetParameter("upgrade_level", value); }
}

public class CoinsEarnedEvent : Unity.Services.Analytics.Event
{
    public CoinsEarnedEvent() : base(AnalyticsEventNames.CoinsEarned) { }
    public int Amount { set => SetParameter("amount", value); }
    public string Source { set => SetParameter("source", value); }
}

public class UpgradeBoughtEvent : Unity.Services.Analytics.Event
{
    public UpgradeBoughtEvent() : base(AnalyticsEventNames.UpgradeBought) { }
    public string UpgradeId { set => SetParameter("upgrade_id", value); }
    public int NewLevel { set => SetParameter("new_level", value); }
    public int Price { set => SetParameter("price", value); }
    public int CoinsLeft { set => SetParameter("coins_left", value); }
}

public class LevelQuitEvent : Unity.Services.Analytics.Event
{
    public LevelQuitEvent() : base(AnalyticsEventNames.LevelQuit) { }
    public int TimeSec { set => SetParameter("time_sec", value); }
    public bool HadEncounter { set => SetParameter("had_encounter", value); }
}

public class ConfigAssignedEvent : Unity.Services.Analytics.Event
{
    public ConfigAssignedEvent() : base(AnalyticsEventNames.ConfigAssigned) { }
    public string AssignmentId { set => SetParameter("assignment_id", value); }
    public int CoinsPerLevel { set => SetParameter("coins_per_level", value); }
}
```

**New file `Assets/Scripts/Services/UgsAnalytics.cs`:**

```csharp
using System;
using Unity.Services.Analytics;
using UnityEngine;

// Sends events to UGS Analytics. Analytics must never break the game, so every send is guarded.
public class UgsAnalytics : IAnalyticsService
{
    void Send(Unity.Services.Analytics.Event e, string name)
    {
        try
        {
            AnalyticsService.Instance.RecordEvent(e);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"Analytics: {name}");
#endif
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Analytics: {name} not sent: {ex.GetType().Name}");
        }
    }

    public void LevelStarted(int upgradeLevel, int coins) =>
        Send(new LevelStartedEvent { UpgradeLevel = upgradeLevel, Coins = coins }, AnalyticsEventNames.LevelStarted);

    public void EncounterStarted(int timeSec) =>
        Send(new EncounterStartedEvent { TimeSec = timeSec }, AnalyticsEventNames.EncounterStarted);

    public void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel) =>
        Send(new EncounterCompletedEvent
            { Won = won, TimeSec = timeSec, PlayerHpLeft = playerHpLeft, UpgradeLevel = upgradeLevel },
            AnalyticsEventNames.EncounterCompleted);

    public void CoinsEarned(int amount, string source) =>
        Send(new CoinsEarnedEvent { Amount = amount, Source = source }, AnalyticsEventNames.CoinsEarned);

    public void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft) =>
        Send(new UpgradeBoughtEvent
            { UpgradeId = upgradeId, NewLevel = newLevel, Price = price, CoinsLeft = coinsLeft },
            AnalyticsEventNames.UpgradeBought);

    public void LevelQuit(int timeSec, bool hadEncounter) =>
        Send(new LevelQuitEvent { TimeSec = timeSec, HadEncounter = hadEncounter }, AnalyticsEventNames.LevelQuit);

    public void ConfigAssigned(string assignmentId, int coinsPerLevel) =>
        Send(new ConfigAssignedEvent { AssignmentId = assignmentId ?? "", CoinsPerLevel = coinsPerLevel },
            AnalyticsEventNames.ConfigAssigned);
}
```

**New file `Assets/Scripts/Services/DebugAnalytics.cs`:** used when UGS did not start
(offline at launch), so calls never hit an uninitialized SDK.

```csharp
using UnityEngine;

public class DebugAnalytics : IAnalyticsService
{
    public void LevelStarted(int upgradeLevel, int coins) =>
        Debug.Log($"Analytics (local): level_started upgrade_level={upgradeLevel} coins={coins}");
    public void EncounterStarted(int timeSec) =>
        Debug.Log($"Analytics (local): encounter_started time_sec={timeSec}");
    public void EncounterCompleted(bool won, int timeSec, int playerHpLeft, int upgradeLevel) =>
        Debug.Log($"Analytics (local): encounter_completed won={won} time_sec={timeSec} hp={playerHpLeft} upgrade_level={upgradeLevel}");
    public void CoinsEarned(int amount, string source) =>
        Debug.Log($"Analytics (local): coins_earned amount={amount} source={source}");
    public void UpgradeBought(string upgradeId, int newLevel, int price, int coinsLeft) =>
        Debug.Log($"Analytics (local): upgrade_bought {upgradeId} new_level={newLevel} price={price} coins_left={coinsLeft}");
    public void LevelQuit(int timeSec, bool hadEncounter) =>
        Debug.Log($"Analytics (local): level_quit time_sec={timeSec} had_encounter={hadEncounter}");
    public void ConfigAssigned(string assignmentId, int coinsPerLevel) =>
        Debug.Log($"Analytics (local): config_assigned assignment_id={assignmentId} coins_per_level={coinsPerLevel}");
}
```

**`Services.cs`:** add one line:

```csharp
public static IAnalyticsService Analytics { get; set; }
```

### Step 2: `UgsConfigService`: keep the assignmentId

Add a property and set it only on a fresh Remote fetch (the same place `Source = RemoteSource` is set):

```csharp
public string AssignmentId { get; private set; }   // Game Override group; null unless Source == Remote
```

In `FetchAsync`, next to `Economy = runtime; Source = RemoteSource;`:

```csharp
AssignmentId = config.assignmentId;
```

`config` is the `RuntimeConfig` the fetch returned. If `assignmentId` does not compile under that
name, check the Remote Config package API for `RuntimeConfig` and say so in the PR. Do not guess.

### Step 3: Bootstrap: consent, the service, config_assigned

In `Bootstrap.Start()`:

```csharp
using UnityEngine.UnityConsent;        // Unity 6.2+ (we are on 6000.6)
using Unity.Services.Core;
```

Right **after** `await Services.Auth.StartAsync();` (that is where `UnityServices.InitializeAsync`
runs, inside `UgsAuthService`):

```csharp
// Consent: Granted in development. The real consent screen comes in the privacy lesson.
EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent = ConsentStatus.Granted });
Services.Analytics = UnityServices.State == ServicesInitializationState.Initialized
    ? new UgsAnalytics()
    : new DebugAnalytics();   // offline at launch: log only, never touch the SDK
```

Right **after** `await config.FetchAsync(Services.Auth.IsSignedIn);`:

```csharp
// Only a fresh Remote fetch says which Game Override group this player is in.
if (config.Source == UgsConfigService.RemoteSource)
    Services.Analytics.ConfigAssigned(config.AssignmentId, config.Economy.coinsPerLevel);
```

Do **not** send `config_assigned` on the local fallback (offline or timeout): those players would be
counted in the wrong group. AGENTS.md's init-order list in "Architecture" needs a line for the new
service too.

### Step 4: the screens (Game assembly, only `Services.Analytics`)

`time_sec` uses `Time.timeSinceLevelLoad`: the Level scene loads when the run starts.

**`ScreenFlow.cs`**: `Play()` is the Home Play button; `Home()` is called by **two** buttons in
Level (the result popup and the other one), so `level_quit` must skip the normal end:

```csharp
public void Play()
{
    Services.Analytics?.LevelStarted(
        Services.Save.GetInt(UpgradeButton.LevelKey),
        Services.Save.GetInt(CoinCounter.Key));
    SceneManager.LoadScene("Level");
}

public void Home()
{
    // Leaving Level before the result popup is a quit; after it, the run ended normally.
    var combat = FindAnyObjectByType<CombatEncounter>();
    if (combat != null && combat.CurrentState != CombatEncounter.State.Over)
        Services.Analytics?.LevelQuit((int)Time.timeSinceLevelLoad, combat.HasStarted);

    _ = Bootstrap.SyncAsync();
    SceneManager.LoadScene("Home");
}
```

**`CombatEncounter.cs`**:

```csharp
public bool HasStarted { get; private set; }   // a fight has started at least once this run
private float _fightStartTime;
```

In `StartFight()`, at the top (an escape can start the fight again; that is not a new encounter):

```csharp
if (!HasStarted)
{
    HasStarted = true;
    _fightStartTime = Time.timeSinceLevelLoad;
    Services.Analytics?.EncounterStarted((int)Time.timeSinceLevelLoad);
}
```

In `End(bool won)`, after `CurrentState = State.Over;` (it is already guarded against running twice):

```csharp
Services.Analytics?.EncounterCompleted(
    won,
    (int)(Time.timeSinceLevelLoad - _fightStartTime),
    won ? player.Health.CurrentHp : 0,
    Services.Save.GetInt(UpgradeButton.LevelKey));
```

and inside `if (won)`, after `coinCounter.Add(...)`:

```csharp
Services.Analytics?.CoinsEarned(economy.coinsPerLevel + economy.plunderReward, "combat_win");
```

**`UpgradeButton.cs`**, in `Buy()`: read the price **before** the level changes (the cost depends
on the level):

```csharp
public const string UpgradeId = "hp";

public void Buy()
{
    if (IsMax || coins.Coins < Cost) return;
    int price = Cost;
    coins.Add(-price);
    Services.Save.SetInt(LevelKey, Level + 1);
    _ = Services.Save.PushAsync();
    Services.PlayerHealth.SetMaxHp(Economy.MaxHp(Level));
    Services.Analytics?.UpgradeBought(UpgradeId, Level, price, coins.Coins);
    Show();
}
```

The `?.` keeps the scenes working if you press Play in Level without Bootstrap.

## 3. Test it

1. Tools ▸ Play From Bootstrap. The Console should show `Bootstrap: services ready` and
   `Config: Remote (coins_per_level=20 …)` or `=40`.
2. Play one full run: Play, fight, win, back Home, buy an upgrade. Then one run where you quit to
   Home mid-fight. Console: `Analytics: <name>` for each event, once each.
3. Wait ~1 minute. Dashboard ▸ Analytics ▸ **Event Browser** (`development`) ▸ Refresh. All
   events under **Valid**. Missing? Check **Invalid** events, then compare names and types with the
   table above. Open each with `<>` and check the values.
4. **Screenshot of Event Browser** with the valid events → README.
5. Game Override: run on the Editor and the phone (or two phones) until one shows 40 coins per level
   (a win gives 45 instead of 25). Same player = same group; for a new draw, uninstall and reinstall
   the app on the phone (new anonymous player). `config_assigned` must be in Event Browser with an
   `assignment_id`.
6. **Play several runs as early as you can.** Funnels and Dashboards update **hours** later, not
   in a minute. The funnel screenshot for the README needs that data.

## 4. Submit

- README: add an "Analytics (Milestone 7)" section with the Event Browser screenshot, the funnel
  screenshot and links to `EVENTS.md` and the override entry in `DECISIONS.md`.
- `DECISIONS.md`: the override entry is already there; update its **Status** line with what you
  tested on devices.
- PR `feature/m7-analytics` → `develop` (ends with "What the AI did / what I checked"), merge, then
  cut **`milestone-7`** from `develop` and push it before Thursday 23:59.


## 5. Test run, PR and submission (replaces sections 3 and 4)

### Where the code differs from section 2
- Game cannot reference `Unity.Services.Core`, so the "is UGS ready" check is `UgsAnalytics.IsReady`.
- Consent is granted only in the Editor and development builds.
- After an offline start, analytics switches to UGS when the reconnect succeeds.
- `level_quit` is also skipped after a Friendly result; a second tap on Play or Home sends nothing.
- `encounter_completed` needs a started fight (the F6 debug key can sink the player before one).

### Test cases
The Level opens on **Friendly**. Switch to **Aggressive** and sail to the enemy, or no encounter events are sent.

| # | Do | Expect in the Console, once each |
|---|---|---|
| 1 | Start online | `Config: Remote (coins_per_level=20 or 40 …)`, `Analytics: config_assigned` |
| 2 | Play, win a fight, Home | `level_started`, `encounter_started`, `encounter_completed`, `coins_earned`; no `level_quit`. Coins go up by 25 or 45 |
| 3 | Play, lose a fight (F6 during the fight costs 10 HP), Home | `encounter_completed`; no `coins_earned`, no `level_quit` |
| 4 | Play, Back before any fight | `level_quit` (`had_encounter` false) |
| 5 | Play, start a fight, Back | `encounter_started`, `level_quit` (`had_encounter` true) |
| 6 | Escape, then fight again | Still one `encounter_started` |
| 7 | Buy an upgrade | `upgrade_bought`; `price` is the price shown before the tap, `coins_left` matches the HUD |
| 8 | Tap the upgrade without enough coins | No event |
| 9 | Start with the network off, play a run | Home and Level work, no errors, no `config_assigned`. Events show as `Analytics: …` (stored by the SDK) or `Analytics (local): …` (UGS did not initialize) |
| 10 | Friendly run to the result, Home | Only `level_started` |

### Event Browser
1. Dashboard ▸ Analytics ▸ Event Browser, environment **development**. Wait about a minute, Refresh.
2. All seven names are under **Valid**. If one is missing, look in **Invalid** and compare names and types with section 1.
3. Open the JSON of each and compare with the test run: `amount` 25 or 45, `price`, `won`, `coins_per_level`.
4. Screenshot → `Assets/Docs/Images/m7-event-browser.png`.

### Funnel
1. Analytics ▸ Funnels ▸ "First upgrade funnel". Check the five steps and their order. Step 3 has no `won` filter: a `true` filter matched nothing (see `EVENTS.md`).
2. One player must do all five steps. The first upgrade costs 150: 6 wins at 25 coins, 4 wins at 45.
3. Data arrives hours later. Each step must be at or below the one before. `coins_earned` counts only the winners of `encounter_completed`.
4. Screenshot → `Assets/Docs/Images/m7-funnel.png`.

### PR text (`feature/m7-analytics` → `develop`)

> **Milestone 7: analytics**
>
> - Seven custom events through `IAnalyticsService` (`UgsAnalytics`, `DebugAnalytics`); plan in `EVENTS.md`.
> - Consent in Bootstrap, granted only in the Editor and development builds.
> - `config_assigned` records the `coins_per_level` Game Override.
> - New package `com.unity.services.analytics` 6.3.0, and `Services.asmdef` references `Unity.Services.Analytics`.
>
> **How to test:** section 5 of `DOR_HANDOFF_M7.md`.
>
> **What the AI did:** audited the handoff, wrote the code and the docs.
> **What I checked:** _Dor: list only what you really ran_
>
> 🤖 Generated with [Claude Code](https://claude.com/claude-code)

### Submission checklist
- [ ] Unity compiles with no Console errors; edit-mode tests pass
- [ ] Test cases 1–10
- [ ] Development Build on a phone: events arrive in Event Browser
- [ ] One player with 20 and one with 40 coins per level; DECISIONS.md **Status** updated
- [ ] Both screenshots in the README, TODO lines removed
- [ ] Commit the new `.meta` files and `packages-lock.json`; leave out the Android backup folder and unrelated changes
- [ ] PR merged into `develop`
- [ ] `milestone-7` cut from `develop` and pushed before 17.12, 23:59
