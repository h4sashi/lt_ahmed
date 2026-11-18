using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Separate controllers own the pair only while carrying. The selected character's
// original locomotion/combat controller is restored when the body is released.
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerScript))]
[DefaultExecutionOrder(-110)]
public sealed class BodyCarry : MonoBehaviour
{
    public enum CarryPhase { None, PickingUp, Carrying, Dropping }
    [SerializeField, Min(.1f)] float pickupRange = 3.2f;
    [Tooltip("Playback speed for both pickup clips; higher values shorten the movement lock.")]
    [SerializeField, Range(.5f, 3f)] float pickupAnimationSpeed = 1.5f;
    [SerializeField, Min(0f)] float moveSpeed = 2f;
    [SerializeField, Range(.05f, .5f)] float blendDuration = .24f;
    // Grounded opening/closing placements from the paired demo. While lifted,
    // the actual shoulder and torso bones determine the attachment instead.
    [SerializeField] Vector3 pickupOffset = new Vector3(-.03785f, 0, .74426f);
    [SerializeField] Vector3 droppingOffset = new Vector3(.16f, 0, .06067f);
    [Tooltip("Optional adjustment in the player's facing space, in world metres.")]
    [SerializeField] Vector3 bodyOffset;
    [Header("Carry Camera")]
    [SerializeField] bool enableCarryCamera = true;
    [SerializeField] TakedownCameraAngle carryCameraAngle = TakedownCameraAngle.Standard;
    public CarryPhase Phase { get; private set; }
    public bool IsActive => Phase != CarryPhase.None;
    public bool BlocksMovement => Phase == CarryPhase.PickingUp || Phase == CarryPhase.Dropping;
    public float MoveSpeed => moveSpeed;
    public NPCController CarriedBody => body;

    PlayerScript player;
    NavMeshAgent navigation;
    NPCController body;
    Animator actor, victim;
    RuntimeAnimatorController playerController, enemyController, savedController;
    AnimatorCullingMode savedCulling;
    AnimatorUpdateMode savedUpdateMode;
    bool savedRootMotion, savedRotation;
    float savedSpeed, victimSpeedRatio = 1f;
    Vector3 savedVisualPosition, lastPosition, pairedOffset;
    Vector3 offsetFrom, offsetTo;
    float offsetBlend;
    float supportWeight;
    float smoothedMoveSpeed, moveSpeedVelocity, movementChangeTime;
    Transform leftShoulder, rightShoulder, bodySpine, bodyLeftShoulder, bodyRightShoulder;
    string currentClip;
    int attackerStateHash, victimStateHash;
    Button button;
    Button hidingButton;
    TMP_Text hidingLabel;
    BodyHidingSpot pendingHidingSpot;
    BodyHidingSpot uiHidingSpot;
    CarryPhase uiHidingPhase;
    float nextHidingUiRefresh;
    bool hidingActionReachable;
    TMP_Text label;
    RectTransform zoomRect;
    float nextUiSearch;
    TakedownCamera carryCamera;
    TakedownSilhouettes carrySilhouettes;
    readonly Dictionary<GameObject, bool> hiddenWeapons = new Dictionary<GameObject, bool>();

    void Awake()
    {
        player = GetComponent<PlayerScript>();
        navigation = GetComponent<NavMeshAgent>();
        playerController = Resources.Load<RuntimeAnimatorController>("CarryBodyPlayer");
        enemyController = Resources.Load<RuntimeAnimatorController>("CarryBodyEnemy");
    }

    bool CanUse => player != null && player.isActiveAndEnabled && !player.IsCombatPaused &&
        !player.IsAttacking && (player.Stones == null || !player.Stones.BlocksMovement) && !player.IsTakedownSelectionOpen && Time.timeScale > 0f &&
        (!TryGetComponent(out PlayerHealth health) || (!health.isDead && health.health > 0f));

