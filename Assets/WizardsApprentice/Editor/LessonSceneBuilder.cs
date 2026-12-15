// Builds the whole playable lesson scene in one click:
//   Tools > Wizard's Apprentice > Build Lesson Scene
// Room + Alchemy Lab props + XR rig + wand + 3 stations (levitation, potion, spells) + instruction book + results board.
// Needs a Unity 6 project made from the "VR" template (URP + OpenXR + XR Interaction Toolkit 3 + Starter Assets).
// If Assets/AlchemyLab is missing, simple shapes are used instead of the lab models.
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using WizardsApprentice.Core;
using WizardsApprentice.Levitation;
using WizardsApprentice.Potion;
using WizardsApprentice.Spells;
using WizardsApprentice.WandSystem;

namespace WizardsApprentice.EditorTools
{
    public static class LessonSceneBuilder
    {
        public const string ScenePath = "Assets/WizardsApprentice/Scenes/WizardLesson.unity";
        const string GenDir = "Assets/WizardsApprentice/Generated";
        const string LabPrefabs = "Assets/AlchemyLab/Graph/Prefabs/";
        const string LabMats = "Assets/AlchemyLab/Graph/Materials/";

        static Shader _lit, _unlit;

        [MenuItem("Tools/Wizard's Apprentice/Build Lesson Scene", priority = 0)]
        public static void Build()
        {
            _lit = Shader.Find("Universal Render Pipeline/Lit");
            _unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (_lit == null)
            {
                EditorUtility.DisplayDialog("Wizard's Apprentice",
                    "This project is not using URP. Create the project from the Unity 6 \"VR\" template, then copy the Assets folder of the zip into it.", "OK");
                return;
            }

            GameObject rigPrefab = FindRig();
            if (rigPrefab == null) { ImportStarterAssets(); return; }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureTmpResources();
            Directory.CreateDirectory(GenDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Object.DestroyImmediate(cam.gameObject);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.28f, 0.24f);

            // ---------------- XR rig, interaction manager, UI event system
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
                new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<XRUIInputModule>();
            }
            Camera head = rig.GetComponentInChildren<Camera>(true);

            // ---------------- room
            var room = new GameObject("Room").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor (teleport anywhere)";
            floor.transform.SetParent(room);
            floor.transform.localScale = new Vector3(0.9f, 1f, 0.9f); // 9 x 9 m
            Paint(floor, LabMat("Ground") ?? LabMat("Slab") ?? LabMat("Wood01"), new Color(0.35f, 0.27f, 0.2f));
            floor.AddComponent<TeleportationArea>();

            Material wallMat = LabMat("Wall");
            Wall(room, "Wall N", new Vector3(0, 1.5f, 4.5f), new Vector3(9f, 3f, 0.2f), wallMat);
            Wall(room, "Wall S", new Vector3(0, 1.5f, -4.5f), new Vector3(9f, 3f, 0.2f), wallMat);
            Wall(room, "Wall E", new Vector3(4.5f, 1.5f, 0), new Vector3(0.2f, 3f, 9f), wallMat);
            Wall(room, "Wall W", new Vector3(-4.5f, 1.5f, 0), new Vector3(0.2f, 3f, 9f), wallMat);

            PointLight(room, "Warm light 1", new Vector3(-2f, 2.6f, 2f), new Color(1f, 0.75f, 0.5f), 6f, 1.2f);
            PointLight(room, "Warm light 2", new Vector3(2f, 2.6f, 2f), new Color(1f, 0.75f, 0.5f), 6f, 1.2f);
            PointLight(room, "Cauldron light", new Vector3(0f, 1.6f, 3.4f), new Color(0.6f, 0.4f, 1f), 3f, 1.5f);

