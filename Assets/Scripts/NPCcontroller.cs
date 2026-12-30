using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using System.Linq;
using TMPro;
using Guirao.UltimateTextDamage;

//FINITE STATE MACHINE
public enum EnemyState
{
    Idle,
    Patrol,
    Alert,
    Chase,
    SoundDetected,
    ShootAtSight,
    Inspecting,
    ReturningToPatrol,
    ReactingToSound,
    RespondingToPlayerAlert,
    UnresolvedSuspicion
}

public enum InvestigationOutcome { None, Unresolved, BodyConfirmed, HostileActivityConfirmed }
public enum UnresolvedSuspicionBehaviour { ReturnToPatrol, WaitThenReturnToPatrol }
public enum GuardEvidence { Body, Takedown, BodyCarrying, IdentifiedPlayer }

[RequireComponent(typeof(NavMeshAgent))]
public class NPCController : MonoBehaviour, IHear
{
    #region Variables
    public UltimateTextDamageManager textDamageManager;
    private string[] damageTexts = { "Klshunnk!", "Schlooonnk!", "Schunk!", "Glurnk!", "Sshhlunk!", "Thwump!", "Shlunk!" };
    public Transform damageTextPos;

    public EnemyState enemyState;
    public GameObject fovMesh;

    [Tooltip("Whether a takedown on this enemy can fail into the struggle and the secondary takedown. It never fails where there is no room for the secondary takedown.")]
    public TakedownResistance takedownResistance = new TakedownResistance();

    [Header("Minimap Features")]
    public SpriteRenderer minimapIcon;
    public Color aliveColor;
    public Color alertColor;
    public Color deathColor;

    [Header("Icon Features")]
    public GameObject alertIcon;
    public GameObject chaseTargetIcon;

    [Header("Animation Features")]
    private const string BLENDSTATE = "Speed";
    [SerializeField] private NavMeshAgent navMeshAgent;
    [HideInInspector] public Animator animator;

    private float idleTimer = 0f;
    private bool isIdling = false;

    [SerializeField] private float alertDuration = 2.345f; // Adjust as needed
    public TextMeshProUGUI alertDurationText;
    private float defaultFontSize = 0.4f; // Default font size
    private float alertTimer = 0f;
    private bool isAlerting = false;

    public Waypoint[] waypoints;
    [SerializeField] private Waypoint currentWaypoint;
    private int currentWaypointIndex = 0;
    [Tooltip("Walk the waypoints as a loop, in array order. Off picks the next stop at random.")]
    public bool patrolInOrder;
    // Guards share one avoidance priority so they and the player keep dodging each
    // other. When dodging fails, this decides which guard gives way.
    const float BlockedDelay = 1.25f, BlockedLimit = 3f;
    private float blockedTimer;
    public int YieldCount { get; private set; }

    [Tooltip("Alert and Detection Features")]
    private Transform target;
    private bool isChasing = false;
    private bool detectPlayer = false;
    public int PlayerDetectionCount { get; private set; }
    private bool observedHostileActivity;
    private GuardEvidence observedHostileEvidence;
    [HideInInspector] public float patrolSpeed;
    [HideInInspector] public float chaseSpeed = 4.1f;

    private Vector3 lastKnownPosition;
    private float chaseDistanceThreshold = 28f;
    private float distanceCovered = 0f;
    private float nextCombatPathRequest;

    private float noiseResponseDistance = 10f;

    [Header("Nearby Guard Alerts")]
    [Tooltip("Maximum distance between the witness and one recruited guard. Zero disables outgoing alerts.")]
    [SerializeField, Min(0f)] private float nearbyAlertRadius = 20f;
    private bool hasPlayerObservation;
    private bool hasAlertedNearbyGuard;
    private bool respondingToPlayerAlert;
    private float nextNearbyAlertAttempt;
    /// <summary>He has noticed the player and is making up his mind. Progress runs from 0 to 1, then he acts.</summary>
    public bool IsBecomingSure => enemyState == EnemyState.Alert && !isDead && !IsBeingExecuted && isActiveAndEnabled;
    public float AlertProgress => Mathf.Clamp01(alertTimer / Mathf.Max(.001f, alertDuration));
    public bool SeesPlayer => detectPlayer;
    public bool IsRespondingToPlayerAlert => respondingToPlayerAlert;

    [Header("Investigation")]
    [Tooltip("Playtest starting point. Visible hostile actions bypass this sound-only delay.")]
    [SerializeField, Min(0f)] private float reactionDuration = 1.25f;
    [SerializeField, Min(.1f)] private float investigationSpeed = 2f;
    [SerializeField, Min(0f)] private float inspectionDuration = 2f;
    [Tooltip("Optional local stops, visited in array order after inspecting the incident.")]
    [SerializeField] private Transform[] inspectionPoints = new Transform[0];
    [SerializeField, Min(0f)] private float inspectionRadius = 8f;
    [SerializeField, Min(0)] private int maxInspectionPoints = 3;
    [SerializeField, Min(1f)] private float investigationTravelTimeout = 20f;
    [SerializeField, Min(.1f)] private float destinationSampleRadius = 2f;
    [SerializeField] private UnresolvedSuspicionBehaviour unresolvedSuspicionBehaviour;
    [SerializeField, Min(0f)] private float unresolvedWaitDuration = 3f;
    public InvestigationOutcome CurrentInvestigationOutcome { get; private set; }
    public InvestigationOutcome LastInvestigationOutcome { get; private set; }
    public event System.Action<InvestigationOutcome, Vector3> InvestigationCompleted;
    public event System.Action<GuardIncident> IncidentConfirmed;
    public event System.Action<NPCController> DeathConfirmed;
    public bool HasConfirmedDeath => deathHandled && isDead;
    private readonly List<GuardIncident> confirmedIncidents = new List<GuardIncident>();
    private System.Collections.ObjectModel.ReadOnlyCollection<GuardIncident> incidentView;
    public IReadOnlyList<GuardIncident> ConfirmedIncidents => incidentView ?? (incidentView = confirmedIncidents.AsReadOnly());
    private bool investigationActive;
    private Sound lastHeardSound;
    private Sound lastReceivedSound;
    public int HearingEventsReceived { get; private set; }
    public Vector3 LastReceivedSoundPosition { get; private set; }
    public string LastHearingResponse { get; private set; } = "No sound delivered";
    private Vector3 investigationPosition; // Snapshot of the event, never a corpse Transform.
    private Vector3 movementDestination;
    private Vector3 patrolAnchor;
    private float behaviourTimer;
    private float? noiseInspectionDuration;
    private float routeRetryTimer;
    private bool returningToAnchor;
    private bool hasTravelDestination;
    private NavMeshPath movementPath;
    private int inspectionPointIndex;
    private int visitedInspectionPoints;

    [Header("Body Perception")]
    [Tooltip("Optional eye Transform. Falls back to the humanoid head, then root + eye height.")]
    [SerializeField] private Transform perceptionOrigin;
    [SerializeField, Min(.1f)] private float fallbackEyeHeight = 1.5f;
    [SerializeField, Min(0f)] private float bodyViewDistance = 9f;
    [SerializeField, Range(0f, 360f)] private float bodyViewAngle = 110f;
    [SerializeField] private LayerMask bodyObstructionMask = ~0;
    [SerializeField, Min(.1f)] private float bodyScanInterval = .3f;
    private float bodyScanTimer;
    private Transform cachedHead;
    private Transform[] bodySamples;
    private readonly RaycastHit[] bodySightHits = new RaycastHit[16];
    private readonly Dictionary<NPCController, Vector3> observedBodies = new Dictionary<NPCController, Vector3>();
    private readonly HashSet<int> observedBodyCarriers = new HashSet<int>();
    private readonly List<NPCController> staleBodyReferences = new List<NPCController>();

