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
    ShootAtSight
}

[RequireComponent(typeof(NavMeshAgent))]
public class NPCController : MonoBehaviour, IHear
{
    #region Variables
    public UltimateTextDamageManager textDamageManager;
    private string[] damageTexts = { "Klshunnk!", "Schlooonnk!", "Schunk!", "Glurnk!", "Sshhlunk!", "Thwump!", "Shlunk!" };
    public Transform damageTextPos;

    public EnemyState enemyState;
    public GameObject fovMesh;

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

    [Tooltip("Alert and Detection Features")]
    private Transform target;
    private bool isChasing = false;
    private bool detectPlayer = false;
    [HideInInspector] public float patrolSpeed;
    [HideInInspector] public float chaseSpeed = 4.1f;

    private Vector3 lastKnownPosition;
    private float chaseDistanceThreshold = 28f;
    private float distanceCovered = 0f;

    private float noiseResponseDistance = 10f;

    [HideInInspector] public bool heardSomething = false;
    [HideInInspector] public bool isDead;
    public bool IsBeingExecuted { get; private set; }
    private bool deathHandled;
    // Corpses remain active and discoverable after their AI and hitboxes stop.
    public static readonly HashSet<NPCController> DeadBodies = new HashSet<NPCController>();
    public BodyCarry Carrier { get; private set; }

    public bool TryReserveBody(BodyCarry carrier)
    {
        if (!isDead || !deathHandled || !gameObject.activeInHierarchy || Carrier != null || carrier == null)
            return false;
        Carrier = carrier;
        return true;
    }

    public void ReleaseBody(BodyCarry carrier)
    {
        if (Carrier == carrier) Carrier = null;
    }

    void OnDestroy() => DeadBodies.Remove(this);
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
        textDamageManager = GameObject.FindObjectOfType<UltimateTextDamageManager>();

        weapon = GetComponent<Weapon>();
        shootingRange = weapon.shootingRange;

        navMeshAgent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        patrolSpeed = navMeshAgent.speed;
        initialPatrolSpeed = patrolSpeed;
        initialChaseSpeed = chaseSpeed;
        initialAnimatorSpeed = animator.speed;
        initialAcceleration = navMeshAgent.acceleration;

        target = GameObject.FindGameObjectWithTag("Player").transform;

        waypoints = waypoints == null ? new Waypoint[0] : waypoints.Where(waypoint => waypoint != null).ToArray();
        if (waypoints.Length > 0)
        {
            SetNextWaypointIndex();
            PatrolToDestination();
        }
        else
        {
            // A stationary enemy is still a valid detection and takedown target.
            enemyState = EnemyState.Idle;
            animator.SetFloat(BLENDSTATE, 0f);
        }

        allNPCs = FindObjectsOfType<NPCController>().Where(npc => npc != this).ToList();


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
        if (resumeAfterExecution)
        {
            resumeAfterExecution = false;
            if (waypoints.Length > 0)
                ReturnToPatrol();
        }

