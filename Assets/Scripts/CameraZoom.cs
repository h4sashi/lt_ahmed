using UnityEngine;
using Cinemachine;
using TMPro;
using UnityEngine.AI;

public class CameraZoom : MonoBehaviour
{
    public CinemachineVirtualCamera cam;
    public float initialZoom;
    public float secondZoom = 42f;
    public TextMeshProUGUI zoomValue;
    [SerializeField] PlayerCameraOrbit directOrbit;

    [Header("Selection indicators")]
    [SerializeField] private GameObject zoom1xActivator;
    [SerializeField] private GameObject zoom2xActivator;

    private NavMeshAgent agent;
    private PlayerScript player;
    private bool isSecondZoom;
    private bool initialized;
    public bool IsZoomedIn => isSecondZoom;

    private void Start()
    {
        Initialize();
    }

    // Retained for the switchCameraButton's existing On Click event.
    public void ExecuteZoom()
    {
        if (!Initialize())
            return;

        RefreshInitialZoom();

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = true;

        if (player != null && player.lineRenderer != null)
        {
            Destroy(player.lineRenderer);
            player.lineRenderer = null;
        }

        isSecondZoom = !isSecondZoom;
        float fieldOfView = isSecondZoom ? secondZoom : initialZoom;
        if (directOrbit != null && directOrbit.UsesDirectControl)
            directOrbit.FieldOfView = fieldOfView;
        else if (cam != null)
            cam.m_Lens.FieldOfView = fieldOfView;
        RefreshSelection();
    }

    private bool Initialize()
    {
        if (initialized)
            return cam != null || directOrbit != null;

        if (directOrbit == null && Camera.main != null)
            directOrbit = Camera.main.GetComponent<PlayerCameraOrbit>();
        if (cam == null && directOrbit == null)
            return false;

        agent = GetComponent<NavMeshAgent>();
        player = GetComponent<PlayerScript>();
        initialZoom = directOrbit != null && directOrbit.UsesDirectControl
            ? directOrbit.InitialFieldOfView : (cam != null ? cam.m_Lens.FieldOfView : directOrbit.FieldOfView);

        // Existing scenes already reference the 1x label. Resolve the new markers
        // from their parent labels, including inactive markers and duplicate names.
        if (zoomValue != null && zoomValue.transform.parent != null)
        {
            foreach (Transform child in zoomValue.transform.parent.GetComponentsInChildren<Transform>(true))
            {
                if (!child.name.EndsWith("_Activator", System.StringComparison.Ordinal))
                    continue;

                TextMeshProUGUI label = child.parent.GetComponent<TextMeshProUGUI>();
                if (label == null)
                    continue;

                string text = label.text.Trim();
                if (zoom1xActivator == null && text == "1x")
                    zoom1xActivator = child.gameObject;
                else if (zoom2xActivator == null && text == "2x")
                    zoom2xActivator = child.gameObject;
            }
        }

        initialized = true;
        RefreshSelection();
        return true;
    }

    private void Update() => RefreshInitialZoom();

    private void RefreshInitialZoom()
    {
        if (!initialized || directOrbit == null || !directOrbit.UsesDirectControl)
            return;
        float value = directOrbit.InitialFieldOfView;
        if (Mathf.Approximately(initialZoom, value))
            return;
        initialZoom = value;
        if (!isSecondZoom)
            directOrbit.FieldOfView = value;
    }

    private void RefreshSelection()
    {
        if (zoom1xActivator != null)
            zoom1xActivator.SetActive(!isSecondZoom);
        if (zoom2xActivator != null)
            zoom2xActivator.SetActive(isSecondZoom);

        // The redesigned button keeps both labels fixed. Older scenes still use
        // a single changing label, so preserve that layout when no markers exist.
        if (zoom1xActivator == null && zoom2xActivator == null && zoomValue != null)
            zoomValue.text = isSecondZoom ? "2x" : "1x";
    }
}