            // decor (only if the Alchemy Lab props are in the project)
            var decor = new GameObject("Decor").transform;
            Prop("Shelf", new Vector3(-4.1f, 0, 0.3f), 90, decor);
            Prop("Wardrobe", new Vector3(4.1f, 0, -1.6f), -90, decor);
            Prop("Candelabrum", new Vector3(-1.3f, 0, 4.0f), 0, decor);
            Prop("Globe", new Vector3(-3.6f, 0, 3.8f), 30, decor);
            Prop("Portable stove", new Vector3(1.2f, 0, 4.1f), 0, decor);

            // ---------------- lesson manager + logger
            var lessonGo = new GameObject("Lesson");
            var logger = lessonGo.AddComponent<SessionLogger>();
            var lesson = lessonGo.AddComponent<LessonManager>();
            lesson.logger = logger;
            SetInstruction(lesson, Station.Levitation, "Lesson 1 – Levitation",
                "Point your wand at the <b>book</b> on the left table, hold the grip button and float it onto the glowing pedestal.");
            SetInstruction(lesson, Station.Potion, "Lesson 2 – Potions",
                "Walk to the cauldron. Drop the potions into it in the order of the recipe.");

            // ---------------- instruction book (floating canvas above a reading desk)
            var desk = Prop("Reading Desk", new Vector3(-0.9f, 0, 1.9f), 180, decor, placeholderSize: new Vector3(0.6f, 1f, 0.5f));
            var bookCanvas = MakeCanvas("Instruction Book", new Vector3(-0.9f, TopY(desk) + 0.45f, 1.9f), new Vector2(620, 420), head);
            Panel(bookCanvas.transform, new Color(0.12f, 0.08f, 0.05f, 0.85f));
            var title = MakeText(bookCanvas.transform, "Title", "Welcome, apprentice!", 46, FontStyles.Bold, new Vector2(0, 0.78f), new Vector2(1, 1));
            var body = MakeText(bookCanvas.transform, "Body", "Pick up your wand.", 32, FontStyles.Normal, new Vector2(0, 0), new Vector2(1, 0.78f));
            var book = bookCanvas.gameObject.AddComponent<InstructionBook>();
            book.titleText = title;
            book.bodyText = body;
            lesson.book = book;

            // ---------------- wand on a stand near the start
            var stand = Prop("CandleSupport", new Vector3(0.5f, 0, 0.9f), 0, room, placeholderSize: new Vector3(0.3f, 0.9f, 0.3f));
            var wand = MakeWand(new Vector3(0.5f, TopY(stand) + 0.03f, 0.9f));

            // ---------------- station 1: levitation
            var lev = new GameObject("Station 1 – Levitation").transform;
            var levTable = Prop("Table", new Vector3(-2.6f, 0, 1.4f), 90, lev, placeholderSize: new Vector3(1.6f, 0.8f, 0.8f));
            var levBook = Prop("Book01", new Vector3(-2.6f, TopY(levTable) + 0.01f, 1.4f), 20, lev, placeholderSize: new Vector3(0.25f, 0.06f, 0.18f));
            MakeGrabbable(levBook, farAttach: true);
            levBook.AddComponent<LevitationObject>();

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.SetParent(lev);
            pedestal.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
            pedestal.transform.position = new Vector3(-2.6f, 0.5f, 3.0f);
            Paint(pedestal, LabMat("Metal01") ?? LabMat("Gold01"), new Color(0.5f, 0.5f, 0.55f));
            var socketGo = new GameObject("Pedestal Socket");
            socketGo.transform.SetParent(lev);
            socketGo.transform.position = new Vector3(-2.6f, 1.12f, 3.0f);
            var sCol = socketGo.AddComponent<SphereCollider>();
            sCol.isTrigger = true;
            sCol.radius = 0.25f;
            socketGo.AddComponent<XRSocketInteractor>();
            var goal = socketGo.AddComponent<PedestalGoal>();
            goal.idleGlow = PointLight(socketGo.transform, "Glow", socketGo.transform.position, new Color(0.3f, 0.8f, 1f), 1.5f, 2f).gameObject;