        // Check if the NPC is in the SoundDetected state
        if (enemyState != EnemyState.SoundDetected)
        {
            #region Locomotion
            if (currentWaypoint != null)
            {
                if (!isIdling && !currentWaypoint.IsOccupied())
                {
                    currentWaypoint.Occupy(gameObject);
                }
                else if (!isIdling && currentWaypoint.IsOccupied() && currentWaypoint.GetVisitingNPC() != gameObject)
                {
                    // Find another unoccupied waypoint
                    FindUnoccupiedWaypoint();
                }


                if (navMeshAgent.enabled && !navMeshAgent.pathPending && navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance)
                {
                    if (!isIdling)
                    {
                        animator.SetFloat(BLENDSTATE, 0f);
                        isIdling = true;
                        idleTimer = 0f;
                    }
                    else
                    {
                        idleTimer += Time.deltaTime;
                        if (idleTimer >= currentWaypoint.idleDuration)
                        {
                            isIdling = false;
                            // Release the current waypoint
                            currentWaypoint.Release();
                            SetNextWaypointIndex();
                            SelectedState();
                        }
                    }
                }
            }
            #endregion

            // Check for player detection and initiate alerting if detected
            if (detectPlayer && !isChasing && enemyState != EnemyState.Alert && enemyState != EnemyState.ShootAtSight)
            {
                StartAlerting();
            }

            // Handle alerting behavior
            if (isAlerting)
            {
                alertTimer += Time.deltaTime;
                float remainingTime = alertDuration - alertTimer;

                if (alertDurationText != null)
                {
                    alertDurationText.text = remainingTime.ToString("F2") + "s";
                    // Calculate the scaling factor based on remaining time
                    float scaleFactor = remainingTime / alertDuration;

                    // Calculate the new font size
                    float newFontSize = Mathf.Lerp(0.1f, defaultFontSize, scaleFactor);

                    // Apply the new font size
                    alertDurationText.fontSize = newFontSize;
                }
                if (alertTimer >= alertDuration)
                {
                    alertTimer = 0f;
                    isAlerting = false;
                    isFiring = true;
                    if (alertDurationText != null)
                    {
                        alertDurationText.text = "";
                        alertDurationText.fontSize = defaultFontSize; // Reset font size
                    }
                    // StartChasing();

                }
            }

            if (isFiring == true && Time.time >= nextTimeToFire)
            {
                alertTimer = 0f;
                isAlerting = false;
                nextTimeToFire = Time.time + 1f / fireRate;
                ShootAtTarget();
            }

            if (enemyState == EnemyState.Chase)
            {
                float distanceToPlayer = Vector3.Distance(transform.position, target.position);

                if (distanceToPlayer <= shootingRange && CanSeePlayer())
                {
                    SwitchToShooting();
                }
                else
                {
                    ChaseTarget();

                    // Calculate distance covered during chase
                    distanceCovered += navMeshAgent.velocity.magnitude * Time.deltaTime;

                    // Check if the NPC should return to patrol state
                    if (distanceCovered >= chaseDistanceThreshold)
                    {
                        distanceCovered = 0;
                        ReturnToPatrol();
                    }
                }
            }


        }

        if (detectPlayer == true && enemyState == EnemyState.SoundDetected)
        {
            // StartChasing();
            StartAlerting();
        }

