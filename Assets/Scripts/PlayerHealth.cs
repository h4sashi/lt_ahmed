using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using Minimalist.Bar.Quantity;

public class PlayerHealth : MonoBehaviour
{
    public float currentHealth;
    public float health = 100f;
    public float maxHealth = 100f;
    public float timer = 1.4f;
    [HideInInspector] public bool isDead = false;
    public GameObject gameOverUI;
    public GameObject gameOverCam, playerCam, abilityUI, topContainer;

    public QuantityBhv healthBhv;


    private GameManager gameManager;



    private void Start()
    {
        currentHealth = health;

        gameManager = FindObjectOfType<GameManager>();
        gameManager.minimapCanvas.SetActive(true);
        gameManager.topContainer.SetActive(true);

        // healthBar.color = fullHealthColor;
    }

    public void TakeDamage(float amount)
    {
        health -= amount;
        healthBhv.Amount -= amount;

       Debug.Log($"Current Health = {currentHealth = health}");

        if (health <= 0f)
        {
            isDead = true;
            topContainer.SetActive(false);
            abilityUI.SetActive(false);

            GetComponent<NavMeshAgent>().enabled = false;

            GetComponent<PlayerScript>().enabled = false;

            GetComponent<Animator>().SetBool("Death", true);
            StartCoroutine(StartCountdown(timer));


        }
    }

    IEnumerator StartCountdown(float time)
    {
        yield return new WaitForSeconds(time);
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        foreach (var enemy in enemies)
        {
            enemy.GetComponent<NPCController>().enabled = false;
            enemy.GetComponent<NavMeshAgent>().enabled = false;

        }
        gameManager.minimapCanvas.SetActive(false);
        gameManager.topContainer.SetActive(false);
        gameOverUI.GetComponent<Animator>().SetBool("isOpen", true);
        gameOverCam.SetActive(true);
        playerCam.SetActive(false);
        // healthContainer.SetActive(false);
    }

    private void Update()
    {
        if (health <= 0f)
        {
            isDead = true;
            topContainer.SetActive(false);
            abilityUI.SetActive(false);

            GetComponent<NavMeshAgent>().enabled = false;

            GetComponent<PlayerScript>().enabled = false;

            GetComponent<Animator>().SetBool("Death", true);
            StartCoroutine(StartCountdown(timer));


        }
        // float healthPercentage = health / maxHealth;
        // healthBar.fillAmount = healthPercentage;

        // if (health >= 100f)
        // {
        //     health = 100f;
        //     healthBar.color = fullHealthColor;
        // }
        // else if (health >= 55f)
        // {
        //     healthBar.color = midHealthColor;
        // }
        // else
        // {
        //     healthBar.color = depletedHealthColor;
        // }
    }

    public void UpdateHealth(int healthAmount)
    {
        health += healthAmount;
        healthBhv.Amount = health;
    }
}
