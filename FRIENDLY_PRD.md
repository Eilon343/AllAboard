# PRD: Friendly Chase

Turns Friendly mode from a dice roll into a short steering challenge. Idea and choices by Eilon,
2026-12-06; starting numbers proposed by Claude and approved by Eilon on 2026-12-07.
**Status: agreed, not built.** The numbers are starting values to tune in play.

## Problem

Today Friendly is a popup: the ship stops, the player presses a button, and `friendlyWinChance`
(70%) decides the result. There is no skill and no steering. Combat V1 made Aggressive the fun
choice, so Friendly feels flat next to it, and the Friendly/Aggressive choice that the pitch is
built on loses its weight.

## Goal

Friendly becomes a **chase**: the other ship tries to get away, and the player befriends it by
staying close to it long enough. Steering is the skill, as in combat, but the feel is different:

- **Combat:** you choose the angle and bring your broadside to bear.
- **Friendly:** the other ship chooses the direction and you follow it.

### Success looks like

- A chase of about **8–15 seconds**, shorter than a fight (20–60 s).
- A player who steers well almost always succeeds, and one who doesn't steer loses.
- The player understands the rule without a tutorial: a green circle and a bar that fills up.
- Failing on purpose never pays better than choosing Aggressive in the first place.

### Non-goals

- Friendly rewards other than coins (crew, reputation, allies). Can come later.
- Different behaviour per ship type. There is one enemy type today.
- Sound and haptics (none in the game yet).
- Several ships in one run (the "option B" step from `COMBAT_DESIGN.md`).

## How it plays

1. The player sails in **Friendly** mode. A **green circle** of radius `friendlyRadius` is drawn
   around the other ship, so the player sees where to go.
2. When the player enters the circle, the chase starts. **No popup, and the player's ship keeps
   sailing.** The mode toggle locks. A "!" appears over the ship, and after `fleeReactionSeconds`
   it starts to flee. The delay lets the player get inside the circle before the ship moves away.
