# Scripts

| Script | Put it on | What it does |
|---|---|---|
| `Lesson/LessonManager.cs` | Empty "LessonManager" object | Lesson state machine: current step, instruction, time and errors per station |
| `Interaction/Wand.cs` | Wand (with **XR Grab Interactable** + Rigidbody) | Glow + haptic on grab, completes step 1, exposes tip and `Pulse()` |
| `Interaction/ReturnToStand.cs` | Wand, feather, ingredients | Puts the object back if dropped for 3 s or fallen through the floor |
| `UI/InstructionBook.cs` | Book model with a world-space **TextMeshPro** child | Floating book that always shows the current instruction |
| `Data/PerformanceLogger.cs` | Same object as LessonManager | Logs times, errors and gestures to `results.csv` |
| `Editor/InteractionTestSceneBuilder.cs` | (editor only) | Menu *Wizard's Apprentice → Create Interaction Test Scene* |

Written for Unity 6 + XR Interaction Toolkit 3.x. Not compiled yet: report any error message and it will be fixed.
