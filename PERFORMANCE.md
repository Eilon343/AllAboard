# Performance — Milestone 5

## The phone

| | |
|---|---|
| Phone | Samsung Galaxy S22 Ultra (SM-S908E), Android 16 |
| Build | Unity 6000.6.7f1, Development Build, IL2CPP / ARM64, Autoconnect Profiler |
| Tool | Unity Profiler (CPU Usage, Rendering, Memory), connected to the phone |

**The moment we measured, before and after:** close the app completely, open it, wait 5 s on Home,
tap Play, sail for 5 s, tap Back. We did the Play → Back round trip twice and compared the frames where
Home loads again.

## The problem: Home freezes every time it loads

**What the player sees:** every time they come back from a run to Home, the game stops for a moment
before Home appears. The same hitch happens when the game first opens.

**What the Profiler showed:** going back to Home took one frame of **142 ms**. A normal frame is 33 ms,
so the player loses about four frames at once. Inside that frame, **104 ms** was one call:

```
PlayerLoop                                142.4 ms
  EarlyUpdate.UpdatePreloading
    Application.LoadLevelAsync Integrate  135.9 ms
      Loading.AwakeFromLoad               104.0 ms
        SoundManager.GetHandle            103.9 ms   ← loading the menu music
```

It happened on every Home load, so it is not a one-off:

| Home load | Whole frame | `SoundManager` |
|---|---|---|
| Game opens | — (splash screen frame) | 98.8 ms |
| Back from Level, 1st time | 142.4 ms | 103.9 ms |
| Back from Level, 2nd time | 124.8 ms | 110.2 ms |

## The cause

The menu music, `Assets/Audio/Music/Sound_8bitMenuLoop.wav` (31.7 s, 44.1 kHz, stereo), was imported with
**Load Type: Decompress On Load**. Every time Home loads, Unity decodes the whole compressed (Vorbis) clip
into raw PCM on the main thread before the scene can start. That is about 5.6 MB of audio, decoded while
the player waits.

Only Home uses this clip, so Unity unloads it when Level opens (audio memory drops from 6.6 MB to 1.2 MB)
and decodes it all again on every return to Home.

## The fix

One import setting: **Load Type → Streaming** (commit `bf22d75`). Unity now reads and decodes the music a
little at a time while it plays, instead of decoding all of it while the scene loads.

## Before and after

Same phone, same moment, same tool.

| | Before | After | Change |
|---|---|---|---|
| **Back to Home, 1st time (frame)** | **142.4 ms** | **56.6 ms** | −60% |
| Back to Home, 2nd time (frame) | 124.8 ms | 57.9 ms | −54% |
| `SoundManager.GetHandle` on back to Home | 103.9 / 110.2 ms | 4.9 / 5.3 ms | about 20× faster |
| `SoundManager` when the game opens | 98.8 ms | 4.1 ms | |
| **Audio memory on Home** | **6.6 MB** | **1.5 MB** | −5.1 MB |
| Normal frame on Home | 33.2 ms | 33.3 ms | no change (30 fps cap) |
| GC Alloc per frame on Home | 0 B | 0 B | no change |
| Draw calls on Home | 15 | 15 | no change |
| Texture memory on Home | 62.3 MB | 62.4 MB | no change (textures were the next step) |
| APK size | 56.3 MB | 65.6 MB | +9.3 MB (the cost of the fix) |

What's left of the frame (about 57 ms) is a normal scene load, the same size as going from Home to Level.

**The cost:** a streamed clip is stored apart from the compressed asset bundle in the APK, so the APK grew
by 9.3 MB. Streaming also keeps a small decoder running while the music plays. We accept both: the player
feels the freeze, while the APK size and the decoder are small for a phone like this.

**Note on the numbers:** a Development Build with the Profiler attached is slower than a release build
(the Profiler also grabs a screenshot now and then). The overhead is the same before and after, so the
comparison is fair; the real game is a little faster than both columns.

### Screenshots