            // ---------------- station 2: potion
            var pot = new GameObject("Station 2 – Potion").transform;
            var cauldron = Prop("Cauldron", new Vector3(0f, 0, 3.4f), 0, pot, placeholderSize: new Vector3(0.8f, 0.7f, 0.8f));
            Bounds cb = GetBounds(cauldron);

            var liquid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            liquid.name = "Liquid surface";
            Object.DestroyImmediate(liquid.GetComponent<Collider>());
            liquid.transform.SetParent(pot);
            liquid.transform.position = new Vector3(cb.center.x, cb.max.y - 0.08f, cb.center.z);
            liquid.transform.localScale = new Vector3(cb.size.x * 0.7f, 0.004f, cb.size.z * 0.7f);
            var liquidMat = SaveMat("PotionLiquid", _lit, new Color(0.2f, 0.35f, 0.6f), 0.9f);
            liquid.GetComponent<Renderer>().sharedMaterial = liquidMat;

            var trig = new GameObject("Cauldron (recipe check)");
            trig.transform.SetParent(pot);
            trig.transform.position = new Vector3(cb.center.x, cb.max.y - 0.05f, cb.center.z);
            var tCol = trig.AddComponent<BoxCollider>();
            tCol.isTrigger = true;
            tCol.size = new Vector3(cb.size.x * 0.6f, 0.3f, cb.size.z * 0.6f);
            var cauldronLogic = trig.AddComponent<Cauldron>();
            cauldronLogic.recipe = SaveRecipe();
            cauldronLogic.liquidRenderer = liquid.GetComponent<Renderer>();
            cauldronLogic.center = trig.transform;
            cauldronLogic.stirringWand = wand;
            cauldronLogic.stirRadius = Mathf.Max(0.2f, Mathf.Min(cb.size.x, cb.size.z) * 0.4f);
            cauldronLogic.stirMinHeight = -0.35f;
            cauldronLogic.stirMaxHeight = 0.2f;

            var ingTable = Prop("Table", new Vector3(1.5f, 0, 3.3f), 90, pot, placeholderSize: new Vector3(1.6f, 0.8f, 0.8f));
            float ty = TopY(ingTable) + 0.01f;
            AddIngredient(pot, "Flask_Open_Cyan", "cyan", "cyan potion", new Vector3(1.5f, ty, 2.9f), new Color(0.2f, 0.9f, 1f));
            AddIngredient(pot, "Flask_Open_Orange", "orange", "orange potion", new Vector3(1.5f, ty, 3.3f), new Color(1f, 0.5f, 0.1f));
            AddIngredient(pot, "Flask_Open_Pink", "pink", "pink potion", new Vector3(1.5f, ty, 3.7f), new Color(1f, 0.4f, 0.8f));

            // ---------------- station 3: spells
            var sp = new GameObject("Station 3 – Spells").transform;
            var dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummy.name = "Training dummy";
            dummy.transform.SetParent(sp);
            dummy.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            dummy.transform.position = new Vector3(3.6f, 0.9f, 0.8f);
            Paint(dummy, LabMat("Tablecloth"), new Color(0.6f, 0.15f, 0.1f));
            var target = dummy.AddComponent<SpellTarget>();
            Prop("SkullOnSupport", new Vector3(3.6f, 0, 2.0f), -90, sp);

            var trailGo = new GameObject("Spell trail");
            trailGo.transform.SetParent(sp);
            var trail = trailGo.AddComponent<LineRenderer>();
            trail.widthMultiplier = 0.012f;
            trail.positionCount = 0;
            trail.useWorldSpace = true;
            trail.numCapVertices = 4;
            trail.sharedMaterial = SaveMat("SpellTrail", _unlit, new Color(0.6f, 0.9f, 1f), 0f);

