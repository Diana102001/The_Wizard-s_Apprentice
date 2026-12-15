# Unity setup guide (hour 0–1)

Goal: an empty scene running on the Meta Quest. Do this once on the computer you will build from.
Allow about 1 hour, most of it is downloads.

## 1. Install the tools

1. Install **Unity Hub**: https://unity.com/download
2. In Unity Hub → *Installs* → *Install Editor*, choose the latest **Unity 6 LTS** (6000.0.x).
3. In the module list, tick **Android Build Support** and, under it, **OpenJDK** and **Android SDK & NDK Tools**.
4. Install **Git** and **Git LFS** (https://git-lfs.com), then run once: `git lfs install`

## 2. Prepare the Quest

1. Install the **Meta Horizon** app on your phone and pair the headset.
2. In the app: *Menu → Devices → Headset settings → Developer mode → On*
   (you need a free Meta developer account: https://developers.meta.com).
3. Connect the Quest to the PC by USB-C. In the headset, accept **Allow USB debugging** (tick "Always allow").

## 3. Create the project

1. Clone our repository: `git clone https://github.com/Diana102001/The_Wizard-s_Apprentice.git`
2. In Unity Hub → *New project* → template **Mixed Reality** or **VR (Core)** → save it **inside the cloned folder**
   so `Assets/`, `Packages/` and `ProjectSettings/` sit next to `README.md`.
   (Alternative: download https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples and copy
   its project contents into the repo folder.)
3. Open the project. In *Window → Package Manager* check that these are installed (install them if not):
   - **XR Interaction Toolkit** (3.x) and import its **Starter Assets** sample (tab *Samples*)
   - **OpenXR Plugin**
   - **TextMeshPro** (accept "Import TMP Essentials" when asked)
4. Copy our `Assets/Scripts/` folder into the project if it is not already there.

## 4. Configure for Quest

1. *File → Build Profiles* (or *Build Settings*) → select **Android** → **Switch Platform**.
2. *Edit → Project Settings → XR Plug-in Management* → **Android tab** → tick **OpenXR**.
3. Under *OpenXR* (Android tab): add interaction profile **Oculus Touch Controller Profile**, tick
   the **Meta Quest Support** feature. Fix any warnings in *Project Validation* (click *Fix All*).
4. *Player settings*: Company/Product name, *Minimum API Level* = Android 10 (API 29) or higher,
   *Scripting backend* = **IL2CPP**, *Target architectures* = **ARM64** only.

## 5. First build

1. Open the sample scene from the XRI Starter Assets (*DemoScene*) or create a new scene, add
   **XR Origin (XR Rig)** from *Starter Assets → Prefabs*, and a floor plane.
2. *Build Profiles* → *Run Device* = your Quest → **Build And Run**. Save the APK in a `Builds/` folder
   (it is ignored by git).
3. Put on the headset: you should see the scene and your controllers. ✅ Checkpoint reached.

## 6. Commit

```
git checkout -b setup/unity-project
git add .
git commit -m "Create Unity project for Quest"
git push -u origin setup/unity-project
```
Never commit `Library/`, `Temp/`, `Builds/` (the `.gitignore` already excludes them).

## Troubleshooting

- **Quest not listed in Run Device** → re-plug the cable, accept USB debugging in the headset.
- **Black screen / app not in the library** → look in *Library → Unknown Sources* on the Quest.
- **Build errors about Gradle/JDK** → reinstall the Android modules from Unity Hub (*Installs → ⚙ → Add modules*).

---

# Classroom scene (hours 1–3)

Goal: users can walk the scene (teleport) and pick up the wand.

1. **Scene**: *File → New Scene*, save as `Assets/Scenes/Classroom.unity`. Delete the default camera.
2. **Rig**: drag **XR Origin (XR Rig)** from *Samples → XR Interaction Toolkit → Starter Assets → Prefabs*.
   On its locomotion object, **disable Move (continuous move)** and keep **Teleport** and **Snap Turn** (no smooth movement = no motion sickness).
3. **Room**: a floor (Plane, scale 2) plus walls, or a free fantasy classroom from the Asset Store
   (search "fantasy interior", filter *Free*). Add a Mesh Collider/Box Collider to floor and tables.
4. **Teleport**: add four **Teleportation Anchor** objects (*GameObject → XR → Teleportation Anchor*):
   `Anchor_Wand`, `Anchor_Levitation`, `Anchor_Potion`, `Anchor_Spells`, about 2–3 m apart, facing their table.
   Add a glowing circle under each as its "station highlight".
5. **Wand**: a thin Cylinder (scale 0.02, 0.15, 0.02) or a free wand model on a stand.
   Add **Rigidbody**, **XR Grab Interactable** (*Movement Type* = Velocity Tracking, tick *Use Dynamic Attach*),
   `Wand` and `ReturnToStand`. Create an empty child **Tip** at the end and drag it into *Wand → Tip*.
   Drag the wand's renderer into *Glow Renderer*.
6. **Instruction book**: a book model (or a flat Cube) floating at eye height (~1.5 m) near the wand stand,
   with a child *GameObject → 3D Object → Text - TextMeshPro*, font size ~0.3. Add `InstructionBook`, drag the text into *Page Text*.
7. **LessonManager**: empty object with `LessonManager` + `PerformanceLogger`. Drag the book and logger into its fields,
   and each station highlight into the *Steps* list.
8. **Build and run** on the Quest. Check: teleport between the four anchors, grab the wand with either hand,
   it glows and vibrates, the book changes to the Levitation instruction. ✅ Checkpoint reached.
