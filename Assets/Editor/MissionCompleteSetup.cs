using System;
using System.IO;
using LtAhmed.MissionCompleteUI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MissionCompleteSetup
{
    public const string PrefabPath = "Assets/LtAhmedMissionCompleteUI/Resources/LtAhmedMissionComplete.prefab";
    const string Request = "Library/MissionCompleteUI-Install.request";
    static MissionCompleteSetup() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Install(); }
        catch (Exception error) { File.WriteAllText("Logs/mission-complete-install.txt", "FAIL: " + error); Debug.LogException(error); }
    }
    [MenuItem("Tools/Lt. Ahmed/Install Mission Complete UI")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play mode.");
        MissionCompletePrefabBuilder.BuildPrefab();
        const string legacyPath = "Assets/Prefabs/MissionCompleteCanvas.prefab";
        var legacy = PrefabUtility.LoadPrefabContents(legacyPath);
        try
        {
            foreach (var canvas in legacy.GetComponentsInChildren<Canvas>(true)) canvas.enabled = false;
            foreach (var raycaster in legacy.GetComponentsInChildren<GraphicRaycaster>(true)) raycaster.enabled = false;
            PrefabUtility.SaveAsPrefabAsset(legacy, legacyPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(legacy); }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/mission-complete-install.txt", "PASS: Imported Mission Complete UI replaces the shared legacy presentation.\n" + PrefabPath);
    }
}