            var spellsGo = new GameObject("Spells");
            spellsGo.transform.SetParent(sp);
            var caster = spellsGo.AddComponent<SpellCaster>();
            caster.wand = wand;
            caster.head = head ? head.transform : null;
            caster.trail = trail;
            var orb = SaveProjectilePrefab();
            foreach (var def in caster.spells) def.projectilePrefab = orb;
            var station = spellsGo.AddComponent<SpellStation>();
            station.caster = caster;
            station.target = target;

            // ---------------- results board
            var resultsGo = new GameObject("Results Board");
            var resultsCanvas = MakeCanvas("Board", new Vector3(-1.4f, 1.7f, 4.3f), new Vector2(700, 520), head);
            resultsCanvas.transform.SetParent(resultsGo.transform, true);
            Panel(resultsCanvas.transform, new Color(0.05f, 0.05f, 0.12f, 0.9f));
            var resultsText = MakeText(resultsCanvas.transform, "Text", "", 34, FontStyles.Normal, new Vector2(0, 0.2f), new Vector2(1, 1));
            var results = resultsGo.AddComponent<ResultsBoard>();
            results.text = resultsText;
            results.spellStation = station;
            results.boardRoot = resultsCanvas.gameObject;
            var btn = MakeButton(resultsCanvas.transform, "Restart lesson");
            UnityEventTools.AddPersistentListener(btn.onClick, new UnityAction(results.Restart));

            // ---------------- save
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();

            Selection.activeGameObject = lessonGo;
            EditorUtility.DisplayDialog("Wizard's Apprentice",
                "The lesson scene is ready (Assets/WizardsApprentice/Scenes/WizardLesson.unity).\n\n" +
                "Press Play with Quest Link, or use the XR Device Simulator.\nIn the Editor, press N to skip to the next station.\n\n" +
                "To run on the headset: File > Build Profiles > Android > Build And Run.", "OK");
        }

