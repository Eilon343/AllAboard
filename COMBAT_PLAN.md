# Combat V1 Implementation Plan

> **How we work:** Eilon writes the code, one task at a time. Claude explains each task, answers
> questions and reviews the diff before the next task starts. Steps use checkboxes (`- [ ]`).

**Goal:** Aggressive mode starts a real broadside fight with one enemy ship: automatic side
cannons, cannonballs with aim assist, an enemy that fights back, and win / lose / escape endings.

**Architecture:** Small components that both ships share (`ShipCombatant`, `Broadside`,
`CannonBall`), an `EnemyPilot` that drives the same `ShipMotor2D` as the player, and one
`CombatEncounter` that runs the fight. All the maths sits in a static `CombatMath` class.
No automated tests: every task is checked by playing in the Editor (Eilon's choice).

**Tech Stack:** Unity 6000.6.7f1, C#, URP 2D, `Rigidbody2D` physics, uGUI + TextMeshPro.

**Spec:** [COMBAT_DESIGN.md](COMBAT_DESIGN.md)

## Global Constraints

- Every combat number is a field in `CombatConfig`, read through `Services.Config.Combat`.
  Rewards stay in `EconomyConfig`. No numbers in scripts, except ship feel and pilot tuning on the
  components.
- `Game` may use `Services`; `Services` never uses `Game`. `ShipHealth` stays in `Services`.
- One MonoBehaviour per file, named after its class. Combat scripts in `Assets/Scripts/Game/Combat`.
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
   from far away. Balls must ignore trigger colliders. (Task 4)
2. **Leaving the Level mid-fight and coming back.** The player's `ShipHealth` lives across scenes.
   Any `Changed` handler that isn't removed in `OnDestroy` fires on a destroyed object and throws
   `MissingReferenceException`. (Tasks 5, 8, 10)
3. **Both ships reach 0 HP close together, or a ball lands after a ship sank.** The result must
   show once and coins must be saved once. (Tasks 5, 8)
4. **The escape timer after coming back in range.** It must reset, so 3 s away, back in range,
   then 3 s away again does not count as an escape. (Task 8)
5. **A ship's own cannonballs hitting itself** when they spawn inside its collider. (Task 4)

---

### Task 1: CombatConfig

**Files:**
- Create: `Assets/Scripts/Services/CombatConfig.cs`, a ScriptableObject like `EconomyConfig`,
  with `[CreateAssetMenu(menuName = "Game/CombatConfig")]`
- Modify: `Assets/Scripts/Services/IConfigService.cs`, adding `CombatConfig Combat { get; }`
- Modify: `Assets/Scripts/Services/ScriptableObjectConfigService.cs`. The constructor takes both
  configs: `ScriptableObjectConfigService(EconomyConfig economyConfig, CombatConfig combatConfig)`
- Modify: `Assets/Scripts/Game/Core/Bootstrap.cs`. Add `[SerializeField] CombatConfig combatConfig`, pass
  it to the constructor, and log an error if it is missing (like `economyConfig`)
- Create: `Assets/Config/CombatConfig.asset` (Create ▸ Game ▸ CombatConfig)
- Modify: `Assets/Scenes/Bootstrap.unity`. Drag the asset into Bootstrap's Combat Config field
- Modify: `DECISIONS.md`. Add an entry on why combat tuning has its own config

**Interfaces:**
- Produces: `Services.Config.Combat`, with these public fields on `CombatConfig`:
  `float engageRange = 9`, `float disengageRange = 14`, `float escapeSeconds = 5`,
  `float cannonRange = 8`, `float cannonBallSpeed = 14`, `float broadsideArcDegrees = 35`,
  `int cannonsPerSide = 2`, `float playerReloadSeconds = 1.5f`, `int playerCannonDamage = 8`,
  `float aimAssistDegrees = 10`, `int enemyMaxHp = 80`, `float enemyReloadSeconds = 2.2f`,
  `int enemyCannonDamage = 5`.
- Win rewards stay in `EconomyConfig` (`coinsPerLevel`, `plunderReward`).

- [ ] **Step 1: Write `CombatConfig`** with the 13 fields, grouped with `[Header]`s (Ranges,
  Cannons, Player, Enemy).
- [ ] **Step 2: Connect it.** Change `IConfigService`, `ScriptableObjectConfigService` and
  `Bootstrap`. The Console shows no errors.
- [ ] **Step 3: Create the asset** in `Assets/Config`, and drag it into Bootstrap's field in the
  Bootstrap scene. Save the scene and the asset.
- [ ] **Step 4: Play from Bootstrap.** There is no "drag the CombatConfig asset" error, and the game
  runs as before.
- [ ] **Step 5: Add a `DECISIONS.md` entry:** "Combat tuning in its own CombatConfig". Options:
  EconomyConfig / CombatConfig / fields on each component. Why: economy numbers match the economy
  sheet, while combat numbers are tuning, and keeping them in one asset makes them easy to tune.
- [ ] **Step 6: Commit.** Code in one commit (`feat: CombatConfig through Services.Config`), and
  the DECISIONS entry in a second one (`docs: decide CombatConfig`).

---

### Task 2: Combat maths

**Files:**
- Create: `Assets/Scripts/Game/Combat/CombatMath.cs` (a `public static class`, not a MonoBehaviour)

**Interfaces:**
- Produces:
  - `public static bool IsInArc(Vector2 shipPosition, Vector2 sideNormal, Vector2 targetPosition,
    float halfArcDegrees, float range)`: true when the target is within `range` of the ship and at
    most `halfArcDegrees` from `sideNormal`. Hint: `Vector2.Distance` and `Vector2.Angle`.
  - `public static Vector2 AssistDirection(Vector2 baseDirection, Vector2 muzzlePosition,
    Vector2 targetPosition, Vector2 targetVelocity, float ballSpeed, float maxAssistDegrees)`:
    returns a normalized direction. The algorithm:
    1. Predict where the target will be: `flightTime = distance / ballSpeed`, then
       `predicted = targetPosition + targetVelocity * flightTime`.
    2. Take the signed angle from `baseDirection` to `predicted - muzzlePosition`
       (`Vector2.SignedAngle`).
    3. Clamp that angle to ±`maxAssistDegrees`, then rotate `baseDirection` by the clamped angle
       (`Quaternion.Euler(0, 0, angle) * baseDirection`).

Worked examples to check your code by hand (ship/muzzle at `(0,0)`, side `(1,0)`, half-arc 35,
range 8, speed 14, max assist 10):

| Call | Expected |
|---|---|
| `IsInArc` target `(5,0)` | true |
| `IsInArc` target `(5,2)` (about 22°) | true |
| `IsInArc` target `(5,5)` (45°) | false |
| `IsInArc` target `(9,0)` (too far) | false |
| `IsInArc` target `(0,5)` (in front) | false |
| `AssistDirection` target 30° off, standing still | turned 10° (the max) |
| `AssistDirection` target `(6,0)` moving `(0,2)` | turned about 8° (leads it) |

- [ ] **Step 1: Write `CombatMath`.**
- [ ] **Step 2: Check it compiles.** No errors in the Console. The real check is in play in Task 6,
  when the broadsides use it.
- [ ] **Step 3: Commit** `feat: CombatMath for firing arcs and aim assist`

---

### Task 3: Any steering source can drive a ship

**Files:**
- Create: `Assets/Scripts/Game/Ship/SteeringSource.cs`
- Modify: `Assets/Scripts/Game/Ship/ShipWheelInput.cs` (base class, `Steering` property)
- Modify: `Assets/Scripts/Game/Ship/ShipMotor2D.cs` (field type of `_wheel`)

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
  exactly as before.
- [ ] **Step 4: Commit** `refactor: ShipMotor2D reads any SteeringSource`

---

### Task 4: Cannonballs and their pool

**Files:**
- Create: `Assets/Scripts/Game/Combat/Team.cs` with `public enum Team { Player, Enemy }`
- Create: `Assets/Scripts/Game/Combat/CannonBall.cs`
- Create: `Assets/Scripts/Game/Combat/CannonBallPool.cs`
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
    Focus 5). Task 5 adds the damage call; for now only `Debug.Log` the name of what it hit.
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
  big encounter circle: nothing is logged, and the ball keeps flying. Task 5 checks real hits.
