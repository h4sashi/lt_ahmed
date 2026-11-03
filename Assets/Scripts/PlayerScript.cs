using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class PlayerScript : MonoBehaviour
{
    const string BLEND = "Action";
    const string STAB = "Stab";
    const string RUN = "Run";
    const string TAKEDOWN = "Takedown";
    const string STAB_STATE = "Base Layer.Stabbing";
    const string ATTACKER_STATE = "Base Layer.Ninja_Sneak_Attack_BreakNeck_Attacker";
    const string VICTIM_STATE = "Base Layer.Ninja_Sneak_Attack_BreakNeck_Victim";

    NavMeshAgent agent;
    [SerializeField] float stoppingDistance = 1.2f;
    private float defaultSpeed;
    private float angularSpeed;
    private float acceleration;

    Animator animator;

    [Header("Movement")]
    [SerializeField] ParticleSystem clickEffect;
    [SerializeField] LayerMask clickableLayers;
    [SerializeField] LayerMask enemyLayer;
    [SerializeField] GameObject linePrefab; // Reference to the sprite prefab
    [SerializeField] Material deathTrailMaterial;
    private Vector3 lastPosition;
    [HideInInspector] public GameObject lineRenderer; // Reference to the instantiated line sprite

    [SerializeField] float lookRotationSpeed = 8f;

    public float killDistance = 10f;
    public float distanceToKill;

    bool isFollowingEnemy = false;
    public bool IsAttacking { get; private set; }
    Coroutine followRoutine;
    Coroutine attackRoutine;
    NPCController activeEnemy;
    Animator victimAnimator;
    bool playingTakedown;
    bool playerRootMotion, victimRootMotion;
    float victimAnimationSpeed;
    float takedownSpeedRatio = 1f;
    AnimatorCullingMode playerCulling, victimCulling;
    AnimatorUpdateMode victimUpdateMode;
    bool combatPaused;
    float pausedAnimationSpeed;

    public float stabAnimationDuration = 2f;

    [Header("Optional Break Neck Takedown")]
    [Tooltip("Use the paired break-neck animations instead of stab/death. Missing animation states fall back to stabbing.")]
    public bool enableBreakNeckTakedown = false;
    [Tooltip("Extra reach beyond the actors' navigation radii. Both melee variants use the same rear range.")]
    [SerializeField, Min(0f)] float meleeContactTolerance = 0.35f;
    [Tooltip("Width of the attack cone behind the enemy, in degrees.")]
    [SerializeField, Range(1f, 180f)] float rearAttackAngle = 120f;
    [Tooltip("Allow different character root heights without attacking enemies on another floor.")]
    [SerializeField, Min(0f)] float maxAttackHeightDifference = 1.5f;
    [Tooltip("Attacker position relative to the victim's facing direction, in world metres. Negative Z is behind the victim.")]
    [SerializeField] Vector3 takedownOffset = new Vector3(0f, 0f, -0.7f);
    [SerializeField] AudioSource takedownSfx;

    [SerializeField] private TriggerSound _npc;
    [SerializeField] AudioSource stabSfx;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        defaultSpeed = agent.speed;
        angularSpeed = agent.angularSpeed;
        acceleration = agent.acceleration;
    }

    void Start()
    {
        Time.timeScale = 1;
    }

    void Update()
    {
        if (combatPaused)
            return;
        // Check for left mouse button or touch input
        if (!IsAttacking && Time.timeScale > 0f && (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)))
        {
            Vector2 inputPosition = Input.GetMouseButtonDown(0) ? Input.mousePosition : Input.GetTouch(0).position;
            ClickToMove(inputPosition);
        }

        if (!IsAttacking)
        {
            FaceTarget();
            SetAnimation();
        }

        // Update line renderer while player is moving
        if (agent.velocity != Vector3.zero)
            UpdateLineRenderer();

        // Manually update the agent's position using unscaled delta time
        float timeScale = Mathf.Max(Time.timeScale, 0.0001f);
        float adjustedSpeed = IsAttacking ? 0f : defaultSpeed / timeScale;
        agent.speed = adjustedSpeed;
        float adjustedAngularSpeed = angularSpeed / timeScale;
        agent.angularSpeed = adjustedAngularSpeed;
        float adjustedAcceleration = acceleration / timeScale;
        agent.acceleration = adjustedAcceleration;


    }

    void ClickToMove(Vector2 inputPosition)
    {
        // Both melee variants own input until completion or cancellation.
        if (IsAttacking || !agent.enabled || !agent.isOnNavMesh || Camera.main == null)
            return;

        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(inputPosition);
        agent.isStopped = false;

        if (Physics.Raycast(ray, out hit, 100, clickableLayers))
        {
            NPCController enemy = hit.collider.GetComponentInParent<NPCController>();
            if (enemy != null)
            {
                if (enemy.isDead || enemy.IsBeingExecuted || !enemy.isActiveAndEnabled)
                    return;

                StopFollowing();
                followRoutine = StartCoroutine(FollowEnemy(enemy));
                ShowMoveFeedback(hit.point, true);
            }
            else if (hit.collider.CompareTag("Clickable"))
            {
                if (isFollowingEnemy)
                {
                    StopFollowing();
                    animator.SetFloat(BLEND, 0f);
                }

                agent.destination = hit.point;
                ShowMoveFeedback(hit.point, false);
            }
        }
    }

    void ShowMoveFeedback(Vector3 point, bool attackingEnemy)
    {
        if (clickEffect != null)
        {
            Instantiate(clickEffect, point + Vector3.up * 0.1f, clickEffect.transform.rotation);
            lastPosition = transform.position;
        }
        if (lineRenderer != null)
            Destroy(lineRenderer);
        if (linePrefab == null || IsAttacking)
            return;
        lineRenderer = Instantiate(linePrefab, transform.position, Quaternion.identity);
        LineRenderer trail = lineRenderer.GetComponent<LineRenderer>();
        if (trail != null && attackingEnemy && deathTrailMaterial != null)
            trail.material = deathTrailMaterial;
        UpdateLineRenderer();
    }

    void StopFollowing()
    {
        if (followRoutine != null)
            StopCoroutine(followRoutine);
        followRoutine = null;
        isFollowingEnemy = false;
    }

    IEnumerator FollowEnemy(NPCController enemy)
    {
        isFollowingEnemy = true;
        if (agent.enabled && agent.isOnNavMesh)
            agent.isStopped = false;

        while (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.isDead && !enemy.IsBeingExecuted)
        {
            if (combatPaused)
            {
                yield return null;
                continue;
            }
            if (!enemy.isActiveAndEnabled || !agent.enabled || !agent.isOnNavMesh)
                break;

            // Check contact with the victim, not arrival at an exact moving waypoint.
            if (TryBeginRearAttack(enemy))
                break;

            float rearDistance = Mathf.Max(stoppingDistance, CombinedNavigationRadius(enemy) + 0.1f);
            Vector3 targetPosition = enemy.transform.position - enemy.transform.forward * rearDistance;
            NavMeshHit approach;
            NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.SamplePosition(targetPosition, out approach, maxAttackHeightDifference + 0.25f, filter))
                agent.SetDestination(approach.position);

            yield return null;
        }

        followRoutine = null;
        isFollowingEnemy = false;
        if (!IsAttacking && agent.enabled && agent.isOnNavMesh)
            agent.ResetPath();
    }

    float CombinedNavigationRadius(NPCController enemy)
    {
        Vector3 playerScale = transform.lossyScale;
        Vector3 victimScale = enemy.transform.lossyScale;
        NavMeshAgent victimAgent = enemy.GetComponent<NavMeshAgent>();
        return agent.radius * Mathf.Max(Mathf.Abs(playerScale.x), Mathf.Abs(playerScale.z)) +
            victimAgent.radius * Mathf.Max(Mathf.Abs(victimScale.x), Mathf.Abs(victimScale.z));
    }

    public bool TryBeginRearAttack(NPCController enemy)
    {
        if (!isActiveAndEnabled || combatPaused || IsAttacking || enemy == null ||
            !enemy.isActiveAndEnabled || enemy.isDead || enemy.IsBeingExecuted ||
            !agent.enabled || !agent.isOnNavMesh)
            return false;
        PlayerHealth health = GetComponent<PlayerHealth>();
        if (health != null && (health.isDead || health.health <= 0f))
            return false;

        Vector3 toPlayer = transform.position - enemy.transform.position;
        if (Mathf.Abs(toPlayer.y) > maxAttackHeightDifference)
            return false;
        toPlayer.y = 0f;
        distanceToKill = toPlayer.magnitude;
        float reach = Mathf.Min(killDistance, Mathf.Max(stoppingDistance, CombinedNavigationRadius(enemy)) + meleeContactTolerance);
        Vector3 enemyForward = Vector3.ProjectOnPlane(enemy.transform.forward, Vector3.up).normalized;
        if (distanceToKill > reach || distanceToKill < 0.001f ||
            Vector3.Dot(enemyForward, toPlayer / distanceToKill) > -Mathf.Cos(rearAttackAngle * 0.5f * Mathf.Deg2Rad))
            return false;

        NavMeshHit victimGround, obstruction;
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(enemy.transform.position, out victimGround, maxAttackHeightDifference + 0.25f, filter) ||
            agent.Raycast(victimGround.position, out obstruction))
            return false;

        return BeginAttack(enemy, victimGround.position);
    }

    bool CanUseTakedown(NPCController enemy)
    {
        Animator other = enemy.GetComponent<Animator>();
        return enableBreakNeckTakedown && animator.HasState(0, Animator.StringToHash(ATTACKER_STATE)) &&
            other != null && other.isActiveAndEnabled && other.HasState(0, Animator.StringToHash(VICTIM_STATE));
    }

    bool BeginAttack(NPCController enemy, Vector3 victimGroundPosition)
    {
        if (IsAttacking || enemy == null)
            return false;

        bool useTakedown = CanUseTakedown(enemy);
        Vector3 alignedPosition = transform.position;
        if (useTakedown)
        {
            Vector3 desiredPosition = enemy.transform.position + enemy.transform.rotation * takedownOffset;
            desiredPosition.y = victimGroundPosition.y + takedownOffset.y;
            NavMeshHit positionHit, obstruction;
            NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            // Do not align across a wall or move the attacker off the walkable surface.
            useTakedown = NavMesh.SamplePosition(desiredPosition, out positionHit, 0.25f, filter) &&
                !agent.Raycast(positionHit.position, out obstruction);
            if (useTakedown)
                alignedPosition = positionHit.position + Vector3.up * agent.baseOffset * Mathf.Abs(transform.lossyScale.y);
        }

        if (!enemy.TryBeginExecution())
            return false;

        activeEnemy = enemy;
        IsAttacking = true;
        if (useTakedown && !agent.Warp(alignedPosition))
            useTakedown = false;
        playingTakedown = useTakedown;
        agent.ResetPath();
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.speed = 0f;
        playerRootMotion = animator.applyRootMotion;
        playerCulling = animator.cullingMode;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.SetBool(RUN, false);
        animator.SetBool(STAB, !useTakedown);

        if (useTakedown)
        {
            transform.rotation = enemy.transform.rotation;
            victimAnimator = enemy.GetComponent<Animator>();
            victimRootMotion = victimAnimator.applyRootMotion;
            victimCulling = victimAnimator.cullingMode;
            victimUpdateMode = victimAnimator.updateMode;
            victimAnimationSpeed = victimAnimator.speed;
            animator.applyRootMotion = victimAnimator.applyRootMotion = false;
            animator.cullingMode = victimAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            victimAnimator.updateMode = animator.updateMode;
            animator.SetBool(TAKEDOWN, true);
            victimAnimator.SetBool(TAKEDOWN, true);
            // Explicitly enter both states at time zero in the same frame.
            animator.Play(ATTACKER_STATE, 0, 0f);
            victimAnimator.Play(VICTIM_STATE, 0, 0f);
            animator.Update(0f);
            victimAnimator.Update(0f);
            // Cache clip durations before pausing can make a state's reported length infinite.
            AnimatorClipInfo[] attackerClips = animator.GetCurrentAnimatorClipInfo(0);
            AnimatorClipInfo[] victimClips = victimAnimator.GetCurrentAnimatorClipInfo(0);
            takedownSpeedRatio = attackerClips.Length > 0 && victimClips.Length > 0
                ? victimClips[0].clip.length / Mathf.Max(attackerClips[0].clip.length, 0.001f)
                : 1f;
            SynchronizeTakedownSpeed();
            if (takedownSfx != null)
                takedownSfx.Play();
        }
        else
        {
            Vector3 direction = Vector3.ProjectOnPlane(enemy.transform.position - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);
            // Idle has no transition to Stabbing, so enter it explicitly.
            animator.Play(STAB_STATE, 0, 0f);
            animator.Update(0f);
        }

        attackRoutine = StartCoroutine(CompleteAttack(useTakedown));
        return true;
    }

    void LateUpdate()
    {
        if (playingTakedown && victimAnimator != null)
            SynchronizeTakedownSpeed();
    }

    void SynchronizeTakedownSpeed()
    {
        victimAnimator.speed = animator.speed * takedownSpeedRatio;
    }

    IEnumerator CompleteAttack(bool useTakedown)
    {
        bool animationCompleted = !useTakedown;
        if (useTakedown)
        {
            while (activeEnemy != null && activeEnemy.gameObject.activeInHierarchy && !activeEnemy.isDead)
            {
                if (combatPaused)
                {
                    yield return null;
                    continue;
                }
                if (!animator.isActiveAndEnabled || victimAnimator == null || !victimAnimator.isActiveAndEnabled)
                    break;
                AnimatorStateInfo attackerState = animator.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo victimState = victimAnimator.GetCurrentAnimatorStateInfo(0);
                if (!attackerState.IsName(ATTACKER_STATE) || !victimState.IsName(VICTIM_STATE))
                    break;
                if (attackerState.normalizedTime >= 1f && victimState.normalizedTime >= 1f)
                {
                    animationCompleted = true;
                    break;
                }
                yield return null;
            }
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < Mathf.Max(0f, stabAnimationDuration))
            {
                yield return null;
                if (!combatPaused)
                    elapsed += Time.deltaTime;
            }
        }

        NPCController enemy = activeEnemy;
        RestoreAttackSettings();
        bool killed = animationCompleted && enemy != null && enemy.gameObject.activeInHierarchy && enemy.CompleteExecution(useTakedown);
        if (!killed && enemy != null)
            enemy.CancelExecution();
        activeEnemy = null;
        attackRoutine = null;
        ResetAttack();

        if (killed)
        {
            enemy.ShowExecutionText(useTakedown);
            TriggerSound sound = enemy.GetComponent<TriggerSound>();
            if (sound != null)
                sound.PlaySound();
            ScoreSystem scoreSystem = GameObject.FindObjectOfType<ScoreSystem>();
            if (scoreSystem != null)
                scoreSystem.AddScore(1);
        }
    }

    void RestoreAttackSettings()
    {
        if (!IsAttacking)
            return;
        animator.applyRootMotion = playerRootMotion;
        animator.cullingMode = playerCulling;
        if (!playingTakedown)
            return;
        animator.SetBool(TAKEDOWN, false);
        if (victimAnimator != null)
        {
            victimAnimator.applyRootMotion = victimRootMotion;
            victimAnimator.cullingMode = victimCulling;
            victimAnimator.updateMode = victimUpdateMode;
            victimAnimator.speed = victimAnimationSpeed;
            victimAnimator.SetBool(TAKEDOWN, false);
        }
        victimAnimator = null;
        playingTakedown = false;
    }

    void ResetAttack()
    {
        IsAttacking = false;
        if (animator != null)
        {
            animator.SetBool(STAB, false);
            PlayerHealth health = GetComponent<PlayerHealth>();
            if (animator.isActiveAndEnabled && (health == null || !health.isDead))
                animator.Play("Idle", 0, 0f);
        }
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = false;
            agent.speed = defaultSpeed;
        }
        if (lineRenderer != null)
            Destroy(lineRenderer);
    }

    void OnDisable()
    {
        if (combatPaused)
            return;
        StopFollowing();
        if (attackRoutine != null)
            StopCoroutine(attackRoutine);
        attackRoutine = null;
        if (!IsAttacking)
            return;
        RestoreAttackSettings();
        if (activeEnemy != null)
            activeEnemy.CancelExecution();
        activeEnemy = null;
        ResetAttack();
    }

    public void SetCombatPaused(bool paused)
    {
        if (combatPaused == paused)
            return;
        combatPaused = paused;
        if (animator == null)
            return;
        if (paused)
        {
            pausedAnimationSpeed = animator.speed;
            animator.speed = 0f;
            if (playingTakedown && victimAnimator != null)
                victimAnimator.speed = 0f;
        }
        else
        {
            animator.speed = pausedAnimationSpeed;
            if (playingTakedown && victimAnimator != null)
                SynchronizeTakedownSpeed();
            if (agent.enabled && agent.isOnNavMesh)
                agent.isStopped = IsAttacking;
            if (IsAttacking && activeEnemy != null)
            {
                NavMeshAgent enemyAgent = activeEnemy.GetComponent<NavMeshAgent>();
                if (enemyAgent.enabled && enemyAgent.isOnNavMesh)
                    enemyAgent.isStopped = true;
            }
        }
    }

    void OnDestroy()
    {
        // Pausing suppresses OnDisable cancellation, but scene unload must still release the victim.
        combatPaused = false;
        OnDisable();
    }

    void UpdateLineRenderer()
    {
        if (lineRenderer != null && lineRenderer.TryGetComponent(out LineRenderer trail))
        {
            NavMeshPath path = agent.path;
            trail.positionCount = path.corners.Length;
            for (int i = 0; i < path.corners.Length; i++)
            {
                trail.SetPosition(i, path.corners[i]);
            }
        }
        else
        {
            return;
        }
    }

    private void FaceTarget()
    {
        if (agent.velocity != Vector3.zero)
        {
            Vector3 dir = (agent.steeringTarget - transform.position).normalized;
            Quaternion lookRotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z));
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * lookRotationSpeed);
        }
    }

    private void SetAnimation()
    {
        if (agent.velocity == Vector3.zero)
        {
            animator.SetBool(RUN, false);
        }
        else
        {
            animator.SetBool(RUN, true);
        }
    }


    //== Animation Event==//
    void Stab()
    {
        Debug.Log("Stab() is carried out");
        if (stabSfx != null && IsAttacking && !playingTakedown)
            stabSfx.Play();

    }
}
