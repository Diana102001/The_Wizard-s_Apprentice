# Session 3 – Complete system: implementation guide

Status: **all scripts written, scene builder provided. Needs Unity to compile and test (not done yet).**

## 1. Quick start (30 min once Unity and the Quest are set up)

1. Do `docs/Unity_Setup_Guide.md` sections 1–4 (Unity 6 LTS, Android modules, XRI + **Starter Assets** sample, OpenXR + Meta Quest).
2. Menu **Wizard's Apprentice → 1. Configure project for Quest** (Android, IL2CPP, ARM64, API 29, Vulkan/GLES3, linear colour).
3. Menu **Wizard's Apprentice → 2. Build classroom scene**. It creates `Assets/Scenes/Classroom.unity` with:
   room, 5 teleport anchors on a ring (wand, levitation, potion, spells, results), tables, wand + stand, feather + pedestal,
   cauldron + 3 ingredients (A red, B green, C yellow), spell target, floating book, results board with restart button,
   `LessonManager` + `PerformanceLogger`, and the XR rig (if Starter Assets are imported; smooth move is disabled).
4. If the Console shows compile errors, send them back: the scripts were written without compiling.
5. *Build And Run* on the Quest. Expected lesson: grab wand → feather on pedestal → potion → 3 spells → results → restart.

All meshes are Unity primitives (placeholders). Replace the visuals with free fantasy assets later: keep the object names
and components, change only the `Model`/renderer children. Audio sources are empty: drop free clips (freesound.org, CC0) on them.

## 2. How each station works

| Station | Logic | Error / feedback |
|---|---|---|
| Wand | `XRGrabInteractable`, either hand, dynamic attach | Glow, haptic pulse, sound |
| Levitation | Distance grab with the controller ray; feather released inside the pedestal trigger | Sparkles while held, pedestal light + chime on success |
| Potion | Release ingredient in the cauldron trigger. Order A, B, stir ×3, C. Stir = wand tip circling in the cauldron, 360° of accumulated angle per turn (either direction) | Wrong order: error +1, green smoke, error sound, strong haptic, ingredient returns. Book shows "Stir 1/3…" |
| Spells | Trigger held = record tip; points projected on a vertical plane facing the user; $1 recognizer restricted to `circle`, `zig-zag`, `triangle`; the stroke and its reverse are both tried (any drawing direction). Sequence: circle, zig-zag, triangle | Score ≥ 0.7 and right shape → bolt flies to the target; else fizzle, error +1, haptic. Each attempt counts in the recognition rate |
| Results | `ResultsBoard` shows time/errors per station, total time, recognition rate | Restart button (ray or poke) |

## 3. Values to tune on the headset

- `SpellStation.minScore` (0.7): raise if wrong shapes are accepted, lower if good shapes fizzle. Check `results.csv` (`gesture_ok` / `gesture_fail` score column).
- `SpellStation.minSize` (0.08 m), `minPoints` (12): strokes smaller than this are ignored (not counted).
- `Cauldron.stirRadius/stirDepth/stirHeight`, `stirTurnsRequired` (3).
- `ReturnToStand.returnDelay` (3 s).
- TMP font sizes (book 0.45, board 0.4) if text looks too small or large.

## 4. Known limits / honest status

- Not compiled and not run on a headset yet: expect a few fixes after the first import.
- Teleport anchors use the "Teleport" interaction layer only if it exists in the project (Starter Assets define it).
- The $1 recognizer is 2D and rotation-invariant: a "circle" drawn as an oval still passes, a straight line gives no match.
- Hand tracking is not used (see Session 2 choices).

## 5. User tests (Session 4)

See `docs/User_Test_Protocol.md`. After the tests: `adb pull /sdcard/Android/data/<package>/files/results.csv`
then `python tools/analyze_results.py results.csv`.
