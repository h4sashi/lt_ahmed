using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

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


    // Start is called before the first frame update
    void Start()
    {
        levelName.text = SceneManager.GetActiveScene().name;
        animator = pausePanel.GetComponent<Animator>();

    }

    // Update is called once per frame
    void Update()
    {
        if (isPaused == true)
        {
            Time.timeScale = 0f;
            animator.SetBool(IS_OPEN, true);

        }
        else
        {
            Time.timeScale = 1f;
            animator.SetBool(IS_OPEN, false);
        }
    }

    public void Pause()
    {
        isPaused = true;
        pauseButton.SetActive(false);
        gameplayJoystick.SetActive(false);
        gameplayHUD.SetActive(false);
         gameplayHUDBottom.SetActive(false);
    }

    public void Resume()
    {
        isPaused = false;
        pauseButton.SetActive(true);
        gameplayJoystick.SetActive(true);
        gameplayHUD.SetActive(true);
        gameplayHUDBottom.SetActive(true);
    }

    public void MainMenu()
    {
        SceneManager.LoadScene("ZDOMAINMENU");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
