# EVENTS.md — the analytics event plan

Every custom event All Aboard! sends to UGS Analytics. Each event answers one question; an event
nobody will look at is noise. The names here are the names in code and in Event Manager, letter by
letter.

- **Environment:** `development` (Event Manager, Event Browser, Funnels, Game Overrides).
- **Sent through:** `Services.Analytics` (`IAnalyticsService`). Screens never call the Analytics SDK.
- **Consent:** set in Bootstrap, after `UnityServices.InitializeAsync`. No consent, nothing is sent.
  Granted only in the Editor and development builds; a release build sends nothing until there is a consent screen.
- **Naming:** snake_case, past tense. One event with a parameter, never one event per value.
- **Added by UGS for every event:** `userID`, `sessionID`, `eventTimestamp`, `platform`,
  `clientVersion`, `country`… We never send personal data (names, usernames, emails).

Friendly encounters are being removed until combat is polished, so every encounter below is a
combat encounter. If Friendly comes back, it gets a `choice` parameter then, not now.

## Events

| Event | When it's sent | Parameters (type) | Question it answers |
|---|---|---|---|
| `level_started` | The player taps Play and the Level screen opens | `upgrade_level` (int): HP upgrade level at the start<br>`coins` (int): coins the player holds | How many players start a run, and how far upgraded are they? |
| `encounter_started` | The enemy ship is met and the fight begins | `time_sec` (int): seconds from `level_started` to the encounter | Do players reach the enemy, and how long does it take? |
| `encounter_completed` | The result popup shows (won: enemy sunk; lost: player sunk) | `won` (bool)<br>`time_sec` (int): seconds from `encounter_started` to the result<br>`player_hp_left` (int): player HP at the end (0 when lost)<br>`upgrade_level` (int) | Is combat too hard or too easy? Do upgrades change the win rate and fight length? |
| `coins_earned` | Coins are added after a win, once per result | `amount` (int): coins added<br>`source` (string): `combat_win` (more sources later, e.g. `daily_reward`) | Is the economy balanced: how fast do coins come in? |
| `upgrade_bought` | A purchase succeeds (`UpgradeButton.Buy`) | `upgrade_id` (string): `hp`<br>`new_level` (int)<br>`price` (int)<br>`coins_left` (int) | Does anyone use the upgrades, and after how many runs? |
| `level_quit` | The player leaves Level for Home before the result popup | `time_sec` (int): seconds from `level_started`<br>`had_encounter` (bool): an encounter had started | Where do players give up in the middle of a run? |
| `config_assigned` | Bootstrap, right after the Remote Config fetch succeeds | `assignment_id` (string): `rc.assignmentId`<br>`coins_per_level` (int): the value this player got | Which Game Override group is this player in? |

Event Manager types: C# `int` → Integer, `string` → String, `bool` → Boolean.

### Rules for sending

- Each event is sent from exactly one place in code, so it is never counted twice.
- `encounter_started` is sent once per run, the first time the fight starts. After an escape
  the fight can start again; that is not a new encounter.
- `encounter_completed` is sent once, where the fight really ends (`CombatEncounter.End`), never in `Update`.
- `level_quit` is not sent when the player goes Home after a result (combat or Friendly): that run ended normally.
- `config_assigned` is sent only when the config came from Remote Config now (origin `Remote`).
  When the player is in no override, `assignment_id` is the value the SDK gives (it can be empty).

## Automated test events

The Analytics Lab (Tools ▸ All Aboard ▸ Analytics Lab, Editor only) plays the game by itself to check these
events. The events are sent by the game's own code, but **no person played them**.

- **How to recognise them:** `userID` is `automated-test`. Event names and parameters are the same as in real play.
- **In the dashboard they count as one player.** Leave out `userID` = `automated-test` before reading balance,
  funnel or Game Override results, and say so if a screenshot includes them.
- Starting coins and upgrade level are set by the test, so `coins`, `upgrade_level` and the pace of purchases
  say nothing about the economy. In the Defeat scenario the test sinks the player, so it says nothing about difficulty.

## Funnel

From opening a run to the first upgrade. Each step counts players, not events.

```
level_started → encounter_started → encounter_completed → coins_earned → upgrade_bought
```

| Step | Question |
|---|---|
| `level_started` → `encounter_started` | Do players find the enemy, or quit while sailing? |
| `encounter_started` → `encounter_completed` | Do fights end (win or sink), or do players escape or quit mid-fight? |
| `encounter_completed` → `coins_earned` | The win rate: `coins_earned` is sent only after a win. The biggest drop here means combat is too hard. |
| `coins_earned` → `upgrade_bought` | Do players spend their coins? This is the step the `coins_per_level` Game Override is meant to move. |

The funnel has no `won = true` filter on `encounter_completed`: `won` is stored as `1`, and a
`true` filter matched nothing in the Dashboard. `coins_earned` already counts only the winners.

Compare the Game Override groups by `config_assigned.coins_per_level` (20 or 40). `assignment_id` is an ID
Remote Config generates for the assignment, so it is proof of the assignment, not a group name.

## Checklist: Event Manager (`development`)

For each event above: Add New → Custom Event → name exactly as here → description = "When it's
sent" → assign each parameter with its type → Enable → Confirm. Then play, wait a minute, and check
Event Browser → Valid events (and Invalid events if it's missing).
