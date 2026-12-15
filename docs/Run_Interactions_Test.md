# How to run the project and test the interactions (no classroom needed)

The repo holds our **scripts and docs**, but not a Unity project yet. The first time, you create the
Unity project *inside* the repo folder. After that, you just open it from Unity Hub.

You need: Unity Hub + **Unity 6 LTS** with **Android Build Support** (see `Unity_Setup_Guide.md`, part 1).

---

## Part A – Get the repo on your computer (5 min)

1. Install Git: https://git-scm.com/downloads (keep the default options).
2. Open a terminal (Windows: *Git Bash*), go where you keep your projects and run:
   ```
   git clone https://github.com/Diana102001/The_Wizard-s_Apprentice.git
   ```
   You now have a folder `The_Wizard-s_Apprentice` with `Assets/Scripts` and `docs` inside.

## Part B – Turn the folder into a Unity project (10–15 min, only once)

1. Open **Unity Hub → Projects → New project**.
2. Pick the template **Universal 3D** (or **VR**), Editor **Unity 6**.
3. *Project name*: `WizardTemp`, *Location*: anywhere (e.g. your Desktop). Click **Create project**, wait, then **close Unity**.
4. In your file explorer, open `WizardTemp` and copy these 3 folders into `The_Wizard-s_Apprentice`:
   `Assets`, `Packages`, `ProjectSettings`. When asked, **merge** the `Assets` folder (keep our `Assets/Scripts`).
5. Delete `WizardTemp`. In Unity Hub → **Add → Add project from disk** → choose `The_Wizard-s_Apprentice`. Open it.

> Unity will show **compile errors** at first (red text in the *Console*). That is normal: the scripts need the XR packages from Part C.

## Part C – Install the XR packages (10 min, only once)

1. *Window → Package Manager*. Top-left dropdown: **Unity Registry**.
2. Search and **Install**:
   - **XR Interaction Toolkit** (accept "Yes" if it asks to enable the new Input System and restart)
   - **OpenXR Plugin**
3. Select *XR Interaction Toolkit* again → tab **Samples** → **Import** next to:
   - **Starter Assets** (gives the ready-made XR rig with grab, ray and teleport)
   - **XR Device Simulator** (lets you test with keyboard and mouse, no headset)
4. If Unity asks to import **TMP Essentials**, click **Import**.
5. The Console should now have **no red errors**. If there are, copy them and send them to Claude.

## Part D – Create the test scene (1 click)

In the top menu, click **Wizard's Apprentice → Create Interaction Test Scene**.

It builds and saves `Assets/Scenes/InteractionTest.unity` with:
- a floor and the **XR Origin** (player),
- **4 coloured teleport circles** (one per future station),
- a **wand** on a table (grab it with either hand: it glows and vibrates),
- a floating **instruction book** that changes when you pick up the wand,
- the **LessonManager** and the results logger.

## Part E – Try it

### Option 1: in the editor, without the headset (XR Device Simulator)
Press **Play** ▶. Controls (shown in the bottom-left panel):
- **Right mouse button + move**: look around
- **Tab**: switch between left hand / right hand / head
- **G**: grip (grab the wand) · **T**: trigger
- To teleport: select a hand, aim with the mouse, hold the **thumbstick** forward (see the panel for the key), release on a circle.

### Option 2: on the Quest (recommended once it works in the editor)
1. Do *Unity_Setup_Guide.md* part 2 (developer mode) and part 4 (Android + OpenXR settings) once.
2. **Delete or disable the XR Device Simulator** object in the scene (it can block the real controllers).
3. *File → Build Profiles* → **Add Open Scenes**, select your Quest in *Run Device* → **Build And Run**.

Controls on the Quest:
- **Grip** (middle finger) near the wand: grab it
- **Thumbstick forward**: teleport arc → release on a circle
- **Thumbstick left/right**: snap turn

### What should happen
1. The book says "Pick up your wand".
2. You grab the wand → it glows, the controller vibrates, the book shows the *Levitation* instruction and the yellow circle lights up.
3. Drop the wand → after 3 s it returns to its table.

## Part F – Save your work to GitHub
```
git add .
git commit -m "Unity project and interaction test scene"
git push
```
The `.gitignore` already skips the big `Library/` and `Builds/` folders.

---

**Next interactions to add** (in this test scene, before the classroom): levitation of a feather with a ray,
potion recipe order check, then the spell drawing.