Before: frame 452, the first return to Home. `SoundManager.GetHandle` takes 103.89 ms of a 142 ms frame.

![Profiler before the fix](Assets/Docs/Images/perf-before.png)

After: frame 425, the same moment. `SoundManager.GetHandle` takes 4.86 ms of a 57 ms frame.

![Profiler after the fix](Assets/Docs/Images/perf-after.png)

## What we checked and didn't fix

- **GC Alloc:** 0 B per frame on Home, a few hundred bytes in Level. Not a problem yet.
- **Draw calls:** 13–15. Not a problem.
- **A font hitch entering Level:** on the very first run after installing, `Font.CacheFontForText` took
  259 ms, because one legacy uGUI `Text` in Level uses Unity's built-in font. On every later run it took
  about 23 ms, so it wasn't the biggest problem. Moving that text to TextMeshPro is a good follow-up.

## Textures for Android

**Which textures we picked:** we ranked textures by the memory they take on the phone while the game
runs (Profiler, Memory module), not by file size in the project. Two larger files are not on the list
because the game never loads them during play:

- `ICN_IMG_AllAboard.png` (1024×1024) is only the app icon, set in Player Settings. No scene uses it.
- `Ship_Parts/hull.png` (322×1019) is for the modular ship, which isn't in this build yet. No scene or
  prefab on this branch uses it. When the modular ship comes in, it gets the same settings
  (Android ASTC 6×6, Max Size 1024, mipmaps off).

Before, the largest sprites were not compressed at all. Android's default (ETC2) needs width and height
to be multiples of 4, and these weren't (653, 418, 228), so Unity kept them as raw RGBA32. ASTC has no
such rule. Commit `8a3cad0`:

| Texture | Before | After (Android) | Mipmaps |
|---|---|---|---|
| `IMG_SHIP` | 653×1154 RGBA32, 2.88 MB | Max Size 1024 → 579×1024, ASTC 6×6 | off |
| `Ship-Wheel` | 418×430 RGBA32, 0.69 MB | Max Size 512, ASTC 6×6 | off |
| `SoundMute` / `SoundUnmute` | 228×253 RGBA32, 0.22 MB each | Max Size 256, ASTC 6×6 | off |

`SEA_GIF` (477×358 RGB24, 0.49 MB) was loaded only because a disabled Image in Level still pointed to it.
We unlinked it (commit `0462cd5`), so it isn't loaded at all.

Texture memory on the phone, same route, before and after the texture changes:

| | Before | After | Change |
|---|---|---|---|
| Texture memory on Home | 62.4 MB | 59.5 MB | −2.9 MB |
| Texture memory in Level | 63.4 MB | 59.2 MB | −4.2 MB |

Level saves more because it uses the ship, the wheel and (before) `SEA_GIF`; Home only shows the ship
and the sound toggle. Most of the remaining ~59 MB is not our sprites (render targets, font atlases and
Unity's own textures).

## Frame rate

We set `Application.targetFrameRate = 60` in `Bootstrap.Awake()` (commit `c9c50b9`). Why 60: see
[DECISIONS.md](DECISIONS.md), 2026-12-01.

Before, every normal frame took 33.3 ms (Android's default 30 fps), but only about 5 ms of it was work.
After, on the same phone and the same route:

| | 30 fps (before) | 60 fps (after) |
|---|---|---|
| Normal frame on Home | 33.3 ms | **16.67 ms** (slowest 21.1 ms) |
| Normal frame in Level | 33.3 ms | **16.67 ms** (slowest 20.7 ms) |
| Back to Home (frame) | 56.6 ms | 27.9 / 28.5 ms |
| `SoundManager.GetHandle` on back to Home | 4.9 ms | 3.9 / 5.1 ms |

The phone holds 60 fps on both screens. The "back to Home" frame is shorter at 60 fps mostly because the
frame no longer waits for the 30 fps slot; the work inside it is about the same. That's why the main
before/after table above compares two 30 fps runs.
