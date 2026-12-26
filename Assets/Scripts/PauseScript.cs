using System.Collections;
using UnityEngine;
using Cinemachine;
using UnityEngine.AI;
using TMPro;
using UnityEngine.SceneManagement;
using SixPathStudios.PauseUI;
using System.Text.RegularExpressions;
using System.Collections.Generic;

public class PauseScript : MonoBehaviour
{
    public bool isPaused = false;

    public GameObject pauseCam;
    public GameObject playerCamera;
    public GameObject pauseCanvas;
    public GameObject topContainer;
    public GameObject minimapCanvas;
    [SerializeField] private GameObject[] Enemies;
    public TextMeshProUGUI levelName;

    [Header("Shared pause menu")]
    public PauseMenuView pauseMenuPrefab;


    private bool wasPaused = false;
    private bool missionEnded;
    public const string IS_OPEN = "isOpen";

    private CinemachineBrain cinemachineBrain;
    private float transitionDuration;
    private PauseMenuView pauseView;
    private readonly Dictionary<Behaviour, bool> suspended = new Dictionary<Behaviour, bool>();
    private bool topWasActive, minimapWasActive;
    private float previousTimeScale = 1f;

    void Start()
    {
        // Get the CinemachineBrain component and transition duration
        cinemachineBrain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        transitionDuration = cinemachineBrain != null ? cinemachineBrain.m_DefaultBlend.m_Time : 0f;
        if (levelName != null) levelName.text = gameObject.scene.name;
        SetupPauseMenu();
    }

    private void SetupPauseMenu()
    {
        SleepySailor.ColdStateUI.ColdHud.For(gameObject.scene); // First, so its positions become the defaults.
        SixPathStudios.ControlsUI.HudControlLayout.Install(gameObject);
        if (pauseView != null) return;
        var prefab = pauseMenuPrefab != null ? pauseMenuPrefab.gameObject : Resources.Load<GameObject>("LtAhmedPauseMenu");
        if (prefab == null) return;
        pauseView = Instantiate(prefab).GetComponent<PauseMenuView>();
        pauseView.name = "LtAhmed Pause Menu";
        SceneManager.MoveGameObjectToScene(pauseView.gameObject, gameObject.scene);
        pauseView.resumeRequested.AddListener(Resume);
        pauseView.restartMissionRequested.AddListener(Restart);
        pauseView.mainMenuRequested.AddListener(MainMenu);
        // Retain the old hierarchy and its scene references while replacing its presentation.
        if (pauseCanvas != null)
        {
            Canvas legacy = pauseCanvas.GetComponentInParent<Canvas>(true);
            if (legacy != null)
            {
                legacy.enabled = false;
                if (legacy.TryGetComponent(out UnityEngine.UI.GraphicRaycaster raycaster)) raycaster.enabled = false;
            }
        }
        RefreshMission();
    }

    private void RefreshMission()
    {
        if (pauseView == null) return;
        string title = Regex.Replace(gameObject.scene.name, @"\s+\d+$", "").ToUpperInvariant();
        string objective = pauseView.objective != null ? pauseView.objective.text : string.Empty;
        foreach (var mission in FindObjectsByType<MissionObjective>(FindObjectsSortMode.None))
        {
            if (mission.gameObject.scene != gameObject.scene || !mission.isActiveAndEnabled || string.IsNullOrWhiteSpace(mission.Objectives)) continue;
            objective = Regex.Replace(mission.Objectives, @"^\s*Objective\s*(?:\([^)]*\))?\s*:\s*", "", RegexOptions.IgnoreCase);
            break;
        }
        var manager = GameManager.ForScene(gameObject.scene);
        // Authored missions know which order the player is on; an optional one must not stand in for it.
        var flow = manager != null ? manager.authoredMission : null;
        if (flow != null)
        {
            MissionObjective order = flow.RequirementsSatisfied ? flow.extractionBriefing : null;
            if (order == null)
                foreach (var stage in flow.stages)
                    if (stage.required && stage.presentation != null && flow.State(stage.objectiveId) == LtAhmed.Missions.ObjectiveState.Active) { order = stage.presentation; break; }
            if (order != null && !string.IsNullOrWhiteSpace(order.Objectives)) objective = order.Objectives;
        }
        if (manager != null && !string.IsNullOrWhiteSpace(manager.missionDisplayName)) title = manager.missionDisplayName;
        pauseView.SetMission(title, objective, GameManager.SnapshotForScene(gameObject.scene));
    }

