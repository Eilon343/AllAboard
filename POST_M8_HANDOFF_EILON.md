# After Milestone 8 - plan and handoff to Eilon

What Dor planned with Claude and ChatGPT, what is ready, and what needs your decision.
**Not part of the M8 submission.** For submitting, see `MILESTONE8_HANDOFF_EILON.md`.

Status words: **ready** = written, not yet tested in Unity. **planned** = no code yet.

## 1. What you need to do

1. Submit M8 first.
2. Merge the PR `feature/waves-m8` → `develop`. It is your waves plus M8, with the conflicts already solved (part 2).
3. Answer the questions in part 6. Hit routing, combat numbers and rewards are yours to decide.

## 2. Waves + M8: what was solved

Git reports 69 conflicts: 65 in `Level.unity`, 3 in `Home.unity`, 1 in `ScreenFlow.cs`.
Almost all are false. Git compares the scenes line by line, and both of us added new objects in the same place.
Compared object by object, only one conflict in the scenes is real, plus the one in `ScreenFlow.cs`.

| What | Solution |
|---|---|
| `Home.unity` | No real conflict. All objects of both branches are kept. |
| `Level.unity` | One real conflict: the order of the children of `PopUps`. `PNL_Boosters` comes first and `PNL_PauseScreen` last, so the pause menu is drawn on top. |
| `ScreenFlow.Home` | Uses `RunManager`, and still counts finished levels for your reminder question. |
| `PauseScreenUI` | Reads `RunManager.IsRunOver`. Its Inspector field now points to `RunManager`. |
| Pause during the booster choice | RESUME returns to the speed from before the pause, so the game stays frozen behind the cards. |
| `CombatHaptics` | No change needed. It listens to the one ship in `EnemyPool`. **With a second ship in the pool it must follow the current enemy.** |

**Still open:** `RunManager.EndRun` shows 0 coins, so a won run pays nothing yet.

## 3. Music (ready, branch `feature/music`)

| Part | Job |
|---|---|
| `MusicConfig` | The songs of each moment, volume and fade time |
| `MusicPlayer` (`Services.Music`) | Two audio sources. One song fades in while the other fades out |
| `MusicDirector` | Chooses the moment: menu, sailing, battle, defeat. It only reads `RunManager` and `CombatEncounter`, so your code does not change |

- Battle music stays 4 seconds after a fight, so it does not stop between two ships of one wave.
- Songs are streamed. Unpacked in memory, one song would take 20-28 MB.
- The Sound setting mutes the music, as before.
- The old menu song is no longer used. Its creator and license are unknown (`CREDITS.md`).

## 4. Sound and vibration together (planned)

**Our intention: one call for each moment, and the sound and the vibration start together.**

```
combat event -> CombatFeedback -> Services.Feedback.Play(PlayerHit) -> sound + vibration
```

- `CombatFeedback` replaces `CombatHaptics` and listens to the same events. There is no new event system.
- `FeedbackConfig` is one table with a row for each moment:

| Column | Why |
|---|---|
| Sounds | Several versions, so ten cannon shots do not sound the same |
| Volume, pitch range | Feel |
| Vibration pattern | The existing `HapticType` |
| Cooldown | One volley is one hit, not four |
| Vibration delay (ms) | Audio on Android can start late. This lines the two up |
| Lower the music | The music drops for a moment, so a sinking ship is heard |

- Each setting still works alone: Sound off keeps the vibration, and Vibration off keeps the sound.
- Sinking beats a hit: the last shot plays only the sinking.
- The Haptics Lab gets the same table, to tune both on a phone. Development Builds only.

First rows: cannon fire, player hit, enemy hit, ball in the water, enemy sunk, player sunk, button click.
Then: steering ticks, win, lose, coins. Collisions wait until ships can really collide.

**We have no sound effects yet.** The list and prompts are in the Drive audio folder (SCRUM-18).

## 5. Files in the shared Drive

The Drive folder is "All Aboard - Asset Library". The link is in Jira, not here, because anyone with it can edit.

| File | What for |
|---|---|
| `00_READ_FIRST.md` | Start here |
| `Team_Decision_Log.md` | What Dor approved, and what is open |
| `Damage_System_Specification.md` | Damage for each part of the ship |
| `Asset_Gap_Inventory.md` | What art and audio is missing |
| `AssetManifest.md` | The 268 sprites of Fleet V3 |
| `Atlas_Plan.md` | How to pack them |
| `AudioManifest.csv`, `SOURCES.md`, `PROMPTS.md` | Songs, sources, and the missing sounds |
| Fleet V3 ZIP and review page | The original art. Open the HTML to see everything |

## 6. Decisions

**Dor approved:**
- Damaged at 50% HP or less, Critical at 10% or less.
- Damage for each part of the ship, with an effect on how it works.
- HP stays between runs. Repairs happen in the harbor.
- Quitting keeps the rewards of finished waves, once.
- Ship parts change looks and stats. All 11 ships are in the first release.

**We need your answer:**

| Question | Our suggestion |
|---|---|
| When is a wave paid? | The moment it ends, saved at once. Then Quit has nothing to pay |
| The ship sank and there are no coins? | A free tow to the harbor with 30% HP |
| Price of a full repair? | Up to half of a good run |
| Which part does a ball hit? | The part closest to where the ball landed |
| A part at 0%? | Works at half strength, never fully off |
| Dinghy, Longship and Liner have no cannons | Give each at least one per side |

**Two traps we found:**
- Save the **missing** HP, not the current HP. A missing key reads as 0, so saving current HP would sink every existing player.
- The damage art exists only for whole parts, not for the moving layers (sail cloth, cannon barrel), and there is no art for a destroyed part.

## 7. Order

1. M8 → 2. waves + M8 → 3. music → 4. sounds and vibration → 5. HP and repairs in the harbor → 6. one full modular ship → 7. Pimp My Ship and the other ships.

**Only one of us edits `Home.unity` or `Level.unity` at a time.** Tell the other before you start.
