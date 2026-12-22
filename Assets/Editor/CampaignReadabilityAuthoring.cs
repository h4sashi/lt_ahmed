using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit requests only; limited to the three implemented campaign missions.
[InitializeOnLoad]
public static partial class CampaignReadabilityAuthoring
{
    public const string Evidence = "Docs/CampaignRedesign/Evidence/area-readability";
    public const string Folder = "Assets/CampaignRedesign/AreaReadability";
    static readonly string[] Scenes = { "Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity", "Assets/Scenes/GENESIS OF BREATH.unity", "Assets/Scenes/WINDPIPE SURREAL.unity" };
    const string Request = "Library/CampaignReadability.request";
    static CampaignReadabilityAuthoring() => EditorApplication.update += Poll;
    static void Poll()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var compiled = File.GetLastWriteTimeUtc(typeof(CampaignReadabilityAuthoring).Assembly.Location);
        if (Directory.GetFiles("Assets/Editor", "CampaignReadability*.cs").Concat(Directory.GetFiles("Assets/Editor", "WindpipeReconstruction*.cs")).Any(p => File.GetLastWriteTimeUtc(p) > compiled) ||
            File.GetLastWriteTimeUtc("Assets/Scripts/Missions/MissionAreaCue.cs") > File.GetLastWriteTimeUtc(typeof(MissionAreaCue).Assembly.Location)) { AssetDatabase.Refresh(); return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.isPlaying = false; return; }
        string command = File.ReadAllText(Request).Trim(); File.Delete(Request);
        Directory.CreateDirectory(Evidence);
        try
        {
            var current = SceneManager.GetActiveScene();
            if (current.IsValid() && current.isDirty)
            {
                Directory.CreateDirectory("Library/CampaignReadabilityRecovery");
                EditorSceneManager.SaveScene(current, "Library/CampaignReadabilityRecovery/unsaved-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".unity", true);
            }
            if (command == "audit") Audit();
            else Dispatch(command);
            File.WriteAllText(Evidence + "/" + command + ".done", DateTime.UtcNow.ToString("O"));
        }
        catch (Exception error) { File.WriteAllText(Evidence + "/" + command + ".error", error.ToString()); Debug.LogException(error); }
    }
    static partial void Dispatch(string command);
    static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    static void Audit()
    {
        var text = new StringBuilder("Base: f17ae35e | Native baseline " + DateTime.UtcNow.ToString("O") + "\n");
        foreach (string path in Scenes)
        {
            EditorSceneManager.OpenScene(path);
            var flow = All<MissionFlowController>().Single();
            text.AppendLine("SCENE " + path + " GUID " + AssetDatabase.AssetPathToGUID(path));
            text.AppendLine("GRAPH " + EditorJsonUtility.ToJson(flow));
            foreach (var stage in flow.stages)
                text.AppendLine(stage.objectiveId + " " + stage.condition + " required=" + stage.required + " radius=" + stage.radius + " destination=" + (stage.destination == null ? "none" : PathOf(stage.destination) + " " + stage.destination.position) + " alternatives=" + string.Join(",", stage.alternativeDestinations.Select(t => t.position.ToString())));
            text.AppendLine("EXIT " + flow.extraction.transform.position);
            if (!path.Contains("WINDPIPE")) continue;
            foreach (var c in All<Collider>().Where(c => c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger && c.transform.GetComponentInParent<NPCController>() == null && c.transform.GetComponentInParent<PlayerScript>() == null))
                text.AppendLine("SOLID " + PathOf(c.transform) + " " + c.bounds);
            foreach (var guard in All<NPCController>().Where(g => g.isActiveAndEnabled))
                text.AppendLine("PATROL " + guard.name + " " + string.Join("; ", guard.waypoints.Select(w => w.transform.position.ToString())));
        }
        File.WriteAllText(Evidence + "/baseline.txt", text.ToString());
    }
}
