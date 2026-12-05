# Handoff for Dor: after Combat V1 (2026-12-05)

Dor, a lot changed while you were away. This page says what changed and how to keep working
without losing your modular-ship work. Read `AGENTS.md`, `DECISIONS.md` (top entries) and
`COMBAT_DESIGN.md` after this.

## 1. What changed

**Branches**
- `develop` is the working branch. Every feature branch starts from `develop` and goes back in
  through a pull request. `main` only gets `develop` when a milestone is done.
- `milestone-3`, `milestone-4` and `milestone-5` are submitted. Never commit to them.
- Old merged branches were deleted. Your `feature/modular-ship-parts` is still there, untouched.

**Script folders.** Game scripts moved into one folder per system inside `Assets/Scripts/Game`:
`Core` (Bootstrap, ScreenFlow, SafeAreaFitter), `Ship` (motor, wheel, camera, SteeringSource),
`World` (EndlessOcean2D), `Encounter`, `Combat`, `UI` and `Debug`. They moved with their `.meta`
files, so nothing in your scenes or prefabs breaks. `Boostrap.cs` is now `Bootstrap.cs`.
New scripts go in their system's folder.

**Combat V1** (all of it in `Assets/Scripts/Game/Combat`)
- Aggressive mode is now a real fight, not a chance roll. Sail close to the red enemy ship with
  the toggle on Aggressive and the fight starts.
- Both ships fire broadsides on their own when the other ship is beside them and in range.
  The player's skill is steering into position. The player gets a small aim assist.
- Sink the enemy: you get `coinsPerLevel + plunderReward`. Stay out of range for 5 seconds:
  you escape with nothing. One fight per level.
- The camera zooms out during a fight to keep both ships on screen.
- Hit flash, a sinking effect and a health bar over the enemy.

| Script | What it does |
|---|---|
| `CombatEncounter` | Runs the fight in Level: Idle → Fighting → OutOfRange → Over |
| `ShipCombatant` | On both ships: team, health, `Sunk` event |
| `Broadside` | One per side; fires a volley when the target is in its arc and range |
| `CannonBall`, `CannonBallPool` | Pooled cannonballs (no garbage during a fight) |
| `EnemyPilot` | Steers the enemy around the player at a set distance |
| `CombatMath`, `Team` | Pure helpers |
| `HitFlash`, `SinkEffect` | Feedback on the ship's root `SpriteRenderer` |
| `UI/EnemyHealthBar`, `UI/EncounterResultUI` | Enemy HP bar; the one result popup for every outcome |

**Config.** Every combat number is in `Assets/Config/CombatConfig.asset`, read through
`Services.Config.Combat`. Rewards stay in `EconomyConfig`. To tune combat, change the asset,
never the scripts. `aggressiveWinChance` is gone from `EconomyConfig`.

**Things you knew that are different now**
- `EncounterShip` handles **only Friendly**. Aggressive is `CombatEncounter`.
- The enemy is a prefab: `Assets/Prefabs/Combat/EncounterShip.prefab` (red, slower than the player:
  3.5 vs 4).
- The result popup is `PNL_Result` with `EncounterResultUI`. `BTN_ReturnHome` calls `ScreenFlow`.
- `ShipCameraFollow` has a `Focus` target and a `MaxSize`; `EndlessOcean2D` covers that max zoom.
- Firing-arc markers on the water were tried and dropped on purpose (see `DECISIONS.md`).
- `Services.PlayerHealth` (`ShipHealth`) holds the player's HP across scenes; combat damages it.

## 2. How you keep working

```powershell
git fetch origin
git switch develop
git pull
```

Open Unity, let it import, then use **Tools ▸ Play From Bootstrap** and play Level. Try both
toggles: Friendly near the ship, and Aggressive for a fight. Then branch for new work:

```powershell
git switch -c feature/<name>
```

Commit small, push, open a PR into `develop`. A PR made with AI ends with
"What the AI did / what I checked"; one written by hand ends with "What I wrote / how I tested it".

## 3. Your branch `feature/modular-ship-parts`

It has one WIP commit (`91255f1`, "assemble modular ship visuals and attachment sockets") on top of
PR #9, from before the folder move and combat. It changes:

- `Assets/Scenes/Level.unity`: about 1,070 added lines (ShipVisual, Hull, Sails, Cannons
  FL/FR/RL/RR, Sockets, Flags, IMG_ModeIcon)
- `Assets/Prefabs/UI/HealthBox.prefab`, `hull.png.meta`
- `Packages/manifest.json` and `packages-lock.json`: adds `com.unity.vectorgraphics`
  (`3.0.0-preview.7`) and moves the `com.unity.pipeline` line

**`Level.unity` will conflict.** Combat also changed Level a lot (about 675 lines), and Unity
scene YAML does not merge well by hand. Suggested way:

1. Back up your work first: `git switch feature/modular-ship-parts`, then
   `git branch backup/modular-ship-parts`.
2. In Unity, on your branch, make your `ShipVisual` hierarchy a **prefab**
   (e.g. `Assets/Prefabs/Ship/ShipVisual.prefab`) and commit it. A prefab is a separate file, so it
   survives the merge.
3. Merge develop: `git merge develop`. For the scene, take develop's version:
   `git checkout --theirs Assets/Scenes/Level.unity`, then `git add` it.
4. In Unity, drag your `ShipVisual` prefab back under the player ship in Level and save. Re-add
   anything else from your scene changes (IMG_ModeIcon).
5. Play a fight before you commit.

Check two things while you do it:
- **Packages:** ask Eilon before adding `com.unity.vectorgraphics`. It is a preview package; say in
  the PR why you need it. Keep `com.unity.pipeline` as it is on develop.
- **Combat looks:** `HitFlash` and `SinkEffect` tint and fade the ship's **root** `SpriteRenderer`.
  If the ship's look moves to child sprites (hull, sails), the flash and the sinking will not show
  on them. Either keep a root sprite, or change those two scripts to work on all child renderers.
  Same for the enemy prefab if it gets modular parts.
- Your cannon sockets (FL/FR/RL/RR) could become the `muzzles` of each `Broadside` later. Talk to
  Eilon before you rewire them.

## 4. What is still open

- **Tuning on the phone:** enemy speed, reload, damage and ranges feel. All in `CombatConfig`.
- Performance is fine: a phone profiler capture of a fight showed ~3.4 ms main thread per frame,
  combat under 0.03 ms, no garbage from combat.
- Not built: combat sounds, more than one enemy, enemy variety, sailing physics, modular parts in
  combat. What V1 leaves out is under "Non-goals" in `COMBAT_DESIGN.md`.

## 5. Rules (from AGENTS.md)

- Screens never call `PlayerPrefs`; save through `Services.Save`.
- Numbers live in `EconomyConfig` / `CombatConfig`, not in scripts.
- One MonoBehaviour per file; `BTN_` for buttons, `TGL_` for toggles.
- Move scripts inside Unity or with their `.meta` files.
- Every real decision gets a `DECISIONS.md` entry.
