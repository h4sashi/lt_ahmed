using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cinemachine;
using LtAhmed.MissionFailedUI;
using LtAhmed.Progression;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The existing mission manager owns the terminal result; the imported view only presents it.
public partial class GameManager
{
    public const string MissionFailedResource = "LtAhmedMissionFailed";
    public const string MissionSnapshotResourceFolder = "MissionSnapshots";
    [Header("Mission failure presentation")]
    public MissionFailedController missionFailedPrefab;
    [Tooltip("Optional display name. Defaults to this mission scene's name, matching the pause menu.")]
    public string missionDisplayName;
    [Tooltip("Optional artwork override. Otherwise uses this scene's captured image from Resources/MissionSnapshots.")]
    public Sprite missionThumbnail;
    public bool MissionFailed { get; private set; }
    public bool MissionSucceeded { get; private set; }
    public bool MissionEnded => MissionFailed || MissionSucceeded;
    public MissionFailedController FailureView { get; private set; }

    public Sprite GetMissionThumbnail()
    {
        if (missionThumbnail == null)
            missionThumbnail = Resources.Load<Sprite>(MissionSnapshotResourceFolder + "/" + gameObject.scene.name);
        return missionThumbnail;
    }

    public static Sprite SnapshotForScene(Scene scene)
    {
        var manager = ForScene(scene);
        return manager != null ? manager.GetMissionThumbnail() :
            Resources.Load<Sprite>(MissionSnapshotResourceFolder + "/" + scene.name);
    }

    public static GameManager ForScene(Scene scene)
    {
        foreach (var manager in FindObjectsByType<GameManager>(FindObjectsSortMode.None))
            if (manager.gameObject.scene == scene) return manager;
        return null;
    }

