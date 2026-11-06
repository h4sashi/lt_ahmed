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
    [Tooltip("Downward viewing angle for takedowns that use the elevated camera, such as Head Stomp.")]
    [SerializeField, Range(20f, 65f)] float elevatedViewAngle = 38f;
    [SerializeField, Min(0f)] float framingMargin = 0.25f;
    [SerializeField] LayerMask obstructionLayers = ~0;

    static readonly HumanBodyBones[] framingBones = {
        HumanBodyBones.Head, HumanBodyBones.Hips,
        HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
        HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot
    };

    Animator attacker, victim;
    Transform[] bones;
    Camera outputCamera;
    CinemachineBrain brain;
    CinemachineBlenderSettings originalBlends, shotBlends;
    Quaternion facing;
    Vector3 focus;
    float distance, side;
    bool shooting, paused, ownsCamera, elevatedShot;

    public bool IsActive => shooting && !paused && virtualCamera != null && virtualCamera.isActiveAndEnabled;
    public CinemachineVirtualCamera VirtualCamera => virtualCamera;

    public void Begin(Animator attackerAnimator, Animator victimAnimator, bool elevatedAngle = false)
    {
        End();
        if (!isActiveAndEnabled || attackerAnimator == null || victimAnimator == null)
            return;
        outputCamera = Camera.main;
        if (outputCamera == null || !outputCamera.TryGetComponent(out CinemachineBrain activeBrain) || !activeBrain.isActiveAndEnabled)
            return;

        if (virtualCamera == null)
        {
            var cameraObject = new GameObject("Player Takedown Camera (" + GetInstanceID() + ")");
            cameraObject.SetActive(false);
            cameraObject.transform.SetParent(transform, false);
            virtualCamera = cameraObject.AddComponent<CinemachineVirtualCamera>();
            ownsCamera = true;
        }
        ConfigureBlends(activeBrain);
        attacker = attackerAnimator;
        victim = victimAnimator;
        elevatedShot = elevatedAngle;
        bones = GetFramingBones(attacker, victim);
        facing = Quaternion.Euler(0f, victim.transform.eulerAngles.y, 0f);
        virtualCamera.m_Lens.FieldOfView = fieldOfView;
        virtualCamera.m_Lens.ModeOverride = LensSettings.OverrideModes.Perspective;
        virtualCamera.m_Lens.NearClipPlane = 0.05f;
        virtualCamera.m_Lens.FarClipPlane = outputCamera.farClipPlane;
        virtualCamera.Follow = virtualCamera.LookAt = null;
        // Leave gameplay cameras enabled so Cinemachine can blend back to their current view.
        int highestPriority = CinemachineCore.Instance.VirtualCameraCount > 0
            ? CinemachineCore.Instance.GetVirtualCamera(0).Priority : 10;
        virtualCamera.Priority = highestPriority < int.MaxValue ? Mathf.Max(100, highestPriority + 1) : int.MaxValue;

        Bounds bounds = ActorBounds();
        focus = bounds.center;
        float rightDistance = FramingDistance(bounds, ViewDirection(1f, 0f));
        float leftDistance = FramingDistance(bounds, ViewDirection(-1f, 0f));
        side = ClearDistance(focus, ViewDirection(1f, 0f), rightDistance) / rightDistance >=
            ClearDistance(focus, ViewDirection(-1f, 0f), leftDistance) / leftDistance ? 1f : -1f;
        distance = FramingDistance(bounds, ViewDirection(side, 0f));
        shooting = true;
        paused = false;
        UpdateShot(true);
        virtualCamera.gameObject.SetActive(true);
        virtualCamera.PreviousStateIsValid = false;
    }

    public void End()
    {
        shooting = paused = false;
        if (virtualCamera != null)
            virtualCamera.gameObject.SetActive(false);
        attacker = victim = null;
        bones = null;
    }

    public void SetPaused(bool value)
    {
        paused = value;
        if (!shooting || virtualCamera == null)
            return;
        if (!paused)
        {
            if (attacker == null || victim == null)
            {
                End();
                return;
            }
            UpdateShot(true);
        }
        // A suspended shot must not outrank the menu's pause camera.
        virtualCamera.gameObject.SetActive(!paused);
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
        Bounds bounds = ActorBounds();
        float progress = Mathf.Clamp01(attacker.GetCurrentAnimatorStateInfo(0).normalizedTime);
        Vector3 direction = ViewDirection(side, progress);
        float damping = immediate ? 1f : 1f - Mathf.Exp(-8f * Time.deltaTime);
        focus = Vector3.Lerp(focus, bounds.center, damping);
        distance = Mathf.Lerp(distance, FramingDistance(bounds, direction), damping);
        float clearDistance = ClearDistance(focus, direction, distance);
        virtualCamera.transform.SetPositionAndRotation(focus + direction * clearDistance,
            Quaternion.LookRotation(-direction, Vector3.up));
    }

    Vector3 ViewDirection(float shotSide, float progress)
    {
        Vector3 localDirection = new Vector3(shotSide, 0.25f, -0.35f);
        if (elevatedShot)
            localDirection.y = Mathf.Tan(elevatedViewAngle * Mathf.Deg2Rad) *
                new Vector2(localDirection.x, localDirection.z).magnitude;
        return facing * Quaternion.Euler(0f, orbitDegrees * progress * shotSide, 0f) *
            localDirection.normalized;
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
        Quaternion rotation = Quaternion.LookRotation(-direction, Vector3.up);
        Vector3 extents = bounds.extents;
        float halfHeight = ProjectedExtent(extents, rotation * Vector3.up);
        float halfWidth = ProjectedExtent(extents, rotation * Vector3.right);
        float depth = ProjectedExtent(extents, direction);
        float tangent = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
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
            if (obstacle.IsChildOf(attacker.transform) || obstacle.IsChildOf(victim.transform))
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
        shotBlends.m_CustomBlends = new CinemachineBlenderSettings.CustomBlend[count + 2];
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
        brain.m_CustomBlends = shotBlends;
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
        if (ownsCamera && virtualCamera != null)
            Destroy(virtualCamera.gameObject);
    }
}
