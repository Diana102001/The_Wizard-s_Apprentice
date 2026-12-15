# The Wizard's Apprentice – Unity setup guide

Scripts for the VR mini-project (Nour ISSA, Diana ALKHATEEP, Jihane NHARI).
Target: **Unity 6 (6000.3)**, **XR Interaction Toolkit 3.x**, **OpenXR**, **Meta Quest** (standalone .apk).

```
Assets/WizardsApprentice/
  Scripts/
    Core/        LessonManager, InstructionBook, SessionLogger, ResultsBoard, Haptics
    Wand/        Wand
    Levitation/  LevitationObject, PedestalGoal
    Potion/      PotionRecipe, Ingredient, Cauldron
    Spells/      DollarRecognizer, GestureTemplates, SpellCaster, SpellProjectile, SpellTarget, SpellStation
  Editor/        AlchemyLabImporter (Alchemy Lab props -> URP), LessonSceneBuilder (one-click scene), WizardAutoSetup
```

---

## 0. Install (do this first – it is the slowest part)

1. Unity Hub → install **Unity 6000.3** with **Android Build Support** (tick OpenJDK and Android SDK & NDK).
2. Quest: enable **Developer Mode** (Meta Horizon phone app → Devices → Developer Mode). Connect by USB-C and accept "Allow USB debugging" in the headset.
3. Clone the base project:
   `git clone https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples.git`
   Open it from Unity Hub with 6000.3.
4. **File → Build Profiles → Android → Switch Platform.**
5. **Edit → Project Settings → XR Plug-in Management → Android tab:** tick **OpenXR**. Under OpenXR: add the **Oculus Touch Controller Profile** (and Hand Interaction Profile if you want hands), tick the **Meta Quest Support** feature. Fix any warnings with the yellow "Fix all" button.
6. Make one test build of an example scene on the headset (**Build And Run**) before going further.

## 1. Add our scripts and the assets

1. Copy the `Assets/WizardsApprentice` folder of this repo into the project's `Assets/` folder. It should compile with no errors (it only uses XRI, TextMeshPro and the Input System, which the project already has).
2. Import the free assets (Window → Package Manager → My Assets after adding them on the Asset Store):
   - Modular Fantasy Castle pack – demo (castle walls / floor)
   - Free Alchemy and Magic Pack (books, flasks, table)
   - LOW POLY – Magical Potions Pack (bottles)
   - Cauldron and classroom kit from Sketchfab (CC BY: write the author names in the technical document)
3. **Pink materials?** The packs are older. Select the materials → **Edit → Rendering → Materials → Convert Selected Built-in Materials to URP**. If something stays pink, replace it with a simple URP/Lit material.

## 1b. (Optional) Reuse the VR Alchemy Lab props

To use the cauldron, flasks, books and other props from Unity's VR Alchemy Lab, follow [docs/AlchemyLab_Props.md](docs/AlchemyLab_Props.md). It covers a copy script and a one-click converter from HDRP to URP.

## 1c. (Fastest) Build the whole scene in one click

With the project made from the Unity 6 **VR** template: **Tools → Wizard's Apprentice → Setup Everything**. It converts the Alchemy Lab props (if they are in `Assets/AlchemyLab`), then builds `Assets/WizardsApprentice/Scenes/WizardLesson.unity` with the room, the XR rig, the wand, the three stations, the book and the results board. See [docs/HOW_TO_RUN_zip.txt](docs/HOW_TO_RUN_zip.txt).

The manual steps below explain what the builder does, so you can change the scene by hand.

## 2. Build the scene

Create a new scene `WizardLesson`. Add the rig: search the Project window for **"XR Interaction Setup"** (Starter Assets sample) and drag it in. It contains the XR Origin, the Interaction Manager and the Event System. Delete the default Main Camera.

Place the room (castle floor + walls) and three areas: **levitation corner**, **potion table**, **spell range**. Put a **Teleportation Anchor** (XRI) in front of each area.

### Lesson manager
- Empty object `Lesson` → add **LessonManager** and **SessionLogger**.
- The stations list is pre-filled with titles and instructions. You can edit the texts in the Inspector.
- In the Editor, press **N** to skip to the next station (handy for testing).

### Instruction book
- Create **UI → Canvas**, Render Mode = **World Space**, scale 0.001, size 400×300. Add two **TextMeshPro** texts (title, body).
- Optionally put the canvas on top of a book model.
- Add **InstructionBook** to the canvas, assign both texts. Drag it into `LessonManager → Book`.

### Wand
- A thin cylinder or a wand model, about 0.3 m long. Add **Rigidbody**, a **Capsule Collider**, **XR Grab Interactable** and **Wand**.
- Create an empty child `Tip` at the end of the wand and drag it into `Wand → Tip`.
- Optional: a Point Light child as `Held Glow`, a small Particle System on the tip as `Tip Sparkles`.
- Put it on a stand at the entrance. Grabbing it completes station 0.

### Station 1 – Levitation
- **Feather:** a small model with Rigidbody + Collider + **XR Grab Interactable** + **LevitationObject**.
  - In XR Grab Interactable: **Far Attach Mode = Far** (the object stays at the end of the ray, so it really "floats").
  - Movement Type = Velocity Tracking for a softer motion.
