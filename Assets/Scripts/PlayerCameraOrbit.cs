using System.Collections.Generic;
using UnityEngine;

// Owns the real Camera transform. Optional competing drivers are suspended, never steered.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class PlayerCameraOrbit : MonoBehaviour
{
    [SerializeField] PlayerScript player;
    [Tooltip("Other components that write to this Camera. Disabled only while direct orbit owns the view.")]
    [SerializeField] Behaviour[] cameraDriversToSuspend = System.Array.Empty<Behaviour>();
    [SerializeField, Min(1f)] float distance = 15f;
    [Tooltip("Starting gameplay FOV and 1x zoom. Set to 0 to capture the Camera's FOV at startup. This setting is independent of Cinemachine intro/takedown lenses.")]
    [SerializeField, Range(0f, 179f)] float initialFieldOfView = 74.18f;
    [SerializeField] float initialPitch = 50f;
    [SerializeField, Range(0f, 1f)] float lookAreaStart = 0.5f;
    [SerializeField] Vector2 sensitivity = new Vector2(240f, 120f);
    [Tooltip("Maximum look angle from the movement control heading. The heading stays fixed during idle panning; character turns do not rotate the camera.")]
    [SerializeField, Range(0f, 80f)] float yawLimit = 45f;
    [SerializeField] Vector2 pitchLimits = new Vector2(20f, 70f);
    [SerializeField, Min(1f)] float smoothing = 14f;
    [SerializeField] float focusHeight = 1.5f;
    [SerializeField, Min(0f)] float returnDuration = 0.4f;

    readonly Dictionary<Behaviour, bool> suspendedDrivers = new Dictionary<Behaviour, bool>();
    Camera output;
    Object cinematicOwner;
    int? pointer;
    Vector2 lastPosition;
    float yaw, pitch, targetYaw, targetPitch, gameplayFieldOfView;
    float cameraInitialFieldOfView, appliedInitialFieldOfView;
    float yawVelocity, pitchVelocity;
    bool initialized, ownsCamera;
    Vector3 blendPosition;
    Quaternion blendRotation;
    float blendFieldOfView, blendElapsed, blendDuration;
    bool blendAround;

    public bool UsesDirectControl => isActiveAndEnabled && player != null && !player.enableClickToMove;
    public bool IsControlling => ownsCamera;
    public Vector3 GameplayPosition => player == null ? transform.position :
        player.transform.position + Vector3.up * focusHeight +
        Quaternion.Euler(pitch, ClampYaw(yaw), 0f) * Vector3.back * distance;
    float YawLimit => Mathf.Clamp(yawLimit, 0f, 80f);
    float ClampYaw(float angle) => player.CameraReferenceYaw +
        Mathf.Clamp(Mathf.DeltaAngle(player.CameraReferenceYaw, angle), -YawLimit, YawLimit);
    public float InitialFieldOfView
    {
        get
        {
            EnsureCamera();
            return initialFieldOfView > 0f ? Mathf.Clamp(initialFieldOfView, 1f, 179f) : cameraInitialFieldOfView;
        }
    }
    public float FieldOfView
    {
        get { EnsureCamera(); return gameplayFieldOfView; }
        set
        {
            EnsureCamera();
            gameplayFieldOfView = Mathf.Clamp(value, 1f, 179f);
            if (ownsCamera) output.fieldOfView = gameplayFieldOfView;
        }
    }
    bool ShouldControl => UsesDirectControl && player.isActiveAndEnabled && cinematicOwner == null;

    void Awake() => EnsureCamera();
    void EnsureCamera()
    {
        if (output != null) return;
        output = GetComponent<Camera>();
        cameraInitialFieldOfView = output.fieldOfView;
        gameplayFieldOfView = appliedInitialFieldOfView = InitialFieldOfView;
    }

    void RefreshInitialFieldOfView()
    {
        float value = InitialFieldOfView;
        if (Mathf.Approximately(value, appliedInitialFieldOfView)) return;
        // Live tuning of the starting lens must not replace a selected 2x lens
        // or capture the temporary lens used by a cinematic.
        if (Mathf.Approximately(gameplayFieldOfView, appliedInitialFieldOfView))
            gameplayFieldOfView = value;
        appliedInitialFieldOfView = value;
    }

    void Claim(float duration)
    {
        EnsureCamera();
        if (!initialized)
        {
            yaw = player.CameraReferenceYaw;
            targetYaw = yaw;
            pitch = targetPitch = Mathf.Clamp(initialPitch, pitchLimits.x, pitchLimits.y);
            initialized = true;
        }
        yaw = ClampYaw(yaw);
        targetYaw = yaw;
        yawVelocity = pitchVelocity = 0f;
        blendPosition = transform.position;
        blendRotation = transform.rotation;
        blendFieldOfView = output.fieldOfView;
        blendElapsed = 0f;
        blendDuration = duration;
        blendAround = false;
        foreach (Behaviour driver in cameraDriversToSuspend)
        {
            if (driver == null || driver == this || driver == output || suspendedDrivers.ContainsKey(driver)) continue;
            suspendedDrivers.Add(driver, driver.enabled);
            driver.enabled = false;
        }
        ownsCamera = true;
    }

    void Release()
    {
        CancelLook();
        ownsCamera = false;
        foreach (var entry in suspendedDrivers)
            if (entry.Key != null) entry.Key.enabled = entry.Value;
        suspendedDrivers.Clear();
    }

    // Explicit ownership prevents a cinematic and gameplay from writing the same transform.
    public bool SuspendForCinematic(Object owner)
    {
        if (!UsesDirectControl || owner == null || (cinematicOwner != null && cinematicOwner != owner)) return false;
        cinematicOwner = owner;
        Release();
        return true;
    }

    public void ResumeFromCinematic(Object owner, float duration, bool aroundPlayer = false)
    {
        if (cinematicOwner != owner) return;
        cinematicOwner = null;
        if (ShouldControl) 
        {
            // A skipped opening can end far away: then cut to the player instead of flying across the map.
            bool far = aroundPlayer && Vector3.Distance(transform.position, player.transform.position) > 30f;
            Claim(far ? 0f : Mathf.Max(0f, duration)); blendAround = aroundPlayer && !far;
        }
    }

    bool CanLook() => ownsCamera && ShouldControl && player.CanAcceptGameplayInput;

    bool BeginLook(int id, Vector2 position)
    {
        if (pointer.HasValue || !CanLook() || position.x < Screen.width * lookAreaStart ||
            !player.CanStartCameraLook(position)) return false;
        pointer = id;
        lastPosition = position;
        return true;
    }

    void DragLook(int id, Vector2 position)
    {
        if (pointer != id) return;
        Vector2 delta = position - lastPosition;
        lastPosition = position;
        if (Mathf.Abs(delta.x) > .0001f)
        {
            // Store a world heading. Character turning must never add to a held look
            // offset; only pointer motion changes the requested camera direction.
            targetYaw = player.CameraReferenceYaw + Mathf.Clamp(
                Mathf.DeltaAngle(player.CameraReferenceYaw, targetYaw) +
                delta.x / Mathf.Max(1, Screen.width) * sensitivity.x, -YawLimit, YawLimit);
        }
        targetPitch = Mathf.Clamp(targetPitch - delta.y / Mathf.Max(1, Screen.height) * sensitivity.y,
            pitchLimits.x, pitchLimits.y);
    }

    /// <summary>Turns the view gently towards a heading, within the look limit. The player's own finger always wins.</summary>
    public bool Guide(float heading, float step)
    {
        if (pointer.HasValue || !CanLook()) return false;
        float reference = player.CameraReferenceYaw, wanted = Mathf.Clamp(Mathf.DeltaAngle(reference, heading), -YawLimit, YawLimit);
        targetYaw = reference + Mathf.MoveTowards(Mathf.DeltaAngle(reference, targetYaw), wanted, step);
        return true;
    }

    void EndLook(int id)
    {
        if (pointer != id) return;
        pointer = null;
    }

    void Update()
    {
        UpdateOwnership();
        if (!CanLook()) { CancelLook(); return; }
        if (Input.touchCount > 0)
        {
            if (pointer == -1) EndLook(-1);
            bool ownedTouchAlive = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began) BeginLook(touch.fingerId, touch.position);
                if (pointer != touch.fingerId) continue;
                ownedTouchAlive = true;
                if (touch.phase != TouchPhase.Canceled) DragLook(touch.fingerId, touch.position);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) EndLook(touch.fingerId);
            }
            if (!ownedTouchAlive && pointer.HasValue) EndLook(pointer.Value);
        }
        else
        {
            if (pointer.HasValue && pointer != -1) EndLook(pointer.Value);
            if (Input.GetMouseButtonDown(0)) BeginLook(-1, Input.mousePosition);
            if (Input.GetMouseButton(0)) DragLook(-1, Input.mousePosition);
            else EndLook(-1);
        }
    }

    void UpdateOwnership()
    {
        RefreshInitialFieldOfView();
        if (!ShouldControl)
        {
            if (ownsCamera) Release();
            return;
        }
        if (!ownsCamera) Claim(returnDuration);
    }

    void LateUpdate()
    {
        if (player != null && player.IsCombatPaused) { CancelLook(); return; }
        // Follow after player movement, and disable other drivers before their camera updates.
        UpdateOwnership();
        if (!ownsCamera) return;
        foreach (var entry in suspendedDrivers)
            if (entry.Key != null) entry.Key.enabled = false;
        if (!player.CanAcceptGameplayInput) CancelLook();
        UpdateView(TakedownClock.DeltaTime);
    }

    void UpdateView(float deltaTime)
    {
        float smoothTime = 2f / Mathf.Max(1f, smoothing);
        targetYaw = ClampYaw(targetYaw);
        yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, smoothTime, Mathf.Infinity, deltaTime);
        float constrainedYaw = ClampYaw(yaw);
        // Limit look lag relative to the control heading, never the character's reverse turn.
        if (Mathf.Abs(Mathf.DeltaAngle(yaw, constrainedYaw)) > .001f) yawVelocity = 0f;
        yaw = constrainedYaw;
        pitch = Mathf.Clamp(Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, smoothTime,
            Mathf.Infinity, deltaTime), pitchLimits.x, pitchLimits.y);
        Vector3 focus = player.transform.position + Vector3.up * focusHeight;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        // Translate with the player without changing the viewing axes. A lagged
        // position aimed at the live player would steer the view during strafing.
        Vector3 position = focus + rotation * Vector3.back * distance;
        blendElapsed += deltaTime;
        float t = blendDuration <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendElapsed / blendDuration));
        if (blendAround && t < 1f)
        {
            // Swing around the player instead of cutting through them, so they stay in the frame.
            Vector3 from = blendPosition - focus, to = position - focus;
            Vector3 flatFrom = new Vector3(from.x, 0f, from.z), flatTo = new Vector3(to.x, 0f, to.z);
            float a = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, b = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            Vector3 offset = Quaternion.Euler(0f, a + Mathf.DeltaAngle(a, b) * t, 0f) * Vector3.forward *
                Mathf.Lerp(flatFrom.magnitude, flatTo.magnitude, t) + Vector3.up * Mathf.Lerp(from.y, to.y, t);
            Quaternion lens = Quaternion.Slerp(Quaternion.Inverse(Quaternion.LookRotation(-from)) * blendRotation,
                Quaternion.Inverse(Quaternion.LookRotation(-to)) * rotation, t);
            transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset) * lens);
            output.fieldOfView = Mathf.Lerp(blendFieldOfView, gameplayFieldOfView, t);
            return;
        }
        // The gameplay destination obeys the look limits. A cinematic can start
        // outside them: blend from its actual pose instead of snapping it onto
        // the gameplay yaw/pitch limits on the first return frame.
        transform.SetPositionAndRotation(Vector3.Lerp(blendPosition, position, t),
            Quaternion.Slerp(blendRotation, rotation, t));
        output.fieldOfView = Mathf.Lerp(blendFieldOfView, gameplayFieldOfView, t);
    }

    void CancelLook()
    {
        if (pointer.HasValue) EndLook(pointer.Value);
        if (player != null)
            targetYaw = ClampYaw(yaw);
        targetPitch = pitch;
        yawVelocity = pitchVelocity = 0f;
    }
    void OnDisable() { Release(); cinematicOwner = null; }
    void OnApplicationFocus(bool focused) { if (!focused) CancelLook(); }
    void OnApplicationPause(bool paused) { if (paused) CancelLook(); }
}
