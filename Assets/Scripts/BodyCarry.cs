using System.Collections.Generic;
using System.Linq;
using SleepySailor.ColdStateUI;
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
    Vector3 pickupPositionOffset;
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
        // Use the fallen skeleton, which can be metres from the old navigation root.
        foreach (NPCController candidate in NPCController.DeadBodies)
        {
            if (candidate == null || !candidate.isDead || candidate.IsBodyHidden || candidate.Carrier != null || !candidate.gameObject.activeInHierarchy) continue;
            Vector3 delta = candidate.BodyPosition - transform.position;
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
        => Mathf.Abs(candidate.BodyPosition.y - transform.position.y) <= 1.5f &&
            CanReachBodyAt(candidate, candidate.BodyPosition, true);

    internal bool CanReachBodyAt(NPCController candidate, Vector3 position)
        => CanReachBodyAt(candidate, position, false);

    bool CanReachBodyAt(NPCController candidate, Vector3 position, bool bodyPosition)
    {
        if (candidate == null || navigation == null || !navigation.isActiveAndEnabled || !navigation.isOnNavMesh) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = navigation.agentTypeID, areaMask = navigation.areaMask };
        Vector3 floor = position;
        var otherNavigation = candidate.GetComponent<NavMeshAgent>();
        // The hips can still be above the floor while Death is falling. Sample
        // ground beneath the visible body without using its old navigation origin.
        if (bodyPosition) floor.y = Mathf.Min(floor.y, navigation.nextPosition.y);
        else if (otherNavigation != null) floor.y -= otherNavigation.baseOffset * Mathf.Abs(candidate.transform.lossyScale.y);
        if (!NavMesh.SamplePosition(floor, out NavMeshHit destination, .75f, filter) ||
            NavMesh.Raycast(navigation.nextPosition, destination.position, out _, filter)) return false;
        Vector3 from = transform.position + Vector3.up;
        Vector3 to = bodyPosition ? position : new Vector3(position.x, from.y, position.z);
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
            (target.BodyPosition - transform.position).sqrMagnitude > pickupRange * pickupRange || !CanReach(target)) return false;
        actor = player.CharacterAnimator;
        victim = target.GetComponent<Animator>();
        if (actor == null || victim == null || !actor.isActiveAndEnabled || !victim.isActiveAndEnabled ||
            !actor.isHuman || !victim.isHuman || !target.TryReserveBody(this)) return false;

        body = target;
        player.StopForCarry();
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

        // Lift from Ahmed's current position. Preserve the visible opening hip
        // position and blend the body into the shoulder attachment during Start.
        Vector3 direction = Vector3.ProjectOnPlane(corpseHip - transform.position, Vector3.up);
        if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
        pickupPositionOffset = Vector3.zero;
        PlayPair("Start", false);
        AlignBody();
        pickupPositionOffset = corpseHip - victim.GetBoneTransform(HumanBodyBones.Hips).position;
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
        if (Phase == CarryPhase.PickingUp)
        {
            float time = actor.GetCurrentAnimatorStateInfo(0).normalizedTime;
            body.transform.position += pickupPositionOffset * (1f - Ease(time));
        }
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
        // Beside a body the hand is enough; while carrying it needs a word.
        label.text = Phase == CarryPhase.Carrying ? "Drop" : "";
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
        hidingLabel.text = pendingHidingSpot != null ? "Hiding" : occupied ? (IsActive ? "Full" : "Take out") :
            spot != null && !spot.HasPlacement ? "No room" :
            Phase == CarryPhase.PickingUp ? "Lifting" : Phase == CarryPhase.Dropping ? "Dropping" :
            !hidingActionReachable ? "Blocked" : "Hide";
        hidingLabel.color = hidingButton.interactable ? ColdTheme.Text : ColdTheme.Muted;
    }

    void BuildButton()
    {
        CameraZoom zoom = GetComponent<CameraZoom>();
        if (zoom == null) return;
        ColdHud.For(gameObject.scene);
        Button zoomButton = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(candidate => Enumerable.Range(0, candidate.onClick.GetPersistentEventCount()).Any(index =>
                candidate.onClick.GetPersistentTarget(index) == zoom && candidate.onClick.GetPersistentMethodName(index) == "ExecuteZoom"))
            .OrderByDescending(candidate => candidate.gameObject.activeInHierarchy).FirstOrDefault();
        if (zoomButton == null && zoom.zoomValue != null) zoomButton = zoom.zoomValue.GetComponentInParent<Button>(true);
        if (zoomButton == null) return;
        zoomRect = (RectTransform)zoomButton.transform;
        var go = new GameObject("Carry Body Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.SetActive(false);
        var page = zoomRect.GetComponentInParent<ColdFrame>(true); var rect = (RectTransform)go.transform; rect.SetParent(zoomRect.parent, false);
        void Set(RectTransform item, float x, float y) { if (page != null) ColdHud.Put(item, (RectTransform)page.transform, x, y, 116, 116); else item.sizeDelta = Vector2.one * 116; }
        Set(rect, 1340, 470); button = go.GetComponent<Button>(); ColdHud.Plate(rect, ColdShape.Kind.Circle, 0, new Color(ColdTheme.Ink.r, ColdTheme.Ink.g, ColdTheme.Ink.b, .72f));
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(ExecuteCarry);
        ColdHud.Centre(rect, "Hand", ColdUI.Kit?.hand, 58, 58);
        label = ColdUI.Text(rect, "Action Label", "", -20, 84, 156, 32, 26, 700, ColdTheme.Text, false, TextAlignmentOptions.Midline);
        // DROP stays available beside HIDE.
        var other = new GameObject("Hide Body Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button)); other.SetActive(false);
        other.transform.SetParent(rect.parent, false); Set((RectTransform)other.transform, 1210, 470); hidingButton = other.GetComponent<Button>(); ColdHud.Plate((RectTransform)other.transform, ColdShape.Kind.Circle, 0, new Color(ColdTheme.Ink.r, ColdTheme.Ink.g, ColdTheme.Ink.b, .72f));
        hidingButton.navigation = new Navigation { mode = Navigation.Mode.None };
        hidingButton.onClick.AddListener(ExecuteHidingAction);
        hidingLabel = ColdUI.Text(other.transform, "Action Label", "", 8, 38, 100, 40, 32, 700, ColdTheme.Text, false, TextAlignmentOptions.Midline);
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
