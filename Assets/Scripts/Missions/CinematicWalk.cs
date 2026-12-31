using Cinemachine;
using UnityEngine;

namespace LtAhmed.Missions
{
    // Opt-in. Moves the staged operative at the pace of the walk animation, keeps each standing foot where it was
    // put down, and lets a camera travel with the walk. Works for whichever character the player chose.
    [DefaultExecutionOrder(60)]
    public sealed class CinematicWalk : MonoBehaviour
    {
        [System.Serializable] public sealed class Leg
        {
            [Tooltip("Opening time. The last seconds before Stop slow down to a stand.")] public float start, stop, slow, until;
            [Tooltip("Where the walk ends, exactly.")] public Vector3 end; public float yaw;
            public CinemachineVirtualCamera shot; [Tooltip("Camera place seen from the walker: X right, Z ahead.")] public Vector3 from, to; public float look = 1f;
            [Tooltip("The camera looks straight ahead at its own height, and has reached To after this many seconds. Zero in every earlier mission.")] public float level;
        }
        public MissionCinematicController cinematic;
        [Tooltip("Instead of the opening: a scene that plays later in the mission.")] public MissionClosingSequence closing;
        [Tooltip("Ground covered per second by the walk clip, for a human scale of 1.")] public float clipSpeed = 1f;
        [Tooltip("Lowers the whole walk, for a clip whose first step stands higher than the rest. Zero in every earlier mission.")] public float lower; [Tooltip("Shows the clip exactly as it was made: the body only moves ahead, at the height of the leg's end, and no leg is bent.")] public bool asMade; public Leg[] legs = System.Array.Empty<Leg>();
        public float Slip { get; private set; }
        public float Pace { get; private set; }
        public float Speed { get; private set; }

        sealed class Foot { public HumanBodyBones thigh, shin, foot; public bool planted; public Vector3 place, offset; public Vector3 last; public bool known; public float flatHeel, flatToe, above; }
        readonly Foot[] feet = { new Foot { thigh = HumanBodyBones.LeftUpperLeg, shin = HumanBodyBones.LeftLowerLeg, foot = HumanBodyBones.LeftFoot }, new Foot { thigh = HumanBodyBones.RightUpperLeg, shin = HumanBodyBones.RightLowerLeg, foot = HumanBodyBones.RightFoot } };
        Leg current; Vector3 was; float height; bool fresh;

