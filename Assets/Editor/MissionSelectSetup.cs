using System;
using System.IO;
using LtAhmed.MissionSelectUI.Editor;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MissionSelectSetup
{
    const string Request = "Library/MissionSelectUI-Install.request";
    static MissionSelectSetup() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Install(); }
        catch (Exception error) { Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/mission-select-install.txt", "FAIL: " + error); Debug.LogException(error); }
    }
    [MenuItem("Tools/Lt. Ahmed/Install Mission Select UI")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play mode.");
        var prefab = MissionSelectPrefabBuilder.BuildPrefab();
        if (prefab == null || prefab.GetComponent<MissionSelectScreen>() == null) throw new InvalidOperationException("Mission Select prefab did not build.");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/mission-select-install.txt", "PASS: Game_Menu can load the imported campaign carousel from Resources/" + MissionSelectScreen.Resource);
    }
}
