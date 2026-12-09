using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Progression;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Read-only native scene survey, including inactive objects and prefab-resolved references.
[InitializeOnLoad]
public static class MissionDesignAudit
{
    const string Request = "Library/MissionDesign-Audit.request";
    static Queue<MissionDefinition> pending;
    static readonly List<object> rows = new List<object>();
    static readonly StringBuilder report = new StringBuilder();
    static MissionDesignAudit() { EditorApplication.update += Tick; }
    [MenuItem("Tools/Lt. Ahmed/Mission Design/Audit scenes without saving")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Audit outside Play mode.");
        var catalog = Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource);
        catalog.Validate();
        pending = new Queue<MissionDefinition>(catalog.Ordered);
        rows.Clear(); report.Clear();
        report.AppendLine("# Mission design baseline audit\n");
        report.AppendLine("Native Unity " + Application.unityVersion + " | UTC " + DateTime.UtcNow.ToString("O") + "\n");
        report.AppendLine("Scenes inspected through OpenPreviewScene; no scene save or Play mode. Current release has 11 enabled missions. Keyboard is read-only, disabled benchmark. Historical reports are evidence only for their recorded revisions.\n");
        report.AppendLine("No separate master narrative handoff was located in repository documentation. Scene-authored briefing/dialogue below is the available narrative authority. Duration, tactile route choice, collision traversal, thermal/performance and full playthroughs are NOT RUN. Native captures show authored geometry, not gameplay completion.\n");
        Directory.CreateDirectory("Docs/MissionDesignCaptures"); Write();
    }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists(Request)) { File.Delete(Request); Begin(); }
        if (pending == null) return;
        try {
            if (pending.Count > 0) Inspect(pending.Dequeue());
            Write();
            if (pending.Count == 0) { pending = null; File.WriteAllText("Logs/mission-design-audit.done", DateTime.UtcNow.ToString("O")); }
        } catch (Exception e) { report.AppendLine("\n**AUDIT FAILED:** " + e); pending = null; Write(); Debug.LogException(e); }
    }
    public static void RunBatch()
    {
        try { Begin(); while (pending.Count > 0) Inspect(pending.Dequeue()); Write(); EditorApplication.Exit(0); }
        catch (Exception e) { report.AppendLine("FAIL: " + e); Write(); EditorApplication.Exit(1); }
    }
    static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    static string Location(Component c) => PathOf(c.transform) + " @ " + c.transform.position.ToString("F2") + " active=" + c.gameObject.activeInHierarchy;
    static void Write()
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Docs/MissionDesign_Audit.md", report.ToString());
        File.WriteAllText("Logs/mission-design-audit.json", JsonConvert.SerializeObject(rows, Formatting.Indented));
    }
    static void Inspect(MissionDefinition definition)
    {
        var scene = EditorSceneManager.OpenPreviewScene(definition.scenePath);
        try {
            var roots = scene.GetRootGameObjects();
            var components = roots.SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
            var behaviours = components.OfType<MonoBehaviour>().ToArray();
            var objectives = behaviours.OfType<MissionObjective>().ToArray();
            var guards = behaviours.OfType<NPCController>().ToArray();
            var players = behaviours.OfType<PlayerScript>().ToArray();
            var events = new List<string>();
            foreach (var component in behaviours) {
                var serialized = new SerializedObject(component); var p = serialized.GetIterator();
                while (p.Next(true)) {
                    if (!p.isArray || !p.propertyPath.EndsWith("m_PersistentCalls.m_Calls", StringComparison.Ordinal)) continue;
                    for (int i = 0; i < p.arraySize; i++) {
                        var call = p.GetArrayElementAtIndex(i);
                        var target = call.FindPropertyRelative("m_Target").objectReferenceValue;
                        string targetName = target is Component targetComponent ? PathOf(targetComponent.transform) : target != null ? target.name : "MISSING";
                        events.Add(Location(component) + " | " + component.GetType().Name + "." + p.propertyPath + " -> " + targetName + "." + call.FindPropertyRelative("m_MethodName").stringValue + " state=" + call.FindPropertyRelative("m_CallState").enumValueIndex);
                    }
                }
            }
            var actorBounds = new Bounds(players.FirstOrDefault() != null ? players[0].transform.position : Vector3.zero, Vector3.one * 10);
            foreach (var guard in guards) actorBounds.Encapsulate(guard.transform.position);
            string image = "Docs/MissionDesignCaptures/" + definition.missionId + "-before.png";
            Capture(scene, components, actorBounds, image);
            var objectiveRows = objectives.Select(o => new { path = Location(o), text = o.Objectives, o.timer, presenter = o.presentation != null, start = o.onStart?.GetPersistentEventCount() ?? 0, complete = o.onComplete?.GetPersistentEventCount() ?? 0 }).ToArray();
            var guardRows = guards.Select(g => new { path = Location(g), agent = g.GetComponent<NavMeshAgent>() != null,
                route = g.waypoints.Select(w => w == null ? "MISSING" : Location(w)).ToArray() }).ToArray();
            var dialogues = behaviours.OfType<DialogueTrigger>().Select(d => Location(d) + " | " + JsonConvert.SerializeObject(d.dialogue)).ToArray();
            var missing = components.Count(c => c == null);
            rows.Add(new { definition.missionId, definition.scenePath, guid = AssetDatabase.AssetPathToGUID(definition.scenePath), definition.availableInRelease,
                enabledBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == definition.scenePath), objectives = objectiveRows, guards = guardRows,
                players = players.Select(Location).ToArray(), events, dialogues, hiding = behaviours.OfType<BodyHidingSpot>().Select(Location).ToArray(), missing, image });
            report.AppendLine("## " + definition.missionId + " — " + definition.SceneName + "\n");
            report.AppendLine("Scene: `" + definition.scenePath + "` · GUID `" + AssetDatabase.AssetPathToGUID(definition.scenePath) + "` · release=" + definition.availableInRelease + " · missing components=" + missing + "\n");
            report.AppendLine("[Native before capture](MissionDesignCaptures/" + definition.missionId + "-before.png)\n");
            report.AppendLine("Player entry: " + string.Join("; ", players.Select(Location)) + ".\n");
            report.AppendLine("Authored objectives (required/optional status inferred only from bindings; legacy text has no optional metadata):\n");
            foreach (var o in objectiveRows) report.AppendLine("- `" + o.path + "`: " + o.text?.Replace("\n", " ") + " | timer=" + o.timer + " presenter=" + o.presenter);
            report.AppendLine("\nGuards and authored routes:\n");
            foreach (var g in guardRows) report.AppendLine("- " + g.path + " → " + string.Join("; ", g.route));
            report.AppendLine("\nHiding spots: " + string.Join("; ", behaviours.OfType<BodyHidingSpot>().Select(Location)) + ".\n");
            report.AppendLine("Extraction / reach triggers: " + string.Join("; ", behaviours.OfType<ArrowTrigger>().Select(Location)) + ".\n");
            report.AppendLine("Dialogue: " + (dialogues.Length == 0 ? "none authored" : string.Join("; ", dialogues)) + ".\n");
            report.AppendLine("HUD: joystick=" + behaviours.OfType<PlayerJoystick>().Count() + ", objective presenter=" + behaviours.OfType<ObjectivePresentation>().Count() + ", orbit=" + behaviours.OfType<PlayerCameraOrbit>().Count() + ", score=" + string.Join(",", behaviours.OfType<ScoreSystem>().Select(s => Location(s) + " target=" + s.totalKills)) + ".\n");
            report.AppendLine("NavMesh agents=" + components.OfType<NavMeshAgent>().Count() + ", colliders=" + components.OfType<Collider>().Count() + ". Baked route reachability, collider fit, two viable approaches and duration need dedicated path/play checks; not inferred from counts.\n");
            report.AppendLine("Serialized UnityEvents, including inactive objects:\n");
            foreach (string call in events) report.AppendLine("- " + call);
            report.AppendLine();
        } finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
    public static void CapturePilotsBatch()
    {
        CapturePilots();
        EditorApplication.Exit(0);
    }
    public static void CapturePilots()
    {
        Directory.CreateDirectory("Docs/MissionDesignCaptures");
        foreach (string id in new[] { "LTA_001", "LTA_007" }) {
            var definition = Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource).Find(id);
            var scene = EditorSceneManager.OpenPreviewScene(definition.scenePath);
            try {
                var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
                var player = components.OfType<PlayerScript>().Single();
                var bounds = new Bounds(player.transform.position, Vector3.one * 10);
                foreach (var guard in components.OfType<NPCController>()) bounds.Encapsulate(guard.transform.position);
                Capture(scene, components, bounds, "Docs/MissionDesignCaptures/" + id + "-after.png");
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
    static void Capture(Scene scene, Component[] components, Bounds bounds, string path)
    {
        var go = new GameObject("Mission design audit camera", typeof(Camera));
        SceneManager.MoveGameObjectToScene(go, scene);
        var camera = go.GetComponent<Camera>(); camera.enabled = false; camera.scene = scene;
        camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
        foreach (var canvas in components.OfType<Canvas>()) canvas.enabled = false;
        camera.transform.position = bounds.center + new Vector3(.55f, 1, -.8f) * Mathf.Max(30, bounds.size.magnitude);
        camera.transform.LookAt(bounds.center); camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(18, Mathf.Max(bounds.size.x, bounds.size.z) * .65f);
        camera.farClipPlane = 4000; camera.cullingMask = ~((1 << 5) | (1 << 9));
        var light = go.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.1f;
        var target = new RenderTexture(1200, 800, 24);
        var previous = RenderTexture.active; Texture2D image = null;
        try { camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image = new Texture2D(1200, 800, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0,0,1200,800),0,0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG()); }
        finally { RenderTexture.active = previous; camera.targetTexture = null; if (image != null) Object.DestroyImmediate(image); Object.DestroyImmediate(target); Object.DestroyImmediate(go); }
    }
}
