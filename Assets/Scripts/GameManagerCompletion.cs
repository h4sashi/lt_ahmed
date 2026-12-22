using System;
using System.Text.RegularExpressions;
using LtAhmed.MissionCompleteUI;
using LtAhmed.Progression;
using LtAhmed.Missions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class GameManager
{
    public const string MissionCompleteResource = "LtAhmedMissionComplete";
    [Header("Mission completion presentation")]
    public MissionCompleteController missionCompletePrefab;
    [Tooltip("Actual required objective stages before the authored extraction trigger. Traversal-only missions use their trigger; the campus uses OfficeMissionFlow.")]
    public MissionObjective[] requiredObjectives = Array.Empty<MissionObjective>();
    public MissionFlowController authoredMission;
    public MissionCinematicController missionCinematic;
    public MissionMasteryTracker missionMastery;
    public bool CinematicBlocksGameplay => (missionCinematic != null && missionCinematic.IsBlockingGameplay) ||
        (authoredMission != null && ((authoredMission.closing != null && authoredMission.closing.IsPlaying) ||
        (authoredMission.interludes != null && System.Array.Exists(authoredMission.interludes, sequence => sequence != null && sequence.IsPlaying))));
    public MissionCompleteController CompletionView { get; private set; }
    public bool SuccessSaved { get; private set; }
    public MissionSession Session => missionSession;
    MissionSession missionSession;
    CampaignProgression missionProgression;
    MissionCompleteController.Result completionResult;
    MissionResult pendingMissionResult;
    bool completionAuthorized, navigationPending;
    float missionElapsedSeconds;
    string missionXPPlayerId;
    float nextXPViewRefresh;
    static bool openMissionSelection;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCompletionNavigation() => openMissionSelection = false;

    public static bool ConsumeMissionSelectionRequest()
    {
        bool requested = openMissionSelection;
        openMissionSelection = false;
        return requested;
    }

    void BeginMissionAttempt()
    {
        if (missionSession != null) return;
        var catalog = CampaignProgressionManager.Catalog;
        var mission = catalog != null ? catalog.ForScene(gameObject.scene.path) : null;
        missionProgression = CampaignProgressionManager.Current;
        missionSession = missionProgression.BeginAttempt(mission?.missionId ?? gameObject.scene.path, Application.isEditor);
        if (missionSession != null && missionSession.Mode != LaunchMode.Validation && missionProgression.ProfileScope.StartsWith("account:", StringComparison.Ordinal))
            missionXPPlayerId = PlayFabPlayerXPService.Ensure().PlayerId;
        if (missionSession == null) Debug.LogError(CampaignProgressionManager.Current.Error ?? "Unauthorized mission entry; progress cannot be granted.", this);
    }

    public bool RequiredObjectivesSatisfied()
    {
        if (authoredMission != null) return authoredMission.gameObject.scene == gameObject.scene && authoredMission.RequirementsSatisfied;
        foreach (var objective in requiredObjectives)
            if (objective == null || objective.gameObject.scene != gameObject.scene || !objective.IsCompleted) return false;
        return true;
    }

    public bool AuthorizeCompletionTrigger(ArrowTrigger trigger)
    {
        if (authoredMission != null) return false;
        if (MissionEnded || trigger == null || trigger.gameObject.scene != gameObject.scene || !trigger.isActiveAndEnabled || !RequiredObjectivesSatisfied()) return false;
        // Campus extraction cannot be bypassed through the retained legacy arrow.
        foreach (var office in FindObjectsByType<OfficeMissionFlow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (office.gameObject.scene == gameObject.scene) return false;
        completionAuthorized = true;
        return true;
    }

    public void CompleteOfficeExtraction(OfficeMissionFlow flow)
    {
        if (flow == null || flow.gameObject.scene != gameObject.scene || !flow.Completed || !flow.ExtractionReady) return;
        completionAuthorized = true;
        MissionComplete();
    }

    public void CompleteAuthoredMission(MissionFlowController flow)
    {
        if (flow == null || flow != authoredMission || flow.manager != this || flow.gameObject.scene != gameObject.scene ||
            !flow.CanAct || !flow.ExtractionReached || !flow.RequirementsSatisfied) return;
        completionAuthorized = true;
        MissionComplete();
    }

    void SetupMissionCompletionUI()
    {
        if (CompletionView != null) return;
        var prefab = missionCompletePrefab != null ? missionCompletePrefab.gameObject : Resources.Load<GameObject>(MissionCompleteResource);
        if (prefab == null) return;
        var instance = Instantiate(prefab);
        instance.name = "Mission Complete UI";
        SceneManager.MoveGameObjectToScene(instance, gameObject.scene);
        CompletionView = instance.GetComponent<MissionCompleteController>();
        CompletionView.onNextRequested.AddListener(NextLevel);
        CompletionView.onRetrySaveRequested.AddListener(RetryMissionSave);
        CompletionView.onMissionSelectRequested.AddListener(OpenMissionSelection);
        CompletionView.onMainMenuRequested.AddListener(MainMenu);
        if (missionCompleteCanvas != null)
        {
            var legacy = missionCompleteCanvas.GetComponentInParent<Canvas>(true);
            if (legacy != null)
            {
                legacy.enabled = false;
                if (legacy.TryGetComponent(out GraphicRaycaster raycaster)) raycaster.enabled = false;
            }
        }
    }

    public string NextMissionScene()
    {
        if (missionSession == null) return null;
        var service = CampaignProgressionManager.Current;
        var next = service.GetNextMission(missionSession.MissionId);
        return next != null && service.CanLaunch(next.missionId) ? next.SceneName : null;
    }

    void OpenMissionSelection()
    {
        if (!MissionSucceeded || (!SuccessSaved && missionSession?.Mode != LaunchMode.Validation)) return;
        openMissionSelection = true;
        if (!NavigateAfterMission("Game_Menu")) openMissionSelection = false;
    }

    void PresentMissionComplete()
    {
        BeginMissionAttempt();
        SetupMissionCompletionUI();
        string objectiveText = "All mission objectives completed.";
        if (authoredMission != null) objectiveText = authoredMission.ResultSummary;
        else if (requiredObjectives.Length > 0 && requiredObjectives[0] != null)
            objectiveText = Regex.Replace(requiredObjectives[0].Objectives ?? "", @"^\s*Objective\s*(?:\([^)]*\))?\s*:\s*", "", RegexOptions.IgnoreCase) + " Extraction completed.";
        var mission = CampaignProgressionManager.Catalog?.ForScene(gameObject.scene.path);
        var result = new MissionResult {
            attemptId = missionSession?.AttemptId,
            missionId = missionSession?.MissionId,
            completedUtc = DateTime.UtcNow.ToString("O"), objective = objectiveText
        };
        if (missionMastery != null) {
            result.eliminations = missionMastery.Eliminations;
            result.detections = missionMastery.Detections;
            result.elapsedSeconds = Mathf.FloorToInt(missionMastery.ElapsedSeconds);
            result.objective += "\n" + missionMastery.Debrief;
            objectiveText = result.objective;
        }
        if (!string.IsNullOrEmpty(missionXPPlayerId)) { result.xpPlayerId = missionXPPlayerId; result.xpPolicyVersion = 1; }
        completionResult = new MissionCompleteController.Result {
            attemptId = result.attemptId ?? Guid.NewGuid().ToString("N"),
            missionName = mission?.displayName ?? gameObject.scene.name,
            objective = objectiveText,
            eliminations = result.eliminations, detections = result.detections, elapsedSeconds = result.elapsedSeconds,
            thumbnail = mission != null ? mission.Thumbnail : GetMissionThumbnail(),
            rewardState = MissionCompleteController.RewardState.NotApplicable
        };
        pendingMissionResult = result;
        CommitMissionResult(result);
    }

    public void RetryMissionSave()
    {
        if (!MissionSucceeded || SuccessSaved || pendingMissionResult == null) return;
        CommitMissionResult(pendingMissionResult);
    }

    void CommitMissionResult(MissionResult result)
    {
        var service = CampaignProgressionManager.Current;
        var outcome = missionProgression != null && service.ProfileScope == missionProgression.ProfileScope
            ? missionProgression.TryCommitSuccess(missionSession, result) : CommitResult.Rejected;
        SuccessSaved = outcome == CommitResult.Committed || outcome == CommitResult.AlreadyCommitted;
        completionResult.hasNextMission = SuccessSaved && !string.IsNullOrEmpty(NextMissionScene());
        if (CompletionView == null)
        {
            Debug.LogError("Missing Mission Complete UI. Run Tools > Lt. Ahmed > Install Mission Complete UI.", this);
            return;
        }
        if (SuccessSaved)
        {
            completionResult.rewardState = string.IsNullOrEmpty(missionXPPlayerId)
                ? MissionCompleteController.RewardState.NotApplicable : MissionCompleteController.RewardState.Pending;
            if (!CompletionView.IsShown) CompletionView.Show(completionResult);
            else CompletionView.ConfirmSaved(completionResult);
            if (!string.IsNullOrEmpty(missionXPPlayerId)) PlayFabPlayerXPService.Ensure().RefreshRewards();
            RefreshCompletionXP();
            if (service.CampaignCompleted) CompletionView.SetStatus("CAMPAIGN COMPLETE — Replay operations from Missions.");
        }
        else if (outcome == CommitResult.ValidationOnly)
        {
            CompletionView.Show(completionResult);
            CompletionView.SetStatus("EDITOR VALIDATION — Progress is not saved.");
        }
        else CompletionView.ShowSaveError(completionResult, service.ProfileScope != missionProgression?.ProfileScope
            ? "PROFILE CHANGED — Return to the original profile to save."
            : "RESULT NOT SAVED — Retry save or return to Main Menu.");
        if (missionMastery != null && (SuccessSaved || outcome == CommitResult.ValidationOnly)) missionMastery.PresentDebrief(CompletionView);
    }

    void RefreshCompletionXP()
    {
        if (!SuccessSaved || CompletionView == null || string.IsNullOrEmpty(missionXPPlayerId) || Time.unscaledTime < nextXPViewRefresh) return;
        nextXPViewRefresh = Time.unscaledTime + .25f;
        var xp = PlayFabPlayerXPService.Instance;
        if (xp == null || xp.PlayerId != missionXPPlayerId)
        {
            CompletionView.UpdateRewards(missionSession.AttemptId, MissionCompleteController.RewardState.Unavailable, -1, -1);
            return;
        }
        var receipt = missionProgression.GetXPReceipt(missionSession.AttemptId);
        var state = receipt != null ? (receipt.confirmed ? MissionCompleteController.RewardState.Confirmed : MissionCompleteController.RewardState.Unavailable)
            : string.IsNullOrEmpty(xp.RewardError) ? MissionCompleteController.RewardState.Pending : MissionCompleteController.RewardState.Unavailable;
        CompletionView.UpdateRewards(missionSession.AttemptId, state, -1, receipt?.xpAwarded ?? -1);
    }
}
