using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameManager : MonoBehaviour
{
    public int missionIndex;
    public GameObject minimapCanvas;
    public GameObject topContainer;
    public GameObject missionCompleteCanvas;
    public int targetFrame = 60;
    public TextMeshProUGUI fpsText;

    public int totalCash;
    float dt = 0.0f;
    GUIStyle fpsStyle;


    private void OnGUI()
    {
        // GUILayout.Label("FPS: " + (1.0f / Time.deltaTime).ToString("F2"), fpsStyle);

    }

    private void Start()
    {
        SetupMissionFailureUI();
        SetupMissionCompletionUI();
        BeginMissionAttempt();
        fpsStyle = new GUIStyle();
        fpsStyle.fontSize = 60;
        fpsStyle.fontStyle = FontStyle.Italic;
        fpsStyle.normal.textColor = Color.white;

        Time.timeScale = 1f;
        Application.targetFrameRate = targetFrame;


    }

    private void Update()
    {
        if (!MissionEnded && !CinematicBlocksGameplay) missionElapsedSeconds += Time.deltaTime;
        RefreshCompletionXP();

        // if (fpsText == null)
        // {
        //     return;
        // }
        // else
        // {
        //     dt += (Time.unscaledDeltaTime - dt) * 0.1f;
        //     fpsText.text = (1.0f / dt).ToString("F1") + "FPS";
        // }
    }
    // Start is called before the first frame update
    public void Restart()
    {
        // AdsManager.Instance.ShowInterstitial();
        // Same gear, straight back in. Change Loadout is the way to the gear screen.
        NavigateAfterMission(gameObject.scene.path, true);
    }

    public void ChangeLoadout()
    {
        NavigateAfterMission(gameObject.scene.path);
    }

    public void MainMenu()
    {
        NavigateAfterMission("Game_Menu");
    }

    public void NextLevel()
    {
        if (!MissionSucceeded || !SuccessSaved) return;
        string next = NextMissionScene();
        NavigateAfterMission(string.IsNullOrEmpty(next) ? "Game_Menu" : next);
    }

    public void MissionComplete()
    {
        if (MissionEnded || !completionAuthorized || !RequiredObjectivesSatisfied() || !CanProgressInScene(gameObject.scene)) return;
        MissionSucceeded = true;
        StopMissionGameplay();
        PresentMissionComplete();
    }

}
