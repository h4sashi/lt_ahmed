using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using SixPathStudios.SettingsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Real authored menu buttons, legacy UnityEvents, selectors, native layout and scene loading.
public static class TacticalMenuValidation
{
    const string Result = "/private/tmp/lt-ahmed-menu-result.txt";
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static string error;
    static double deadline;
    static int checks;
    static NewMenuManager menu;
    static GameObject fixture;
    static Camera renderCamera;
    static Canvas canvas;
    static RenderTexture target;
    static List<Action> restore = new List<Action>();
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; Debug.Log("PASS: " + message); }
    static IEnumerator Wait(float seconds) { float until = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < until) yield return null; }
    static Transform Named(string name) => fixture.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
    static void SaveInt(string key, int value)
    {
        bool exists = PlayerPrefs.HasKey(key); int old = PlayerPrefs.GetInt(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetInt(key, old); else PlayerPrefs.DeleteKey(key); }); PlayerPrefs.SetInt(key, value);
    }
    static void SaveFloat(string key, float value)
    {
        bool exists = PlayerPrefs.HasKey(key); float old = PlayerPrefs.GetFloat(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetFloat(key, old); else PlayerPrefs.DeleteKey(key); }); PlayerPrefs.SetFloat(key, value);
    }
    static void SaveString(string key, string value)
    {
        bool exists = PlayerPrefs.HasKey(key); string old = PlayerPrefs.GetString(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetString(key, old); else PlayerPrefs.DeleteKey(key); }); PlayerPrefs.SetString(key, value);
    }
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene("Assets/Scenes/PAPER TRAIL PROTOCOL.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/GENESIS OF BREATH.unity", true)
        };
        Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack; };
        SaveInt("PlayerCurrency", 3000); SaveInt("SelectedCharacterIndex", 0); SaveInt("SelectedWeaponIndex", 0);
        SaveInt("Level_0", 0); SaveInt("Level_1", 0);
        SaveFloat("GraphicsQuality", 0); SaveFloat("MusicVolume", 1);
        SaveFloat(SettingsPreferences.MusicKey, .5f); SaveFloat(SettingsPreferences.EffectsKey, 1f);
        SaveInt(SettingsPreferences.FrameRateKey, 60);
        SaveString(MenuCampaignProgress.ResumeKey, "");
        for (int i = 0; i < 16; i++) SaveInt("CharacterPurchased_" + i, i == 0 ? 1 : 0);
        for (int i = 0; i < 12; i++) SaveInt("WeaponPurchased_" + i, i == 0 ? 1 : 0);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 150;
        routines.Push(Tests()); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void Finish(int code, string result)
    {
        foreach (var action in restore) action(); PlayerPrefs.Save();
        Time.timeScale = 1f;
        File.WriteAllText(Result, result + "\n");
        EditorApplication.update -= Tick; EditorApplication.Exit(code);
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timed out");
            while (routines.Count > 0)
            {
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            Finish(0, "PASS: " + checks + " native menu checks");
        }
        catch (Exception e) { Finish(1, "FAIL: " + e); }
    }
    static void SetRenderSize(int width, int height)
    {
        if (target != null) { renderCamera.targetTexture = null; Object.DestroyImmediate(target); }
        target = new RenderTexture(width, height, 24); renderCamera.targetTexture = target;
        Canvas.ForceUpdateCanvases();
        typeof(NewMenuManager).GetMethod("Layout", Private).Invoke(menu, null);
        Canvas.ForceUpdateCanvases();
    }
    static bool Inside(RectTransform item, RectTransform parent)
    {
        var corners = new Vector3[4]; item.GetWorldCorners(corners);
        return corners.All(point => { var local = parent.InverseTransformPoint(point); return parent.rect.xMin - 2f <= local.x && local.x <= parent.rect.xMax + 2f && parent.rect.yMin - 2f <= local.y && local.y <= parent.rect.yMax + 2f; });
    }
    static void Capture(string label)
    {
        Canvas.ForceUpdateCanvases(); renderCamera.Render();
        var previous = RenderTexture.active; RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-menu-" + label + ".png", image.EncodeToPNG());
        RenderTexture.active = previous; Object.DestroyImmediate(image);
    }
    static void ReferenceBounds(RectTransform rect, Rect expected, string label)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var points = corners.Select(p => RectTransformUtility.WorldToScreenPoint(renderCamera, p)).ToArray();
        float x = points.Min(p => p.x), y = target.height - points.Max(p => p.y);
        float width = points.Max(p => p.x) - x, height = points.Max(p => p.y) - points.Min(p => p.y);
        Check(Mathf.Abs(x - expected.x) < 2f && Mathf.Abs(y - expected.y) < 2f &&
            Mathf.Abs(width - expected.width) < 2f && Mathf.Abs(height - expected.height) < 2f,
            label + " matches the supplied reference coordinates");
    }
    static void Click(Button control)
    {
        var rect = (RectTransform)control.transform;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(renderCamera, rect.TransformPoint(rect.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == control,
            control.name + " receives pointer input through its artwork and masks");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator RoundTrip(string action, string page)
    {
        if (action == "Character" || action == "Shop" || action == "Missions")
        {
            string name = action == "Character" ? "characterButton" : action == "Shop" ? "shopButton" : "missionButton";
            Click(Get<RectTransform>(menu, "leftMenu").Find(name).GetComponent<Button>());
        }
        else if (action == "Settings") Click(Get<RectTransform>(menu, "bottomCards").Find("SettingsButton").GetComponent<Button>());
        else menu.OnAction(action);
        yield return Wait(.7f);
        Check(menu.CurrentPage == page && !menu.IsTransitioning, action + " opens the existing " + page + " page");
        Check(!Get<MenuSelect>(menu, "menu").enabled, page + " keeps the legacy home swiper disabled");
        Check(Get<CharacterSelector>(menu, "characters").enabled == (page == "Character") &&
            Get<WeaponSelector>(menu, "weapons").enabled == (page == "Shop") &&
            Get<MissionSelector>(menu, "missions").enabled == (page == "Missions"), page + " grants swipe ownership only to its own selector");
        if (page == "Character")
        {
            var characterScreen = Get<CharacterSelectionScreen>(menu, "characterScreen");
            Check(characterScreen != null ? characterScreen.gameObject.activeInHierarchy :
                Get<CharacterSelector>(menu, "characters").nameText.gameObject.activeInHierarchy,
                "Character selection has a visible interactive presentation");
        }
        if (page == "Shop") Check(Get<WeaponSelector>(menu, "weapons").nameText.gameObject.activeInHierarchy,
            "Shop name, arrows and purchase controls have visible parent containers");
        if (page == "Missions") Check(Get<MissionSelector>(menu, "missions").missionText.gameObject.activeInHierarchy,
            "Mission selector text has a visible parent container");
        if (page == "Settings")
        {
            var settings = Get<SettingsAudioView>(menu, "settingsView");
            Check(settings.IsVisible && settings.audioContent.activeInHierarchy, "Settings uses the shared pause Audio panel");
            settings.musicSlider.value = .3f;
            settings.tabs[2].button.onClick.Invoke();
            settings.qualityOptions[2].button.onClick.Invoke();
            settings.backButton.onClick.Invoke();
        }
        else Get<Button>(menu, "backButton").onClick.Invoke();
        yield return Wait(.7f);
        Check(menu.CurrentPage == "Home" && !menu.IsTransitioning && Get<ScrollRect>(menu, "homeScroll").gameObject.activeSelf,
            page + " returns to the redesigned home with working controls");
    }
    static IEnumerator Tests()
    {
        yield return null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/TacticalMenu.prefab");
        Check(prefab != null, "Actual serialized menu fixture imports");
        fixture = Object.Instantiate(prefab);
        Check(fixture.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "All retained native menu scripts resolve");
        fixture.SetActive(true); yield return Wait(.6f);
        menu = fixture.GetComponentInChildren<NewMenuManager>(true);
        canvas = menu.GetComponent<Canvas>();
        var cameraObject = new GameObject("UI Validation Camera", typeof(Camera));
        renderCamera = cameraObject.GetComponent<Camera>(); renderCamera.orthographic = true;
        renderCamera.cullingMask = (1 << 5) | 1; renderCamera.clearFlags = CameraClearFlags.SolidColor;
        renderCamera.backgroundColor = new Color(.035f, .045f, .035f);
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = renderCamera; canvas.planeDistance = 1f;
        Check(Get<RawImage>(menu, "menuBackdrop") != null && Get<RawImage>(menu, "menuBackdrop").texture != null,
            "The actual scene owns the reference Outpost background");
        Check(menu.GetComponentsInChildren<RawImage>(true).Where(graphic => graphic.name != "Live Operative Preview").All(graphic => graphic.texture != null &&
            graphic.uvRect.width > 0f && graphic.uvRect.height > 0f),
            "All menu atlas graphics deserialize with valid textures and nonempty crops");
        Check(Named("Operative Rank").GetComponent<TMP_Text>().text.Contains("Recruit") && Named("Rank Progress").gameObject.activeInHierarchy,
            "The compact profile includes the reference rank and progress row");
        SetRenderSize(1280, 720); yield return Wait(.4f);
        Check(menu.CurrentPage == "Home" && !Get<MenuSelect>(menu, "menu").enabled, "New home replaces the old swipe carousel");
        foreach (var button in new[] { "NewGameButton", "ContinueButton", "missionButton", "characterButton", "shopButton", "LastGameButton", "ShopButton", "challengeButton", "SettingsButton", "characterButton_1", "characterButton_2", "characterButton_3", "shopButton_1", "NetworkButton", "LoginButton" })
        {
            var control = Named(button).GetComponent<Button>();
            // Names such as SettingsButton also exist in the legacy menu; select the redesigned binding.
            if (control.onClick.GetPersistentEventCount() == 0 || control.onClick.GetPersistentMethodName(0) != "OnAction")
                control = fixture.GetComponentsInChildren<Button>(true).First(b => b.name == button && b.onClick.GetPersistentEventCount() > 0 && b.onClick.GetPersistentMethodName(0) == "OnAction");
            Check(control.onClick.GetPersistentEventCount() == 1 && control.onClick.GetPersistentTarget(0) == menu,
                button + " has one resolved persistent adapter callback");
        }
        Check(MenuCampaignProgress.FirstMission == "PAPER TRAIL PROTOCOL" && MenuCampaignProgress.ResumeMission == "PAPER TRAIL PROTOCOL", "New campaign and an empty Continue save resolve to the first enabled mission");
        PlayerPrefs.SetString(MenuCampaignProgress.ResumeKey, "GENESIS OF BREATH");
        Check(MenuCampaignProgress.ResumeMission == "GENESIS OF BREATH", "Continue resolves a saved available mission by name");
        PlayerPrefs.SetString(MenuCampaignProgress.ResumeKey, "REMOVED MISSION");
        Check(MenuCampaignProgress.ResumeMission == "PAPER TRAIL PROTOCOL", "A stale Continue save safely falls back to a loadable mission");
        Check(!MenuCampaignProgress.IsMission("Assets/ZDomain/Scenes/ZDOMAINMENU.unity") && !MenuCampaignProgress.IsMission("Assets/Scenes/Game_Menu.unity"), "Menu and alternate-domain scenes cannot overwrite campaign progress");
        foreach (var pair in new[] { ("Character", "Character"), ("Shop", "Shop"), ("Missions", "Missions"), ("Settings", "Settings"), ("Credits", "Credits") })
            yield return RoundTrip(pair.Item1, pair.Item2);
        Check(Mathf.Abs(PlayerPrefs.GetFloat("GraphicsQuality") - 2f) < .01f && Mathf.Abs(PlayerPrefs.GetFloat(SettingsPreferences.MusicKey) - .3f) < .01f,
            "Shared graphics and audio settings persist when returning Home");
        menu.OnAction("Character1"); yield return Wait(.7f);
        var selector = Get<CharacterSelector>(menu, "characters");
        Check(selector.nameText.text == selector.characters[1].name && selector.purchaseButton.activeSelf &&
            PlayerPrefs.GetInt("SelectedCharacterIndex") == 0 && CurrencyManager.Instance.CurrentCurrency == 3000,
            "A locked portrait opens its real purchase preview without equipping or spending currency");
        menu.OnAction("Back"); yield return Wait(.7f);
        var missions = Get<MissionSelector>(menu, "missions");
        menu.OnAction("Missions"); yield return Wait(.7f);
        Check(missions.missionList.SequenceEqual(new[] { "PAPER TRAIL PROTOCOL" }), "Fresh profiles can select the first mission without replaying non-mission scenes");
        missions.missionList.Clear(); missions.OnLeftButton(); missions.OnRightButton();
        Check(missions.CurrentMission == null, "Empty mission lists tolerate both arrow controls");
        missions.RefreshMissions(); menu.OnAction("Back"); yield return Wait(.7f);
        menu.OnAction("Challenges");
        Check(menu.CurrentPage == "Information" && !Get<CanvasGroup>(menu, "homeGroup").blocksRaycasts, "Challenge record opens a blocking brief over the home");
        Get<Button>(menu, "closeButton").onClick.Invoke();
        Check(menu.CurrentPage == "Home" && Get<CanvasGroup>(menu, "homeGroup").interactable, "Closing the brief restores home input");
        menu.OnAction("Shop"); menu.OnAction("Character"); yield return Wait(.7f);
        Check(menu.CurrentPage == "Shop", "Repeated menu presses cannot interleave page transitions");
        menu.OnAction("Back"); yield return Wait(.7f);
        Time.timeScale = 0f; yield return RoundTrip("Settings", "Settings"); Time.timeScale = 1f;
        var feedback = Get<RectTransform>(menu, "leftMenu").Find("NewGameButton").GetComponent<TacticalMenuFeedback>();
        feedback.OnPointerEnter(new PointerEventData(EventSystem.current)); yield return Wait(.3f);
        Check(feedback.transform.localScale.x > 1f, "Pointer focus animates the actual call-to-action");
        feedback.OnPointerDown(new PointerEventData(EventSystem.current) {button = PointerEventData.InputButton.Left}); yield return Wait(.3f);
        Check(feedback.transform.localScale.x < 1f, "Press feedback depresses the action without moving its layout anchor");
        feedback.OnPointerUp(new PointerEventData(EventSystem.current)); feedback.OnPointerExit(new PointerEventData(EventSystem.current));
        menu.ReducedMotion = true; yield return Wait(.3f);
        feedback.OnPointerEnter(new PointerEventData(EventSystem.current)); yield return Wait(.3f);
        Check(Mathf.Abs(feedback.transform.localScale.x - 1f) < .001f, "Reduced motion removes scale feedback");
        menu.ReducedMotion = false;
        menu.ReducedMotion = true;
        foreach (var size in new[] { new Vector2Int(1678,937), new Vector2Int(1280,720), new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1024,768), new Vector2Int(900,1600) })
        {
            SetRenderSize(size.x, size.y); yield return Wait(.3f);
            var scroll = Get<ScrollRect>(menu, "homeScroll");
            var content = Get<RectTransform>(menu, "homeContent");
            bool tall = (float)size.x / size.y < 1.15f;
            Check(scroll.vertical == tall && Inside(Get<RectTransform>(menu, "leftMenu"), content), size + " keeps the primary menu within the responsive content frame");
            Check(Inside(Get<RectTransform>(menu, "bottomCards"), content) && Inside(Get<RectTransform>(menu, "featuredMission"), content), size + " keeps cards and the featured mission inside the layout");
            if (size.x == 1678)
            {
                ReferenceBounds((RectTransform)Named("topLogo"), new Rect(65,124,568,193), "Logo");
                ReferenceBounds((RectTransform)Named("NewGameButton"), new Rect(60,329,620,97), "Primary action");
                ReferenceBounds((RectTransform)Named("CharacterSelect"), new Rect(40,784,694,115), "Character card");
                ReferenceBounds(Get<RectTransform>(menu, "featuredMission"), new Rect(1230,296,405,346), "Featured mission");
            }
            Capture(size.x + "x" + size.y);
            if (tall)
            {
                scroll.verticalNormalizedPosition = 0f; yield return Wait(.2f);
                Check(Inside(Get<RectTransform>(menu, "bottomCards"), scroll.viewport), size + " can scroll to every footer card");
                Capture(size.x + "x" + size.y + "-footer");
            }
        }
        menu.ReducedMotion = false;
        SetRenderSize(1280,720); yield return Wait(.2f);
        menu.OnAction("Settings"); yield return Wait(.7f); Capture("settings");
        menu.OnAction("Back"); yield return Wait(.7f);
        // Exercise the real Continue loader; a dummy build scene keeps the fixture lightweight.
        PlayerPrefs.SetString(MenuCampaignProgress.ResumeKey, "GENESIS OF BREATH");
        menu.OnAction("Continue"); menu.OnAction("NewGame");
        Check(menu.IsDeparting, "Deployment locks immediately against duplicate loads");
        yield return Wait(.7f);
        Check(SceneManager.GetActiveScene().name == "GENESIS OF BREATH", "Continue actually loads the saved mission through the deployment fade");
        Check(PlayerPrefs.GetString(MenuCampaignProgress.ResumeKey) == "GENESIS OF BREATH",
            "Entering a campaign scene records its name for Continue");
        fixture = Object.Instantiate(prefab); fixture.SetActive(true); yield return Wait(.5f);
        menu = fixture.GetComponentInChildren<NewMenuManager>(true);
        menu.OnAction("NewGame"); yield return Wait(.7f);
        Check(SceneManager.GetActiveScene().name == "PAPER TRAIL PROTOCOL",
            "New Game calls the existing Play handler and loads the first campaign mission");
        fixture = Object.Instantiate(prefab); fixture.SetActive(true); yield return Wait(.5f);
        menu = fixture.GetComponentInChildren<NewMenuManager>(true);
        menu.OnAction("FeaturedMission"); yield return Wait(.7f);
        Check(SceneManager.GetActiveScene().name == "PAPER TRAIL PROTOCOL",
            "Featured card deploys its authored mission rather than a different Continue save");
    }
}
