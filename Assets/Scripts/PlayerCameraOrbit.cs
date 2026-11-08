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
    [SerializeField, Min(1f)] float distance = 25.2f;
    [SerializeField] float initialPitch = 50f;
    [SerializeField, Range(0f, 1f)] float lookAreaStart = 0.5f;
    [SerializeField] Vector2 sensitivity = new Vector2(240f, 120f);
    [SerializeField] Vector2 pitchLimits = new Vector2(20f, 70f);
    [SerializeField, Min(1f)] float smoothing = 14f;
    [SerializeField] float focusHeight = 2.2f;
    [SerializeField, Min(0f)] float returnDuration = 0.4f;

    readonly Dictionary<Behaviour, bool> suspendedDrivers = new Dictionary<Behaviour, bool>();
    Camera output;
    Object cinematicOwner;
    int? pointer;
    Vector2 lastPosition;
    float yaw, pitch, targetYaw, targetPitch, gameplayFieldOfView;
    bool initialized, ownsCamera;
    Vector3 blendPosition;
    Quaternion blendRotation;
    float blendFieldOfView, blendElapsed, blendDuration;

    public bool UsesDirectControl => isActiveAndEnabled && player != null && !player.enableClickToMove;
    public bool IsControlling => ownsCamera;
    public Vector3 GameplayPosition => player == null ? transform.position :
        player.transform.position + Vector3.up * focusHeight +
        Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * distance;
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
        gameplayFieldOfView = output.fieldOfView;
    }

    void Claim(float duration)
    {
        EnsureCamera();
        if (!initialized)
        {
            yaw = targetYaw = transform.eulerAngles.y;
            pitch = targetPitch = Mathf.Clamp(initialPitch, pitchLimits.x, pitchLimits.y);
            initialized = true;
        }
        blendPosition = transform.position;
        blendRotation = transform.rotation;
        blendFieldOfView = output.fieldOfView;
        blendElapsed = 0f;
        blendDuration = duration;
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

    public void ResumeFromCinematic(Object owner, float duration)
    {
        if (cinematicOwner != owner) return;
        cinematicOwner = null;
        if (ShouldControl) Claim(Mathf.Max(0f, duration));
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
        targetYaw += delta.x / Mathf.Max(1, Screen.width) * sensitivity.x;
        targetPitch = Mathf.Clamp(targetPitch - delta.y / Mathf.Max(1, Screen.height) * sensitivity.y,
            pitchLimits.x, pitchLimits.y);
    }

    void EndLook(int id) { if (pointer == id) pointer = null; }

    void Update()
    {
        UpdateOwnership();
        if (!CanLook()) { CancelLook(); return; }
        if (Input.touchCount > 0)
        {
            if (pointer == -1) pointer = null;
            bool ownedTouchAlive = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began) BeginLook(touch.fingerId, touch.position);
                if (pointer != touch.fingerId) continue;
                ownedTouchAlive = true;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) EndLook(touch.fingerId);
                else DragLook(touch.fingerId, touch.position);
            }
            if (!ownedTouchAlive) pointer = null;
        }
        else
        {
            if (pointer.HasValue && pointer != -1) pointer = null;
            if (Input.GetMouseButtonDown(0)) BeginLook(-1, Input.mousePosition);
            if (Input.GetMouseButton(0)) DragLook(-1, Input.mousePosition);
            else EndLook(-1);
        }
    }

    void UpdateOwnership()
    {
        if (!ShouldControl)
        {
            if (ownsCamera) Release();
            return;
        }
        if (!ownsCamera) Claim(returnDuration);
    }

    void LateUpdate()
    {
        // Follow after player movement, and disable other drivers before their camera updates.
        UpdateOwnership();
        if (!ownsCamera) return;
        foreach (var entry in suspendedDrivers)
            if (entry.Key != null) entry.Key.enabled = false;
        if (!player.CanAcceptGameplayInput) CancelLook();
        float blend = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        yaw = Mathf.Lerp(yaw, targetYaw, blend);
        pitch = Mathf.Lerp(pitch, targetPitch, blend);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 position = GameplayPosition;
        blendElapsed += Time.unscaledDeltaTime;
        float t = blendDuration <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendElapsed / blendDuration));
        transform.SetPositionAndRotation(Vector3.Lerp(blendPosition, position, t), Quaternion.Slerp(blendRotation, rotation, t));
        output.fieldOfView = Mathf.Lerp(blendFieldOfView, gameplayFieldOfView, t);
    }

    void CancelLook()
    {
        pointer = null;
        targetYaw = yaw;
        targetPitch = pitch;
    }
    void OnDisable() { Release(); cinematicOwner = null; }
    void OnApplicationFocus(bool focused) { if (!focused) CancelLook(); }
    void OnApplicationPause(bool paused) { if (paused) CancelLook(); }
}
