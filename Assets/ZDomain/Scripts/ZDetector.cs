using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class ZDetector : MonoBehaviour
{
    [Header("Detection Settings")]
    public float detectionRadius = 6f;
    public LayerMask enemyLayer;
    public LayerMask collectibleLayer;
    public Transform player;

    [Header("Visual Settings")]
    public Color ringColor = new Color(1f, 1f, 1f, 0.4f);
    public int segmentCount = 64;
    public float ringYOffset = 0.01f;

    public List<Transform> detectedEnemies;
    public List<Transform> detectedCollectibles;

    private LineRenderer ringRenderer;

    void Awake()
    {
        SetupRing();
    }

    void FixedUpdate()
    {
        DetectEnemies();
        DetectCollectibles();
        DrawDetectionRing();
    }

    void DetectEnemies()
    {
        List<Transform> currentDetected = new List<Transform>();
        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, enemyLayer);

        foreach (Collider hit in hits)
        {
            Transform enemyTrans = hit.transform;
            currentDetected.Add(enemyTrans);

            if (!detectedEnemies.Contains(enemyTrans))
            {
                detectedEnemies.Add(enemyTrans);
            }

            ZEnemyHealth enemyHealth = hit.GetComponent<ZEnemyHealth>();
            if (enemyHealth != null && enemyHealth.healthCanvas != null)
            {
                enemyHealth.healthCanvas.SetActive(true); // Enable when in range
            }
        }

        // Disable health canvas for enemies no longer in range
        for (int i = detectedEnemies.Count - 1; i >= 0; i--)
        {
            Transform enemy = detectedEnemies[i];
            if (enemy == null || !currentDetected.Contains(enemy))
            {
                ZEnemyHealth enemyHealth = enemy?.GetComponent<ZEnemyHealth>();
                if (enemyHealth != null && enemyHealth.healthCanvas != null)
                {
                    enemyHealth.healthCanvas.SetActive(false); // Disable when out of range
                }
                detectedEnemies.RemoveAt(i);
            }
        }
    }



    // Remove any enemies that are no longer in the scene or dead
    void RemoveDeadEnemies()
    {
        detectedEnemies.RemoveAll(enemy => enemy == null || enemy.GetComponent<ZEnemyHealth>().IsDead);
    }



    void SetupRing()
    {
        ringRenderer = GetComponent<LineRenderer>();
        ringRenderer.loop = true;
        ringRenderer.useWorldSpace = false;
        ringRenderer.widthMultiplier = 0.05f;
        ringRenderer.positionCount = segmentCount;
        ringRenderer.material = new Material(Shader.Find("Sprites/Default"));
        ringRenderer.startColor = ringRenderer.endColor = ringColor;
    }

    void DrawDetectionRing()
    {
        float angleStep = 360f / segmentCount;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = Mathf.Deg2Rad * i * angleStep;
            float x = Mathf.Cos(angle) * detectionRadius;
            float z = Mathf.Sin(angle) * detectionRadius;
            ringRenderer.SetPosition(i, new Vector3(x, ringYOffset, z));
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = ringColor;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }

    // Add this method to remove a dead enemy from the list
    public void RemoveDeadEnemy(Transform deadEnemy)
    {
        if (detectedEnemies.Contains(deadEnemy))
        {
            detectedEnemies.Remove(deadEnemy);
        }
    }

    #region Collectible Detection & Homing
    void DetectCollectibles()
    {
        // remove any that were already homing or destroyed
        detectedCollectibles.RemoveAll(c => c == null);

        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, collectibleLayer);
        foreach (var hit in hits)
        {
            var t = hit.transform;
            if (detectedCollectibles.Contains(t))
                continue;

            // start homing
            var collectible = t.GetComponent<ZCollectibles>();
            if (collectible != null)
            {
                collectible.StartHoming(player);
                detectedCollectibles.Add(t);
            }
        }
    }
    #endregion
}
