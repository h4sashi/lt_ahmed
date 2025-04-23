using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TimerManager : MonoBehaviour
{
    public float startTimeInSeconds = 300f; // 5 minutes
    public TextMeshProUGUI timerText; // Assign in Inspector

    private float remainingTime;
    private bool isRunning = false;

    void Start()
    {
        remainingTime = startTimeInSeconds;
        isRunning = true;
    }

    void Update()
    {
        if (!isRunning)
            return;

        if (remainingTime > 0)
        {
            remainingTime -= Time.deltaTime;
            UpdateTimerDisplay(remainingTime);
        }
        else
        {
            remainingTime = 0;
            isRunning = false;
            UpdateTimerDisplay(remainingTime);
            OnTimerEnd();
        }
    }

    void UpdateTimerDisplay(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    void OnTimerEnd()
    {
        Debug.Log("Timer ended!");
        // Add any actions you want when the timer reaches zero
    }
}