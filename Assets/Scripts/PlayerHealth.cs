using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using Minimalist.Bar.Quantity;
using UnityEngine.SceneManagement;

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

    [Header("Damage Screen Splash")]
    public Image damageOverlay;
    public float splashDuration = 0.3f;
    public float fadeSpeed = 5f;
    private bool isTakingDamage = false;

    private GameManager gameManager;
    private TutorialManager tutorialManager;

    private void Start()
    {
        currentHealth = health;

        if (SceneManager.GetActiveScene().name == "PAPER TRAIL PROTOCOL")
        {
            tutorialManager = GameObject.FindObjectOfType<TutorialManager>();
            return;
        }
        else
        {
            gameManager = FindObjectOfType<GameManager>();
            gameManager.topContainer.SetActive(true);
            gameManager.minimapCanvas.SetActive(true);
        }

         if (damageOverlay != null)
        {
            damageOverlay.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead)
            return;
        PlayerScript player = GetComponent<PlayerScript>();
        // Once a melee execution starts, the attacker must finish it alive.
        if (player != null && player.IsAttacking)
            return;

        health -= amount;
        healthBhv.Amount -= amount;

        // Debug.Log($"Current Health = {currentHealth = health}");

        StartCoroutine(DamageFlash());

        if (health <= 0f)
        {
            isDead = true;
            topContainer.SetActive(false);
            abilityUI.SetActive(false);

            GetComponent<NavMeshAgent>().enabled = false;
            GetComponent<PlayerScript>().enabled = false;

            GetComponent<PlayerScript>().CharacterAnimator.SetBool("Death", true);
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
    }

    IEnumerator DamageFlash()
    {
        isTakingDamage = true;
        if (damageOverlay != null)
        {
            damageOverlay.color = new Color(1f, 1f, 1f, 0.1f); // red with 50% alpha
        }

        yield return new WaitForSeconds(splashDuration);
        isTakingDamage = false;
    }

    private void Update()
    {
        if (tutorialManager != null && tutorialManager.isTutorialEnded == true)
        {
            if (gameManager == null)
            {
                gameManager = GameObject.FindObjectOfType<GameManager>();
                gameManager.minimapCanvas.SetActive(true);
            }
            else
            {
                return;
            }
        }

        if (!isDead && health <= 0f)
        {
            isDead = true;
            topContainer.SetActive(false);
            abilityUI.SetActive(false);

            GetComponent<NavMeshAgent>().enabled = false;
            GetComponent<PlayerScript>().enabled = false;

            GetComponent<PlayerScript>().CharacterAnimator.SetBool("Death", true);
            StartCoroutine(StartCountdown(timer));
        }

        // Fade out the damage overlay
        if (damageOverlay != null && !isTakingDamage)
        {
            damageOverlay.color = Color.Lerp(
                damageOverlay.color,
                new Color(1f, 1f, 1f, 0f), // fully transparent red
                Time.deltaTime * fadeSpeed
            );
        }
    }

    public void UpdateHealth(int healthAmount)
    {
        health += healthAmount;
        healthBhv.Amount = health;
    }
}