- [ ] **Step 4: Commit** `feat: pooled cannonballs`

---

### Task 5: Ships that take hits

**Files:**
- Create: `Assets/Scripts/Game/Combat/ShipCombatant.cs`
- Modify: `Assets/Scripts/Game/Combat/CannonBall.cs` (call `TakeHit`)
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
    - Enemy: `Health = new ShipHealth(Services.Config.Combat.enemyMaxHp)`.
  - It listens to `Health.Changed`. When `Health.IsDestroyed` it sets `IsSunk` once, disables the
    ship's `ShipMotor2D`, zeroes the velocity and invokes `Sunk` (Review Focus 3).
  - It unsubscribes in `OnDestroy` (Review Focus 2).

- [ ] **Step 1: Write `ShipCombatant`**, and call `TakeHit` from `CannonBall`.
- [ ] **Step 2: Test in Play.** Test-fire balls into the enemy (move the pool next to it). Each
  hit drops its HP by 8. Log it in `TakeHit` and remove the log afterwards. At 0, `Sunk` fires
  once.
- [ ] **Step 3: Test leaving.** Go Home with Back mid-test, start a Level again: no
  `MissingReferenceException`, and the player HP is full.
- [ ] **Step 4: Commit** `feat: ShipCombatant takes cannon hits`

