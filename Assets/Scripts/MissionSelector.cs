using TMPro;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class MissionSelector : MonoBehaviour
{
    private int currentIndex = 0;

    private Vector2 startTouchPosition;
    private Vector2 endTouchPosition;
    private float minSwipeDistance = 50f; // Minimum distance to be considered a swipe

    public TextMeshProUGUI missionText;
    public TextMeshProUGUI levelNumberText; // New TextMeshProUGUI variable for level number
    public List<string> missionList = new List<string>();
    bool swipeStarted;
    public string CurrentMission => missionList.Count > 0 ? missionList[Mathf.Clamp(currentIndex, 0, missionList.Count - 1)] : null;
    public void RefreshMissions() => UpdateMissionList();

    // Start is called before the first frame update
    void Start()
    {
        UpdateMissionList(); // Initialize mission list
    }

    // Update is called once per frame
    void Update()
    {
        HandleSwipe();
    }

    void HandleSwipe()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                swipeStarted = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touch.fingerId);
                startTouchPosition = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                if (!swipeStarted) return;
                swipeStarted = false;
                endTouchPosition = touch.position;
                DetectSwipe();
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            swipeStarted = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            startTouchPosition = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            if (!swipeStarted) return;
            swipeStarted = false;
            endTouchPosition = (Vector2)Input.mousePosition;
            DetectSwipe();
        }
    }

    void DetectSwipe()
    {
        if (Vector2.Distance(startTouchPosition, endTouchPosition) >= minSwipeDistance)
        {
            Vector2 swipeDirection = endTouchPosition - startTouchPosition;
            if (Mathf.Abs(swipeDirection.x) > Mathf.Abs(swipeDirection.y))
            {
                if (swipeDirection.x > 0)
                {
                    OnLeftButton();
                }
                else
                {
                    OnRightButton();
                }
            }
        }
    }

    public void OnRightButton()
    {
        if (missionList.Count == 0) return;
        currentIndex++;
        if (currentIndex >= missionList.Count)
        {
            currentIndex = 0;
        }
        UpdateMissionDisplay();
    }

    public void OnLeftButton()
    {
        if (missionList.Count == 0) return;
        currentIndex--;
        if (currentIndex < 0)
        {
            currentIndex = missionList.Count - 1;
        }
        UpdateMissionDisplay();
    }

    public void LoadCurrentMission()
    {
        if (missionList.Count > 0)
        {
            string sceneName = missionList[currentIndex];
            if (!LtAhmed.Progression.CampaignProgressionManager.CanLaunchScene(sceneName))
            {
                if (missionText != null) missionText.text = "Mission locked or unavailable.";
                return;
            }
            LtAhmed.Progression.CampaignProgressionManager.LaunchScene(sceneName);
        }
        else
        {
            Debug.LogWarning("No missions available to load.");
        }
    }

    // Update the mission list to include completed levels
    void UpdateMissionList()
    {
        missionList.Clear(); // Clear existing list
        foreach (var mission in LtAhmed.Progression.CampaignProgressionManager.Current.ReleaseMissions)
            missionList.Add(mission.SceneName);
        string frontier = MenuCampaignProgress.ResumeMission;
        if (missionList.Contains(frontier)) currentIndex = missionList.IndexOf(frontier);

        // Update the mission display to reflect the current index
        if (missionList.Count > 0)
        {
            currentIndex = Mathf.Clamp(currentIndex, 0, missionList.Count - 1);
            UpdateMissionDisplay();
        }
        else
        {
            missionText.text = "No completed levels found.";
            levelNumberText.text = ""; // Clear the level number text
        }
    }

    void OnDisable() => swipeStarted = false;

    void UpdateMissionDisplay()
    {
        // Update mission text and level number text based on currentIndex
        var mission = LtAhmed.Progression.CampaignProgressionManager.Catalog.ForScene(missionList[currentIndex]);
        var service = LtAhmed.Progression.CampaignProgressionManager.Current;
        missionText.text = mission.displayName + " | " + (service.CanLaunch(mission.missionId) ? service.GetMissionState(mission.missionId).ToString() : "Locked");
        levelNumberText.text = "Mission " + mission.campaignOrder; // Display level number starting from 1
    }
}
