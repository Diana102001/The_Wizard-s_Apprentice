// First-time setup that runs by itself when the project is opened:
// converts the Alchemy Lab materials to URP, cleans the prefabs, then builds and opens the lesson scene.
// Run it again any time with Tools > Wizard's Apprentice > Setup Everything.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace WizardsApprentice.EditorTools
{
    [InitializeOnLoad]
    public static class WizardAutoSetup
    {
        const string LabRoot = "Assets/AlchemyLab";
        const string Marker = "Assets/AlchemyLab/.setup_done"; // dot-files are ignored by Unity
        const string AskedKey = "WizardsApprentice.AskedThisSession";

        static WizardAutoSetup()
        {
            EditorApplication.delayCall += AskOnce;
        }

        static void AskOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (SessionState.GetBool(AskedKey, false)) return;
            SessionState.SetBool(AskedKey, true);

            bool labPresent = AssetDatabase.IsValidFolder(LabRoot);
            bool done = File.Exists(Marker) || File.Exists(LessonSceneBuilder.ScenePath);
            if (done) return;

            string msg = labPresent
                ? "First-time setup:\n• convert the Alchemy Lab materials for the Quest (URP)\n• build the lesson scene\n\nIt takes 1–2 minutes."
                : "Build the lesson scene now?";
            if (EditorUtility.DisplayDialog("The Wizard's Apprentice", msg, "Set up now", "Later"))
                SetupEverything();
        }

        [MenuItem("Tools/Wizard's Apprentice/Setup Everything (convert + build scene)", priority = -10)]
        public static void SetupEverything()
        {
            if (AssetDatabase.IsValidFolder(LabRoot))
            {
                if (!AlchemyLabImporter.ConvertMaterials(LabRoot)) return;
                AlchemyLabImporter.CleanPrefabs(LabRoot);
                File.WriteAllText(Marker, "done");
            }
            LessonSceneBuilder.Build();
            if (File.Exists(LessonSceneBuilder.ScenePath))
                EditorSceneManager.OpenScene(LessonSceneBuilder.ScenePath);
        }
    }
}