    public static bool CanProgressInScene(Scene scene, bool allowCompleted = false)
    {
        var manager = ForScene(scene);
        if (manager != null && (manager.MissionFailed || (!allowCompleted && manager.MissionSucceeded))) return false;
        foreach (var health in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
            if (health.gameObject.scene == scene && (health.isDead || health.health <= 0f)) return false;
        return true;
    }

    void SetupMissionFailureUI()
    {
        if (FailureView != null) return;
        var prefab = missionFailedPrefab != null ? missionFailedPrefab.gameObject : Resources.Load<GameObject>(MissionFailedResource);
        if (prefab == null) return;
        var view = Instantiate(prefab);
        SceneManager.MoveGameObjectToScene(view, gameObject.scene);
        view.name = "Mission Failed UI";
        FailureView = view.GetComponent<MissionFailedController>();
        FailureView.useSceneManagerFallback = false;
        FailureView.onRetryRequested.AddListener(Restart);
        FailureView.AddLoadout(ChangeLoadout);
        FailureView.onMainMenuRequested.AddListener(MainMenu);
        foreach (var health in FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (health.gameObject.scene != gameObject.scene || health.gameOverUI == null) continue;
            var canvas = health.gameOverUI.GetComponentInParent<Canvas>(true);
            if (canvas == null) continue;
            canvas.enabled = false;
            if (canvas.TryGetComponent(out GraphicRaycaster raycaster)) raycaster.enabled = false;
        }
    }

    // Objective failures can use this entry point; detection by itself never calls it.
    public void FailMission(string reason) => TryFailMission(reason);

    public bool TryFailMission(string reason, string[] report = null, float presentationDelay = 0f)
    {
        if (MissionEnded) return false;
        BeginMissionAttempt();
        if (missionSession != null && !missionProgression.TryCommitFailure(missionSession)) return false;
        MissionFailed = true;
        var facts = new List<string>();
        if (report != null)
            foreach (string line in report)
                if (!string.IsNullOrWhiteSpace(line) && facts.Count < 3) facts.Add(line);
        foreach (var objective in FindObjectsByType<MissionObjective>(FindObjectsSortMode.None))
            if (objective.gameObject.scene == gameObject.scene && !objective.IsCompleted)
            {
                if (facts.Count < 3 && !facts.Contains("Objective incomplete")) facts.Add("Objective incomplete");
                break;
            }
        var data = new MissionFailedController.FailureData {
            missionName = string.IsNullOrWhiteSpace(missionDisplayName)
                ? Regex.Replace(gameObject.scene.name, @"\s+\d+$", "").ToUpperInvariant() : missionDisplayName,
            thumbnail = GetMissionThumbnail(),
            reason = reason,
            report = facts.ToArray()
        };
        SetupMissionFailureUI();
        StopMissionGameplay();
        StartCoroutine(PresentFailure(data, Mathf.Max(0f, presentationDelay)));
        return true;
    }

    void StopMissionGameplay()
    {
        foreach (var pause in FindObjectsByType<PauseScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (pause.gameObject.scene == gameObject.scene) pause.BlockForMissionEnd();

        foreach (var wheel in FindObjectsByType<TakedownRadialWheel>(FindObjectsSortMode.None))
            if (wheel.gameObject.scene == gameObject.scene) { wheel.Cancel(); wheel.enabled = false; }
        foreach (var player in FindObjectsByType<PlayerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (player.gameObject.scene != gameObject.scene) continue;
            // Release pause before disabling so OnDisable cancels active executions safely.
            player.EndMission();
            if (player.TryGetComponent(out NavMeshAgent navigation)) navigation.enabled = false;
            if (player.TryGetComponent(out CameraZoom zoom)) zoom.enabled = false;
            if (player.TryGetComponent(out PlayerHealth health))
            {
                HideHud(health.topContainer); HideHud(health.abilityUI);
                if (health.isDead && player.CharacterAnimator != null)
                    player.CharacterAnimator.SetBool("Death", true);
            }
        }
        foreach (var guard in FindObjectsByType<NPCController>(FindObjectsSortMode.None))
        {
            if (guard.gameObject.scene != gameObject.scene) continue;
            guard.SetInvestigationPaused(true);
            guard.enabled = false;
            if (guard.TryGetComponent(out NavMeshAgent navigation)) navigation.enabled = false;
            if (guard.TryGetComponent(out TriggerSound sound)) sound.enabled = false;
        }
        GuardAlertCoordinator.SetScenePaused(gameObject.scene, true);
        HideHud(topContainer); HideHud(minimapCanvas);
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.gameObject.scene != gameObject.scene ||
                ((FailureView != null && canvas.transform.IsChildOf(FailureView.transform)) ||
                 (CompletionView != null && canvas.transform.IsChildOf(CompletionView.transform)))) continue;
            // Disable the component too: delayed legacy events may reactivate its object.
            canvas.enabled = false;
            if (canvas.TryGetComponent(out GraphicRaycaster raycaster)) raycaster.enabled = false;
            HideHud(canvas.gameObject);
        }
        foreach (var dialogue in FindObjectsByType<DialogueManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (dialogue.gameObject.scene == gameObject.scene) dialogue.StopAllCoroutines();
        Camera camera = Camera.main;
        if (camera != null && camera.gameObject.scene == gameObject.scene)
        {
            // Release direct look control so Cinemachine can run the authored failure shot.
            if (camera.TryGetComponent(out PlayerCameraOrbit orbit)) orbit.enabled = false;
        }
    }

    void HideHud(GameObject hud)
    {
        if (hud != null && (FailureView == null || !FailureView.transform.IsChildOf(hud.transform)) &&
            (CompletionView == null || !CompletionView.transform.IsChildOf(hud.transform))) hud.SetActive(false);
    }

    IEnumerator PresentFailure(MissionFailedController.FailureData data, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        ActivateMissionFailureCamera();
        if (FailureView == null)
        {
            Debug.LogError("Missing shared Mission Failed prefab. Run Tools > Lt. Ahmed > Install Mission Failed UI.", this);
            yield break;
        }
        FailureView.Show(data);
    }

    void ActivateMissionFailureCamera()
    {
        foreach (var health in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
        {
            if (health.gameObject.scene != gameObject.scene || health.gameOverCam == null) continue;
            health.gameOverCam.SetActive(true);
            if (health.playerCam != null && health.playerCam != health.gameOverCam)
                health.playerCam.SetActive(false);

            if (health.gameOverCam.TryGetComponent(out CinemachineVirtualCameraBase failureCamera))
            {
                // Intro/execution shots may still be active if failure interrupts them.
                // Give the assigned failure shot precedence without changing its framing or blend.
                foreach (var other in FindObjectsByType<CinemachineVirtualCameraBase>(FindObjectsSortMode.None))
                    if (other != failureCamera && other.gameObject.scene == gameObject.scene &&
                        other.Priority >= failureCamera.Priority)
                        failureCamera.Priority = other.Priority + 1;
            }
            Camera camera = Camera.main;
            if (camera != null && camera.gameObject.scene == gameObject.scene &&
                camera.TryGetComponent(out CinemachineBrain brain))
            {
                brain.m_IgnoreTimeScale = true;
                brain.enabled = true;
            }
            return;
        }
    }

    bool NavigateAfterMission(string scene, bool skipLoadout = false)
    {
        if (navigationPending) return false;
        float previousScale = Time.timeScale;
        try
        {
            bool validationRetry = Application.isEditor && missionSession != null && missionSession.Mode == LaunchMode.Validation && scene == gameObject.scene.path;
            if (string.IsNullOrEmpty(scene) || (!Application.CanStreamedLevelBeLoaded(scene) && !(validationRetry && System.IO.File.Exists(scene))))
                throw new InvalidOperationException("Scene is unavailable: " + scene);
            if (scene != "Game_Menu" && !CampaignProgressionManager.CanLaunchScene(scene) &&
                !(Application.isEditor && missionSession != null && missionSession.Mode == LaunchMode.Validation && scene == gameObject.scene.path))
                throw new InvalidOperationException("Mission is locked or unavailable.");
            navigationPending = true;
            Time.timeScale = 1f;
            GuardAlertCoordinator.SetScenePaused(gameObject.scene, false);
#if UNITY_EDITOR
            if (validationRetry && skipLoadout) UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
            else
#endif
                if (skipLoadout || scene == "Game_Menu") SceneManager.LoadScene(scene);
                else
                {
                    Action cancelled = () => {
                        navigationPending = false;
                        Time.timeScale = previousScale;
                        if (MissionEnded) GuardAlertCoordinator.SetScenePaused(gameObject.scene, true);
                        FailureView?.NavigationFailed(""); CompletionView?.NavigationFailed("");
                    };
                    // A level opened directly in the editor may be locked or missing from the build list. Its gear screen still works.
                    if (validationRetry) SleepySailor.Economy.MissionLoadoutScreen.Show(scene, cancelled, true);
                    else CampaignProgressionManager.LaunchScene(scene, cancelled);
                }
            return true;
        }
        catch (Exception error)
        {
            navigationPending = false;
            Time.timeScale = previousScale;
            if (MissionEnded) GuardAlertCoordinator.SetScenePaused(gameObject.scene, true);
            if (FailureView != null) FailureView.NavigationFailed("Unable to load scene. Try again.");
            if (CompletionView != null) CompletionView.NavigationFailed("Unable to load scene. Try again.");
            Debug.LogException(error, this);
            return false;
        }
    }

    void OnDestroy()
    {
        missionProgression?.Abandon(missionSession);
        if (FailureView != null) Destroy(FailureView.gameObject);
        if (CompletionView != null) Destroy(CompletionView.gameObject);
    }
}
