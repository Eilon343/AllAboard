# Friendly Chase Implementation Plan

> **How we work:** Eilon writes the code, one task at a time. Claude explains each task, answers
> questions and reviews the diff before the next task starts. Steps use checkboxes (`- [ ]`).

**Goal:** Friendly mode becomes a chase. The other ship flees in zigzags, and the player
befriends it by staying inside its green circle long enough. If time runs out, the ship turns
angry and a fight with a reduced reward starts.

**Architecture:**
- `EncounterShip` runs the chase as a small state machine.
- `EnemyPilot` gets a flee mode that drives the same `ShipMotor2D`, through a new throttle.
- `CombatEncounter` gets an "angry" start.
- The maths sits in a static class, like `CombatMath`.
- No automated tests: every task is checked by playing in the Editor (Eilon's choice).

**Spec:** [FRIENDLY_PRD.md](FRIENDLY_PRD.md) (numbers approved 2026-12-07)

## Global Constraints

- **Numbers:** every chase number is a config field, never a literal in a script. Rewards go in
  `EconomyConfig`.
- **Assemblies:** `Game` may use `Services`; `Services` never uses `Game`.
- **Files:** one MonoBehaviour per file, named after its class. Chase scripts go in
  `Assets/Scripts/Game/Encounter`, UI scripts in `Game/UI`. Keep every `.meta` file.
- **Scenes:** edit scenes and prefabs through the Unity CLI where you can. `Level.unity` is also
  changed on Dor's branch, so keep scene edits small and agree with Dor before merging.
- **Directions:** the ship's forward is `transform.up`. A **positive** `Steering` turns right.
- **Commits:** commit after each task, title line only. Code and docs go in separate commits.

## Review Focus

These are bugs no task's main test would catch, but a player would hit. Each one has a check in
the task that owns it.

1. **Inside the circle is a distance check, not a trigger.** The ship's existing trigger circles
   (radius 3 and 5.66) are not the 4-unit friendly circle. (Task 5)
2. **The loophole:** fail → escape → switch to Aggressive → full reward. An angry ship must pay
   the reduced reward forever. (Task 6)
3. **The result shows once and coins are saved once,** even if the time runs out on the same frame
   the bar fills. (Task 5)
4. **The toggle stays locked** from the start of the chase until the result. (Tasks 5, 6)
5. **The throttle is reset** when the ship stops fleeing. Otherwise an angry enemy fights at 80%
   speed. (Tasks 4, 6)

---

### Task 1: FriendlyConfig

**Files:**
- Create: `Assets/Scripts/Services/FriendlyConfig.cs`, a ScriptableObject like `CombatConfig`,
  with `[CreateAssetMenu(menuName = "Game/FriendlyConfig")]`
- Modify: `Assets/Scripts/Services/IConfigService.cs`. Add `FriendlyConfig Friendly { get; }`.
- Modify: `Assets/Scripts/Services/ScriptableObjectConfigService.cs`. The constructor takes a
  third config.
- Modify: `Assets/Scripts/Game/Core/Bootstrap.cs`. Add `[SerializeField] FriendlyConfig
  friendlyConfig`, pass it to the constructor, and log an error if it is missing (like the
  other two).
- Create: `Assets/Config/FriendlyConfig.asset` (Create ▸ Game ▸ FriendlyConfig), then drag it
  into Bootstrap's field in `Assets/Scenes/Bootstrap.unity`.

**Interfaces:**
- Produces: `Services.Config.Friendly`, with these public fields:
  - `friendlyRadius = 4`
  - `fleeReactionSeconds = 1`
  - `fleeSpeedRatio = 0.8f`
  - `zigzagAngle = 40`
  - `zigzagIntervalMin = 1.5f`, `zigzagIntervalMax = 2.5f`
  - `friendlyRequiredSeconds = 6`
  - `friendlyTimeLimit = 20`
  - `decayDelay = 1`
  - `decayRate = 0.5f`
- Modify: `Assets/Scripts/Services/EconomyConfig.cs`. Add `angryRewardMultiplier = 0.5f`.
  Don't remove `friendlyWinChance` yet: `EncounterShip` still uses it until Task 5.
  Add it to the economy sheet too.
- Modify: `AGENTS.md`. Fix the Bootstrap init line (three configs) and add `FriendlyConfig` under
  `IConfigService`.
- Modify: `DECISIONS.md`. Add "Chase tuning in its own FriendlyConfig" (options: CombatConfig /
  EncounterConfig / FriendlyConfig).

- [ ] **Step 1: Write `FriendlyConfig`** with the 10 fields.
- [ ] **Step 2: Connect it.** Change `IConfigService`, `ScriptableObjectConfigService` and
  `Bootstrap`. The Console shows no errors.
- [ ] **Step 3: Create the asset and drag it into Bootstrap.** Add `angryRewardMultiplier`, then
  check `EconomyConfig.asset` in the Inspector.
- [ ] **Step 4: Play from Bootstrap.** There is no "missing FriendlyConfig" error, and the game
  runs as before.
- [ ] **Step 5: Commit** (`feat: FriendlyConfig through Services.Config`, then
  `docs: decide FriendlyConfig`).

---

### Task 2: A throttle on the motor

**Why:** the PRD found that `_maxSpeed` doesn't set the speed. Cruise speed is about
`acceleration / waterDrag`, roughly 1.9 u/s for both ships. Check this before changing anything.

**Files:**
- Modify: `Assets/Scripts/Game/Ship/ShipMotor2D.cs`

**Interfaces:**
- Produces: `public float Throttle { get; set; }` (clamped to 0..1, default 1). It scales the
  forward thrust only, so turning doesn't change.

- [ ] **Step 1: Measure.** Log `_body.linearVelocity.magnitude` for a few seconds of straight
  sailing, for both ships. Write down the cruise speed you see.
- [ ] **Step 2: Add `Throttle`,** then remove the log.
- [ ] **Step 3: Test.** Set Throttle to 0.8 on the enemy in Play mode. Its cruise speed drops to
  about 80% of what you measured. Set it back to 1 and nothing else changes.
- [ ] **Step 4:** add a `DECISIONS.md` entry (open decision 2).
- [ ] **Step 5: Commit** (`feat: ship motor throttle`, then `docs: decide motor throttle`).

---

### Task 3: Chase maths

**Files:**
- Create: `Assets/Scripts/Game/Encounter/ChaseMath.cs` (a static class, no MonoBehaviour)

**Interfaces:**
- `float StepProgress(float progress, bool inside, float timeOutside, float dt, FriendlyConfig c)`:
  - inside: adds `dt`;
  - outside, after `decayDelay`: subtracts `decayRate * dt`;
  - never goes below 0.
- `Vector2 FleeDirection(Vector2 fromPlayer, int zigzagSide, float zigzagAngle)`: the
  away-from-player direction, rotated by ±`zigzagAngle`.

- [ ] **Step 1: Write both functions.**
- [ ] **Step 2: Check by hand.** Run the PRD's worked example (3 s in / 2 s out) through
  `StepProgress` in a temporary `Start()` log: the bar reaches 6 at about 12 s.
- [ ] **Step 3: Commit** (`feat: chase maths`).

---

### Task 4: The enemy flees

**Files:**
- Modify: `Assets/Scripts/Game/Combat/EnemyPilot.cs`. Add a flee mode next to hunting and
  passive.

**Interfaces:**
- Produces: `public bool Fleeing { get; set; }`.
- While fleeing:
  - The pilot steers towards `ChaseMath.FleeDirection` and flips `zigzagSide` after a random
    `zigzagIntervalMin`–`Max` seconds.
  - It sets its motor's `Throttle` to `fleeSpeedRatio`, and back to 1 when fleeing stops.

- [ ] **Step 1: Write the flee mode.**
- [ ] **Step 2: Test.** Make `Fleeing` true for now (a temporary `[SerializeField]` or the
  Debug Inspector) and sail after it:
  - It runs away in zigzags.
  - A player heading straight at it slowly gains ground.
  - A player who turns late loses it.
- [ ] **Step 3: Check Review Focus 5.** Turn `Fleeing` off: the throttle is 1 again.
- [ ] **Step 4: Commit** (`feat: enemy flee mode`).

---

### Task 5: The chase from start to end

**Files:**
- Modify: `Assets/Scripts/Game/Encounter/EncounterShip.cs`. Replace the popup and the
  `friendlyWinChance` roll with the chase.
- Modify: `Assets/Scenes/Level.unity`. Remove the Friendly popup (`_encounterPanel`,
  `BTN_Interact`) through the Unity CLI.

**Interfaces:**
- States: `Idle → Reacting → Fleeing → Befriended | Angry`.
- Idle → Reacting when the toggle is on Friendly, the fight is Idle, and the **distance** is at
  most `friendlyRadius`. Lock the toggle here.
- Reacting → Fleeing after `fleeReactionSeconds`. Set `pilot.Fleeing = true`.
- Each frame in Fleeing:
  - update the bar with `ChaseMath.StepProgress`;
  - when it reaches `friendlyRequiredSeconds` → Befriended: add `coinsPerLevel`, show the result
    and stop fleeing;
  - when `friendlyTimeLimit` runs out first → Angry. For now just log `Angry` (Task 6 wires it).
- Keep `IsResolved`. `CombatEncounter` still reads it.

- [ ] **Step 1: Write the state machine.** Leave `friendlyWinChance` unused for now.
- [ ] **Step 2: Remove the popup from the scene.** Check that the Console shows no missing
  references.
- [ ] **Step 3: Test.**
  - Follow the ship until the bar fills: **+20** coins, the result shows once.
  - Sail away: "Angry" is logged.
- [ ] **Step 4: Check Review Focus 1, 3 and 4.**
  - The chase starts at 4 units, not at the trigger.
  - The result appears once.
  - The toggle can't be switched during the chase.
- [ ] **Step 5:** remove `friendlyWinChance` from `EconomyConfig` and its asset.
- [ ] **Step 6: Commit** (`feat: friendly chase`).

---

### Task 6: The angry fight

**Files:**
- Modify: `Assets/Scripts/Game/Combat/CombatEncounter.cs`
- Modify: `Assets/Scripts/Game/Combat/Broadside.cs`. Add `public void StartReloading()`, which
  starts the side's reload timer.
- Modify: `EncounterShip.cs`. On Angry, call the new method.

**Interfaces:**
- Produces: `public void StartAngryFight()`. It:
  - sets an `_angry` flag;
  - starts the fight in `Fighting`;
  - calls `StartReloading()` on the player's broadsides, so the enemy fires first.
- `End(true)` pays `floor(angryRewardMultiplier × (coinsPerLevel + plunderReward))` while
  `_angry` is set, and shows those coins.
- `_angry` survives `Escape()`. Re-attacking from Idle while the ship is angry also pays the
  reduced reward.

- [ ] **Step 1: Write it,** and wire `EncounterShip` to call it on Angry.
- [ ] **Step 2: Test.**
  - Fail the chase: the fight starts at once and the enemy fires first.
  - Win: **+12** coins.
- [ ] **Step 3: Check Review Focus 2 and 5.**
  - Fail, escape, switch to Aggressive and win again: still **+12**.
  - The angry enemy sails at full speed.
- [ ] **Step 4: Check the normal path.** A normal Aggressive win still pays **+25**.
- [ ] **Step 5: Commit** (`feat: angry fight after a failed chase`).

---

### Task 7: Make it readable

**Files:**
- Create: `Assets/Scripts/Game/UI/FriendlyCircleView.cs`. A ring of radius `friendlyRadius`
  around the ship, drawn with a `LineRenderer` or a ring sprite made by us. It is:
  - faint green in Idle while the toggle is on Friendly;
  - bright green while the player is inside;
  - red on Angry;
  - hidden when the encounter is over.
- Create: `Assets/Scripts/Game/UI/FriendshipBar.cs`. A bar above the ship, built like
  `EnemyHealthBar` (the bar's progress, plus the time left).
- Modify: `EncounterShip.cs`. Expose `Progress01`, `TimeLeft01` and `State` for the views. Show
  the "!" during Reacting. Set `ShipCameraFollow.Focus` during the chase.

- [ ] **Step 1: Write the circle,** then check it at every state.
- [ ] **Step 2: Write the bar and the time left,** then check they track the chase.
- [ ] **Step 3: Add the camera focus.** Both ships stay on screen during the chase.
- [ ] **Step 4: Commit** (`feat: friendly chase visuals`).

---

### Task 8: Tune, test on the phone, document

- [ ] **Step 1: Feel check.**
  - Time five chases: most end in 8–15 s.
  - A run without steering fails.
  - Tune only through the config assets.
- [ ] **Step 2: Profile on the phone.** 60 fps during a chase. Eilon marks real-device testing
  done.
- [ ] **Step 3: Update the docs.**
  - `AGENTS.md`: Friendly is a chase, the new fields, the throttle.
  - `README.md`.
  - `FRIENDLY_PRD.md`: record any tuned values.
- [ ] **Step 4: Commit the docs** (`docs: friendly chase in AGENTS and README`), then open a PR
  from `feature/friendly-chase` into `develop`. End it with "What the AI did / what I checked".