        static float Travelled(Leg l, float t, float speed)
        {
            float steady = l.stop - l.slow; float s = Mathf.Clamp(t, l.start, steady) - l.start; if (t > steady && l.slow > 0) { float u = Mathf.Clamp01((t - steady) / l.slow); s += l.slow * (u - u * u * u + u * u * u * u * .5f); }
            return s * speed;
        }
        void LateUpdate()
        {
            bool later = closing != null; if (later ? !closing.IsPlaying || closing.director == null || closing.playerActor == null : cinematic == null || !cinematic.IsBlockingGameplay || cinematic.opening == null || cinematic.playerActor == null) return;
            var a = later ? closing.playerActor : cinematic.playerActor; float t = (float)(later ? closing.director : cinematic.opening).time; Leg leg = null; foreach (var l in legs) if (t >= l.start && t < l.until) leg = l;
            if (leg != current) { current = leg; Slip = 0; fresh = true; foreach (var f in feet) { f.planted = f.known = false; f.offset = Vector3.zero; } }
            if (leg == null) return;
            Pace = clipSpeed * a.humanScale * a.transform.lossyScale.y; var turn = Quaternion.Euler(0, leg.yaw, 0); var ahead = turn * Vector3.forward;
            var at = leg.end - ahead * (Travelled(leg, leg.until, Pace) - Travelled(leg, t, Pace)); // The controller lifts or lowers the body every frame until the lowest point touches the floor, which makes it bob.
            // Here the body keeps the height it has with both feet flat, and only the foot that carries the weight reaches for the floor.
            if (asMade) { at.y = leg.end.y - lower * a.humanScale * a.transform.lossyScale.y; Speed = Vector3.Distance(at, was) / Mathf.Max(.0001f, Time.deltaTime); was = at; a.transform.SetPositionAndRotation(at, turn); if (leg.shot != null && leg.level > 0) Follow(leg, new Vector3(at.x, leg.end.y, at.z), turn, t); return; }
            float touching = a.transform.position.y; if (fresh) height = touching - lower; at.y = height; Speed = Vector3.Distance(at, was) / Mathf.Max(.0001f, Time.deltaTime); was = at; a.transform.SetPositionAndRotation(at, turn);
            Plant(a);
            if (leg.shot == null) return;
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(leg.start, leg.until, t)); var root = new Vector3(at.x, 0, at.z); var eye = root + turn * Vector3.Lerp(leg.from, leg.to, k);
            leg.shot.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(root + Vector3.up * leg.look - eye));
        }
        static void Follow(Leg leg, Vector3 root, Quaternion turn, float t)
        {
            var place = Vector3.Lerp(leg.from, leg.to, Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - leg.start) / leg.level))); var ahead = turn * new Vector3(-place.x, 0, -place.z);
            leg.shot.transform.SetPositionAndRotation(root + turn * place, Quaternion.LookRotation(ahead));
        }
        // The lower foot carries the weight. It stays where it landed until it lifts; then the correction fades out.
        void Plant(Animator a)
        {
            var bones = new Transform[2]; for (int i = 0; i < 2; i++) { bones[i] = a.GetBoneTransform(feet[i].foot); if (bones[i] == null) return; }
            float low = Mathf.Min(bones[0].position.y, bones[1].position.y), dt = Mathf.Max(.0001f, Time.deltaTime);
            // How far each foot is above the ground, by its ankle or its toes, whichever is nearer.
            for (int i = 0; i < 2; i++) { var toe = a.GetBoneTransform(i == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); float t = toe != null ? toe.position.y : 9; var f = feet[i]; if (fresh) { f.flatHeel = bones[i].position.y; f.flatToe = t; } f.above = Mathf.Min(bones[i].position.y - f.flatHeel, t - f.flatToe); }
            fresh = false; float lowest = Mathf.Min(feet[0].above, feet[1].above), sink = -Mathf.Clamp(lowest, -.2f, .2f);
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i]; var p = bones[i].position; bool down = p.y - low < (f.planted ? .11f : .07f);
                if (down && !f.planted) { f.planted = true; f.place = p + f.offset; }
                if (f.planted) { var o = f.place - p; o.y = 0; if (!down || o.magnitude > .55f) f.planted = false; else f.offset = o; }
                if (!f.planted) f.offset = Vector3.MoveTowards(f.offset, Vector3.zero, 3.2f * dt);
                Reach(a.GetBoneTransform(f.thigh), a.GetBoneTransform(f.shin), bones[i], p + f.offset + Vector3.up * sink * Mathf.Clamp01(1 - (f.above - lowest) / .14f));
                var now = bones[i].position; if (f.known && f.planted) { var d = now - f.last; d.y = 0; Slip = Mathf.Max(Slip, d.magnitude / dt); } f.last = now; f.known = f.planted;
            }
        }
        internal static void Reach(Transform upper, Transform lower, Transform end, Vector3 goal)
        {
            if (upper == null || lower == null) return; var keep = end.rotation; float l1 = Vector3.Distance(upper.position, lower.position), l2 = Vector3.Distance(lower.position, end.position); var to = goal - upper.position; float d = Mathf.Clamp(to.magnitude, .01f, (l1 + l2) * .999f); to.Normalize();
            var side = Vector3.ProjectOnPlane(lower.position - upper.position, to).normalized; if (side == Vector3.zero) return; float c = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1); var knee = upper.position + to * l1 * c + side * l1 * Mathf.Sqrt(1 - c * c);
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, knee - upper.position) * upper.rotation; lower.rotation = Quaternion.FromToRotation(end.position - lower.position, upper.position + to * d - lower.position) * lower.rotation; end.rotation = keep;
        }
    }
}
