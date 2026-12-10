using System.Collections.Generic;
using UnityEngine;

// Animation moves humanoid bones even with root motion disabled. Sweep the
// visible pose, rather than the navigation root, so a fall cannot cross a wall.
[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public sealed class BodyCollision : MonoBehaviour
{
    const float Skin = .005f;
    sealed class Sample
    {
        public Transform bone;
        public SphereCollider collider;
        public float radius;
        public Vector3 previous;
    }

    readonly List<Sample> samples = new List<Sample>();
    readonly Collider[] overlaps = new Collider[64];
    NPCController owner;
    Animator animator;
    GameObject collisionRoot;
    bool tracking;
    float nextRestingCheck;
    Vector3 lastRootPosition;

    public static void Track(NPCController body)
    {
        var collision = body.GetComponent<BodyCollision>();
        if (collision == null) collision = body.gameObject.AddComponent<BodyCollision>();
        collision.Initialize(body);
        if (!collision.tracking) collision.Seed();
    }

    void Initialize(NPCController body)
    {
        if (owner != null) return;
        owner = body;
        animator = body.GetComponent<Animator>();
        if (animator == null || !animator.isHuman) return;
        collisionRoot = new GameObject("Body collision");
        collisionRoot.layer = gameObject.layer;
        collisionRoot.transform.SetParent(transform, false);
        var rigidbody = collisionRoot.AddComponent<Rigidbody>();
        rigidbody.isKinematic = true;
        rigidbody.useGravity = false;

        float width = Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position,
            animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position);
        float scale = Mathf.Max(.1f, width / .45f);
        Add(HumanBodyBones.Hips, .16f * scale);
        Add(HumanBodyBones.Spine, .15f * scale);
        Add(HumanBodyBones.Chest, .16f * scale);
        Add(HumanBodyBones.Head, .12f * scale);
        foreach (var bone in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg }) Add(bone, .08f * scale);
        foreach (var bone in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }) Add(bone, .055f * scale);
    }

    void Add(HumanBodyBones bone, float radius)
    {
        Transform joint = animator.GetBoneTransform(bone);
        if (joint == null) return;
        var go = new GameObject(bone.ToString());
        go.layer = gameObject.layer;
        go.transform.SetParent(collisionRoot.transform, false);
        var sphere = go.AddComponent<SphereCollider>();
        Vector3 scale = go.transform.lossyScale;
        sphere.radius = radius / Mathf.Max(.001f, Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        sphere.enabled = false;
        samples.Add(new Sample { bone = joint, collider = sphere, radius = radius });
    }

    void Seed()
    {
        foreach (var sample in samples) sample.previous = sample.bone.position;
        tracking = true;
        nextRestingCheck = 0;
    }

    bool IsObstacle(Collider obstacle)
    {
        if (obstacle == null || obstacle.transform.IsChildOf(transform) ||
            obstacle.GetComponentInParent<PlayerScript>() != null ||
            obstacle.GetComponentInParent<TriggerEvent>() != null) return false;
        var npc = obstacle.GetComponentInParent<NPCController>();
        return npc == null || (npc.isDead && npc.Carrier == null && !npc.IsBodyHidden);
    }

    void SetColliders(bool active)
    {
        foreach (var sample in samples)
            if (sample.collider != null) sample.collider.enabled = active;
    }

    void KeepOnSide(Sample sample, Vector3 safe, Vector3 normal)
    {
        float penetration = Vector3.Dot(safe - sample.bone.position, normal);
        if (penetration > 0) transform.position += normal * penetration;
    }

    void LateUpdate()
    {
        if (owner == null || samples.Count == 0) return;
        if ((!owner.isDead && !owner.IsBeingExecuted) || owner.Carrier != null || owner.IsBodyHidden)
        {
            SetColliders(false);
            tracking = false;
            return;
        }
        if (!tracking) Seed();
        if (Time.timeScale <= 0f) return;
        SetColliders(owner.isDead);
        // A frozen corpse stays fixed; still check moving scenery at a bounded rate.
        bool poseChanged = false;
        foreach (var sample in samples)
            if ((sample.bone.position - sample.previous).sqrMagnitude > .000001f) { poseChanged = true; break; }
        if (owner.isDead && transform.position == lastRootPosition &&
            !poseChanged && Time.unscaledTime < nextRestingCheck) return;

        foreach (var sample in samples)
        {
            Vector3 delta = sample.bone.position - sample.previous;
            float distance = delta.magnitude;
            if (distance < .0001f) continue;
            RaycastHit[] hits = Physics.SphereCastAll(sample.previous, sample.radius, delta / distance,
                distance, ~0, QueryTriggerInteraction.Ignore);
            float first = float.PositiveInfinity;
            RaycastHit contact = default;
            foreach (var hit in hits)
            {
                if (!IsObstacle(hit.collider)) continue;
                if (hit.distance > .00001f)
                {
                    if (hit.distance < first) { first = hit.distance; contact = hit; }
                    continue;
                }
                // A cast starting in contact can report distance zero and a
                // synthetic normal opposite the cast. Recover the actual side
                // from its opening overlap, or from the collider's surface.
                if (Physics.ComputePenetration(sample.collider, sample.previous, sample.collider.transform.rotation,
                    hit.collider, hit.collider.transform.position, hit.collider.transform.rotation,
                    out Vector3 normal, out float depth))
                    KeepOnSide(sample, sample.previous + normal * (depth + Skin), normal);
                else if (hit.collider.Raycast(new Ray(sample.previous, delta / distance), out var edge, distance))
                    KeepOnSide(sample, edge.point + edge.normal * (sample.radius + Skin), edge.normal);
            }
            if (float.IsPositiveInfinity(first)) continue;
            Vector3 safe = sample.previous + delta / distance * Mathf.Max(0, first - Skin);
            KeepOnSide(sample, safe, contact.normal);
        }
        // Sweeps prevent tunnelling; penetration correction handles an opening
        // pose already touching scenery, floors, and moving colliders.
        for (int pass = 0; pass < 3; pass++)
        {
            bool moved = false;
            foreach (var sample in samples)
            {
                int count = Physics.OverlapSphereNonAlloc(sample.bone.position, sample.radius, overlaps,
                    ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Collider obstacle = overlaps[i];
                    if (!IsObstacle(obstacle) || !Physics.ComputePenetration(sample.collider,
                        sample.bone.position, sample.collider.transform.rotation, obstacle,
                        obstacle.transform.position, obstacle.transform.rotation, out Vector3 direction,
                        out float depth)) continue;
                    transform.position += direction * (depth + Skin);
                    moved = true;
                }
            }
            if (!moved) break;
        }
        foreach (var sample in samples)
        {
            sample.previous = sample.bone.position;
            sample.collider.transform.position = sample.previous;
        }
        SetColliders(owner.isDead);
        lastRootPosition = transform.position;
        nextRestingCheck = Time.unscaledTime + .1f;
    }

    void OnDisable()
    {
        SetColliders(false);
        tracking = false;
    }
}
