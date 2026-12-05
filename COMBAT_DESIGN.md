# Combat V1: broadside battle with one ship

Design for the first real combat in All Aboard!. Agreed with Eilon on 2026-12-05.

## Why

Today "Aggressive" is a dice roll (`aggressiveWinChance` = 45%) behind a popup. Nothing is fought
and the hull HP that Dor built never goes down. The pitch promises "Attack (automatically) to
plunder" with arcade, responsive movement. Combat V1 turns Aggressive into a short fight where
**steering is the skill**: cannons fire on their own, and the player wins by keeping the enemy
beside the ship while dodging its shots.

## What the player does

1. The player sails in **Aggressive** mode (the Friendly/Aggressive toggle) and comes near an
   enemy ship.
2. When the enemy is inside **engage range**, combat starts. There is no popup and the ship keeps
   sailing. The mode toggle locks until the fight ends.
3. The player's cannons sit on the **sides** (left and right broadsides, matching Dor's
   `cannon_left_*` / `cannon_right_*` parts). Each side fires a volley **automatically** whenever
   it is loaded and the enemy is inside that side's **firing arc** and range.
4. The enemy does the same: it sails, turns to put its side towards the player, and fires.
5. Cannonballs are real objects. They fly, hit or miss, and can be dodged. Player shots get a
   small **aim assist** (see below).
6. **Win:** enemy HP reaches 0 → it sinks, the player gets the stage reward + plunder
   (`coinsPerLevel` + `plunderReward`, today 20 + 5), and the result panel shows WIN.
7. **Lose:** player HP reaches 0 → the ship stops, no coins, result panel shows LOSE.
8. From the result panel the player returns Home (as today).
9. If the player sails beyond **disengage range**, both sides stop firing; the enemy chases.
   Coming back in range resumes the fight.
10. **Escape is a valid outcome:** staying beyond disengage range for `escapeSeconds` ends the
    fight with no reward and no penalty. The toggle unlocks, the enemy keeps its damage and goes
    back to passive, and the player may attack it again. There is no time limit otherwise.

Friendly mode is not changed: the popup and its win roll stay as they are.