---

### Task 6: Broadsides that fire on their own

**Files:**
- Create: `Assets/Scripts/Game/Combat/Broadside.cs`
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
  - The numbers come from `Services.Config.Combat` by `owner.Team`: Player uses `playerReloadSeconds`,
    `playerCannonDamage` and `aimAssistDegrees`. Enemy uses `enemyReloadSeconds`,
    `enemyCannonDamage` and an assist of 0. Both use `cannonRange`, `cannonBallSpeed`,
    `broadsideArcDegrees` and `cannonsPerSide`.
  - In `Update`: compute `TargetInArc`, which is false when there is no target or the target is
    sunk. If `Firing && TargetInArc && loaded`, fire a volley. The volley fires one ball per
    muzzle (up to `cannonsPerSide`), 0.05 s apart, through a coroutine. Then reload.
  - No volley if `owner.IsSunk`.

- [ ] **Step 1: Write `Broadside`.** For this task only, set `Firing = true` and point `Target`
  at the enemy in `Start`; Task 8 takes that over.
- [ ] **Step 2: Test in Play.** Sail so the enemy is beside you: two balls fly towards it every
  1.5 s and hit. With the enemy in front of you, nothing fires. Sink it: firing stops.
- [ ] **Step 3: Commit** `feat: broadsides fire automatically`

---

### Task 7: An enemy that sails and fights

**Files:**
- Create: `Assets/Scripts/Game/Combat/EnemyPilot.cs`
- Create: `Assets/Prefabs/Combat/EncounterShip.prefab`, built from the encounter ship. It has the
  ship sprite tinted red, `Rigidbody2D`, a hull collider, `ShipMotor2D` (Wheel = its `EnemyPilot`,
  `_maxSpeed` 3.5 and `_acceleration` 2.5, a little slower than the player's 4 / 2.5 so escape
  is possible), `EnemyPilot`, `ShipCombatant` (Enemy) and two `Broadside`s. Keep `EncounterShip`
  and its trigger on it.
- Modify: `Level.unity`. The encounter ship becomes an instance of that prefab, with its scene
  references (`EncounterShip` panels, toggle, pool) kept as scene overrides.

**Interfaces:**
- `EnemyPilot : SteeringSource`:
  - `public ShipCombatant Target { get; set; }`, `public bool Hunting { get; set; }`.
  - `[SerializeField] float preferredDistance = 6`, `[SerializeField] float passiveSteering = 0.15f`.
    These are AI tuning values, so they stay on the component.
  - `public override float Steering`, computed in `Update`:
    - **Not hunting** (or no target, or the target sank): `passiveSteering`, so it circles.
    - **Hunting:** blend two directions, so it orbits the target instead of charging and fleeing:
      - `tangent`: perpendicular to the target, on whichever side the target is already on.
        That puts the target at 90° beside it.
      - plus `dir × Clamp(distanceError × 2, -2, 2)`, with `distanceError =
        (distance - preferredDistance) / preferredDistance`: it pulls in when too far and pushes
        out when too close.
      - A first version switched between three modes (towards / away / side-on). In Play it
        overshot the middle band and was side-on only 8% of the time; the blend gets about 50%.
    - Then `steering = Mathf.Clamp(-Vector2.SignedAngle(transform.up, desired) / 45f, -1, 1)`.
      The minus sign is there because positive steering turns clockwise.

