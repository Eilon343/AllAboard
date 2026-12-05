# Combat V1 Implementation Plan

> **How we work:** Eilon writes the code, one task at a time. Claude explains each task, answers
> questions and reviews the diff before the next task starts. Steps use checkboxes (`- [ ]`).

**Goal:** Aggressive mode starts a real broadside fight with one enemy ship: automatic side
cannons, cannonballs with aim assist, an enemy that fights back, and win / lose / escape endings.

**Architecture:** Small components that both ships share (`ShipCombatant`, `Broadside`,
`CannonBall`), an `EnemyPilot` that drives the same `ShipMotor2D` as the player, and one
`CombatEncounter` that runs the fight. All the maths sits in a static `CombatMath` class with
Edit Mode tests.

**Tech Stack:** Unity 6000.6.7f1, C#, URP 2D, `Rigidbody2D` physics, uGUI + TextMeshPro, Unity
Test Framework (Edit Mode).

**Spec:** [COMBAT_DESIGN.md](COMBAT_DESIGN.md)

## Global Constraints

- Every combat number is a field in `EconomyConfig` (Combat header), read through
  `Services.Config.Economy`. No numbers in scripts, except ship feel and pilot tuning on the
  components.
- `Game` may use `Services`; `Services` never uses `Game`. `ShipHealth` stays in `Services`.
- One MonoBehaviour per file, named after its class, in `Assets/Scripts/Game`.
  Prefabs in `Assets/Prefabs`.
- Screens save through `Services.Save` (coins key `CoinCounter.Key`), never `PlayerPrefs`.
- Keep every `.meta` file with its asset. No new top-level folders.
- 60 fps on Android: no `Instantiate`/`Destroy` during a fight (cannonballs are pooled).
- Ship forward is `transform.up`, so the right side is `transform.right`. In `ShipMotor2D` a
  **positive** `Steering` turns clockwise (to the right).
- Commit after each task, title line only (for example `feat: cannonball pool`).

## Review Focus

Things no task's main test covers, but that would hurt a player. Each one has a check in the
task that owns it.

1. **A ball hits the enemy's encounter trigger** (the big circle around it) and counts as a hit
   from far away. Balls must ignore trigger colliders. (Task 5)
2. **Leaving the Level mid-fight and coming back.** The player's `ShipHealth` lives across scenes.
   Any `Changed` handler that isn't removed in `OnDestroy` fires on a destroyed object and throws
   `MissingReferenceException`. (Tasks 6, 9, 10)
3. **Both ships reach 0 HP close together, or a ball lands after a ship sank.** The result must
   show once and coins must be saved once. (Tasks 6, 9)
4. **The escape timer after coming back in range.** It must reset, so 3 s away, back in range,
   then 3 s away again does not count as an escape. (Task 9)
5. **A ship's own cannonballs hitting itself** when they spawn inside its collider. (Task 5)

---

### Task 1: Combat numbers and the test assembly

**Files:**
- Modify: `Assets/Scripts/Services/EconomyConfig.cs` (new Combat header at the end)
- Modify: `Assets/Config/EconomyConfig.asset` (fill in the values in the Inspector)
- Create: `Assets/Scripts/Tests/EditMode/Tests.EditMode.asmdef`
- Create: `Assets/Scripts/Tests/EditMode/EconomyConfigTests.cs`

**Interfaces:**
- Produces (public fields on `EconomyConfig`): `float engageRange = 9`,
  `float disengageRange = 14`, `float escapeSeconds = 5`, `float cannonRange = 8`,
  `float cannonBallSpeed = 14`, `float broadsideArcDegrees = 35`, `int cannonsPerSide = 2`,
  `float playerReloadSeconds = 1.6f`, `int playerCannonDamage = 8`, `float aimAssistDegrees = 10`,
  `int enemyMaxHp = 80`, `float enemyReloadSeconds = 2.2f`, `int enemyCannonDamage = 6`.

- [ ] **Step 1: Create the test assembly** `Tests.EditMode.asmdef`:

```json
{
    "name": "Tests.EditMode",
    "references": ["Game", "Services", "UnityEngine.TestRunner", "UnityEditor.TestRunner"],
    "includePlatforms": ["Editor"],
    "overrideReferences": true,
    "precompiledReferences": ["nunit.framework.dll"],
    "autoReferenced": false,
    "defineConstraints": ["UNITY_INCLUDE_TESTS"]
}
```

