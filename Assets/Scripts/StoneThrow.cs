using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerScript))]
public sealed class StoneThrow : MonoBehaviour
{
    [Header("Throw")]
    [SerializeField, Min(.5f)] float minimumDistance = 3f;
    [SerializeField, Min(1f)] float maximumDistance = 18f;
    [SerializeField, Min(1f)] float hearingRadius = 14f;
    [Tooltip("Seconds an enemy waits after reaching the stone's noise position before returning to patrol.")]
    [SerializeField, Min(0f)] float enemyWaitDuration = 2.5f;
    [SerializeField, Min(0f)] float cooldown = .8f;
    [SerializeField] LayerMask collisionMask = ~0;
    [SerializeField] AudioClip impactSound;
    [Header("Animation")]
    [SerializeField] string throwState = "Base Layer.Stone Throw";
    [Tooltip("Fraction of the throw animation at which the stone leaves the player. Grenade throw far releases around frame 12 of 45.")]
    [SerializeField, Range(.05f, .95f)] float releaseTime = .27f;
    [Header("Aim")]
    [SerializeField] Color trajectoryColor = new Color(1f, .81f, .27f, 1f);
    [SerializeField] Color blockedColor = new Color(1f, .3f, .2f, 1f);
    PlayerScript player;
    Animator actor;
    NavMeshAgent navigation;
    LineRenderer arc, landingRing;
    Material lineMaterial;
    StoneThrowButton button;
    Vector2 input;
    Vector3 direction, origin, velocity, landing;
    float flightDuration, nextThrowAt, nextUiSearch, throwStarted;
    bool released, savedRootMotion, savedRotation;
    AnimatorCullingMode savedCulling;
    int stateHash;
    public bool IsAiming { get; private set; }
    public bool IsThrowing { get; private set; }
    public bool BlocksMovement => IsAiming || IsThrowing;
    public bool HasLanding { get; private set; }
    public float AimDistance => Vector3.Distance(transform.position, landing);
    public Vector3 LandingPosition => landing;
    public bool CanBeginAim => isActiveAndEnabled && player != null && player.CanAcceptGameplayInput &&
        !player.IsCarryingBody && !BlocksMovement && Time.time >= nextThrowAt && HasAnimation;
    bool HasAnimation => player.CharacterAnimator != null && player.CharacterAnimator.isActiveAndEnabled &&
        player.CharacterAnimator.runtimeAnimatorController != null &&
        player.CharacterAnimator.HasState(0, Animator.StringToHash(throwState));
    bool CanContinue => player != null && player.isActiveAndEnabled && !player.IsCombatPaused &&
        !player.IsAttacking && !player.IsCarryingBody && !player.IsTakedownSelectionOpen && Time.timeScale > 0f &&
        (!TryGetComponent(out PlayerHealth health) || (!health.isDead && health.health > 0f));

