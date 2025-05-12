using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

/// <summary>

// This script is added to the hand of 
// the enemy to manipulate the collider

/// </summary>

public class ZEnemyPunch : MonoBehaviour
{

    private BoxCollider b_Collider;

    private void Start()
    {
        b_Collider = GetComponent<BoxCollider>();
        DisablePunchCollider();
    }

    public void EnablePunchCollider()
    {
        b_Collider.enabled = true;
    }

    public void DisablePunchCollider()
    {
        b_Collider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<ZPlayerHealth>().TakeDamage(25);
            // Debug.Log("Punched Player");
        }
    }

   
}
