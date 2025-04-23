using UnityEngine;
using Minimalist.Bar.Quantity;

public class ZEnemyHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;
    public bool IsDead => currentHealth <= 0;
    public QuantityBhv healthBhv;

    private ZEnemyController enemyController;
    private ZDetector detector;

    // Reference to the health canvas (should be assigned via the prefab)
    public GameObject healthCanvas;

    public GameObject collectiblePrefab;

    private void OnDisable() {
        if (healthCanvas != null)
        {
            // Instead of destroying it, just disable it.
            healthCanvas.SetActive(false);
        }
    }

   private void OnEnable() {
    if (healthCanvas != null)
    {
        healthCanvas.SetActive(false); // Keep it disabled initially
    }
    currentHealth = maxHealth;
    if (healthBhv != null)
    {
        healthBhv.MaximumAmount = maxHealth;
        healthBhv.FillAmount = 1f;
    }
}

    void Start()
    {
        currentHealth = maxHealth;
        healthBhv.MaximumAmount = maxHealth;
        healthBhv.FillAmount = 1f;
        enemyController = GetComponent<ZEnemyController>();
        detector = GetComponentInChildren<ZDetector>();
    }

    public void TakeDamage(int damage)
    {
        if (IsDead) return;
        currentHealth -= damage;
        healthBhv.Amount -= damage;
        if (IsDead)
        {
            Die();
        }
    }

    private void Die()
    {
        if (enemyController != null)
        {
            enemyController.Die();  // Handle death logic in EnemyController
        }

        if (detector != null)
        {
            detector.RemoveDeadEnemy(transform);  // Remove the dead enemy from the detector's list
        }
        
        SpawnCollectible();
        Destroy(gameObject, 3f);
    }

    void SpawnCollectible(){
        Vector3 spawnPos = transform.position;
        spawnPos.y += 1.5f;
        Instantiate(collectiblePrefab, spawnPos, Quaternion.identity);
    }
}