        // ================================================================ pieces
        static Wand MakeWand(Vector3 pos)
        {
            var go = new GameObject("Wand");
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, -30, 0));

            var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stick.name = "Stick";
            Object.DestroyImmediate(stick.GetComponent<Collider>());
            stick.transform.SetParent(go.transform, false);
            stick.transform.localRotation = Quaternion.Euler(90, 0, 0);
            stick.transform.localScale = new Vector3(0.018f, 0.16f, 0.018f); // 32 cm along +Z
            Paint(stick, LabMat("Wood02") ?? LabMat("Wood01"), new Color(0.3f, 0.18f, 0.08f));

            var col = go.AddComponent<CapsuleCollider>();
            col.direction = 2;
            col.radius = 0.015f;
            col.height = 0.32f;
            go.AddComponent<Rigidbody>();

            var tip = new GameObject("Tip").transform;
            tip.SetParent(go.transform, false);
            tip.localPosition = new Vector3(0, 0, 0.16f);
            var grip = new GameObject("Grip").transform;
            grip.SetParent(go.transform, false);
            grip.localPosition = new Vector3(0, 0, -0.08f);

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.attachTransform = grip;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            SetFarAttach(grab, 1); // near: the wand jumps to the hand

            var glow = PointLight(tip, "Tip glow", tip.position, new Color(0.6f, 0.85f, 1f), 0.6f, 1.5f);
            var wand = go.AddComponent<Wand>();
            wand.tip = tip;
            wand.heldGlow = glow.gameObject;
            return wand;
        }

        static void AddIngredient(Transform parent, string prefab, string id, string display, Vector3 pos, Color fallback)
        {
            var go = Prop(prefab, pos, 0, parent, placeholderSize: new Vector3(0.09f, 0.2f, 0.09f), placeholderColor: fallback);
            MakeGrabbable(go, farAttach: false);
            var ing = go.AddComponent<Ingredient>();
            ing.ingredientId = id;
            ing.displayName = display;
        }

        static void MakeGrabbable(GameObject go, bool farAttach)
        {
            if (go.GetComponentInChildren<Collider>() == null)
            {
                Bounds b = GetBounds(go);
                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(b.center);
                Vector3 ls = go.transform.lossyScale;
                box.size = new Vector3(b.size.x / Mathf.Max(ls.x, 1e-4f), b.size.y / Mathf.Max(ls.y, 1e-4f), b.size.z / Mathf.Max(ls.z, 1e-4f));
            }
            foreach (var mc in go.GetComponentsInChildren<MeshCollider>()) mc.convex = true; // required with a Rigidbody
            if (go.GetComponent<Rigidbody>() == null) go.AddComponent<Rigidbody>();
            var grab = go.GetComponent<XRGrabInteractable>();
            if (grab == null) grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            SetFarAttach(grab, farAttach ? 2 : 1);
        }

        // 0 = defer to interactor, 1 = near (comes to hand), 2 = far (floats at the ray end)
        static void SetFarAttach(XRGrabInteractable grab, int mode)
        {
            var so = new SerializedObject(grab);
            var p = so.FindProperty("m_FarAttachMode");
            if (p != null) { p.intValue = mode; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static PotionRecipe SaveRecipe()
        {
            string path = GenDir + "/LessonRecipe.asset";
            var r = AssetDatabase.LoadAssetAtPath<PotionRecipe>(path);
            if (r == null) { r = ScriptableObject.CreateInstance<PotionRecipe>(); AssetDatabase.CreateAsset(r, path); }
            r.potionName = "Potion of Focus";
            r.startLiquidColor = new Color(0.2f, 0.35f, 0.6f);
            r.steps = new List<RecipeStep>
            {
                new RecipeStep { type = StepType.AddIngredient, ingredientId = "cyan",   instruction = "Add the <b>cyan</b> potion.",   liquidColorAfter = new Color(0.2f, 0.75f, 0.8f) },
                new RecipeStep { type = StepType.AddIngredient, ingredientId = "orange", instruction = "Add the <b>orange</b> potion.", liquidColorAfter = new Color(0.55f, 0.6f, 0.3f) },
                new RecipeStep { type = StepType.Stir, stirTurns = 3, instruction = "Stir with your wand: <b>3 turns</b> inside the cauldron.", liquidColorAfter = new Color(0.5f, 0.25f, 0.6f) },
                new RecipeStep { type = StepType.AddIngredient, ingredientId = "pink",   instruction = "Add the <b>pink</b> potion.",   liquidColorAfter = new Color(1f, 0.8f, 0.25f) },
            };
            EditorUtility.SetDirty(r);
            AssetDatabase.SaveAssets();
            return r;
        }

        static SpellProjectile SaveProjectilePrefab()
        {
            string path = GenDir + "/SpellOrb.prefab";
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "SpellOrb";
            orb.transform.localScale = Vector3.one * 0.12f;
            orb.GetComponent<SphereCollider>().isTrigger = true;
            var rb = orb.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var mat = SaveMat("SpellOrb", _lit, Color.white, 0.5f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.white * 2f);
            orb.GetComponent<Renderer>().sharedMaterial = mat;
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(orb.transform, false);
            light.type = LightType.Point;
            light.range = 2f;
            light.intensity = 2f;
            var proj = orb.AddComponent<SpellProjectile>();
            proj.tintRenderers = new[] { orb.GetComponent<Renderer>() };
            proj.tintLight = light;
            var saved = PrefabUtility.SaveAsPrefabAsset(orb, path);
            Object.DestroyImmediate(orb);
            return saved.GetComponent<SpellProjectile>();
        }

        // ================================================================ helpers
        static GameObject FindRig()
        {
            string[] wanted = { "XR Origin (XR Rig)", "XR Origin (VR)", "XR Origin" };
            var guids = AssetDatabase.FindAssets("XR Origin t:Prefab");
            foreach (string name in wanted)
                foreach (var g in guids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
                }
            return null;
        }

        static void ImportStarterAssets()
        {
            bool imported = false;
            foreach (var s in UnityEditor.PackageManager.UI.Sample.FindByPackage("com.unity.xr.interaction.toolkit", null))
            {
                if (s.displayName == "Starter Assets")
                {
                    imported = s.Import(UnityEditor.PackageManager.UI.Sample.ImportOptions.OverridePreviousImports);
                    break;
                }
            }
            EditorUtility.DisplayDialog("Wizard's Apprentice",
                imported
                    ? "The XR Interaction Toolkit \"Starter Assets\" (the XR rig) were just imported.\nWait for Unity to finish compiling, then run Tools > Wizard's Apprentice > Build Lesson Scene again."
                    : "No XR rig found. Create the project from the Unity 6 \"VR\" template, or import Package Manager > XR Interaction Toolkit > Samples > Starter Assets, then run this again.",
                "OK");
        }

        static void EnsureTmpResources()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
                TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        static void SetInstruction(LessonManager lesson, Station s, string title, string text)
        {
            var info = lesson.stations.Find(i => i.station == s);
            if (info == null) return;
            info.title = title;
            info.instruction = text;
        }

        static Material LabMat(string name) => AssetDatabase.LoadAssetAtPath<Material>(LabMats + name + ".mat");

        static Material SaveMat(string name, Shader shader, Color color, float smoothness)
        {
            string path = GenDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Paint(GameObject go, Material labMat, Color fallback)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            if (labMat != null) { r.sharedMaterial = labMat; return; }
            r.sharedMaterial = SaveMat("Plain_" + ColorUtility.ToHtmlStringRGB(fallback), _lit, fallback, 0.3f);
        }

        static void Wall(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(parent);
            w.transform.position = pos;
            w.transform.localScale = size;
            Paint(w, mat, new Color(0.45f, 0.42f, 0.38f));
        }

        static Light PointLight(Transform parent, string name, Vector3 pos, Color color, float range, float intensity)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, true);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            return l;
        }

        /// Instantiates an Alchemy Lab prefab standing on the floor (or a placeholder box if the lab is not in the project).
        static GameObject Prop(string name, Vector3 pos, float yRot, Transform parent,
                               Vector3? placeholderSize = null, Color? placeholderColor = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LabPrefabs + name + ".prefab");
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            }
            else
            {
                if (placeholderSize == null) return null; // decor only: skip
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name + " (placeholder)";
                go.transform.SetParent(parent);
                go.transform.localScale = placeholderSize.Value;
                Paint(go, null, placeholderColor ?? new Color(0.4f, 0.3f, 0.2f));
            }
            go.transform.rotation = Quaternion.Euler(0, yRot, 0);
            go.transform.position = pos;
            Bounds b = GetBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            return go;
        }

        static Bounds GetBounds(GameObject go)
        {
            if (go == null) return new Bounds(Vector3.zero, Vector3.zero);
            bool has = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            if (!has) b = new Bounds(go.transform.position, Vector3.one * 0.1f);
            return b;
        }

        static float TopY(GameObject go) => go == null ? 0.9f : GetBounds(go).max.y;

        // ---------------- UI
        static Canvas MakeCanvas(string name, Vector3 pos, Vector2 size, Camera cam)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * 0.001f;
            rt.position = pos;
            return canvas;
        }

        static void Panel(Transform parent, Color c)
        {
            var go = new GameObject("Background", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = c;
        }

        static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, FontStyles style, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = new Color(1f, 0.95f, 0.85f);
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.Normal;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = new Vector2(30, 20); rt.offsetMax = new Vector2(-30, -20);
            return t;
        }

        static Button MakeButton(Transform parent, string label)
        {
            var go = new GameObject("Restart Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.25f, 0.04f); rt.anchorMax = new Vector2(0.75f, 0.18f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.35f, 0.25f, 0.6f);
            var t = MakeText(go.transform, "Label", label, 34, FontStyles.Bold, Vector2.zero, Vector2.one);
            t.alignment = TextAlignmentOptions.Center;
            ((RectTransform)t.transform).offsetMin = ((RectTransform)t.transform).offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }
    }
}
