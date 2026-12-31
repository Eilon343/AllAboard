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

A run is five waves of enemy ships, one ship at a time. Every ship is its own encounter, so one run sends
`level_started` once and `encounter_started` up to nine times (more after a Continue). Friendly encounters
are off; if they come back, they get a `choice` parameter then, not now.

## Events

| Event | When it's sent | Parameters (type) | Question it answers |
|---|---|---|---|
| `level_started` | The player taps Play and the Level screen opens | `upgrade_level` (int): HP upgrade level at the start<br>`coins` (int): coins the player holds | How many players start a run, and how far upgraded are they? |
| `encounter_started` | An enemy ship appears and its fight begins, once per ship | `time_sec` (int): seconds from `level_started` to this fight | How far into a run do players get? |
| `encounter_completed` | A fight ends (won: enemy sunk; lost: player sunk) | `won` (bool)<br>`time_sec` (int): seconds from `encounter_started` to the result<br>`player_hp_left` (int): player HP at the end (0 when lost)<br>`upgrade_level` (int) | Is combat too hard or too easy? Do upgrades change the win rate and fight length? |
| `coins_earned` | Coins are added: for every sunk ship, once for winning the run, and once for a watched rewarded ad | `amount` (int): coins added<br>`source` (string): `ship` (a sunk ship), `run_win` (all waves won) or `ad_double` (the reward for watching an ad on the result screen). `combat_win` was the old single fight | Is the economy balanced: how fast do coins come in, and do players watch the ad? |
| `upgrade_bought` | A purchase succeeds (`UpgradeButton.Buy`) | `upgrade_id` (string): `hp`<br>`new_level` (int)<br>`price` (int)<br>`coins_left` (int) | Does anyone use the upgrades, and after how many runs? |
| `run_ended` | The Victory or Defeat screen shows | `won` (bool): all waves won<br>`wave` (int): the wave the run ended in, 1 to 5<br>`time_sec` (int): seconds from `level_started`, without pauses<br>`continue_used` (bool): the player had already paid for Continue in this run | How far do players get, how long is a run, and do they pay to continue? |
| `level_quit` | The player leaves Level for Home before the run has a result | `time_sec` (int): seconds from `level_started`<br>`had_encounter` (bool): a fight had started in this run | Where do players give up in the middle of a run? |
| `config_assigned` | Bootstrap, right after the Remote Config fetch succeeds | `assignment_id` (string): `rc.assignmentId`<br>`coins_per_level` (int): the value this player got | Which Game Override group is this player in? |

Event Manager types: C# `int` → Integer, `string` → String, `bool` → Boolean.

### Rules for sending

- Each event is sent from exactly one place in code, so it is never counted twice.
- `encounter_started` is sent once per enemy ship (`CombatEncounter.Begin`). Count players or runs with
  `level_started`, not with encounters.
- `encounter_completed` is sent once, where the fight really ends (`CombatEncounter.End`), never in `Update`.
- `level_quit` is not sent when the player goes Home after Victory or Defeat: that run ended normally.
- `run_ended` is sent once per result screen (`RunManager.EndRun`). A run that is continued and ends again sends it
  twice: first with `continue_used` false, then true. To count runs, count only the ones with `continue_used` false.
- **Not measured yet:** the wave of a run that was quit and the booster picked send no event, and Continue sends no
  coin event. The coins paid for Continue are therefore missing from any coin balance made from these events.
- `ad_double` is sent when the reward is paid, at most once per run. An ad offered but not watched, closed early or
  not loaded sends nothing, so we cannot yet say what share of players who saw the offer took it.
- The debug WIN and LOSE buttons (Editor and development builds) end a real run, so their events look like real play.
- `config_assigned` is sent only when the config came from Remote Config now (origin `Remote`).
  When the player is in no override, `assignment_id` is the value the SDK gives (it can be empty).

## Automated test events

**Out of date (2026-12-25):** the Level scenarios were written for one enemy per level and fail on the run of
waves. The upgrade scenarios do not depend on it.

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
| `level_started` → `encounter_started` | Do players stay until the first enemy comes (1.5 s)? |
| `encounter_started` → `encounter_completed` | Do fights end (win or sink), or do players quit mid-fight? |
| `encounter_completed` → `coins_earned` | Players who sank at least one ship. It is no longer the win rate of a run: for that, count `coins_earned` with `source` = `run_win`. |
| `coins_earned` → `upgrade_bought` | Do players spend their coins? This is the step the `coins_per_level` Game Override is meant to move. |

The funnel has no `won = true` filter on `encounter_completed`: `won` is stored as `1`, and a
`true` filter matched nothing in the Dashboard. `coins_earned` already counts only players who sank a ship.

Since 2026-12-25 `coins_per_level` pays only for winning the whole run, so the 20 / 40 override reaches fewer
players than before. Do not compare its results from before and after this change.

Compare the Game Override groups by `config_assigned.coins_per_level` (20 or 40). `assignment_id` is an ID
Remote Config generates for the assignment, so it is proof of the assignment, not a group name.

## Checklist: Event Manager (`development`)

For each event above: Add New → Custom Event → name exactly as here → description = "When it's
sent" → assign each parameter with its type → Enable → Confirm. Then play, wait a minute, and check
Event Browser → Valid events (and Invalid events if it's missing).
