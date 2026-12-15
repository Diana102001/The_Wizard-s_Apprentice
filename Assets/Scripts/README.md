# Scripts

Written for Unity 6 + XR Interaction Toolkit 3.x. **Not compiled yet** (written without Unity at hand):
paste any compile error from the Console and it will be fixed. Fastest path: run the two menu items
*Wizard's Apprentice > 1. Configure project for Quest* and *2. Build classroom scene* (see `docs/Session3_Implementation.md`).

| Script | Put it on | What it does |
|---|---|---|
| `Lesson/LessonManager.cs` | Empty "LessonManager" object | State machine: current step, instruction, time and errors per station, recognition rate, restart. Events `StepStarted`, `LessonRestarted` |
| `Lesson/LessonStep.cs` | – | Enum of the 5 steps |
| `Interaction/Wand.cs` | Wand (XR Grab Interactable + Rigidbody) | Glow + haptic on grab, completes step 1, exposes `Tip`, `IsHeld`, `Pulse()` |
| `Interaction/ReturnToStand.cs` | Wand, feather, ingredients | Puts the object back if dropped for 3 s or fallen through the floor |
| `Stations/Feather.cs` | Feather (grab + Rigidbody + ReturnToStand) | Sparkle while held; floats in place when locked by the pedestal |
| `Stations/LevitationPedestal.cs` | Trigger zone above the pedestal | Feather released inside → lights up, chime, completes Levitation |
| `Stations/Ingredient.cs` | Ingredients A/B/C (grab + Rigidbody + ReturnToStand) | Id + haptics for the potion station |
| `Stations/Cauldron.cs` | Cauldron (kinematic Rigidbody, trigger child) | Recipe A → B → stir ×3 → C, order check, colour change, errors, smoke |
| `Stations/SpellStation.cs` | Empty "SpellStation" object | Records the wand tip while the trigger is held, projects it on a plane facing the user, classifies it ($1), casts the spell, counts attempts |
| `UI/InstructionBook.cs` | Book with a TMP child | Floating book showing the current instruction, moves to each station |
| `UI/ResultsBoard.cs` | Results board root | Time/errors per station, total, recognition rate |
| `UI/RestartButton.cs` | 3D button (XR Simple Interactable) | Restarts the lesson |
| `Data/PerformanceLogger.cs` | Same object as LessonManager | Logs times, errors and gestures to `results.csv` |
<<<<<<< HEAD
| `ThirdParty/DollarRecognizer/` | – | $1 recognizer (BSD-3, from GitHub, see `THIRD_PARTY_NOTICES.md`) |
| `../Editor/WizardSceneBuilder.cs` | – | Menu items that configure Quest settings and build the whole scene with placeholder meshes |
=======
| `Editor/InteractionTestSceneBuilder.cs` | (editor only) | Menu *Wizard's Apprentice → Create Interaction Test Scene* |

Written for Unity 6 + XR Interaction Toolkit 3.x. Not compiled yet: report any error message and it will be fixed.
>>>>>>> 943e10e68c9640995345debe47919dcf0b0b2349