    // Observation hooks retain their original contract; confirmed value records feed coordination.
    // The position is a snapshot. The body reference is identity, not a movement target.
    public event System.Action<NPCController, Vector3> BodyDiscovered;
    public NPCController LastDiscoveredBody { get; private set; }
    public Vector3 LastBodyDiscoveryPosition { get; private set; }

    [HideInInspector] public bool heardSomething = false;
    [HideInInspector] public bool isDead;
    public bool IsBeingExecuted { get; private set; }
    private bool deathHandled;
    // Corpses remain active and discoverable after their AI and hitboxes stop.
    public static readonly HashSet<NPCController> DeadBodies = new HashSet<NPCController>();
    public BodyCarry Carrier { get; private set; }
    public BodyHidingSpot HidingSpot { get; internal set; }
    public bool IsBodyHidden => HidingSpot != null && HidingSpot.Contains(this);
    // Paired clips animate the skeleton away from its navigation/death origin.
    public Vector3 BodyPosition
    {
        get
        {
            Animator visual = animator != null ? animator : GetComponent<Animator>();
            Transform hips = visual != null && visual.isHuman ? visual.GetBoneTransform(HumanBodyBones.Hips) : null;
            return hips != null ? hips.position : transform.position;
        }
    }

    public bool TryReserveBody(BodyCarry carrier)
    {
        if (!isDead || !deathHandled || !gameObject.activeInHierarchy || IsBodyHidden || Carrier != null || carrier == null)
            return false;
        Carrier = carrier;
        return true;
    }

    public void ReleaseBody(BodyCarry carrier)
    {
        if (Carrier == carrier) Carrier = null;
    }

    void OnEnable()
    {
        if (!isDead && !allNPCs.Contains(this))
            allNPCs.Add(this);
    }

    void OnDisable()
    {
        allNPCs.Remove(this);
        if (!investigationPaused && searchCoordinator != null)
            ReleaseSearchJob(false, true);
    }

    void OnDestroy()
    {
        allNPCs.Remove(this);
        DeadBodies.Remove(this);
        ReleaseSearchJob(false, false);
    }
    private bool resumeAfterExecution;
    private bool fovWasActiveBeforeExecution;
    public GameObject deathCanvas;

    public bool isFiring = false;
    [HideInInspector] public float fireRate = 60f;
    private float nextTimeToFire = 0f;
    private float shootingRange;
    private Weapon weapon;

    public static List<NPCController> allNPCs = new List<NPCController>();

    #endregion

    [HideInInspector] public float initialPatrolSpeed;
    [HideInInspector] public float initialChaseSpeed;
    [HideInInspector] public float initialAcceleration;
    [HideInInspector] public float initialAnimatorSpeed;

    // Start is called before the first frame update
    void Start()
    {
        minimapIcon.color = aliveColor;
        textDamageManager = Object.FindFirstObjectByType<UltimateTextDamageManager>();

        weapon = GetComponent<Weapon>();
        shootingRange = weapon.shootingRange;

        navMeshAgent = GetComponent<NavMeshAgent>();
        movementPath = new NavMeshPath();
        animator = GetComponent<Animator>();
        patrolSpeed = navMeshAgent.speed;
        initialPatrolSpeed = patrolSpeed;
        initialChaseSpeed = chaseSpeed;
        initialAnimatorSpeed = animator.speed;
        initialAcceleration = navMeshAgent.acceleration;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        target = playerObject != null ? playerObject.transform : null;
        cachedHead = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        bodyScanTimer = Random.Range(0f, Mathf.Max(.1f, bodyScanInterval));
        GuardAlertCoordinator.For(this);

        waypoints = waypoints == null ? new Waypoint[0] : waypoints.Where(waypoint => waypoint != null).ToArray();
        patrolAnchor = transform.position;
        if (waypoints.Length > 0)
        {
            enemyState = EnemyState.Patrol;
            SetNextWaypointIndex();
            PatrolToDestination();
        }
        else
        {
            // A stationary enemy is still a valid detection and takedown target.
            enemyState = EnemyState.Idle;
            animator.SetFloat(BLENDSTATE, 0f);
        }



    }

    // Update is called once per frame
    void Update()
    {
        if (isDead)
        {
            Die();
            return;
        }
        if (IsBeingExecuted)
            return;
        if (!navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
            return;
        UpdateHeightenedPatrol();
        if (resumeAfterExecution)
        {
            resumeAfterExecution = false;
            ReturnToPatrol();
        }

        // Perception can pre-empt investigation, but noise never pre-empts combat.
        if (detectPlayer && target != null)
        {
            if (observedHostileActivity)
            {
                CurrentInvestigationOutcome = InvestigationOutcome.HostileActivityConfirmed;
                RecordIncident(observedHostileEvidence, target.GetInstanceID(), lastKnownPosition);
                if (isDead || IsBeingExecuted || !isActiveAndEnabled) return;
            }
            if ((respondingToPlayerAlert || observedHostileActivity) &&
                (!IsInCombat || enemyState == EnemyState.Alert))
                SwitchToShooting();
            else if (!IsInCombat)
                StartAlerting();
        }

        if (IsInCombat && enemyState != EnemyState.Alert)
            TryAlertNearestGuard();

        if (!IsInCombat)
        {
            bodyScanTimer -= Time.deltaTime;
            // During a cutscene patrols may walk, but nothing is discovered.
            if (bodyScanTimer <= 0f && !investigationPaused)
            {
                bodyScanTimer = Mathf.Max(.1f, bodyScanInterval);
                ScanBodies();
                // A discovery subscriber may reserve/disable/kill this guard.
                if (isDead || IsBeingExecuted || !isActiveAndEnabled)
                    return;
            }
        }

        // Exactly one behaviour owns the agent on each update.
        switch (enemyState)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;
            case EnemyState.ReactingToSound:
                navMeshAgent.isStopped = true;
                FaceIncident();
                behaviourTimer += Time.deltaTime;
                if (behaviourTimer >= reactionDuration)
                    ApproachIncident();
                break;
            case EnemyState.UnresolvedSuspicion:
                navMeshAgent.isStopped = true;
                FaceIncident();
                behaviourTimer += Time.deltaTime;
                if (behaviourTimer >= unresolvedWaitDuration)
                    ReturnToPatrol();
                break;
            case EnemyState.SoundDetected:
            case EnemyState.RespondingToPlayerAlert:
            case EnemyState.ReturningToPatrol:
                UpdateTravel();
                break;
            case EnemyState.Idle:
                navMeshAgent.isStopped = true;
                break;
            case EnemyState.Inspecting:
                navMeshAgent.isStopped = true;
                if (IsCoordinatedResponder && searchJob.Kind == GuardSearchJobKind.WatchExit && searchJob.FacingDirection.sqrMagnitude > .001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(searchJob.FacingDirection), navMeshAgent.angularSpeed * Time.deltaTime);
                else transform.Rotate(Vector3.up, Mathf.Min(navMeshAgent.angularSpeed, 90f) * Time.deltaTime, Space.World);
                behaviourTimer += Time.deltaTime;
                if (behaviourTimer >= (noiseInspectionDuration ?? inspectionDuration))
                    VisitNextInspectionPoint();
                break;
            case EnemyState.Alert:
                navMeshAgent.isStopped = true;
                alertTimer += Time.deltaTime;
                if (alertTimer >= alertDuration)
                {
                    if (detectPlayer && Weapon.GlassBetween(transform.position, target.position)) StartChasing();
                    else if (detectPlayer) SwitchToShooting();
                    else SearchLastObservation();
                }
                break;
            case EnemyState.ShootAtSight:
                navMeshAgent.isStopped = true;
                if (target == null || target.GetComponent<PlayerHealth>().isDead)
                {
                    ReturnToPatrol();
                    break;
                }
                if (!detectPlayer)
                {
                    SearchLastObservation();
                    break;
                }
                // Behind glass there is nothing to shoot at: go round it.
                if (Vector3.Distance(transform.position, lastKnownPosition) > noiseResponseDistance ||
                    Weapon.GlassBetween(transform.position, target.position))
                {
                    StartChasing();
                    break;
                }
                if (Time.time >= nextTimeToFire)
                {
                    nextTimeToFire = Time.time + 1f / fireRate;
                    ShootAtTarget();
                }
                break;
            case EnemyState.Chase:
                if (target == null || target.GetComponent<PlayerHealth>().isDead)
                {
                    ReturnToPatrol();
                    break;
                }
                if (!detectPlayer)
                    SearchLastObservation();
                else if (Vector3.Distance(transform.position, lastKnownPosition) <= shootingRange &&
                         !Weapon.GlassBetween(transform.position, target.position))
                    SwitchToShooting();
                else
                {
                    ChaseTarget();
                    distanceCovered += navMeshAgent.velocity.magnitude * Time.deltaTime;
                    if (distanceCovered >= chaseDistanceThreshold)
                        ReturnToPatrol();
                }
                break;
        }
    }