- **Pedestal:** a cylinder. Add a child with **XR Socket Interactor** + a Sphere Collider (**Is Trigger**, radius 0.15) + **PedestalGoal**. Optional glow ring as `Idle Glow`.

### Station 2 – Potion
1. **Project window → Create → Wizard's Apprentice → Potion Recipe.** The default recipe is moonleaf → dragon root → stir 3 turns → star salt. Edit it if you like.
2. **Cauldron model** + a flat cylinder inside for the **liquid** (URP/Lit material).
3. On the cauldron, an object with a **Box or Sphere Collider (Is Trigger)** just above the liquid. Add **Cauldron** and set:
   - Recipe = your asset
   - Liquid Renderer = the liquid cylinder
   - Stirring Wand = the wand
   - Center = an empty object at the centre of the opening
   - Stir Radius ≈ the radius of the cauldron
4. **Ingredients** (3 objects on a shelf). Each one gets Rigidbody + Collider + **XR Grab Interactable** + **Ingredient**, with `Ingredient Id` = `moonleaf`, `dragonroot`, `starsalt` (must match the recipe).
5. Optional effects: Particle Systems for splash, wrong smoke (green), success sparkles and bubbles, plus sounds.

### Station 3 – Spells
1. **Trail:** create an empty object with a **Line Renderer** (width 0.01, an unlit/emissive material).
2. **SpellCaster** (on an empty object `Spells`):
   - Wand = the wand
   - Head = Main Camera inside the XR Origin
   - Trail = the line renderer
   - Then fill the three spell entries (Fire / Shield / Lightning).
3. **Projectile prefab:** a small sphere with an emissive URP/Lit material, **Rigidbody (Is Kinematic)**, **Sphere Collider (Is Trigger)** and **SpellProjectile**. Put the sphere's renderer in `Tint Renderers`. Save it as a prefab and assign it to all three spells (each spell has its own colour).
4. **Target:** a training dummy (capsule) with a Collider + **SpellTarget**.
5. **SpellStation** (same `Spells` object): set Caster, Target, Input Mode = **Gesture**.
6. **Menu baseline (for the comparison test):** a world-space canvas with 3 buttons (Fire / Shield / Lightning).
   - Each button's OnClick → `SpellStation.CastFromMenu` with the spell name typed in.
   - Drag the canvas into `Spell Menu`.
   - To run the menu condition, set Input Mode = **Menu**.
   - The canvas needs a **Tracked Device Graphic Raycaster** (XRI) to be clickable with the ray.

**Gestures:**

| Spell | Shape to draw |
|---|---|
| Shield | a circle (any start point, either direction) |
| Fire | a triangle |
| Lightning | the letter Z |

Hold the trigger, draw big (about 40 cm), release.

### Results board
- A world-space canvas with one TextMeshPro text and a **Restart** button.
- Add **ResultsBoard**: Text = the text, Spell Station = the spell station, Board Root = the canvas.
- Button OnClick → `ResultsBoard.Restart`.

## 3. Test in the Editor (without the headset)

Import the **XR Device Simulator** sample (Package Manager → XR Interaction Toolkit → Samples) and drag its prefab into the scene. It lets you move the controllers with mouse and keyboard. Press **N** to jump between stations.

## 4. Build to the Quest

Build Profiles → add the `WizardLesson` scene (index 0) → **Build And Run** with the Quest plugged in.

## 5. Get the test data

Each event is a line in `wizard_log.csv`. The columns are: timestamp, participant, condition, station, event, detail, value.

On the Quest it is in `Android/data/<your package name>/files/`. Copy it with **Meta Quest Developer Hub** (file manager), or run:
```
adb pull /sdcard/Android/data/<package>/files/wizard_log.csv
```

Useful rows:
- `complete`: the value is the station duration in seconds.
- `error`: one per mistake, with the detail.
- `spell_ok` / `spell_wrong`: the value is the recognition score.
- `recognition_rate`: correct attempts divided by all attempts, for the whole spell station.

The participant number goes up by one every time the app starts. Set **Condition** on SessionLogger to `gesture` or `menu`; SpellStation also fills it in from its Input Mode.

## 6. Tuning and troubleshooting

| Problem | Fix |
|---|---|
| Spells often "not understood" | Lower `Score Threshold` (0.70 → 0.65). Draw bigger and slower. Check `Head` is the XR camera. |
| A circle is read as a triangle | Raise `Min Point Spacing` slightly (0.008 → 0.012) to smooth hand shake. |
| Stirring does not count | Select the cauldron. The purple gizmo sphere shows the stir zone; increase `Stir Radius` or the height range. |
| The feather jumps into the hand | XR Grab Interactable → `Far Attach Mode` = **Far**. |
| Ingredient goes through the cauldron without counting | The cauldron trigger must be a **trigger** and the ingredient needs a **Rigidbody**. |
| No vibration | The controllers in the rig need a **Haptic Impulse Player** (it is included in the XRI Starter Assets rig). |
| Frame rate drops | Bake lighting, fewer real-time lights, lower particle counts, use the low-poly assets. |

The gesture recognizer is the **$1 Unistroke Recognizer** (Wobbrock, Wilson & Li, UIST 2007), reimplemented in `DollarRecognizer.cs`. The templates are generated in code, so nothing needs to be recorded. In an offline test on noisy, rotated and stretched drawings it recognised all 3 shapes correctly, and random scribbles scored at most 0.54 (threshold 0.70).
