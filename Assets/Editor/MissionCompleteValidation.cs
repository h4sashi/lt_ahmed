using LtAhmed.Progression;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.MissionCompleteUI;
using SixPathStudios.PauseUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MissionCompleteValidation
{
    const string Key = "MissionCompleteValidation";
    const string Request = "Library/MissionCompleteProgression-Validate.request";
    const string Report = "Logs/mission-complete-validation.txt";
    static readonly StringBuilder report = new StringBuilder();
    static IEnumerator routine;
    static ControlLayoutValidationDriver driver;
    static int checks;
    static double deadline;

    static MissionCompleteValidation()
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
            CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(), "lt-ahmed-" + Guid.NewGuid().ToString("N")), "MissionCompleteValidation");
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
        checks = 0; report.Clear(); routine = Run(); deadline = EditorApplication.timeSinceStartup + 540;
        var host = new GameObject("Mission completion validation"); Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<ControlLayoutValidationDriver>(); driver.run = Step;
    }
    static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Mission completion validation timed out.");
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
    static IEnumerator Run()
    {
        foreach (var tick in Frames(3)) yield return null;
        // Exercise the real shared view's save-error/retry contract without touching gameplay saves.
        var saveView = Object.Instantiate(Resources.Load<GameObject>(GameManager.MissionCompleteResource)).GetComponent<MissionCompleteController>();
        saveView.reducedMotion = true;
        int savedNotices = 0, saveRetries = 0;
        saveView.onCompleted.AddListener(() => savedNotices++);
        saveView.onRetrySaveRequested.AddListener(() => saveRetries++);
        var pendingResult = new MissionCompleteController.Result { attemptId = "ui-save-error", missionName = "TEST OPERATION", objective = "Verified objective", hasNextMission = false };
        saveView.ShowSaveError(pendingResult, "RESULT NOT SAVED — Injected disk failure");
        Check(saveView.next.interactable && !saveView.missionSelect.interactable && savedNotices == 0 && saveView.status.text.Contains("NOT SAVED"), "Save error offers retry without announcing a committed result.");
        saveView.Next(); saveView.Next();
        Check(saveRetries == 1, "Retry save accepts one navigation submission.");
        saveView.ShowSaveError(pendingResult, "RESULT NOT SAVED");
        Check(saveView.next.interactable, "A repeated save failure restores retry.");
        saveView.ConfirmSaved(pendingResult); saveView.ConfirmSaved(pendingResult);
        Check(savedNotices == 1 && saveView.next.interactable && !saveView.missionSelect.gameObject.activeSelf && saveView.next.GetComponentInChildren<TMP_Text>().text == "MISSIONS", "Save confirmation fires once and the final mission leads to Missions.");
        Object.Destroy(saveView.gameObject);
        var missions = MenuCampaignProgress.Missions();
        var loading = SceneManager.LoadSceneAsync(missions[0]); while (!loading.isDone) yield return null;
        foreach (var tick in Frames(4)) yield return null;
        var manager = GameManager.ForScene(SceneManager.GetActiveScene());
        foreach (var label in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Check(label.font != null && (BarlowTypographyFonts.IsCondensed(label.font.name) || BarlowTypographyFonts.IsIcon(label.font.name)),
                "Gameplay and pause/result UI use Barlow Condensed: " + label.name);
        Check(manager != null && manager.CompletionView != null, "A real campaign mission installs the imported completion screen.");
        var view = manager.CompletionView;
        Check(!view.IsShown && !view.overlay.blocksRaycasts, "Completion starts hidden without intercepting gameplay.");
        Check(!manager.missionCompleteCanvas.GetComponentInParent<Canvas>(true).enabled, "The old completion canvas cannot draw.");
        Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1, "The existing EventSystem is reused.");
        foreach (string path in MissionSnapshotSetup.MissionScenes())
            Check(Resources.Load<Sprite>(GameManager.MissionSnapshotResourceFolder + "/" + Path.GetFileNameWithoutExtension(path)) != null,
                "Shared snapshot resolves for " + Path.GetFileNameWithoutExtension(path));
        var expected = manager.GetMissionThumbnail();
        var scaler = view.GetComponent<CanvasScaler>();
        Check(scaler.referenceResolution == UICanvasScaling.ReferenceResolution && Mathf.Approximately(scaler.matchWidthOrHeight, .5f),
            "The imported UI uses the game's shared Canvas Scaler settings.");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Mission snapshots validation");
        while (Screen.width != 1920 || Screen.height != 1080) yield return null;
        var pause = Object.FindFirstObjectByType<PauseScript>(); pause.Pause();
        foreach (var tick in Frames(3)) yield return null;
        var pauseView = Object.FindFirstObjectByType<PauseMenuView>();
        Check(expected != null && !string.IsNullOrEmpty(pauseView.missionTitle.text), "Pause names the mission.");
        ScreenCapture.CaptureScreenshot("Logs/pause-mission-snapshot.png");
        foreach (var tick in Frames(2)) yield return null;
        pause.Resume(); foreach (var tick in Frames(2)) yield return null;
        var guard = Object.FindFirstObjectByType<NPCController>();
        typeof(NPCController).GetField("target", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .SetValue(guard, Object.FindFirstObjectByType<PlayerScript>().transform);
        guard.DetectedPlayer(true); guard.DetectedPlayer(true); guard.DetectedPlayer(false); guard.DetectedPlayer(true);
        int detections = Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(item => item.gameObject.scene == manager.gameObject.scene).Sum(item => item.PlayerDetectionCount);
        Check(guard.PlayerDetectionCount == 2, "Repeated sight updates count only new detection episodes.");
        guard.isDead = true;
        manager.totalCash = 75;
        int balance = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency : 0;
        int notifications = 0; view.onCompleted.AddListener(() => notifications++);
        foreach (var tick in CampaignProgressionTestSupport.Complete(manager)) yield return tick; Time.timeScale = 0;
        while (!view.overlay.interactable) yield return null;
        Check(manager.MissionSucceeded && !manager.MissionFailed && view.IsShown && notifications == 1, "One authoritative success opens the replacement with an unscaled fade.");
        Check(!string.IsNullOrEmpty(view.missionName.text), "Mission Complete names the mission.");
        var record = Object.FindObjectsByType<LtAhmed.Missions.MissionMasteryTracker>(FindObjectsSortMode.None).FirstOrDefault(item => item.gameObject.scene == manager.gameObject.scene);
        if (record == null) Check(view.eliminations.text == "—" && view.detections.text == "—" && view.elapsed.text == "—", "Statistics nobody recorded stay unavailable.");
        else
        {
            int seconds = Mathf.FloorToInt(record.ElapsedSeconds);
            Check(view.eliminations.text == record.Eliminations.ToString("N0") && view.detections.text == record.Detections.ToString("N0") && view.elapsed.text == $"{seconds / 60:00}:{seconds % 60:00}",
                "Mission Complete shows the statistics the mission recorded.");
        }
        Check(view.coins.text == "—" && view.xp.text == "—" && view.rewardStatus.text == "NO REWARDS AVAILABLE", "No unconfirmed pickup, coin or XP rewards are fabricated.");
        Check(CurrencyManager.Instance == null || balance == CurrencyManager.Instance.CurrentCurrency, "Showing completion never grants collected coins a second time.");
        Check(!Object.FindFirstObjectByType<PlayerScript>(FindObjectsInactive.Include).CanAcceptGameplayInput && !pause.enabled, "Mission success stops gameplay and closes pause controls.");
        manager.MissionComplete();
        Check(notifications == 1 && !manager.TryFailMission("Late failure"), "Duplicate success and late failure cannot replace the committed outcome.");
        Check(CampaignProgressionManager.Current.GetMissionState(manager.Session.MissionId) == MissionState.Completed, "Success records campaign completion.");
        foreach (var resolution in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "Mission complete validation");
            while (Screen.width != resolution.x || Screen.height != resolution.y) yield return null;
            foreach (var tick in Frames(3)) yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (var button in new[] { view.next, view.missionSelect, view.mainMenu })
            {
                var bounds = SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds((RectTransform)button.transform);
                Check(bounds.xMin >= -1 && bounds.yMin >= -1 && bounds.xMax <= Screen.width + 1 && bounds.yMax <= Screen.height + 1,
                    button.name + " stays on-screen at " + resolution);
            }
            foreach (var label in view.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Check(!label.isTextOverflowing, label.name + " fits at " + resolution);
            }
            ScreenCapture.CaptureScreenshot("Logs/mission-complete-" + resolution.x + ".png");
            foreach (var tick in Frames(2)) yield return null;
        }
        string next = manager.NextMissionScene();
        Check(next == missions[1] && view.next.interactable, "Continue resolves the next enabled campaign mission.");
        view.onNextRequested.RemoveAllListeners();
        int requests = 0; view.onNextRequested.AddListener(() => requests++);
        view.Next(); view.Next(); Check(requests == 1 && !view.next.interactable, "Navigation accepts only one request while loading.");
        view.NavigationFailed("Try again."); Check(view.next.interactable, "A failed navigation request can be retried.");
        view.onNextRequested.RemoveAllListeners(); view.onNextRequested.AddListener(manager.NextLevel);
        view.Next();
        while (Object.FindFirstObjectByType<SleepySailor.Economy.MissionLoadoutScreen>() == null) yield return null;
        foreach (var tick in Frames(5)) yield return null;
        Object.FindFirstObjectByType<SleepySailor.Economy.MissionLoadoutScreen>().GetComponentsInChildren<Button>().Single(button => button.name == "DEPLOY").onClick.Invoke();
        while (SceneManager.GetActiveScene().name != next || GameManager.ForScene(SceneManager.GetActiveScene()) == null) yield return null;
        foreach (var tick in Frames(4)) yield return null;
        manager = GameManager.ForScene(SceneManager.GetActiveScene());
        Check(!manager.MissionEnded && Time.timeScale == 1, "The actual Continue button starts the next attempt with normal time.");
        foreach (var tick in CampaignProgressionTestSupport.Complete(manager)) yield return tick;
        while (!manager.CompletionView.overlay.interactable) yield return null;
        manager.CompletionView.SelectMission();
        while (SceneManager.GetActiveScene().name != "Game_Menu") yield return null;
        foreach (var tick in Frames(4)) yield return null;
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        while (menu.IsTransitioning) yield return null;
        Check(menu.CurrentPage == "Missions", "Mission Select opens the real mission browser in Game_Menu.");
        CampaignProgressionTestSupport.UnlockThrough(missions.Last());
        loading = SceneManager.LoadSceneAsync(missions.Last()); while (!loading.isDone) yield return null;
        foreach (var tick in Frames(4)) yield return null;
        manager = GameManager.ForScene(SceneManager.GetActiveScene());
        foreach (var tick in CampaignProgressionTestSupport.Complete(manager)) yield return tick;
        while (!manager.CompletionView.overlay.interactable) yield return null;
        view = manager.CompletionView;
        Check(view.next.interactable && !view.missionSelect.gameObject.activeSelf && EventSystem.current.currentSelectedGameObject == view.next.gameObject,
            "After the final mission the main button leads to Missions.");
        view.MainMenu(); while (SceneManager.GetActiveScene().name != "Game_Menu") yield return null;
        foreach (var tick in Frames(4)) yield return null;
        Check(Object.FindFirstObjectByType<NewMenuManager>().CurrentPage == "Home", "Main Menu returns to the home screen.");
        loading = SceneManager.LoadSceneAsync(missions[0]); while (!loading.isDone) yield return null;
        foreach (var tick in Frames(4)) yield return null;
        manager = GameManager.ForScene(SceneManager.GetActiveScene());
        manager.TryFailMission("Validation failure"); manager.MissionComplete();
        while (!manager.FailureView.IsShown) yield return null;
        Check(manager.MissionFailed && !manager.MissionSucceeded && !manager.CompletionView.IsShown,
            "A committed failure still blocks the new completion screen.");
        Check(!string.IsNullOrEmpty(manager.FailureView.reason.text), "Mission Failed shows the reason.");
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
