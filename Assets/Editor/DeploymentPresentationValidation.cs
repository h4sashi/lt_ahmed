using System;
using System.Collections;
using System.IO;
using System.Linq;
using LtAhmed.Progression;
using SleepySailor.ColdStateUI;
using SleepySailor.Economy;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class DeploymentPresentationValidation
{
    const string Key = "DeploymentPresentationValidation";
    const string DirectoryPath = "Library/DeploymentValidation";
    static IEnumerator routine;
    static double deadline;
    static DeploymentPresentationValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state => {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key, false)) return;
            PlayModeWindow.SetCustomRenderingResolution((uint)SessionState.GetInt(Key + ".width", 1920), (uint)SessionState.GetInt(Key + ".height", 1080), "Restored Game view");
            EditorSettings.unityRemoteDevice = SessionState.GetString(Key + ".remote", "None");
            Application.runInBackground = SessionState.GetBool(Key + ".background", false);
            SessionState.SetBool(Key, false); routine = null;
        };
    }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.Exists("Library/DeploymentPresentation-Validate.request"))
        {
            File.Delete("Library/DeploymentPresentation-Validate.request");
            try { Validate(); File.WriteAllText(DirectoryPath + "/assets.txt", "PASS: Shared Shop art, 11 character models, 9 gameplay weapon references and the container lane.\n"); }
            catch (Exception error) { Directory.CreateDirectory(DirectoryPath); File.WriteAllText(DirectoryPath + "/assets.txt", error.ToString()); Debug.LogException(error); }
        }
        // Never stop or replace an existing user Play session.
        if (File.Exists("Library/DeploymentPresentation-Preview.request") && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete("Library/DeploymentPresentation-Preview.request");
            Directory.CreateDirectory(DirectoryPath);
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            SessionState.SetInt(Key + ".width", (int)width); SessionState.SetInt(Key + ".height", (int)height);
            SessionState.SetString(Key + ".remote", EditorSettings.unityRemoteDevice); EditorSettings.unityRemoteDevice = "None";
            SessionState.SetBool(Key + ".background", Application.runInBackground);
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".finishing", false);
            EditorApplication.isPlaying = true; return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false) || SessionState.GetBool(Key + ".finishing", false)) return;
        Application.runInBackground = true;
        EditorApplication.QueuePlayerLoopUpdate();
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();
        if (routine != null) return;
        routine = Preview(); deadline = EditorApplication.timeSinceStartup + 120;
        var host = new GameObject("Deployment Validation Driver"); Object.DontDestroyOnLoad(host);
        host.AddComponent<ControlLayoutValidationDriver>().run = Step;
    }
    static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Deployment preview timed out.");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }
    static void Finish(Exception error)
    {
        SessionState.SetBool(Key + ".finishing", true); routine = null;
        File.WriteAllText(DirectoryPath + "/preview.txt", error == null ? "PASS: Deployment tabs, draft cancellation, landscape/portrait layout, swipe rotation, and the shared container lane in Deploy, Takedowns and Bundles; lighting isolation and cleanup.\n" : error.ToString());
        if (error != null) Debug.LogException(error);
        EditorApplication.isPlaying = false;
    }
    [MenuItem("Tools/Lt. Ahmed/Deployment/Validate Presentation Assets")]
    public static void Validate()
    {
        Directory.CreateDirectory(DirectoryPath);
        var catalog = Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath);
        Check(catalog != null && catalog.characters != null && catalog.characters.characters.Length == 11, "Character catalogue missing.");
        Check(Resources.Load<GameObject>(ColdStage.Lane)?.GetComponent<ColdStage>() != null, "The container lane scene is missing. Run Tools/Cold State/3. Build 3D Scenes.");
        Check(catalog.weapons.Length == 9 && catalog.weapons.Select(item => item.id).Distinct().Count() == 9, "Weapon catalogue must have nine stable IDs.");
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponent<WeaponActivator>();
        foreach (var weapon in catalog.weapons)
        {
            Check(weapon.weapon != null && weapon.weapon.GetComponentsInChildren<Renderer>(true).Length > 0, "Weapon model unavailable: " + weapon.id);
            Check(player.weapons.Any(item => item.id == weapon.id), "Deployment/gameplay ID differs: " + weapon.id);
        }
        foreach (var character in catalog.characters.characters) Check(character.model != null && character.portrait != null, "Character art missing: " + character.id);
        Check(catalog.defaultStabArt != null && catalog.chokeArt != null, "Included takedown thumbnails missing.");
        Check(catalog.idle != null, "Operative idle animation missing.");
        Check(new[] {catalog.primaryButton, catalog.secondaryButton, catalog.tabActive, catalog.tabInactive, catalog.card, catalog.cardSelected, catalog.panel}.All(item => item != null), "Shared Shop sprites missing.");
        Debug.Log("PASS: Deployment presentation assets.");
    }
    [MenuItem("Tools/Lt. Ahmed/Deployment/Capture and Validate Screens")]
    static void RequestPreview() => File.WriteAllText("Library/DeploymentPresentation-Preview.request", "Run when Editor is idle.");
    static IEnumerator Preview()
    {
        Validate();
        for (int i = 0; i < 20; i++) yield return null;
        PlayModeWindow.SetCustomRenderingResolution(1600, 900, "Deployment landscape");
        for (int i = 0; i < 5; i++) yield return null;
        string previousCharacter = EquipmentLoadout.CharacterId, previousWeapon = EquipmentLoadout.WeaponId, chosen = null;
        float previousScale = Time.timeScale;
        var originalSky = RenderSettings.skybox;
        var originalAmbient = RenderSettings.ambientSkyColor;
        string mission = CampaignProgressionManager.Catalog.Ordered.First().scenePath;
        bool cancelled = false;
        MissionLoadoutScreen.Show(mission, () => cancelled = true);
        for (int i = 0; i < 15; i++) yield return null;
        var screen = Object.FindFirstObjectByType<MissionLoadoutScreen>();
        Check(screen != null && Time.timeScale == 0, "Preparation must pause the old scene.");
        foreach (string tab in new[] {"OPERATIVE", "WEAPON", "TAKEDOWNS"})
        {
            FindButton(screen, tab).onClick.Invoke();
            for (int i = 0; i < 5; i++) yield return null;
            Check(FindButton(screen, "DEPLOY").interactable, "Deploy must be ready on every page.");
            var raw = Picture(screen);
            Check(raw.texture != null && raw.texture.width > 0, "The lane must render on every page.");
            if (tab == "OPERATIVE")
            {
                var candidate = Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath).characters.characters.First(item => GameShop.Included("character:" + item.id) && item.id != EquipmentLoadout.CharacterId);
                FindButton(screen, candidate.displayName).onClick.Invoke(); chosen = candidate.id;
                for (int i = 0; i < 3; i++) yield return null;
            }
            ValidateGesture(screen, raw);
            ScreenCapture.CaptureScreenshot(DirectoryPath + "/" + tab.ToLowerInvariant() + "-landscape.png");
            for (int i = 0; i < 5; i++) yield return null;
            ValidateComposition(screen);
            if (tab != "TAKEDOWNS") { FindButton(screen, "BACK").onClick.Invoke(); for (int i = 0; i < 3; i++) yield return null; }
        }
        PlayModeWindow.SetCustomRenderingResolution(900, 1600, "Deployment portrait");
        for (int i = 0; i < 10; i++) yield return null;
        ValidateGesture(screen, Picture(screen));
        ValidateComposition(screen);
        ScreenCapture.CaptureScreenshot(DirectoryPath + "/takedowns-portrait.png");
        for (int i = 0; i < 5; i++) yield return null;
        Check(EquipmentLoadout.CharacterId == chosen && EquipmentLoadout.WeaponId == previousWeapon, "A choice must save as it is made, and only that choice.");
        EquipmentLoadout.SelectCharacter(previousCharacter, System.Array.FindIndex(Resources.Load<DeploymentCatalog>(DeploymentCatalog.ResourcePath).characters.characters, item => item.id == previousCharacter));
        FindButton(screen, "BACK").onClick.Invoke();
        for (int i = 0; i < 3; i++) yield return null;
        Check(!cancelled && Object.FindFirstObjectByType<MissionLoadoutScreen>() != null, "Back from a gear list must return to the overview.");
        FindButton(screen, "BACK").onClick.Invoke();
        for (int i = 0; i < 3; i++) yield return null;
        Check(cancelled && Object.FindFirstObjectByType<MissionLoadoutScreen>() == null && Time.timeScale == previousScale, "Back must close preparation and restore the old scene.");
        Check(GameObject.Find(ColdStage.Lane) == null, "Closing deployment must dispose the scene preview.");
        PlayModeWindow.SetCustomRenderingResolution(1600, 900, "Shop lighting landscape");
        for (int i = 0; i < 5; i++) yield return null;
        var shopCanvas = new GameObject("Shop Lighting Validation Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        shopCanvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; shopCanvas.GetComponent<Canvas>().sortingOrder = 32001;
        var shopScaler = shopCanvas.GetComponent<CanvasScaler>(); shopScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        shopScaler.referenceResolution = new Vector2(1672, 941); shopScaler.matchWidthOrHeight = .5f;
        var takedowns = Object.Instantiate(Resources.Load<GameObject>("LtAhmedTakedownShop"), shopCanvas.transform, false).GetComponent<SixPathStudios.TakedownsUI.TakedownShopView>();
        takedowns.Show(null);
        for (int i = 0; i < 12; i++) yield return null;
        takedowns.preview.Seek(.35f); takedowns.preview.Toggle();
        ValidateLighting(GameObject.Find(ColdStage.Lane), takedowns.preview.PreviewCamera);
        ScreenCapture.CaptureScreenshot(DirectoryPath + "/shop-lighting.png");
        for (int i = 0; i < 5; i++) yield return null;
        takedowns.Hide(); Object.Destroy(takedowns.gameObject);
        for (int i = 0; i < 3; i++) yield return null;
        Check(GameObject.Find(ColdStage.Lane) == null, "Takedown lighting must be released when the Shop closes.");
        var bundles = Object.Instantiate(Resources.Load<GameObject>("LtAhmedBundleShop"), shopCanvas.transform, false).GetComponent<SixPathStudios.BundlesUI.BundleShopView>();
        bundles.Show(null);
        for (int i = 0; i < 12; i++) yield return null;
        ValidateLighting(bundles.preview.Stage, bundles.preview.PreviewCamera);
        ScreenCapture.CaptureScreenshot(DirectoryPath + "/bundle-lighting.png");
        for (int i = 0; i < 5; i++) yield return null;
        bundles.Hide(); Object.Destroy(bundles.gameObject);
        for (int i = 0; i < 3; i++) yield return null;
        Check(GameObject.Find(ColdStage.Lane) == null, "Bundle lighting must be released when the Shop closes.");
        Object.Destroy(shopCanvas);
        Check(RenderSettings.skybox == originalSky && RenderSettings.ambientSkyColor == originalAmbient, "Preview lighting must not change the live scene's sky or ambient light.");
    }
    static RawImage Picture(MissionLoadoutScreen screen) => screen.GetComponentInChildren<ColdLane>().output;
    static void ValidateLighting(GameObject stage, Camera camera)
    {
        Check(stage != null && camera != null && camera.transform.IsChildOf(stage.transform), "Every preview must use the shared container lane.");
        Check(camera.cullingMask == ColdStage.Mask && camera.GetUniversalAdditionalCameraData().renderShadows, "The lane camera must see only the lane, with shadows.");
        var lights = stage.GetComponentsInChildren<Light>();
        Check(lights.Length > 0 && lights.All(light => (light.cullingMask & ~ColdStage.Mask) == 0), "Lane lights must stay isolated from the live scene.");
        Check(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).All(light => light.transform.IsChildOf(stage.transform) || (light.cullingMask & ColdStage.Mask) == 0), "Live lights must not reach the lane.");
    }
    static void ValidateComposition(MissionLoadoutScreen screen)
    {
        Check(Picture(screen).texture is RenderTexture texture && texture.IsCreated(), "The full-screen lane must render.");
        var stage = GameObject.Find(ColdStage.Lane); var camera = screen.GetComponentInChildren<ColdLane>().Stage.View;
        ValidateLighting(stage, camera);
        Check(stage.GetComponentsInChildren<Camera>().Length == 1, "The lane must use a single camera.");
        Check(stage.GetComponentsInChildren<SkinnedMeshRenderer>().Concat<Renderer>(stage.GetComponentsInChildren<MeshRenderer>()).All(item => item.gameObject.layer == ColdStage.Layer), "Everything in the lane must be on its own layer.");
        if (GraphicsSettings.currentRenderPipeline != null)
        {
            var pipeline = new SerializedObject(GraphicsSettings.currentRenderPipeline);
            var rendererData = pipeline.FindProperty("m_RendererDataList");
            int index = pipeline.FindProperty("m_DefaultRendererIndex").intValue;
            var renderer = new SerializedObject(rendererData.GetArrayElementAtIndex(index).objectReferenceValue);
            Check((renderer.FindProperty("m_OpaqueLayerMask").intValue & ColdStage.Mask) != 0, "Current URP renderer must draw the lane's layer.");
        }
    }
    static void ValidateGesture(MissionLoadoutScreen screen, RawImage raw)
    {
        Check(!screen.GetComponentsInChildren<Button>().Any(button => button.name == "ROTATE"), "Rotation must use the preview gesture.");
        var model = screen.GetComponentInChildren<ColdLane>().Stage.Subject;
        var initial = model.rotation;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(null, raw.rectTransform.TransformPoint(raw.rectTransform.rect.center));
        var data = new PointerEventData(EventSystem.current) {pointerId = 1, button = PointerEventData.InputButton.Left, pressPosition = center, position = center};
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Check(hits.Count > 0 && hits[0].gameObject == raw.gameObject, "Preview must receive pointer input.");
        ExecuteEvents.Execute(raw.gameObject, data, ExecuteEvents.beginDragHandler);
        data.position = center + Vector2.right * 100;
        ExecuteEvents.Execute(raw.gameObject, data, ExecuteEvents.dragHandler);
        Check(Quaternion.Angle(initial, model.rotation) > 5, "Horizontal preview drag must rotate the model while paused.");
        var rotated = model.rotation;
        data.pointerId = 2; data.position += Vector2.right * 50;
        ExecuteEvents.Execute(raw.gameObject, data, ExecuteEvents.beginDragHandler);
        ExecuteEvents.Execute(raw.gameObject, data, ExecuteEvents.dragHandler);
        Check(Quaternion.Angle(rotated, model.rotation) < .01f, "Second touch must not interrupt the active drag.");
        data.pointerId = 1;
        ExecuteEvents.Execute(raw.gameObject, data, ExecuteEvents.endDragHandler);
        ExecuteEvents.Execute(raw.gameObject, data, ExecuteEvents.dragHandler);
        Check(Quaternion.Angle(rotated, model.rotation) < .01f, "Releasing a drag must stop rotation.");
        var collection = screen.GetComponentsInChildren<ScrollRect>().First(item => item.name == "Owned Equipment");
        ExecuteEvents.Execute(collection.gameObject, data, ExecuteEvents.beginDragHandler);
        ExecuteEvents.Execute(collection.gameObject, data, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(collection.gameObject, data, ExecuteEvents.endDragHandler);
        Check(Quaternion.Angle(rotated, model.rotation) < .01f, "Equipment scrolling must not rotate the preview.");
        // Restore the initial angle so captures remain comparable between layouts.
        model.rotation = initial;
    }
    static Button FindButton(MissionLoadoutScreen screen, string name) => screen.GetComponentsInChildren<Button>().First(button => button.name == name);
    static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
}