    public NPCController FindNearbyBody()
    {
        if (!CanUse || IsActive || playerController == null || enemyController == null) return null;
        NPCController nearest = null;
        float best = pickupRange * pickupRange;
        // Dead AI components are disabled; physics hitboxes are deliberately off.
        foreach (NPCController candidate in NPCController.DeadBodies)
        {
            if (candidate == null || !candidate.isDead || candidate.IsBodyHidden || candidate.Carrier != null || !candidate.gameObject.activeInHierarchy) continue;
            Vector3 delta = candidate.transform.position - transform.position;
            if (Mathf.Abs(delta.y) > 1.5f) continue;
            if (delta.sqrMagnitude > best || !CanReach(candidate)) continue;
            Animator other = candidate.GetComponent<Animator>();
            if (other == null || !other.isActiveAndEnabled || other.avatar == null || !other.isHuman) continue;
            best = delta.sqrMagnitude;
            nearest = candidate;
        }
        return nearest;
    }

    bool CanReach(NPCController candidate)
        => CanReachBodyAt(candidate, candidate.transform.position);

    internal bool CanReachBodyAt(NPCController candidate, Vector3 position)
    {
        if (candidate == null || navigation == null || !navigation.isActiveAndEnabled || !navigation.isOnNavMesh) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = navigation.agentTypeID, areaMask = navigation.areaMask };
        Vector3 floor = position;
        var otherNavigation = candidate.GetComponent<NavMeshAgent>();
        if (otherNavigation != null) floor.y -= otherNavigation.baseOffset * Mathf.Abs(candidate.transform.lossyScale.y);
        if (!NavMesh.SamplePosition(floor, out NavMeshHit destination, .75f, filter) ||
            NavMesh.Raycast(navigation.nextPosition, destination.position, out _, filter)) return false;
        Vector3 from = transform.position + Vector3.up;
        Vector3 to = new Vector3(position.x, from.y, position.z);
        foreach (RaycastHit hit in Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(candidate.transform) &&
                hit.collider.GetComponentInParent<TriggerEvent>() == null) return false;
        return true;
    }

    public void ExecuteCarry()
    {
        if (!CanUse) return;
        if (Phase == CarryPhase.Carrying) { TryDrop(); return; }
        if (!IsActive) TryPickup(FindNearbyBody());
    }

    public bool TryPickup(NPCController target)
    {
        if (!CanUse || IsActive || target == null || playerController == null || enemyController == null ||
            (target.transform.position - transform.position).sqrMagnitude > pickupRange * pickupRange || !CanReach(target)) return false;
        actor = player.CharacterAnimator;
        victim = target.GetComponent<Animator>();
        if (actor == null || victim == null || !actor.isActiveAndEnabled || !victim.isActiveAndEnabled ||
            !actor.isHuman || !victim.isHuman || !target.TryReserveBody(this)) return false;

        body = target;
        player.StopForCarry();
        Vector3 originalPlayerPosition = transform.position;
        Quaternion originalPlayerRotation = transform.rotation;
        Vector3 originalBodyPosition = target.transform.position;
        Quaternion originalBodyRotation = target.transform.rotation;
        RuntimeAnimatorController originalVictimController = victim.runtimeAnimatorController;
        AnimatorStateInfo originalVictimState = victim.GetCurrentAnimatorStateInfo(0);
        float originalVictimSpeed = victim.speed;
        bool originalVictimRootMotion = victim.applyRootMotion;
        AnimatorCullingMode originalVictimCulling = victim.cullingMode;
        AnimatorUpdateMode originalVictimUpdate = victim.updateMode;
        savedController = actor.runtimeAnimatorController;
        savedRootMotion = actor.applyRootMotion;
        savedCulling = actor.cullingMode;
        savedUpdateMode = actor.updateMode;
        savedSpeed = actor.speed;
        savedRotation = navigation.updateRotation;
        savedVisualPosition = actor.transform.localPosition;
        navigation.updateRotation = false;
        Vector3 corpseHip = victim.GetBoneTransform(HumanBodyBones.Hips).position;
        actor.runtimeAnimatorController = playerController;
        victim.runtimeAnimatorController = enemyController;
        actor.Rebind();
        victim.Rebind();
        leftShoulder = actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        rightShoulder = actor.GetBoneTransform(HumanBodyBones.RightUpperArm);
        bodySpine = victim.GetBoneTransform(HumanBodyBones.Spine);
        bodyLeftShoulder = victim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        bodyRightShoulder = victim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        supportWeight = 0;
        smoothedMoveSpeed = moveSpeedVelocity = movementChangeTime = 0;
        actor.applyRootMotion = victim.applyRootMotion = false;
        actor.cullingMode = victim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        actor.updateMode = victim.updateMode = AnimatorUpdateMode.Normal;
        actor.speed = victim.speed = 1;
        Phase = CarryPhase.PickingUp;

        // Both authored clips use the same facing. Position their opening pose
        // where the corpse actually lies rather than moving it to the player.
        Quaternion facing = target.transform.rotation;
        transform.rotation = facing;
        PlayPair("Start", false);
        Vector3 openingHip = victim.GetBoneTransform(HumanBodyBones.Hips).position;
        Vector3 desired = target.transform.position + corpseHip - openingHip - facing * ScaledOffset(pickupOffset);
        var filter = new NavMeshQueryFilter { agentTypeID = navigation.agentTypeID, areaMask = navigation.areaMask };
        if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, pickupRange, filter) ||
            NavMesh.Raycast(navigation.nextPosition, hit.position, out _, filter) ||
            Vector3.Distance(transform.position, hit.position) > pickupRange || !navigation.Warp(
                hit.position + Vector3.up * navigation.baseOffset * Mathf.Abs(transform.lossyScale.y)))
        {
            Animator restoreVictim = victim;
            Finish();
            navigation.Warp(originalPlayerPosition);
            transform.rotation = originalPlayerRotation;
            player.StopForCarry();
            restoreVictim.runtimeAnimatorController = originalVictimController;
            restoreVictim.Rebind();
            restoreVictim.applyRootMotion = originalVictimRootMotion;
            restoreVictim.cullingMode = originalVictimCulling;
            restoreVictim.updateMode = originalVictimUpdate;
            restoreVictim.speed = originalVictimSpeed;
            if (restoreVictim.HasState(0, originalVictimState.fullPathHash))
                restoreVictim.Play(originalVictimState.fullPathHash, 0, originalVictimState.normalizedTime);
            restoreVictim.Update(0);
            target.transform.SetPositionAndRotation(originalBodyPosition, originalBodyRotation);
            return false;
        }
        AlignBody();
        player.StopForCarry();
        lastPosition = transform.position;
        carrySilhouettes = new TakedownSilhouettes();
        HideWeapons();
        BeginCamera();
        return true;
    }

    void BeginCamera()
    {
        if (enableCarryCamera)
        {
            carryCamera = GetComponent<TakedownCamera>();
            if (carryCamera == null) carryCamera = gameObject.AddComponent<TakedownCamera>();
            carryCamera.BeginCarry(actor, victim, carryCameraAngle);
        }
    }

    public void SetCameraPaused(bool paused)
    {
        if (BlocksMovement && carryCamera != null) carryCamera.SetPaused(paused);
    }

    public bool TryDrop()
    {
        if (!CanUse || Phase != CarryPhase.Carrying) return false;
        player.StopForCarry();
        Phase = CarryPhase.Dropping;
        HideWeapons();
        PlayPair("End", true);
        AlignBody();
        BeginCamera();
        return true;
    }

    public BodyHidingSpot FindNearbyHidingSpot()
    {
        BodyHidingSpot nearest = null;
        float best = float.PositiveInfinity;
        foreach (var spot in BodyHidingSpot.ActiveSpots)
        {
            if (spot == null || !spot.InRange(transform.position)) continue;
            float distance = (spot.InteractionPosition - transform.position).sqrMagnitude;
            if (distance >= best) continue;
            nearest = spot;
            best = distance;
        }
        return nearest;
    }

    public bool CanHideAt(BodyHidingSpot spot) => CanUse && Phase == CarryPhase.Carrying &&
        body != null && spot != null && spot.CanStore(this) && CanReachBodyAt(body, spot.InteractionPosition);

    public bool TryHide(BodyHidingSpot spot)
    {
        if (!CanHideAt(spot) || !spot.TryReserve(this)) return false;
        pendingHidingSpot = spot;
        if (TryDrop()) return true;
        spot.CancelReservation(this);
        pendingHidingSpot = null;
        return false;
    }

    public bool TryRemoveHiddenBody(BodyHidingSpot spot)
        => CanUse && !IsActive && spot != null && spot.RemoveBody(this);

    public void ExecuteHidingAction()
    {
        // Use the spot presented by the HUD; don't silently switch containers on the tap.
        var spot = uiHidingSpot != null ? uiHidingSpot : FindNearbyHidingSpot();
        if (IsActive) TryHide(spot);
        else TryRemoveHiddenBody(spot);
        nextHidingUiRefresh = 0f;
        UpdateButton(); // A changed/blocked target must immediately show its current availability.
    }

    void HideWeapons()
    {
        if (hiddenWeapons.Count > 0) return;
        var equipment = new HashSet<GameObject>();
        var selection = GetComponent<WeaponActivator>();
        if (selection != null && selection.weapons != null)
            foreach (var item in selection.weapons)
                if (item != null && item.weapon != null && item.weapon != gameObject &&
                    item.weapon.transform.IsChildOf(transform)) equipment.Add(item.weapon);
        // Legacy scenes also contain knives/kunai outside the weapon selector.
        foreach (Transform part in GetComponentsInChildren<Transform>(true))
            if (part != transform && (actor == null || !actor.transform.IsChildOf(part)) &&
                (part.name.IndexOf("knife", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 part.name.IndexOf("kunai", System.StringComparison.OrdinalIgnoreCase) >= 0)) equipment.Add(part.gameObject);
        // Capture before disabling parents so nested objects retain their own state.
        foreach (GameObject item in equipment) hiddenWeapons.Add(item, item.activeSelf);
        foreach (GameObject item in equipment) item.SetActive(false);
    }

    void RestoreWeapons()
    {
        foreach (var item in hiddenWeapons)
            if (item.Key != null) item.Key.SetActive(item.Value);
        hiddenWeapons.Clear();
    }

    void PlayPair(string phase, bool blend)
    {
        offsetFrom = pairedOffset;
        offsetTo = ScaledOffset(phase == "Start" ? pickupOffset : phase == "End" ? droppingOffset : Vector3.zero);
        offsetBlend = blend ? 0 : 1;
        if (!blend) pairedOffset = offsetTo;
        currentClip = phase;
        string name = "Paired_Stealth_CarryBody_" + phase;
        string attackerState = "Base Layer." + name + "_Att";
        string victimState = "Base Layer." + name + "_Vic";
        attackerStateHash = Animator.StringToHash(attackerState);
        victimStateHash = Animator.StringToHash(victimState);
        float a = ClipLength(playerController, name + "_Att");
        float v = ClipLength(enemyController, name + "_Vic");
        victimSpeedRatio = v / Mathf.Max(.001f, a);
        if (!blend || BlocksMovement) actor.speed = phase == "Start" ? pickupAnimationSpeed : 1f;
        victim.speed = actor.speed * victimSpeedRatio;
        if (blend)
        {
            actor.CrossFadeInFixedTime(attackerState, blendDuration, 0, 0);
            victim.CrossFadeInFixedTime(victimState, blendDuration, 0, 0);
        }
        else
        {
            actor.Play(attackerState, 0, 0);
            victim.Play(victimState, 0, 0);
        }
        actor.Update(0);
        victim.Update(0);
    }

    static float ClipLength(RuntimeAnimatorController controller, string name)
    {
        AnimationClip clip = controller.animationClips.FirstOrDefault(item => item.name == name);
        return clip != null ? clip.length : 1f;
    }

    Vector3 ScaledOffset(Vector3 authored) => authored * Mathf.Abs(transform.lossyScale.x) + bodyOffset;

    // Zero velocity and acceleration at both ends avoids a visible tug as the
    // shoulder attachment takes over from (or returns to) the grounded pose.
    static float Ease(float time)
    {
        float t = Mathf.Clamp01(time);
        return t * t * t * (t * (t * 6f - 15f) + 10f);
    }

    void UpdatePairOffset(float normalizedTime)
    {
        if (Phase == CarryPhase.PickingUp)
        {
            pairedOffset = Vector3.Lerp(ScaledOffset(pickupOffset), ScaledOffset(Vector3.zero),
                Ease(normalizedTime));
            supportWeight = Ease(Mathf.InverseLerp(.45f, .9f, normalizedTime));
        }
        else
        {
            offsetBlend = Mathf.MoveTowards(offsetBlend, 1, Time.deltaTime / Mathf.Max(.01f, blendDuration));
            pairedOffset = Vector3.Lerp(offsetFrom, offsetTo, Ease(offsetBlend));
            supportWeight = Phase == CarryPhase.Dropping
                ? 1f - Ease(Mathf.InverseLerp(.1f, .7f, normalizedTime)) : 1f;
        }
    }

    void UpdateCarryMovement(bool transitioning)
    {
        float speed = Mathf.Min(moveSpeed, Vector3.Distance(transform.position, lastPosition) / Mathf.Max(.0001f, Time.deltaTime));
        smoothedMoveSpeed = Mathf.SmoothDamp(smoothedMoveSpeed, speed, ref moveSpeedVelocity, .08f,
            Mathf.Infinity, Time.deltaTime);
        bool walking = currentClip == "WalkForward";
        bool wantsWalk = smoothedMoveSpeed > (walking ? .04f : .12f);
        movementChangeTime = wantsWalk == walking ? 0 : movementChangeTime + Time.deltaTime;
        // Ignore brief stick/obstacle noise and finish the current pair's blend
        // before requesting another one. Both actors always change together.
        if (!transitioning && movementChangeTime >= .08f)
        {
            PlayPair(wantsWalk ? "WalkForward" : "IdleLoop", true);
            movementChangeTime = 0;
        }
        float playbackSpeed = currentClip == "WalkForward"
            ? Mathf.Clamp(smoothedMoveSpeed / Mathf.Max(.1f, moveSpeed), .65f, 1f) : 1f;
        actor.speed = Mathf.MoveTowards(actor.speed, playbackSpeed, Time.deltaTime * 3f);
        victim.speed = actor.speed * victimSpeedRatio;
    }

    void AlignBody()
    {
        if (body == null) return;
        body.transform.SetPositionAndRotation(transform.position + transform.rotation * pairedOffset, transform.rotation);
        if (supportWeight <= 0 || leftShoulder == null || rightShoulder == null || bodySpine == null ||
            bodyLeftShoulder == null || bodyRightShoulder == null) return;
        // Rest the abdomen on the animated shoulder line, including the torso's
        // thickness. World-space bones account for nested visuals, humanoid
        // retargeting, avatar proportions and different player/enemy scales.
        float clearance = Vector3.Distance(bodyLeftShoulder.position, bodyRightShoulder.position) * .3f;
        Vector3 support = (leftShoulder.position + rightShoulder.position) * .5f + transform.up * clearance;
        body.transform.position += (support + transform.rotation * bodyOffset - bodySpine.position) * supportWeight;
    }

    void LateUpdate()
    {
        if (!IsActive) return;
        if (player == null || body == null || !body.gameObject.activeInHierarchy || actor == null || victim == null ||
            !actor.isActiveAndEnabled || !victim.isActiveAndEnabled ||
            (!player.isActiveAndEnabled && !player.IsCombatPaused)) { Cancel(); return; }
        if (player.IsCombatPaused || Time.timeScale <= 0f)
        {
            AlignBody();
            victim.speed = 0;
            lastPosition = transform.position;
            return;
        }
        if (!CanUse) { Cancel(); return; }
        victim.speed = actor.speed * victimSpeedRatio;
        var a = actor.GetCurrentAnimatorStateInfo(0);
        var v = victim.GetCurrentAnimatorStateInfo(0);
        float phaseTime = a.fullPathHash == attackerStateHash ? a.normalizedTime :
            actor.IsInTransition(0) ? actor.GetNextAnimatorStateInfo(0).normalizedTime : 0f;
        UpdatePairOffset(phaseTime);
        bool transitioning = actor.IsInTransition(0) || victim.IsInTransition(0);
        if (!transitioning)
        {
            if (a.fullPathHash != attackerStateHash || v.fullPathHash != victimStateHash) { Cancel(); return; }
            if (Mathf.Abs(a.normalizedTime - v.normalizedTime) > .005f)
            {
                victim.Play(victimStateHash, 0, a.normalizedTime);
                victim.Update(0);
            }
            if (BlocksMovement && a.normalizedTime >= .995f)
            {
                if (Phase == CarryPhase.Dropping) { Finish(true); return; }
                Phase = CarryPhase.Carrying;
                RestoreWeapons();
                actor.speed = 1f;
                PlayPair("IdleLoop", true);
                if (carryCamera != null) carryCamera.End();
            }
        }
        if (Phase == CarryPhase.Carrying) UpdateCarryMovement(transitioning);
        AlignBody();
        lastPosition = transform.position;
    }

    public void Cancel()
    {
        if (!IsActive) return;
        if (body != null && victim != null && victim.isActiveAndEnabled)
        {
            supportWeight = 0;
            pairedOffset = ScaledOffset(droppingOffset);
            AlignBody();
            victim.Play("Base Layer.Paired_Stealth_CarryBody_End_Vic", 0, 1f);
            victim.Update(0);
        }
        Finish();
    }

    void Finish(bool completedDrop = false)
    {
        RestoreWeapons();
        if (carryCamera != null) carryCamera.End();
        carrySilhouettes?.Dispose();
        carrySilhouettes = null;
        if (victim != null) victim.speed = 0; // Hold the fallen End pose; AI stays dead.
        NPCController releasedBody = body;
        if (body != null) body.ReleaseBody(this);
        // Concealment is committed only at the successful end of the existing drop.
        if (pendingHidingSpot != null)
        {
            if (completedDrop) pendingHidingSpot.CompleteHide(this, releasedBody);
            else pendingHidingSpot.CancelReservation(this);
        }
        pendingHidingSpot = null;
        body = null;
        victim = null;
        Phase = CarryPhase.None;
        if (actor != null)
        {
            actor.runtimeAnimatorController = savedController;
            actor.applyRootMotion = savedRootMotion;
            actor.cullingMode = savedCulling;
            actor.updateMode = savedUpdateMode;
            actor.speed = savedSpeed;
            if (actor.transform != transform) actor.transform.localPosition = savedVisualPosition;
            if (actor.isActiveAndEnabled && savedController != null)
            {
                bool dead = TryGetComponent(out PlayerHealth health) && health.isDead;
                actor.Play(dead ? "Death" : "Idle", 0, 0);
                actor.Update(0);
            }
        }
        if (navigation != null)
        {
            navigation.updateRotation = savedRotation;
            if (navigation.isActiveAndEnabled && navigation.isOnNavMesh)
            {
                navigation.ResetPath();
                navigation.isStopped = false;
            }
        }
    }

    void Update()
    {
        if (button == null && Time.unscaledTime >= nextUiSearch)
        {
            nextUiSearch = Time.unscaledTime + 1;
            BuildButton();
        }
        if (button == null) return;
        UpdateButton();
    }

    void UpdateButton()
    {
        if (button == null) return;
        bool available = CanUse && (Phase == CarryPhase.Carrying || (!IsActive && FindNearbyBody() != null));
        bool visible = CanUse && (IsActive || available) && zoomRect != null && zoomRect.gameObject.activeInHierarchy;
        button.gameObject.SetActive(visible);
        button.interactable = available;
        label.text = Phase == CarryPhase.PickingUp ? "LIFTING" : Phase == CarryPhase.Dropping ? "DROPPING" :
            Phase == CarryPhase.Carrying ? "DROP" : "CARRY";
        if (hidingButton == null) return;
        var spot = FindNearbyHidingSpot();
        bool occupied = spot != null && spot.StoredBody != null;
        if (spot != uiHidingSpot || Phase != uiHidingPhase || Time.unscaledTime >= nextHidingUiRefresh)
        {
            uiHidingSpot = spot;
            uiHidingPhase = Phase;
            nextHidingUiRefresh = Time.unscaledTime + .2f;
            hidingActionReachable = IsActive ? CanHideAt(spot) :
                occupied && CanReachBodyAt(spot.StoredBody, spot.RemovalPosition);
        }
        hidingButton.gameObject.SetActive(CanUse && spot != null && (IsActive || occupied) &&
            zoomRect != null && zoomRect.gameObject.activeInHierarchy);
        hidingButton.interactable = CanUse && hidingActionReachable &&
            (IsActive ? Phase == CarryPhase.Carrying && spot != null && spot.CanStore(this) : occupied);
        hidingLabel.text = pendingHidingSpot != null ? "HIDING" : occupied ? (IsActive ? "FULL" : "REMOVE") :
            spot != null && !spot.HasPlacement ? "UNAVAILABLE" :
            Phase == CarryPhase.PickingUp ? "LIFTING" : Phase == CarryPhase.Dropping ? "DROPPING" :
            !hidingActionReachable ? "BLOCKED" : "HIDE";
        hidingLabel.color = hidingButton.interactable ? label.color : new Color(.6f, .6f, .6f, .65f);
    }

    void BuildButton()
    {
        CameraZoom zoom = GetComponent<CameraZoom>();
        if (zoom == null) return;
        Button zoomButton = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(candidate => Enumerable.Range(0, candidate.onClick.GetPersistentEventCount()).Any(index =>
                candidate.onClick.GetPersistentTarget(index) == zoom && candidate.onClick.GetPersistentMethodName(index) == "ExecuteZoom"))
            .OrderByDescending(candidate => candidate.gameObject.activeInHierarchy).FirstOrDefault();
        if (zoomButton == null && zoom.zoomValue != null) zoomButton = zoom.zoomValue.GetComponentInParent<Button>(true);
        if (zoomButton == null) return;
        zoomRect = (RectTransform)zoomButton.transform;
        var go = new GameObject("Carry Body Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.SetActive(false);
        var rect = (RectTransform)go.transform;
        rect.SetParent(zoomRect.parent, false);
        rect.anchorMin = zoomRect.anchorMin;
        rect.anchorMax = zoomRect.anchorMax;
        rect.pivot = zoomRect.pivot;
        rect.localScale = zoomRect.localScale;
        float size = Mathf.Max(80, Mathf.Min(zoomRect.rect.width, zoomRect.rect.height));
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = zoomRect.anchoredPosition + Vector2.left * (zoomRect.rect.width + 14);
        var plate = go.GetComponent<Image>();
        var original = zoomButton.GetComponent<Image>();
        if (original != null) { plate.sprite = original.sprite; plate.type = original.type; }
        plate.color = new Color(.12f, .15f, .16f, .96f);
        button = go.GetComponent<Button>();
        button.targetGraphic = plate;
        ColorBlock colors = zoomButton.colors;
        colors.disabledColor = new Color(.55f, .55f, .55f, .45f);
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(ExecuteCarry);
        var text = new GameObject("Action Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        text.transform.SetParent(rect, false);
        label = text.GetComponent<TextMeshProUGUI>();
        TMP_Text zoomLabel = zoomButton.GetComponentInChildren<TMP_Text>(true);
        if (zoomLabel != null) label.font = zoomLabel.font;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 22;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = 22;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(.95f, .8f, .4f);
        label.raycastTarget = false;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.one * 5;
        label.rectTransform.offsetMax = Vector2.one * -5;
        // Reuse the established action styling, leaving DROP available beside HIDE.
        hidingButton = Instantiate(button, button.transform.parent);
        hidingButton.name = "Hide Body Button";
        ((RectTransform)hidingButton.transform).anchoredPosition = rect.anchoredPosition + Vector2.left * (size + 14);
        hidingButton.onClick = new Button.ButtonClickedEvent();
        hidingButton.onClick.AddListener(ExecuteHidingAction);
        hidingLabel = hidingButton.GetComponentInChildren<TMP_Text>(true);
        hidingButton.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (player == null || !player.IsCombatPaused) Cancel();
        if (button != null) button.gameObject.SetActive(false);
        if (hidingButton != null) hidingButton.gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        Cancel();
        if (button != null) Destroy(button.gameObject);
        if (hidingButton != null) Destroy(hidingButton.gameObject);
    }
}
