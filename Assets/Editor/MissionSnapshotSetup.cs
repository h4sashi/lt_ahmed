using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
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
    static int captured;
    static readonly List<string> results = new List<string>();

    static MissionSnapshotSetup() { EditorApplication.update += Tick; }

    [MenuItem("Tools/Lt. Ahmed/Capture Mission Snapshots")]
    public static void CaptureAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Capture mission snapshots outside Play mode.");
        Begin(null);
    }

    [MenuItem("Tools/Lt. Ahmed/Capture Current Mission Snapshot")]
    public static void CaptureCurrent()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Capture mission snapshots outside Play mode.");
        Begin(SceneManager.GetActiveScene().name);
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
            scenes = scenes.Where(path => requested.Split('|').Contains(Path.GetFileNameWithoutExtension(path))).ToArray();
        if (scenes.Length == 0) throw new InvalidOperationException("No matching gameplay scenes.");
        Directory.CreateDirectory(Folder);
        results.Clear();
        captured = 0;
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
            captured++;
            results.Add("PASS: " + path);
            WriteReport("Remaining: " + pending.Count);
            if (pending.Count != 0) return;
            pending = null;
            WriteReport("PASS: " + captured + " mission snapshots captured and imported as sprites.");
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
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float previousRenderScale = pipeline != null ? pipeline.renderScale : 1f;
        int previousMsaa = pipeline != null ? pipeline.msaaSampleCount : 1;
        float previousShadowDistance = pipeline != null ? pipeline.shadowDistance : 0f;
        int previousShadowResolution = pipeline != null ? pipeline.mainLightShadowmapResolution : 0;
        float previousLodBias = QualitySettings.lodBias;
        var previousShadows = QualitySettings.shadows;
        try
        {
            // Snapshot quality is independent of the player's mobile graphics preset.
            // Restore every in-memory setting in finally; never save a quality asset.
            // Reuse the active pipeline to avoid rebuilding it between mission captures.
            if (pipeline != null)
            {
                pipeline.renderScale = 1f;
                pipeline.msaaSampleCount = 4;
                pipeline.shadowDistance = 250f;
                pipeline.mainLightShadowmapResolution = 2048;
            }
            QualitySettings.lodBias = 2f;
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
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
            camera.allowDynamicResolution = false;
            camera.allowMSAA = true;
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
            // Frame the stage as a place: perspective, scenery and authored actors.
            // All changes are confined to this disposable preview scene.
            FrameStage(camera, roots, path);
            PoseActors(roots);
            // Preview scenes do not supply an ambient probe. Use the mission's own sky
            // and a soft photographic fill so shaded landmarks remain readable at card size.
            var skyGuid = Regex.Match(File.ReadAllText(path), @"m_SkyboxMaterial: \{fileID: \d+, guid: ([a-f0-9]+)");
            if (skyGuid.Success)
            {
                camera.clearFlags = CameraClearFlags.Skybox;
                cameraObject.AddComponent<Skybox>().material = AssetDatabase.LoadAssetAtPath<Material>(
                    AssetDatabase.GUIDToAssetPath(skyGuid.Groups[1].Value));
            }
            AddFill(cameraObject, new Vector3(38, -35, 0), new Color(1f, .91f, .77f), .8f);
            AddFill(cameraObject, new Vector3(25, 145, 0), new Color(.66f, .81f, 1f), .35f);
            target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            // Keep distant landmarks clear in the small mission card.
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
            if (pipeline != null)
            {
                pipeline.renderScale = previousRenderScale;
                pipeline.msaaSampleCount = previousMsaa;
                pipeline.shadowDistance = previousShadowDistance;
                pipeline.mainLightShadowmapResolution = previousShadowResolution;
            }
            QualitySettings.lodBias = previousLodBias;
            QualitySettings.shadows = previousShadows;
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
            if (target != null) Object.DestroyImmediate(target);
            if (image != null) Object.DestroyImmediate(image);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void FrameStage(Camera camera, GameObject[] roots, string path)
    {
        var renderers = roots.SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true))
            .Where(IsLevelGeometry).ToArray();
        var floors = renderers.Where(renderer => renderer.name.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
            renderer.name.IndexOf("ground", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        var actors = roots.SelectMany(root => root.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true))
            .Select(agent => agent.transform).ToArray();
        bool interior = floors.Any(renderer => renderer.name.StartsWith("Floor", StringComparison.OrdinalIgnoreCase));
        if (interior)
        {
            foreach (var renderer in renderers)
                for (var parent = renderer.transform; parent != null; parent = parent.parent)
                    if (parent.name.IndexOf("ceiling", StringComparison.OrdinalIgnoreCase) >= 0)
                    { renderer.enabled = false; break; }
        }
        var framing = interior ? floors : renderers;
        if (framing.Length == 0) throw new InvalidOperationException("No stage geometry in " + path);
        var bounds = framing[0].bounds;
        foreach (var renderer in framing.Skip(1)) bounds.Encapsulate(renderer.bounds);
        if (actors.Length > 1)
        {
            var playable = new Bounds(actors[0].position, Vector3.zero);
            foreach (var actor in actors.Skip(1)) playable.Encapsulate(actor.position);
            playable.Expand(new Vector3(18, 20, 18));
            Vector3 min = Vector3.Max(bounds.min, playable.min), max = Vector3.Min(bounds.max, playable.max);
            if (max.x > min.x && max.y >= min.y && max.z > min.z) bounds.SetMinMax(min, max);
        }
        // Focus on the environment's middle distance instead of fitting every remote prop.
        bounds.Expand(new Vector3(0, interior ? 6 : 3, 0));
        var focus = bounds.center;
        var rotation = Quaternion.Euler(interior ? 24f : 17f, 42f, 0f);
        camera.orthographic = false;
        camera.fieldOfView = 48f;
        camera.nearClipPlane = .3f;
        float vertical = Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad);
        float horizontal = vertical * camera.aspect;
        float distance = 0f;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = Quaternion.Inverse(rotation) * Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                    distance = Mathf.Max(distance, Mathf.Abs(corner.x) / horizontal - corner.z,
                        Mathf.Abs(corner.y) / vertical - corner.z);
                }
        distance *= interior ? .83f : .78f;
        camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        camera.farClipPlane = Mathf.Max(1000f, distance + bounds.size.magnitude + 100f);
        camera.useOcclusionCulling = false;
        var player = roots.SelectMany(root => root.GetComponentsInChildren<PlayerScript>(true)).FirstOrDefault();
        if (player != null)
        {
            // The approach to the first encounter gives each stage a recognizable foreground,
            // middle distance and skyline, even when the whole mission spans several islands.
            Vector3 start = player.transform.position;
            var nearby = actors.Where(actor => actor != player.transform &&
                actor.GetComponent<NPCController>() != null && Vector3.Distance(actor.position, start) < 85f)
                .OrderBy(actor => Vector3.SqrMagnitude(actor.position - start)).Take(4).ToArray();
            Vector3 encounter = nearby.Length == 0 ? bounds.center :
                nearby.Aggregate(Vector3.zero, (sum, actor) => sum + actor.position) / nearby.Length;
            Vector3 forward = Vector3.ProjectOnPlane(encounter - start, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            SetShot(camera, start - forward * 12f - right * 10f + Vector3.up * (interior ? 20f : 12f),
                start + forward * 40f + Vector3.up * 4f, 55f);
        }
        string mission = Path.GetFileNameWithoutExtension(path);
        if (mission.StartsWith("PAPER TRAIL PROTOCOL", StringComparison.Ordinal))
            SetShot(camera, new Vector3(-33, 20, -117), new Vector3(12, 3, -89), 58);
        else if (mission == "GENESIS OF BREATH")
            SetShot(camera, new Vector3(-6, 10, 30), new Vector3(6, 4, -35), 58);
        else if (mission == "KEYBOARD KAMIKAZE 1")
            SetShot(camera, new Vector3(-25, 17, -35), new Vector3(1, 3, 10), 55);
        else if (mission == "SILENT WHIRLWIND")
            SetShot(camera, new Vector3(25, 18, -365), new Vector3(60, 5, -410), 58);
        else if (mission == "VEILED SURGE" || mission == "VEILED SURGE 1")
            SetShot(camera, new Vector3(-105, 17, -51), new Vector3(-53, 4, -105), 58);
        else if (mission == "WINDPIPE SURREAL II")
            SetShot(camera, new Vector3(8, 18, 12), new Vector3(18, 4, -45), 58);
        else if (mission == "WINDPIPE SURREAL")
            SetShot(camera, new Vector3(0, 18, -96), new Vector3(8, 4, -32), 58);
        // An optional scene camera lets an artist author a landmark shot using Unity's camera preview.
        var authored = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(candidate => candidate.name == "Mission Snapshot Camera");
        if (authored != null)
        {
            camera.transform.SetPositionAndRotation(authored.transform.position, authored.transform.rotation);
            camera.fieldOfView = authored.fieldOfView;
        }
        results.Add(Path.GetFileNameWithoutExtension(path) + ": " + (interior ? "interior" : "exterior") +
            "; focus=" + focus + "; size=" + bounds.size + "; camera=" + camera.transform.position);
    }

    static void PoseActors(GameObject[] roots)
    {
        var actors = roots.SelectMany(root => root.GetComponentsInChildren<PlayerScript>(true)).Select(actor => actor.transform)
            .Concat(roots.SelectMany(root => root.GetComponentsInChildren<NPCController>(true)).Select(actor => actor.transform));
        foreach (var animator in actors.SelectMany(actor => actor.GetComponentsInChildren<Animator>(true)).Distinct())
        {
            if (!animator.gameObject.activeInHierarchy || animator.runtimeAnimatorController == null) continue;
            Vector3 position = animator.transform.position;
            Quaternion rotation = animator.transform.rotation;
            var idle = animator.runtimeAnimatorController.animationClips.FirstOrDefault(clip =>
                clip.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0);
            animator.enabled = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            animator.fireEvents = false;
            if (idle != null)
            {
                // Evaluate through the Animator so humanoid clips retarget to each guard's avatar.
                animator.runtimeAnimatorController = null;
                animator.Rebind();
                var graph = PlayableGraph.Create("Mission snapshot idle");
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var motion = AnimationClipPlayable.Create(graph, idle);
                    motion.SetApplyFootIK(false);
                    motion.SetTime(idle.length * .35f);
                    AnimationPlayableOutput.Create(graph, animator.name, animator).SetSourcePlayable(motion);
                    graph.Play();
                    graph.Evaluate(0f);
                }
                finally { graph.Destroy(); }
            }
            else { animator.Rebind(); animator.Update(0f); }
            animator.transform.SetPositionAndRotation(position, rotation);
        }
    }

    static void SetShot(Camera camera, Vector3 position, Vector3 focus, float fieldOfView)
    {
        camera.transform.position = position;
        camera.transform.LookAt(focus);
        camera.fieldOfView = fieldOfView;
    }

    static void AddFill(GameObject cameraObject, Vector3 euler, Color color, float intensity)
    {
        var lightObject = new GameObject("Snapshot fill", typeof(Light));
        lightObject.hideFlags = HideFlags.HideAndDontSave;
        SceneManager.MoveGameObjectToScene(lightObject, cameraObject.scene);
        lightObject.transform.SetParent(cameraObject.transform, false);
        lightObject.transform.rotation = Quaternion.Euler(euler);
        var light = lightObject.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = color;
        light.intensity = intensity;
        light.shadows = intensity > .5f ? LightShadows.Soft : LightShadows.None;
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