    private bool IsInCombat => isAlerting || isChasing || isFiring ||
        enemyState == EnemyState.Alert || enemyState == EnemyState.Chase ||
        enemyState == EnemyState.ShootAtSight;

    void UpdatePatrol()
    {
        if (currentWaypoint == null)
            return;
        if (currentWaypoint.IsOccupied() && currentWaypoint.GetVisitingNPC() != gameObject)
        {
            FindUnoccupiedWaypoint();
            return;
        }
        currentWaypoint.Occupy(gameObject);
        if (navMeshAgent.pathPending)
            return;
        if (navMeshAgent.isPathStale || (navMeshAgent.hasPath && navMeshAgent.pathStatus != NavMeshPathStatus.PathComplete))
        {
            ReturnToPatrol();
            return;
        }
        if (!navMeshAgent.hasPath && !HasArrived())
        {
            PatrolToDestination(); // Rebuild a discarded path after the existing pause flow.
            return;
        }
        // A guard who is already standing here stays arrived when someone brushes him aside;
        // otherwise he is stopped, never arrives, and never walks on.
        if (!(isIdling && navMeshAgent.isStopped) && !HasArrived())
        {
            YieldWhenBlocked();
            return;
        }
        blockedTimer = 0f;
        navMeshAgent.isStopped = true;
        animator.SetFloat(BLENDSTATE, 0f);
        if (!isIdling)
        {
            isIdling = true;
            idleTimer = 0f;
        }
        idleTimer += Time.deltaTime;
        if (idleTimer < currentWaypoint.idleDuration * (IsHeightenedPatrol ? heightenedIdleMultiplier : 1f))
            return;
        isIdling = false;
        ReleaseCurrentWaypoint();
        SetNextWaypointIndex();
        PatrolToDestination();
    }

    // Two guards can still meet where there is no room to pass. One of them turns
    // back to an earlier stop, so neither walks on the spot against the other.
    void YieldWhenBlocked()
    {
        // Avoidance lets guards squeeze through each other where they cannot pass,
        // so decide before they meet rather than after they have stopped.
        NPCController oncoming = FindOncomingInNarrows();
        if (oncoming != null && oncoming.GetInstanceID() < GetInstanceID() && TurnBackFrom(oncoming, false))
            return;
        if (navMeshAgent.isStopped || !navMeshAgent.hasPath ||
            navMeshAgent.velocity.magnitude > navMeshAgent.speed * .25f)
        {
            blockedTimer = 0f;
            return;
        }
        blockedTimer += Time.deltaTime;
        if (blockedTimer < BlockedDelay)
            return;
        NPCController blocker = FindBlockingGuard();
        if (blocker == null)
            return;
        bool blockerKeepsWay = blocker.navMeshAgent.isStopped ||
            blocker.GetInstanceID() < GetInstanceID();
        if (!blockerKeepsWay && blockedTimer < BlockedLimit)
            return;
        TurnBackFrom(blocker, true);
    }

    bool TurnBackFrom(NPCController blocker, bool allowPassing)
    {
        blockedTimer = 0f;
        Vector3 towardBlocker = blocker.transform.position - transform.position;
        for (int pass = 0; pass < (allowPassing ? 2 : 1); pass++)
        {
            for (int step = 1; step < waypoints.Length; step++)
            {
                int index = (currentWaypointIndex - step + waypoints.Length) % waypoints.Length;
                Waypoint point = waypoints[index];
                if (point == null || point == currentWaypoint ||
                    (point.IsOccupied() && point.GetVisitingNPC() != gameObject) ||
                    // Prefer a stop that leads away from the blocker.
                    (pass == 0 && Vector3.Dot(point.transform.position - transform.position, towardBlocker) > 0f) ||
                    !TrySetDestination(point.transform.position))
                    continue;
                ReleaseCurrentWaypoint();
                currentWaypointIndex = index;
                currentWaypoint = point;
                point.Occupy(gameObject);
                isIdling = false;
                idleTimer = 0f;
                YieldCount++;
                return true;
            }
        }
        return false;
    }

