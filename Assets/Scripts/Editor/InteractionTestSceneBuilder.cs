#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using TMPro;
using WizardsApprentice.Data;
using WizardsApprentice.Interaction;
using WizardsApprentice.Lesson;
using WizardsApprentice.UI;

namespace WizardsApprentice.EditorTools
{
    /// <summary>
    /// Menu: Wizard's Apprentice → Create Interaction Test Scene.
    /// Builds a simple test scene (floor, XR rig, 4 teleport anchors, wand on a stand, book)
    /// so the interactions can be tried before the classroom exists.
    /// Needs the XR Interaction Toolkit "Starter Assets" sample imported
    /// (and the "XR Device Simulator" sample to test without a headset).
    /// </summary>
    public static class InteractionTestSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/InteractionTest.unity";

        [MenuItem("Wizard's Apprentice/Create Interaction Test Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Object.DestroyImmediate(Camera.main.gameObject); // the XR rig has its own camera

            // Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2f, 1f, 2f);

            // XR rig
            var rigPrefab = FindPrefab("XR Origin (XR Rig)");
            if (rigPrefab != null) PrefabUtility.InstantiatePrefab(rigPrefab);
            else Debug.LogError("XR Origin (XR Rig) not found: import the XR Interaction Toolkit 'Starter Assets' sample (Package Manager → XR Interaction Toolkit → Samples).");

            // XR Device Simulator (only used in the editor without a headset)
            var simPrefab = FindPrefab("XR Device Simulator");
            if (simPrefab != null) PrefabUtility.InstantiatePrefab(simPrefab);
            else Debug.LogWarning("XR Device Simulator not found: import its sample to test without a headset.");

            // Teleport anchors, one per station
            var stations = new (string name, Vector3 pos, Color color, LessonStep step)[]
            {
                ("Anchor_Wand",       new Vector3( 0f, 0f,  2f),   new Color(0.3f, 0.6f, 1f), LessonStep.PickUpWand),
                ("Anchor_Levitation", new Vector3( 3f, 0f,  4f),   new Color(1f, 0.9f, 0.3f), LessonStep.Levitation),
                ("Anchor_Potion",     new Vector3( 0f, 0f,  6f),   new Color(0.4f, 1f, 0.4f), LessonStep.PotionBrewing),
                ("Anchor_Spells",     new Vector3(-3f, 0f,  4f),   new Color(0.9f, 0.4f, 1f), LessonStep.SpellCasting),
            };
            int teleportLayer = InteractionLayerMask.GetMask("Teleport");
            var highlights = new GameObject[stations.Length];
            for (int i = 0; i < stations.Length; i++)
            {
                var s = stations[i];
                var anchor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                anchor.name = s.name;
                anchor.transform.position = s.pos + Vector3.up * 0.01f;
                anchor.transform.localScale = new Vector3(1f, 0.01f, 1f);
                SetColor(anchor, s.color * 0.5f);
                Object.DestroyImmediate(anchor.GetComponent<Collider>());
                anchor.AddComponent<BoxCollider>(); // flat box is a reliable teleport target
                var tp = anchor.AddComponent<TeleportationAnchor>();
                if (teleportLayer != 0) tp.interactionLayers = teleportLayer;
                // face the centre of the stations so the user lands looking at the table
                Vector3 toCentre = new Vector3(0f, 0f, 4f) - s.pos;
                if (toCentre.sqrMagnitude > 0.01f) anchor.transform.rotation = Quaternion.LookRotation(toCentre.normalized);

                var glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                glow.name = "Highlight";
                Object.DestroyImmediate(glow.GetComponent<Collider>());
                glow.transform.SetParent(anchor.transform, false);
                glow.transform.localScale = new Vector3(1.2f, 0.5f, 1.2f);
                SetColor(glow, s.color, emissive: true);
                glow.SetActive(false);
                highlights[i] = glow;
            }

            // Wand stand + wand in front of the start anchor
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "WandTable";
            table.transform.position = new Vector3(0f, 0.45f, 2.7f);
            table.transform.localScale = new Vector3(0.8f, 0.9f, 0.5f);

            var stand = new GameObject("WandStandPoint");
            stand.transform.position = new Vector3(0f, 0.95f, 2.6f);
            stand.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

            var wand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wand.name = "Wand";
            wand.transform.SetPositionAndRotation(stand.transform.position, stand.transform.rotation);
            wand.transform.localScale = new Vector3(0.025f, 0.15f, 0.025f);
            SetColor(wand, new Color(0.35f, 0.2f, 0.1f));
            var body = wand.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = wand.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            var tip = new GameObject("Tip");
            tip.transform.SetParent(wand.transform, false);
            tip.transform.localPosition = new Vector3(0f, 1f, 0f);
            var wandComp = wand.AddComponent<Wand>();
            var wandSo = new SerializedObject(wandComp);
            wandSo.FindProperty("tip").objectReferenceValue = tip.transform;
            wandSo.FindProperty("glowRenderer").objectReferenceValue = wand.GetComponent<Renderer>();
            wandSo.ApplyModifiedPropertiesWithoutUndo();
            var ret = wand.AddComponent<ReturnToStand>();
            var retSo = new SerializedObject(ret);
            retSo.FindProperty("standPoint").objectReferenceValue = stand.transform;
            retSo.ApplyModifiedPropertiesWithoutUndo();

            // Instruction book (a flat panel with text)
            var book = GameObject.CreatePrimitive(PrimitiveType.Cube);
            book.name = "InstructionBook";
            Object.DestroyImmediate(book.GetComponent<Collider>());
            book.transform.position = new Vector3(0.9f, 1.5f, 3f);
            book.transform.localScale = new Vector3(0.6f, 0.4f, 0.02f);
            SetColor(book, new Color(0.45f, 0.25f, 0.15f));
            var textGo = new GameObject("PageText");
            textGo.transform.SetParent(book.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            textGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            textGo.transform.localScale = new Vector3(1f / 0.6f, 1f / 0.4f, 1f) * 0.1f;
            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = new Vector2(5.4f, 3.4f);
            tmp.fontSize = 2.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = "Instructions";
            var bookComp = book.AddComponent<InstructionBook>();
            var bookSo = new SerializedObject(bookComp);
            bookSo.FindProperty("pageText").objectReferenceValue = tmp;
            bookSo.ApplyModifiedPropertiesWithoutUndo();

            // Lesson manager + logger
            var lm = new GameObject("LessonManager");
            var logger = lm.AddComponent<PerformanceLogger>();
            var manager = lm.AddComponent<LessonManager>();
            var lmSo = new SerializedObject(manager);
            lmSo.FindProperty("instructionBook").objectReferenceValue = bookComp;
            lmSo.FindProperty("logger").objectReferenceValue = logger;
            var stepsProp = lmSo.FindProperty("steps");
            for (int i = 0; i < stepsProp.arraySize && i < highlights.Length; i++)
                stepsProp.GetArrayElementAtIndex(i).FindPropertyRelative("stationHighlight").objectReferenceValue = highlights[i];
            lmSo.ApplyModifiedPropertiesWithoutUndo();

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Interaction test scene created: {ScenePath}");
        }

        static GameObject FindPrefab(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets($"\"{name}\" t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        static void SetColor(GameObject go, Color color, bool emissive = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (emissive) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * 2f); }
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
#endif
