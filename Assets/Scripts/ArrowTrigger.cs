using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class ArrowTrigger : MonoBehaviour
{
    public UnityEvent onTrigger;
    bool fired;

    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || onTrigger == null) return;
        if (!fired && other.CompareTag("Player") && GameManager.CanProgressInScene(gameObject.scene))
        {
            var manager = GameManager.ForScene(gameObject.scene);
            // Preserve serialized UnityEvents, authorizing only their authored terminal trigger.
            for (int i = 0; i < onTrigger.GetPersistentEventCount(); i++)
                if (onTrigger.GetPersistentMethodName(i) == "MissionComplete" && onTrigger.GetPersistentTarget(i) == manager &&
                    manager != null && !manager.AuthorizeCompletionTrigger(this)) return;
            fired = true;
            onTrigger?.Invoke();
        }
    }

    public GameObject player; // Reference to the player GameObject
    public GameObject lineRendererPrefab; // Reference to the line renderer prefab

    private LineRenderer lineRenderer; // Reference to the instantiated line renderer
    private NavMeshAgent playerNavMeshAgent; // Reference to the player's NavMeshAgent

    void Start()
    {
        // Instantiate the line renderer prefab
        GameObject lineRendererObj = Instantiate(lineRendererPrefab, transform.position, Quaternion.identity);
        lineRenderer = lineRendererObj.GetComponent<LineRenderer>();

        // Get the player's NavMeshAgent component
        playerNavMeshAgent = player.GetComponent<NavMeshAgent>();
    }

    void Update()
    {
        // Check if the player object, line renderer, and playerNavMeshAgent are assigned
        if (player != null && lineRenderer != null && playerNavMeshAgent != null)
        {
            // Calculate the path from the GameObject's position to the player's position
            NavMeshPath path = new NavMeshPath();
            if (NavMesh.CalculatePath(transform.position, player.transform.position, NavMesh.AllAreas, path))
            {
                // Set the positions of the line renderer to follow the calculated path
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }
    }

   
}
