// Editor helper: builds the whole classroom scene from Unity primitives and wires every script,
// so the team can test the lesson on the Quest immediately and replace the placeholder meshes
// with free fantasy assets later (keep the objects' names and components, swap only the visuals).
//
// Menu:  Wizard's Apprentice > 1. Configure project for Quest
//        Wizard's Apprentice > 2. Build classroom scene
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using WizardsApprentice.Data;
using WizardsApprentice.Interaction;
using WizardsApprentice.Lesson;
using WizardsApprentice.Stations;
using WizardsApprentice.UI;
using Object = UnityEngine.Object;

namespace WizardsApprentice.EditorTools
{
    public static class WizardSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Classroom.unity";
        const float TableH = 0.9f;

        // ------------------------------------------------------------------ project settings
        [MenuItem("Wizard's Apprentice/1. Configure project for Quest")]
        public static void ConfigureForQuest()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.companyName = "M2 MMVAI";
            PlayerSettings.productName = "The Wizard's Apprentice";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.m2mmvai.wizardsapprentice");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            QualitySettings.vSyncCount = 0;
            Debug.Log("[Wizard] Android/Quest player settings applied. Still manual: Project Settings > XR Plug-in Management > Android > OpenXR + Meta Quest Support (see docs/Unity_Setup_Guide.md).");
        }

        // ------------------------------------------------------------------ scene
        [MenuItem("Wizard's Apprentice/2. Build classroom scene")]
        public static void BuildScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var root = new GameObject("Classroom").transform;

            // --- room
            Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0, -0.05f, 0), new Vector3(9, 0.1f, 9), Mat("Floor", new Color(0.25f, 0.2f, 0.18f)));
            Prim(PrimitiveType.Cube, "Ceiling", root, new Vector3(0, 3.5f, 0), new Vector3(9, 0.1f, 9), Mat("Ceiling", new Color(0.15f, 0.12f, 0.2f)));
            Material wall = Mat("Wall", new Color(0.35f, 0.3f, 0.4f));
            Prim(PrimitiveType.Cube, "Wall_N", root, new Vector3(0, 1.75f, 4.5f), new Vector3(9, 3.5f, 0.1f), wall);
            Prim(PrimitiveType.Cube, "Wall_S", root, new Vector3(0, 1.75f, -4.5f), new Vector3(9, 3.5f, 0.1f), wall);
            Prim(PrimitiveType.Cube, "Wall_E", root, new Vector3(4.5f, 1.75f, 0), new Vector3(0.1f, 3.5f, 9), wall);
            Prim(PrimitiveType.Cube, "Wall_W", root, new Vector3(-4.5f, 1.75f, 0), new Vector3(0.1f, 3.5f, 9), wall);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.intensity = 0.7f;
            var lamp = new GameObject("CandleLight").AddComponent<Light>();
            lamp.type = LightType.Point; lamp.range = 8; lamp.intensity = 1.2f; lamp.color = new Color(1f, 0.85f, 0.6f);
            lamp.transform.SetParent(root); lamp.transform.position = new Vector3(0, 3f, 0);

            // --- stations on a ring: anchor (user) at 2.2 m, table at 3.1 m
            string[] names = { "Wand", "Levitation", "Potion", "Spells", "Results" };
            float[] angles = { 180, 252, 324, 36, 108 };
            var anchors = new Transform[5];
            var highlights = new GameObject[5];
            var bookPoints = new Transform[5];
            var tables = new Transform[5];
            var dirs = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                float a = angles[i] * Mathf.Deg2Rad;
                dirs[i] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Quaternion face = Quaternion.LookRotation(dirs[i]);

                var st = new GameObject("Station_" + names[i]).transform; st.SetParent(root);
                var anchor = new GameObject("Anchor_" + names[i]);
                anchor.transform.SetParent(st);
                anchor.transform.SetPositionAndRotation(dirs[i] * 2.2f, face);
                var box = anchor.AddComponent<BoxCollider>(); box.size = new Vector3(1.2f, 0.05f, 1.2f); box.center = new Vector3(0, 0.02f, 0);
                AddTeleportAnchor(anchor);
                anchors[i] = anchor.transform;

                var hl = Prim(PrimitiveType.Cylinder, "Highlight", anchor.transform, Vector3.zero, new Vector3(1.0f, 0.005f, 1.0f),
                              Mat("Highlight", new Color(0.3f, 0.8f, 1f), true));
                Object.DestroyImmediate(hl.GetComponent<Collider>());
                hl.transform.localPosition = new Vector3(0, 0.01f, 0);
                highlights[i] = hl;

                var table = Prim(PrimitiveType.Cube, "Table", st, dirs[i] * 3.1f + Vector3.up * TableH / 2, new Vector3(1.8f, TableH, 0.8f), Mat("Wood", new Color(0.45f, 0.3f, 0.18f)));
                table.transform.rotation = face;
                tables[i] = table.transform;

                var bp = new GameObject("BookPoint").transform; bp.SetParent(st);
                bp.position = dirs[i] * 3.0f + Vector3.up * 1.7f;
                bookPoints[i] = bp;
            }

            // --- station 1: wand on a stand
            var wandSt = tables[0];
            Prim(PrimitiveType.Cylinder, "WandStand", wandSt, Vector3.zero, new Vector3(0.06f, 0.04f, 0.06f), Mat("Gold", new Color(0.8f, 0.65f, 0.2f))).transform.position = At(tables[0], 0, 0, TableH + 0.04f);
            var wandGo = new GameObject("Wand");
            wandGo.transform.SetPositionAndRotation(At(tables[0], 0, 0, TableH + 0.12f), Quaternion.LookRotation(Vector3.Cross(Vector3.up, dirs[0]), Vector3.up));
            var wandBody = wandGo.AddComponent<Rigidbody>(); wandBody.mass = 0.05f;
            var wb = wandGo.AddComponent<BoxCollider>(); wb.size = new Vector3(0.08f, 0.08f, 0.36f);
            var wandModel = Prim(PrimitiveType.Cylinder, "Model", wandGo.transform, Vector3.zero, new Vector3(0.02f, 0.15f, 0.02f), Mat("WandWood", new Color(0.35f, 0.2f, 0.1f), true));
            Object.DestroyImmediate(wandModel.GetComponent<Collider>());
            wandModel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var tip = new GameObject("Tip").transform; tip.SetParent(wandGo.transform); tip.localPosition = new Vector3(0, 0, 0.15f);
            Grabbable(wandGo);
            var wand = wandGo.AddComponent<Wand>();
            wandGo.AddComponent<ReturnToStand>();
            Set(wand, "tip", tip); Set(wand, "glowRenderer", wandModel.GetComponent<Renderer>());
            wand.gameObject.AddComponent<AudioSource>().playOnAwake = false;
            Set(wand, "pickUpSound", wandGo.GetComponent<AudioSource>());

            // --- station 2: feather + pedestal
            var feather = new GameObject("Feather");
            feather.transform.position = At(tables[1], -0.5f, 0, TableH + 0.1f);
            feather.AddComponent<Rigidbody>().mass = 0.02f;
            var fb = feather.AddComponent<BoxCollider>(); fb.size = new Vector3(0.1f, 0.08f, 0.22f);
            var fm = Prim(PrimitiveType.Sphere, "Model", feather.transform, Vector3.zero, new Vector3(0.05f, 0.008f, 0.18f), Mat("Feather", new Color(0.95f, 0.95f, 1f), true));
            Object.DestroyImmediate(fm.GetComponent<Collider>());
            Grabbable(feather);
            var fComp = feather.AddComponent<Feather>();
            feather.AddComponent<ReturnToStand>();
            var spark = Particles("Sparkle", feather.transform, Vector3.zero, 25f, new Color(0.8f, 0.9f, 1f), 0.6f, 0.02f, false);
            Set(fComp, "sparkleTrail", spark);

            var ped = Prim(PrimitiveType.Cylinder, "Pedestal", tables[1], Vector3.zero, new Vector3(0.3f, 0.12f, 0.3f), Mat("Pedestal", new Color(0.6f, 0.6f, 0.65f)));
            ped.transform.position = At(tables[1], 0.6f, 0, TableH + 0.12f);
            var hover = new GameObject("HoverPoint").transform; hover.SetParent(ped.transform, true); hover.position = ped.transform.position + Vector3.up * 0.3f;
            var zone = new GameObject("Zone"); zone.transform.SetParent(ped.transform, true); zone.transform.position = ped.transform.position + Vector3.up * 0.3f;
            var zc = zone.AddComponent<BoxCollider>(); zc.isTrigger = true; zc.size = new Vector3(0.45f, 0.5f, 0.45f);
            var zrb = zone.AddComponent<Rigidbody>(); zrb.isKinematic = true;
            var pedLight = new GameObject("PedestalLight").AddComponent<Light>(); pedLight.transform.SetParent(ped.transform, true);
            pedLight.transform.position = hover.position; pedLight.type = LightType.Point; pedLight.range = 2f; pedLight.color = new Color(0.3f, 1f, 0.6f); pedLight.enabled = false;
            var pc = zone.AddComponent<LevitationPedestal>();
            Set(pc, "hoverPoint", hover); Set(pc, "pedestalLight", pedLight); Set(pc, "pedestalRenderer", ped.GetComponent<Renderer>());
            Set(pc, "successBurst", Particles("Burst", hover, Vector3.zero, 0f, new Color(0.3f, 1f, 0.6f), 1f, 0.04f, true));
            zone.AddComponent<AudioSource>().playOnAwake = false;
            Set(pc, "chime", zone.GetComponent<AudioSource>());

            // --- station 3: cauldron + ingredients
            var cauldron = Prim(PrimitiveType.Cylinder, "Cauldron", tables[2], Vector3.zero, new Vector3(0.6f, 0.15f, 0.6f), Mat("Iron", new Color(0.1f, 0.1f, 0.12f)));
            cauldron.transform.position = At(tables[2], 0, 0, TableH + 0.15f);
            Object.DestroyImmediate(cauldron.GetComponent<Collider>());
            var cBox = cauldron.AddComponent<BoxCollider>(); cBox.size = new Vector3(1f, 2f, 1f);   // solid body: ingredients rest on top
            var cRb = cauldron.AddComponent<Rigidbody>(); cRb.isKinematic = true;
            var liquid = Prim(PrimitiveType.Cylinder, "Liquid", cauldron.transform, Vector3.zero, new Vector3(0.9f, 0.02f, 0.9f), Mat("Liquid", new Color(0.2f, 0.4f, 1f), true));
            Object.DestroyImmediate(liquid.GetComponent<Collider>());
            liquid.transform.position = cauldron.transform.position + Vector3.up * 0.152f;
            var zoneGo = new GameObject("DropZone"); zoneGo.transform.SetParent(cauldron.transform, false);
            var cTrig = zoneGo.AddComponent<BoxCollider>(); cTrig.isTrigger = true; cTrig.center = new Vector3(0, 1.5f, 0); cTrig.size = new Vector3(0.9f, 2.5f, 0.9f);
            var cScript = cauldron.AddComponent<Cauldron>();
            Set(cScript, "wand", wand); Set(cScript, "stirCenter", liquid.transform); Set(cScript, "liquid", liquid.GetComponent<Renderer>());
            Set(cScript, "liquidSwirl", liquid.transform);
            Set(cScript, "errorSmoke", Particles("ErrorSmoke", cauldron.transform, new Vector3(0, 0.25f, 0), 0f, new Color(0.3f, 0.8f, 0.2f), 1.5f, 0.15f, true));
            Set(cScript, "successBubbles", Particles("Bubbles", cauldron.transform, new Vector3(0, 0.2f, 0), 0f, new Color(0.7f, 0.9f, 1f), 1f, 0.05f, true));
            foreach (var n in new[] { "bubbleSound", "errorSound", "stirSound" })
            { var go = new GameObject(n); go.transform.SetParent(cauldron.transform, false); var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; Set(cScript, n, src); }

            string[] ids = { "A", "B", "C" };
            Color[] cols = { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.8f, 0.3f), new Color(0.95f, 0.8f, 0.2f) };
            for (int k = 0; k < 3; k++)
            {
                var ing = Prim(PrimitiveType.Sphere, "Ingredient_" + ids[k], tables[2], Vector3.zero, Vector3.one * 0.12f, Mat("Ing" + ids[k], cols[k], true));
                ing.transform.position = At(tables[2], 0.5f + k * 0.2f, 0, TableH + 0.07f);
                ing.AddComponent<Rigidbody>().mass = 0.1f;
                Grabbable(ing);
                ing.AddComponent<ReturnToStand>();
                var ic = ing.AddComponent<Ingredient>(); Set(ic, "id", ids[k]);
            }

            // --- station 4: spell target + trail
            var dummy = Prim(PrimitiveType.Cylinder, "TargetPole", tables[3], Vector3.zero, new Vector3(0.12f, 0.6f, 0.12f), Mat("Pole", new Color(0.4f, 0.3f, 0.2f)));
            dummy.transform.position = At(tables[3], 0, 0.1f, TableH + 0.6f);
            var head = Prim(PrimitiveType.Sphere, "TargetHead", dummy.transform, Vector3.zero, new Vector3(3.5f, 0.6f, 3.5f), Mat("TargetHead", new Color(0.8f, 0.8f, 0.8f)));
            head.transform.position = dummy.transform.position + Vector3.up * 0.7f;
            var sign = Text("SpellSign", root, "", 0.5f, new Vector2(1.2f, 0.3f), Color.white);
            sign.transform.position = head.transform.position + Vector3.up * 0.4f; sign.transform.rotation = Quaternion.LookRotation(dirs[3]);
            var trailGo = new GameObject("SpellTrail"); trailGo.transform.SetParent(root);
            var lr = trailGo.AddComponent<LineRenderer>(); lr.widthMultiplier = 0.015f; lr.numCapVertices = 4;
            lr.material = ParticleMat(); lr.positionCount = 0; lr.useWorldSpace = true;
            var spells = new GameObject("SpellStation"); spells.transform.SetParent(root);
            var sp = spells.AddComponent<SpellStation>();
            Set(sp, "wand", wand); Set(sp, "target", head.transform); Set(sp, "trail", lr); Set(sp, "signText", sign); Set(sp, "targetRenderer", head.GetComponent<Renderer>());
            Set(sp, "targetHitFx", Particles("HitFx", head.transform, Vector3.zero, 0f, new Color(1f, 0.9f, 0.4f), 1f, 0.05f, true));
            foreach (var n in new[] { "castSound", "fizzleSound" })
            { var go = new GameObject(n); go.transform.SetParent(spells.transform, false); var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; Set(sp, n, src); }

            // --- instruction book
            var book = new GameObject("InstructionBook"); book.transform.SetParent(root); book.transform.position = bookPoints[0].position;
            var panel = Prim(PrimitiveType.Cube, "Pages", book.transform, Vector3.zero, new Vector3(0.7f, 0.45f, 0.02f), Mat("Book", new Color(0.25f, 0.15f, 0.08f)));
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            var page = Text("PageText", book.transform, "", 0.45f, new Vector2(0.62f, 0.38f), new Color(1f, 0.95f, 0.8f));
            page.transform.localPosition = new Vector3(0, 0, -0.012f);
            var ib = book.AddComponent<InstructionBook>();
            Set(ib, "pageText", page);
            book.AddComponent<AudioSource>().playOnAwake = false; Set(ib, "pageTurnSound", book.GetComponent<AudioSource>());

            // --- results board + restart button
            var board = new GameObject("ResultsBoard"); board.transform.SetParent(root);
            board.transform.position = dirs[4] * 3.0f + Vector3.up * 1.7f;
            var bPanel = Prim(PrimitiveType.Cube, "Panel", board.transform, Vector3.zero, new Vector3(1.0f, 0.75f, 0.02f), Mat("Board", new Color(0.1f, 0.1f, 0.15f)));
            Object.DestroyImmediate(bPanel.GetComponent<Collider>());
            var bText = Text("ResultsText", board.transform, "", 0.4f, new Vector2(0.9f, 0.65f), Color.white);
            bText.alignment = TextAlignmentOptions.TopLeft; bText.transform.localPosition = new Vector3(0, 0, -0.012f);
            var btn = Prim(PrimitiveType.Cube, "RestartButton", board.transform, new Vector3(0, -0.5f, -0.03f), new Vector3(0.3f, 0.1f, 0.05f), Mat("Button", new Color(0.2f, 0.7f, 0.3f), true));
            btn.AddComponent<XRSimpleInteractable>();
            var rb = btn.AddComponent<RestartButton>();
            btn.AddComponent<AudioSource>().playOnAwake = false; Set(rb, "pressSound", btn.GetComponent<AudioSource>());
            var btnLabel = Text("RestartLabel", board.transform, "<b>Restart</b>", 0.5f, new Vector2(0.3f, 0.1f), Color.white);
            btnLabel.transform.localPosition = new Vector3(0, -0.5f, -0.062f);
            var rbd = board.AddComponent<ResultsBoard>();
            Set(rbd, "text", bText);
            SetArray(rbd, "showOnResults", new Object[] { bPanel, bText.gameObject, btn, btnLabel.gameObject });
            board.AddComponent<AudioSource>().playOnAwake = false; Set(rbd, "fanfare", board.GetComponent<AudioSource>());

            // --- lesson manager
            var lm = new GameObject("LessonManager");
            var lessonManager = lm.AddComponent<LessonManager>();
            var logger = lm.AddComponent<PerformanceLogger>();
            Set(lessonManager, "instructionBook", ib); Set(lessonManager, "logger", logger);
            var so = new SerializedObject(lessonManager);
            var steps = so.FindProperty("steps");
            for (int i = 0; i < 5 && i < steps.arraySize; i++)
            {
                var e = steps.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("stationHighlight").objectReferenceValue = highlights[i];
                e.FindPropertyRelative("bookAnchor").objectReferenceValue = bookPoints[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- XR rig (from the XRI Starter Assets sample, if imported)
            PlaceRig(anchors[0], tables[0]);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path == ScenePath)) { list.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
            Debug.Log("[Wizard] Classroom scene built: " + ScenePath);
        }

        // ------------------------------------------------------------------ helpers
        static Vector3 At(Transform table, float right, float forward, float height)
        {
            Vector3 f = table.forward; Vector3 r = Vector3.Cross(Vector3.up, f);
            return new Vector3(table.position.x, 0, table.position.z) + r * right + f * forward + Vector3.up * height;
        }

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static Material Mat(string name, Color c, bool emissive = false) => CreateMaterial(name, c, emissive);

        static Material CreateMaterial(string name, Color c, bool emissive)
        {
            string path = $"Assets/Materials/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { color = c };
            if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 0.4f); }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material ParticleMat()
        {
            const string path = "Assets/Materials/ParticleUnlit.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader) { color = Color.white };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, float rate, Color color, float life, float size, bool burst)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.playOnAwake = false; main.loop = !burst; main.startColor = color; main.startLifetime = life; main.startSize = size; main.startSpeed = burst ? 0.8f : 0.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = burst ? 0f : rate;
            if (burst) em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat();
            if (!burst) em.enabled = false;
            return ps;
        }

        static TextMeshPro Text(string name, Transform parent, string content, float size, Vector2 rect, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.text = content; t.fontSize = size; t.color = color; t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = rect;
            return t;
        }

        static void Grabbable(GameObject go)
        {
            var g = go.AddComponent<XRGrabInteractable>();
            g.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            g.useDynamicAttach = true;
        }

        static void AddTeleportAnchor(GameObject go)
        {
            Type t = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } })
                .FirstOrDefault(x => x.Name == "TeleportationAnchor");
            if (t == null) { Debug.LogWarning("[Wizard] TeleportationAnchor type not found (is XR Interaction Toolkit installed?)"); return; }
            var comp = (Component)go.AddComponent(t);
            // teleport destination = the anchor itself; keep the user's yaw facing the table
            var f = t.GetProperty("teleportAnchorTransform"); if (f != null) f.SetValue(comp, go.transform);
            var mo = t.GetProperty("matchOrientation");
            if (mo != null) mo.SetValue(comp, Enum.Parse(mo.PropertyType, "TargetUpAndForward"));
            var layers = InteractionLayerMask.GetMask("Teleport");
            if (layers != 0 && comp is XRBaseInteractable xi) xi.interactionLayers = layers;
        }

        static void PlaceRig(Transform anchor, Transform table)
        {
            var guids = AssetDatabase.FindAssets("t:Prefab XR Origin");
            var paths = guids.Select(AssetDatabase.GUIDToAssetPath).ToList();
            string pick = paths.FirstOrDefault(p => p.Contains("XR Origin (XR Rig)")) ?? paths.FirstOrDefault(p => p.Contains("XR Origin") && !p.Contains("Hands")) ?? paths.FirstOrDefault();
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (cam.name == "Main Camera") Object.DestroyImmediate(cam.gameObject);
            if (pick == null)
            {
                Debug.LogWarning("[Wizard] No XR Origin prefab found. Import Package Manager > XR Interaction Toolkit > Samples > Starter Assets, then drag the 'XR Origin (XR Rig)' prefab into the scene at Station_Wand/Anchor_Wand (and disable its smooth Move provider).");
                var cam = new GameObject("Main Camera (placeholder)").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.transform.position = anchor.position + Vector3.up * 1.6f;
                return;
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pick));
            inst.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            // teleport + snap turn only: disable smooth locomotion (motion sickness)
            foreach (var b in inst.GetComponentsInChildren<Behaviour>(true))
            {
                string n = b.GetType().Name;
                if (n.Contains("MoveProvider") || n.Contains("ContinuousTurn")) b.enabled = false;
                if (n.Contains("SnapTurnProvider")) b.enabled = true;
            }
            Debug.Log("[Wizard] XR rig placed from " + pick + " (smooth move disabled, snap turn on).");
        }

        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Wizard] field '{field}' not found on {target.GetType().Name}"); return; }
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case string s: p.stringValue = s; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case Color c: p.colorValue = c; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] items)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Wizard] field '{field}' not found"); return; }
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
