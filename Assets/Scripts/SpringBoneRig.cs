using System;
using System.Collections.Generic;
using UnityEngine;

namespace LtAhmed.SecondaryMotion
{
    /// <summary>
    /// Local visual simulation for extra weighted bones. Owns only the listed secondary
    /// transforms; never writes humanoid bones, the Animator, the mesh, or gameplay state.
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(10000)]
    [AddComponentMenu("Lt Ahmed/Secondary Motion/Spring Bone Rig")]
    public sealed class SpringBoneRig : MonoBehaviour
    {
        [Serializable]
        public sealed class Chain
        {
            public string name = "Hair";
            public SpringBoneProfile profile;
            [Tooltip("Ordered root-to-tip bones, each a direct child of the previous. No shared bones.")]
            public Transform[] bones = Array.Empty<Transform>();
            [Tooltip("Tip offset in the LAST bone's local space. Used if it has no single child. Include an exported end bone for the most accurate tip.")]
            public Vector3 tipOffset = new Vector3(0, .03f, 0);
        }

        [Serializable]
        public sealed class CollisionVolume
        {
            public string name = "Head";
            public bool enabled = true;
            public Transform anchor;
            [Tooltip("Local endpoints on the anchor. Equal endpoints form a sphere; otherwise a capsule.")]
            public Vector3 start;
            public Vector3 end;
            [Min(0)] public float radius = .1f;
        }

        [Header("Rig")]
        public Animator animator;
        [Tooltip("Character root used for teleport detection and thickness scaling. Defaults to this transform.")]
        public Transform motionRoot;
        public Chain[] chains = Array.Empty<Chain>();
        public CollisionVolume[] collisionVolumes = Array.Empty<CollisionVolume>();

        [Header("Simulation")]
        [Range(30, 240)] public int simulationHz = 120;
        [Tooltip("Maximum fixed steps per update. Excess time is dropped while preserving motion on slow frames.")]
        [Range(1, 16)] public int maxSubsteps = 8;
        [Range(1, 8)] public int collisionIterations = 4;
        [Tooltip("Reset rather than integrating a long frame or resuming after a stall.")]
        [Min(.02f)] public float resetAfterSeconds = .2f;
        [Min(0)] public float teleportDistance = 2f;
        [Range(0, 180)] public float teleportAngle = 100f;

        [Header("Distance LOD")]
        [Tooltip("Optional observer/camera override. Otherwise caches Camera.main, retrying once per second when unavailable.")]
        public Transform lodObserver;
        [Min(0)] public float reducedDistance = 15f;
        [Min(0)] public float sleepDistance = 35f;
        [Range(5, 60)] public int reducedHz = 30;

        [Header("Debug")]
        public bool drawGizmos = true;
        public bool drawAngleLimits;
        public int SimulatedBoneCount => nodes.Length;
        public bool IsSleeping { get; private set; }

        struct Node
        {
            public Transform bone;
            public SpringBoneProfile profile;
            public Vector3 localPosition, localTip;
            public Quaternion localRotation, solvedRotation;
            public Vector3 tip, previousTip, previousOrigin;
            public Quaternion previousParentRotation;
        }

        Node[] nodes = Array.Empty<Node>();
        Transform root, cachedObserver;
        Vector3 lastRootPosition, lastRootScale;
        Quaternion lastRootRotation;
        Avatar lastAvatar;
        float accumulator, observerRetryAt;
        int lastLod = -1;
        bool initialized, resetRequested = true;

        void Start() { if (!initialized) Rebuild(); }
        void OnEnable() { ResetSimulation(); }
        void OnDisable() { RestoreRestPose(); ResetSimulation(); }
        void OnApplicationPause(bool paused) { ResetSimulation(); }

        /// <summary>Call after moving/reusing a character. Applied after the next Animator evaluation.</summary>
        [ContextMenu("Reset Simulation")]
        public void ResetSimulation()
        {
            resetRequested = true;
            accumulator = 0;
        }

        /// <summary>Recache configuration/rest poses outside simulation, after changing the skeleton.</summary>
        [ContextMenu("Rebuild Simulation")]
        public void Rebuild()
        {
            RestoreRestPose();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            root = motionRoot != null ? motionRoot : transform;
            var built = new List<Node>();
            var used = new HashSet<Transform>();
            var humanoid = new HashSet<Transform>();
            if (animator != null && animator.isHuman)
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                {
                    var bone = animator.GetBoneTransform((HumanBodyBones)i);
                    if (bone != null) humanoid.Add(bone);
                }
            // These collections exist only during initialization/reconfiguration.
            // A malformed chain is rejected as a whole, avoiding partially simulated rigs.
            if (chains != null) foreach (Chain chain in chains)
            {
                if (chain == null || chain.profile == null || chain.bones == null || chain.bones.Length == 0) continue;
                bool valid = true;
                var chainBones = new HashSet<Transform>();
                for (int i = 0; i < chain.bones.Length; i++)
                {
                    Transform bone = chain.bones[i];
                    if (bone == null || bone == root || !bone.IsChildOf(transform) ||
                        humanoid.Contains(bone) || used.Contains(bone) || !chainBones.Add(bone) ||
                        (i > 0 && bone.parent != chain.bones[i - 1])) { valid = false; break; }
                    // An extra bone above a humanoid joint is not safe to simulate either.
                    foreach (Transform human in humanoid)
                        if (human.IsChildOf(bone)) { valid = false; break; }
                }
                if (!valid)
                {
                    Debug.LogWarning("Rejected spring chain '" + chain.name + "': use unique, consecutive secondary bones under this rig, excluding humanoid ancestors.", this);
                    continue;
                }
                foreach (Transform bone in chainBones) used.Add(bone);
                for (int i = 0; i < chain.bones.Length; i++)
                {
                    Transform bone = chain.bones[i];
                    Vector3 tip = i + 1 < chain.bones.Length ? chain.bones[i + 1].localPosition :
                        bone.childCount == 1 ? bone.GetChild(0).localPosition : chain.tipOffset;
                    if (tip.sqrMagnitude < .00000001f) continue;
                    built.Add(new Node { bone = bone, profile = chain.profile, localPosition = bone.localPosition,
                        localRotation = bone.localRotation, solvedRotation = bone.localRotation, localTip = tip });
                }
            }
            // Support separate chains whose fixed anchors are beneath another configured chain.
            built.Sort((a, b) => Depth(a.bone).CompareTo(Depth(b.bone)));
            nodes = built.ToArray();
            lastAvatar = animator != null ? animator.avatar : null;
            initialized = true;
            lastLod = -1;
            ResetSimulation();
        }

        static int Depth(Transform bone)
        {
            int depth = 0;
            while (bone != null) { depth++; bone = bone.parent; }
            return depth;
        }

        void LateUpdate()
        {
            Simulate(animator != null && animator.updateMode == AnimatorUpdateMode.UnscaledTime
                ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        /// <summary>Manual driver/testing entry point. Disable the component to avoid also running LateUpdate.</summary>
        public void Simulate(float deltaTime)
        {
            if (!initialized) Rebuild();
            if (root == null) return;
            // Replacing a skeleton requires Rebuild; never capture the previous simulated pose.
            if (animator != null && animator.avatar != lastAvatar)
            {
                RestoreRestPose();
                ResetSimulation();
                return;
            }
            Vector3 position = root.position, scale = root.lossyScale;
            Quaternion rotation = root.rotation;
            if ((teleportDistance > 0 && (position - lastRootPosition).sqrMagnitude > teleportDistance * teleportDistance) ||
                (teleportAngle > 0 && Quaternion.Angle(rotation, lastRootRotation) > teleportAngle) ||
                (scale - lastRootScale).sqrMagnitude > .000001f || deltaTime > resetAfterSeconds)
                resetRequested = true;
            lastRootPosition = position; lastRootRotation = rotation; lastRootScale = scale;

            int lod = GetLod(position);
            IsSleeping = lod == 2;
            if (lod != lastLod) { resetRequested = true; lastLod = lod; }
            RestoreRestPose();
            if (resetRequested || IsSleeping)
            {
                SeedParticles();
                resetRequested = false;
                accumulator = 0;
                return;
            }
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0) { ResetSimulation(); return; }
            float step = 1f / Mathf.Max(30, simulationHz);
            float interval = lod == 1 ? Mathf.Max(step, 1f / Mathf.Max(5, reducedHz)) : step;
            accumulator += deltaTime;
            if (accumulator < interval)
            {
                ApplySolvedPose();
                return;
            }
            int count = Mathf.FloorToInt(accumulator / step);
            // Drop excess whole steps, keeping the fractional remainder and particle
            // history. Resetting here pins the hair to rest during sustained low FPS.
            accumulator -= count * step;
            count = Mathf.Min(count, Mathf.Max(1, maxSubsteps));
            float radiusScale = MaxScale(root);
            for (int iteration = 0; iteration < count; iteration++)
                for (int i = 0; i < nodes.Length; i++) Solve(ref nodes[i], step, radiusScale);
        }

        int GetLod(Vector3 position)
        {
            Transform observer = lodObserver;
            if (observer == null)
            {
                if (cachedObserver == null && Time.unscaledTime >= observerRetryAt)
                {
                    Camera camera = Camera.main;
                    cachedObserver = camera != null ? camera.transform : null;
                    observerRetryAt = Time.unscaledTime + 1;
                }
                observer = cachedObserver;
            }
            if (observer == null) return 0;
            float distance = (observer.position - position).sqrMagnitude;
            if (sleepDistance > 0 && distance > sleepDistance * sleepDistance) return 2;
            return reducedDistance > 0 && distance > reducedDistance * reducedDistance ? 1 : 0;
        }

        void RestoreRestPose()
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].bone == null) continue;
                nodes[i].bone.localPosition = nodes[i].localPosition;
                nodes[i].bone.localRotation = nodes[i].localRotation;
            }
        }

        void ApplySolvedPose()
        {
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i].bone != null) nodes[i].bone.localRotation = nodes[i].solvedRotation;
        }

        void SeedParticles()
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                ref Node node = ref nodes[i];
                if (node.bone == null) continue;
                node.tip = node.previousTip = node.bone.TransformPoint(node.localTip);
                node.previousOrigin = node.bone.position;
                node.previousParentRotation = node.bone.parent != null ? node.bone.parent.rotation : Quaternion.identity;
                node.solvedRotation = node.localRotation;
            }
        }

        void Solve(ref Node node, float dt, float radiusScale)
        {
            if (node.bone == null || node.profile == null) return;
            SpringBoneProfile profile = node.profile;
            node.bone.localPosition = node.localPosition;
            node.bone.localRotation = node.localRotation;
            Vector3 origin = node.bone.position;
            Vector3 rest = node.bone.TransformVector(node.localTip);
            float length = rest.magnitude;
            if (length < .00001f) return;
            Vector3 restDirection = rest / length;
            Quaternion restRotation = node.bone.rotation;
            Quaternion parentRotation = node.bone.parent != null ? node.bone.parent.rotation : Quaternion.identity;
            float follow = 1f - Mathf.Clamp01(profile.inertia);
            Quaternion anchorTurn = Quaternion.Slerp(Quaternion.identity,
                parentRotation * Quaternion.Inverse(node.previousParentRotation), follow);
            Vector3 shift = (origin - node.previousOrigin) * follow;
            Vector3 current = node.previousOrigin + anchorTurn * (node.tip - node.previousOrigin) + shift;
            Vector3 previous = node.previousOrigin + anchorTurn * (node.previousTip - node.previousOrigin) + shift;
            Vector3 velocity = (current - previous) * Mathf.Exp(-Mathf.Max(0, profile.damping) * dt);
            Vector3 next = current + velocity +
                (profile.gravity + (origin + rest - current) * Mathf.Max(0, profile.stiffness)) * (dt * dt);
            float maxAngle = Mathf.Clamp(profile.maxAngle, 0, 180) * Mathf.Deg2Rad;
            next = Constrain(next, origin, restDirection, length, maxAngle);
            if (collisionVolumes != null)
                for (int pass = 0; pass < Mathf.Max(1, collisionIterations); pass++)
                {
                    bool contact = false;
                    for (int c = 0; c < collisionVolumes.Length; c++)
                        contact |= ResolveCollision(ref next, origin, collisionVolumes[c], Mathf.Max(0, profile.radius) * radiusScale);
                    next = Constrain(next, origin, restDirection, length, maxAngle);
                    if (!contact) break;
                }
            node.previousTip = current;
            node.tip = next;
            node.previousOrigin = origin;
            node.previousParentRotation = parentRotation;
            node.bone.rotation = Quaternion.FromToRotation(restDirection, (next - origin).normalized) * restRotation;
            node.solvedRotation = node.bone.localRotation;
        }

        static Vector3 Constrain(Vector3 point, Vector3 origin, Vector3 restDirection, float length, float maxAngle)
        {
            Vector3 direction = point - origin;
            direction = direction.sqrMagnitude > .00000001f ? direction.normalized : restDirection;
            // Avoid RotateTowards' near-parallel tolerance erasing small accelerations
            // on every substep. Already-feasible directions need no angular projection.
            if (maxAngle <= 0) direction = restDirection;
            else if (Vector3.Dot(restDirection, direction) < Mathf.Cos(maxAngle))
                direction = Vector3.RotateTowards(restDirection, direction, maxAngle, 0);
            return origin + direction * length;
        }

        static bool ResolveCollision(ref Vector3 tip, Vector3 origin, CollisionVolume volume, float thickness)
        {
            if (volume == null || !volume.enabled || volume.anchor == null || volume.radius <= 0) return false;
            Vector3 a = volume.anchor.TransformPoint(volume.start), b = volume.anchor.TransformPoint(volume.end);
            float radius = volume.radius * MaxScale(volume.anchor) + thickness;
            ClosestSegmentPoints(origin, tip, a, b, out float along, out Vector3 hair, out Vector3 surface);
            Vector3 offset = hair - surface;
            if (offset.sqrMagnitude >= radius * radius) return false;
            // An embedded fixed root cannot be moved. Resolve the free tip instead.
            if (along < .05f)
            {
                Vector3 axis = b - a;
                float t = axis.sqrMagnitude > .0000001f ? Mathf.Clamp01(Vector3.Dot(tip - a, axis) / axis.sqrMagnitude) : 0;
                surface = a + axis * t; offset = tip - surface; along = 1;
                if (offset.sqrMagnitude >= radius * radius) return false;
            }
            float distance = offset.magnitude;
            Vector3 normal = distance > .00001f ? offset / distance : Vector3.Cross(tip - origin, volume.anchor.right).normalized;
            if (normal.sqrMagnitude < .001f) normal = volume.anchor.forward;
            tip += normal * ((radius - distance) / Mathf.Max(.05f, along));
            return true;
        }

        // Closest points between two finite line segments, including sphere/zero-length cases.
        static void ClosestSegmentPoints(Vector3 p, Vector3 q, Vector3 a, Vector3 b,
            out float s, out Vector3 first, out Vector3 second)
        {
            Vector3 d = q - p, e = b - a, r = p - a;
            float dd = Vector3.Dot(d, d), ee = Vector3.Dot(e, e), er = Vector3.Dot(e, r), t;
            if (dd < .0000001f) { s = 0; t = ee > .0000001f ? Mathf.Clamp01(er / ee) : 0; }
            else
            {
                float dr = Vector3.Dot(d, r);
                if (ee < .0000001f) { t = 0; s = Mathf.Clamp01(-dr / dd); }
                else
                {
                    float de = Vector3.Dot(d, e), denominator = dd * ee - de * de;
                    s = denominator > .0000001f ? Mathf.Clamp01((de * er - dr * ee) / denominator) : 0;
                    t = (de * s + er) / ee;
                    if (t < 0) { t = 0; s = Mathf.Clamp01(-dr / dd); }
                    else if (t > 1) { t = 1; s = Mathf.Clamp01((de - dr) / dd); }
                }
            }
            first = p + d * s; second = a + e * t;
        }

        static float MaxScale(Transform target)
        {
            Vector3 scale = target.lossyScale;
            return Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        }

        void OnDrawGizmosSelected()
        {
            if (!drawGizmos) return;
            if (chains != null) foreach (Chain chain in chains)
            {
                if (chain == null || chain.bones == null) continue;
                Gizmos.color = Color.cyan;
                for (int i = 0; i < chain.bones.Length; i++)
                {
                    Transform bone = chain.bones[i];
                    if (bone == null) continue;
                    Vector3 tip = i + 1 < chain.bones.Length && chain.bones[i + 1] != null ? chain.bones[i + 1].position :
                        bone.childCount == 1 ? bone.GetChild(0).position : bone.TransformPoint(chain.tipOffset);
                    Gizmos.DrawLine(bone.position, tip);
                    Gizmos.DrawWireSphere(tip, chain.profile != null ? chain.profile.radius * MaxScale(motionRoot != null ? motionRoot : transform) : .01f);
                    if (drawAngleLimits && chain.profile != null)
                    {
                        Vector3 direction = tip - bone.position;
                        Quaternion rotation = bone.rotation;
                        if (initialized) for (int n = 0; n < nodes.Length; n++) if (nodes[n].bone == bone)
                        {
                            rotation = (bone.parent != null ? bone.parent.rotation : Quaternion.identity) * nodes[n].localRotation;
                            direction = rotation * Vector3.Scale(nodes[n].localTip, bone.lossyScale);
                            break;
                        }
                        Vector3 axis = Vector3.Cross(direction.normalized, Vector3.up);
                        if (axis.sqrMagnitude < .001f) axis = Vector3.right;
                        Vector3 rim = Quaternion.AngleAxis(chain.profile.maxAngle, axis) * direction;
                        Vector3 previous = bone.position + rim;
                        for (int segment = 1; segment <= 24; segment++)
                        {
                            Vector3 next = bone.position + Quaternion.AngleAxis(segment * 15, direction) * rim;
                            Gizmos.DrawLine(previous, next);
                            if (segment % 6 == 0) Gizmos.DrawLine(bone.position, next);
                            previous = next;
                        }
                    }
                }
            }
            Gizmos.color = Color.yellow;
            if (collisionVolumes != null) foreach (CollisionVolume volume in collisionVolumes)
            {
                if (volume == null || !volume.enabled || volume.anchor == null) continue;
                Vector3 a = volume.anchor.TransformPoint(volume.start), b = volume.anchor.TransformPoint(volume.end);
                float radius = volume.radius * MaxScale(volume.anchor);
                Gizmos.DrawWireSphere(a, radius); Gizmos.DrawWireSphere(b, radius);
                Vector3 side = Vector3.Cross(b - a, Vector3.up).normalized * radius;
                if (side.sqrMagnitude < .000001f) side = volume.anchor.right * radius;
                Vector3 other = Vector3.Cross((b - a).normalized, side).normalized * radius;
                Gizmos.DrawLine(a + side, b + side); Gizmos.DrawLine(a - side, b - side);
                Gizmos.DrawLine(a + other, b + other); Gizmos.DrawLine(a - other, b - other);
            }
            if (Application.isPlaying)
            {
                Gizmos.color = Color.green;
                for (int i = 0; i < nodes.Length; i++) if (nodes[i].bone != null)
                    Gizmos.DrawLine(nodes[i].bone.position, nodes[i].tip);
            }
        }
    }
}
