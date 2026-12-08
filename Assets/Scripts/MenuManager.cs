using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    private void Start()
    {
        Time.timeScale = 1.0f;
    }
    public void Play()
    {
        LtAhmed.Progression.CampaignProgressionManager.LaunchScene(MenuCampaignProgress.FirstMission);
    }
    public void Quit()
    {
        Application.Quit();
    }

}
