using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SixPathStudios.PauseUI;

public class ZPauseManager : MonoBehaviour
{
    public bool isPaused = false;
    public const string IS_OPEN = "isOpen";
    public TextMeshProUGUI levelName;
    [SerializeField] private Animator animator;
    public GameObject pausePanel;
    public GameObject pauseButton;

    [Header("Gameplay HUD")]
    public GameObject gameplayJoystick;
    public GameObject gameplayHUD, gameplayHUDBottom;

    [Header("Shared pause menu")]
    public PauseMenuView pauseMenuPrefab;
    [TextArea] public string objectiveText = "Survive the zombie outbreak.";

    private PauseMenuView pauseView;
    private readonly Dictionary<GameObject, bool> hiddenHUD = new Dictionary<GameObject, bool>();
    private bool wasPaused;
    private float previousTimeScale = 1f;

    private void Start()
    {
        if (levelName != null) levelName.text = gameObject.scene.name;
        if (pausePanel != null) animator = pausePanel.GetComponent<Animator>();
        SetupPauseMenu();
    }

    private void SetupPauseMenu()
    {
        if (pauseView != null) return;
        var prefab = pauseMenuPrefab != null ? pauseMenuPrefab.gameObject : Resources.Load<GameObject>("LtAhmedPauseMenu");
        if (prefab == null) return;
        pauseView = Instantiate(prefab).GetComponent<PauseMenuView>();
        pauseView.name = "LtAhmed Pause Menu";
        SceneManager.MoveGameObjectToScene(pauseView.gameObject, gameObject.scene);
        pauseView.resumeRequested.AddListener(Resume);
        pauseView.restartMissionRequested.AddListener(RestartGame);
        pauseView.mainMenuRequested.AddListener(MainMenu);
        pauseView.SetMission(gameObject.scene.name.ToUpperInvariant(), objectiveText, null);
        if (pauseView.settingsView != null)
            pauseView.settingsView.SetControlsInstructions("MOVE   Drag the movement joystick\nAIM   Face nearby zombies automatically\nFIRE   Stand still to shoot at targets in range\nPAUSE / BACK   Pause button or Esc");
        if (pausePanel != null)
        {
            var legacy = pausePanel.GetComponentInParent<Canvas>(true);
            if (legacy != null)
            {
                legacy.enabled = false;
                if (legacy.TryGetComponent(out GraphicRaycaster raycaster)) raycaster.enabled = false;
            }
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused && pauseView != null && pauseView.IsSubmenuOpen) pauseView.CloseSubmenu();
            else if (isPaused) Resume();
            else Pause();
        }
        if (isPaused && !wasPaused) Pause();
        else if (!isPaused && wasPaused) Resume();
    }

    public void Pause()
    {
        enabled = true;
        SetupPauseMenu();
        isPaused = true;
        if (wasPaused) return;
        wasPaused = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        hiddenHUD.Clear();
        HideHUD(pauseButton);
        HideHUD(gameplayJoystick);
        HideHUD(gameplayHUD);
        HideHUD(gameplayHUDBottom);
        if (pauseView != null)
        {
            try
            {
                if (pauseView.backgroundBlur != null) pauseView.backgroundBlur.Capture(Camera.main);
            }
            finally { pauseView.Show(); pauseView.FocusResume(); }
        }
        else if (animator != null) animator.SetBool(IS_OPEN, true);
    }

    private void HideHUD(GameObject hud)
    {
        if (hud == null || hiddenHUD.ContainsKey(hud)) return;
        hiddenHUD.Add(hud, hud.activeSelf);
        hud.SetActive(false);
    }

    public void Resume()
    {
        isPaused = false;
        if (!wasPaused) return;
        wasPaused = false;
        if (pauseView != null) pauseView.Hide();
        else if (animator != null) animator.SetBool(IS_OPEN, false);
        Time.timeScale = previousTimeScale;
        foreach (var entry in hiddenHUD)
            if (entry.Key != null) entry.Key.SetActive(entry.Value);
        hiddenHUD.Clear();
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("ZDOMAINMENU");
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.name);
    }

    private void OnDestroy()
    {
        if (pauseView != null) Destroy(pauseView.gameObject);
    }
}
