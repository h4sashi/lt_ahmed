using UnityEngine;
using System.Collections.Generic;

// Geometric framing and obstacle queries shared by initial placement and replanning.
// Query buffers are reused: an animated shot does not allocate physics result arrays.
public sealed class TakedownCameraPlacement
{
    public struct Shot
    {
        public Vector3 direction;
        public Quaternion rotation;
        public Vector3 position;
        public float distance, fieldOfView, visibility;
        public bool overhead;
        public bool fullyVisible => visibility >= 0.999f;
    }

    readonly Transform attacker, victim;
    readonly Transform[] subjects;
    readonly Transform[] essentialSubjects;
    readonly int layers;
    readonly float clearance, nearClip, surfaceContactTolerance;
    readonly RaycastHit[] hits = new RaycastHit[64];
    readonly Collider[] overlaps = new Collider[64];
    readonly Dictionary<Collider, Renderer[]> eventVolumeRenderers = new Dictionary<Collider, Renderer[]>();

    public TakedownCameraPlacement(Transform attacker, Transform victim, Transform[] subjects,
        int layers, float clearance, float nearClip)
    {
        this.attacker = attacker;
        this.victim = victim;
        // Animation roots contribute to framing bounds, but are not visible
        // body points. A nested model's anchor can lie at or below the floor.
        this.subjects = System.Array.FindAll(subjects,
            subject => subject != null && subject.GetComponent<Animator>() == null);
        var essential = new List<Transform>();
        foreach (Transform root in new[] { attacker, victim })
        {
            Animator animator = root.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) continue;
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips })
            {
                Transform point = animator.GetBoneTransform(bone);
                if (point != null) essential.Add(point);
            }
        }
        essentialSubjects = essential.ToArray();
        this.layers = layers;
        this.clearance = clearance;
        this.nearClip = nearClip;
        surfaceContactTolerance = 0.22f * Mathf.Max(attacker.lossyScale.y, victim.lossyScale.y);
    }

    bool IsActor(Transform target) => target != null &&
        ((attacker != null && target.IsChildOf(attacker)) || (victim != null && target.IsChildOf(victim)));

    bool IsObstruction(Collider collider)
    {
        if (collider == null)
            return false;
        if (IsActor(collider.transform))
            return false;
        if (!eventVolumeRenderers.TryGetValue(collider, out var renderers))
        {
            // Older levels use solid, invisible TriggerEvent boxes to switch
            // cameras, lights, and enemy groups. Their entire building-sized
            // interiors overlap a camera probe, although they contain no wall.
            renderers = collider.TryGetComponent<TriggerEvent>(out _)
                ? collider.GetComponentsInChildren<Renderer>(true) : null;
            eventVolumeRenderers.Add(collider, renderers);
        }
        if (renderers == null)
            return true;
        foreach (Renderer renderer in renderers)
            if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                return true;
        return false;
    }

    public bool CanMove(Vector3 from, Vector3 to)
    {
        if (!PositionClear(from))
            return false;
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < 0.000001f)
            return PositionClear(to);
        int count = Physics.SphereCastNonAlloc(from, clearance, delta.normalized, hits, delta.magnitude,
            layers, QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
            return false;
        for (int index = 0; index < count; index++)
            if (IsObstruction(hits[index].collider))
                return false;
        return PositionClear(to);
    }

    bool PositionClear(Vector3 position)
    {
        int count = Physics.OverlapSphereNonAlloc(position, clearance, overlaps, layers, QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length)
            return false;
        for (int index = 0; index < count; index++)
            if (IsObstruction(overlaps[index]))
                return false;
        return true;
    }

    float FreeDistance(Vector3 origin, Vector3 direction, float desired)
    {
        int count = Physics.SphereCastNonAlloc(origin, clearance, direction, hits, desired,
            layers, QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
            return 0f;
        float result = desired;
        for (int index = 0; index < count; index++)
            if (IsObstruction(hits[index].collider))
                result = Mathf.Min(result, Mathf.Max(0f, hits[index].distance - 0.06f));
        return result;
    }

    bool SubjectVisible(Vector3 position, Transform subject) => PointVisible(position, subject.position);

    // Share of a space the bodies will fill later that can be seen from here.
    public float Visibility(Vector3 position, Bounds space)
    {
        int visible = 0;
        for (int index = 0; index < 8; index++)
            if (PointVisible(position, space.center + Corner(space.extents * 0.6f, index))) visible++;
        return visible / 8f;
    }

    bool PointVisible(Vector3 position, Vector3 point)
    {
        Vector3 delta = point - position;
        int count = Physics.RaycastNonAlloc(position, delta.normalized, hits,
            Mathf.Max(0f, delta.magnitude - 0.04f), layers, QueryTriggerInteraction.Ignore);
        if (count == hits.Length) return false;
        for (int index = 0; index < count; index++)
            if (IsObstruction(hits[index].collider) && !IsSurfaceContact(hits[index], point))
                return false;
        return true;
    }

    public float Visibility(Vector3 position)
    {
        int visible = 0, total = 0;
        foreach (Transform subject in subjects)
        {
            if (subject == null || subject == attacker || subject == victim) continue;
            total++;
            if (SubjectVisible(position, subject)) visible++;
        }
        return total == 0 ? 1f : (float)visible / total;
    }

    public bool ViewClear(Vector3 position) => ViewClear(position, 0.999f);

    public bool ViewClear(Vector3 position, float minimumVisibility)
    {
        if (!PositionClear(position) || Visibility(position) < minimumVisibility) return false;
        foreach (Transform subject in essentialSubjects)
            if (subject != null && !SubjectVisible(position, subject)) return false;
        return true;
    }

    bool IsSurfaceContact(RaycastHit hit, Vector3 subject)
    {
        // Feet and falling hands can sit slightly below a floor because of rig
        // proportions and NavMesh base offsets. A short contact at that endpoint
        // is not a wall hiding the actor. Keep walls, ceilings, and distant floor
        // intersections blocking; never ignore a whole environment collider.
        Vector3 contact = hit.point - subject;
        return hit.normal.y >= 0.65f && contact.y >= 0f && contact.y <= surfaceContactTolerance &&
            new Vector2(contact.x, contact.z).sqrMagnitude <= surfaceContactTolerance * surfaceContactTolerance * 16f;
    }

    public static float RequiredDistance(Bounds bounds, Quaternion rotation, float fov, float aspect, float nearClip)
    {
        float vertical = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float horizontal = vertical * Mathf.Max(0.1f, aspect);
        Quaternion inverse = Quaternion.Inverse(rotation);
        float distance = 0.6f;
        for (int index = 0; index < 8; index++)
        {
            Vector3 corner = inverse * Corner(bounds.extents, index);
            distance = Mathf.Max(distance, Mathf.Max(Mathf.Abs(corner.x) / horizontal - corner.z,
                Mathf.Max(Mathf.Abs(corner.y) / vertical - corner.z, nearClip + 0.05f - corner.z)));
        }
        return distance;
    }

    static Vector3 Corner(Vector3 extents, int index) => new Vector3(
        (index & 1) == 0 ? -extents.x : extents.x,
        (index & 2) == 0 ? -extents.y : extents.y,
        (index & 4) == 0 ? -extents.z : extents.z);

    static float RequiredFieldOfView(Bounds bounds, Quaternion rotation, float distance, float aspect, float nearClip)
    {
        Quaternion inverse = Quaternion.Inverse(rotation);
        float tangent = 0f;
        for (int index = 0; index < 8; index++)
        {
            Vector3 corner = inverse * Corner(bounds.extents, index);
            float depth = distance + corner.z;
            if (depth <= nearClip + 0.04f)
                return 180f;
            tangent = Mathf.Max(tangent, Mathf.Max(Mathf.Abs(corner.y) / depth,
                Mathf.Abs(corner.x) / (depth * Mathf.Max(0.1f, aspect))));
        }
        return 2f * Mathf.Atan(tangent) * Mathf.Rad2Deg;
    }

    public bool TryPlace(Bounds bounds, Vector3 direction, float preferredFov, float maximumFov,
        float aspect, float minimumDistance, out Shot shot)
        => TryPlace(bounds, direction, ViewRotation(direction), preferredFov, maximumFov, aspect, minimumDistance, out shot);

    Quaternion ViewRotation(Vector3 direction) => Quaternion.LookRotation(-direction,
        direction.y > 0.99f ? Vector3.ProjectOnPlane(victim.forward, Vector3.up).normalized : Vector3.up);

    public bool TryPlace(Bounds bounds, Vector3 direction, Quaternion rotation, float preferredFov, float maximumFov,
        float aspect, float minimumDistance, out Shot shot)
    {
        shot = default;
        float desired = Mathf.Max(minimumDistance, RequiredDistance(bounds, rotation, preferredFov, aspect, nearClip));
        float available = FreeDistance(bounds.center, direction, desired);
        if (available < 0.6f)
            return false;
        float fov = Mathf.Max(preferredFov, RequiredFieldOfView(bounds, rotation, available, aspect, nearClip));
        if (fov > maximumFov + 0.01f)
            return false;
        Vector3 position = bounds.center + direction * available;
        if (!PositionClear(position))
            return false;
        shot = new Shot {
            direction = direction, rotation = rotation, position = position,
            distance = available, fieldOfView = Mathf.Min(maximumFov, fov), visibility = Visibility(position),
            overhead = direction.y >= Mathf.Sin(70f * Mathf.Deg2Rad)
        };
        return true;
    }

    public bool FindOverhead(Bounds bounds, float baseFov, float maximumFov, float aspect, out Shot best)
    {
        // First look straight down, below any roof. Rotate the screen heading
        // when a long pair fits the available ceiling height better that way.
        // Every candidate still needs physical lens clearance and body visibility.
        Vector3 screenUp = Vector3.ProjectOnPlane(victim.forward, Vector3.up).normalized;
        for (int heading = 0; heading < 4; heading++)
        {
            Quaternion rotation = Quaternion.LookRotation(Vector3.down,
                Quaternion.AngleAxis(heading * 45f, Vector3.up) * screenUp);
            if (TryPlace(bounds, Vector3.up, rotation, baseFov, maximumFov, aspect, 0f, out best) && best.fullyVisible)
                return true;
        }
        // A small sideways offset can clear a beam directly above the pair.
        for (int level = 0; level < 2; level++)
            for (int heading = 0; heading < 8; heading++)
            {
                Vector3 direction = Quaternion.AngleAxis(heading * 45f, Vector3.up) *
                    new Vector3(0f, Mathf.Sin((level == 0 ? 82f : 72f) * Mathf.Deg2Rad),
                        Mathf.Cos((level == 0 ? 82f : 72f) * Mathf.Deg2Rad));
                if (TryPlace(bounds, direction, baseFov, maximumFov, aspect, 0f, out best) && best.fullyVisible)
                    return true;
            }
        best = default;
        return false;
    }

    public bool PoseUsable(Vector3 position, Quaternion rotation, float fov, Bounds bounds, float aspect, float minimumVisibility = 0.999f)
    {
        if (!ViewClear(position, minimumVisibility))
            return false;
        Quaternion inverse = Quaternion.Inverse(rotation);
        float tangent = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        for (int index = 0; index < 8; index++)
        {
            Vector3 corner = inverse * (bounds.center + Corner(bounds.extents, index) - position);
            if (corner.z < nearClip + 0.04f || Mathf.Abs(corner.y) > corner.z * tangent + 0.001f ||
                Mathf.Abs(corner.x) > corner.z * tangent * Mathf.Max(0.1f, aspect) + 0.001f)
                return false;
        }
        return true;
    }

    public static Bounds Recenter(Bounds bounds, Vector3 center)
    {
        Vector3 min = bounds.min - center, max = bounds.max - center;
        return new Bounds(center, new Vector3(Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)),
            Mathf.Max(Mathf.Abs(min.y), Mathf.Abs(max.y)), Mathf.Max(Mathf.Abs(min.z), Mathf.Abs(max.z))) * 2f);
    }

    public bool FindBest(Bounds bounds, Vector3 preferred, Vector3 alternate, float baseFov,
        float maximumFov, float aspect, out Shot best)
    {
        // Preserve the cinematic language of the authored shot. Exhaust side
        // views (including a closer, wider lens) before considering overhead.
        return FindGrounded(bounds, preferred, alternate, baseFov, maximumFov, aspect, out best) ||
            FindGrounded(bounds, preferred, alternate, baseFov, maximumFov, aspect, out best, 0.75f) ||
            FindOverhead(bounds, baseFov, maximumFov, aspect, out best);
    }

    public bool FindGrounded(Bounds bounds, Vector3 preferred, Vector3 alternate, float baseFov,
        float maximumFov, float aspect, out Shot best, float minimumVisibility = 0.999f, Vector3 keepSide = default)
    {
        best = default;
        float bestScore = float.NegativeInfinity;
        bool found = false;
        for (int index = 0; index < 2; index++)
        {
            Vector3 direction = index == 0 ? preferred : alternate;
            if (TryPlace(bounds, direction, baseFov, baseFov, aspect, 0f, out Shot direct) &&
                ViewClear(direct.position, minimumVisibility))
            {
                best = direct;
                return true;
            }
        }
        float yaw = Mathf.Atan2(preferred.x, preferred.z) * Mathf.Rad2Deg;
        float requestedPitch = Mathf.Asin(Mathf.Clamp(preferred.y, -1f, 1f)) * Mathf.Rad2Deg;
        for (int level = 0; level < 4; level++)
        {
            float pitch = level == 0 ? Mathf.Min(55f, requestedPitch) : level == 1 ? 13.276f : level == 2 ? 35f : 55f;
            for (int index = 0; index < 12; index++)
            {
                float heading = (yaw + index * 30f) * Mathf.Deg2Rad;
                float elevation = pitch * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Sin(heading) * Mathf.Cos(elevation),
                    Mathf.Sin(elevation), Mathf.Cos(heading) * Mathf.Cos(elevation));
                if (keepSide != default && Vector3.Dot(direction, keepSide) < 0.2f) continue;
                if (!TryPlace(bounds, direction, baseFov, maximumFov, aspect, 0f, out Shot candidate) ||
                    !ViewClear(candidate.position, minimumVisibility)) continue;
                float deviation = Mathf.Min(Vector3.Angle(direction, preferred), Vector3.Angle(direction, alternate));
                Vector3 pair = victim.position - attacker.position;
                float separation = pair.sqrMagnitude > 0.0001f
                    ? Vector3.ProjectOnPlane(pair.normalized, direction).magnitude : 1f;
                float score = candidate.visibility * 100f - deviation * 0.2f -
                    (candidate.fieldOfView - baseFov) * 0.3f - (1f - separation) * 20f -
                    Mathf.Max(0f, pitch - Mathf.Max(38f, requestedPitch)) * 2f;
                if (score <= bestScore) continue;
                found = true;
                bestScore = score;
                best = candidate;
            }
        }
        return found;
    }
}
