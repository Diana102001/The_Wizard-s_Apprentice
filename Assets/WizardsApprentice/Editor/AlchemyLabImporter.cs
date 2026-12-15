// Unity 6 (URP) editor tools to reuse the props of Unity's VR Alchemy Lab (2019, HDRP) in our Quest project.
//
// Menu: Tools > Wizard's Apprentice > Alchemy Lab > ...
//   1. Convert HDRP materials to URP      – rebuilds every broken (pink) material as URP/Lit or URP/Unlit
//   2. Remove missing scripts from prefabs – strips the 2019 scripts we did not copy (audio, VFX, liquid logic)
//   3. Make selected objects grabbable     – adds Rigidbody + collider + XR Grab Interactable (XRI 3)
//
// Works on the folder(s) selected in the Project window, or on Assets/AlchemyLab if nothing is selected.
// A report is written to <folder>/ConversionReport.txt.
//
// How materials are rebuilt (HDRP Lit and the lab's custom Shader Graphs):
//   texture names ending in _BC  -> Base Map           (base colour)
//                           _N   -> Normal Map
//                           _MSK -> Metallic + Occlusion (HDRP mask map: R metal, G AO, A smoothness – same
//                                   channels URP reads, so the texture is reused as is)
//                           _Emissive / _E -> Emission Map
//   HDRP properties (_BaseColor, _Metallic, _Smoothness, _SurfaceType, _AlphaCutoff, _DoubleSidedEnable,
//   _EmissiveColor...) are copied when present. Glass/liquid materials become transparent.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WizardsApprentice.EditorTools
{
    public static class AlchemyLabImporter
    {
        const string DefaultRoot = "Assets/AlchemyLab";
        const string Menu = "Tools/Wizard's Apprentice/Alchemy Lab/";

        // ------------------------------------------------------------------ materials
        [MenuItem(Menu + "1. Convert HDRP materials to URP")]
        static void ConvertMaterialsMenu()
        {
            var roots = GetRoots();
            if (roots.Length == 0) { Warn(); return; }
            ConvertMaterials(roots);
        }

        /// Converts every broken material under the given folders. Returns false if URP is missing.
        public static bool ConvertMaterials(params string[] roots)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null || unlit == null)
            {
                EditorUtility.DisplayDialog("URP not found",
                    "This project does not use the Universal Render Pipeline (URP). Use a URP project (the Quest needs URP).", "OK");
                return false;
            }

            var report = new StringBuilder("Alchemy Lab material conversion\n\n");
            int converted = 0, skipped = 0, approx = 0;
            string[] guids = AssetDatabase.FindAssets("t:Material", roots);
            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    EditorUtility.DisplayProgressBar("Converting materials", path, (float)i / guids.Length);
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null) continue;
                    if (!NeedsConversion(mat)) { skipped++; continue; }

                    bool exact;
                    string note = Convert(mat, lit, unlit, out exact);
                    EditorUtility.SetDirty(mat);
                    converted++;
                    if (!exact) approx++;
                    report.AppendLine($"{(exact ? "OK    " : "APPROX")}  {path}  {note}");
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.SaveAssets();

            report.Insert(0, $"Converted: {converted}  (approximate: {approx})   Already OK / skipped: {skipped}\n" +
                             "APPROX = came from a custom Shader Graph; rebuilt from its textures only (special effects such as\n" +
                             "liquid wobble, colour masks or animated glow are lost). Tweak colours by hand if needed.\n\n");
            WriteReport(roots[0], report.ToString());
            Debug.Log($"[AlchemyLab] Converted {converted} materials ({approx} approximate). Report: {roots[0]}/ConversionReport.txt");
            return true;
        }

        static bool NeedsConversion(Material m)
        {
            var s = m.shader;
            if (s == null) return true;
            string n = s.name;
            if (n.StartsWith("Universal Render Pipeline/")) return false;
            if (n == "Hidden/InternalErrorShader" || n.StartsWith("HDRP/") || n.StartsWith("Shader Graphs/")) return true;
            return !s.isSupported;
        }

        struct TexSlot { public Texture tex; public Vector2 scale, offset; }

        static string Convert(Material mat, Shader lit, Shader unlit, out bool exact)
        {
            // --- read everything that was saved in the material, whatever its (missing) shader
            var so = new SerializedObject(mat);
            var texs = new Dictionary<string, TexSlot>();
            var floats = new Dictionary<string, float>();
            var colors = new Dictionary<string, Color>();

            var te = so.FindProperty("m_SavedProperties.m_TexEnvs");
            for (int i = 0; te != null && i < te.arraySize; i++)
            {
                var e = te.GetArrayElementAtIndex(i);
                var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (t == null) continue;
                texs[e.FindPropertyRelative("first").stringValue] = new TexSlot
                {
                    tex = t,
                    scale = e.FindPropertyRelative("second.m_Scale").vector2Value,
                    offset = e.FindPropertyRelative("second.m_Offset").vector2Value,
                };
            }
            var fl = so.FindProperty("m_SavedProperties.m_Floats");
            for (int i = 0; fl != null && i < fl.arraySize; i++)
            {
                var e = fl.GetArrayElementAtIndex(i);
                floats[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second").floatValue;
            }
            var co = so.FindProperty("m_SavedProperties.m_Colors");
            for (int i = 0; co != null && i < co.arraySize; i++)
            {
                var e = co.GetArrayElementAtIndex(i);
                colors[e.FindPropertyRelative("first").stringValue] = e.FindPropertyRelative("second").colorValue;
            }

            // --- sort textures into roles (by HDRP property name first, then by texture file name)
            TexSlot? baseT = null, normalT = null, maskT = null, emisT = null;
            foreach (var kv in texs)
            {
                switch (Classify(kv.Key, kv.Value.tex))
                {
                    case "base": if (baseT == null || IsHdrpName(kv.Key)) baseT = kv.Value; break;
                    case "normal": if (normalT == null || IsHdrpName(kv.Key)) normalT = kv.Value; break;
                    case "mask": if (maskT == null || IsHdrpName(kv.Key)) maskT = kv.Value; break;
                    case "emission": if (emisT == null || IsHdrpName(kv.Key)) emisT = kv.Value; break;
                }
            }

            bool isHdrpUnlit = texs.ContainsKey("_UnlitColorMap") || colors.ContainsKey("_UnlitColor");
            bool isShaderGraph = false;
            foreach (var k in texs.Keys) if (k.StartsWith("_SampleTexture2D_") || k.StartsWith("_Texture2DAsset_") || k.StartsWith("Texture2D_")) isShaderGraph = true;
            foreach (var k in colors.Keys) if (k.StartsWith("Color_")) isShaderGraph = true;
            exact = !isShaderGraph;

            // custom Shader Graph textures with unusual names: use the first "plain" texture as colour
            if (baseT == null)
            {
                foreach (var kv in texs)
                {
                    if (!(kv.Value.tex is Texture2D)) continue;
                    string tn = kv.Value.tex.name.ToLowerInvariant();
                    if (Classify(kv.Key, kv.Value.tex) != null) continue;
                    if (tn.Contains("mask") || tn.Contains("noise") || tn.Contains("flow") || tn.EndsWith("_h") || tn.EndsWith("_bn")) continue;
                    baseT = kv.Value; break;
                }
            }

            string lname = mat.name.ToLowerInvariant();
            bool nameGlass = lname.Contains("glass") || lname.Contains("liquid") || lname.Contains("fluid") || lname.Contains("tube") || lname.Contains("godray");
            bool nameGlow = lname.Contains("emissive") || lname.Contains("glow") || lname.Contains("flame") || lname.Contains("sun");

            Color baseColor = isHdrpUnlit ? Get(colors, "_UnlitColor", Color.white) : Get(colors, "_BaseColor", Color.white);
            // Shader Graph materials usually keep their real colour in a "Color_XXXX" property
            if (baseT == null)
                foreach (var kv in colors)
                    if (kv.Key.StartsWith("Color_") && kv.Value.maxColorComponent <= 1.5f) { baseColor = kv.Value; break; }
            float surfaceType = Get(floats, "_SurfaceType", nameGlass ? 1f : 0f);
            bool transparent = surfaceType > 0.5f;
            bool alphaClip = Get(floats, "_AlphaCutoffEnable", 0f) > 0.5f;
            float cutoff = Get(floats, "_AlphaCutoff", 0.5f);
            bool doubleSided = Get(floats, "_DoubleSidedEnable", 0f) > 0.5f;

            // emission: HDRP stores a physical intensity; bring it back to a sensible range
            Color emission = Color.black;
            if (colors.TryGetValue("_EmissiveColorLDR", out var ldr) && ldr.maxColorComponent > 0.001f)
                emission = ldr * 2f;
            else if (colors.TryGetValue("_EmissiveColor", out var ec) && ec.maxColorComponent > 0.001f)
                emission = ec.maxColorComponent > 4f ? ec / ec.maxColorComponent * 3f : ec;
            if (emission.maxColorComponent < 0.001f && (emisT != null || nameGlow))
            {
                foreach (var kv in colors)
                {
                    string k = kv.Key.ToLowerInvariant();
                    if (k.Contains("emiss") && kv.Key != "_EmissionColor" && kv.Value.maxColorComponent > 0.001f) { emission = kv.Value; break; }
                }
                if (emission.maxColorComponent < 0.001f) emission = emisT != null ? Color.white : (baseColor * 2f);
            }

            bool useUnlit = isHdrpUnlit || lname.Contains("flame") || lname.Contains("godray") || (nameGlow && transparent && baseT == null);
            if (useUnlit && transparent && baseColor.a < 0.05f) baseColor.a = 0.35f; // glow spheres stored alpha 0

            // --- rebuild on URP
            mat.shader = useUnlit ? unlit : lit;
            mat.shaderKeywords = new string[0];

            if (baseT != null) SetTex(mat, "_BaseMap", baseT.Value);
            if (transparent && nameGlass && baseColor.a > 0.95f) baseColor.a = 0.3f;
            mat.SetColor("_BaseColor", baseColor);

            if (!useUnlit)
            {
                if (normalT != null)
                {
                    SetTex(mat, "_BumpMap", normalT.Value);
                    mat.SetFloat("_BumpScale", Get(floats, "_NormalScale", 1f));
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (maskT != null)
                {
                    SetTex(mat, "_MetallicGlossMap", maskT.Value);
                    SetTex(mat, "_OcclusionMap", maskT.Value);
                    mat.SetFloat("_Smoothness", Get(floats, "_SmoothnessRemapMax", 1f));
                    mat.SetFloat("_OcclusionStrength", 1f);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.EnableKeyword("_OCCLUSIONMAP");
                }
                else
                {
                    mat.SetFloat("_Metallic", Get(floats, "_Metallic", 0f));
                    mat.SetFloat("_Smoothness", Get(floats, "_Smoothness", transparent ? 0.9f : 0.4f));
                }
                if (emission.maxColorComponent > 0.001f)
                {
                    if (emisT != null) SetTex(mat, "_EmissionMap", emisT.Value);
                    mat.SetColor("_EmissionColor", emission);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }
            else if (emission.maxColorComponent > 0.001f && baseT == null)
            {
                var c = emission; c.a = baseColor.a; // unlit glow: show the glow colour, keep the transparency
                mat.SetColor("_BaseColor", c);
            }

            if (transparent) MakeTransparent(mat);
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetOverrideTag("RenderType", alphaClip ? "TransparentCutout" : "Opaque");
                mat.renderQueue = alphaClip ? (int)RenderQueue.AlphaTest : -1;
            }
            if (alphaClip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", cutoff);
                mat.EnableKeyword("_ALPHATEST_ON");
            }
            mat.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);

            var parts = new List<string>();
            parts.Add(useUnlit ? "unlit" : "lit");
            if (baseT != null) parts.Add("base=" + baseT.Value.tex.name);
            if (normalT != null) parts.Add("normal");
            if (maskT != null) parts.Add("mask");
            if (emission.maxColorComponent > 0.001f) parts.Add("emissive");
            if (transparent) parts.Add("transparent");
            if (baseT == null) parts.Add("(no colour texture found – plain colour)");
            return string.Join(", ", parts);
        }

        static bool IsHdrpName(string prop) =>
            prop == "_BaseColorMap" || prop == "_NormalMap" || prop == "_MaskMap" || prop == "_EmissiveColorMap" || prop == "_UnlitColorMap";

        static string Classify(string prop, Texture t)
        {
            string p = prop.ToLowerInvariant();
            if (p == "_basecolormap" || p == "_unlitcolormap" || p == "_maintex" || p == "_basemap") return "base";
            if (p == "_normalmap" || p == "_bumpmap") return "normal";
            if (p == "_maskmap") return "mask";
            if (p == "_emissivecolormap" || p == "_emissionmap") return "emission";
            if (p.Contains("detail") || p.Contains("thickness") || p.Contains("specular") || p.Contains("coat") ||
                p.Contains("height") || p.Contains("bentnormal") || p.Contains("subsurface") || p.Contains("anisotropy") ||
                p.Contains("iridescence") || p.Contains("transmittance")) return null;

            if (t is not Texture2D) return null; // render textures, cubemaps...
            string n = t.name.ToLowerInvariant();
            if (n.EndsWith("_bc") || n.EndsWith("_basecolor") || n.EndsWith("_albedo") || n.EndsWith("_diffuse") || n.EndsWith("_d") ||
                n.Contains("basecolor") || n.Contains("albedo")) return "base";
            if (n.EndsWith("_n") || n.EndsWith("_normal") || n.EndsWith("_nrm") || n.EndsWith("_nm")) return "normal";
            if (n.EndsWith("_msk") || n.EndsWith("_maskmap")) return "mask";
            if (n.EndsWith("_e") || n.EndsWith("_emissive") || n.EndsWith("_emission")) return "emission";
            return null;
        }

        static void SetTex(Material m, string prop, TexSlot s)
        {
            m.SetTexture(prop, s.tex);
            m.SetTextureScale(prop, s.scale == Vector2.zero ? Vector2.one : s.scale);
            m.SetTextureOffset(prop, s.offset);
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static float Get(Dictionary<string, float> d, string k, float def) => d.TryGetValue(k, out var v) ? v : def;
        static Color Get(Dictionary<string, Color> d, string k, Color def) => d.TryGetValue(k, out var v) ? v : def;

        // ------------------------------------------------------------------ prefabs
        [MenuItem(Menu + "2. Remove missing scripts from prefabs")]
        static void CleanPrefabsMenu()
        {
            var roots = GetRoots();
            if (roots.Length == 0) { Warn(); return; }
            CleanPrefabs(roots);
        }

        public static void CleanPrefabs(params string[] roots)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", roots);
            int removed = 0, prefabs = 0;

            // two passes: nested prefabs must be cleaned before the prefabs that contain them
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    EditorUtility.DisplayProgressBar("Cleaning prefabs", path, (float)i / guids.Length);
                    var root = PrefabUtility.LoadPrefabContents(path);
                    int n = 0;
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); removed += n; prefabs++; }
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            EditorUtility.ClearProgressBar();
            Debug.Log($"[AlchemyLab] Removed {removed} missing script(s) from {prefabs} prefab(s).");
        }

        // ------------------------------------------------------------------ grabbable
        [MenuItem(Menu + "3. Make selected objects grabbable (XRI 3)")]
        static void MakeGrabbable()
        {
            int n = 0;
            foreach (var go in Selection.gameObjects)
            {
                if (EditorUtility.IsPersistent(go)) continue; // scene objects only
                Undo.RegisterFullObjectHierarchyUndo(go, "Make grabbable");
                if (go.GetComponentInChildren<Collider>() == null)
                {
                    var mf = go.GetComponentInChildren<MeshFilter>();
                    if (mf != null)
                    {
                        var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                        mc.convex = true;
                    }
                    else Undo.AddComponent<BoxCollider>(go);
                }
                if (go.GetComponent<Rigidbody>() == null) Undo.AddComponent<Rigidbody>(go);
                if (go.GetComponent<XRGrabInteractable>() == null)
                {
                    var g = Undo.AddComponent<XRGrabInteractable>(go);
                    g.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                }
                n++;
            }
            Debug.Log($"[AlchemyLab] Made {n} object(s) grabbable.");
        }

        [MenuItem(Menu + "3. Make selected objects grabbable (XRI 3)", true)]
        static bool MakeGrabbableValidate() => Selection.gameObjects.Length > 0;

        // ------------------------------------------------------------------ helpers
        static string[] GetRoots()
        {
            var list = new List<string>();
            foreach (var g in Selection.assetGUIDs)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (AssetDatabase.IsValidFolder(p)) list.Add(p);
            }
            if (list.Count == 0 && AssetDatabase.IsValidFolder(DefaultRoot)) list.Add(DefaultRoot);
            return list.ToArray();
        }

        static void Warn() => EditorUtility.DisplayDialog("Alchemy Lab",
            "Select the folder with the copied Alchemy Lab assets in the Project window (or put them in Assets/AlchemyLab).", "OK");

        static void WriteReport(string folder, string text)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), folder, "ConversionReport.txt");
            File.WriteAllText(full, text);
            AssetDatabase.ImportAsset(folder + "/ConversionReport.txt");
        }
    }
}
