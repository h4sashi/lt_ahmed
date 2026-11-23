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
    float heldFieldOfView, orbitStartProgress, obstructionSince = -1f;
    bool confined, overheadFallback;
    bool carrying;
    Vector3 carryAnchor, carryCameraPosition;
    Quaternion carryCameraRotation;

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
            if (!placement.FindBest(framingEnvelope, preferred, alternate, fieldOfView,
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
            obstructionSince = -1f;
        }
        else
        {
            confined = false;
            distance = DesiredDistance(bounds, ViewDirection(side, 0f));
        }
        shooting = true;
        paused = false;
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
        shooting = paused = carrying = false;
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
        if (!paused)
            UpdateShot(false);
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
        float damping = immediate ? 1f : 1f - Mathf.Exp(-8f * Time.deltaTime);
        focus = Vector3.Lerp(focus, bounds.center, damping);
        UpdateOrthographicFraming(bounds, direction);
        distance = Mathf.Lerp(distance, DesiredDistance(bounds, direction), damping);
        float clearDistance = ClearDistance(focus, direction, distance);
        PublishPose(focus + direction * clearDistance, ViewRotation(direction));
    }

    Bounds CinematicBounds(Bounds bounds)
    {
        bounds.Expand(new Vector3(animationFramingPadding * 2f, 0f, animationFramingPadding * 2f));
        return bounds;
    }

    void UpdateCinematicShot(Bounds animatedBounds, bool immediate)
    {
        Bounds padded = CinematicBounds(animatedBounds);
        // Expand immediately for a moving limb, then release old space slowly.
        // Retaining every earlier pose forever turns the close shot into a wide shot.
        float release = immediate ? 1f : 1f - Mathf.Exp(-2f * Time.deltaTime);
        framingEnvelope.SetMinMax(
            Vector3.Min(padded.min, Vector3.Lerp(framingEnvelope.min, padded.min, release)),
            Vector3.Max(padded.max, Vector3.Lerp(framingEnvelope.max, padded.max, release)));
        float damping = immediate ? 1f : 1f - Mathf.Exp(-8f * Time.deltaTime);
        Vector3 nextFocus = Vector3.Lerp(focus, framingEnvelope.center, damping);
        Bounds framed = TakedownCameraPlacement.Recenter(framingEnvelope, nextFocus);
        float progress = carrying ? 0f : Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime - orbitStartProgress);
        Vector3 direction = confined ? heldDirection : OrbitDirection(progress);
        Quaternion solveRotation = overheadFallback ? heldRotation : Quaternion.LookRotation(-direction, Vector3.up);
        float maximum = Mathf.Max(fieldOfView, maximumConfinedFieldOfView);
        float dollyDistance = TakedownCameraPlacement.RequiredDistance(framed,
            solveRotation, fieldOfView, outputCamera.aspect, virtualCamera.m_Lens.NearClipPlane) * DollyScale(progress);
        bool found = placement.TryPlace(framed, direction, solveRotation, fieldOfView, maximum,
            outputCamera.aspect, dollyDistance, out var candidate) && candidate.fullyVisible;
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
        if (!found)
        {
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
            if (obstructionSince < 0f) obstructionSince = Time.unscaledTime;
            bool canHold = !immediate && placement.PoseUsable(virtualCamera.transform.position,
                virtualCamera.transform.rotation, virtualCamera.m_Lens.FieldOfView, padded,
                outputCamera.aspect, 0.75f);
            if (canHold && Time.unscaledTime - obstructionSince < obstructionHoldTime) return;
            if (!placement.FindOverhead(padded, fieldOfView, maximum, outputCamera.aspect, out candidate))
            {
                // Retain a physically safe view of both actors during a brief
                // animation contact instead of returning to gameplay mid-attack.
                if (canHold) return;
                End();
                return;
            }
            confined = true;
            framingEnvelope = framed = padded;
            nextFocus = padded.center;
        }
        bool changedToOverhead = candidate.overhead && !overheadFallback;
        overheadFallback = candidate.overhead;
        obstructionSince = -1f;
        float fov = Mathf.Lerp(heldFieldOfView, candidate.fieldOfView, damping);
        // Widen immediately if needed; ease back into the authored close lens.
        heldFieldOfView = Mathf.Max(candidate.fieldOfView, fov);
        Vector3 target = candidate.position;
        Quaternion rotation = candidate.rotation;
        bool cut = changedToOverhead;
        if (!immediate && !changedToOverhead)
        {
            Vector3 blended = Vector3.Lerp(virtualCamera.transform.position, target, damping);
            Quaternion blendedRotation = Quaternion.Slerp(virtualCamera.transform.rotation, rotation, damping);
            if (placement.CanMove(virtualCamera.transform.position, blended) &&
                placement.PoseUsable(blended, blendedRotation, heldFieldOfView, framed, outputCamera.aspect))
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
        Quaternion.AngleAxis(orbitDegrees * progress * side, Vector3.up) * orbitDirection;

    float DollyScale(float progress)
    {
        if (carrying) return 1f;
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
        var bounds = new Bounds(bones[0].position, Vector3.zero);
        foreach (Transform bone in bones)
            if (bone != null)
                bounds.Encapsulate(bone.position);
        bounds.Expand(framingMargin * 2f);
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
