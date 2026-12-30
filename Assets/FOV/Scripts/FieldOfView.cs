using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FieldOfView : MonoBehaviour
{
    [SerializeField] private NPCController npc;
    private bool detectPlayer = false;

    [Header("FOV Settings")]
    public float viewRadius = 5f;
    [Range(0, 360)]
    public float viewAngle = 90f;
    [Tooltip("World-space height above both actor roots for sight rays. Zero preserves legacy scene setup.")]
    [Min(0f)] public float sightHeight;
    [Tooltip("Seconds of clear sight before this guard recognises the player. Zero recognises at once, as in every earlier mission.")]
    [Min(0f)] public float recognitionDelay;
    float clearSight;
    [Tooltip("Carries a torch: sees his full distance even while the player stands in the dark. Only matters in missions with light rules.")]
    public bool ignoresDark;
    float hunting;
    bool huntingNow;
    // How far he sees just now. Without light rules in the scene this is always viewRadius.
    // Whoever has seen the player keeps his full sight until he gives up, so one step into the dark ends no chase.
    public float EffectiveRadius
    {
        get
        {
            float share = LtAhmed.Missions.PlayerVisibility.Factor;
            return ignoresDark || share >= 1f ? viewRadius : viewRadius * Mathf.Lerp(share, 1f, hunting);
        }
    }
    void UpdateHunting()
    {
        if (detectPlayer) huntingNow = true;
        else if (huntingNow && (npc == null || npc.isDead || npc.enemyState == EnemyState.Patrol || npc.enemyState == EnemyState.Idle || npc.enemyState == EnemyState.ReturningToPatrol)) huntingNow = false;
        hunting = Mathf.MoveTowards(hunting, huntingNow ? 1f : 0f, Time.deltaTime / Mathf.Max(.01f, LtAhmed.Missions.PlayerVisibility.ChangeSeconds));
    }
    // 0 to 1 while the guard is still working out what he sees.
    public float Suspicion => recognitionDelay > 0f && !detectPlayer ? Mathf.Clamp01(clearSight / recognitionDelay) : 0f;

    [Header("Mesh Settings")]
    [Range(0.1f, 20f)]
    public float MeshResolution = 1f;
    public int edgeResolveIterations = 4;
    public float edgeDstThreshold = 0.5f;

    [Header("References")]
    public LayerMask targetMask;
    public LayerMask obstacleMask;
    public MeshFilter fovMesh;

    private Mesh viewMesh;
    [SerializeField]public List<Transform> visibleTargets = new List<Transform>();
    private List<Vector3> viewPoints = new List<Vector3>(256); // pre-allocated for reuse
    static Material mapMaterial;
    private readonly List<Vector3> mapVertices = new List<Vector3>(258);
    private readonly List<Color> mapColors = new List<Color>(258);
    private readonly List<int> mapTriangles = new List<int>(768);
    /// <summary>What he sees now, as a line on the ground from one side of his sight to the other.</summary>
    public IReadOnlyList<Vector3> SightEdge => viewPoints;
    public bool OnMap => isActiveAndEnabled && fovMesh != null && fovMesh.gameObject.activeInHierarchy && viewPoints.Count > 1;
    /// <summary>Blue while he is calm, yellow while he works out what he sees, red once he has seen the player.</summary>
    public Color MapColor { get; private set; } = Calm;
    static readonly Color Calm = new Color(.35f, .9f, 1f), Unsure = new Color(1f, .75f, .2f), Seen = new Color(1f, .22f, .12f);

    private void Awake()
    {
        npc = GetComponent<NPCController>();
    }

    private void Start()
    {
        viewMesh = new Mesh
        {
            name = "View Mesh"
        };
        fovMesh.mesh = viewMesh;
        MoveToMap();

        StartCoroutine(FindPlayerWithDelay(0.2f));
        StartCoroutine(CleanupMemory());
    }

    private void LateUpdate()
    {
        UpdateHunting();
        DrawFieldOfView();
    }

    void DrawFieldOfView()
    {
        viewPoints.Clear();

        int stepCount = Mathf.RoundToInt(viewAngle * MeshResolution);
        stepCount = Mathf.Clamp(stepCount, 1, 1024); // Prevent overflows
        float stepAngleSize = viewAngle / stepCount;

        ViewCastInfo oldViewCast = new ViewCastInfo();

        for (int i = 0; i <= stepCount; i++)
        {
            float angle = transform.eulerAngles.y - viewAngle / 2 + stepAngleSize * i;
            ViewCastInfo newViewCast = ViewCast(angle);

            if (i > 0)
            {
                bool thresholdExceeded = Mathf.Abs(oldViewCast.dst - newViewCast.dst) > edgeDstThreshold;

                if (oldViewCast.hit != newViewCast.hit || (oldViewCast.hit && newViewCast.hit && thresholdExceeded))
                {
                    EdgeInfo edge = FindEdge(oldViewCast, newViewCast);
                    if (edge.pointA != Vector3.zero) viewPoints.Add(edge.pointA);
                    if (edge.pointB != Vector3.zero) viewPoints.Add(edge.pointB);
                }
            }

            viewPoints.Add(newViewCast.point);
            oldViewCast = newViewCast;
        }

        if (viewPoints.Count < 2)
        {
            viewMesh.Clear();
            return;
        }

        // Drawn only on the map, just under the guard's own marker: fading towards the end of his sight.
        float height = npc != null && npc.minimapIcon != null ? npc.minimapIcon.transform.position.y - .2f : transform.position.y;
        Color near = MapColor, far = MapColor; near.a = .95f; far.a = .6f;
        mapVertices.Clear(); mapColors.Clear(); mapTriangles.Clear();
        AddMapPoint(transform.position, height, near);
        for (int i = 0; i < viewPoints.Count; i++)
        {
            AddMapPoint(viewPoints[i], height, far);
            if (i > 0) { mapTriangles.Add(0); mapTriangles.Add(i); mapTriangles.Add(i + 1); }
        }

        viewMesh.Clear();
        viewMesh.SetVertices(mapVertices);
        viewMesh.SetColors(mapColors);
        viewMesh.SetTriangles(mapTriangles, 0);
    }

    void AddMapPoint(Vector3 point, float height, Color color)
    {
        point.y = height;
        mapVertices.Add(transform.InverseTransformPoint(point));
        mapColors.Add(color);
    }

    // The area he can see is shown on the map and no longer on the ground around him.
    void MoveToMap()
    {
        foreach (Transform part in fovMesh.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = TacticalMapRendering.Layer;
        var look = fovMesh.GetComponent<MeshRenderer>();
        if (look == null) return;
        var icon = npc != null ? npc.minimapIcon : null;
        if (mapMaterial == null) mapMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Guard sight on the map", hideFlags = HideFlags.DontSave };
        look.sharedMaterial = mapMaterial;
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; look.receiveShadows = false;
        if (icon != null) { look.sortingLayerID = icon.sortingLayerID; look.sortingOrder = icon.sortingOrder - 1; icon.transform.localScale *= .55f; } // A smaller marker leaves his sight readable.
    }

    EdgeInfo FindEdge(ViewCastInfo minViewCast, ViewCastInfo maxViewCast)
    {
        float minAngle = minViewCast.angle;
        float maxAngle = maxViewCast.angle;
        Vector3 minPoint = Vector3.zero;
        Vector3 maxPoint = Vector3.zero;

        for (int i = 0; i < edgeResolveIterations; i++)
        {
            float angle = (minAngle + maxAngle) / 2;
            ViewCastInfo newViewCast = ViewCast(angle);

            bool thresholdExceeded = Mathf.Abs(minViewCast.dst - maxViewCast.dst) > edgeDstThreshold;

            if (newViewCast.hit == minViewCast.hit && !thresholdExceeded)
            {
                minAngle = angle;
                minPoint = newViewCast.point;
            }
            else
            {
                maxAngle = angle;
                maxPoint = newViewCast.point;
            }
        }

        return new EdgeInfo(minPoint, maxPoint);
    }

    ViewCastInfo ViewCast(float globalAngle)
    {
        Vector3 dir = DirFromAngle(globalAngle, true);
        RaycastHit hit;
        float sight = EffectiveRadius;

        if (Physics.Raycast(transform.position + Vector3.up * sightHeight, dir, out hit, sight, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            // Keep the drawn area flat while testing obstacles at perception height.
            return new ViewCastInfo(true, transform.position + dir * hit.distance, hit.distance, globalAngle);
        }

        return new ViewCastInfo(false, transform.position + dir * sight, sight, globalAngle);
    }

    public Vector3 DirFromAngle(float angleInDegrees, bool angleIsGlobal)

    {
        if (!angleIsGlobal)
        {
            angleInDegrees += transform.eulerAngles.y;
        }
        return new Vector3(Mathf.Sin(angleInDegrees * Mathf.Deg2Rad), 0, Mathf.Cos(angleInDegrees * Mathf.Deg2Rad));
    }

    void FindPlayer()
    {
        float sight = EffectiveRadius;
        // The edge of the player's body counts, as it always did. With light rules in the scene the drawn cone is the exact limit.
        bool exact = LtAhmed.Missions.PlayerVisibility.Ruled;
        Collider[] targetsInViewRadius = Physics.OverlapSphere(transform.position, sight, targetMask);
        foreach (var target in targetsInViewRadius)
        {
            if (target.gameObject.layer == LayerMask.NameToLayer("Player"))
            {
                Vector3 dirToTarget = (target.transform.position - transform.position).normalized;
                if (Vector3.Angle(transform.forward, dirToTarget) < viewAngle / 2f)
                {
                    float dstToTarget = Vector3.Distance(transform.position, target.transform.position);
                    if (exact && dstToTarget > sight) continue;
                    if (!Physics.Raycast(transform.position + Vector3.up * sightHeight, dirToTarget, dstToTarget, obstacleMask, QueryTriggerInteraction.Ignore))
                    {
                        if (recognitionDelay > 0f && !detectPlayer)
                        {
                            clearSight += .2f;
                            GuardAlertBar.Warn(npc, this);
                            if (clearSight < recognitionDelay)
                            {
                                MapColor = Unsure;
                                npc.DetectedPlayer(false);
                                return;
                            }
                        }
                        detectPlayer = true;
                        MapColor = Seen;
                        npc.DetectedPlayer(detectPlayer);
                        return;
                    }
                }
            }
        }

        detectPlayer = false;
        clearSight = Mathf.Max(0f, clearSight - .1f);
        MapColor = Calm;
        npc.DetectedPlayer(detectPlayer);
    }

    IEnumerator FindPlayerWithDelay(float delay)
    {
        while (true)
        {
            yield return new WaitForSeconds(delay);
            // Disabling a MonoBehaviour does not stop its running coroutines.
            if (isActiveAndEnabled) FindPlayer();
        }
    }

    IEnumerator CleanupMemory()
    {
        yield return null;
        Resources.UnloadUnusedAssets();
        System.GC.Collect();
    }

    public struct ViewCastInfo
    {
        public bool hit;
        public Vector3 point;
        public float dst;
        public float angle;

        public ViewCastInfo(bool _hit, Vector3 _point, float _dst, float _angle)
        {
            hit = _hit;
            point = _point;
            dst = _dst;
            angle = _angle;
        }
    }

    public struct EdgeInfo
    {
        public Vector3 pointA;
        public Vector3 pointB;

        public EdgeInfo(Vector3 _pointA, Vector3 _pointB)
        {
            pointA = _pointA;
            pointB = _pointB;
        }
    }
}
