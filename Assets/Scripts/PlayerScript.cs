using SleepySailor.Economy;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class PlayerScript : MonoBehaviour
{
    const string BLEND = "Action";
    const string STAB = "Stab";
    const string RUN = "Run";
    const string STAB_STATE = "Base Layer.Stabbing";
    static readonly float[] rearApproachAngles = { 0f, 0.4f, -0.4f, 0.75f, -0.75f, 0.95f, -0.95f };

    NavMeshAgent agent;
    [SerializeField] float stoppingDistance = 1.2f;
    private float defaultSpeed;
    private float angularSpeed;
    private float acceleration;

    [SerializeField] Animator characterAnimator;
    Animator animator;
    public Animator CharacterAnimator => characterAnimator != null ? characterAnimator : GetComponent<Animator>();

    public void SetCharacterAnimator(Animator value)
    {
        characterAnimator = value;
        animator = value;
        if (value != null && value.gameObject != gameObject)
            (value.GetComponent<PlayerAnimationEvents>() ?? value.gameObject.AddComponent<PlayerAnimationEvents>()).Initialize(this);
    }

    [Header("Movement")]
    [Tooltip("Enable the original tap-to-move and enemy chase controls. Disable for camera-relative joystick movement.")]
    public bool enableClickToMove = true;
    [SerializeField] PlayerJoystick joystick;
    [SerializeField] Transform movementCamera;
    [Tooltip("Maximum joystick movement speed in world units per second, regardless of input strength or NavMeshAgent Speed. Can be adjusted during Play mode.")]
    [SerializeField, Min(0f)] float joystickMaxSpeed = 7f;
    [SerializeField, Min(1f)] float joystickAcceleration = 30f;
    Vector3 joystickVelocity;
    Quaternion joystickViewRotation;
    Quaternion joystickFacingRotation;
    bool joystickViewInitialized, joystickWasMoving;
    bool previousClickToMove;
    bool defaultUpdateRotation;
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
    public BodyCarry Carry { get; private set; }
    public StoneThrow Stones { get; private set; }
    public bool IsCarryingBody => Carry != null && Carry.IsActive;
    public bool IsCombatPaused => combatPaused;
    public Vector3 JoystickMoveDirection { get; private set; }
    // The control heading stays fixed while looking at rest; body turns never steer the camera.
    public float CameraReferenceYaw => joystickViewInitialized && !enableClickToMove
        ? joystickViewRotation.eulerAngles.y : transform.eulerAngles.y;
    Coroutine followRoutine;
    Coroutine attackRoutine;
    TakedownSilhouettes takedownSilhouettes;
    TakedownUI takedownUI;
    NPCController activeEnemy;
    Animator victimAnimator;
    bool playingTakedown;
    bool takedownSoundPlayed;
    AudioClip takedownSound;
    float takedownSoundStart;
    int activeAttackerState, activeVictimState;
    bool playerRootMotion, victimRootMotion;
    float victimAnimationSpeed;
    float takedownSpeedRatio = 1f;
    Vector3 takedownVisualPosition;
    TakedownContact takedownContact;
    bool adjustedTakedownVisual;
    NavMeshAgent takedownVictimAgent;
    bool playerAgentPosition, playerAgentRotation, victimAgentPosition, victimAgentRotation;
    AnimatorCullingMode playerCulling, victimCulling;
    AnimatorUpdateMode victimUpdateMode;
    bool combatPaused;
    bool missionEnded;
    float pausedAnimationSpeed;
    bool takedownSelectionOpen;
    bool stoppedBeforeSelection;
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    Collider[] takedownHits = new Collider[32];
    readonly HashSet<NPCController> takedownCandidates = new HashSet<NPCController>();
    public int SelectedTakedownId { get; private set; }
    public bool IsTakedownSelectionOpen => takedownSelectionOpen;
    public bool CanAcceptGameplayInput => CanControlCharacter &&
        (Carry == null || !Carry.BlocksMovement) && (Stones == null || !Stones.BlocksMovement) && !takedownSelectionOpen && Time.timeScale > 0f;
    public bool CanStartCameraLook(Vector2 position) => !enableClickToMove && CanAcceptGameplayInput && !PointerIsOverUI(position);
    public bool CanUseTakedownControls
        => CanControlCharacter && !IsCarryingBody && (Stones == null || !Stones.BlocksMovement);

    bool CanControlCharacter
    {
        get
        {
            PlayerHealth health = GetComponent<PlayerHealth>();
            return isActiveAndEnabled && !missionEnded && !combatPaused && !IsAttacking &&
                (health == null || (!health.isDead && health.health > 0f));
        }
    }

    public float stabAnimationDuration = 2f;

    [Header("Paired Takedowns")]
    [FormerlySerializedAs("enableBreakNeckTakedown")]
    [Tooltip("Enable equipped optional takedowns. Default Stab always uses its aligned neck-stab pair.")]
    public bool enablePairedTakedowns = false;
    public List<PairedTakedown> takedowns = new List<PairedTakedown> {
        new PairedTakedown {
            displayName = "Knife Grab Flip Stab",
            animatorId = 1,
            attackerState = "Paired_Knife_Stealth_GrabFlipStab_Att",
            victimState = "Paired_Knife_Stealth_GrabFlipStab_Vic",
            hitText = "Stab!"
        },
        new PairedTakedown {
            displayName = "Hand To Hand Grab Flip Head Stomp",
            animatorId = 2,
            attackerState = "Paired_H2H_Stealth_GrabFlipHeadStomp_Att",
            victimState = "Paired_H2H_Stealth_GrabFlipHeadStomp_Vic",
            hitText = "Stomp!"
        },
        new PairedTakedown {
            displayName = "Hand To Hand Reverse DDT",
            animatorId = 3,
            attackerState = "Paired_H2H_Stealth_ReverseDDT_Att",
            victimState = "Paired_H2H_Stealth_ReverseDDT_Vic",
            hitText = "Reverse DDT!"
        },
        new PairedTakedown {
            displayName = "Knife Spin Stab",
            animatorId = 4,
            attackerState = "Paired_Knife_Stealth_SpinStab_Att",
            victimState = "Paired_Knife_Stealth_SpinStab_Vic",
            hitText = "Spin Stab!"
        },
        new PairedTakedown {
            displayName = "Hand To Hand Neck Break",
            animatorId = 5,
            attackerState = "Paired_H2H_Stealth_NeckBreak_Att",
            victimState = "Paired_H2H_Stealth_NeckBreak_Vic",
            hitText = "Neck Break!"
        },
        new PairedTakedown {
            displayName = "Hand To Hand Karate Chop KO",
            animatorId = 6,
            attackerState = "Paired_H2H_Stealth_KarateChopKO_Att",
            victimState = "Paired_H2H_Stealth_KarateChopKO_Vic",
            hitText = "Karate Chop!"
        },
        new PairedTakedown {
            displayName = "Hand To Hand Sleeper Choke",
            animatorId = 7,
            attackerState = "Paired_H2H_Stealth_SleeperChoke_Att",
            victimState = "Paired_H2H_Stealth_SleeperChoke_Vic",
            hitText = "Sleeper Choke!"
        },
        new PairedTakedown {
            displayName = "Knife Clavicle Stab Down",
            animatorId = 8,
            attackerState = "Paired_Knife_Stealth_ClavicleStabDown_Att",
            victimState = "Paired_Knife_Stealth_ClavicleStabDown_Vic",
            hitText = "Clavicle Stab!"
        }
    };
    [Tooltip("Extra reach beyond the actors' navigation radii. Both melee variants use the same rear range.")]
    [SerializeField, Min(0f)] float meleeContactTolerance = 0.35f;
    [Tooltip("Width of the attack cone behind the enemy, in degrees.")]
    [SerializeField, Range(1f, 180f)] float rearAttackAngle = 120f;
    [Header("Manual Takedown Entry")]
    [Tooltip("Rear attack window for joystick controls. 160 accepts up to 80 degrees either side of directly behind.")]
    [SerializeField, Range(1f, 179f)] float manualRearAttackAngle = 160f;
    [Tooltip("Extra joystick reach directly behind the victim, in metres. Half this assistance is available at the rear cone's edges.")]
    [SerializeField, Min(0f)] float manualTakedownExtraReach = 1.25f;
    [Tooltip("Allow different character root heights without attacking enemies on another floor.")]
    [SerializeField, Min(0f)] float maxAttackHeightDifference = 1.5f;
    [Tooltip("Attacker position relative to the victim's facing direction, in world metres. Negative Z is behind the victim.")]
    [SerializeField] Vector3 takedownOffset = new Vector3(0f, 0f, -0.7f);
    [SerializeField] AudioSource takedownSfx;

    [Header("Takedown Cinematic")]
    [SerializeField] bool enableTakedownCamera = true;
    [SerializeField] TakedownCamera takedownCamera;

    [SerializeField] private TriggerSound _npc;

    void Awake()
    {
        // Older mission scenes predate the shared roster. Apply the saved model
        // before caching its Animator, just as scenes with an authored activator do.
        if (CompareTag("Player") && GetComponent<CharacterActivator>() == null)
            gameObject.AddComponent<CharacterActivator>();
        agent = GetComponent<NavMeshAgent>();
        animator = CharacterAnimator;
        Carry = GetComponent<BodyCarry>();
        if (Carry == null) Carry = gameObject.AddComponent<BodyCarry>();
        Stones = GetComponent<StoneThrow>();
        if (Stones == null) Stones = gameObject.AddComponent<StoneThrow>();
        defaultSpeed = agent.speed;
        angularSpeed = agent.angularSpeed;
        acceleration = agent.acceleration;
        defaultUpdateRotation = agent.updateRotation;
        if (PlayerPrefs.HasKey(SixPathStudios.ControlsUI.ControlsPreferences.MovementKey))
            enableClickToMove = SixPathStudios.ControlsUI.ControlsPreferences.LoadMovement() ==
                SixPathStudios.ControlsUI.ControlsSettingsView.MovementType.ClickToMove;
        previousClickToMove = enableClickToMove;
        if (joystick != null) joystick.gameObject.SetActive(!enableClickToMove);
        if (!enableClickToMove)
            agent.updateRotation = false;
        if (enableTakedownCamera && takedownCamera == null)
        {
            takedownCamera = GetComponent<TakedownCamera>();
            if (takedownCamera == null)
                takedownCamera = gameObject.AddComponent<TakedownCamera>();
        }
    }

    void Start()
    {
        Time.timeScale = 1;
        TakedownLoadout.Apply(takedowns);
        SelectedTakedownId = TakedownLoadout.Primary;
        TakedownSoundLibrary.Load();
    }

    void Update()
    {
        if (missionEnded) return;
        UpdateMovementMode();
        if (combatPaused || (Stones != null && Stones.BlocksMovement))
            return;
        if (Carry != null && Carry.BlocksMovement)
            return;
        if (!enableClickToMove)
        {
            UpdateJoystickMovement();
            return;
        }
        // Check for left mouse button or touch input
        if (CanAcceptGameplayInput && (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)))
        {
            Vector2 inputPosition = Input.GetMouseButtonDown(0) ? Input.mousePosition : Input.GetTouch(0).position;
            if (!PointerIsOverUI(inputPosition))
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
        float moveSpeed = IsCarryingBody ? Mathf.Min(defaultSpeed, Carry.MoveSpeed) : defaultSpeed;
        float adjustedSpeed = IsAttacking ? 0f : moveSpeed / timeScale;
        agent.speed = adjustedSpeed;
        float adjustedAngularSpeed = angularSpeed / timeScale;
        agent.angularSpeed = adjustedAngularSpeed;
        float adjustedAcceleration = acceleration / timeScale;
        agent.acceleration = adjustedAcceleration;


    }

    public void SetClickToMove(bool value)
    {
        enableClickToMove = value;
        if (agent != null) UpdateMovementMode();
        if (joystick != null) joystick.gameObject.SetActive(!enableClickToMove);
    }

    void UpdateMovementMode()
    {
        if (previousClickToMove == enableClickToMove)
            return;
        previousClickToMove = enableClickToMove;
        joystickViewInitialized = false;
        StopFollowing();
        ResetJoystickInput();
        agent.updateRotation = enableClickToMove && defaultUpdateRotation;
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = IsAttacking || takedownSelectionOpen || combatPaused || (Carry != null && Carry.BlocksMovement);
        }
        if (lineRenderer != null)
            Destroy(lineRenderer);
    }

    Vector3 CameraForward()
    {
        Transform view = movementCamera != null ? movementCamera : (Camera.main != null ? Camera.main.transform : null);
        Vector3 forward = view != null ? Vector3.ProjectOnPlane(view.forward, Vector3.up) : Vector3.forward;
        if (forward.sqrMagnitude < 0.001f)
            forward = view != null ? Vector3.ProjectOnPlane(view.up, Vector3.up) : Vector3.forward;
        return forward.normalized;
    }

    // Read the rendered view every frame, including during an uninterrupted stick hold.
    Vector3 CameraRelativeDirection(Vector2 input)
    {
        Vector3 forward = CameraForward();
        return forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
    }

    void UpdateJoystickMovement()
    {
        if (!CanAcceptGameplayInput || !agent.enabled || !agent.isOnNavMesh)
        {
            ResetJoystickInput();
            return;
        }
        agent.updateRotation = false;
        float maxSpeed = Mathf.Max(0f, joystickMaxSpeed);
        if (IsCarryingBody) maxSpeed = Mathf.Min(maxSpeed, Carry.MoveSpeed);
        agent.speed = maxSpeed;
        // Move directly on the existing NavMesh; no click path or automatic enemy chase is involved.
        if (agent.hasPath) agent.ResetPath();
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        Vector2 input = joystick != null ? Vector2.ClampMagnitude(joystick.Value, 1f) : Vector2.zero;
        Vector3 direction = CameraRelativeDirection(input);
        JoystickMoveDirection = direction;
        joystickVelocity = Vector3.ClampMagnitude(
            Vector3.MoveTowards(joystickVelocity, direction * maxSpeed, joystickAcceleration * Time.deltaTime),
            maxSpeed);
        Vector3 before = transform.position;
        agent.Move(joystickVelocity * Time.deltaTime);
        Quaternion viewRotation = Quaternion.LookRotation(CameraForward());
        float turnBlend = 1f - Mathf.Exp(-lookRotationSpeed * Time.deltaTime);
        if (!joystickViewInitialized)
        {
            joystickViewRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            joystickFacingRotation = transform.rotation;
            joystickViewInitialized = true;
        }
        // Use the full analog travel direction for body facing, including diagonals.
        // Keep the independent view heading so body turns cannot steer the camera.
        bool moving = input.sqrMagnitude > .000001f;
        if (moving)
        {
            joystickFacingRotation = Quaternion.LookRotation(direction);
            // After an idle pan, align the character on the first movement frame.
            // The camera keeps its chosen world heading throughout this turn.
            bool alignAfterLook = !joystickWasMoving && Quaternion.Angle(joystickViewRotation, viewRotation) > .1f;
            joystickViewRotation = alignAfterLook ? viewRotation :
                Quaternion.Slerp(joystickViewRotation, viewRotation, turnBlend);
            if (alignAfterLook) transform.rotation = joystickFacingRotation;
        }
        // Finish a movement-requested turn after release, but idle panning cannot
        // select a new body facing or advance the horizontal camera limit.
        transform.rotation = Quaternion.Slerp(transform.rotation, joystickFacingRotation, turnBlend);
        joystickWasMoving = moving;
        animator.SetBool(RUN, (transform.position - before).sqrMagnitude > 0.000001f);
    }

    void ResetJoystickInput()
    {
        joystickVelocity = Vector3.zero;
        joystickWasMoving = false;
        JoystickMoveDirection = Vector3.zero;
        if (joystick != null) joystick.ResetInput();
        if (!enableClickToMove && animator != null) animator.SetBool(RUN, false);
    }

    public void StopForCarry()
    {
        StopFollowing();
        ResetJoystickInput();
        joystickFacingRotation = transform.rotation;
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = true;
        }
        if (lineRenderer != null) Destroy(lineRenderer);
    }

    bool PointerIsOverUI(Vector2 position)
    {
        if (EventSystem.current == null)
            return false;
        uiHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
        foreach (RaycastResult hit in uiHits)
            if (hit.module is GraphicRaycaster &&
                (ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit.gameObject) != null ||
                 ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != null ||
                 ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject) != null))
                return true;
        return false;
    }

    public PairedTakedown GetAvailableTakedown(int animatorId)
    {
        if (!enablePairedTakedowns || takedowns == null || animator == null || animator.runtimeAnimatorController == null)
            return null;
        foreach (PairedTakedown option in takedowns)
            if (option != null && option.enabled && TakedownLoadout.IsEquipped(animatorId) && option.animatorId == animatorId && animatorId > 0 &&
                !string.IsNullOrEmpty(option.VictimStatePath) && !string.IsNullOrEmpty(option.AttackerStatePath) &&
                animator.HasState(0, Animator.StringToHash(option.AttackerStatePath)))
                return option;
        return null;
    }

    public bool SelectTakedown(int animatorId)
    {
        if ((animatorId != 0 && GetAvailableTakedown(animatorId) == null) || IsAttacking)
            return false;
        SelectedTakedownId = animatorId;
        return true;
    }

    // Suspend the player's chase while choosing; the rest of the world keeps running.
    public void SetTakedownSelectionOpen(bool open)
    {
        if (takedownSelectionOpen == open)
            return;
        takedownSelectionOpen = open;
        if (open) ResetJoystickInput();
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;
        if (open)
        {
            stoppedBeforeSelection = agent.isStopped;
            agent.isStopped = true;
        }
        else if (!combatPaused && !IsAttacking && isActiveAndEnabled)
            agent.isStopped = stoppedBeforeSelection;
    }

    public bool TryExecuteSelectedTakedown()
    {
        // Re-evaluate on the tap: an enemy may turn or move after the HUD last updated.
        if (!TryGetSelectedTakedownTarget(out NPCController enemy) || !TryBeginRearAttack(enemy))
            return false;
        StopFollowing();
        return true;
    }

    // Read-only availability query shared by the HUD and the manual attack button.
    // Includes the selected animation's alignment so the glow cannot promise an unusable pair.
    public bool TryGetSelectedTakedownTarget(out NPCController target)
    {
        target = null;
        if (!CanUseTakedownControls || !CanAcceptGameplayInput || (SelectedTakedownId != 0 && GetAvailableTakedown(SelectedTakedownId) == null) ||
            agent == null || !agent.enabled || !agent.isOnNavMesh || killDistance <= 0f)
            return false;
        int count;
        while ((count = Physics.OverlapSphereNonAlloc(transform.position, killDistance, takedownHits,
            Physics.AllLayers, QueryTriggerInteraction.Collide)) == takedownHits.Length)
            System.Array.Resize(ref takedownHits, takedownHits.Length * 2);
        takedownCandidates.Clear();
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            NPCController enemy = takedownHits[i].GetComponentInParent<NPCController>();
            if (enemy == null || !takedownCandidates.Add(enemy)) continue;
            float distanceSquared = (enemy.transform.position - transform.position).sqrMagnitude;
            if (distanceSquared >= nearest || !TryGetRearAttackGround(enemy, out Vector3 ground) ||
                (SelectedTakedownId != 0 && !TrySelectTakedown(enemy, ground, out _, out _, false))) continue;
            nearest = distanceSquared;
            target = enemy;
        }
        return target != null;
    }

    void ClickToMove(Vector2 inputPosition)
    {
        // Pickup/drop transitions and combat retain ownership of input.
        if (!enableClickToMove || !CanAcceptGameplayInput || !agent.enabled || !agent.isOnNavMesh || Camera.main == null)
            return;

        RaycastHit hit;
        Ray ray = Camera.main.ScreenPointToRay(inputPosition);
        agent.isStopped = false;

        if (Physics.Raycast(ray, out hit, 100, clickableLayers))
        {
            NPCController enemy = hit.collider.GetComponentInParent<NPCController>();
            if (enemy != null)
            {
                if (IsCarryingBody || enemy.isDead || enemy.IsBeingExecuted || !enemy.isActiveAndEnabled)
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

        while (enableClickToMove && enemy != null && enemy.gameObject.activeInHierarchy && !enemy.isDead && !enemy.IsBeingExecuted)
        {
            if (combatPaused || takedownSelectionOpen)
            {
                yield return null;
                continue;
            }
            if (!enemy.isActiveAndEnabled || !agent.enabled || !agent.isOnNavMesh)
                break;

            // Check contact with the victim, not arrival at an exact moving waypoint.
            if (TryBeginRearAttack(enemy))
                break;

            Vector3 approach;
            if (TryFindRearApproach(enemy, out approach))
            {
                // UI actions such as camera zoom can stop the agent while this chase is active.
                agent.isStopped = false;
                agent.SetDestination(approach);
            }
            else
                agent.ResetPath();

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

    bool TryFindRearApproach(NPCController enemy, out Vector3 position)
    {
        position = transform.position;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        NavMeshHit victimGround;
        if (!TryGetVictimGround(enemy, filter, out victimGround))
            return false;

        float radius = CombinedNavigationRadius(enemy);
        float reach = Mathf.Min(killDistance, Mathf.Max(stoppingDistance, radius) + meleeContactTolerance);
        float rearDistance = Mathf.Min(Mathf.Max(stoppingDistance, radius + 0.1f), reach - 0.05f);
        if (rearDistance <= 0f)
            return false;
        Vector3 forward = Vector3.ProjectOnPlane(enemy.transform.forward, Vector3.up).normalized;
        float rearLimit = -Mathf.Cos(rearAttackAngle * 0.5f * Mathf.Deg2Rad);
        var path = new NavMeshPath();
        foreach (float angle in rearApproachAngles)
        {
            Vector3 rear = Quaternion.AngleAxis(angle * rearAttackAngle * 0.5f, Vector3.up) * -forward;
            Vector3 target = victimGround.position + rear * rearDistance;
            NavMeshHit approach, obstruction;
            // A broad sample can land on the far side of furniture, outside melee reach.
            if (!NavMesh.SamplePosition(target, out approach, 0.35f, filter))
                continue;
            Vector3 toPlayer = Vector3.ProjectOnPlane(approach.position - enemy.transform.position, Vector3.up);
            if (toPlayer.sqrMagnitude < 0.001f || toPlayer.magnitude > reach ||
                Vector3.Dot(forward, toPlayer.normalized) > rearLimit ||
                Mathf.Abs(approach.position.y - victimGround.position.y) > maxAttackHeightDifference ||
                NavMesh.Raycast(approach.position, victimGround.position, out obstruction, filter) ||
                !agent.CalculatePath(approach.position, path) || path.status != NavMeshPathStatus.PathComplete)
                continue;
            position = approach.position;
            return true;
        }
        return false;
    }

    bool TryGetVictimGround(NPCController enemy, NavMeshQueryFilter filter, out NavMeshHit ground)
    {
        if (!NavMesh.SamplePosition(enemy.transform.position, out ground, maxAttackHeightDifference + 0.25f, filter))
            return false;

        // Agents can stand exactly on a baked boundary. Raycasting to that edge
        // can report an obstruction from the walkable side due to float precision.
        NavMeshHit edge, inset, insetEdge;
        if (NavMesh.FindClosestEdge(ground.position, out edge, filter) && edge.distance < 0.04f &&
            NavMesh.SamplePosition(edge.position + edge.normal * 0.04f, out inset, 0.02f, filter) &&
            NavMesh.FindClosestEdge(inset.position, out insetEdge, filter) && insetEdge.distance > 0.02f)
            ground = inset;
        return true;
    }

    public bool TryBeginRearAttack(NPCController enemy)
    {
        if (!TryGetRearAttackGround(enemy, out Vector3 ground))
            return false;
        distanceToKill = Vector3.ProjectOnPlane(transform.position - enemy.transform.position, Vector3.up).magnitude;
        return BeginAttack(enemy, ground);
    }

    bool TryGetRearAttackGround(NPCController enemy, out Vector3 ground)
    {
        ground = default;
        if (!CanUseTakedownControls || !CanAcceptGameplayInput || enemy == null ||
            !enemy.isActiveAndEnabled || enemy.isDead || enemy.IsBeingExecuted ||
            agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;
        NavMeshAgent victimAgent = enemy.GetComponent<NavMeshAgent>();
        if (victimAgent == null || !victimAgent.enabled || !victimAgent.isOnNavMesh)
            return false;

        Vector3 toPlayer = transform.position - enemy.transform.position;
        if (Mathf.Abs(toPlayer.y) > maxAttackHeightDifference)
            return false;
        toPlayer.y = 0f;
        float separation = toPlayer.magnitude;
        float contactReach = Mathf.Max(stoppingDistance, CombinedNavigationRadius(enemy)) + meleeContactTolerance;
        Vector3 enemyForward = Vector3.ProjectOnPlane(enemy.transform.forward, Vector3.up).normalized;
        if (separation < 0.001f || enemyForward.sqrMagnitude < 0.001f)
            return false;
        float rearDot = Vector3.Dot(-enemyForward, toPlayer / separation);
        float halfAngle = (enableClickToMove ? rearAttackAngle : manualRearAttackAngle) * 0.5f;
        float rearLimit = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        if (rearDot < rearLimit)
            return false;
        // Project the approach onto the enemy's rear axis. Assistance grows as
        // the player gets more directly behind, and tap/glow use this exact window.
        float rearAlignment = Mathf.InverseLerp(rearLimit, 1f, rearDot);
        float assistance = enableClickToMove ? 0f : manualTakedownExtraReach * Mathf.Lerp(0.5f, 1f, rearAlignment);
        float reach = Mathf.Min(killDistance, contactReach + assistance);
        if (separation > reach)
            return false;

        NavMeshHit victimGround, obstruction;
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!TryGetVictimGround(enemy, filter, out victimGround) ||
            agent.Raycast(victimGround.position, out obstruction))
            return false;

        ground = victimGround.position;
        return true;
    }

    bool TrySelectTakedown(NPCController enemy, Vector3 victimGroundPosition,
        out PairedTakedown selected, out Vector3 alignedPosition, bool randomize = true)
    {
        selected = null;
        alignedPosition = transform.position;
        if (SelectedTakedownId != 0 && (!enablePairedTakedowns || takedowns == null))
            return false;
        Animator other = enemy.GetComponent<Animator>();
        if (other == null || !other.isActiveAndEnabled)
            return false;

        int eligibleCount = 0;
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        IEnumerable<PairedTakedown> options = SelectedTakedownId == 0 ? new[] { PairedTakedown.DefaultStab } : takedowns;
        foreach (PairedTakedown option in options)
        {
            if (option == null || !option.enabled || (SelectedTakedownId != 0 && !TakedownLoadout.IsEquipped(option.animatorId)) || string.IsNullOrEmpty(option.AttackerStatePath) ||
                (SelectedTakedownId > 0 && option.animatorId != SelectedTakedownId) ||
                string.IsNullOrEmpty(option.VictimStatePath) ||
                !animator.HasState(0, Animator.StringToHash(option.AttackerStatePath)) ||
                !other.HasState(0, Animator.StringToHash(option.VictimStatePath)))
                continue;

            Vector3 offset = option.overrideAlignment ? option.attackerOffset : takedownOffset;
            if (PairedTakedownAlignment.TryGetOffset(animator, other, option, transform, enemy.transform, out Vector3 contactOffset))
                offset = contactOffset;
            Vector3 desiredPosition = enemy.transform.position + enemy.transform.rotation * offset;
            desiredPosition.y = victimGroundPosition.y + offset.y;
            NavMeshHit positionHit, obstruction;
            if (!NavMesh.SamplePosition(desiredPosition, out positionHit, 0.25f, filter) ||
                agent.Raycast(positionHit.position, out obstruction))
                continue;

            // Reservoir sampling gives every enabled, supported, reachable pair equal probability.
            if (!randomize || Random.Range(0, ++eligibleCount) == 0)
            {
                selected = option;
                alignedPosition = positionHit.position + Vector3.up * agent.baseOffset * Mathf.Abs(transform.lossyScale.y);
                if (!randomize) return true;
            }
        }
        return selected != null;
    }

    bool BeginAttack(NPCController enemy, Vector3 victimGroundPosition)
    {
        if (IsAttacking || IsCarryingBody || enemy == null)
            return false;

        PairedTakedown selected;
        Vector3 alignedPosition;
        bool useTakedown = TrySelectTakedown(enemy, victimGroundPosition, out selected, out alignedPosition);

        // Every wheel choice needs a supported, reachable contact pose.
        if (!useTakedown)
            return false;

        if (!enemy.TryBeginExecution())
            return false;

        if (!agent.Warp(alignedPosition))
        {
            enemy.CancelExecution();
            return false;
        }
        activeEnemy = enemy;
        IsAttacking = true;
        takedownSilhouettes = new TakedownSilhouettes();
        takedownUI = new TakedownUI(this);
        playingTakedown = useTakedown;
        takedownSoundPlayed = false;
        takedownSound = null;
        takedownSoundStart = 0f;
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
            // Freeze the chosen pair for this attack, even if the list is edited during playback.
            activeAttackerState = Animator.StringToHash(selected.AttackerStatePath);
            activeVictimState = Animator.StringToHash(selected.VictimStatePath);
            transform.rotation = enemy.transform.rotation;
            // isStopped still allows crowd avoidance to separate close actors.
            // The pair owns both root transforms until completion/cancellation.
            takedownVictimAgent = enemy.GetComponent<NavMeshAgent>();
            playerAgentPosition = agent.updatePosition;
            playerAgentRotation = agent.updateRotation;
            victimAgentPosition = takedownVictimAgent.updatePosition;
            victimAgentRotation = takedownVictimAgent.updateRotation;
            agent.updatePosition = agent.updateRotation = false;
            takedownVictimAgent.updatePosition = takedownVictimAgent.updateRotation = false;
            victimAnimator = enemy.GetComponent<Animator>();
            victimRootMotion = victimAnimator.applyRootMotion;
            victimCulling = victimAnimator.cullingMode;
            victimUpdateMode = victimAnimator.updateMode;
            victimAnimationSpeed = victimAnimator.speed;
            animator.applyRootMotion = victimAnimator.applyRootMotion = false;
            animator.cullingMode = victimAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            victimAnimator.updateMode = animator.updateMode;
            PairedTakedown.SetAnimatorSelection(animator, true, selected.animatorId);
            PairedTakedown.SetAnimatorSelection(victimAnimator, true, selected.animatorId);
            // Preserve the planted foot height when switching between locomotion
            // and a paired clip on a nested, retargeted character model.
            float openingFootHeight = LowestFootHeight(animator);
            // Explicitly enter both states at time zero in the same frame.
            animator.Play(activeAttackerState, 0, 0f);
            victimAnimator.Play(activeVictimState, 0, 0f);
            animator.Update(0f);
            victimAnimator.Update(0f);
            if (animator.isHuman && animator.transform != transform)
            {
                takedownVisualPosition = animator.transform.localPosition;
                animator.transform.position += Vector3.up * (openingFootHeight - LowestFootHeight(animator));
                adjustedTakedownVisual = true;
            }
            if (takedownContact == null)
                takedownContact = GetComponent<TakedownContact>() ?? gameObject.AddComponent<TakedownContact>();
            takedownContact.Begin(animator, victimAnimator, selected);
            // Cache clip durations before pausing can make a state's reported length infinite.
            AnimatorClipInfo[] attackerClips = animator.GetCurrentAnimatorClipInfo(0);
            AnimatorClipInfo[] victimClips = victimAnimator.GetCurrentAnimatorClipInfo(0);
            takedownSpeedRatio = attackerClips.Length > 0 && victimClips.Length > 0
                ? victimClips[0].clip.length / Mathf.Max(attackerClips[0].clip.length, 0.001f)
                : 1f;
            AnimatorStateInfo attackerState = animator.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo victimState = victimAnimator.GetCurrentAnimatorStateInfo(0);
            takedownSpeedRatio *= Mathf.Max(0.001f, attackerState.speed * attackerState.speedMultiplier) /
                Mathf.Max(0.001f, victimState.speed * victimState.speedMultiplier);
            SynchronizeTakedownSpeed();
            if (enableTakedownCamera && takedownCamera != null)
                takedownCamera.Begin(animator, victimAnimator, selected.ResolvedCameraAngle);
            // A sound set on the takedown itself wins over the shared library.
            // LateUpdate starts it on the attacker's clock.
            takedownSound = selected.sound;
            if (takedownSound == null)
                TakedownSoundLibrary.TryGet(selected.animatorId, out takedownSound, out takedownSoundStart);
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

        attackRoutine = StartCoroutine(CompleteAttack(useTakedown, useTakedown ? selected.hitText : null));
        return true;
    }

    void LateUpdate()
    {
        takedownUI?.Refresh();
        if (playingTakedown && victimAnimator != null)
        {
            SynchronizeTakedownSpeed();
            var current = animator.GetCurrentAnimatorStateInfo(0);
            if (!combatPaused && !takedownSoundPlayed &&
                current.fullPathHash == activeAttackerState && current.normalizedTime >= takedownSoundStart)
            {
                takedownSoundPlayed = true;
                PlayTakedownSound();
            }
            // Separate Animator components can evaluate in different phases (or
            // be externally slowed). Keep contact frames on the attacker's clock.
            // Avoid resampling on pause and during state cancellation/cleanup.
            if (!combatPaused && animator.speed > 0f)
            {
                AnimatorStateInfo attacker = animator.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo victim = victimAnimator.GetCurrentAnimatorStateInfo(0);
                if (attacker.fullPathHash == activeAttackerState && victim.fullPathHash == activeVictimState &&
                    Mathf.Abs(attacker.normalizedTime - victim.normalizedTime) > .00001f)
                {
                    victimAnimator.Play(activeVictimState, 0, Mathf.Clamp01(attacker.normalizedTime));
                    victimAnimator.Update(0f);
                }
            }
        }
    }

    void PlayTakedownSound()
    {
        if (takedownSound == null)
        {
            if (takedownSfx != null)
                takedownSfx.Play();
            return;
        }
        if (takedownSfx == null)
        {
            // Mission scenes predate this source, so create it on first use.
            takedownSfx = gameObject.AddComponent<AudioSource>();
            takedownSfx.playOnAwake = false;
            takedownSfx.spatialBlend = 0f;
        }
        SixPathStudios.SettingsUI.SettingsPreferences.RouteNewEffect(takedownSfx);
        takedownSfx.PlayOneShot(takedownSound);
    }

    static float LowestFootHeight(Animator actor)
    {
        if (!actor.isHuman) return actor.transform.position.y;
        return Mathf.Min(actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
            actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
    }

    void SynchronizeTakedownSpeed()
    {
        victimAnimator.speed = animator.speed * takedownSpeedRatio;
    }

    IEnumerator CompleteAttack(bool useTakedown, string hitText)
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
                if (attackerState.fullPathHash != activeAttackerState || victimState.fullPathHash != activeVictimState)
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
        int completedVictimState = activeVictimState;
        RestoreAttackSettings();
        bool killed = animationCompleted && enemy != null && enemy.gameObject.activeInHierarchy && enemy.CompleteExecution(useTakedown, completedVictimState);
        if (!killed && takedownSfx != null)
            takedownSfx.Stop();
        if (!killed && enemy != null)
            enemy.CancelExecution();
        activeEnemy = null;
        attackRoutine = null;
        ResetAttack();

        if (killed)
        {
            enemy.ShowExecutionText(useTakedown, hitText);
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
        takedownContact?.End();
        takedownUI?.Dispose();
        takedownUI = null;
        takedownSilhouettes?.Dispose();
        takedownSilhouettes = null;
        if (takedownCamera != null)
            takedownCamera.End();
        if (!IsAttacking)
            return;
        animator.applyRootMotion = playerRootMotion;
        animator.cullingMode = playerCulling;
        if (adjustedTakedownVisual)
        {
            animator.transform.localPosition = takedownVisualPosition;
            adjustedTakedownVisual = false;
        }
        if (!playingTakedown)
            return;
        RestoreNavigationPose(agent, transform.position, playerAgentPosition, playerAgentRotation);
        if (takedownVictimAgent != null)
            RestoreNavigationPose(takedownVictimAgent, takedownVictimAgent.transform.position, victimAgentPosition, victimAgentRotation);
        takedownVictimAgent = null;
        PairedTakedown.SetAnimatorSelection(animator, false);
        if (victimAnimator != null)
        {
            victimAnimator.applyRootMotion = victimRootMotion;
            victimAnimator.cullingMode = victimCulling;
            victimAnimator.updateMode = victimUpdateMode;
            victimAnimator.speed = victimAnimationSpeed;
            PairedTakedown.SetAnimatorSelection(victimAnimator, false);
        }
        victimAnimator = null;
        playingTakedown = false;
    }

    static void RestoreNavigationPose(NavMeshAgent navigation, Vector3 position, bool updatePosition, bool updateRotation)
    {
        if (navigation == null) return;
        if (navigation.enabled && navigation.isOnNavMesh)
            navigation.nextPosition = position;
        navigation.updatePosition = updatePosition;
        navigation.updateRotation = updateRotation;
    }

    void ResetAttack()
    {
        activeAttackerState = activeVictimState = 0;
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
        if (Stones != null) Stones.Cancel();
        ResetJoystickInput();
        if (combatPaused)
            return;
        if (Carry != null) Carry.Cancel();
        StopFollowing();
        if (attackRoutine != null)
            StopCoroutine(attackRoutine);
        attackRoutine = null;
        if (!IsAttacking)
            return;
        if (takedownSfx != null)
            takedownSfx.Stop();
        RestoreAttackSettings();
        if (activeEnemy != null)
            activeEnemy.CancelExecution();
        activeEnemy = null;
        ResetAttack();
    }

    public void EndMission()
    {
        SetCombatPaused(false);
        if (Carry != null) Carry.Cancel();
        if (Stones != null) Stones.Cancel();
        missionEnded = true;
        enabled = false;
    }

    public void SetCombatPaused(bool paused)
    {
        if (combatPaused == paused)
            return;
        if (paused && Stones != null) Stones.Cancel();
        combatPaused = paused;
        if (paused) ResetJoystickInput();
        if (takedownSfx != null)
        {
            if (paused) takedownSfx.Pause();
            else takedownSfx.UnPause();
        }
        if (IsCarryingBody)
            Carry.SetCameraPaused(paused);
        else if (takedownCamera != null)
            takedownCamera.SetPaused(paused);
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
                agent.isStopped = IsAttacking || (Carry != null && Carry.BlocksMovement);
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
            Vector3 dir = Vector3.ProjectOnPlane(agent.steeringTarget - transform.position, Vector3.up);
            if (dir.sqrMagnitude < 0.0001f)
                return;
            Quaternion lookRotation = Quaternion.LookRotation(dir);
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
    public void Stab()
    {
        // The stabbing clip still sends this event, so it needs a receiver.
        // Its sound comes from the takedown recording.
    }
}
