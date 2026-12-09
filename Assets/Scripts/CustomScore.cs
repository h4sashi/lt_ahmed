using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class CustomScore : MonoBehaviour
{
    public UnityEvent onTriggerEnter;
    public UnityEvent finalTrigger;
    public GameObject[] customScore;

    public int maxValue = 0;
    public int currentValue = 0;
    public TextMeshProUGUI textScoreValue;
    bool dispatched;

    private void Start()
    {
        maxValue = customScore.Length;
        textScoreValue.text = currentValue + "/" + maxValue;
    }

    public void AddScore()
    {
        currentValue++;

        textScoreValue.text = currentValue + "/" + maxValue;

    }

    private void Update()
    {
        if (!dispatched && maxValue > 0 && currentValue >= maxValue && GameManager.CanProgressInScene(gameObject.scene))
        {
            dispatched = true;
            finalTrigger?.Invoke();
        }
    }


}
