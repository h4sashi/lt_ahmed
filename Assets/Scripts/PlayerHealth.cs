using System.Collections;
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
    [HideInInspector] public bool isDead;

    // Retained for existing scene/prefab references; presentation now belongs to GameManager.
    public GameObject gameOverUI;
    public GameObject gameOverCam, playerCam, abilityUI, topContainer;
    public QuantityBhv healthBhv;

    [Header("Damage Screen Splash")]
    public Image damageOverlay;
    public float splashDuration = 0.3f;
    public float fadeSpeed = 5f;
    private bool isTakingDamage;
    private GameManager gameManager;
    private TutorialManager tutorialManager;
    private bool tutorialHudRestored;

    void Start()
    {
        currentHealth = health;
        gameManager = GameManager.ForScene(gameObject.scene);
        if (gameObject.scene.name == "PAPER TRAIL PROTOCOL")
            tutorialManager = FindFirstObjectByType<TutorialManager>();
        else if (gameManager != null && !gameManager.MissionEnded)
        {
            if (gameManager.topContainer != null) gameManager.topContainer.SetActive(true);
            if (gameManager.minimapCanvas != null) gameManager.minimapCanvas.SetActive(true);
        }
        if (damageOverlay != null) damageOverlay.color = Color.clear;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || (gameManager != null && (gameManager.MissionEnded || gameManager.CinematicBlocksGameplay))) return;
        var player = GetComponent<PlayerScript>();
        // Preserve the existing execution protection rule.
        if (player != null && player.IsAttacking) return;
        health -= amount;
        if (healthBhv != null) healthBhv.Amount = health;
        StartCoroutine(DamageFlash());
        if (health <= 0f) CommitDeath();
    }

    void CommitDeath()
    {
        if (isDead) return;
        if (gameManager == null) gameManager = GameManager.ForScene(gameObject.scene);
        if (gameManager != null && gameManager.MissionEnded) return;
        isDead = true;
        if (gameManager != null)
            gameManager.TryFailMission("Operative killed in action.", new[] { "Operative killed in action" }, timer);
        else
        {
            // Standalone player prefabs stop safely without a mission coordinator.
            if (topContainer != null) topContainer.SetActive(false);
            if (abilityUI != null) abilityUI.SetActive(false);
            if (TryGetComponent(out PlayerScript player))
            {
                player.SetCombatPaused(false);
                player.enabled = false;
                if (player.CharacterAnimator != null) player.CharacterAnimator.SetBool("Death", true);
            }
            if (TryGetComponent(out NavMeshAgent navigation)) navigation.enabled = false;
        }
    }

    IEnumerator DamageFlash()
    {
        isTakingDamage = true;
        if (damageOverlay != null) damageOverlay.color = new Color(1f, 1f, 1f, .1f);
        yield return new WaitForSeconds(splashDuration);
        isTakingDamage = false;
    }

    void Update()
    {
        if (tutorialManager != null && tutorialManager.isTutorialEnded && !tutorialHudRestored)
        {
            if (gameManager == null) gameManager = GameManager.ForScene(gameObject.scene);
            if (gameManager != null)
            {
                if (!isDead && !gameManager.MissionEnded && gameManager.minimapCanvas != null)
                    gameManager.minimapCanvas.SetActive(true);
                tutorialHudRestored = true;
            }
        }
        if (!isDead && health <= 0f) CommitDeath();
        if (damageOverlay != null && !isTakingDamage)
            damageOverlay.color = Color.Lerp(damageOverlay.color, Color.clear, Time.deltaTime * fadeSpeed);
    }

    public void UpdateHealth(int healthAmount)
    {
        if (isDead || (gameManager != null && gameManager.MissionEnded)) return;
        health += healthAmount;
        if (healthBhv != null) healthBhv.Amount = health;
    }
}