    private void SetMenuVisible(bool visible)
    {
        if (pauseView != null)
        {
            pauseView.SetVisible(visible);
            if (visible) pauseView.FocusResume();
        }
        else if (pauseCanvas != null && pauseCanvas.TryGetComponent(out Animator animator))
            animator.SetBool(IS_OPEN, visible);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !TacticalMapView.BlocksPauseInput(gameObject.scene))
        {
            if (isPaused && pauseView != null && pauseView.IsSubmenuOpen) pauseView.CloseSubmenu();
            else if (isPaused) Resume();
            else Pause();
        }
        if (isPaused && !wasPaused)
        {
            StartCoroutine(StartPause(transitionDuration));
            wasPaused = true;
        }
        else if (!isPaused && wasPaused)
        {
            StartCoroutine(ResumePause(transitionDuration));
            wasPaused = false;
        }
    }

    public void Resume()
    {
        if (missionEnded) return;
        isPaused = false;
        if (!wasPaused) return;
        wasPaused = false;
        StartCoroutine(ResumePause(transitionDuration));
    }

    public void Pause()
    {
        if (missionEnded) return;
        // Some campaign scenes have this component disabled in their saved setup.
        enabled = true;
        SetupPauseMenu();
        isPaused = true;
        if (wasPaused) return;
        wasPaused = true;
        StartCoroutine(StartPause(transitionDuration));
    }

    IEnumerator StartPause(float t)
    {
        if (pauseView != null)
        {
            PauseWithBlur();
            yield break;
        }
        GuardAlertCoordinator.SetScenePaused(gameObject.scene, true);
        PlayerScript playerScript = FindObjectOfType<PlayerScript>();
        playerScript.SetCombatPaused(true);
        playerScript.enabled = false;
        playerScript.GetComponent<NavMeshAgent>().enabled = false;

        RefreshMission();
        SetMenuVisible(true);
        pauseCam.gameObject.SetActive(true);
        playerCamera.gameObject.SetActive(false);
        topContainer.SetActive(false);
        minimapCanvas.SetActive(false);
        Enemies = GameObject.FindGameObjectsWithTag("Enemy");

        foreach (var enemy in Enemies)
        {
            enemy.GetComponent<NPCController>().SetInvestigationPaused(true);
            enemy.GetComponent<NavMeshAgent>().enabled = false;
            enemy.GetComponent<NPCController>().enabled = false;
            enemy.GetComponent<TriggerSound>().enabled = false;
        }

        yield return new WaitForSecondsRealtime(t);

        if (isPaused) Time.timeScale = 0;
        //  AdsManager.Instance.ShowInterstitial();
    }

    IEnumerator ResumePause(float t)
    {
        if (pauseView != null)
        {
            ResumeFromBlur();
            yield break;
        }
        Time.timeScale = 1f;
        GuardAlertCoordinator.SetScenePaused(gameObject.scene, false);

        PlayerScript playerScript = FindObjectOfType<PlayerScript>();
        playerScript.enabled = true;
        playerScript.GetComponent<NavMeshAgent>().enabled = true;

        SetMenuVisible(false);
        pauseCam.gameObject.SetActive(false);
        playerCamera.gameObject.SetActive(true);
        minimapCanvas.SetActive(true);

        topContainer.SetActive(true);
        Enemies = GameObject.FindGameObjectsWithTag("Enemy");

        foreach (var enemy in Enemies)
        {
            enemy.GetComponent<NavMeshAgent>().enabled = true;
            enemy.GetComponent<NPCController>().enabled = true;
            enemy.GetComponent<NPCController>().SetInvestigationPaused(false);
            enemy.GetComponent<TriggerSound>().enabled = true;
        }

        playerScript.SetCombatPaused(false);

        yield return new WaitForSecondsRealtime(t);

        // pauseCanvas.SetActive(false);
    }

    private void PauseWithBlur()
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        GuardAlertCoordinator.SetScenePaused(gameObject.scene, true);
        var player = FindFirstObjectByType<PlayerScript>();
        if (player != null) player.SetCombatPaused(true);
        RefreshMission();
        topWasActive = topContainer != null && topContainer.activeSelf;
        minimapWasActive = minimapCanvas != null && minimapCanvas.activeSelf;
        if (topContainer != null) topContainer.SetActive(false);
        if (minimapCanvas != null) minimapCanvas.SetActive(false);
        suspended.Clear();
        Enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (var enemy in Enemies)
        {
            if (enemy.TryGetComponent(out NPCController npc))
            {
                npc.SetInvestigationPaused(true);
                Suspend(npc);
            }
            if (enemy.TryGetComponent(out TriggerSound sound)) Suspend(sound);
        }
        // Render the existing camera at its current pose. No pause camera or blend is activated.
        try
        {
            if (pauseView.backgroundBlur != null) pauseView.backgroundBlur.Capture(Camera.main);
        }
        finally { SetMenuVisible(true); }
    }

    private void Suspend(Behaviour behaviour)
    {
        suspended[behaviour] = behaviour.enabled;
        behaviour.enabled = false;
    }

    private void ResumeFromBlur()
    {
        SetMenuVisible(false);
        Time.timeScale = previousTimeScale;
        GuardAlertCoordinator.SetScenePaused(gameObject.scene, false);
        foreach (var entry in suspended)
        {
            if (entry.Key == null) continue;
            entry.Key.enabled = entry.Value;
            if (entry.Key is NPCController npc) npc.SetInvestigationPaused(false);
        }
        suspended.Clear();
        var player = FindFirstObjectByType<PlayerScript>();
        if (player != null) player.SetCombatPaused(false);
        if (topContainer != null) topContainer.SetActive(topWasActive);
        if (minimapCanvas != null) minimapCanvas.SetActive(minimapWasActive);
    }

     public void Restart()
    {
        var manager = GameManager.ForScene(gameObject.scene);
        if (manager != null) manager.Restart();
    }

    public void Sound()
    {
        
    }

    public void MainMenu()
    {
        var manager = GameManager.ForScene(gameObject.scene);
        if (manager != null) manager.MainMenu();
        // AdsManager.Instance.LoadInterstitial();
    }

    public void BlockForMissionEnd()
    {
        StopAllCoroutines();
        if (isPaused)
        {
            if (pauseView != null) ResumeFromBlur();
            else Time.timeScale = 1f;
        }
        isPaused = wasPaused = false;
        missionEnded = true;
        SetMenuVisible(false);
        if (pauseCanvas != null && pauseCanvas.TryGetComponent(out Animator legacy)) legacy.SetBool(IS_OPEN, false);
        enabled = false;
    }

    private void OnDestroy()
    {
        if (pauseView != null) Destroy(pauseView.gameObject);
    }

}