    NPCController FindOncomingInNarrows()
    {
        const float LookAhead = 6f, PassingWidth = 1.4f;
        if (navMeshAgent.isStopped || !navMeshAgent.hasPath)
            return null;
        Vector3 heading = Vector3.ProjectOnPlane(navMeshAgent.velocity, Vector3.up);
        if (heading.sqrMagnitude < .25f)
            return null;
        heading.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, heading);
        foreach (NPCController other in allNPCs)
        {
            if (other == null || other == this || other.isDead || other.navMeshAgent == null || !other.navMeshAgent.enabled)
                continue;
            Vector3 offset = other.transform.position - transform.position;
            if (Mathf.Abs(offset.y) > 2f || offset.sqrMagnitude > LookAhead * LookAhead ||
                Vector3.Dot(offset, heading) <= 0f || Mathf.Abs(Vector3.Dot(offset, side)) > PassingWidth ||
                Vector3.Dot(other.navMeshAgent.velocity.normalized, heading) > -.5f)
                continue;
            // Measure the walkable width where they would meet, and just before it.
            for (int sample = 1; sample <= 2; sample++)
            {
                if (!NavMesh.SamplePosition(transform.position + offset * (sample * .25f), out NavMeshHit centre, 1.5f, navMeshAgent.areaMask))
                    continue;
                NavMesh.Raycast(centre.position, centre.position + side * PassingWidth, out NavMeshHit right, navMeshAgent.areaMask);
                NavMesh.Raycast(centre.position, centre.position - side * PassingWidth, out NavMeshHit left, navMeshAgent.areaMask);
                if (Vector3.Distance(left.position, right.position) < PassingWidth)
                    return other;
            }
        }
        return null;
    }

    NPCController FindBlockingGuard()
    {
        Vector3 heading = Vector3.ProjectOnPlane(navMeshAgent.steeringTarget - transform.position, Vector3.up);
        NPCController nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (NPCController other in allNPCs)
        {
            if (other == null || other == this || other.isDead || other.navMeshAgent == null || !other.navMeshAgent.enabled)
                continue;
            Vector3 offset = other.transform.position - transform.position;
            if (Mathf.Abs(offset.y) > 2f)
                continue;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > WorldRadius + other.WorldRadius + .75f || distance >= nearestDistance ||
                Vector3.Dot(offset, heading) < 0f)
                continue;
            nearest = other;
            nearestDistance = distance;
        }
        return nearest;
    }

    float WorldRadius => navMeshAgent.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));

    void ReleaseCurrentWaypoint()
    {
        if (currentWaypoint != null && currentWaypoint.GetVisitingNPC() == gameObject)
            currentWaypoint.Release();
    }

    // A complete path is required; sampling alone can select another NavMesh island.
    bool TrySetDestination(Vector3 position)
    {
        if (!navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
            return false;
        var filter = new NavMeshQueryFilter {
            agentTypeID = navMeshAgent.agentTypeID, areaMask = navMeshAgent.areaMask
        };
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, destinationSampleRadius, filter) ||
            !navMeshAgent.CalculatePath(hit.position, movementPath) ||
            movementPath.status != NavMeshPathStatus.PathComplete)
            return false;
        if (!navMeshAgent.SetPath(movementPath))
            return false;
        hasTravelDestination = true;
        movementDestination = hit.position;
        navMeshAgent.isStopped = false;
        return true;
    }

    bool HasArrived()
    {
        float tolerance = Mathf.Max(.15f, navMeshAgent.stoppingDistance);
        Vector3 groundPosition = navMeshAgent.nextPosition;
        groundPosition.y -= navMeshAgent.baseOffset * Mathf.Abs(transform.lossyScale.y);
        return hasTravelDestination && !navMeshAgent.pathPending &&
            (!navMeshAgent.hasPath || navMeshAgent.remainingDistance <= tolerance) &&
            Vector3.Distance(groundPosition, movementDestination) <= tolerance + .1f;
    }

    void ReturnToPatrol()
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled)
            return;
        ReleaseSearchJob(false, false);
        investigationActive = false;
        noiseInspectionDuration = null;
        heardSomething = isFiring = isAlerting = isChasing = false;
        respondingToPlayerAlert = hasAlertedNearbyGuard = false;
        alertTimer = distanceCovered = behaviourTimer = routeRetryTimer = 0f;
        weapon.StopShooting();
        if (alertDurationText != null)
        {
            alertDurationText.text = "";
            alertDurationText.fontSize = defaultFontSize;
        }
        minimapIcon.color = aliveColor;
        alertIcon.SetActive(false);
        chaseTargetIcon.SetActive(false);
        navMeshAgent.speed = EffectivePatrolSpeed;
        enemyState = EnemyState.ReturningToPatrol;
        ReleaseCurrentWaypoint();
        TryReturnToRoute();
    }

    void TryReturnToRoute(bool skipCurrent = false)
    {
        hasTravelDestination = false;
        navMeshAgent.ResetPath();
        navMeshAgent.isStopped = true;
        animator.SetFloat(BLENDSTATE, 0f);
        returningToAnchor = waypoints.Length == 0;
        if (returningToAnchor)
        {
            if (TrySetDestination(patrolAnchor))
                animator.SetFloat(BLENDSTATE, .34f);
            return;
        }
        // Prefer the interrupted waypoint, then another reachable point on this route.
        int savedIndex = currentWaypointIndex;
        for (int offset = skipCurrent ? 1 : 0; offset < waypoints.Length; offset++)
        {
            int index = (savedIndex + offset) % waypoints.Length;
            Waypoint point = waypoints[index];
            if (point == null || (point.IsOccupied() && point.GetVisitingNPC() != gameObject) ||
                !TrySetDestination(point.transform.position))
                continue;
            if (index != savedIndex)
            {
                isIdling = false;
                idleTimer = 0f;
            }
            currentWaypointIndex = index;
            currentWaypoint = point;
            point.Occupy(gameObject);
            animator.SetFloat(BLENDSTATE, .34f);
            return;
        }
        // Keep ReturningToPatrol and retry without issuing an invalid movement command.
    }

    void StartAlerting()
    {
        ReleaseSearchJob(false, false, true);
        minimapIcon.color = alertColor;


        ReleaseCurrentWaypoint();
        heardSomething = false;
        enemyState = EnemyState.Alert;
        alertTimer = 0f;
        isAlerting = true;
        animator.SetFloat(BLENDSTATE, 0f);
        navMeshAgent.isStopped = true;
        alertIcon.SetActive(true);
        // The bar over his head fills until he acts; it replaced the bare seconds.
        GuardAlertBar.Show(this, cachedHead);
        // Debug.Log("Alerting");
    }

    void StartChasing()
    {
        minimapIcon.color = alertColor;


        enemyState = EnemyState.Chase;
        isAlerting = isFiring = false;
        isChasing = true;
        weapon.StopShooting();
        ChaseTarget();

        // Debug.Log("Chasing");
    }

    void ChaseTarget()
    {
        minimapIcon.color = alertColor;

        // Only perception callbacks update this snapshot. Avoid repeated requests for a stationary target.
        if (hasPlayerObservation && Time.time >= nextCombatPathRequest && (!hasTravelDestination ||
            (movementDestination - lastKnownPosition).sqrMagnitude > .25f || !navMeshAgent.hasPath))
        {
            nextCombatPathRequest = Time.time + .5f;
            TrySetDestination(lastKnownPosition);
        }

        alertIcon.SetActive(false);
        chaseTargetIcon.SetActive(true);
        navMeshAgent.speed = chaseSpeed;
        animator.SetFloat(BLENDSTATE, 0.67f);
    }

    void SetNextWaypointIndex()
    {
        if (patrolInOrder)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            return;
        }
        // Re-selecting the point we just reached restarts its idle timer and can
        // leave a guard standing still through several consecutive patrol stops.
        if (currentWaypoint != null && waypoints.Length > 1)
            currentWaypointIndex = (currentWaypointIndex + Random.Range(1, waypoints.Length)) % waypoints.Length;
        else
            currentWaypointIndex = Random.Range(0, waypoints.Length);
    }

    // Hand this guard a new patrol from its first stop. A guard busy with something else picks it up afterwards.
    public void StartRoute(Waypoint[] route)
    {
        if (isDead || route == null || route.Length == 0) return;
        ReleaseCurrentWaypoint();
        waypoints = route;
        currentWaypointIndex = 0;
        currentWaypoint = null;
        isIdling = false;
        idleTimer = 0f;
        if (enemyState == EnemyState.Idle) enemyState = EnemyState.Patrol;
        PatrolToDestination();
    }

    public void PatrolToDestination()
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled || enemyState != EnemyState.Patrol ||
            navMeshAgent == null || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
            return;
        if (waypoints.Length == 0)
        {
            currentWaypoint = null;
            enemyState = EnemyState.Idle;
            navMeshAgent.isStopped = true;
            animator.SetFloat(BLENDSTATE, 0f);
            return;
        }
        currentWaypoint = waypoints[currentWaypointIndex];
        if (currentWaypoint == null || !TrySetDestination(currentWaypoint.transform.position))
        {
            ReturnToPatrol();
            return;
        }
        navMeshAgent.speed = EffectivePatrolSpeed;
        animator.SetFloat(BLENDSTATE, .34f);
    }

    void FindUnoccupiedWaypoint()
    {
        if (enemyState != EnemyState.Patrol)
            return;
        // Reuse the same reachable-route selection, without a delayed movement coroutine.
        ReleaseCurrentWaypoint();
        enemyState = EnemyState.ReturningToPatrol;
        behaviourTimer = routeRetryTimer = 0f;
        TryReturnToRoute();
    }

    public void DetectedPlayer(bool _detectPlayer)
    {
        if (isDead || IsBeingExecuted)
            return;
        if (_detectPlayer && !detectPlayer && target != null) PlayerDetectionCount++;
        detectPlayer = _detectPlayer;
        observedHostileActivity = false;
        if (detectPlayer && target != null)
        {
            lastKnownPosition = target.position;
            hasPlayerObservation = true;
            PlayerScript player = target.GetComponent<PlayerScript>();
            observedHostileActivity = player != null && (player.IsAttacking || player.IsCarryingBody);
            if (observedHostileActivity)
                observedHostileEvidence = player.IsAttacking ? GuardEvidence.Takedown : GuardEvidence.BodyCarrying;
        }
    }

    // Someone the player is protecting came into view. It counts as the player being seen,
    // but the guard goes to where that person was. Returns true for a new sighting.
    public bool SpotCompanion(Vector3 position)
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled || target == null || detectPlayer) return false;
        bool moved = (lastKnownPosition - position).sqrMagnitude > 1f;
        lastKnownPosition = position;
        hasPlayerObservation = true;
        if (enemyState == EnemyState.Alert) return false;
        if (respondingToPlayerAlert || IsInCombat)
        {
            if (moved) SearchLastObservation();
            return false;
        }
        PlayerDetectionCount++;
        StartAlerting();
        return true;
    }

    void TryAlertNearestGuard()
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled || target == null ||
            (target.TryGetComponent(out PlayerHealth health) && health.isDead) ||
            hasAlertedNearbyGuard || !detectPlayer || !hasPlayerObservation || nearbyAlertRadius <= 0f ||
            Time.time < nextNearbyAlertAttempt)
            return;
        nextNearbyAlertAttempt = Time.time + 2f;
        var coordinator = GuardAlertCoordinator.For(this);
        hasAlertedNearbyGuard = coordinator != null && coordinator.Report(this,
            new GuardIncident(target.GetInstanceID(), GuardEvidence.IdentifiedPlayer, lastKnownPosition));
    }

    bool CanReachPlayerReport(Vector3 position)
    {
        var filter = new NavMeshQueryFilter {
            agentTypeID = navMeshAgent.agentTypeID, areaMask = navMeshAgent.areaMask
        };
        return NavMesh.SamplePosition(position, out NavMeshHit hit, destinationSampleRadius, filter) &&
            navMeshAgent.CalculatePath(hit.position, movementPath) &&
            movementPath.status == NavMeshPathStatus.PathComplete;
    }

    void ShootAtTarget()
    {
        if (!detectPlayer || target == null) return;
        enemyState = EnemyState.ShootAtSight;
        animator.SetFloat(BLENDSTATE, 1f);
        weapon.Shoot(target);
        weapon.AlignWithEnemy(target);
        if (target.GetComponent<PlayerHealth>().isDead == true)
        {
            target.gameObject.layer = LayerMask.NameToLayer("Default");
            weapon.StopShooting();
        }

    }


    void SwitchToShooting()
    {
        ReleaseSearchJob(false, false, true);
        ReleaseCurrentWaypoint();
        heardSomething = isAlerting = isChasing = false;
        alertTimer = 0f;
        if (alertDurationText != null)
        {
            alertDurationText.text = "";
            alertDurationText.fontSize = defaultFontSize;
        }
        enemyState = EnemyState.ShootAtSight;
        isFiring = true;
        minimapIcon.color = alertColor;
        alertIcon.SetActive(false);
        chaseTargetIcon.SetActive(true);
        animator.SetFloat(BLENDSTATE, 1f);
        navMeshAgent.isStopped = true;
        if (detectPlayer && target != null && hasPlayerObservation)
            RecordIncident(GuardEvidence.IdentifiedPlayer, target.GetInstanceID(), lastKnownPosition);
        if (isDead || IsBeingExecuted || !isActiveAndEnabled) return;
        TryAlertNearestGuard();
    }

    public void RespondToSound(Sound sound)
    {
        if (sound == null) return;
        if (!ReferenceEquals(lastReceivedSound, sound))
        {
            lastReceivedSound = sound;
            HearingEventsReceived++;
            LastReceivedSoundPosition = sound.pos;
        }
        if (sound != null && sound.SubjectInstanceId != 0 && !isDead && !IsBeingExecuted && isActiveAndEnabled &&
            (sound.soundType == Sound.SoundType.Interesting || sound.soundType == Sound.SoundType.Danger))
            GuardAlertCoordinator.For(this)?.RememberBodySound(sound.SubjectInstanceId, sound.pos);
        if (isDead || IsBeingExecuted || !isActiveAndEnabled)
        { LastHearingResponse = "Dead, executing or disabled"; return; }
        if (IsInCombat || respondingToPlayerAlert || detectPlayer)
        { LastHearingResponse = "Keeping direct player/combat response"; return; }
        if (IsCoordinatedResponder)
        { LastHearingResponse = "Keeping assigned incident search job"; return; }
        if (navMeshAgent == null || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
        { LastHearingResponse = "Cannot investigate: navigation unavailable"; return; }
        if (sound.soundType != Sound.SoundType.Interesting && sound.soundType != Sound.SoundType.Danger)
        { LastHearingResponse = "Ignoring non-suspicious sound category"; return; }

        // Both existing audible categories are evidence of a noise, never body confirmation.
        // Duplicate collider callbacks for this event must not restart inspection.
        if (ReferenceEquals(lastHeardSound, sound))
            return;
        lastHeardSound = sound;
        if (investigationActive && CurrentInvestigationOutcome != InvestigationOutcome.None)
        { LastHearingResponse = "Keeping confirmed local evidence"; return; }
        LastHearingResponse = "Investigating heard position";
        BeginInvestigation(sound.pos, true, inspectionDurationOverride: sound.InspectionDuration);
    }

    void BeginInvestigation(Vector3 position, bool fromSound, InvestigationOutcome outcome = InvestigationOutcome.None,
        float? inspectionDurationOverride = null)
    {
        investigationActive = true;
        noiseInspectionDuration = inspectionDurationOverride;
        CurrentInvestigationOutcome = outcome;
        investigationPosition = position;
        heardSomething = fromSound;
        inspectionPointIndex = visitedInspectionPoints = 0;
        behaviourTimer = routeRetryTimer = 0f;
        ReleaseCurrentWaypoint();
        navMeshAgent.ResetPath();
        navMeshAgent.isStopped = true;
        navMeshAgent.velocity = Vector3.zero;
        animator.SetFloat(BLENDSTATE, 0f);
        minimapIcon.color = alertColor;
        alertIcon.SetActive(true);
        chaseTargetIcon.SetActive(false);
        if (fromSound && reactionDuration > 0f)
            enemyState = EnemyState.ReactingToSound;
        else
            ApproachIncident();
    }

    void FaceIncident()
    {
        Vector3 direction = investigationPosition - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), navMeshAgent.angularSpeed * Time.deltaTime);
    }

    void ApproachIncident()
    {
        enemyState = respondingToPlayerAlert ? EnemyState.RespondingToPlayerAlert : EnemyState.SoundDetected;
        behaviourTimer = routeRetryTimer = 0f;
        navMeshAgent.speed = respondingToPlayerAlert ? chaseSpeed : Mathf.Max(.1f, investigationSpeed);
        if (TrySetDestination(IsCoordinatedResponder ? searchJob.Destination : investigationPosition))
            animator.SetFloat(BLENDSTATE, respondingToPlayerAlert ? .67f : .34f);
        else if (IsCoordinatedResponder)
            FailSearchJob();
        else
            VisitNextInspectionPoint();
    }

    void VisitNextInspectionPoint()
    {
        if (noiseInspectionDuration.HasValue)
        {
            FinishInvestigation();
            return;
        }
        // A coordinated responder owns one reserved stop until the shared search expires.
        // Existing local sound investigations retain their original inspection route.
        if (IsCoordinatedResponder)
        {
            int revision = searchJob.Revision;
            searchCoordinator.RefreshInspection(this);
            if (!IsCoordinatedResponder || searchJob.Revision != revision || enemyState != EnemyState.Inspecting) return;
            if (searchJob.IsPatrolRevisit || searchCoordinator.Escalation != GuardEscalation.LocalInvestigation)
            {
                behaviourTimer = 0f;
                return;
            }
        }
        while (inspectionPoints != null && inspectionPointIndex < inspectionPoints.Length &&
            visitedInspectionPoints < maxInspectionPoints)
        {
            Transform point = inspectionPoints[inspectionPointIndex++];
            if (point == null || !point.gameObject.activeInHierarchy ||
                (point.position - investigationPosition).sqrMagnitude > inspectionRadius * inspectionRadius)
                continue;
            // Each marker is attempted once per incident. Never insert it into the patrol array.
            if (!TrySetDestination(point.position))
                continue;
            visitedInspectionPoints++;
            behaviourTimer = routeRetryTimer = 0f;
            enemyState = respondingToPlayerAlert ? EnemyState.RespondingToPlayerAlert : EnemyState.SoundDetected;
            navMeshAgent.speed = respondingToPlayerAlert ? chaseSpeed : Mathf.Max(.1f, investigationSpeed);
            animator.SetFloat(BLENDSTATE, respondingToPlayerAlert ? .67f : .34f);
            return;
        }
        FinishInvestigation();
    }

    void RecordIncident(GuardEvidence evidence, int subject, Vector3 position)
    {
        var record = new GuardIncident(subject, evidence, position);
        for (int index = 0; index < confirmedIncidents.Count; index++)
        {
            GuardIncident previous = confirmedIncidents[index];
            if (previous.SubjectInstanceId != subject || previous.Evidence != evidence) continue;
            if ((previous.ObservedPosition - position).sqrMagnitude < 4f) return;
            confirmedIncidents[index] = record;
            IncidentConfirmed?.Invoke(record);
            ShareIncident(record);
            return;
        }
        confirmedIncidents.Add(record);
        IncidentConfirmed?.Invoke(record);
        ShareIncident(record);
    }

    void SearchLastObservation()
    {
        weapon.StopShooting();
        isFiring = isAlerting = isChasing = false;
        if (!hasPlayerObservation) { ReturnToPatrol(); return; }
        var outcome = CurrentInvestigationOutcome;
        respondingToPlayerAlert = true; // Keep the existing confirmed-report movement/priority.
        hasAlertedNearbyGuard = true;
        BeginInvestigation(lastKnownPosition, false, outcome);
    }

    void FinishInvestigation()
    {
        if (IsCoordinatedResponder)
        {
            searchCoordinator.CompleteLocalSearch(this);
            return;
        }
        var outcome = CurrentInvestigationOutcome == InvestigationOutcome.None
            ? InvestigationOutcome.Unresolved : CurrentInvestigationOutcome;
        LastInvestigationOutcome = CurrentInvestigationOutcome = outcome;
        investigationActive = false;
        if (!noiseInspectionDuration.HasValue && outcome == InvestigationOutcome.Unresolved &&
            unresolvedSuspicionBehaviour == UnresolvedSuspicionBehaviour.WaitThenReturnToPatrol && unresolvedWaitDuration > 0f)
        {
            navMeshAgent.ResetPath();
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
            animator.SetFloat(BLENDSTATE, 0f);
            behaviourTimer = 0f;
            enemyState = EnemyState.UnresolvedSuspicion;
        }
        else ReturnToPatrol();
        InvestigationCompleted?.Invoke(outcome, investigationPosition);
    }

    void CacheBodySamples()
    {
        if (animator == null || !animator.isHuman)
            return;
        bodySamples = new[] {
            animator.GetBoneTransform(HumanBodyBones.Hips),
            animator.GetBoneTransform(HumanBodyBones.Chest),
            animator.GetBoneTransform(HumanBodyBones.Head)
        };
    }

    void ScanBodies()
    {
        staleBodyReferences.Clear();
        foreach (var entry in observedBodies)
            if (entry.Key == null) staleBodyReferences.Add(entry.Key);
        foreach (var stale in staleBodyReferences) observedBodies.Remove(stale);
        float viewDistance = bodyViewDistance * (IsHeightenedPatrol ? heightenedViewMultiplier : 1f);
        if (viewDistance <= 0f || bodyViewAngle <= 0f)
            return;
        Vector3 eye = perceptionOrigin != null ? perceptionOrigin.position :
            (cachedHead != null ? cachedHead.position :
                transform.position + Vector3.up * fallbackEyeHeight * Mathf.Abs(transform.lossyScale.y));
        float cosine = Mathf.Cos(bodyViewAngle * .5f * Mathf.Deg2Rad);
        foreach (NPCController body in DeadBodies)
        {
            if (body == null || body == this || !body.isDead || !body.gameObject.activeInHierarchy || body.IsBodyHidden)
                continue;
            Vector3 observedPosition = body.transform.position;
            bool visibleCarrier = body.Carrier != null && detectPlayer && target == body.Carrier.transform;
            bool newCarrier = visibleCarrier && !observedBodyCarriers.Contains(body.GetInstanceID());
            // Repeated views of the same stationary body do not restart a completed inspection.
            // A later directly observed relocation of >= 2m is new local evidence.
            if (observedBodies.TryGetValue(body, out Vector3 previous) &&
                (observedPosition - previous).sqrMagnitude < 4f && !newCarrier)
                continue;
            int samples = body.bodySamples != null ? body.bodySamples.Length : 1;
            for (int index = 0; index < samples; index++)
            {
                Transform bone = body.bodySamples != null ? body.bodySamples[index] : null;
                Vector3 sample = bone != null ? bone.position :
                    body.transform.position + Vector3.up * .15f * Mathf.Abs(body.transform.lossyScale.y);
                Vector3 delta = sample - eye;
                float squaredDistance = delta.sqrMagnitude;
                if (squaredDistance > viewDistance * viewDistance)
                    continue;
                // Viewing cone is horizontal; low fallen bodies remain visible from standing eyes.
                Vector3 flatDirection = new Vector3(delta.x, 0f, delta.z);
                Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z);
                if (flatDirection.sqrMagnitude > .001f &&
                    Vector3.Dot(flatForward.normalized, flatDirection.normalized) < cosine)
                    continue;
                if (!BodySampleIsVisible(eye, sample, body))
                    continue;
                observedBodies[body] = observedPosition;
                LastDiscoveredBody = body;
                LastBodyDiscoveryPosition = observedPosition;
                // Evidence can be recorded without diverting a higher-priority player report.
                RecordIncident(GuardEvidence.Body, body.GetInstanceID(), observedPosition);
                if (newCarrier && !isDead && !IsBeingExecuted && isActiveAndEnabled)
                {
                    observedBodyCarriers.Add(body.GetInstanceID());
                    RecordIncident(GuardEvidence.BodyCarrying, body.GetInstanceID(), observedPosition);
                }
                if (isDead || IsBeingExecuted || !isActiveAndEnabled) return;
                BodyDiscovered?.Invoke(body, observedPosition);
                return; // One new discovery per scan; safe even if a subscriber changes the registry.
            }
        }
    }

    bool BodySampleIsVisible(Vector3 eye, Vector3 sample, NPCController body)
    {
        Vector3 delta = sample - eye;
        float distance = delta.magnitude;
        if (distance < .01f)
            return true;
        int count = Physics.RaycastNonAlloc(eye, delta / distance, bodySightHits, distance,
            bodyObstructionMask, QueryTriggerInteraction.Ignore);
        // A saturated buffer cannot prove an unobstructed view. Stay conservative.
        if (count == bodySightHits.Length)
            return false;
        for (int index = 0; index < count; index++)
        {
            Transform hit = bodySightHits[index].transform;
            if (!hit.IsChildOf(transform) && !hit.IsChildOf(body.transform))
                return false;
        }
        return true;
    }

    void UpdateTravel()
    {
        behaviourTimer += Time.deltaTime;
        bool returning = enemyState == EnemyState.ReturningToPatrol;
        if (returning && hasTravelDestination && !returningToAnchor && currentWaypoint != null &&
            currentWaypoint.IsOccupied() && currentWaypoint.GetVisitingNPC() != gameObject)
        {
            TryReturnToRoute();
            return;
        }
        if (navMeshAgent.isPathStale ||
            (navMeshAgent.hasPath && navMeshAgent.pathStatus != NavMeshPathStatus.PathComplete) ||
            behaviourTimer >= investigationTravelTimeout)
        {
            if (returning)
            {
                ReleaseCurrentWaypoint();
                TryReturnToRoute(true);
                behaviourTimer = routeRetryTimer = 0f;
            }
            else if (IsCoordinatedResponder)
                FailSearchJob();
            else
                VisitNextInspectionPoint();
            return;
        }
        if (navMeshAgent.pathPending)
            return;
        if (HasArrived())
        {
            navMeshAgent.ResetPath();
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
            animator.SetFloat(BLENDSTATE, 0f);
            behaviourTimer = 0f;
            enemyState = returning ? (returningToAnchor ? EnemyState.Idle : EnemyState.Patrol) : EnemyState.Inspecting;
            return;
        }
        if (returning && !returningToAnchor)
            YieldWhenBlocked();
        if (!navMeshAgent.hasPath)
        {
            // PauseScript disables the agent and drops its path; reconstruct it on resume.
            routeRetryTimer -= Time.deltaTime;
            if (routeRetryTimer > 0f)
                return;
            routeRetryTimer = 2f;
            if (returning)
                TryReturnToRoute();
            else if (!TrySetDestination(movementDestination))
            {
                if (IsCoordinatedResponder) FailSearchJob();
                else VisitNextInspectionPoint();
            }
        }
    }

    public void _DisableScript()
    {
        StartCoroutine(DisableScript(.9f));
    }

    // Both melee variants reserve the victim so AI and another attack cannot take control.
    public bool TryBeginExecution()
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled)
            return false;

        navMeshAgent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        weapon = GetComponent<Weapon>();
        if (animator == null || !animator.isActiveAndEnabled)
            return false;

        IsBeingExecuted = true;
        ReleaseSearchJob(false, false);
        if (fovMesh != null)
        {
            fovWasActiveBeforeExecution = fovMesh.activeSelf;
            fovMesh.SetActive(false);
        }
        StopAllCoroutines();
        isFiring = false;
        isAlerting = false;
        isChasing = false;
        if (weapon != null)
            weapon.DropForExecution();
        if (navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.ResetPath();
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
        }
        animator.SetFloat(BLENDSTATE, 0f);
        BodyCollision.Track(this);
        return true;
    }

    public void CancelExecution()
    {
        if (!IsBeingExecuted || isDead)
            return;

        IsBeingExecuted = false;
        if (fovMesh != null)
            fovMesh.SetActive(fovWasActiveBeforeExecution);
        if (weapon != null)
            weapon.RestoreAfterCancelledExecution();
        // Resume AI on its next update; cancellation can also run during scene teardown.
        resumeAfterExecution = true;
        PairedTakedown.SetAnimatorSelection(animator, false);
        if (animator.isActiveAndEnabled)
            animator.Play("Locomotion", 0, 0f);
        if (navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.isStopped = false;
        }
    }

    public bool CompleteExecution(bool preserveVictimPose, int victimState = 0)
    {
        if (isDead || !IsBeingExecuted)
            return false;

        isDead = true;
        IsBeingExecuted = false;
        PairedTakedown.SetAnimatorSelection(animator, false);
        StopAllCoroutines();
        if (weapon != null)
            weapon.StopShooting();

        if (preserveVictimPose)
        {
            // Keep the fallen pose; playing Death here would replay a second death animation.
            animator.Play(victimState != 0 ? victimState : animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, 1f);
            animator.Update(0f);
            animator.speed = 0f;
        }
        else
        {
            // Death must advance even when the victim's renderers are culled.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play("Death", 0, 0f);
            animator.Update(0f);
        }

        navMeshAgent.enabled = false;
        foreach (Collider hitbox in GetComponentsInChildren<Collider>())
            hitbox.enabled = false;
        if (fovMesh != null)
            fovMesh.SetActive(false);
        if (alertIcon != null)
            alertIcon.SetActive(false);
        if (chaseTargetIcon != null)
            chaseTargetIcon.SetActive(false);
        if (alertDurationText != null)
            alertDurationText.text = "";

        Die();
        enabled = false;
        return true;
    }
    IEnumerator DisableScript(float t)
    {

        yield return new WaitForSeconds(t);
        this.enabled = false;
    }

    void Die()
    {
        if (deathHandled)
            return;
        deathHandled = true;
        ReleaseSearchJob(false, false);
        respondingToPlayerAlert = false;
        StopAllCoroutines();
        heardSomething = isFiring = isAlerting = isChasing = false;
        if (alertIcon != null) alertIcon.SetActive(false);
        if (chaseTargetIcon != null) chaseTargetIcon.SetActive(false);
        if (alertDurationText != null) alertDurationText.text = "";

        Die death = GetComponent<Die>();
        if (death != null)
            death.enabled = true;
        if (deathCanvas != null)
            deathCanvas.SetActive(false);

        this.tag = "Untagged";
        // Call Waypoint script to release if occupied
        if (currentWaypoint != null)
        {
            currentWaypoint.OnNPCDeath(this);
        }
        // Keep the visual and Animator available for the paired carry sequence.
        // Death effects, loot, score and waypoint release still happen only once.
        CacheBodySamples();
        DeadBodies.Add(this);
        if (navMeshAgent != null) navMeshAgent.enabled = false;
        foreach (Collider hitbox in GetComponentsInChildren<Collider>()) hitbox.enabled = false;
        BodyCollision.Track(this);
        if (fovMesh != null) fovMesh.SetActive(false);
        if (weapon != null) weapon.StopShooting();
        enabled = false;
        if (DeathConfirmed != null)
            foreach (System.Action<NPCController> listener in DeathConfirmed.GetInvocationList())
                try { listener(this); } catch (System.Exception error) { Debug.LogException(error, this); }
    }

    // Checkpoint only: the guard is already down. No loot, score, sound or death event happens again.
    internal void RestoreDefeated(Vector3 position, Quaternion rotation)
    {
        if (isDead) return;
        isDead = deathHandled = true;
        ReleaseSearchJob(false, false);
        StopAllCoroutines();
        heardSomething = isFiring = isAlerting = isChasing = detectPlayer = false;
        ReleaseCurrentWaypoint();
        allNPCs.Remove(this);
        if (navMeshAgent == null) navMeshAgent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>();
        navMeshAgent.enabled = false;
        foreach (Collider hitbox in GetComponentsInChildren<Collider>()) hitbox.enabled = false;
        if (fovMesh != null) fovMesh.SetActive(false);
        if (alertIcon != null) alertIcon.SetActive(false);
        if (chaseTargetIcon != null) chaseTargetIcon.SetActive(false);
        if (alertDurationText != null) alertDurationText.text = "";
        if (deathCanvas != null) deathCanvas.SetActive(false);
        Die death = GetComponent<Die>();
        if (death != null && minimapIcon != null) minimapIcon.color = death.deathColor;
        if (weapon != null) weapon.StopShooting();
        tag = "Untagged";
        transform.SetPositionAndRotation(position, rotation);
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Play("Death", 0, 1f);
        animator.Update(0f);
        CacheBodySamples();
        DeadBodies.Add(this);
        enabled = false;
    }
    internal void RestoreDetections(int count) => PlayerDetectionCount = count;

    public void ShowStabText()
    {
        ShowExecutionText(false);
    }

    public void ShowExecutionText(bool pairedTakedown, string hitText = null)
    {
        if (textDamageManager != null && damageTextPos != null)
            textDamageManager.Add(pairedTakedown ? (string.IsNullOrWhiteSpace(hitText) ? "Takedown!" : hitText) :
                damageTexts[Random.Range(0, damageTexts.Length)], damageTextPos, "default");
    }


    // Coordinated search hooks share this component and its legacy MonoScript GUID.

    [Header("Heightened Patrol")]
    [SerializeField, Min(1f)] float heightenedSpeedMultiplier = 1.1f;
    [SerializeField, Range(.1f, 1f)] float heightenedIdleMultiplier = .5f;
    [SerializeField, Min(1f)] float heightenedViewMultiplier = 1.2f;
    float heightenedRemaining;
    bool investigationPaused;
    GuardAlertCoordinator searchCoordinator;
    GuardSearchJob searchJob;
    public bool IsCoordinatedResponder => searchCoordinator != null;
    public GuardSearchJob? ActiveSearchJob => IsCoordinatedResponder ? searchJob : (GuardSearchJob?)null;
    public bool IsHeightenedPatrol => heightenedRemaining > 0f;
    float EffectivePatrolSpeed => patrolSpeed * (IsHeightenedPatrol ? heightenedSpeedMultiplier : 1f);
    internal bool InvestigationPaused => investigationPaused;
    internal float NearbyResponseRadius => nearbyAlertRadius;
    internal Transform[] SearchInspectionPoints => inspectionPoints;
    internal bool SearchNavigationAvailable => navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh;
    internal bool CanAcceptSearchJob => !isDead && !IsBeingExecuted && !resumeAfterExecution &&
        isActiveAndEnabled && !IsInCombat && !detectPlayer && !respondingToPlayerAlert &&
        !IsCoordinatedResponder && movementPath != null && navMeshAgent != null &&
        navMeshAgent.enabled && navMeshAgent.isOnNavMesh;
    internal bool CanAcceptPatrolRevisit => CanAcceptSearchJob && !investigationActive &&
        (enemyState == EnemyState.Patrol || enemyState == EnemyState.Idle);
    internal float SearchClearance => navMeshAgent == null ? .5f :
        (navMeshAgent.radius + navMeshAgent.stoppingDistance) * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));

    internal bool TrySampleSearchDestination(Vector3 position, out Vector3 destination)
    {
        destination = default;
        if (!CanAcceptSearchJob && !(IsCoordinatedResponder && SearchNavigationAvailable &&
            isActiveAndEnabled && !isDead && !IsBeingExecuted && !IsInCombat && !detectPlayer)) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = navMeshAgent.agentTypeID, areaMask = navMeshAgent.areaMask };
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, destinationSampleRadius, filter) ||
            !navMeshAgent.CalculatePath(hit.position, movementPath) || movementPath.status != NavMeshPathStatus.PathComplete)
            return false;
        destination = hit.position;
        return true; // CalculatePath does not replace the agent's current patrol path.
    }

    internal void AcceptSearchJob(GuardAlertCoordinator owner, GuardSearchJob job, Vector3 observedPosition, bool hostile)
    {
        searchCoordinator = owner;
        searchJob = job;
        respondingToPlayerAlert = hostile;
        hasAlertedNearbyGuard = true;
        BeginInvestigation(observedPosition, false, hostile ?
            InvestigationOutcome.HostileActivityConfirmed : InvestigationOutcome.BodyConfirmed);
    }

    // Only the coordinator that issued the reservation may release it.
    internal void EndSearchJob(GuardAlertCoordinator owner, GuardPostSearchBehaviour policy, float heightenedDuration, bool complete, bool deferReturn = false)
    {
        if (searchCoordinator != owner) return;
        searchCoordinator = null;
        if (complete)
        {
            LastInvestigationOutcome = CurrentInvestigationOutcome;
            heightenedRemaining = policy == GuardPostSearchBehaviour.HeightenedPatrol ? Mathf.Max(0f, heightenedDuration) : 0f;
        }
        if (isDead || IsBeingExecuted) return;
        if (deferReturn)
        {
            // Scene teardown may already have destroyed HUD/weapon dependencies.
            // A surviving guard restores its route on its next ordinary Update.
            resumeAfterExecution = true;
            return;
        }
        if (isActiveAndEnabled && navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            Vector3 observed = investigationPosition;
            var outcome = CurrentInvestigationOutcome;
            ReturnToPatrol();
            if (complete) InvestigationCompleted?.Invoke(outcome, observed);
        }
        else resumeAfterExecution = true;
    }

    void ReleaseSearchJob(bool failed, bool returnOnEnable, bool completed = false)
    {
        var owner = searchCoordinator;
        searchCoordinator = null;
        if (owner != null) owner.Release(this, failed, completed);
        if (returnOnEnable && !isDead && !IsBeingExecuted) resumeAfterExecution = true;
    }

    void FailSearchJob()
    {
        ReleaseSearchJob(true, false);
        ReturnToPatrol();
    }

    void ShareIncident(GuardIncident incident)
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled) return;
        var coordinator = GuardAlertCoordinator.For(this);
        if (coordinator != null && coordinator.isActiveAndEnabled)
            coordinator.Report(this, incident);
        else if (incident.Evidence == GuardEvidence.Body && !IsInCombat && !respondingToPlayerAlert)
            BeginInvestigation(incident.ObservedPosition, false, InvestigationOutcome.BodyConfirmed);
    }

    // PauseScript calls this before disabling AI/agents, including its camera transition.
    public void SetInvestigationPaused(bool paused)
    {
        investigationPaused = paused;
        // Resume is also called during scene teardown. An absent coordinator has
        // nothing to unpause; recreating it here can target a scene being unloaded.
        if (paused)
            GuardAlertCoordinator.For(this)?.SetPaused(true);
        else if (GuardAlertCoordinator.TryForScene(gameObject.scene, out var coordinator))
            coordinator.SetPaused(false);
    }

    void UpdateHeightenedPatrol()
    {
        if (heightenedRemaining <= 0f) return;
        heightenedRemaining = Mathf.Max(0f, heightenedRemaining - Time.deltaTime);
        if (enemyState == EnemyState.Patrol || enemyState == EnemyState.ReturningToPatrol)
            navMeshAgent.speed = EffectivePatrolSpeed;
    }

}