        // Only execute chasing behavior if not in SoundDetected state
        if (enemyState != EnemyState.SoundDetected)
        {
            if (isChasing)
            {
                ChaseTarget();
                // Calculate distance covered during chase
                distanceCovered += navMeshAgent.velocity.magnitude * Time.deltaTime;
                // Check if the NPC should return to patrol state
                if (distanceCovered >= chaseDistanceThreshold)
                {
                    distanceCovered = 0;
                    ReturnToPatrol();
                }
            }
            else if (isFiring && Vector3.Distance(transform.position, target.position) > noiseResponseDistance)
            {
                isFiring = false;
                weapon.StopShooting();
                StartChasing();
            }
        }

    }


    void ReturnToPatrol()
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled)
            return;
        minimapIcon.color = aliveColor;
        weapon.StopShooting();

        // Debug.Log("Returned Patrol by " + name);
        enemyState = EnemyState.Patrol;
        isChasing = false;


        alertIcon.SetActive(false);
        chaseTargetIcon.SetActive(false);

        navMeshAgent.speed = patrolSpeed;

        // Debug.Log("Returning to patrol");

        // Calculate the index of the previous waypoint
        int previousWaypointIndex = currentWaypointIndex - 1;
        if (previousWaypointIndex < 0)
        {
            previousWaypointIndex = waypoints.Length - 1;
        }

        // Set the current waypoint to the previous waypoint
        currentWaypointIndex = previousWaypointIndex;
        SetNextWaypointIndex();
        PatrolToDestination();
    }

    void StartAlerting()
    {
        minimapIcon.color = alertColor;


        enemyState = EnemyState.Alert;
        isAlerting = true;
        animator.SetFloat(BLENDSTATE, 0f);
        navMeshAgent.isStopped = true;
        alertIcon.SetActive(true);
        // Debug.Log("Alerting");
    }

    void StartChasing()
    {
        minimapIcon.color = alertColor;


        enemyState = EnemyState.Chase;
        isChasing = true;

        // Debug.Log("Chasing");
    }

    void ChaseTarget()
    {
        minimapIcon.color = alertColor;

        navMeshAgent.SetDestination(target.position);
        navMeshAgent.isStopped = false;

        alertIcon.SetActive(false);
        chaseTargetIcon.SetActive(true);
        navMeshAgent.speed = chaseSpeed;
        animator.SetFloat(BLENDSTATE, 0.67f);
    }

    private void SelectedState()
    {
        if (enemyState == EnemyState.Idle)
        {
            animator.SetFloat(BLENDSTATE, 0f);
        }
        else
        {
            PatrolToDestination();
        }
    }

    void SetNextWaypointIndex()
    {
        currentWaypointIndex = Random.Range(0, waypoints.Length);
    }

    public void PatrolToDestination()
    {
        if (isDead || IsBeingExecuted)
            return;
        weapon.StopShooting();
        if (waypoints == null || waypoints.Length == 0)
        {
            currentWaypoint = null;
            enemyState = EnemyState.Idle;
            animator.SetFloat(BLENDSTATE, 0f);
            return;
        }

        currentWaypoint = waypoints[currentWaypointIndex];
        navMeshAgent.SetDestination(currentWaypoint.transform.position);
        navMeshAgent.speed = patrolSpeed;
        animator.SetFloat(BLENDSTATE, .34f);

    }

    void FindUnoccupiedWaypoint()
    {
        // Create a list to store unoccupied waypoints
        List<int> unoccupiedIndices = new List<int>();

        // Iterate through all waypoints
        for (int i = 0; i < waypoints.Length; i++)
        {
            // Check if the current waypoint is unoccupied
            if (!waypoints[i].IsOccupied())
            {
                // If unoccupied, add its index to the list of unoccupied indices
                unoccupiedIndices.Add(i);
            }
        }

        // If there are unoccupied waypoints
        if (unoccupiedIndices.Count > 0)
        {
            // Choose a random unoccupied waypoint from the list
            int randomIndex = Random.Range(0, unoccupiedIndices.Count);
            int chosenIndex = unoccupiedIndices[randomIndex];

            // Release the current waypoint
            currentWaypoint.Release();

            // Set the current waypoint to the chosen unoccupied waypoint
            currentWaypointIndex = chosenIndex;
            PatrolToDestination();
        }
        else
        {
            // If no unoccupied waypoints are found, make the NPC idle for a while
            StartCoroutine(IdleForSomeTime());
        }
    }



    IEnumerator IdleForSomeTime()
    {
        // Set NPC state to idle
        isIdling = true;

        // Choose a random duration for idling (you can adjust this as needed)
        float idleDuration = Random.Range(5f, 10f); // Idle for 5 to 10 seconds

        // Wait for the specified idle duration
        yield return new WaitForSeconds(idleDuration);

        // Reset idling state
        isIdling = false;

        // Find another unoccupied waypoint after idling
        FindUnoccupiedWaypoint();
    }


    public void DetectedPlayer(bool _detectPlayer)
    {
        if (isDead || IsBeingExecuted)
            return;
        detectPlayer = _detectPlayer;
        if (detectPlayer)
        {
            // Debug.Log(name + " Detected Player");

        }
        else
        {
            //Debug.Log(gameObject.name + " did not Detect Player");
        }
    }


    void ShootAtTarget()
    {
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

    bool CanSeePlayer()
    {
        // Perform a raycast to check if there are any obstacles between the NPC and the player
        RaycastHit hit;

        if (Physics.Raycast(transform.position, (target.position - transform.position).normalized, out hit, Mathf.Infinity))
        {
            // If the raycast hits the player, return true
            if (hit.transform.CompareTag("Player"))
            {
                return true;
            }
        }

        // If the raycast doesn't hit the player, return false
        return false;
    }

    void SwitchToShooting()
    {
        // Switch the NPC state to shooting
        enemyState = EnemyState.ShootAtSight;
        animator.SetFloat(BLENDSTATE, 1f);

        // Stop the NavMeshAgent from moving
        navMeshAgent.isStopped = true;

        // Start shooting at the player
        weapon.Shoot(target);
        weapon.AlignWithEnemy(target);

        // Check if the player is dead to stop shooting
        if (target.GetComponent<PlayerHealth>().isDead)
        {
            target.gameObject.layer = LayerMask.NameToLayer("Default");
            weapon.StopShooting();
            ReturnToPatrol();
        }
    }

    // Implement RespondToSound method from IHear interface
    public void RespondToSound(Sound sound)
    {
        if (isDead || IsBeingExecuted || !isActiveAndEnabled)
            return;
        if (sound.soundType == Sound.SoundType.Interesting)
        {
            // Debug.Log(name + " has detected sound");
            heardSomething = true;
            enemyState = EnemyState.SoundDetected;
            // Debug.Log("Switched to Sound Detection state");

            //     // If the NPC can't see the player, move towards the sound position
            MoveToSound(sound.pos);
            // }
        }
    }

    private Coroutine moveToSoundCoroutine;

    private void AssignPatrolStateToOthers()
    {
        foreach (NPCController npc in allNPCs)
        {
            // Skip the NPC that reached the sound position
            if (npc == this)
                continue;

            // Assign patrol state to other NPCs
            npc.ReturnToPatrol();
        }
    }


    private void MoveToSound(Vector3 _pos)
    {
        if (isDead)
        {
            navMeshAgent.isStopped = false;
            deathCanvas.SetActive(false);
            navMeshAgent.SetDestination(_pos);
            navMeshAgent.speed = chaseSpeed;
            animator.SetFloat(BLENDSTATE, 0.67f);
        }
        else
        {
            minimapIcon.color = alertColor;
            navMeshAgent.isStopped = false;
            alertIcon.SetActive(true);
            chaseTargetIcon.SetActive(false);
            navMeshAgent.SetDestination(_pos);
            navMeshAgent.speed = chaseSpeed;
            animator.SetFloat(BLENDSTATE, 0.67f);
            StartCoroutine(MonitorSoundPosition(_pos));
        }
    }

    private IEnumerator MonitorSoundPosition(Vector3 soundPosition)
    {
        float startTime = Time.time;
        while (Vector3.Distance(transform.position, soundPosition) > navMeshAgent.stoppingDistance)
        {
            yield return null;

            // Check if it's taking too long to reach the sound position
            if (Time.time - startTime > 8f)
            {
                // Debug.Log("Taking too long to reach sound position. Reverting back to patrol.");
                AssignPatrolStateToOthers();
                animator.SetFloat(BLENDSTATE, 0f); // Switch the animator state to idle
                moveToSoundCoroutine = null;
                alertIcon.SetActive(false);
                ReturnToPatrol();
                yield break; // Exit the coroutine
            }
        }

        // NPC has reached the sound position within the allowed time
        AssignPatrolStateToOthers();
        animator.SetFloat(BLENDSTATE, 0f); // Switch the animator state to idle
        moveToSoundCoroutine = null;

        // Wait for a while before returning to patrol
        yield return new WaitForSeconds(10f); // Adjust this time as needed
        alertIcon.SetActive(false);
        ReturnToPatrol();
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
            weapon.StopShooting();
        if (navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.ResetPath();
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
        }
        animator.SetFloat(BLENDSTATE, 0f);
        return true;
    }

    public void CancelExecution()
    {
        if (!IsBeingExecuted || isDead)
            return;

        IsBeingExecuted = false;
        if (fovMesh != null)
            fovMesh.SetActive(fovWasActiveBeforeExecution);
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
        DeadBodies.Add(this);
        if (navMeshAgent != null) navMeshAgent.enabled = false;
        foreach (Collider hitbox in GetComponentsInChildren<Collider>()) hitbox.enabled = false;
        if (fovMesh != null) fovMesh.SetActive(false);
        if (weapon != null) weapon.StopShooting();
        enabled = false;
    }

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


}
