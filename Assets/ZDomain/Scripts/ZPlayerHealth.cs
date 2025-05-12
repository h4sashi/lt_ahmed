using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Minimalist.Bar.Quantity;
using Unity.VisualScripting;

public class ZPlayerHealth : MonoBehaviour
{
    public float currentHealth;
    private float health = 100f;
    [HideInInspector] public bool isDead = false;

    public QuantityBhv healthBhv;

    // Add these variables
    private string username;
    private bool hasCreditedCash; // Prevent duplicate credits

     TokenService tokenService;


    // Start is called before the first frame update
    void Start()
    {
        tokenService = this.AddComponent<TokenService>();

        currentHealth = health;

        if (PlayFabManager.Instance != null)
        {
            username = PlayFabManager.Instance.UserTag;
        }
        else
        {
            Debug.LogError("PlayFabManager not found!");
        }
    }

    private void Update()
    {
        if (isDead == true)
        {
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

            foreach (GameObject enemy in enemies)
            {
                if (enemy.GetComponent<ZEnemyController>().isActiveAndEnabled == true)
                {
                    enemy.GetComponent<ZEnemyController>().SetAnimState(1);
                    enemy.GetComponent<ZEnemyController>().enabled = false;
                }
                else
                {
                    return;
                }

            }
        }
    }
    // Update is called once per frame
    public void TakeDamage(float amount)
    {
        if (isDead || hasCreditedCash) return;

        health -= amount;
        healthBhv.Amount -= amount;

        if (health <= 0f)
        {
            Debug.Log("Player is dead");
            isDead = true;
            hasCreditedCash = true; // Ensure single execution

            GetComponent<SideScrollController>().enabled = false;
            GetComponent<Animator>().SetBool("Death", true);

            // Credit accumulated cash
            ZCashManager cashManager = FindObjectOfType<ZCashManager>();
           

            if (cashManager != null && tokenService != null)
            {
                int cashToCredit = cashManager.GetCash();
                if (cashToCredit > 0)
                {
                    tokenService.AddUserTokens(username, cashToCredit, (success) =>
                    {
                        if (success)
                        {
                            cashManager.ResetCash();
                            Debug.Log($"Credited {cashToCredit} ZT to player account");
                        }
                        else
                        {
                            Debug.LogError("Failed to credit tokens!");
                        }
                    });
                }
            }
        }
    }
}