3. The ship flees **slightly slower than the player** (`fleeSpeedRatio`), in **zigzags**. It
   sails away from the player and turns sharply to alternate sides of that direction by
   `zigzagAngle`, every `zigzagIntervalMin`–`zigzagIntervalMax` seconds (random each leg, so it
   can't be predicted).
4. **Inside the circle** the friendship bar fills at 1 per second. **Outside**, after a
   `decayDelay` grace period, it drains at `decayRate` per second. It drains slowly and never
   resets to zero.
5. **Success:** the bar reaches `friendlyRequiredSeconds` before `friendlyTimeLimit` runs out.
   The ship stops fleeing, the circle flashes, the player gets the Friendly reward and the result
   panel shows WIN (Friendly).
6. **Failure:** time runs out. The circle turns red, the ship becomes **angry**, and Combat V1
   starts at once in `Fighting`. The enemy has loaded cannons and the player's guns are still
   reloading, so the enemy shoots first.
7. Angry fight outcomes:
   - **Win:** reduced reward (`angryRewardMultiplier` × the normal combat win).
   - **Escape:** no reward.
   - **Loss:** no reward, as in any lost fight.

### Rules that close loopholes

- **An angry ship stays angry.** If the player escapes and attacks it again, the reward is still
  reduced. Without this rule: fail on purpose → escape → switch to Aggressive → full reward.
- **One Friendly try per ship.** After a failure the ship can't be befriended again.
- **Switching to Aggressive before entering the circle** starts a normal fight with the full
  reward, as today. The toggle is locked from the moment the chase starts.

## Numbers

### Tuning (in a new `FriendlyConfig`, read through `Services.Config.Friendly`)

| Field | Start | Why this value |
|---|---|---|
| `friendlyRadius` | 4 | The portrait view is 10 units tall and about 5.6 wide at size 5. A 4-unit radius (8 across) fits in the view with the existing Focus zoom and padding, and is a little under combat `preferredDistance` (6), so "close" means closer than a fight. |
| `fleeReactionSeconds` | 1 | Without it the chase starts with the player on the edge of the circle and drops out at once. |
| `fleeSpeedRatio` | 0.8 | The ship must be slower or it can't be caught: at equal speed a pursuer never gains ground (see Research). At 0.8 and ±40° zigzags, the ship moves away at only about 0.6 × the player's speed, so a player who heads straight at it gains ground. A player who turns too late falls behind. |
| `zigzagAngle` | 40° | Large enough that a straight line won't work, small enough that the enemy's turn rate (95°/s on the prefab, slower than the player's 120°/s) can make the switch in under a second. |
| `zigzagIntervalMin` / `Max` | 1.5 / 2.5 s | Random length per leg, so the player reacts instead of memorising a pattern. About 5–8 turns per chase. |
| `friendlyRequiredSeconds` | 6 | Bar length. At a good 60–70% time inside the circle, plus the 1 s reaction, it fills in about 10–12 s, within the 8–15 s goal. |
| `friendlyTimeLimit` | 20 | Roughly 3× the bar. With the decay below, a player has to be inside more than about half the time to succeed (worked example below). |
| `decayDelay` | 1 s | Short slips don't cost anything. Overwatch waits about 5 s before capture progress decays; our whole chase is shorter, so the delay is shorter too. |
| `decayRate` | 0.5 /s | Draining at half the fill speed. Losing the ship hurts but doesn't wipe out progress. |

**Worked example** (20 s limit, 6 s bar, 1 s delay, 0.5/s decay):

- 3 s in / 2 s out, repeating: each 5 s cycle is +3 − 0.5 = **+2.5**, so the bar is full at about
  12 s. **Success.**
- 2 s in / 3 s out, repeating: each cycle is +2 − 1 = **+1**, so the bar only reaches about 4 by
  20 s. **Failure.**

### Economy (in `EconomyConfig`)

| Field | Value | Notes |
|---|---|---|
| Friendly reward | `coinsPerLevel` (20) | No new field. Same coins as a Friendly win today, but now earned by skill and with **no HP risk**. |
| `angryRewardMultiplier` | 0.5 | **New.** Angry win = floor(0.5 × (20 + 5)) = **12**. |
| `friendlyWinChance` | — | **Removed.** No longer used. |

What each path pays:

| Path | Coins | HP risk |
|---|---|---|
| Aggressive, win | 25 | yes |
| Friendly, success | 20 | none |
| Friendly, fail → angry win | 12 | yes, and the enemy shoots first |
| Friendly, fail → escape / lose | 0 | yes |

The ordering is what matters:
- **Aggressive (25) > Friendly (20):** plunder is worth fighting for.
- **Friendly (20) > angry win (12):** failing on purpose never pays.
- **Friendly has no HP risk,** so it is the safe choice for a damaged ship or a new player.

This matches the general rule of keeping a real safe option next to a riskier, better-paying one.

## Implementation notes (for the builder)

- **Speed is not set by `_maxSpeed` today.** In `ShipMotor2D`, thrust and drag balance at a
  cruise speed of about `acceleration / waterDrag` = 2.5 / 1.35 ≈ **1.9 u/s** for both ships,
  below both `_maxSpeed` values (4 and 3.5). So a lower `_maxSpeed` on the enemy prefab doesn't
  make it slower. A flee speed needs another lever, for example a `Throttle` (0–1) on
  `ShipMotor2D` that scales the acceleration, set by the pilot (0.8 while fleeing). This is
  worked out from the code; check it in Play by logging the ship's speed. It may also matter for
  combat tuning.
- **Pilot:** a flee mode in `EnemyPilot`, next to orbit and passive. The steering target is the
  away-from-player direction ± `zigzagAngle`, with a side switch on a random timer.
- **Encounter flow:** `EncounterShip` loses the popup and runs the chase with states
  `Idle → Reacting → Fleeing → Befriended | Angry`. On `Angry` it calls a new entry point on
  `CombatEncounter` that starts in `Fighting`, marks the fight as angry (for the reduced reward)
  and gives the enemy the first volley.
- **Camera:** reuse `ShipCameraFollow.Focus` during the chase.
- **UI:**
  - The circle: a ring sprite or `LineRenderer` around the ship. It brightens while the player is
    inside and turns red on failure.
  - The friendship bar above the ship, built like `EnemyHealthBar`.
  - Time left as a thin HUD bar or a shrinking ring.
- **Scene:** the Friendly popup (`_encounterPanel`, `BTN_Interact`) is no longer used. Remove it
  through the Unity CLI, not by editing YAML. The `Level.unity` warning in `COMBAT_DESIGN.md`
  (Dor's branch) still applies.

## Open decisions

1. ~~Where the tuning numbers live.~~ **Decided 2026-12-07:** a new `FriendlyConfig`
   (`Assets/Config/FriendlyConfig.asset`), one config per mode, like `CombatConfig`.
2. **The throttle on `ShipMotor2D`,** or another way to set flee speed.
3. **What the time-left indicator looks like.**

Each choice gets a `DECISIONS.md` entry, plus one for the chase design itself.

## Testing

- **Play from Bootstrap in the Editor:**
  - Succeed once by following the ship.
  - Fail once by sailing away: the angry fight starts at once and the enemy shoots first.
  - Win the angry fight: **+12** coins.
  - Fail, escape, switch to Aggressive and win: still **+12**.
  - A normal Aggressive win is still **+25**.
- **Feel check:** time five chases. Most should end in 8–15 s, and a no-steering run must fail.
- **Real-device testing** is Eilon's to mark done (60 fps with the circle and bars drawn).

## Research

There are no published numbers for this exact mechanic, so the values above are reasoned from our
own speeds and screen size, with these sources as guidance:

- At equal speed a chaser never catches up; games give the chaser a speed edge or use prediction:
  [Unreal forums](https://forums.unrealengine.com/t/ai-chasing-moving-pawn-character/136971),
  [steering behaviours: pursuit and evade](https://code.tutsplus.com/understanding-steering-behaviors-pursuit-and-evade--gamedev-2946t).
- A research model of prey that switches to zigzags to escape a chaser:
  [arXiv 1701.00284](https://arxiv.org/pdf/1701.00284).
- Capture progress waits about 5 s before it decays, rather than resetting:
  [Icy Veins, Point Capture](https://icy-veins.com/overwatch/overwatch-point-capture-assault-game-mode-guide).
- Tailing missions are often called pace-killers. Long and linear chases, sudden failure and
  missing restarts are what frustrate players; generous timers and fast retries help. Hence a
  short chase, decay instead of a reset, and a failure that turns into gameplay (the fight):
  [TV Tropes, Stalking Mission](https://tvtropes.org/pmwiki/pmwiki.php/Main/StalkingMission),
  [GamesRadar on timed sections](https://gamesradar.com/hurry-because-these-games-wont-wait-you).
- Keep a safe option next to the high-risk, high-reward one:
  [Game Developer, risk in game design](https://www.gamedeveloper.com/design/a-better-carrot-a-better-stick-on-risks-and-player-behaviorism).
