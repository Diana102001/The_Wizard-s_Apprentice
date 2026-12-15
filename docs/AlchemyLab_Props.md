# Using the VR Alchemy Lab props in our Unity 6 project

Unity's [VR Alchemy Lab](https://github.com/Unity-Technologies/VRAlchemyLab) has nice potion-room models: cauldron, flasks, books, candles, shelves, chest, globe, dragon and so on. Our project can't use the lab as it is:
- It is a 2019 project (Unity 2019.4, HDRP, XR Interaction Toolkit 0.9).
- HDRP does not run on a standalone Quest.

So we only take its **props** and convert their materials to **URP**, the render pipeline the Quest uses.

**What you get:** the models, textures, sounds, and materials that look close to the originals.

**What you lose:**
- The lab's special effects: liquid wobble, pouring, cauldron VFX, god rays and the animated spell book.
- Its scripts.

Our own scripts already handle the potion logic.

## Steps (about 20 minutes)

1. **Get the lab with its real files** (it needs Git LFS, otherwise textures are empty stubs):
   ```
   git lfs install
   git clone https://github.com/Unity-Technologies/VRAlchemyLab.git
   ```
2. **Open (or create) our project in Unity 6.** It must use **URP** (the "Universal 3D" template), have the XR Interaction Toolkit 3.x installed, and include our `Assets/WizardsApprentice` folder.
3. **Close Unity, then copy the props** into `Assets/AlchemyLab` of our project.
   - Windows (PowerShell):
     ```
     .\Assets\WizardsApprentice\Tools~\copy_alchemy_lab.ps1 -Lab "C:\path\VRAlchemyLab" -Project "C:\path\OurProject"
     ```
   - macOS / Linux / Git Bash:
     ```
     ./Assets/WizardsApprentice/Tools~/copy_alchemy_lab.sh /path/VRAlchemyLab /path/OurProject
     ```
   - The script copies meshes, textures, materials, prefabs, animations and sounds, together with their `.meta` files so everything stays linked.
   - It skips the lab's HDRP shaders, scripts, VFX and scenes.
4. **Open Unity.** The materials will be pink at first; that's expected.
5. **Convert the materials:** select the `Assets/AlchemyLab` folder, then **Tools → Wizard's Apprentice → Alchemy Lab → 1. Convert HDRP materials to URP**.
   - A report is written to `Assets/AlchemyLab/ConversionReport.txt`.
   - Lines marked `APPROX` came from custom shaders and were rebuilt from their textures and colours. Check those and adjust colours in the Inspector if needed.
6. **Clean the prefabs:** **Tools → … → 2. Remove missing scripts from prefabs.** This removes the old lab scripts we did not copy.
7. **Build the room:** drag prefabs from `Assets/AlchemyLab/Graph/Prefabs` into the scene. Useful ones:
   - `Cauldron`
   - `Flask_*`
   - `Book01-03`
   - `Candle`, `Candelabrum`
   - `ChestRoot`, `Globe`, `Box`, `Bucket`, `Cup`
   - `Dragon`, `BoarHead`
8. **Make props grabbable:** select them in the scene, then **Tools → … → 3. Make selected objects grabbable (XRI 3)**. This adds a collider, a Rigidbody and an XR Grab Interactable.
   - For ingredients, also add our `Ingredient` script.
   - The cauldron gets our `Cauldron` script on a trigger collider above the liquid (see the main README).

## If something looks wrong

| Problem | Fix |
|---|---|
| Still pink after step 5 | The project is not on URP (Edit → Project Settings → Graphics should show a URP asset), or the folder was not selected. Run step 5 again. |
| Textures grey / missing | The lab was cloned without LFS. Run `git lfs pull` in the lab folder and copy again. |
| A material is too dark or the wrong colour | Select it and change **Base Color** (and **Emission** for glowing things) in the Inspector. |
| Glass is invisible | Raise the alpha of **Base Color** on that material (the original glass was 5 % opaque). |
| A prefab shows "missing script" warnings | Run step 6 again. Nested prefabs sometimes need a second pass. |
| An object falls through the table | It needs a collider. Use step 8, or add a Box Collider by hand. |

Licence: the Alchemy Lab repo has no licence file. It's a public Unity Technologies sample, so credit "VR Alchemy Lab – Unity Technologies" in the technical document and use it for this course project only.