**Before a fight** (builder's call, open to change): the enemy is a passive ship. It sails slowly
along its heading and never fires until the player engages it in Aggressive mode. A player who
comes close in Friendly mode gets the Friendly popup as today; a player who switches to Aggressive
while within engage range starts the fight. Once an encounter is resolved (either mode) the ship
never fights.

**Collisions** (builder's call): the hulls collide and push each other, with no ramming damage.

## Goals

- A fight of roughly 20–60 seconds where good steering clearly wins more often.
- Readable: the player sees where each broadside can shoot and when the enemy is in it.
- Both ships use the same building blocks, so a run with several ships (next step) reuses them.
- Holds 60 fps on the test phone (Galaxy S22 Ultra) during a fight.

## Non-goals (for V1)

- Several ships in one run, spawning, a run timer, the Continue (50 coins) screen. That is the
  next step ("option B") and V1 must not block it.
- Friendly mode changes, allies, diplomacy.
- Upgrades for attack or cannons, different enemy types.
- Sound, haptics, floating damage numbers, particles beyond a simple hit flash and splash.
- Dor's modular ship visuals. V1 uses the current ship sprite; the enemy is the same sprite tinted.

## Anti-goals (would make it a failure even if it works)

- Damage the player cannot avoid (getting hit no matter how they steer).
- Wins that feel random, or a fight decided in the first seconds.
- Frame drops or garbage-collector spikes from spawning cannonballs.
- The mode toggle switching in the middle of a fight.

## Approaches considered

1. **Real cannonballs**: each volley fires balls that fly sideways and hit or miss. Dodging is
   possible. Needs tuning; misses at long range can frustrate.
2. **Arc check only**: when a side is loaded and the enemy is in its arc, it is a hit; the ball
   is only an animation. Simple and predictable, but nobody can dodge, so the fight becomes
   "who stays in the arc longer".
3. **Real cannonballs with aim assist** (chosen): like 1, but when the enemy is inside the arc,
   each ball's direction is turned slightly towards where the enemy will be. Positioning feels
   rewarded, misses and dodging still exist.

Eilon chose 3.

## Design

### Building blocks (all in `Assets/Scripts/Game`, one MonoBehaviour per file)

- **`SteeringSource`**: abstract MonoBehaviour with `float Steering { get; }` (-1..+1).
  `ShipWheelInput` derives from it (no behaviour change). `ShipMotor2D` reads a
  `SteeringSource` instead of `ShipWheelInput`, so the enemy can use the same motor.
  The field keeps its name so the Level scene reference survives.
- **`EnemyPilot`** (`SteeringSource`): steers the enemy. Orbits the player: sails perpendicular
  to it (keeping it on the side it is already on) and blends in a pull towards or away from it,
  by how far it is from the preferred distance. Simple heuristic, no pathfinding.
- **`ShipCombatant`**: on each ship. Owns a `ShipHealth` (Dor's class: the player's is
  `Services.PlayerHealth`, the enemy creates its own), a team (Player/Enemy) and the
  "sunk" handling (stop the motor, disable firing, sink visual).
- **`Broadside`**: one per side per ship. Knows its side normal, arc half-angle, range, reload
  time, number of cannons, the target `ShipCombatant`. When loaded and the target is in arc and
  range, fires a volley (cannons staggered by a few hundredths of a second) and reloads.
  Fires only while combat is active.
- **`CannonBall`**: moves in a straight line at a fixed speed for at most its range, then
  splashes and returns to the pool. On hitting the *other* team's ship collider: deals damage,
  hit flash, returns to the pool. Pooled (no Instantiate/Destroy during a fight).
- **`CannonBallPool`**: a small pool created at Level start (enough for both ships' volleys).
- **`CombatEncounter`**: replaces the Aggressive branch of `EncounterShip`. Watches distance,
  starts and pauses combat (engage/disengage range), locks the toggle, listens to both
  `ShipHealth.Changed`, and on a sink shows the result panel and saves coins once.
  `EncounterShip` keeps the Friendly flow; with the toggle on Aggressive it hands over to
  `CombatEncounter`.
- **`FiringArcView`**: draws each player broadside's arc as a faint wedge beside the ship; it
  brightens when the enemy is inside it.
- **`EnemyHealthBar`**: small world-space bar above the enemy, fed by its `ShipHealth.Changed`.
- **Combat camera** (in `ShipCameraFollow`): while a fight is on, the camera frames both ships and
  zooms out as far as it needs to; after the fight it goes back to the normal size. The portrait
  view is only about 4.7 units wide, narrower than the broadside distances.

### Aim assist

When a player volley fires and the enemy is inside the arc, each ball's direction is rotated
towards the enemy's predicted position (current position + velocity × flight time), by at most
`aimAssistDegrees`. Outside the arc nothing fires, so assist never makes a shot that steering did
not set up. The enemy gets no assist (or a smaller one) so the player can dodge.

### Numbers

Every combat number is a field in a new ScriptableObject **`CombatConfig`** (in `Services`, next to
`EconomyConfig`), read through `Services.Config.Combat` and filled in on `Assets/Config/CombatConfig.asset`.
Economy numbers match the economy sheet; combat numbers are tuning, so they get their own asset.
Rewards stay in `EconomyConfig`. (AGENTS.md: numbers never live in scripts):

| Field | Starting value | Meaning |
|---|---|---|
| `engageRange` | 9 | distance that starts combat |
| `disengageRange` | 14 | distance that pauses combat |
| `cannonRange` | 8 | how far a ball flies |
| `cannonBallSpeed` | 14 | units per second |
| `broadsideArcDegrees` | 35 | half-angle of each side's arc |
| `playerReloadSeconds` | 1.5 | per side |
| `playerCannonDamage` | 8 | per ball |
| `cannonsPerSide` | 2 | balls per volley |
| `aimAssistDegrees` | 10 | player only |
| `enemyMaxHp` | 80 | |
| `enemyReloadSeconds` | 2.2 | per side |
| `enemyCannonDamage` | 5 | per ball |
| `escapeSeconds` | 5 | time out of range that ends the fight |

Starting values are guesses to tune in play. Ship feel numbers (speed, turn rate) stay on
`ShipMotor2D` in the scene as today; the enemy's motor is set slower than the player's.

`aggressiveWinChance` is no longer used and is removed. `friendlyWinChance` stays.

### Health at run start

The Level restores the player's HP to full when it starts (`Services.PlayerHealth.RestoreHP()`).
Today HP that reaches 0 stays at 0 forever; this fixes it.

### Scene and assets

- `Assets/Prefabs/EnemyShip.prefab`: sprite (current ship, tinted), `Rigidbody2D`, collider,
  `ShipMotor2D`, `EnemyPilot`, `ShipCombatant`, two `Broadside`s, `EnemyHealthBar`.
- `Assets/Prefabs/CannonBall.prefab`: small circle sprite, trigger collider, `CannonBall`.
  The circle sprite is made by us (no outside art).
- Level scene: the player ship gets `ShipCombatant` and two `Broadside`s; the existing encounter
  ship is replaced by an `EnemyShip` instance; add `CombatEncounter` and `FiringArcView`.
  Scene and prefab edits are done through the Unity CLI where possible (AGENTS.md).

## Constraints

- Unity 6000.6.7f1, URP 2D, portrait, one thumb, Android. 60 fps target.
- AGENTS.md rules: `Game` may use `Services`, never the reverse; economy numbers in `EconomyConfig`, combat tuning in `CombatConfig`;
  no new top-level folders; `.meta` files kept; screens save through `Services.Save`.
- **Dor's `feature/modular-ship-parts` also changes `Level.unity` heavily.** We start now on
  `develop` and keep scene edits small; broadsides can later fire from Dor's cannon sockets. Agree with Dor
  before merging either; whoever merges second re-applies their scene edits rather than merging
  YAML by hand.

## Testing

- No automated tests (Eilon's choice): every task is checked by playing in the Editor. The maths
  still lives in a plain static class (`CombatMath`) so it stays easy to read and check by hand.
- Play from Bootstrap: start Aggressive, fight, win once and lose once; check coins (+25 on a win,
  0 on a loss) and that HP is full again on the next run.
- Profiler on the phone during a fight: still 60 fps. Real-device testing is Eilon's to mark done.

## Left to the builder

Exact pilot heuristic and its distances, the sink and splash visuals, pool size, and the
arc-wedge drawing method, as long as they meet the goals above.

## How we build it

Eilon writes the code. Claude explains what to write and why, one small task at a time, and
reviews each step. The work is split into small tasks that each end in something testable in
the Editor, until Combat V1 works.
