using UnityEngine;

public class EnemySpawnManager : MonoBehaviour
{
    public Transform[] spawnPoints; // Array of spawn points
    public float spawnInterval = 5f; // Time interval between spawns
    private float nextSpawnTime = 0f; // Time for next spawn

    void Update()
    {
        // Check if it's time to spawn the next enemy
        if (Time.time >= nextSpawnTime)
        {
            SpawnEnemy();
            nextSpawnTime = Time.time + spawnInterval; // Reset spawn time
        }
    }

    /// <summary>
    /// Spawn an enemy at a random spawn point
    /// </summary>
    void SpawnEnemy()
    {
        // Choose a random spawn point
        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

        // Get an enemy from the pool and set its position to the chosen spawn point
        GameObject enemy = EnemyPoolManager.Instance.GetEnemy(spawnPoint.position, spawnPoint.rotation);

        // You can also implement additional logic for each enemy here (like assigning AI, health, etc.)
        // For example:
        // enemy.GetComponent<EnemyController>().Initialize(); // If you have an Initialize method for enemies
    }
}