- [ ] **Step 1: Write `EnemyPilot` and build the prefab.** For this task only, set `Hunting = true`
  in `Start`, and turn on the enemy broadsides with Target = the player.
- [ ] **Step 2: Test in Play.** The enemy turns its side to you and fires. You lose HP (the HUD
  goes down). You can dodge by turning. Both ships can sink.
- [ ] **Step 3: Test passive.** With `Hunting = false`, the enemy circles slowly and never fires.
- [ ] **Step 4: Commit** `feat: enemy pilot and EncounterShip prefab`

---

### Task 8: The fight from start to end

**Files:**
- Create: `Assets/Scripts/Game/Combat/CombatEncounter.cs`
- Create: `Assets/Scripts/Game/UI/EncounterResultUI.cs`, on `PNL_Result`. The one place that
  writes and shows the result popup, used by both the Friendly encounter and the fight:
  `public void Show(string choice, bool won, int stageReward, int plunderReward)` sets the text
  (same style as today) and activates the panel. It does not touch coins.
- Modify: `Assets/Scripts/Game/Encounter/EncounterShip.cs`:
  - it handles only Friendly, and shows its result through `EncounterResultUI`;
  - it adds `public bool IsResolved => _resolved;`;
  - `ReturnHome` is removed: `BTN_ReturnHome` calls `ScreenFlow.Home` (on `SCRPT_SceneFlow`) directly, because the result
    panel only shows once the encounter or fight is over.
- Modify: `Assets/Scripts/Services/EconomyConfig.cs` and the asset: remove `aggressiveWinChance`.
- Modify: `Assets/Scripts/Game/Combat/Broadside.cs` and `EnemyPilot.cs`: remove the temporary `Start`
  code from Tasks 6–7.
- Modify: `Level.unity`. Add a `Combat` object with `CombatEncounter`, and link it.

**Interfaces:**
- `CombatEncounter`:
  - References: `ShipCombatant player, enemy`, `Broadside[] playerBroadsides, enemyBroadsides`,
    `EnemyPilot pilot`, `Toggle modeToggle` (isOn = Friendly), `EncounterShip encounterShip`,
    `EncounterResultUI resultUI`, `CoinCounter coinCounter`.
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
  - **Win:** `coinCounter.Add(coinsPerLevel + plunderReward)` (it saves through `Services.Save`
    and refreshes the HUD), then `resultUI.Show("Aggressive", true, coinsPerLevel, plunderReward)`.
  - **Lose:** no coins; the result shows LOSE.
  - **Both:** stop all firing and set `Hunting = false`.
- `EncounterShip.OnTriggerEnter2D`: return early unless the toggle is on Friendly and the combat
  is `Idle`. `Interact` keeps only the Friendly roll (`friendlyWinChance`). Friendly gives no
  plunder.

- [ ] **Step 1: Write `CombatEncounter`**, change `EncounterShip`, remove `aggressiveWinChance`,
  and link the scene.
- [ ] **Step 2: Play from Bootstrap.** Check each of these:
  - **Win:** Aggressive, fight, sink the enemy → WIN panel, +25 coins on Home.
  - **Lose:** let it sink you → LOSE panel, coins unchanged.
  - **Next run:** HP is full again.
  - **Escape:** sail away for 5 s → firing stops, the toggle unlocks, and the enemy circles again.
    Come back on Aggressive → the fight resumes with the enemy's damage kept.
  - **Timer reset:** 3 s away, back in range, 3 s away → still fighting.
  - **Friendly:** the Friendly popup works as before, and after it resolves Aggressive never starts
    a fight.
  - **Back mid-fight:** go Home with Back, then start a new Level → no errors.
- [ ] **Step 3: Commit** `feat: CombatEncounter runs the fight`

---

### Task 9: A camera that keeps both ships on screen

The portrait camera (`orthographicSize` 5) shows only about 4.7 units across, but a broadside
fight happens 6–8 units to the side, so the enemy is often off screen. While a fight is on, the
camera zooms out and frames both ships; when it ends, it goes back.

