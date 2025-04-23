using UnityEngine;
using System.Collections.Generic;

public class EnemyPoolManager : MonoBehaviour
{
    public static EnemyPoolManager Instance { get; private set; }

    [Header("Enemy Pool Settings")]
    public GameObject[] enemyPrefab; // The enemy prefab to be pooled
    public int initialPoolSize = 10; // Number of enemies to create initially
    private Queue<GameObject> enemyPool = new Queue<GameObject>(); // The pool of enemies

    void Awake()
    {
        // Singleton pattern to ensure only one instance
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        // Preload enemies into the pool
        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject enemy = Instantiate(enemyPrefab[Random.Range(0, enemyPrefab.Length)]);
            enemy.SetActive(false); // Deactivate initially
            enemyPool.Enqueue(enemy);
        }
    }

    /// <summary>
    /// Get an enemy from the pool
    /// </summary>
    public GameObject GetEnemy(Vector3 position, Quaternion rotation)
    {
        GameObject enemy;

        // If we have an enemy in the pool, reuse it
        if (enemyPool.Count > 0)
        {
            enemy = enemyPool.Dequeue();
        }
        else
        {
            // If pool is empty, instantiate a new one
            enemy = Instantiate(enemyPrefab[Random.Range(0, enemyPrefab.Length)]);
        }

        // Set the position and rotation of the enemy and activate it
        enemy.transform.position = position;
        enemy.transform.rotation = rotation;
        enemy.SetActive(true);

        return enemy;
    }

    /// <summary>
    /// Return an enemy to the pool
    /// </summary>
    public void ReturnEnemy(GameObject enemy)
    {
        enemy.SetActive(false); // Deactivate enemy
        enemyPool.Enqueue(enemy); // Return to the pool
    }
}
