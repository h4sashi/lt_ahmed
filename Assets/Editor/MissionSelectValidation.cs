using LtAhmed.Progression;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.MissionSelectUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MissionSelectValidation
{
    const string Key = "MissionSelectValidation";
    const string Request = "Library/MissionSelectProgression-Validate.request";
    const string Report = "Logs/mission-select-validation.txt";
    static readonly StringBuilder report = new StringBuilder();
    static IEnumerator routine;
    static ControlLayoutValidationDriver driver;
    static int checks;
    static double deadline;

    static MissionSelectValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key, false)) return;
            RestoreString(MenuCampaignProgress.ResumeKey);
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string name = "Level_" + i;
                if (SessionState.GetBool(Key + name, false)) PlayerPrefs.SetInt(name, SessionState.GetInt(Key + name + ".value", 0));
                else PlayerPrefs.DeleteKey(name);
            }
            PlayerPrefs.Save();
            CampaignProgressionManager.ClearValidationProfile();
            EditorSettings.unityRemoteDevice = SessionState.GetString(Key + ".remote", "None");
            PlayModeWindow.SetCustomRenderingResolution((uint)SessionState.GetInt(Key + ".width", 1920),
                (uint)SessionState.GetInt(Key + ".height", 1080), "Restored Game view");
            Application.runInBackground = PlayerSettings.runInBackground;
            SessionState.SetBool(Key, false);
        };
    }
    static void RestoreString(string name)
    {
        if (SessionState.GetBool(Key + name, false)) PlayerPrefs.SetString(name, SessionState.GetString(Key + name + ".value", ""));
        else PlayerPrefs.DeleteKey(name);
    }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.Exists(Request) && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete(Request);
            CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(), "lt-ahmed-" + Guid.NewGuid().ToString("N")), "MissionSelectValidation");
            SessionState.SetBool(Key + MenuCampaignProgress.ResumeKey, PlayerPrefs.HasKey(MenuCampaignProgress.ResumeKey));
            SessionState.SetString(Key + MenuCampaignProgress.ResumeKey + ".value", PlayerPrefs.GetString(MenuCampaignProgress.ResumeKey, ""));
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string name = "Level_" + i;
                SessionState.SetBool(Key + name, PlayerPrefs.HasKey(name));
                SessionState.SetInt(Key + name + ".value", PlayerPrefs.GetInt(name, 0));
            }
            SessionState.SetString(Key + ".remote", EditorSettings.unityRemoteDevice); EditorSettings.unityRemoteDevice = "None";
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            SessionState.SetInt(Key + ".width", (int)width); SessionState.SetInt(Key + ".height", (int)height);
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".finishing", false);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false) || SessionState.GetBool(Key + ".finishing", false)) return;
        Application.runInBackground = true; EditorApplication.isPaused = false;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();
        EditorApplication.QueuePlayerLoopUpdate();
        foreach (var guard in Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None)) guard.enabled = false;
        if (routine != null) return;
        checks = 0; report.Clear(); routine = Run(); deadline = EditorApplication.timeSinceStartup + 420;
        var host = new GameObject("Mission Select validation"); Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<ControlLayoutValidationDriver>(); driver.run = Step;
    }
    static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Mission Select validation timed out.");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }
    static void Check(bool success, string message)
    {
        checks++; if (!success) throw new Exception(message);
        report.AppendLine("PASS: " + message);
    }
    static IEnumerable Frames(int count)
    {
        int end = Time.frameCount + count;
        while (Time.frameCount < end) yield return null;
    }
    static void Click(Button button)
    {
        Check(button != null && button.IsActive() && button.IsInteractable(), button.name + " accepts input.");
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(null, button.transform.TransformPoint(((RectTransform)button.transform).rect.center)),
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
            button.name + " is reachable through the real UI raycaster.");
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }
    static IEnumerator Run()
    {
        foreach (var tick in Frames(3)) yield return null;
        // New isolated validation profile supplies fresh state without deleting player preferences.
        var missions = CampaignProgressionManager.Current.ReleaseMissions.Select(mission => mission.SceneName).ToList();
        var loading = SceneManager.LoadSceneAsync("Game_Menu"); while (!loading.isDone) yield return null;
        foreach (var tick in Frames(5)) yield return null;
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        Check(menu != null && menu.MissionScreen != null && menu.CurrentPage == "Home", "Game_Menu installs the replacement and starts at Home.");
        var screen = menu.MissionScreen; var view = screen.Controller;
        Check(!screen.gameObject.activeInHierarchy, "The mission browser starts hidden.");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Mission Select validation");
        while (Screen.width != 1920 || Screen.height != 1080) yield return null;
        foreach (var tick in Frames(3)) yield return null;
        var open = menu.RevampedHome.GetComponentsInChildren<Button>().Single(button => button.name == "Missions");
        Click(open);
        Check(menu.IsTransitioning, "The actual home Missions button immediately starts navigation.");
        while (menu.IsTransitioning) yield return null;
        foreach (var tick in Frames(3)) yield return null;
        Check(menu.CurrentPage == "Missions" && screen.gameObject.activeInHierarchy, "The imported carousel replaces the legacy Missions page.");
        Check(!Object.FindFirstObjectByType<MissionSelector>(FindObjectsInactive.Include).enabled, "The legacy swipe selector is disabled.");
        Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1, "The menu reuses one EventSystem.");
        var cards = view.content.GetComponentsInChildren<MissionCardView>().ToArray();
        Check(cards.Length == missions.Count, "Every released mission is in the carousel.");
        Check(view.SelectedId == CampaignProgressionManager.Catalog.ForScene(missions[0]).missionId && view.detail.state.text == "First clear, 50 XP" && view.detail.actionLabel.text == "DEPLOY" && view.detail.deploy.IsInteractable(), "A new save can deploy the first mission.");
        view.reducedMotion = true;
        for (int i = 1; i < cards.Length; i++)
        {
            view.Select(i);
            Check(view.detail.state.text == "Finish mission " + CampaignProgressionManager.Catalog.ForScene(missions[i - 1]).campaignOrder + " first" && !view.detail.deploy.gameObject.activeSelf, "Mission " + (i + 1) + " stays locked for a new save.");
        }
        view.Select(0); view.reducedMotion = false;
        for (int i = 0; i < cards.Length; i++)
            Check(cards[i].picture.Picture != null && cards[i].picture.Picture == Resources.Load<Sprite>(GameManager.MissionSnapshotResourceFolder + "/" + missions[i])?.texture,
                "Shared level snapshot: " + missions[i]);
        var scaler = view.GetComponent<CanvasScaler>();
        Check(scaler.referenceResolution == UICanvasScaling.ReferenceResolution && scaler.matchWidthOrHeight == .5f, "Mission Select uses the shared Canvas Scaler policy.");
        foreach (var resolution in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "Mission Select validation");
            while (Screen.width != resolution.x || Screen.height != resolution.y) yield return null;
            foreach (var tick in Frames(4)) yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (var rect in new[] { (RectTransform)view.back.transform, (RectTransform)cards[0].transform, (RectTransform)view.detail.deploy.transform, (RectTransform)view.next.transform })
            {
                var bounds = SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds(rect);
                Check(bounds.xMin >= -1 && bounds.yMin >= -1 && bounds.xMax <= Screen.width + 1 && bounds.yMax <= Screen.height + 1,
                    rect.name + " fits at " + resolution);
            }
            foreach (var label in view.detail.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate(); Check(!label.isTextOverflowing, label.name + " fits at " + resolution);
            }
            ScreenCapture.CaptureScreenshot("Logs/mission-select-" + resolution.x + ".png");
            foreach (var tick in Frames(2)) yield return null;
        }
        // Exercise the actual ScrollRect drag lifecycle and its unscaled snap.
        Time.timeScale = 0;
        var drag = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = new Vector2(Screen.width * .5f, Screen.height * .5f) };
        view.scroll.OnBeginDrag(drag);
        view.content.anchoredPosition = new Vector2(-view.stride * .7f, 0);
        view.scroll.OnEndDrag(drag);
        float until = Time.realtimeSinceStartup + .7f; while (Time.realtimeSinceStartup < until) yield return null;
        Check(view.SelectedId == CampaignProgressionManager.Catalog.ForScene(missions[1]).missionId && Mathf.Abs(view.content.anchoredPosition.x + view.stride) < 1, "Swiping snaps to the next card while time is paused.");
        Check(!view.detail.deploy.gameObject.activeSelf, "Selecting a locked card cannot deploy it.");
        view.reducedMotion = true; view.Select(0);
        Click(view.back); while (menu.IsTransitioning) yield return null;
        Check(menu.CurrentPage == "Home" && !screen.gameObject.activeInHierarchy, "Back returns to the interactive home screen.");
        Time.timeScale = 1;
        int firstIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + missions[0] + ".unity");
        CampaignProgressionTestSupport.UnlockThrough(missions[1]);
        Click(open); while (menu.IsTransitioning) yield return null;
        foreach (var tick in Frames(2)) yield return null;
        cards = view.content.GetComponentsInChildren<MissionCardView>();
        view.reducedMotion = true; view.Select(0);
        Check(view.detail.state.text == "Replay, 15 XP" && view.detail.actionLabel.text == "REPLAY", "A finished mission offers a replay.");
        view.Select(1);
        Check(view.detail.state.text == "First clear, 100 XP" && view.detail.actionLabel.text == "DEPLOY", "Saved completion enables replay and unlocks the next mission.");
        foreach (var tick in Frames(2)) yield return null;
        Click(view.detail.deploy);
        Check(menu.IsDeparting && !view.back.interactable && !view.scroll.horizontal, "Deploy locks navigation during the existing menu fade.");
        view.detail.deploy.onClick.Invoke();
        while (Object.FindFirstObjectByType<SleepySailor.Economy.MissionLoadoutScreen>() == null) yield return null;
        foreach (var tick in Frames(5)) yield return null;
        var gear = Object.FindObjectsByType<SleepySailor.Economy.MissionLoadoutScreen>(FindObjectsSortMode.None);
        Check(gear.Length == 1, "Pressing Deploy twice opens one Deploy screen.");
        Click(gear[0].GetComponentsInChildren<Button>().Single(button => button.name == "DEPLOY"));
        while (SceneManager.GetActiveScene().name != missions[1]) yield return null;
        foreach (var tick in Frames(5)) yield return null;
        Check(Time.timeScale == 1 && GameManager.ForScene(SceneManager.GetActiveScene()) != null, "Deploy loads the selected real mission with normal gameplay time.");
        var manager = GameManager.ForScene(SceneManager.GetActiveScene());
        foreach (var tick in CampaignProgressionTestSupport.Complete(manager)) yield return tick;
        while (!manager.CompletionView.overlay.interactable) yield return null;
        manager.CompletionView.SelectMission();
        while (SceneManager.GetActiveScene().name != "Game_Menu") yield return null;
        foreach (var tick in Frames(5)) yield return null;
        menu = Object.FindFirstObjectByType<NewMenuManager>(); while (menu.IsTransitioning) yield return null;
        Check(menu.CurrentPage == "Missions" && menu.MissionScreen.gameObject.activeInHierarchy, "Mission Complete's Mission Select action opens the imported browser too.");
        Check(menu.MissionScreen.Controller.SelectedId == CampaignProgressionManager.Current.GetContinueMission()?.missionId, "Returning from a mission focuses the campaign frontier.");
    }
    static void Finish(Exception error)
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, (error == null ? "PASS: " : "FAIL: ") + checks + " checks\n" + report + "\n" + error);
        if (driver != null) driver.run = null;
        routine = null; Time.timeScale = 1;
        SessionState.SetBool(Key + ".finishing", true);
        EditorApplication.isPlaying = false;
    }
}
