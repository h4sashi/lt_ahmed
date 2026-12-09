using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class TriggerEvent : MonoBehaviour
{
    private GameManager mission;

    bool CanInvoke(Collider other)
    {
        if (!isActiveAndEnabled || !other.CompareTag("Player")) return false;
        if (other.TryGetComponent(out PlayerHealth health) && (health.isDead || health.health <= 0f)) return false;
        if (mission == null) mission = GameManager.ForScene(gameObject.scene);
        return mission == null || !mission.MissionEnded;
    }
    public UnityEvent stayTrigger;
    public UnityEvent exitTrigger;

    public UnityEvent enterTrigger;

    private void OnTriggerStay(Collider other)
    {
        if (CanInvoke(other))
        {
            stayTrigger?.Invoke();
        }

    }

    private void OnTriggerExit(Collider other)
    {
        if (CanInvoke(other))
        {
            exitTrigger?.Invoke();
        }

    }


    void OnTriggerEnter(Collider other)
    {
        if (CanInvoke(other))
        {
             enterTrigger?.Invoke();
        }
    }
}
