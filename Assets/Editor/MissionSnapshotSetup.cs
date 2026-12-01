using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.MissionFailedUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Captures authored levels in isolated preview scenes; never saves or replaces an open scene.
[InitializeOnLoad]
public static class MissionSnapshotSetup
{
    const string Request = "Library/MissionSnapshots.request";
    const string Report = "Logs/mission-snapshots.txt";
    public const string Folder = "Assets/LtAhmedMissionFailedUI/Resources/MissionSnapshots";
    const int Width = 1024, Height = 432;
    static Queue<string> pending;
    static readonly List<string> results = new List<string>();

    static MissionSnapshotSetup() { EditorApplication.update += Tick; }

    [MenuItem("Tools/Lt. Ahmed/Capture Mission Snapshots")]
    public static void CaptureAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Capture mission snapshots outside Play mode.");
        Begin(null);
    }

    public static string[] MissionScenes() => AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/ZDomain/Scenes" })
        .Select(AssetDatabase.GUIDToAssetPath)
        .Where(path => File.ReadAllText(path).Contains("guid: 0d4942bda62b44ee686ea7dda28ff49d"))
        .OrderBy(path => Path.GetFileNameWithoutExtension(path) == "PAPER TRAIL PROTOCOL 1" ? 0 : 1)
        .ThenBy(path => path, StringComparer.Ordinal).ToArray();

    static void Begin(string requested)
    {
        var scenes = MissionScenes();
        if (!string.IsNullOrWhiteSpace(requested) && requested != "all")
            scenes = scenes.Where(path => Path.GetFileNameWithoutExtension(path) == requested.Trim()).ToArray();
        if (scenes.Length == 0) throw new InvalidOperationException("No matching gameplay scenes.");
        Directory.CreateDirectory(Folder);
        results.Clear();
        pending = new Queue<string>(scenes);
        WriteReport("Capturing " + pending.Count + " mission snapshots");
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            if (File.Exists(Request) && pending == null)
            {
                string requested = File.ReadAllText(Request).Trim();
                File.Delete(Request);
                if (requested == "refresh")
                {
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    return;
                }
                Begin(requested);
            }
            if (pending == null) return;
            string path = pending.Dequeue();
            Capture(path);
            results.Add("PASS: " + path);
            WriteReport("Remaining: " + pending.Count);
            if (pending.Count != 0) return;
            pending = null;
            WriteReport("PASS: " + results.Count + " mission snapshots captured and imported as sprites.");
        }
        catch (Exception error)
        {
            pending = null;
            WriteReport("FAIL: " + error);
            Debug.LogException(error);
        }
    }

    static void WriteReport(string status)
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, status + "\n" + string.Join("\n", results) + "\n");
    }

    static void Capture(string path)
    {
        var scene = EditorSceneManager.OpenPreviewScene(path);
        GameObject cameraObject = null;
        RenderTexture target = null;
        Texture2D image = null;
        var previousTarget = RenderTexture.active;
        bool previousFog = RenderSettings.fog;
        try
        {
            var roots = scene.GetRootGameObjects();
            var cameras = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).ToArray();
            var source = cameras.FirstOrDefault(camera => camera.CompareTag("MainCamera"));
            if (source == null) throw new InvalidOperationException("No authored main camera in " + path);
            foreach (var canvas in roots.SelectMany(root => root.GetComponentsInChildren<Canvas>(true))) canvas.enabled = false;
            foreach (var brain in roots.SelectMany(root => root.GetComponentsInChildren<CinemachineBrain>(true))) brain.enabled = false;

            cameraObject = EditorUtility.CreateGameObjectWithHideFlags("Mission snapshot camera", HideFlags.HideAndDontSave, typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(source);
            camera.enabled = false;
            camera.scene = scene;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            camera.aspect = (float)Width / Height;
            camera.cullingMask &= ~(1 << 5); // HUD/UI layer; world geometry keeps its authored mask.
            if (source.TryGetComponent<UniversalAdditionalCameraData>(out var sourceData))
            {
                var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(sourceData), data);
                data.renderType = CameraRenderType.Base;
                data.cameraStack.Clear();
            }
            // Show the level layout instead of a character close-up or the spawn room.
            // These changes exist only in the disposable preview scene.
            foreach (var actor in roots.SelectMany(root => root.GetComponentsInChildren<PlayerScript>(true)).Select(actor => actor.transform)
                .Concat(roots.SelectMany(root => root.GetComponentsInChildren<NPCController>(true)).Select(actor => actor.transform)))
                foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            var floors = roots.SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                    (renderer.name.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     renderer.name.IndexOf("ground", StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            foreach (var renderer in roots.SelectMany(root => root.GetComponentsInChildren<Renderer>(true)))
                for (var parent = renderer.transform; parent != null; parent = parent.parent)
                    if (parent.name.IndexOf("ceiling", StringComparison.OrdinalIgnoreCase) >= 0)
                    { renderer.enabled = false; break; }
            var actors = roots.SelectMany(root => root.GetComponentsInChildren<PlayerScript>(true)).Select(actor => actor.transform)
                .Concat(roots.SelectMany(root => root.GetComponentsInChildren<NPCController>(true)).Select(actor => actor.transform))
                .Where(actor => actor.gameObject.activeInHierarchy).ToArray();
            bool outdoorLayout = floors.Length == 0;
            if (outdoorLayout)
            {
                // Some missions activate guards after their intro. Include their authored
                // navigation positions so the preview covers the level beyond the spawn dock.
                actors = actors.Concat(roots.SelectMany(root => root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true))
                    .Select(agent => agent.transform)).Distinct().ToArray();
                floors = roots.SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true))
                    .Where(IsLevelGeometry).Cast<Renderer>().ToArray();
            }
            if (floors.Length > 0 || actors.Length > 0)
            {
                var bounds = floors.Length > 0 ? floors[0].bounds : new Bounds(actors[0].position, Vector3.zero);
                foreach (var floor in floors.Skip(1)) bounds.Encapsulate(floor.bounds);
                if (actors.Length > 0 && (!outdoorLayout || actors.Length > 1 || floors.Length == 0))
                {
                    var playable = new Bounds(actors[0].position, Vector3.zero);
                    foreach (var actor in actors.Skip(1)) playable.Encapsulate(actor.position);
                    playable.Expand(new Vector3(12, 16, 12));
                    if (floors.Length == 0) bounds = playable;
                    else
                    {
                        Vector3 min = Vector3.Max(bounds.min, playable.min), max = Vector3.Min(bounds.max, playable.max);
                        if (max.x > min.x && max.y >= min.y && max.z > min.z) bounds.SetMinMax(min, max);
                    }
                }
                bounds.Expand(new Vector3(2, 8, 2));
                float distance = bounds.size.magnitude + 60f;
                camera.transform.position = bounds.center + new Vector3(-1f, 1.6f, -1f).normalized * distance;
                camera.transform.LookAt(bounds.center);
                camera.orthographic = true;
                camera.farClipPlane = distance + bounds.size.magnitude + 100f;
                float halfHeight = 0f;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                            Vector3 local = camera.transform.InverseTransformPoint(corner);
                            halfHeight = Mathf.Max(halfHeight, Mathf.Abs(local.y), Mathf.Abs(local.x) / camera.aspect);
                        }
                camera.orthographicSize = halfHeight * 1.04f;
            }
            target = new RenderTexture(Width, Height, 24);
            camera.targetTexture = target;
            // The overview is farther away than gameplay; omit distance fog for legibility.
            Unsupported.SetRenderSettingsUseFogNoDirty(false);
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            string output = Folder + "/" + Path.GetFileNameWithoutExtension(path) + ".png";
            File.WriteAllBytes(output, image.EncodeToPNG());
            AssetDatabase.ImportAsset(output, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(output);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = Width;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            if (AssetDatabase.LoadAssetAtPath<Sprite>(output) == null)
                throw new InvalidOperationException("Snapshot did not import as a Sprite: " + output);
        }
        finally
        {
            RenderTexture.active = previousTarget;
            Unsupported.SetRenderSettingsUseFogNoDirty(previousFog);
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
            if (target != null) Object.DestroyImmediate(target);
            if (image != null) Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static bool IsLevelGeometry(MeshRenderer renderer)
    {
        if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.GetComponentInParent<Canvas>(true) != null ||
            renderer.bounds.size.sqrMagnitude > 500f * 500f) return false;
        for (var parent = renderer.transform; parent != null; parent = parent.parent)
            if (parent.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                parent.name.IndexOf("ocean", StringComparison.OrdinalIgnoreCase) >= 0) return false;
        foreach (var material in renderer.sharedMaterials)
            if (material != null && (material.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (material.shader != null && material.shader.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0))) return false;
        return true;
    }
}
