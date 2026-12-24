using System;
using Cinemachine;
using UnityEngine;

// Frame the animated bodies before the Cinemachine brain evaluates its late update.
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public class TakedownCamera : MonoBehaviour
{
    [SerializeField] CinemachineVirtualCamera virtualCamera;
    [SerializeField, Range(25f, 65f)] float fieldOfView = 42f;
    [SerializeField, Min(0f)] float blendInDuration = 0.25f;
    [SerializeField, Min(0f)] float blendOutDuration = 0.4f;
    [SerializeField, Range(0f, 30f)] float orbitDegrees = 10f;
    [Tooltip("Extra opening distance. The camera eases inward over the first third of the animation.")]
    [SerializeField, Range(0f, 0.5f)] float openingPullback = 0.2f;
    [Tooltip("Extra distance restored during the final third before returning to gameplay.")]
    [SerializeField, Range(0f, 0.5f)] float finishingPullback = 0.15f;
    [Tooltip("Downward viewing angle for takedowns that use the elevated camera, such as Head Stomp.")]
    [SerializeField, Range(20f, 65f)] float elevatedViewAngle = 38f;
    [Tooltip("Distance multiplier for Player Top. 0.85 brings the current gameplay view 15% closer, while keeping both actors in frame.")]
    [SerializeField, Range(0.5f, 1f)] float playerTopDistanceScale = 0.85f;
    [Tooltip("Downward viewing angle for Player Front, looking at the pair from ahead of the Player.")]
    [SerializeField, Range(0f, 35f)] float playerFrontViewAngle = 10f;
    [SerializeField, Min(0f)] float framingMargin = 0.25f;
    [SerializeField] LayerMask obstructionLayers = ~0;

    [Header("Confined Spaces")]
    [Tooltip("Maximum field of view used when a wall prevents the normal framing distance.")]
    [SerializeField, Range(60f, 110f)] float maximumConfinedFieldOfView = 95f;
    [SerializeField, Min(0.05f)] float cameraClearance = 0.18f;
    [Tooltip("Extra horizontal room reserved for moving hands and falling bodies.")]
    [SerializeField, Min(0f)] float animationFramingPadding = 0.2f;
    [Tooltip("How long a minor obstruction must persist before choosing another view.")]
    [SerializeField, Range(0.05f, 0.5f)] float obstructionHoldTime = 0.2f;

    static readonly HumanBodyBones[] framingBones = {
        HumanBodyBones.Head, HumanBodyBones.Hips,
        HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
        HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot
    };

    CinemachineVirtualCamera entryCamera;
    Animator attacker, victim;
    Transform[] bones;
    Transform attackerRoot, victimRoot;
    Camera outputCamera;
    PlayerCameraOrbit directOrbit;
    CinemachineBrain brain;
    ICinemachineCamera gameplayCamera;
    CinemachineBlenderSettings originalBlends, shotBlends;
    bool brainIgnoredTimeScale, ownsBrainClock, ownsBlendStep;
    Quaternion facing;
    Quaternion gameplayRotation;
    Vector3 gameplayPosition;
    LensSettings gameplayLens;
    TakedownCameraAngle shotAngle;
    Vector3 focus;
    float distance, side, gameplayDistance;
    bool shooting, paused, ownsCamera;
    TakedownCameraPlacement placement;
    Bounds framingEnvelope;
    Vector3 heldDirection, orbitDirection;
    Quaternion heldRotation;
    float heldFieldOfView, orbitStartProgress, obstructedFor;
    bool confined, overheadFallback;
    bool carrying;
    Vector3 carryAnchor, carryCameraPosition;
    Quaternion carryCameraRotation;

    // Set for attacks that must stay cinematic from start to finish, even when a side view gets blocked.
    public bool KeepShot { get; set; }
    // Which side of the guard a new shot tries first: 1 is their right.
    public float PreferredSide { get; set; } = 1f;
    // 0 frames both actors, 1 frames the attacker alone. Only side shots use it.
    public float Follow { get; set; }
    // Degrees a side shot has turned from square toward the attacker's back.
    public float Swing { get; set; }
    // A thrown body leaves its root far behind, so frame the bodies only.
    bool sideShot, bodiesOnly;
    // Puts the actors into this frame's pose, so the shot frames them where they will be drawn.
    public Action PlaceActors { get; set; }
    // How much of both bodies a side shot must show before it gives up its angle.
    const float sideShotVisibility = 0.5f;

    // Slow motion slows the actors, not the camera: it must still arrive and follow in real time.
    static float ShotDeltaTime => Mathf.Min(TakedownClock.DeltaTime, Time.maximumDeltaTime);

    // Cinemachine blends on real time too, so give it the length of a recorded frame.
    void UpdateBlendClock(bool active)
    {
        bool wanted = active && TakedownClock.IsRecording;
        if (wanted) CinemachineCore.UniformDeltaTimeOverride = TakedownClock.DeltaTime;
        else if (ownsBlendStep) CinemachineCore.UniformDeltaTimeOverride = -1f;
        ownsBlendStep = wanted;
    }

    void SetRealTimeBlends(bool value)
    {
        UpdateBlendClock(value);
        if (brain == null || value == ownsBrainClock) return;
        if (value) brainIgnoredTimeScale = brain.m_IgnoreTimeScale;
        brain.m_IgnoreTimeScale = value || brainIgnoredTimeScale;
        ownsBrainClock = value;
    }

    public bool IsActive => shooting && !paused && virtualCamera != null && virtualCamera.isActiveAndEnabled;
    public CinemachineVirtualCamera VirtualCamera => virtualCamera;
    public TakedownCameraAngle ActiveAngle => shotAngle;
    public bool IsConfined => confined;
    public bool IsOverheadFallback => overheadFallback;
    public bool IsCarryView => shooting && carrying;
    bool UsesGameplayView => shotAngle == TakedownCameraAngle.PlayerTop || shotAngle == TakedownCameraAngle.PlayerFront;

    public void Begin(Animator attackerAnimator, Animator victimAnimator, bool elevatedAngle = false)
        => Begin(attackerAnimator, victimAnimator, elevatedAngle ? TakedownCameraAngle.Elevated : TakedownCameraAngle.Standard);

    public void Begin(Animator attackerAnimator, Animator victimAnimator, TakedownCameraAngle angle)
        => BeginShot(attackerAnimator, victimAnimator, angle, false);

    public void BeginCarry(Animator attackerAnimator, Animator victimAnimator, TakedownCameraAngle angle = TakedownCameraAngle.Standard)
        => BeginShot(attackerAnimator, victimAnimator, angle, true);

    void BeginShot(Animator attackerAnimator, Animator victimAnimator, TakedownCameraAngle angle, bool carryView)
    {
        End();
        if (!isActiveAndEnabled || attackerAnimator == null || victimAnimator == null)
            return;
        outputCamera = Camera.main;
        if (outputCamera == null || !outputCamera.TryGetComponent(out CinemachineBrain activeBrain))
            return;
        directOrbit = outputCamera.GetComponent<PlayerCameraOrbit>();
        if (directOrbit != null && !directOrbit.SuspendForCinematic(this))
            directOrbit = null;
        if (!activeBrain.isActiveAndEnabled)
        {
            End();
            return;
        }

        if (virtualCamera == null)
        {
            var cameraObject = new GameObject("Player Takedown Camera (" + GetInstanceID() + ")");
            cameraObject.SetActive(false);
            cameraObject.transform.SetParent(transform, false);
            virtualCamera = cameraObject.AddComponent<CinemachineVirtualCamera>();
            ownsCamera = true;
        }
        if (entryCamera == null)
        {
            var entryObject = new GameObject("Takedown Entry (" + GetInstanceID() + ")");
            entryObject.SetActive(false);
            entryObject.transform.SetParent(transform, false);
            entryCamera = entryObject.AddComponent<CinemachineVirtualCamera>();
        }
        ConfigureBlends(activeBrain);
        attacker = attackerAnimator;
        victim = victimAnimator;
        attackerRoot = CollisionRoot(attacker);
        victimRoot = CollisionRoot(victim);
        carrying = carryView;
        carryAnchor = attacker.transform.position;
        shotAngle = angle == TakedownCameraAngle.Automatic ? TakedownCameraAngle.Standard : angle;
        CaptureGameplayView(activeBrain);
        bones = GetFramingBones(attacker, victim);
        facing = Quaternion.Euler(0f, victim.transform.eulerAngles.y, 0f);
        virtualCamera.m_Lens = UsesGameplayView ? gameplayLens : LensSettings.Default;
        if (!UsesGameplayView)
            virtualCamera.m_Lens.FieldOfView = fieldOfView;
        virtualCamera.m_Lens.ModeOverride = UsesGameplayView && gameplayLens.Orthographic
            ? LensSettings.OverrideModes.Orthographic : LensSettings.OverrideModes.Perspective;
        virtualCamera.m_Lens.NearClipPlane = 0.05f;
        virtualCamera.m_Lens.FarClipPlane = outputCamera.farClipPlane;
        virtualCamera.Follow = virtualCamera.LookAt = null;
        // Leave gameplay cameras enabled so Cinemachine can blend back to their current view.
        int highestPriority = CinemachineCore.Instance.VirtualCameraCount > 0
            ? CinemachineCore.Instance.GetVirtualCamera(0).Priority : 10;
        virtualCamera.Priority = highestPriority < int.MaxValue ? Mathf.Max(100, highestPriority + 1) : int.MaxValue;

        Bounds bounds = ActorBounds();
        focus = bounds.center;
        gameplayDistance = Vector3.Distance(gameplayPosition, focus);
        side = 1f;
        if (!UsesGameplayView)
        {
            placement = new TakedownCameraPlacement(attackerRoot, victimRoot, bones,
                obstructionLayers, cameraClearance, virtualCamera.m_Lens.NearClipPlane);
            framingEnvelope = CinematicBounds(bounds);
            Vector3 preferred = ViewDirection(1f, 0f), alternate = ViewDirection(-1f, 0f);
            bool startLeft = PreferredSide < 0f;
            if (!placement.FindBest(framingEnvelope, startLeft ? alternate : preferred, startLeft ? preferred : alternate, fieldOfView,
                Mathf.Max(fieldOfView, maximumConfinedFieldOfView), outputCamera.aspect, out var initial))
            {
                // Keep the established gameplay view when no physical camera
                // position can show both bodies. Never force the lens into a wall.
                End();
                return;
            }
            side = Vector3.Angle(initial.direction, preferred) <= Vector3.Angle(initial.direction, alternate) ? 1f : -1f;
            heldDirection = orbitDirection = initial.direction;
            heldRotation = initial.rotation;
            heldFieldOfView = initial.fieldOfView;
            overheadFallback = initial.overhead;
            distance = initial.distance;
            confined = initial.overhead || initial.fieldOfView > fieldOfView + 0.1f;
            // Reserve the whole orbit before it starts, so a clear opening shot
            // does not drift into a nearby corner halfway through the animation.
            for (int step = 1; step <= 2 && !confined && !carrying; step++)
                confined = !placement.TryPlace(framingEnvelope, OrbitDirection(step * 0.5f),
                    fieldOfView, fieldOfView, outputCamera.aspect, 0f, out var orbit) ||
                    !orbit.fullyVisible || !placement.CanMove(initial.position, orbit.position);
            orbitStartProgress = Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime);
            obstructedFor = 0f;
        }
        else
        {
            confined = false;
            distance = DesiredDistance(bounds, ViewDirection(side, 0f));
        }
        shooting = true;
        paused = false;
        SetRealTimeBlends(true);
        UpdateShot(true);
        if (!shooting)
            return;
        bool entryBlocked = placement != null && !placement.CanMove(outputCamera.transform.position, virtualCamera.transform.position);
        ConfigureEntryBlend(entryBlocked);
        if (directOrbit != null && !entryBlocked)
            SeedDirectEntry();
        virtualCamera.gameObject.SetActive(true);
        virtualCamera.PreviousStateIsValid = false;
        entryCamera.gameObject.SetActive(false);
    }

    // Carry the running shot into the next animation of the same attack, without
    // returning to gameplay or snapping the orbit back to its first angle.
    public void Continue(Animator attackerAnimator, Animator victimAnimator, TakedownCameraAngle angle)
    {
        if (!shooting || UsesGameplayView || attacker != attackerAnimator || victim != victimAnimator)
        {
            Begin(attackerAnimator, victimAnimator, angle);
            return;
        }
        orbitDirection = heldDirection;
        orbitStartProgress = Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime);
        obstructedFor = 0f;
    }

    // Swing the running shot square to the pair: guard on the left, attacker on the right,
    // or the mirrored view when that side is blocked. It frames closely and can follow the attacker.
    public void UseSideShot(SecondaryTakedowns.Move move)
    {
        bodiesOnly = move.FramesBodies;
        if (!shooting || UsesGameplayView || placement == null) return;
        facing = Quaternion.Euler(0f, victim.transform.eulerAngles.y, 0f);
        sideShot = true;
        Bounds pair = CinematicBounds(ActorBounds());
        // A little furniture in front of a leg is better than losing the angle, but a clear view of
        // the preferred side comes first. A side that gets blocked further into the move loses to
        // one that shows it to the end.
        float best = float.NegativeInfinity;
        foreach (float shotSide in new[] { 1f, -1f })
        foreach (float height in new[] { 0.2f, 0.45f })
        {
            Vector3 direction = facing * new Vector3(shotSide, height, 0f).normalized;
            if (!placement.TryPlace(pair, direction, fieldOfView, fieldOfView, outputCamera.aspect, 0f, out var shot) ||
                !placement.ViewClear(shot.position, 0.75f)) continue;
            float score = (shot.fullyVisible ? 0.15f : 0f) + (shotSide > 0f ? 0.06f : 0f) + (height < 0.3f ? 0.03f : 0f) +
                PathVisibility(move, direction, shotSide);
            if (score <= best) continue;
            best = score;
            side = shotSide;
            confined = overheadFallback = false;
            heldDirection = orbitDirection = direction;
            heldRotation = shot.rotation;
        }
    }

    // How much of the whole move can be seen from this direction, 0 to 1.
    float PathVisibility(SecondaryTakedowns.Move move, Vector3 direction, float shotSide)
    {
        if (move.path == null || move.path.Length == 0) return 0f;
        float maximum = Mathf.Max(fieldOfView, maximumConfinedFieldOfView), seen = 0f;
        for (int step = 0; step < move.path.Length; step++)
        {
            Bounds local = move.path[step];
            Vector3 right = facing * Vector3.right * local.extents.x, ahead = facing * Vector3.forward * local.extents.z;
            var bodies = new Bounds(victim.transform.position + facing * local.center, 2f * new Vector3(
                Mathf.Abs(right.x) + Mathf.Abs(ahead.x), local.extents.y, Mathf.Abs(right.z) + Mathf.Abs(ahead.z)));
            Bounds framed = bodies;
            framed.Expand(framingMargin * 2f);
            Vector3 view = Quaternion.AngleAxis(-move.SwingAt(move.PathPhase(step)) * shotSide, Vector3.up) * direction;
            if (placement.TryPlace(framed, view, fieldOfView, maximum, outputCamera.aspect, 0f, out var shot))
                seen += placement.Visibility(shot.position, bodies);
        }
        return seen / move.path.Length;
    }

    // True once the actors can be seen from a proper cinematic position, for a shot
    // that had to open with a simpler view.
    public bool CanUpgradeShot()
    {
        if (!shooting || paused || !UsesGameplayView || outputCamera == null) return false;
        var search = new TakedownCameraPlacement(attackerRoot, victimRoot, bones, obstructionLayers, cameraClearance, 0.05f);
        return search.FindGrounded(CinematicBounds(ActorBounds()), ViewDirectionFor(1f), ViewDirectionFor(-1f), fieldOfView,
            Mathf.Max(fieldOfView, maximumConfinedFieldOfView), outputCamera.aspect, out _);
    }

    Vector3 ViewDirectionFor(float shotSide) => facing * new Vector3(shotSide, 0.25f, -0.35f).normalized;

    void SeedDirectEntry()
    {
        // The brain was suspended in joystick mode. Seed its outgoing camera
        // from the real gameplay pose so it can blend without using stale state.
        entryCamera.m_Lens = LensSettings.FromCamera(outputCamera);
        entryCamera.transform.SetPositionAndRotation(outputCamera.transform.position, outputCamera.transform.rotation);
        entryCamera.Priority = virtualCamera.Priority - 1;
        entryCamera.gameObject.SetActive(true);
        entryCamera.InternalUpdateCameraState(Vector3.up, -1f);
        var update = brain.m_UpdateMethod;
        var blendUpdate = brain.m_BlendUpdateMethod;
        try
        {
            brain.m_UpdateMethod = CinemachineBrain.UpdateMethod.ManualUpdate;
            brain.m_BlendUpdateMethod = CinemachineBrain.BrainUpdateMethod.LateUpdate;
            brain.ManualUpdate();
        }
        finally
        {
            brain.m_UpdateMethod = update;
            brain.m_BlendUpdateMethod = blendUpdate;
        }
    }

    public void End()
    {
        float directReturnDuration = blendOutDuration;
        if (directOrbit != null && placement != null && outputCamera != null &&
            !placement.CanMove(outputCamera.transform.position, directOrbit.GameplayPosition))
            directReturnDuration = 0f;
        // A safe cinematic and a safe gameplay view can still have a wall between
        // them. Do not blend the output camera through that wall on the way back.
        if (shooting && placement != null && outputCamera != null && gameplayCamera != null && gameplayCamera.IsValid)
            ConfigureExitBlend(!placement.CanMove(outputCamera.transform.position, gameplayCamera.State.FinalPosition));
        shooting = paused = carrying = sideShot = bodiesOnly = false;
        Follow = Swing = 0f;
        SetRealTimeBlends(false);
        if (virtualCamera != null)
            virtualCamera.gameObject.SetActive(false);
        attacker = victim = null;
        attackerRoot = victimRoot = null;
        bones = null;
        placement = null;
        confined = false;
        overheadFallback = false;
        if (directOrbit != null)
        {
            directOrbit.ResumeFromCinematic(this, directReturnDuration);
            directOrbit = null;
        }
    }

    public void SetPaused(bool value)
    {
        paused = value;
        if (!shooting || virtualCamera == null)
            return;
        SetRealTimeBlends(!value);
        if (!paused && (attacker == null || victim == null))
            End();
        // The pause menu blurs the current camera. Keep this shot live while
        // its animation and camera motion are frozen, so the brain cannot switch
        // to a stale gameplay view underneath the blur or blend from it on resume.
    }

    void LateUpdate()
    {
        if (!shooting)
            return;
        if (attacker == null || victim == null || !attacker.gameObject.activeInHierarchy || !victim.gameObject.activeInHierarchy)
        {
            End();
            return;
        }
        if (paused) return;
        UpdateBlendClock(true);
        PlaceActors?.Invoke();
        if (shooting) UpdateShot(false);
    }

    void UpdateShot(bool immediate)
    {
        if (carrying)
        {
            // Move the retained framing envelope with the pair. Accumulating
            // world-space bounds would zoom out to include everywhere they walked.
            Vector3 motion = attacker.transform.position - carryAnchor;
            carryAnchor = attacker.transform.position;
            framingEnvelope.center += motion;
            focus += motion;
            if (!immediate)
                // The owned camera is a child of the Player. Cancel inherited
                // body turns so joystick steering keeps a stable viewing heading.
                virtualCamera.transform.SetPositionAndRotation(carryCameraPosition + motion, carryCameraRotation);
        }
        Bounds bounds = ActorBounds();
        if (!UsesGameplayView)
        {
            UpdateCinematicShot(bounds, immediate);
            return;
        }
        float progress = carrying ? 0f : Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime);
        Vector3 direction = ViewDirection(side, progress);
        float damping = immediate ? 1f : 1f - Mathf.Exp(-8f * ShotDeltaTime);
        focus = Vector3.Lerp(focus, bounds.center, damping);
        UpdateOrthographicFraming(bounds, direction);
        distance = Mathf.Lerp(distance, DesiredDistance(bounds, direction), damping);
        float clearDistance = ClearDistance(focus, direction, distance);
        PublishPose(focus + direction * clearDistance, ViewRotation(direction));
    }

    Bounds CinematicBounds(Bounds bounds)
    {
        float padding = sideShot ? 0.05f : animationFramingPadding;
        bounds.Expand(new Vector3(padding * 2f, 0f, padding * 2f));
        return bounds;
    }

    void UpdateCinematicShot(Bounds animatedBounds, bool immediate)
    {
        Bounds padded = CinematicBounds(animatedBounds);
        // Expand immediately for a moving limb, then release old space slowly.
        // Retaining every earlier pose forever turns the close shot into a wide shot.
        float release = immediate ? 1f : 1f - Mathf.Exp((sideShot ? -9f : -2f) * ShotDeltaTime);
        framingEnvelope.SetMinMax(
            Vector3.Min(padded.min, Vector3.Lerp(framingEnvelope.min, padded.min, release)),
            Vector3.Max(padded.max, Vector3.Lerp(framingEnvelope.max, padded.max, release)));
        // Swing into a side shot gently, then keep up with a body that is about to fly.
        float sideProgress = Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime);
        float damping = immediate ? 1f : 1f - Mathf.Exp(-(sideShot ? Mathf.Lerp(8f, 60f, sideProgress / 0.25f) : 8f) * ShotDeltaTime);
        // The camera's own position is smoothed below; smoothing its aim as well would double the lag.
        Vector3 nextFocus = sideShot ? framingEnvelope.center : Vector3.Lerp(focus, framingEnvelope.center, damping);
        Bounds framed = TakedownCameraPlacement.Recenter(framingEnvelope, nextFocus);
        float progress = carrying ? 0f : Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime - orbitStartProgress);
        Vector3 direction = confined ? heldDirection : OrbitDirection(progress);
        Quaternion solveRotation = overheadFallback ? heldRotation : Quaternion.LookRotation(-direction, Vector3.up);
        float maximum = Mathf.Max(fieldOfView, maximumConfinedFieldOfView);
        float dollyDistance = TakedownCameraPlacement.RequiredDistance(framed,
            solveRotation, fieldOfView, outputCamera.aspect, virtualCamera.m_Lens.NearClipPlane) * DollyScale(progress);
        bool found = placement.TryPlace(framed, direction, solveRotation, fieldOfView, maximum,
            outputCamera.aspect, dollyDistance, out var candidate) &&
            (Follow > 0.05f || candidate.fullyVisible || (sideShot && candidate.visibility >= sideShotVisibility));
        if (!found && sideShot)
        {
            // Look over whatever is in the way rather than cutting to the other side of the pair.
            foreach (float height in new[] { 0.45f, 0.75f })
            {
                Vector3 raised = new Vector3(direction.x, 0f, direction.z).normalized + Vector3.up * height;
                if (!placement.TryPlace(framed, raised.normalized, fieldOfView, maximum, outputCamera.aspect, 0f, out candidate) ||
                    candidate.visibility < sideShotVisibility) continue;
                orbitDirection = Quaternion.AngleAxis(Swing * side, Vector3.up) * raised.normalized;
                found = true;
                break;
            }
        }
        if (!found)
        {
            // Stop the orbit and discard stale envelope space before changing
            // camera sides. A hand touching a prop must not trigger a top shot.
            found = placement.TryPlace(padded, heldDirection, heldRotation, fieldOfView, maximum,
                outputCamera.aspect, 0f, out candidate) && placement.ViewClear(candidate.position, 0.75f);
            if (found)
            {
                confined = true;
                framingEnvelope = framed = padded;
                nextFocus = padded.center;
            }
        }
        bool crossed = false;
        if (!found && sideShot)
        {
            // Turn as far as needed without leaving this side of the pair.
            Vector3 square = facing * Vector3.right * side;
            foreach (float visible in new[] { 0.999f, 0.75f, sideShotVisibility })
            {
                found = placement.FindGrounded(padded, heldDirection, heldDirection, fieldOfView,
                    maximum, outputCamera.aspect, out candidate, visible, square);
                if (!found) continue;
                framingEnvelope = framed = padded;
                nextFocus = padded.center;
                break;
            }
        }
        if (!found)
        {
            crossed = sideShot;
            found = placement.FindGrounded(padded, heldDirection, ViewDirection(-side, 0f), fieldOfView,
                maximum, outputCamera.aspect, out candidate) ||
                placement.FindGrounded(padded, heldDirection, ViewDirection(-side, 0f), fieldOfView,
                    maximum, outputCamera.aspect, out candidate, 0.75f);
            if (found)
            {
                confined = true;
                framingEnvelope = framed = padded;
                nextFocus = padded.center;
            }
        }
        if (!found)
        {
            obstructedFor += ShotDeltaTime;
            bool canHold = !immediate && placement.PoseUsable(virtualCamera.transform.position,
                virtualCamera.transform.rotation, virtualCamera.m_Lens.FieldOfView, padded,
                outputCamera.aspect, 0.75f);
            if (canHold && obstructedFor < obstructionHoldTime) return;
            if (!placement.FindOverhead(padded, fieldOfView, maximum, outputCamera.aspect, out candidate))
            {
                // Retain a physically safe view of both actors during a brief
                // animation contact instead of returning to gameplay mid-attack.
                if (canHold) return;
                if (KeepShot)
                {
                    // Look from ahead until a side view opens again; see CanUpgradeShot.
                    shotAngle = TakedownCameraAngle.PlayerFront;
                    obstructedFor = 0f;
                    Vector3 ahead = ViewDirection(side, 0f);
                    focus = animatedBounds.center;
                    distance = DesiredDistance(animatedBounds, ahead);
                    PublishPose(focus + ahead * ClearDistance(focus, ahead, distance), ViewRotation(ahead));
                    virtualCamera.PreviousStateIsValid = false;
                    return;
                }
                End();
                return;
            }
            confined = true;
            framingEnvelope = framed = padded;
            nextFocus = padded.center;
        }
        bool changedToOverhead = candidate.overhead && !overheadFallback;
        overheadFallback = candidate.overhead;
        obstructedFor = 0f;
        float fov = Mathf.Lerp(heldFieldOfView, candidate.fieldOfView, damping);
        // Widen immediately if needed; ease back into the authored close lens.
        heldFieldOfView = Mathf.Max(candidate.fieldOfView, fov);
        Vector3 target = candidate.position;
        Quaternion rotation = candidate.rotation;
        // Gliding to the other side would pass through the actors.
        bool cut = changedToOverhead || crossed;
        if (!immediate && !cut)
        {
            Vector3 blended = Vector3.Lerp(virtualCamera.transform.position, target, damping);
            Quaternion blendedRotation = Quaternion.Slerp(virtualCamera.transform.rotation, rotation, damping);
            if (placement.CanMove(virtualCamera.transform.position, blended) &&
                (sideShot || placement.PoseUsable(blended, blendedRotation, heldFieldOfView, framed, outputCamera.aspect)))
            {
                target = blended;
                rotation = blendedRotation;
            }
            else
                cut = !placement.CanMove(virtualCamera.transform.position, candidate.position);
        }
        focus = nextFocus;
        distance = candidate.distance;
        heldDirection = candidate.direction;
        heldRotation = candidate.rotation;
        virtualCamera.m_Lens.FieldOfView = heldFieldOfView;
        PublishPose(target, rotation);
        if (cut)
        {
            virtualCamera.PreviousStateIsValid = false;
            if (brain != null && ReferenceEquals(brain.ActiveVirtualCamera, virtualCamera) && brain.ActiveBlend != null)
                brain.ActiveBlend = null;
        }
    }

    Vector3 OrbitDirection(float progress) =>
        sideShot ? Quaternion.AngleAxis(-Swing * side, Vector3.up) * orbitDirection : Quaternion.AngleAxis(orbitDegrees * progress * side, Vector3.up) * orbitDirection;

    float DollyScale(float progress)
    {
        if (carrying || sideShot) return 1f;
        float approach = 1f - Mathf.SmoothStep(0f, 1f, progress / 0.32f);
        float release = Mathf.SmoothStep(0f, 1f, (progress - 0.65f) / 0.35f);
        return 1f + openingPullback * approach + finishingPullback * release;
    }

    void PublishPose(Vector3 position, Quaternion rotation)
    {
        virtualCamera.transform.SetPositionAndRotation(position, rotation);
        if (carrying)
        {
            carryCameraPosition = position;
            carryCameraRotation = rotation;
        }
        // The camera is positioned manually. Publish the solved pose AND lens
        // immediately, even if SmartUpdate has already cached this frame's state.
        virtualCamera.InternalUpdateCameraState(Vector3.up, -1f);
    }

    Vector3 ViewDirection(float shotSide, float progress)
    {
        if (shotAngle == TakedownCameraAngle.PlayerTop)
            return gameplayRotation * Vector3.back;
        if (shotAngle == TakedownCameraAngle.PlayerFront)
            return facing * new Vector3(0f, Mathf.Tan(playerFrontViewAngle * Mathf.Deg2Rad), 1f).normalized;
        Vector3 localDirection = new Vector3(shotSide, 0.25f, -0.35f);
        if (shotAngle == TakedownCameraAngle.Elevated)
            localDirection.y = Mathf.Tan(elevatedViewAngle * Mathf.Deg2Rad) *
                new Vector2(localDirection.x, localDirection.z).magnitude;
        return facing * Quaternion.Euler(0f, orbitDegrees * progress * shotSide, 0f) *
            localDirection.normalized;
    }

    Quaternion ViewRotation(Vector3 direction) => shotAngle == TakedownCameraAngle.PlayerTop
        ? gameplayRotation : Quaternion.LookRotation(-direction, Vector3.up);

    void CaptureGameplayView(CinemachineBrain activeBrain)
    {
        if (directOrbit != null)
        {
            gameplayRotation = outputCamera.transform.rotation;
            gameplayPosition = outputCamera.transform.position;
            gameplayLens = LensSettings.FromCamera(outputCamera);
            gameplayCamera = null;
            return;
        }
        ICinemachineCamera source = activeBrain.ActiveVirtualCamera;
        // Re-entering a shot can happen before the Brain has blended back. Read
        // the live gameplay camera instead of copying our outgoing takedown view.
        if (ReferenceEquals(source, virtualCamera))
        {
            source = null;
            for (int index = 0; index < CinemachineCore.Instance.VirtualCameraCount; index++)
            {
                CinemachineVirtualCameraBase candidate = CinemachineCore.Instance.GetVirtualCamera(index);
                if (candidate != virtualCamera && candidate.isActiveAndEnabled)
                {
                    source = candidate;
                    break;
                }
            }
        }
        gameplayRotation = source != null ? source.State.FinalOrientation : outputCamera.transform.rotation;
        gameplayPosition = source != null ? source.State.FinalPosition : outputCamera.transform.position;
        gameplayLens = source != null ? source.State.Lens : LensSettings.FromCamera(outputCamera);
        gameplayCamera = source;
    }

    float DesiredDistance(Bounds bounds, Vector3 direction)
    {
        float framed = FramingDistance(bounds, direction);
        return shotAngle == TakedownCameraAngle.PlayerTop
            ? Mathf.Max(framed, gameplayDistance * playerTopDistanceScale) : framed;
    }

    void UpdateOrthographicFraming(Bounds bounds, Vector3 direction)
    {
        if (!virtualCamera.m_Lens.Orthographic)
            return;
        Quaternion rotation = ViewRotation(direction) * Quaternion.AngleAxis(virtualCamera.m_Lens.Dutch, Vector3.forward);
        float framed = Mathf.Max(ProjectedExtent(bounds.extents, rotation * Vector3.up),
            ProjectedExtent(bounds.extents, rotation * Vector3.right) / Mathf.Max(0.1f, outputCamera.aspect));
        float zoom = shotAngle == TakedownCameraAngle.PlayerTop ? playerTopDistanceScale : 1f;
        virtualCamera.m_Lens.OrthographicSize = Mathf.Max(framed, gameplayLens.OrthographicSize * zoom);
    }

    Bounds ActorBounds()
    {
        Bounds bounds = BoundsOf(null);
        if (sideShot && bodiesOnly)
        {
            bounds = BoundsOf(attacker.transform);
            bounds.Encapsulate(BoundsOf(victim.transform));
        }
        if (sideShot && Follow > 0f)
        {
            Bounds alone = BoundsOf(attacker.transform);
            bounds.SetMinMax(Vector3.Lerp(bounds.min, alone.min, Follow), Vector3.Lerp(bounds.max, alone.max, Follow));
        }
        bounds.Expand(framingMargin * 2f);
        return bounds;
    }

    // One actor's body, or every framed point when no actor is given.
    Bounds BoundsOf(Transform actor)
    {
        var bounds = new Bounds();
        bool any = false;
        foreach (Transform bone in bones)
        {
            // An actor's own root stays on the floor while the body flies.
            if (bone == null || (actor != null && (bone == actor || !bone.IsChildOf(actor)))) continue;
            if (any) bounds.Encapsulate(bone.position);
            else bounds = new Bounds(bone.position, Vector3.zero);
            any = true;
        }
        return bounds;
    }

    static Transform CollisionRoot(Animator actor)
    {
        // Playable models have their Animator below the gameplay object. The
        // navigation capsule and equipment still belong to that outer object.
        var player = actor.GetComponentInParent<PlayerScript>();
        if (player != null) return player.transform;
        var enemy = actor.GetComponentInParent<NPCController>();
        return enemy != null ? enemy.transform : actor.transform;
    }

    static Transform[] GetFramingBones(Animator first, Animator second)
    {
        var result = new System.Collections.Generic.List<Transform>();
        foreach (Animator actor in new[] { first, second })
        {
            if (actor.isHuman)
                foreach (HumanBodyBones bone in framingBones)
                {
                    Transform target = actor.GetBoneTransform(bone);
                    if (target != null)
                        result.Add(target);
                }
            result.Add(actor.transform);
        }
        return result.ToArray();
    }

    float FramingDistance(Bounds bounds, Vector3 direction)
    {
        Quaternion rotation = ViewRotation(direction) * Quaternion.AngleAxis(virtualCamera.m_Lens.Dutch, Vector3.forward);
        Vector3 extents = bounds.extents;
        float halfHeight = ProjectedExtent(extents, rotation * Vector3.up);
        float halfWidth = ProjectedExtent(extents, rotation * Vector3.right);
        float depth = ProjectedExtent(extents, direction);
        if (virtualCamera.m_Lens.Orthographic)
            return Mathf.Max(2f, depth + virtualCamera.m_Lens.NearClipPlane + 0.1f);
        float tangent = Mathf.Tan(virtualCamera.m_Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
        return Mathf.Max(2f, depth + Mathf.Max(halfHeight / tangent,
            halfWidth / (tangent * Mathf.Max(0.1f, outputCamera.aspect))));
    }

    static float ProjectedExtent(Vector3 extents, Vector3 axis)
    {
        return extents.x * Mathf.Abs(axis.x) + extents.y * Mathf.Abs(axis.y) + extents.z * Mathf.Abs(axis.z);
    }

    float ClearDistance(Vector3 origin, Vector3 direction, float desiredDistance)
    {
        float result = desiredDistance;
        foreach (RaycastHit hit in Physics.SphereCastAll(origin, 0.15f, direction, desiredDistance,
            obstructionLayers, QueryTriggerInteraction.Ignore))
        {
            Transform obstacle = hit.collider.transform;
            if (obstacle.IsChildOf(attackerRoot) || obstacle.IsChildOf(victimRoot))
                continue;
            result = Mathf.Min(result, Mathf.Max(0.3f, hit.distance - 0.1f));
        }
        return result;
    }

    void ConfigureBlends(CinemachineBrain activeBrain)
    {
        if (brain == activeBrain && shotBlends != null && brain.m_CustomBlends == shotBlends)
            return;
        ReleaseBlends();
        brain = activeBrain;
        originalBlends = brain.m_CustomBlends;
        shotBlends = ScriptableObject.CreateInstance<CinemachineBlenderSettings>();
        shotBlends.hideFlags = HideFlags.HideAndDontSave;
        var existing = originalBlends != null ? originalBlends.m_CustomBlends : null;
        int count = existing != null ? existing.Length : 0;
        shotBlends.m_CustomBlends = new CinemachineBlenderSettings.CustomBlend[count + 3];
        if (count > 0)
            Array.Copy(existing, shotBlends.m_CustomBlends, count);
        string any = CinemachineBlenderSettings.kBlendFromAnyCameraLabel;
        shotBlends.m_CustomBlends[count] = new CinemachineBlenderSettings.CustomBlend {
            m_From = any, m_To = virtualCamera.Name,
            m_Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, blendInDuration)
        };
        shotBlends.m_CustomBlends[count + 1] = new CinemachineBlenderSettings.CustomBlend {
            m_From = virtualCamera.Name, m_To = any,
            m_Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, blendOutDuration)
        };
        shotBlends.m_CustomBlends[count + 2] = new CinemachineBlenderSettings.CustomBlend {
            m_From = any, m_To = entryCamera.Name,
            m_Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f)
        };
        brain.m_CustomBlends = shotBlends;
    }

    void ConfigureEntryBlend(bool cut)
    {
        if (shotBlends == null)
            return;
        int index = shotBlends.m_CustomBlends.Length - 3;
        var entry = shotBlends.m_CustomBlends[index];
        entry.m_Blend = new CinemachineBlendDefinition(cut ? CinemachineBlendDefinition.Style.Cut :
            CinemachineBlendDefinition.Style.EaseInOut, cut ? 0f : blendInDuration);
        shotBlends.m_CustomBlends[index] = entry;
    }

    void ConfigureExitBlend(bool cut)
    {
        if (shotBlends == null)
            return;
        int index = shotBlends.m_CustomBlends.Length - 2;
        var exit = shotBlends.m_CustomBlends[index];
        exit.m_Blend = new CinemachineBlendDefinition(cut ? CinemachineBlendDefinition.Style.Cut :
            CinemachineBlendDefinition.Style.EaseInOut, cut ? 0f : blendOutDuration);
        shotBlends.m_CustomBlends[index] = exit;
    }

    void ReleaseBlends()
    {
        if (brain != null && brain.m_CustomBlends == shotBlends)
            brain.m_CustomBlends = originalBlends;
        if (shotBlends != null)
            Destroy(shotBlends);
        brain = null;
        originalBlends = shotBlends = null;
    }

    void OnDisable() => End();

    void OnDestroy()
    {
        End();
        ReleaseBlends();
        if (entryCamera != null)
            Destroy(entryCamera.gameObject);
        if (ownsCamera && virtualCamera != null)
            Destroy(virtualCamera.gameObject);
    }
}