**Files:**
- Modify: `Assets/Scripts/Game/Ship/ShipCameraFollow.cs`.
- Modify: `Assets/Scripts/Game/Combat/CombatEncounter.cs`: set the focus when the fight starts,
  and clear it on escape, win and lose.
- Modify: `Level.unity`: link the camera in `CombatEncounter`.

**Interfaces:**
- `ShipCameraFollow`:
  - `public Transform Focus { get; set; }`: a second thing to keep on screen (null = normal follow).
  - `[SerializeField] float _combatPadding = 2f` and
    `[SerializeField, Min(0.01f)] float _zoomSmoothTime = 0.5f`. These are camera feel, so they
    stay on the component like the other camera fields.
  - The base size is the camera's `orthographicSize`, read in `Awake`.
  - With a `Focus`: aim at the midpoint between the ship and the focus (no look-ahead), and grow
    the size so both fit: `needed = max(|dy| / 2, |dx| / 2 / aspect) + _combatPadding`,
    `target size = max(base, needed)`.
  - Without one: today's follow, and the size goes back to the base.
  - Smooth the size with `Mathf.SmoothDamp` (`_zoomSmoothTime`), the same way the position uses
    `Vector3.SmoothDamp`.
- `CombatEncounter`: `[SerializeField] ShipCameraFollow cameraFollow`. It sets
  `Focus = enemy.transform` when the fight starts, and `null` on escape, win and lose.

- [ ] **Step 1: Change `ShipCameraFollow`**, and set and clear `Focus` in `CombatEncounter`.
- [ ] **Step 2: Play.** Normal sailing looks the same as before. When the fight starts, the camera
  zooms out smoothly and both ships stay on screen while you circle. After an escape or a win it
  zooms back in smoothly. Back mid-fight, then a new run: the camera starts at the normal size.
- [ ] **Step 3: Commit** `feat: combat camera keeps both ships on screen`

---

### Task 10: Make it readable

**Files:**
- Create: `Assets/Scripts/Game/Combat/FiringArcView.cs`. On each player `Broadside`, it draws the arc
  outline with a `LineRenderer` (centre, then the arc points, then back to the centre; radius
  `cannonRange`, half-angle `broadsideArcDegrees`). It is faint normally and bright when
  `TargetInArc` is true. It is visible only while the fight is on: Fighting or OutOfRange.
- Create: `Assets/Scripts/Game/UI/EnemyHealthBar.cs`. It sits on a small world-space Canvas above
  the enemy, with an `Image` of type Filled, fed by `enemy.Health.Changed` like Dor's
  `HpDisplay`. It unsubscribes in `OnDestroy`.
- Create: `Assets/Scripts/Game/Combat/HitFlash.cs`. It tints the ship's `SpriteRenderer` red for 0.1 s
  when its HP goes down.
- Create: `Assets/Scripts/Game/Combat/SinkEffect.cs`. On `Sunk`, it shrinks and fades the ship over 1.5 s.
- Modify: `EnemyShip.prefab` and the player ship in `Level.unity`, to add these components.

- [ ] **Step 1: Write the four components** and add them.
- [ ] **Step 2: Play.** During a fight the arcs show and brighten when the enemy is beside you,
  the enemy bar goes down, hits flash, and a sunk ship fades away. Back mid-fight, then a new
  run: no errors.
- [ ] **Step 3: Commit** `feat: combat readability (arcs, enemy HP, hit flash, sinking)`

---

### Task 11: Tune, test on the phone, document

- [ ] **Step 1: Play 5 fights.** Tune the values in the `CombatConfig` asset (not in code)
  until a fight takes 20–60 s, good steering usually wins, and you can always dodge. Write down
  the final values.
- [ ] **Step 2: Build to the phone.** Play a fight with the Profiler attached: it holds 60 fps,
  with no GC spikes when balls fire.
- [ ] **Step 3: Add a `DECISIONS.md` entry** (Combat V1: the approaches, why 3, the escape rule)
  and a short README line. Update AGENTS.md: combat exists now, and Ship physics and encounters
  are no longer only planned.
- [ ] **Step 4: Commit and open a PR** into `develop`. Because the code is yours, end it with
  "What I wrote / how I tested it".
