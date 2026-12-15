# The Wizard's Apprentice – Session 2: design choices

UE Virtual and Mixed Reality – M2 E3A MMVAI – Université Évry Paris-Saclay – 2026-2027
Group: Nour ISSA, Diana ALKHATEEP, Jihane NHARI

## 1. Hardware choices

| Choice | Why |
|---|---|
| **Meta Quest** headset (standalone) | Provided by the course; no PC or cables during the demo, so visitors can start in seconds; 6-DoF inside-out tracking of head and both controllers, no external sensors to install. |
| **Touch controllers** as the wand | The controller is held like a wand, so the metaphor is natural. Tracked position and rotation let us draw spells in the air; trigger = "use magic", grip = "hold"; built-in vibration motors give haptic feedback. |
| **No hand tracking** | Controllers give a physical button for "cast" and haptics; hand tracking is less precise for fast gestures and tires beginners. |
| **No Arduino / extra device** | Constraint of the brief (standalone build); keeps setup and risk low for the demo. |

**Limits accepted**: mobile GPU (simple lighting, baked lights, few particles, target 72 fps); the controller has no physical wand shape, so a virtual wand is attached to it.

## 2. Software choices

| Choice | Why |
|---|---|
| **Unity 6 LTS** | Long-term support version, best documented engine for Quest, the team already knows C#. |
| **XR Interaction Toolkit 3** | Official Unity package with ready grab, distance grab (ray), teleport and haptics; works with any OpenXR headset; the *XRI Examples* give a working starting project. |
| **OpenXR + Meta Quest feature** | Open standard, no vendor-specific SDK needed for our features. |
| **$1 Unistroke Recognizer** (Wobbrock et al., 2007) | Recognises 2D shapes from a few templates, ~100 lines of C#, no training data or ML library, >90 % accuracy reported on simple shapes: matches our need for 3 shapes and an 80 % recognition rate. |
| **TextMeshPro** | Sharp world-space text for the instruction book and results board. |
| **Free assets** (Unity Asset Store, Kenney, Quaternius, freesound.org) | Brief constraint: free assets only, no official Harry Potter material. |
| **CSV file logging** | Simple to read in Excel/Python for the user tests (time, errors, recognition rate). |
| **Git + GitHub (with Git LFS)** | Three people working on the same project; LFS for models, textures and sounds. |

## 3. Interaction techniques

| Task | Technique | Input | Feedback |
|---|---|---|---|
| **Move between stations** | Teleportation to fixed anchors (one per station) + snap turn 45° | Thumbstick forward → arc → release | Arc and landing circle; the next station's anchor glows |
| **Pick up the wand** | Direct grab (either hand), dynamic attach | Grip button near the wand | Wand glows, haptic pulse, sound; book shows next instruction |
| **Levitation** | Distance grab with a ray from the wand tip (XRI Ray Interactor, "Force Grab" off so the feather floats at a distance) | Point + hold trigger, move the wand, release on pedestal | Sparkle trail on the feather; pedestal lights up and a chime plays on success |
| **Potion ingredients** | Direct grab and drop into the cauldron (trigger collider) | Grip, release over cauldron | Correct: liquid changes colour, bubble sound. Wrong order: green smoke, error sound, strong haptic, error counter +1 |
| **Stirring** | Circular motion of the wand tip inside the cauldron; one turn = 360° accumulated angle around the cauldron centre | Hold the wand in the cauldron and turn | Liquid swirls, light haptic on each completed turn, counter "1/3, 2/3, 3/3" in the book |
| **Spell casting** | Gesture drawing: points of the wand tip recorded while the trigger is held, projected on the plane facing the user, then classified by the $1 recognizer (circle, zigzag, triangle) | Hold trigger, draw, release | Glowing trail while drawing; recognised: matching spell flies to the target; not recognised: fizzle + "try again" |
| **Read instructions / results** | Floating book and board in world space that turn to face the user | None (look) | Page-turn sound when the instruction changes |
| **Restart** | Poke/ray press on a 3D button on the results board | Trigger | Button press sound, lesson resets |

**Design rules for beginners**: large targets and colliders, one action at a time, the current instruction always visible, objects return to their stand if dropped (no getting stuck), every action gets visual + sound + haptic feedback.

## 4. System diagram

```mermaid
flowchart LR
    subgraph Hardware["Meta Quest (standalone)"]
        HMD["Headset<br/>head tracking + display"]
        CTRL["Touch controllers<br/>pose, trigger, grip, stick"]
        HAP["Vibration motors"]
        SPK["Speakers"]
    end

    subgraph Unity["Unity application"]
        XR["OpenXR + XR Interaction Toolkit<br/>XR Origin, interactors, teleport"]
        LM["LessonManager<br/>state machine, timers, errors"]
        subgraph Stations
            W["Wand"]
            LEV["Levitation station"]
            POT["Potion station<br/>recipe order + stirring"]
            SP["Spell station<br/>trail + $1 recognizer"]
        end
        BOOK["Instruction book"]
        RES["Results board"]
        FX["Effects<br/>particles, sounds, haptics"]
        LOG["PerformanceLogger"]
    end

    FILE[("results.csv")]

    HMD --> XR
    CTRL --> XR
    XR --> W & LEV & POT & SP
    W & LEV & POT & SP -- "CompleteStep / ReportError" --> LM
    LM --> BOOK
    LM --> RES
    LM --> LOG --> FILE
    W & LEV & POT & SP --> FX
    FX --> HAP & SPK
    XR --> HMD
```

## 5. Lesson state machine

```mermaid
stateDiagram-v2
    [*] --> PickUpWand
    PickUpWand --> Levitation: wand grabbed
    Levitation --> PotionBrewing: feather on pedestal
    PotionBrewing --> PotionBrewing: wrong ingredient (error +1)
    PotionBrewing --> SpellCasting: A, B, stir x3, C done
    SpellCasting --> SpellCasting: shape not recognised (error +1)
    SpellCasting --> Results: 3 spells cast
    Results --> PickUpWand: restart
```

## 6. Status at the end of Session 2

- [ ] Unity project created and committed (see `docs/Unity_Setup_Guide.md`)
- [ ] First build running on the Quest
- [ ] Classroom scene with teleport anchors and wand grab
- [x] Core scripts written: `LessonManager`, `Wand`, `ReturnToStand`, `InstructionBook`, `PerformanceLogger`
