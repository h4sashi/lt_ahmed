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
            HideGuidance();
            onTrigger?.Invoke();
        }
    }

    public GameObject player; // Reference to the player GameObject
    public GameObject lineRendererPrefab; // Reference to the line renderer prefab

    private LineRenderer lineRenderer;
    public LineRenderer GuidanceRenderer => lineRenderer;
    private GameObject guidanceObject;
    private NavMeshAgent playerNavMeshAgent;
    private NavMeshPath guidancePath;
    private float nextGuidanceRefresh;

    void Update()
    {
        if (!fired && GameManager.CanProgressInScene(gameObject.scene))
            RefreshGuidance();
        else
            HideGuidance();
    }

    // Authored missions keep this legacy trigger disabled. Their extraction gate
    // can still use its serialized player/prefab without enabling legacy events.
    public void RefreshGuidance()
    {
        if (Time.time < nextGuidanceRefresh) return;
        nextGuidanceRefresh = Time.time + .15f;
        if (playerNavMeshAgent == null && player != null)
            playerNavMeshAgent = player.GetComponent<NavMeshAgent>();
        if (player == null || lineRendererPrefab == null || playerNavMeshAgent == null ||
            !playerNavMeshAgent.enabled || !playerNavMeshAgent.isOnNavMesh)
        {
            HideGuidance();
            return;
        }

        var filter = new NavMeshQueryFilter {
            agentTypeID = playerNavMeshAgent.agentTypeID, areaMask = playerNavMeshAgent.areaMask
        };
        if (guidancePath == null) guidancePath = new NavMeshPath();
        // The animated arrow floats above the floor. Project both endpoints onto
        // the player's walkable surface before calculating a complete route.
        if (!NavMesh.SamplePosition(player.transform.position, out NavMeshHit source, 2f, filter) ||
            !NavMesh.SamplePosition(transform.position, out NavMeshHit destination, 4f, filter) ||
            !NavMesh.CalculatePath(source.position, destination.position, filter, guidancePath) ||
            guidancePath.status != NavMeshPathStatus.PathComplete)
        {
            HideGuidance();
            return;
        }

        if (guidanceObject == null)
        {
            guidanceObject = Instantiate(lineRendererPrefab, transform.position, Quaternion.identity);
            TacticalMapRendering.Assign(guidanceObject);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(guidanceObject, gameObject.scene);
            lineRenderer = guidanceObject.GetComponent<LineRenderer>();
        }
        if (lineRenderer == null) return;
        lineRenderer.useWorldSpace = true;
        var corners = guidancePath.corners;
        lineRenderer.positionCount = corners.Length;
        for (int i = 0; i < corners.Length; i++)
            lineRenderer.SetPosition(i, corners[i] + Vector3.up * .08f);
        lineRenderer.enabled = corners.Length > 1;
    }

    public void HideGuidance()
    {
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.enabled = false;
        }
        nextGuidanceRefresh = 0f;
    }

    void OnDisable() => HideGuidance();
    void OnDestroy()
    {
        if (guidanceObject != null) Destroy(guidanceObject);
    }
}
