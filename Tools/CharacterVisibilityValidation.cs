using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Copy temporarily into Assets/Editor and write a label to
// Library/CharacterVisibilityValidation.request. Uses a preview scene without
// changing the open scene, saved selection, materials, or quality preferences.
// For a brief Play-mode startup check of the open scene, create
// Library/CharacterStartupValidation.request instead. It returns to Edit mode.
[InitializeOnLoad]
internal static class CharacterVisibilityValidation
{
    const string Request = "Library/CharacterVisibilityValidation.request";
    const string Report = "Logs/character-visibility-validation.txt";
    const string StartupRequest = "Library/CharacterStartupValidation.request";
    const string StartupState = "CharacterVisibilityValidation.Startup";
    const int Size = 512;

    static CharacterVisibilityValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.update += TickStartup;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) SessionState.SetBool(StartupState, false);
        };
    }

    static void TickStartup()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!SessionState.GetBool(StartupState, false))
        {
            if (!File.Exists(StartupRequest) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(StartupRequest);
            SessionState.SetBool(StartupState, true);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!EditorApplication.isPlaying || Time.frameCount < 15) return;
        SessionState.SetBool(StartupState, false);
        var log = new StringBuilder("Actual Play-mode startup; scene=" + SceneManager.GetActiveScene().path + "\n");
        try
        {
            var activator = Object.FindObjectsByType<CharacterActivator>(FindObjectsSortMode.None)
                .FirstOrDefault(item => item.GetComponent<PlayerScript>() != null);
            if (activator == null || activator.ActiveModel == null) throw new Exception("No active catalog model at startup.");
            var catalog = activator.catalog;
            var visual = activator.ActiveModel;
            var selected = catalog.characters[catalog.SavedIndex];
            var animator = activator.GetComponent<PlayerScript>().CharacterAnimator;
            if (!visual.activeInHierarchy || !animator.transform.IsChildOf(visual.transform))
                throw new Exception("Selected model or its Animator is inactive.");
            log.AppendLine("Saved ID=" + selected.id + "; active model=" + visual.name +
                "; catalog entries=" + catalog.characters.Length + "; legacy models=" + activator.characters.Length);
            log.AppendLine("Active pipeline=" + GraphicsSettings.currentRenderPipeline);
            var skins = visual.GetComponentsInChildren<SkinnedMeshRenderer>();
            log.AppendLine("Skins=" + skins.Length + "; bones=" + skins.Sum(skin => skin.bones.Length));
            var camera = Camera.main;
            if (camera == null) throw new Exception("No main camera.");
            var target = new RenderTexture(Size, Size, 24);
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var renderers = visual.GetComponentsInChildren<Renderer>();
            bool[] enabled = renderers.Select(renderer => renderer.enabled).ToArray();
            try
            {
                camera.targetTexture = target;
                Color32[] visible = Capture(camera, "Logs/rook-startup.png");
                foreach (var renderer in renderers) renderer.enabled = false;
                Color32[] empty = Capture(camera, null);
                int pixels = 0;
                for (int i = 0; i < visible.Length; i++)
                    if (Math.Abs(visible[i].r - empty[i].r) + Math.Abs(visible[i].g - empty[i].g) + Math.Abs(visible[i].b - empty[i].b) > 30) pixels++;
                log.AppendLine("Selected character pixels in the gameplay camera=" + pixels);
                if (pixels < 50) throw new Exception("Selected character is not visible through the gameplay camera.");
            }
            finally
            {
                for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = enabled[i];
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                Object.Destroy(target);
            }
            log.AppendLine("RESULT: PASS");
        }
        catch (Exception error) { log.AppendLine("RESULT: FAIL\n" + error); }
        finally
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/character-startup-validation.txt", log.ToString());
            Debug.Log(log.ToString());
            EditorApplication.isPlaying = false;
        }
    }

    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        string label = File.ReadAllText(Request).Trim();
        File.Delete(Request);
        try { Run(label); }
        catch (Exception error) { Directory.CreateDirectory("Logs"); File.WriteAllText(Report, "FAIL\n" + error); Debug.LogException(error); }
    }

    static void Run(string label)
    {
        Directory.CreateDirectory("Logs");
        var log = new StringBuilder("Unity " + Application.unityVersion + "; " + label + "\n");
        AssetDatabase.ImportAsset("Assets/Settings/URP-HighFidelity-Renderer.asset",
            ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        log.AppendLine("Active pipeline=" + GraphicsSettings.currentRenderPipeline);
        var catalog = Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
        if (catalog == null) throw new Exception("Missing playable character catalog.");
        int rookIndex = Array.FindIndex(catalog.characters, entry => entry.id == "rook");
        if (rookIndex < 0) throw new Exception("Rook is missing from the catalog.");
        log.AppendLine("Saved ID=" + PlayerPrefs.GetString("SelectedCharacterId", "") +
            "; saved index=" + PlayerPrefs.GetInt("SelectedCharacterIndex", 0) +
            "; resolved index=" + catalog.SavedIndex + "; catalog entries=" + catalog.characters.Length);
        var source = Object.FindObjectsByType<CharacterActivator>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(item => item.GetComponent<PlayerScript>() != null);
        log.AppendLine("Open scene=" + SceneManager.GetActiveScene().path +
            "; legacy scene models=" + (source != null && source.characters != null ? source.characters.Length : 0));
        var scene = EditorSceneManager.NewPreviewScene();
        RenderPipelineAsset oldPipeline = QualitySettings.renderPipeline;
        RenderTexture oldTarget = RenderTexture.active;
        var target = new RenderTexture(Size, Size, 24);
        int failures = 0;
        try
        {
            var root = new GameObject("Catalog activation test");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.layer = LayerMask.NameToLayer("Player");
            var oldAnimator = root.AddComponent<Animator>();
            oldAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            var capsule = root.AddComponent<CapsuleCollider>();
            var sourceCapsule = source != null ? source.GetComponent<CapsuleCollider>() : null;
            capsule.height = sourceCapsule != null ? sourceCapsule.height : 3.8f;
            capsule.center = sourceCapsule != null ? sourceCapsule.center : Vector3.up * 1.9f;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.baseOffset = source != null && source.TryGetComponent(out NavMeshAgent sourceAgent) ? sourceAgent.baseOffset : 0;
            var player = root.AddComponent<PlayerScript>();
            player.enabled = false;
            var legacy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            SceneManager.MoveGameObjectToScene(legacy, scene);
            legacy.transform.SetParent(root.transform, false);
            var activator = root.AddComponent<CharacterActivator>();
            activator.catalog = catalog;
            activator.characters = new[] { new Character { id = "ahmed", character = legacy } };
            activator.ApplyCatalogCharacter(rookIndex);
            var visual = activator.ActiveModel;
            if (visual == null || !visual.activeInHierarchy || legacy.activeSelf ||
                player.CharacterAnimator == oldAnimator) throw new Exception("Catalog activation failed with one legacy character.");
            var skins = visual.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (skins.Length == 0 || skins.Any(skin => skin.sharedMesh == null || skin.bones.Any(bone => bone == null)))
                throw new Exception("Rook's skin or bones are missing.");
            if (!CharacterActivator.TryGetVisibleBounds(visual.GetComponentsInChildren<Renderer>(), out Bounds bounds))
                throw new Exception("Rook has no visible geometry.");
            log.AppendLine("Activation PASS: " + visual.name + "; active=True; skins=" + skins.Length +
                "; bones=" + skins.Sum(skin => skin.bones.Length) + "; legacy model disabled; Animator rebound.");

            var cameraObject = new GameObject("Character visibility camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.cameraType = CameraType.Game;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.cullingMask = 1 << root.layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.gray;
            camera.transform.position = bounds.center + new Vector3(0, 0, -6);
            camera.orthographic = true;
            camera.orthographicSize = bounds.extents.y * 1.3f;
            camera.targetTexture = target;
            var lightObject = new GameObject("Character visibility light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 2;
            light.transform.rotation = Quaternion.Euler(30, -30, 0);

            foreach (string name in new[] { "Performant", "Balanced", "HighFidelity" })
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP-" + name + ".asset");
                foreach (var data in pipeline.rendererDataList)
                {
                    data.SetDirty();
                    foreach (var feature in data.rendererFeatures.OfType<RenderObjects>().Where(feature => feature.name == "PlayerVisible" || feature.name == "PlayerHidden"))
                        log.AppendLine(name + " " + feature.name + " mask=" + feature.settings.filterSettings.LayerMask.value + "; active=" + feature.isActive);
                }
                QualitySettings.renderPipeline = pipeline;
                Capture(camera, null);
                Color32[] visible = Capture(camera, "Logs/rook-" + label + "-" + name + ".png");
                visual.SetActive(false);
                Color32[] empty = Capture(camera, null);
                visual.SetActive(true);
                int pixels = 0;
                for (int i = 0; i < visible.Length; i++)
                    if (Math.Abs(visible[i].r - empty[i].r) + Math.Abs(visible[i].g - empty[i].g) + Math.Abs(visible[i].b - empty[i].b) > 30) pixels++;
                bool passed = pixels > 500;
                if (!passed) failures++;
                var renderer = pipeline.rendererDataList[0] as UniversalRendererData;
                log.AppendLine(name + ": " + (passed ? "PASS" : "FAIL") + "; Rook pixels=" + pixels +
                    "; Player in opaque mask=" + ((renderer.opaqueLayerMask.value & (1 << root.layer)) != 0));
            }
        }
        finally
        {
            QualitySettings.renderPipeline = oldPipeline;
            RenderTexture.active = oldTarget;
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(target);
        }
        log.AppendLine("RESULT: " + (failures == 0 ? "PASS" : "FAIL") + "; failing profiles=" + failures);
        File.WriteAllText(Report, log.ToString());
        Debug.Log(log.ToString());
    }

    static Color32[] Capture(Camera camera, string path)
    {
        camera.Render();
        RenderTexture.active = camera.targetTexture;
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        try
        {
            texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); texture.Apply();
            if (path != null) File.WriteAllBytes(path, texture.EncodeToPNG());
            return texture.GetPixels32();
        }
        finally { Object.DestroyImmediate(texture); }
    }
}