- [ ] **Step 2: Write the failing test** `EconomyConfigTests.CombatDefaultsMatchDesign`:

```csharp
var c = ScriptableObject.CreateInstance<EconomyConfig>();
Assert.AreEqual(9f, c.engageRange);
Assert.AreEqual(14f, c.disengageRange);
Assert.AreEqual(5f, c.escapeSeconds);
Assert.AreEqual(80, c.enemyMaxHp);
Assert.AreEqual(2, c.cannonsPerSide);
```

- [ ] **Step 3: Run it.** Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All.
  Expected: it does not compile (`engageRange` doesn't exist yet).
- [ ] **Step 4: Add the 13 fields** to `EconomyConfig` under `[Header("Combat")]`, with the
  defaults above. Leave `aggressiveWinChance` for now; Task 9 removes it.
- [ ] **Step 5: Run the tests.** Expected: PASS.
- [ ] **Step 6:** Select `Assets/Config/EconomyConfig.asset` and check that the Combat values show
  the defaults. A field added to an existing asset gets its default on load, but save the asset
  (Ctrl+S) so the values are written into the file.
- [ ] **Step 7: Commit** `feat: combat numbers in EconomyConfig`

---

### Task 2: In-arc check

**Files:**
- Create: `Assets/Scripts/Game/CombatMath.cs` (a `public static class`, not a MonoBehaviour)
- Create: `Assets/Scripts/Tests/EditMode/CombatMathTests.cs`

**Interfaces:**
- Produces: `public static bool IsInArc(Vector2 shipPosition, Vector2 sideNormal,
  Vector2 targetPosition, float halfArcDegrees, float range)`. It returns true when the target is
  within `range` of the ship and at most `halfArcDegrees` from `sideNormal`.

- [ ] **Step 1: Write the failing tests.** Ship at `(0,0)`, `sideNormal` `(1,0)`, half-arc 35,
  range 8:
  - `TargetStraightOut_IsInArc`: target `(5,0)` → true
  - `TargetInsideArc_IsInArc`: target `(5,2)` (about 22°) → true
  - `TargetAt45Degrees_IsNotInArc`: target `(5,5)` → false
  - `TargetTooFar_IsNotInArc`: target `(9,0)` → false
  - `TargetInFront_IsNotInArc`: target `(0,5)` → false
- [ ] **Step 2: Run them.** Expected: it doesn't compile.
- [ ] **Step 3: Write `IsInArc`.** Hint: `Vector2.Distance` for the range and `Vector2.Angle`
  between `sideNormal` and `targetPosition - shipPosition` for the arc.
- [ ] **Step 4: Run them.** Expected: 5 PASS.
- [ ] **Step 5: Commit** `feat: CombatMath in-arc check`

---

### Task 3: Aim assist

**Files:**
- Modify: `Assets/Scripts/Game/CombatMath.cs`
- Modify: `Assets/Scripts/Tests/EditMode/CombatMathTests.cs`

**Interfaces:**
- Produces: `public static Vector2 AssistDirection(Vector2 baseDirection, Vector2 muzzlePosition,
  Vector2 targetPosition, Vector2 targetVelocity, float ballSpeed, float maxAssistDegrees)`.
  It returns a normalized direction.

The algorithm:
1. Predict where the target will be: `flightTime = distance / ballSpeed`, then
   `predicted = targetPosition + targetVelocity * flightTime`.
2. Take the signed angle from `baseDirection` to `predicted - muzzlePosition`
   (`Vector2.SignedAngle`).
3. Clamp that angle to ±`maxAssistDegrees`, then rotate `baseDirection` by the clamped angle
   (`Quaternion.Euler(0, 0, angle) * baseDirection`).

- [ ] **Step 1: Write the failing tests.** Base direction `(1,0)`, muzzle `(0,0)`, speed 14,
  max assist 10. Compare angles with `Vector2.SignedAngle(Vector2.right, result)`, delta 0.01:
  - `TargetOnLine_NoChange`: target `(5,0)`, velocity 0 → angle 0
  - `TargetSlightlyOff_AimsAtTarget`: target `6 * (cos 5°, sin 5°)`, velocity 0 → angle 5
  - `TargetFarOff_ClampedToMax`: target `6 * (cos 30°, sin 30°)`, velocity 0 → angle 10
  - `MovingTarget_LeadsIt`: target `(6,0)`, velocity `(0,2)` → angle 8.13
  - `ResultIsNormalized`: any case above → `result.magnitude` is 1 (delta 0.001)
- [ ] **Step 2: Run them.** Expected: it doesn't compile.
- [ ] **Step 3: Write `AssistDirection`.**
- [ ] **Step 4: Run them.** Expected: all CombatMath tests PASS.
- [ ] **Step 5: Commit** `feat: CombatMath aim assist`

---

### Task 4: Any steering source can drive a ship

**Files:**
- Create: `Assets/Scripts/Game/SteeringSource.cs`
- Modify: `Assets/Scripts/Game/ShipWheelInput.cs` (base class, `Steering` property)
- Modify: `Assets/Scripts/Game/ShipMotor2D.cs` (field type of `_wheel`)

**Interfaces:**
- Produces: `public abstract class SteeringSource : MonoBehaviour { public abstract float Steering { get; } }`.
  The value runs from -1 to +1, and positive turns right.
- `ShipWheelInput : SteeringSource` with `public override float Steering => steering;`
- `ShipMotor2D`: `[SerializeField] private SteeringSource _wheel;`. **Keep the name `_wheel`** so
  the Level scene keeps its reference.

- [ ] **Step 1: Write `SteeringSource`**, then change the two classes.
- [ ] **Step 2: Check the scene.** Open Level, select the player ship, and check that
  `ShipMotor2D ▸ Wheel` still points to the wheel object.
- [ ] **Step 3: Play from Bootstrap** (Tools ▸ Play From Bootstrap). Steering with the wheel works
  exactly as before. Run the tests: still green.
- [ ] **Step 4: Commit** `refactor: ShipMotor2D reads any SteeringSource`

---

### Task 5: Cannonballs and their pool

**Files:**
- Create: `Assets/Scripts/Game/Team.cs` with `public enum Team { Player, Enemy }`
- Create: `Assets/Scripts/Game/CannonBall.cs`
- Create: `Assets/Scripts/Game/CannonBallPool.cs`
- Create: `Assets/Sprites/Combat/CannonBall.png`, a small dark circle (64×64). Draw it yourself,
  or create it with Assets ▸ Create ▸ 2D ▸ Sprites ▸ Circle.
- Create: `Assets/Prefabs/CannonBall.prefab`. Components: `SpriteRenderer`, `CircleCollider2D`
  (Is Trigger on), `Rigidbody2D` (Body Type Kinematic), `CannonBall`. Scale it small (about 0.25).
- Modify: `Assets/Scenes/Level.unity`. Add an empty `CannonBallPool` object.

**Interfaces:**
- `CannonBall`:
  - `public void Launch(Vector2 position, Vector2 direction, Team team, int damage, float speed, float range, CannonBallPool pool)`
  - It moves through its `Rigidbody2D.linearVelocity`.
  - It goes back to the pool after it travels `range`, or after it hits a ship.
  - In `OnTriggerEnter2D(Collider2D other)` it ignores `other.isTrigger` (Review Focus 1). It finds
    `other.attachedRigidbody?.GetComponent<ShipCombatant>()` and ignores its own team (Review
    Focus 5). Task 6 adds the damage call; for now only `Debug.Log` the name of what it hit.
- `CannonBallPool`:
  - `[SerializeField] CannonBall prefab`, `[SerializeField] int size = 24`.
  - `public CannonBall Get()` and `public void Return(CannonBall ball)`.
  - It creates every ball in `Awake` (inactive). `Get` grows the pool only if it is empty, and logs
    a warning when it does.
  - Add `[ContextMenu("Test fire")]` with a method that launches one ball from the pool's position,
    upwards (direction `(0,1)`), for testing.

- [ ] **Step 1: Write `Team`, `CannonBall` and `CannonBallPool`.** Then build the prefab and put
  the pool in Level.
- [ ] **Step 2: Test in Play.** Right-click the `CannonBallPool` component ▸ Test fire. A ball
  flies up for 8 units, then disappears. Fire 30 times quickly: one warning, no errors.
- [ ] **Step 3: Check the trigger case.** Move the pool so that a ball flies through the enemy's
  big encounter circle: nothing is logged, and the ball keeps flying. Task 6 checks real hits.
- [ ] **Step 4: Commit** `feat: pooled cannonballs`

---

### Task 6: Ships that take hits

**Files:**
- Create: `Assets/Scripts/Game/ShipCombatant.cs`
- Modify: `Assets/Scripts/Game/CannonBall.cs` (call `TakeHit`)
- Create: `Assets/Scripts/Tests/EditMode/ShipHealthTests.cs`
- Modify: `Level.unity`. Add `ShipCombatant` (Team Player) to the player ship. Add
  `ShipCombatant` (Team Enemy) to the existing encounter ship, and make sure the encounter ship
  has a `Rigidbody2D` and a non-trigger hull collider.

**Interfaces:**
- `ShipCombatant`:
  - `[SerializeField] Team team`, `public Team Team`, `public ShipHealth Health { get; private set; }`,
    `public Rigidbody2D Body { get; private set; }`, `public bool IsSunk { get; private set; }`.
  - `public event System.Action<ShipCombatant> Sunk`.
  - `public void TakeHit(int damage)` does nothing if `IsSunk`.
  - `Awake`:
    - Player: `Health = Services.PlayerHealth`, then `Health.RestoreHP()`. This is the "HP full at
      run start" fix.
    - Enemy: `Health = new ShipHealth(Services.Config.Economy.enemyMaxHp)`.
  - It listens to `Health.Changed`. When `Health.IsDestroyed` it sets `IsSunk` once, disables the
    ship's `ShipMotor2D`, zeroes the velocity and invokes `Sunk` (Review Focus 3).
  - It unsubscribes in `OnDestroy` (Review Focus 2).

- [ ] **Step 1: Write the failing tests** in `ShipHealthTests`. They pin the behaviour that combat
  relies on:
  - `Hit_ReducesHp`: `new ShipHealth(80)`, `HitHP(30)` → `CurrentHp` 50
  - `Hit_StopsAtZero`: `HitHP(100)` → `CurrentHp` 0 and `IsDestroyed` true
  - `NegativeHit_Ignored`: `HitHP(-5)` → 80
  - `Restore_FillsUp`: `HitHP(30)`, then `RestoreHP()` → 80
- [ ] **Step 2: Run them.** They should already PASS, because Dor's class does this. If one
  fails, stop and tell Claude.
- [ ] **Step 3: Write `ShipCombatant`**, and call `TakeHit` from `CannonBall`.
- [ ] **Step 4: Test in Play.** Test-fire balls into the enemy (move the pool next to it). Each
  hit drops its HP by 8. Log it in `TakeHit` and remove the log afterwards. At 0, `Sunk` fires
  once.
- [ ] **Step 5: Test leaving.** Go Home with Back mid-test, start a Level again: no
  `MissingReferenceException`, and the player HP is full.
- [ ] **Step 6: Commit** `feat: ShipCombatant takes cannon hits`

---

### Task 7: Broadsides that fire on their own

**Files:**
- Create: `Assets/Scripts/Game/Broadside.cs`
- Modify: `Level.unity`. Add two child objects on the player ship, `Broadside_Left` and
  `Broadside_Right`, each with two muzzle child transforms placed on that side of the hull.

**Interfaces:**
- Consumes: `CombatMath.IsInArc`, `CombatMath.AssistDirection`, `CannonBallPool`, `ShipCombatant`.
- `Broadside`:
  - `public enum Side { Left, Right }`, `[SerializeField] ShipCombatant owner`, `[SerializeField] Side side`,
    `[SerializeField] Transform[] muzzles`, `[SerializeField] CannonBallPool pool`.
  - `public ShipCombatant Target { get; set; }`, `public bool Firing { get; set; }`,
    `public bool TargetInArc { get; private set; }` (Task 10 uses it).
  - The side normal is `owner.transform.right` for Right and `-owner.transform.right` for Left.
  - The numbers come from `Economy` by `owner.Team`: Player uses `playerReloadSeconds`,
    `playerCannonDamage` and `aimAssistDegrees`. Enemy uses `enemyReloadSeconds`,
    `enemyCannonDamage` and an assist of 0. Both use `cannonRange`, `cannonBallSpeed`,
    `broadsideArcDegrees` and `cannonsPerSide`.
  - In `Update`: compute `TargetInArc`, which is false when there is no target or the target is
    sunk. If `Firing && TargetInArc && loaded`, fire a volley. The volley fires one ball per
    muzzle (up to `cannonsPerSide`), 0.05 s apart, through a coroutine. Then reload.
  - No volley if `owner.IsSunk`.

- [ ] **Step 1: Write `Broadside`.** For this task only, set `Firing = true` and point `Target`
  at the enemy in `Start`; Task 9 takes that over.
- [ ] **Step 2: Test in Play.** Sail so the enemy is beside you: two balls fly towards it every
  1.6 s and hit. With the enemy in front of you, nothing fires. Sink it: firing stops.
- [ ] **Step 3: Commit** `feat: broadsides fire automatically`

---

### Task 8: An enemy that sails and fights

**Files:**
- Create: `Assets/Scripts/Game/EnemyPilot.cs`
- Create: `Assets/Prefabs/EnemyShip.prefab`, built from the encounter ship. It has the ship
  sprite tinted red, `Rigidbody2D`, a hull collider, `ShipMotor2D` (Wheel = its `EnemyPilot`,
  `_maxSpeed` about 6, slower than the player's 8), `EnemyPilot`, `ShipCombatant` (Enemy) and
  two `Broadside`s. Keep `EncounterShip` and its trigger on it.
- Modify: `Level.unity`. Replace the encounter ship with an `EnemyShip` instance and re-link the
  scene references (`EncounterShip` panels, toggle, pool).

**Interfaces:**
- `EnemyPilot : SteeringSource`:
  - `public ShipCombatant Target { get; set; }`, `public bool Hunting { get; set; }`.
  - `[SerializeField] float preferredDistance = 6`, `[SerializeField] float passiveSteering = 0.15f`.
    These are AI tuning values, so they stay on the component.
  - `public override float Steering`, computed in `Update`:
    - **Not hunting:** `passiveSteering`, so it circles slowly in place.
    - **Hunting:** pick a desired direction:
      - farther than `preferredDistance × 1.3` → towards the target;
      - closer than `× 0.7` → away from it;
      - in between → perpendicular to the target, on whichever side the target is already on.
        That puts the target at 90° beside it.
    - Then `steering = Mathf.Clamp(-Vector2.SignedAngle(transform.up, desired) / 45f, -1, 1)`.
      The minus sign is there because positive steering turns clockwise.

- [ ] **Step 1: Write `EnemyPilot` and build the prefab.** For this task only, set `Hunting = true`
  in `Start`, and turn on the enemy broadsides with Target = the player.
- [ ] **Step 2: Test in Play.** The enemy turns its side to you and fires. You lose HP (the HUD
  goes down). You can dodge by turning. Both ships can sink.
- [ ] **Step 3: Test passive.** With `Hunting = false`, the enemy circles slowly and never fires.
- [ ] **Step 4: Commit** `feat: enemy pilot and EnemyShip prefab`

---

### Task 9: The fight from start to end

**Files:**
- Create: `Assets/Scripts/Game/CombatEncounter.cs`
- Modify: `Assets/Scripts/Game/EncounterShip.cs`:
  - it handles only Friendly;
  - it adds `public bool IsResolved => _resolved;`;
  - `ReturnHome` also works when the combat is over.
- Modify: `Assets/Scripts/Services/EconomyConfig.cs` and the asset: remove `aggressiveWinChance`.
- Modify: `Assets/Scripts/Game/Broadside.cs` and `EnemyPilot.cs`: remove the temporary `Start`
  code from Tasks 7–8.
- Modify: `Level.unity`. Add a `Combat` object with `CombatEncounter`, and link it.

**Interfaces:**
- `CombatEncounter`:
  - References: `ShipCombatant player, enemy`, `Broadside[] playerBroadsides, enemyBroadsides`,
    `EnemyPilot pilot`, `Toggle modeToggle` (isOn = Friendly), `EncounterShip encounterShip`,
    `GameObject resultPanel`, `TMP_Text resultText`, `CoinCounter coinCounter`.
  - `public enum State { Idle, Fighting, OutOfRange, Over }`, `public State Current { get; private set; }`.
  - `Update` (does nothing in `Over`):
    - **Idle:** if Aggressive (`!modeToggle.isOn`), `!encounterShip.IsResolved` and distance ≤
      `engageRange` → start the fight. Lock the toggle, set every broadside's `Target` and
      `Firing = true`, and set `pilot.Target` and `Hunting = true`.
    - **Fighting:** if distance > `disengageRange` → OutOfRange. Set `Firing = false` and
      `escapeTimer = 0`.
    - **OutOfRange:** add to the timer. If distance ≤ `disengageRange` → Fighting, with
      `Firing = true` and the timer reset to 0 (Review Focus 4). If the timer reaches
      `escapeSeconds` → escape. Set `Firing = false`, `Hunting = false`, unlock the toggle and go
      back to Idle.
  - It listens to `enemy.Sunk` → Win, and `player.Sunk` → Lose. Both go through one `End(bool won)`,
    which runs only if not already `Over` (Review Focus 3). It unsubscribes in `OnDestroy`.
  - **Win:** add `coinsPerLevel + plunderReward` to `CoinCounter.Key` through `Services.Save`,
    call `coinCounter.Show()`, and show the result panel with the same text style as today
    (`Aggressive encounter / WIN / Stage reward / Plunder reward / +N coins`).
  - **Lose:** no coins; the result shows LOSE.
  - **Both:** stop all firing and set `Hunting = false`.
- `EncounterShip.OnTriggerEnter2D`: return early unless the toggle is on Friendly and the combat
  is `Idle`. `Interact` keeps only the Friendly roll (`friendlyWinChance`). Friendly gives no
  plunder.

- [ ] **Step 1: Write `CombatEncounter`**, change `EncounterShip`, remove `aggressiveWinChance`,
  and link the scene.
- [ ] **Step 2: Run the tests.** Expected: still green.
- [ ] **Step 3: Play from Bootstrap.** Check each of these:
  - **Win:** Aggressive, fight, sink the enemy → WIN panel, +25 coins on Home.
  - **Lose:** let it sink you → LOSE panel, coins unchanged.
  - **Next run:** HP is full again.
  - **Escape:** sail away for 5 s → firing stops, the toggle unlocks, and the enemy circles again.
    Come back on Aggressive → the fight resumes with the enemy's damage kept.
  - **Timer reset:** 3 s away, back in range, 3 s away → still fighting.
  - **Friendly:** the Friendly popup works as before, and after it resolves Aggressive never starts
    a fight.
  - **Back mid-fight:** go Home with Back, then start a new Level → no errors.
- [ ] **Step 4: Commit** `feat: CombatEncounter runs the fight`

---

### Task 10: Make it readable

**Files:**
- Create: `Assets/Scripts/Game/FiringArcView.cs`. On each player `Broadside`, it draws the arc
  outline with a `LineRenderer` (centre, then the arc points, then back to the centre; radius
  `cannonRange`, half-angle `broadsideArcDegrees`). It is faint normally and bright when
  `TargetInArc` is true. It is visible only while the fight is on: Fighting or OutOfRange.
- Create: `Assets/Scripts/Game/UI/EnemyHealthBar.cs`. It sits on a small world-space Canvas above
  the enemy, with an `Image` of type Filled, fed by `enemy.Health.Changed` like Dor's
  `HpDisplay`. It unsubscribes in `OnDestroy`.
- Create: `Assets/Scripts/Game/HitFlash.cs`. It tints the ship's `SpriteRenderer` red for 0.1 s
  when its HP goes down.
- Create: `Assets/Scripts/Game/SinkEffect.cs`. On `Sunk`, it shrinks and fades the ship over 1.5 s.
- Modify: `EnemyShip.prefab` and the player ship in `Level.unity`, to add these components.

- [ ] **Step 1: Write the four components** and add them.
- [ ] **Step 2: Play.** During a fight the arcs show and brighten when the enemy is beside you,
  the enemy bar goes down, hits flash, and a sunk ship fades away. Back mid-fight, then a new
  run: no errors.
- [ ] **Step 3: Commit** `feat: combat readability (arcs, enemy HP, hit flash, sinking)`

---

### Task 11: Tune, test on the phone, document

- [ ] **Step 1: Play 5 fights.** Tune the Combat values in the `EconomyConfig` asset (not in code)
  until a fight takes 20–60 s, good steering usually wins, and you can always dodge. Write down
  the final values.
- [ ] **Step 2: Build to the phone.** Play a fight with the Profiler attached: it holds 60 fps,
  with no GC spikes when balls fire.
- [ ] **Step 3: Add a `DECISIONS.md` entry** (Combat V1: the approaches, why 3, the escape rule)
  and a short README line. Update AGENTS.md: combat exists now, and Ship physics and encounters
  are no longer only planned.
- [ ] **Step 4: Commit and open a PR** into `develop`. Because the code is yours, end it with
  "What I wrote / how I tested it".
