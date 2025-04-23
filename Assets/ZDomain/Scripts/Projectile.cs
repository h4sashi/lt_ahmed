using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    public float speed = 20f;
    public float lifeTime = 3f;
    public GameObject impactEffectPrefab; // Optional impact effect prefab
    public int damage = 10; // The damage dealt by this projectile

    private float lifeTimer;
    

    void OnEnable()
    {
        lifeTimer = 0f;
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        lifeTimer += Time.deltaTime;
        if (lifeTimer >= lifeTime)
            ReturnToPool();
    }

    void OnCollisionEnter(Collision collision)
    {
        // Check if the collided object is an enemy
        if (collision.gameObject.CompareTag("Enemy"))
        {
            // Access the enemy's health component and apply damage
            ZEnemyHealth enemyHealth = collision.gameObject.GetComponent<ZEnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(damage); // Deal damage to the enemy
            }
        }

        // Log the hit and spawn an impact effect
        // Debug.Log("Projectile hit: " + collision.gameObject.name);
        SpawnImpactEffect(collision.contacts[0].point, collision.contacts[0].normal);
        ReturnToPool();
    }

    void SpawnImpactEffect(Vector3 position, Vector3 normal)
    {
        if (impactEffectPrefab != null)
        {
            GameObject effect = Instantiate(impactEffectPrefab, position, Quaternion.LookRotation(normal));
            Destroy(effect, 2f); // Auto-destroy the effect after 2 seconds
        }
    }

    void ReturnToPool()
    {
        if (ProjectilePoolManager.Instance != null)
            ProjectilePoolManager.Instance.ReturnProjectile(gameObject);
        else
            Destroy(gameObject);
    }
}
