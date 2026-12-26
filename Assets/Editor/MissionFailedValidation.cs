using LtAhmed.Progression;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using LtAhmed.MissionFailedUI;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Copy into Assets/Editor temporarily, then create Library/MissionFailedProgression-Validate.request.
// Exercises the open mission, reloads that attempt, visits Game_Menu, and exits Play
// mode. The original editing scene and campaign resume preference return.
[InitializeOnLoad]
public static class MissionFailedValidation
{
    const string Request = "Library/MissionFailedProgression-Validate.request";
    const string Running = "MissionFailedValidation.Running";
    const string Resume = "Campaign.ResumeScene";
    static IEnumerator routine;
    static int assertions;
    static double deadline;
    static readonly StringBuilder report = new StringBuilder();

    static MissionFailedValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Running, false)) return;
            if (SessionState.GetBool(Running + ".HadResume", false))
                PlayerPrefs.SetString(Resume, SessionState.GetString(Running + ".Resume", ""));
            else PlayerPrefs.DeleteKey(Resume);
            PlayerPrefs.Save();
            CampaignProgressionManager.ClearValidationProfile();
            Application.runInBackground = PlayerSettings.runInBackground;
            SessionState.SetBool(Running, false);
        };
    }

    static void Check(bool value, string message)
    {
        assertions++;
        if (!value) throw new Exception(message);
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.Exists(Request) && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !SessionState.GetBool(Running, false))
        {
            File.Delete(Request);
            if (GameManager.ForScene(SceneManager.GetActiveScene()) == null)
            {
                File.WriteAllText("Logs/mission-failed-validation.txt", "FAIL: Open a gameplay scene before running this check.");
                return;
            }
            CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(), "lt-ahmed-failure-" + Guid.NewGuid().ToString("N")), "MissionFailedValidation");
            report.Clear(); assertions = 0;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            SessionState.SetBool(Running, true);
            SessionState.SetBool(Running + ".HadResume", PlayerPrefs.HasKey(Resume));
            SessionState.SetString(Running + ".Resume", PlayerPrefs.GetString(Resume, ""));
            EditorApplication.isPlaying = true;
            return;
        }
        if (!SessionState.GetBool(Running, false) || !EditorApplication.isPlaying) return;
        Application.runInBackground = true;
        EditorApplication.isPaused = false;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();
        EditorApplication.QueuePlayerLoopUpdate();
        // The harness injects damage itself; background AI must not kill the
        // operative while the Editor is compiling shaders or preparing captures.
        foreach (var guard in Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None)) guard.enabled = false;
        if (routine == null)
        {
            var ready = GameManager.ForScene(SceneManager.GetActiveScene());
            if (ready == null || ready.FailureView == null) return;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(), "lt-ahmed-failure-" + Guid.NewGuid().ToString("N")), "MissionFailedValidation");
            report.Clear(); assertions = 0;
            routine = PlayChecks(); deadline = EditorApplication.timeSinceStartup + 420;
        }
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Play checks timed out.");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }

    static void Finish(Exception error)
    {
        string text = (error == null ? "PASS: " : "FAIL: ") + assertions + " assertions\n" + report + "\n" + error;
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/mission-failed-validation.txt", text);
        Debug.Log(text); routine = null;
        Time.timeScale = 1f;
        EditorApplication.isPlaying = false;
    }

    static IEnumerator Wait(float seconds)
    {
        double until = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < until) yield return null;
    }

    static IEnumerator WaitUntil(Func<bool> ready, string description)
    {
        double until = EditorApplication.timeSinceStartup + 30;
        int startFrame = Time.frameCount;
        while (!ready())
        {
            if (EditorApplication.timeSinceStartup > until)
                throw new Exception("Timed out: " + description + "; rendered frames=" + (Time.frameCount - startFrame));
            yield return null;
        }
    }

    static IEnumerator PlayChecks()
    {
        string path = SceneManager.GetActiveScene().path;
        var manager = GameManager.ForScene(SceneManager.GetActiveScene());
        var health = Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None)
            .First(item => item.gameObject.scene == manager.gameObject.scene);
        var player = health.GetComponent<PlayerScript>();
        var view = manager.FailureView;
        Check(view != null && !view.IsShown && !view.overlay.blocksRaycasts,
            "Shared overlay starts hidden; scene=" + path + "; health=" + health.health +
            "; view=" + view + "; shown=" + (view != null && view.IsShown));
        Check(health.gameOverUI == null || !health.gameOverUI.GetComponentInParent<Canvas>(true).enabled,
            "Legacy Mission Failed canvas cannot draw.");
        Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1, "Existing EventSystem is reused.");
        report.AppendLine("Scene: " + path + "; model: " + player.CharacterAnimator.name);
        foreach (string mission in MissionSnapshotSetup.MissionScenes())
        {
            string resource = GameManager.MissionSnapshotResourceFolder + "/" + Path.GetFileNameWithoutExtension(mission);
            var snapshot = Resources.Load<Sprite>(resource);
            Check(snapshot != null && snapshot.rect.width >= 1024 && snapshot.rect.height >= 432 &&
                snapshot.texture.mipmapCount == 1, "A level snapshot is packaged for " + mission);
        }
        report.AppendLine("Snapshot checks: all gameplay scenes resolve their own sprite of at least 1024x432 without mipmaps; the pages crop it to fit.");

        // A standalone view exercises presentation without resetting a dead mission.
        var testView = Object.Instantiate(Resources.Load<GameObject>(GameManager.MissionFailedResource)).GetComponent<MissionFailedController>();
        testView.reducedMotion = true;
        int retryRequests = 0, menuRequests = 0;
        testView.onRetryRequested.AddListener(() => retryRequests++);
        testView.onMainMenuRequested.AddListener(() => menuRequests++);
        Time.timeScale = 0;
        Check(testView.Show(new MissionFailedController.FailureData {
            missionName = "A VERY LONG LOCALIZED OPERATION NAME", reason = "Objective was not completed.",
            report = new[] { "Confirmed failure", "", "" }
        }), "Reduced-motion overlay opens while time is paused.");
        Check(testView.reason.text == "Objective was not completed.", "The reason comes from the mission.");
        Check(testView.GetComponentsInChildren<Button>(true).Length == 3, "Only Retry, Change Loadout and Main Menu actions exist.");
        testView.Retry(); testView.Retry(); testView.MainMenu();
        Check(retryRequests == 1 && menuRequests == 0 && !testView.retry.interactable && !testView.mainMenu.interactable,
            "Rapid submissions dispatch only one request and disable both actions.");
        testView.NavigationFailed("Rejected request");
        Check(testView.retry.interactable && testView.mainMenu.interactable && testView.status.text == "Rejected request",
            "A failed transition restores both actions.");
        testView.MainMenu(); testView.MainMenu();
        Check(menuRequests == 1, "Main menu submissions are also deduplicated.");
        testView.ResetOverlay();
        Check(!testView.IsShown && !testView.overlay.blocksRaycasts, "Explicit presentation reset removes its input blocker.");
        Object.Destroy(testView.gameObject); Time.timeScale = 1;
        yield return null;

        // Nothing can hurt the player while a mission's opening plays.
        while (manager.CinematicBlocksGameplay) yield return null;
        health.TakeDamage(1);
        Check(!manager.MissionEnded && !view.IsShown, "Nonterminal damage does not show Mission Failed.");
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/mission-failed-before.png"));
        var wait = Wait(.2f); while (wait.MoveNext()) yield return null;
        var pause = Object.FindObjectsByType<PauseScript>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(item => item.gameObject.scene == manager.gameObject.scene);
        if (pause != null) pause.Pause();
        Camera camera = Camera.main;
        bool legacyCameraActive = health.gameOverCam != null && health.gameOverCam.activeSelf;
        int failures = 0; view.onFailure.AddListener(() => failures++);
        health.TakeDamage(10000);
        Check(health.isDead && manager.MissionFailed && !player.enabled, "Lethal damage commits one terminal failure and stops input.");
        Check(!view.IsShown, "The death presentation runs before the overlay opens.");
        Check(health.gameOverCam != null && health.gameOverCam.activeSelf == legacyCameraActive,
            "The assigned failure camera waits for the authored death delay.");
        Check(!manager.TryFailMission("Duplicate"), "Repeated terminal events are ignored.");
        manager.MissionComplete();
        Check(!manager.MissionSucceeded, "Victory cannot overwrite a committed failure.");
        foreach (var objective in Object.FindObjectsByType<MissionObjective>(FindObjectsSortMode.None))
        {
            if (objective.gameObject.scene != manager.gameObject.scene || objective.IsCompleted) continue;
            objective.TaskComplete(); Check(!objective.IsCompleted, "Failed missions cannot advance objective callbacks.");
        }
        health.UpdateHealth(10000);
        Check(health.isDead && health.health <= 0, "A terminally dead player cannot be healed back into gameplay.");
        wait = Wait(Mathf.Max(.01f, health.timer - .05f)); while (wait.MoveNext()) yield return null;
        Time.timeScale = 0;
        wait = WaitUntil(() => view.IsShown && view.overlay.interactable, "Unscaled failure fade");
        while (wait.MoveNext()) yield return null;
        Check(view.IsShown && view.overlay.alpha > .99f && view.overlay.interactable && failures == 1,
            "Death overlay fades exactly once using unscaled time; shown=" + view.IsShown +
            "; alpha=" + view.overlay.alpha + "; failures=" + failures);
        camera = Camera.main;
        var brain = camera.GetComponent<CinemachineBrain>();
        var failureCamera = health.gameOverCam.GetComponent<CinemachineVirtualCameraBase>();
        Check(health.gameOverCam.activeInHierarchy && (health.playerCam == null || !health.playerCam.activeSelf),
            "The assigned failure camera activates and the player camera releases control.");
        Check(brain != null && brain.enabled && brain.m_IgnoreTimeScale && brain.IsLive(failureCamera),
            "Cinemachine drives the authored failure shot even while time is paused.");
        Check(!camera.TryGetComponent<PlayerCameraOrbit>(out var orbit) || !orbit.enabled,
            "Direct camera gestures cannot take control away from the failure shot.");
        wait = WaitUntil(() => ReferenceEquals(brain.ActiveVirtualCamera, failureCamera) && !brain.IsBlending,
            "Unscaled failure-camera blend"); while (wait.MoveNext()) yield return null;
        Check(ReferenceEquals(brain.ActiveVirtualCamera, failureCamera) && !brain.IsBlending &&
            Vector3.Distance(camera.transform.position, failureCamera.State.FinalPosition) < .02f &&
            Quaternion.Angle(camera.transform.rotation, failureCamera.State.FinalOrientation) < .2f,
            "The authored failure camera transition finishes while time is paused.");
        report.AppendLine("Camera checks: authored death delay, assigned failure shot, interrupted intro priority, unscaled Cinemachine blend, direct look disabled.");
        if (pause != null) { pause.Pause(); pause.Resume(); Check(!pause.isPaused && !player.enabled, "Pause cannot stack or resume a failed attempt."); }
        Check(!view.useSceneManagerFallback && !string.IsNullOrEmpty(view.reason.text), "Mission data and existing navigation are bound.");
        var finished = manager.CompletionView;
        Check(finished == null || (!finished.IsShown && finished.overlay.alpha == 0 && !finished.overlay.blocksRaycasts), "The waiting Mission Complete page stays invisible and blocks nothing after failure.");
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (canvas.gameObject.scene == manager.gameObject.scene && !canvas.transform.IsChildOf(view.transform) && (finished == null || !canvas.transform.IsChildOf(finished.transform)))
                Check(!canvas.enabled, "Legacy HUD and delayed briefing canvases stay disabled after failure: " + canvas.name);
        player.enabled = true;
        Check(!player.CanAcceptGameplayInput, "Legacy events cannot restore player control after a terminal result.");
        player.enabled = false;
        Time.timeScale = 1;
        float settledAt = Time.time + Mathf.Max(.1f, health.timer);
        wait = WaitUntil(() => Time.time >= settledAt, "Death animation settles before capture");
        while (wait.MoveNext()) yield return null;

        foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            CaptureLayout(view, camera, size);
        }
        report.AppendLine("View checks: two actions, missing art, unscaled fade, reduced motion, duplicate events, navigation recovery, 16:9/19.5:9/4:3 bounds.");

        var previousManager = manager;
        view.Retry();
        wait = WaitUntil(() => {
            var fresh = GameManager.ForScene(SceneManager.GetActiveScene());
            return fresh != null && fresh != previousManager && fresh.FailureView != null;
        },
            "Fresh mission setup after Retry"); while (wait.MoveNext()) yield return null;
        manager = GameManager.ForScene(SceneManager.GetActiveScene());
        Check(SceneManager.GetActiveScene().path == path && manager != null && !manager.MissionEnded &&
            manager.FailureView != null && !manager.FailureView.IsShown && Time.timeScale == 1,
            "Retry uses the real route, reloads a fresh attempt, and restores time.");
        health = Object.FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None).First(item => item.gameObject.scene == manager.gameObject.scene);
        Check(!health.isDead && health.health > 0, "Retry restores a living operative.");
        Check(!health.gameOverCam.activeSelf && Camera.main.GetComponent<CinemachineBrain>().m_IgnoreTimeScale == false,
            "Retry resets the failure camera and restores the authored camera timing.");
        Check(manager.TryFailMission("Objective failed.", new[] { "Objective failed" }), "Objective-driven failure uses the same authoritative route.");
        wait = WaitUntil(() => manager.FailureView.overlay.interactable, "Objective failure fade");
        while (wait.MoveNext()) yield return null;
        Check(manager.FailureView.IsShown && !health.isDead && !health.GetComponent<PlayerScript>().enabled,
            "Objective failure stops gameplay without inventing a player death.");
        Check(health.gameOverCam.activeInHierarchy && Camera.main.GetComponent<CinemachineBrain>().IsLive(
            health.gameOverCam.GetComponent<CinemachineVirtualCameraBase>()),
            "Objective failure also activates the scene's assigned failure camera.");
        var stoppedPlayer = health.GetComponent<PlayerScript>();
        stoppedPlayer.enabled = true;
        Check(!stoppedPlayer.CanAcceptGameplayInput, "A late event cannot restore controls after objective failure.");
        stoppedPlayer.enabled = false;
        manager.FailureView.MainMenu();
        wait = WaitUntil(() => SceneManager.GetActiveScene().name == "Game_Menu", "Main Menu scene load");
        while (wait.MoveNext()) yield return null;
        Check(SceneManager.GetActiveScene().name == "Game_Menu" && Time.timeScale == 1 &&
            Object.FindFirstObjectByType<MissionFailedController>() == null, "Main Menu uses the existing route without a stale overlay.");
        var completedObject = new GameObject("Completed mission state check");
        completedObject.SetActive(false);
        var completed = completedObject.AddComponent<GameManager>();
        completed.MissionComplete();
        Check(!completed.MissionSucceeded,
            "An unknown menu scene cannot manufacture an authorized campaign victory.");
        Object.Destroy(completedObject);
        report.AppendLine("Gameplay checks: lethal damage while paused, delayed death, objective gate, victory race, duplicate failure, actual retry and main menu.");
    }
    static void CaptureLayout(MissionFailedController view, Camera camera, Vector2Int size)
    {
        var canvas = view.GetComponent<Canvas>();
        var mode = canvas.renderMode;
        var worldCamera = canvas.worldCamera;
        float plane = canvas.planeDistance;
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = new RenderTexture(size.x, size.y, 24);
        var texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        try
        {
            // Deterministic render sizes are independent of the selected Editor tab.
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = Mathf.Max(1, camera.nearClipPlane + .1f);
            Canvas.ForceUpdateCanvases();
            view.GetComponentInChildren<SleepySailor.ColdStateUI.ColdFrame>().Fit();
            camera.Render();
            foreach (var button in new[] { view.retry, view.loadout, view.mainMenu })
            {
                var corners = new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                    Check(point.x >= -1 && point.y >= -1 && point.x <= size.x + 1 && point.y <= size.y + 1,
                        "Action stays inside " + size + "; corner=" + point);
                }
            }
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0,0,size.x,size.y),0,0);texture.Apply();
            File.WriteAllBytes("Logs/mission-failed-" + size.x + "x" + size.y + ".png", texture.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = mode; canvas.worldCamera = worldCamera; canvas.planeDistance = plane;
            camera.targetTexture = previousTarget; RenderTexture.active = previousActive;
            Object.Destroy(texture); Object.Destroy(target);
        }
    }
}
