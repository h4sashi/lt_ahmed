using UnityEngine;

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
        public bool fullyVisible => visibility >= 0.999f;
    }

    readonly Transform attacker, victim;
    readonly Transform[] subjects;
    readonly int layers;
    readonly float clearance, nearClip;
    readonly RaycastHit[] hits = new RaycastHit[64];
    readonly Collider[] overlaps = new Collider[64];

    public TakedownCameraPlacement(Transform attacker, Transform victim, Transform[] subjects,
        int layers, float clearance, float nearClip)
    {
        this.attacker = attacker;
        this.victim = victim;
        this.subjects = subjects;
        this.layers = layers;
        this.clearance = clearance;
        this.nearClip = nearClip;
    }

    bool IsActor(Transform target) => target.IsChildOf(attacker) || target.IsChildOf(victim);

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
            if (!IsActor(hits[index].collider.transform))
                return false;
        return PositionClear(to);
    }

    bool PositionClear(Vector3 position)
    {
        int count = Physics.OverlapSphereNonAlloc(position, clearance, overlaps, layers, QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length)
            return false;
        for (int index = 0; index < count; index++)
            if (!IsActor(overlaps[index].transform))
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
            if (!IsActor(hits[index].collider.transform))
                result = Mathf.Min(result, Mathf.Max(0f, hits[index].distance - 0.06f));
        return result;
    }

    public float Visibility(Vector3 position)
    {
        int visible = 0, total = 0;
        foreach (Transform subject in subjects)
        {
            // A navigation root can sit below the floor. Frame it, but test line
            // of sight against the animated body rather than that invisible point.
            if (subject == null || subject == attacker || subject == victim)
                continue;
            total++;
            Vector3 delta = subject.position - position;
            int count = Physics.RaycastNonAlloc(position, delta.normalized, hits,
                Mathf.Max(0f, delta.magnitude - 0.04f), layers, QueryTriggerInteraction.Ignore);
            bool blocked = count == hits.Length;
            for (int index = 0; index < count && !blocked; index++)
                blocked = !IsActor(hits[index].collider.transform);
            if (!blocked)
                visible++;
        }
        return total == 0 ? 1f : (float)visible / total;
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
    {
        shot = default;
        Quaternion rotation = Quaternion.LookRotation(-direction, Vector3.up);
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
            distance = available, fieldOfView = Mathf.Min(maximumFov, fov), visibility = Visibility(position)
        };
        return true;
    }

    public bool PoseUsable(Vector3 position, Quaternion rotation, float fov, Bounds bounds, float aspect, float minimumVisibility = 0.999f)
    {
        if (!PositionClear(position) || Visibility(position) < minimumVisibility)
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
        best = default;
        float bestScore = float.NegativeInfinity;
        bool found = false;
        // Keep either requested side when it can frame the entire pair without widening.
        for (int index = 0; index < 2; index++)
        {
            Vector3 direction = index == 0 ? preferred : alternate;
            if (TryPlace(bounds, direction, baseFov, baseFov, aspect, 0f, out Shot direct) && direct.fullyVisible)
            {
                best = direct;
                return true;
            }
        }

        float yaw = Mathf.Atan2(preferred.x, preferred.z) * Mathf.Rad2Deg;
        float requestedPitch = Mathf.Asin(Mathf.Clamp(preferred.y, -1f, 1f)) * Mathf.Rad2Deg;
        // Search around the pair, including higher views that clear desks/corners.
        for (int level = 0; level < 5; level++)
        {
            float pitch = level == 0 ? requestedPitch : level == 1 ? 13.276f : level == 2 ? 35f : level == 3 ? 55f : 75f;
            for (int index = 0; index < 12; index++)
            {
                float heading = (yaw + index * 30f) * Mathf.Deg2Rad;
                float elevation = pitch * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Sin(heading) * Mathf.Cos(elevation),
                    Mathf.Sin(elevation), Mathf.Cos(heading) * Mathf.Cos(elevation));
                if (!TryPlace(bounds, direction, baseFov, maximumFov, aspect, 0f, out Shot candidate))
                    continue;
                float deviation = Mathf.Min(Vector3.Angle(direction, preferred), Vector3.Angle(direction, alternate));
                Vector3 pair = victim.position - attacker.position;
                float separation = pair.sqrMagnitude > 0.0001f
                    ? Vector3.ProjectOnPlane(pair.normalized, direction).magnitude : 1f;
                float score = candidate.visibility * 100f + (candidate.fullyVisible ? 1000f : 0f) -
                    deviation * 0.08f - (candidate.fieldOfView - baseFov) * 0.3f - (1f - separation) * 20f;
                if (score <= bestScore)
                    continue;
                found = true;
                bestScore = score;
                best = candidate;
            }
        }
        return found && best.fullyVisible;
    }
}