    void Awake() { player = GetComponent<PlayerScript>(); navigation = GetComponent<NavMeshAgent>(); }
    void Update()
    {
        if (button == null && Time.unscaledTime >= nextUiSearch)
        {
            nextUiSearch = Time.unscaledTime + 1f;
            foreach (Button candidate in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.name == "StoneBtn")
                {
                    button = candidate.GetComponent<StoneThrowButton>();
                    if (button == null) button = candidate.gameObject.AddComponent<StoneThrowButton>();
                    button.Bind(this);
                    break;
                }
        }
        if (BlocksMovement && !CanContinue) { Cancel(); return; }
        if (!IsThrowing) return;
        if (actor == null || !actor.isActiveAndEnabled || actor != player.CharacterAnimator) { Cancel(); return; }
        AnimatorStateInfo state = actor.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != stateHash)
        {
            if (Time.time - throwStarted > .5f) Cancel();
            return;
        }
        if (!released && state.normalizedTime >= releaseTime)
        {
            // An obstacle entering the release point during windup must not let the stone tunnel out.
            if (!StoneFlight.IsObstructed(origin, transform, collisionMask))
                StoneFlight.Launch(transform, origin, velocity, flightDuration, hearingRadius, collisionMask, impactSound,
                    enemyWaitDuration);
            released = true;
        }
        if (state.normalizedTime >= .98f) FinishThrow();
    }
    void LateUpdate() { if (IsAiming) RefreshAim(); }
    public bool BeginAim()
    {
        if (!CanBeginAim) return false;
        player.StopForCarry();
        input = Vector2.zero; IsAiming = true;
        EnsurePreview(); RefreshAim();
        return true;
    }
    public void SetAim(Vector2 value) { input = Vector2.ClampMagnitude(value, 1f); if (IsAiming) RefreshAim(); }
    void RefreshAim()
    {
        Transform view = Camera.main != null ? Camera.main.transform : null;
        Vector3 forward = view != null ? Vector3.ProjectOnPlane(view.forward, Vector3.up) : transform.forward;
        if (forward.sqrMagnitude < .001f) forward = view != null ? Vector3.ProjectOnPlane(view.up, Vector3.up) : Vector3.forward;
        forward.Normalize();
        direction = input.sqrMagnitude > .001f ?
            (forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x).normalized : forward;
        float distance = Mathf.Lerp(minimumDistance, Mathf.Max(minimumDistance, maximumDistance), input.magnitude);
        float groundOffset = navigation != null ? -navigation.baseOffset * Mathf.Abs(transform.lossyScale.y) : 0f;
        origin = transform.position + Vector3.up * (groundOffset + 1.4f);
        if (StoneFlight.IsObstructed(origin, transform, collisionMask))
        {
            HasLanding = false;
            arc.positionCount = 2;
            arc.SetPosition(0, origin); arc.SetPosition(1, origin + direction * .2f);
            arc.startColor = arc.endColor = blockedColor; arc.enabled = true;
            landingRing.enabled = false;
            return;
        }
        Vector3 target = transform.position + direction * distance;
        bool foundGround = false;
        float nearest = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(target + Vector3.up * 6f, Vector3.down, 22f,
            collisionMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<StoneFlight>() != null ||
                hit.collider.GetComponentInParent<NPCController>() != null || hit.distance >= nearest) continue;
            nearest = hit.distance; target = hit.point + Vector3.up * StoneFlight.Radius; foundGround = true;
        }
        float travel = Mathf.Lerp(.65f, 1.65f, input.magnitude);
        velocity = (target - origin - StoneFlight.Gravity * (.5f * travel * travel)) / travel;
        flightDuration = travel + 1f;
        HasLanding = false; landing = target;
        arc.positionCount = 1; arc.SetPosition(0, origin);
        Vector3 from = origin;
        for (int i = 1; i <= Mathf.CeilToInt(flightDuration / StoneFlight.Step); i++)
        {
            float time = Mathf.Min(flightDuration, i * StoneFlight.Step);
            Vector3 to = StoneFlight.Position(origin, velocity, time);
            if (StoneFlight.Sweep(from, to, transform, collisionMask, out RaycastHit hit))
            {
                to = hit.point + hit.normal * StoneFlight.Radius; landing = hit.point;
                HasLanding = true;
                arc.positionCount = i + 1; arc.SetPosition(i, to);
                DrawLanding(hit.normal);
                break;
            }
            arc.positionCount = i + 1; arc.SetPosition(i, to); from = to;
        }
        // A wall contact is a real impact and is shown at the first point of contact.
        Color color = HasLanding && foundGround ? trajectoryColor : blockedColor;
        arc.startColor = arc.endColor = color;
        landingRing.startColor = landingRing.endColor = color;
        arc.enabled = true; landingRing.enabled = HasLanding;
    }
    void EnsurePreview()
    {
        if (arc != null) return;
        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        lineMaterial = new Material(shader);
        arc = CreateLine("Stone Trajectory", .055f);
        landingRing = CreateLine("Stone Landing", .045f);
    }
    LineRenderer CreateLine(string name, float width)
    {
        var go = new GameObject(name); go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial; line.useWorldSpace = true;
        line.startWidth = line.endWidth = width; line.numCapVertices = 3;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false; line.enabled = false;
        return line;
    }
    void DrawLanding(Vector3 normal)
    {
        Vector3 right = Vector3.Cross(normal, Vector3.forward);
        if (right.sqrMagnitude < .01f) right = Vector3.Cross(normal, Vector3.up);
        right.Normalize(); Vector3 up = Vector3.Cross(normal, right);
        landingRing.positionCount = 33;
        for (int i = 0; i <= 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32;
            landingRing.SetPosition(i, landing + normal * .035f + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * .4f);
        }
    }
    public bool Release()
    {
        if (!IsAiming || !CanContinue) { CancelAim(); return false; }
        RefreshAim();
        if (!HasLanding || input.sqrMagnitude < .001f) { CancelAim(); return false; }
        IsAiming = false; HidePreview();
        actor = player.CharacterAnimator;
        savedRootMotion = actor.applyRootMotion; savedCulling = actor.cullingMode;
        savedRotation = navigation != null && navigation.updateRotation;
        actor.applyRootMotion = false; actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (navigation != null) navigation.updateRotation = false;
        transform.rotation = Quaternion.LookRotation(direction);
        actor.SetBool("Run", false); actor.SetBool("Stab", false); actor.SetBool("Takedown", false);
        stateHash = Animator.StringToHash(throwState);
        actor.CrossFadeInFixedTime(stateHash, .1f, 0, 0f);
        IsThrowing = true; released = false; throwStarted = Time.time;
        nextThrowAt = Time.time + cooldown;
        return true;
    }
    void FinishThrow(bool cancelled = false)
    {
        if (!IsThrowing) return;
        IsThrowing = false;
        if (actor != null)
        {
            actor.applyRootMotion = savedRootMotion; actor.cullingMode = savedCulling;
            if (actor.isActiveAndEnabled && (!TryGetComponent(out PlayerHealth health) || (!health.isDead && health.health > 0f)))
            {
                // Play also clears a throw CrossFade queued earlier in this same frame.
                if (cancelled) actor.Play("Base Layer.Idle", 0, 0f);
                else actor.CrossFadeInFixedTime("Base Layer.Idle", .12f);
            }
        }
        if (navigation != null) navigation.updateRotation = savedRotation;
        player.StopForCarry(); // Keep the movement facing in sync with the completed throw.
    }
    void HidePreview() { if (arc != null) arc.enabled = false; if (landingRing != null) landingRing.enabled = false; }
    public void CancelAim() { IsAiming = false; HidePreview(); }
    public void Cancel() { CancelAim(); FinishThrow(true); }
    void OnDisable() => Cancel();
    void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
    void OnDestroy() { if (lineMaterial != null) Destroy(lineMaterial); }
}
