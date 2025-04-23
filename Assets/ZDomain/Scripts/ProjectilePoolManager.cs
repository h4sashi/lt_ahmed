using UnityEngine;
using System.Collections.Generic;

public class ProjectilePoolManager : MonoBehaviour
{
    public static ProjectilePoolManager Instance { get; private set; }

    [Tooltip("Prefab for pooled projectiles")]
    public GameObject projectilePrefab;

    [Tooltip("How many to preload on Start")]
    public int initialPoolSize = 20;

    private Queue<GameObject> pool = new Queue<GameObject>();

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        InitializePool();
    }

    /// <summary>
    /// Initializes (or reinitializes) the pool using the current projectilePrefab.
    /// </summary>
    public void InitializePool()
    {
        // First, clear the pool if needed.
        ClearPool();

        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject obj = Instantiate(projectilePrefab);
            obj.SetActive(false);
            pool.Enqueue(obj);
        }
    }

    /// <summary>
    /// Clears the current pool by destroying all inactive projectiles.
    /// </summary>
    public void ClearPool()
    {
        while(pool.Count > 0)
        {
            var obj = pool.Dequeue();
            Destroy(obj);
        }
    }

    /// <summary>
    /// Changes the projectile prefab and reinitializes the pool.
    /// </summary>
    public void ChangeProjectilePrefab(GameObject newPrefab)
    {
        if (newPrefab != projectilePrefab)
        {
            projectilePrefab = newPrefab;
            InitializePool();
        }
    }

    /// <summary>
    /// Gets a projectile from the pool (or instantiates one if the pool is empty).
    /// </summary>
    public GameObject GetProjectile(Vector3 position, Quaternion rotation)
    {
        GameObject proj;
        if (pool.Count > 0)
        {
            proj = pool.Dequeue();
        }
        else
        {
            proj = Instantiate(projectilePrefab);
        }

        proj.transform.position = position;
        proj.transform.rotation = rotation;
        proj.SetActive(true);
        return proj;
    }

    /// <summary>
    /// Returns a projectile back into the pool.
    /// </summary>
    public void ReturnProjectile(GameObject obj)
    {
        obj.SetActive(false);
        pool.Enqueue(obj);
    }
}
