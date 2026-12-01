using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.MissionFailedUI;
using LtAhmed.MissionFailedUI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Shared resource loading replaces the presentation in every existing mission
// without rewriting mission-specific scene callbacks or inherited player references.
[InitializeOnLoad]
public static class MissionFailedSetup
{
    public const string PrefabPath = "Assets/LtAhmedMissionFailedUI/Resources/LtAhmedMissionFailed.prefab";
    const string Request = "Library/MissionFailedUI-Install.request";
    const string Report = "Logs/mission-failed-install.txt";

    static MissionFailedSetup() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Install(); }
        catch (Exception error) { Directory.CreateDirectory("Logs"); File.WriteAllText(Report, "FAIL\n" + error); Debug.LogException(error); }
    }

    [MenuItem("Tools/Lt. Ahmed/Install Mission Failed UI")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play mode.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LtAhmedMissionFailedUI/Prefabs/MissionFailedCanvas.prefab");
            if (source == null) source = MissionFailedPrefabBuilder.BuildPrefab();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                var view = instance.GetComponent<MissionFailedController>();
                view.useSceneManagerFallback = false;
                view.thumbnail.sprite = null; view.thumbnail.enabled = false;
                view.missionName.text = "CURRENT OPERATION";
                view.reason.text = "";
                foreach (var line in view.reportLines) line.transform.parent.gameObject.SetActive(false);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally { Object.DestroyImmediate(instance); }
        }

        // Keep IDs and old callbacks intact while retiring the shared legacy visuals.
        const string legacyPath = "Assets/Prefabs/GamOverCanvas.prefab";
        var legacy = PrefabUtility.LoadPrefabContents(legacyPath);
        try
        {
            foreach (var canvas in legacy.GetComponentsInChildren<Canvas>(true)) canvas.enabled = false;
            foreach (var raycaster in legacy.GetComponentsInChildren<GraphicRaycaster>(true)) raycaster.enabled = false;
            PrefabUtility.SaveAsPrefabAsset(legacy, legacyPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(legacy); }
        AssetDatabase.SaveAssets();

        var log = new StringBuilder("Mission Failed shared UI rollout\nPrefab: " + PrefabPath + "\n");
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/ZDomain/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string text = File.ReadAllText(path);
            if (!text.Contains("guid: 0d4942bda62b44ee686ea7dda28ff49d")) continue;
            if (!text.Contains("guid: 88fc375b5c8fd423280222cfb74c0ff1"))
                throw new InvalidOperationException("Audit the nonstandard mission UI in " + path);
            log.AppendLine(path); count++;
        }
        log.AppendLine("PASS: " + count + " gameplay scenes use the existing GameManager and shared failure resource. Menu scenes unchanged.");
        Directory.CreateDirectory("Logs"); File.WriteAllText(Report, log.ToString());
        Debug.Log(log.ToString());
    }
}
