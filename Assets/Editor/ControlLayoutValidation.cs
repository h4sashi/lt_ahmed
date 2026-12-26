using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using SixPathStudios.ControlsUI;
using SixPathStudios.PauseUI;
using SixPathStudios.SettingsUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ControlLayoutValidation
{
    const string Request = "Library/ControlLayout-Validate.request";
    const string Key = "ControlLayoutValidation";
    const string Report = "Logs/control-layout-validation.txt";
    static readonly StringBuilder report = new StringBuilder();
    static IEnumerator routine;
    static double deadline;
    static int checks;
    static double nextState;
    static ControlLayoutValidationDriver driver;
    static ControlLayoutValidation()
    {
        if (SessionState.GetBool(Key, false) && EditorApplication.isPlaying)
            EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key, false)) return;
            RestoreString(HudControlSettings.SaveKey);
            RestoreString("Campaign.ResumeScene");
            if (SessionState.GetBool(Key + ".movementExists", false))
                PlayerPrefs.SetInt(ControlsPreferences.MovementKey, SessionState.GetInt(Key + ".movement", 1));
            else PlayerPrefs.DeleteKey(ControlsPreferences.MovementKey);
            PlayerPrefs.Save();
            EditorSettings.unityRemoteDevice = SessionState.GetString(Key + ".remote", "None");
            PlayModeWindow.SetCustomRenderingResolution((uint)SessionState.GetInt(Key + ".width", 1920),
                (uint)SessionState.GetInt(Key + ".height", 1080), "Restored Game view");
            Application.runInBackground = PlayerSettings.runInBackground;
            SessionState.SetBool(Key, false);
            SessionState.SetBool(Key + ".finishing", false);
        };
    }
    static void BackupString(string name)
    {
        SessionState.SetBool(Key + name, PlayerPrefs.HasKey(name));
        SessionState.SetString(Key + name, PlayerPrefs.GetString(name, ""));
    }
    static void RestoreString(string name)
    {
        if (SessionState.GetBool(Key + name, false)) PlayerPrefs.SetString(name, SessionState.GetString(Key + name, ""));
        else PlayerPrefs.DeleteKey(name);
    }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.Exists(Request) && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete(Request);
            BackupString(HudControlSettings.SaveKey); BackupString("Campaign.ResumeScene");
            SessionState.SetBool(Key + ".movementExists", PlayerPrefs.HasKey(ControlsPreferences.MovementKey));
            SessionState.SetInt(Key + ".movement", PlayerPrefs.GetInt(ControlsPreferences.MovementKey, 1));
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            SessionState.SetInt(Key + ".width", (int)width); SessionState.SetInt(Key + ".height", (int)height);
            SessionState.SetString(Key + ".remote", EditorSettings.unityRemoteDevice);
            EditorSettings.unityRemoteDevice = "None";
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            PlayerPrefs.DeleteKey(HudControlSettings.SaveKey); PlayerPrefs.SetInt(ControlsPreferences.MovementKey, 1);
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".finishing", false);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false) || SessionState.GetBool(Key + ".finishing", false)) return;
        Application.runInBackground = true; EditorApplication.isPaused = false;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();
        EditorApplication.QueuePlayerLoopUpdate();
        foreach (var guard in Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None)) guard.enabled = false;
        if (routine == null)
        {
            report.Clear(); checks = 0; routine = Run(); deadline = EditorApplication.timeSinceStartup + 300;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            var host = new GameObject("Control layout validation driver");
            Object.DontDestroyOnLoad(host);
            driver = host.AddComponent<ControlLayoutValidationDriver>(); driver.run = Step;
        }
    }
    static void Step()
    {
        if (routine == null) return;
        if (EditorApplication.timeSinceStartup > nextState)
        {
            nextState = EditorApplication.timeSinceStartup + 1;
            Directory.CreateDirectory("Logs");
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            File.WriteAllText("Logs/control-layout-state.txt", "Screen=" + Screen.width + "x" + Screen.height +
                "; GameView=" + width + "x" + height + "; frame=" + Time.frameCount + "; checks=" + checks);
        }
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Validation timed out.");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }
    static void Finish(Exception error)
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, (error == null ? "PASS: " : "FAIL: ") + checks + " checks\n" + report + "\n" + error);
        routine = null; Time.timeScale = 1f; EditorApplication.isPlaying = false;
        SessionState.SetBool(Key + ".finishing", true);
        if (driver != null) { driver.run = null; Object.Destroy(driver.gameObject); }
    }
    static void Check(bool value, string message)
    {
        checks++; if (!value) throw new Exception(message);
        report.AppendLine("PASS: " + message);
    }
    static IEnumerable Frames(int count)
    {
        int until = Time.frameCount + count;
        while (Time.frameCount < until) yield return null;
    }
    static IEnumerator Run()
    {
        foreach (var tick in Frames(2)) yield return null;
        string mission = SceneManager.GetActiveScene().path;
        var pause = Object.FindFirstObjectByType<PauseScript>();
        if (pause == null)
        {
            var loading = SceneManager.LoadSceneAsync("Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity");
            while (!loading.isDone) yield return null;
            foreach (var tick in Frames(3)) yield return null;
            mission = SceneManager.GetActiveScene().path;
            pause = Object.FindFirstObjectByType<PauseScript>();
        }
        Check(pause != null, "A campaign mission is open.");
        var stick = Object.FindFirstObjectByType<PlayerJoystick>(FindObjectsInactive.Include);
        Check(stick != null, "The authored gameplay joystick is present, including intro-hidden HUDs.");
        var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var zoom = buttons.First(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(i =>
            button.onClick.GetPersistentTarget(i) is CameraZoom && button.onClick.GetPersistentMethodName(i) == "ExecuteZoom"));
        var stone = buttons.First(button => button.name == "StoneBtn");
        var targets = new[] { (RectTransform)stick.transform, (RectTransform)zoom.transform, (RectTransform)stone.transform };
        foreach (var target in targets)
            for (Transform parent = target; parent != null; parent = parent.parent) parent.gameObject.SetActive(true);
        foreach (var tick in Frames(3)) yield return null;
        Canvas.ForceUpdateCanvases();
        var originalScales = targets.Select(target => target.localScale).ToArray();
        var originalPositions = targets.Select(target => target.anchoredPosition).ToArray();
        var originals = targets.Select(HudControlLayout.ScreenBounds).ToArray();
        Check(Object.FindFirstObjectByType<HudControlLayout>() != null, "Gameplay installs the shared HUD layout binding.");
        pause.Pause(); yield return null;
        var view = Object.FindFirstObjectByType<PauseMenuView>();
        Check(view.IsVisible && Time.timeScale == 0, "The real pause menu opens while gameplay is stopped.");
        var homeControls = view.mainContent.transform.Find("Controls");
        Check(homeControls == null, "Controls is available only inside pause Settings.");
        var homeButtons = view.mainContent.GetComponentsInChildren<Button>();
        Check(homeButtons.Length == 4 && homeButtons.All(button =>
            homeButtons.Contains(button.navigation.selectOnUp as Button) &&
            homeButtons.Contains(button.navigation.selectOnDown as Button)),
            "The four pause-home buttons navigate without the removed Controls shortcut.");
        view.RequestSettings(); view.settingsView.tabs[1].button.onClick.Invoke();
        yield return null;
        var controls = view.settingsView.controlsView;
        var panel = controls.LayoutPanel;
        Check(panel != null && controls.IsVisible && view.settingsView.controlsContent.activeInHierarchy,
            "The Controls tab opens the HUD layout editor.");
        Check(controls.choices.All(choice => choice.button.gameObject.activeInHierarchy) && !panel.IsOpen, "Controls opens on the movement choice.");
        controls.layoutButton.onClick.Invoke(); yield return null;
        Check(panel.IsOpen && !controls.rows.activeSelf, "Adjust opens the button layout editor in its place.");
        Check(controls.FirstControl.gameObject.activeInHierarchy, "Directional navigation enters a visible layout selector.");
        Directory.CreateDirectory("Logs");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/controls-layout-initial.png"));
        for (int i = 0; i < targets.Length; i++)
        {
            panel.Select((HudControl)i);
            panel.SizeSlider.value = 1.4f;
            panel.HorizontalSlider.value = .25f + i * .25f;
            panel.VerticalSlider.value = .22f;
            foreach (var tick in Frames(2)) yield return null;
            Check(Vector3.Distance(targets[i].localScale, Vector3.Scale(originalScales[i], new Vector3(1.4f,1.4f,1))) < .001f,
                ((HudControl)i) + " resizes the real gameplay control; actual=" + targets[i].localScale +
                "; original=" + originalScales[i] + "; requested=" + HudControlSettings.Get((HudControl)i).scale +
                "; parent=" + targets[i].parent.lossyScale);
            Check(Vector2.Distance(HudControlLayout.ScreenBounds(targets[i]).center, originals[i].center) > 10,
                ((HudControl)i) + " repositions the real gameplay control.");
        }
        var point = panel.Preview.TransformPoint(panel.Preview.rect.min + panel.Preview.rect.size * new Vector2(.33f,.4f));
        panel.Drag(HudControl.Joystick, new PointerEventData(EventSystem.current) {
            pointerId = -1, position = RectTransformUtility.WorldToScreenPoint(null, point) });
        yield return null;
        Check(Vector2.Distance(HudControlSettings.Get(HudControl.Joystick).position, new Vector2(.33f,.4f)) < .02f,
            "Dragging the preview stores the selected control position.");
        foreach (var resolution in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "Controls layout validation");
            while (Screen.width != resolution.x || Screen.height != resolution.y) yield return null;
            foreach (var tick in Frames(3)) yield return null;
            foreach (var target in targets)
            {
                Rect bounds = HudControlLayout.ScreenBounds(target), safe = Screen.safeArea;
                Check(bounds.xMin >= safe.xMin - 2 && bounds.yMin >= safe.yMin - 2 &&
                    bounds.xMax <= safe.xMax + 2 && bounds.yMax <= safe.yMax + 2,
                    target.name + " stays in the safe area at " + resolution + "; bounds=" + bounds + "; safe=" + safe);
            }
            foreach (var label in panel.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Check(!label.isTextOverflowing, label.name + " fits at " + resolution);
            }
        }
        panel.Select(HudControl.Zoom);
        panel.ChangeScale(100); panel.ChangePosition(new Vector2(-4, 8));
        yield return null;
        Check(HudControlSettings.Get(HudControl.Zoom).scale == HudControlSettings.MaxScale,
            "Oversized scale values are bounded.");
        var zoomBounds = HudControlLayout.ScreenBounds((RectTransform)zoom.transform);
        Check(zoomBounds.xMin >= Screen.safeArea.xMin - 2 && zoomBounds.yMax <= Screen.safeArea.yMax + 2,
            "Edge placements keep the entire scaled button on-screen.");
        panel.ChangeScale(1.2f); panel.ChangePosition(new Vector2(.85f,.24f));
        HudControlSettings.Flush(true);
        Check(PlayerPrefs.GetString(HudControlSettings.SaveKey).Contains("positioned"), "HUD placement is serialized in player preferences.");
        PlayModeWindow.SetCustomRenderingResolution(1920,1080,"Controls preview");
        foreach (var tick in Frames(2)) yield return null;
        Capture(view.GetComponent<Canvas>(), "Logs/controls-layout-pause.png");
        pause.Resume(); foreach (var tick in Frames(2)) yield return null;
        // The fixture may begin before its briefing activates gameplay.
        var player = Object.FindFirstObjectByType<PlayerScript>(FindObjectsInactive.Include);
        player.gameObject.SetActive(true); player.enabled = true; player.SetClickToMove(false);
        for (Transform parent = stick.transform; parent != null; parent = parent.parent) parent.gameObject.SetActive(true);
        var eventData = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left };
        Rect stickBounds = HudControlLayout.ScreenBounds((RectTransform)stick.transform);
        Vector3 stickPosition = stick.transform.position;
        eventData.position = stickBounds.center; stick.OnPointerDown(eventData);
        eventData.position += Vector2.right * stickBounds.width; stick.OnDrag(eventData);
        Check(stick.Value.x > .9f && Vector3.Distance(stickPosition, stick.transform.position) < .01f,
            "The resized joystick moves the player input while its base stays at the saved position.");
        stick.OnPointerUp(eventData);
        Check(stick.Value == Vector2.zero, "Joystick release clears movement input.");
        var aim = stone.GetComponent<StoneThrowButton>();
        if (aim == null) aim = stone.gameObject.AddComponent<StoneThrowButton>();
        aim.Bind(player.Stones);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(StoneThrowButton).GetField("pointer", flags).SetValue(aim, (int?)-1);
        var stoneRect = (RectTransform)stone.transform;
        Vector2 press = RectTransformUtility.WorldToScreenPoint(null, stoneRect.TransformPoint(stoneRect.rect.center));
        typeof(StoneThrowButton).GetField("pressPosition", flags).SetValue(aim, press);
        eventData.position = RectTransformUtility.WorldToScreenPoint(null,
            stoneRect.TransformPoint(stoneRect.rect.center + Vector2.right * 45));
        aim.OnDrag(eventData);
        var aimValue = (Vector2)typeof(StoneThrowButton).GetField("value", flags).GetValue(aim);
        Check(Mathf.Abs(aimValue.x - .5f) < .01f, "The stone aiming gesture follows the resized button's local radius.");
        aim.OnCancel(new BaseEventData(EventSystem.current));
        pause.Pause(); yield return null;
        Check(!zoom.interactable || zoom.onClick.GetPersistentMethodName(0) == "ExecuteZoom", "Zoom retains its gameplay action binding.");
        view.RequestSettings(); view.settingsView.tabs[1].button.onClick.Invoke(); controls.ResetControls(); foreach (var tick in Frames(2)) yield return null;
        for (int i = 0; i < targets.Length; i++)
            Check(Vector3.Distance(targets[i].localScale, originalScales[i]) < .001f &&
                Vector2.Distance(targets[i].anchoredPosition, originalPositions[i]) < 3 &&
                !HudControlSettings.Get((HudControl)i).positioned,
                ((HudControl)i) + " reset restores authored size and position.");
        panel.Select(HudControl.Stone); panel.ChangeScale(1.3f); panel.ChangePosition(new Vector2(.74f,.3f));
        HudControlSettings.Flush(true);
        SceneManager.LoadScene("Game_Menu"); foreach (var tick in Frames(2)) yield return null;
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        Check(menu != null, "The layout survives a real transition to the main menu.");
        menu.OnAction("Settings");
        while (menu.IsTransitioning) yield return null;
        var settings = Object.FindObjectsByType<SettingsAudioView>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
        settings.tabs[1].button.onClick.Invoke(); yield return null;
        Check(settings.controlsView.IsVisible && settings.controlsView.LayoutPanel != null,
            "Main-menu Controls opens the same layout editor.");
        settings.controlsView.OpenLayout();
        settings.controlsView.LayoutPanel.Select(HudControl.Stone);
        Check(Mathf.Abs(settings.controlsView.LayoutPanel.SizeSlider.value - 1.3f) < .01f,
            "Main-menu controls load the saved stone-button scale.");
        Capture(settings.GetComponentInParent<Canvas>(), "Logs/controls-layout-main-menu.png");
        SceneManager.LoadScene(mission); foreach (var tick in Frames(3)) yield return null;
        stone = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(button => button.name == "StoneBtn");
        Check(Mathf.Abs(stone.transform.localScale.x / originalScales[2].x - 1.3f) < .01f,
            "A fresh mission applies the saved HUD layout.");
    }
    static void Capture(Canvas canvas, string path)
    {
        var camera = Camera.main;
        var mode = canvas.renderMode; var previousCamera = canvas.worldCamera; float plane = canvas.planeDistance;
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        var target = new RenderTexture(1920,1080,24);
        var image = new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
            canvas.planeDistance = Mathf.Max(1, camera.nearClipPlane + .1f);
            camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active = target; image.ReadPixels(new Rect(0,0,1920,1080),0,0); image.Apply();
            Directory.CreateDirectory("Logs"); File.WriteAllBytes(path,image.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = mode; canvas.worldCamera = previousCamera; canvas.planeDistance = plane;
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            Object.Destroy(target); Object.Destroy(image);
        }
    }
}
