using System;
using System.Collections.Generic;
using UnityEngine;

// Shared by every mission: how often a primary takedown fails, the hold that saves it,
// and the secondary takedowns that follow a successful hold.
public sealed class SecondaryTakedowns : ScriptableObject
{
    [Serializable]
    public sealed class SoundCue
    {
        public AudioClip clip;
        [Tooltip("Point in the attacker animation (0-1) at which this sound starts.")]
        [Range(0f, 1f)] public float phase;
        [Range(0f, 1f)] public float volume = 1f;
    }

    public enum VfxKind { TakeOff, Strike, GroundImpact, Landing }
    public enum VfxLimb { Nearest, LeftFoot, RightFoot, Feet, Knees, LeftHand, RightHand, Hands }

    [Serializable]
    public sealed class VfxCue
    {
        public VfxKind kind;
        [Tooltip("Point in the attacker animation (0-1) at which this effect starts.")]
        [Range(0f, 1f)] public float phase;
        [Tooltip("Strike only: the player's limb that hits. Nearest takes the one closest to the guard at that moment.")]
        public VfxLimb limb;
        [Range(0.25f, 2f)] public float size = 1f;
    }

    [Serializable]
    public sealed class VfxTrail
    {
        [Tooltip("Limb the faint line follows. A pair of limbs draws two lines.")]
        public VfxLimb limb = VfxLimb.Feet;
        [Tooltip("Animation ranges (0-1), as from and to, in which the line is drawn. None draws no line.")]
        public Vector2[] windows = Array.Empty<Vector2>();
    }

    [Serializable]
    public sealed class Move
    {
        public bool enabled = true;
        [Tooltip("Attacker Offset is measured from the guard, along the direction the guard faces after breaking free.")]
        public PairedTakedown pair = new PairedTakedown();
        [Tooltip("Where this move sits around the hold button. Holding and pushing that way chooses it: (0, 1) is up, (-1, 0) is left. Zero leaves it to chance. Moves that share a direction take turns.")]
        public Vector2 choose;
        public Sprite icon;
        [Tooltip("Player heading relative to the guard. 180 means they face each other.")]
        public float attackerYaw = 180f;
        [Header("Airborne slow motion")]
        [Tooltip("Animation range (0-1) in which the player is in the air and time slows. Equal values disable it.")]
        [Range(0f, 1f)] public float airStart = 0.2f;
        [Range(0f, 1f)] public float airEnd = 0.52f;
        [Range(0.05f, 1f)] public float airTimeScale = 0.35f;
        [Tooltip("Optional: exact pacing as (real seconds, animation point 0-1), so one recorded soundtrack stays on its frames. Replaces the airborne range above.")]
        public Vector2[] timing = Array.Empty<Vector2>();
        [Header("Camera")]
        [Tooltip("Look straight from the side, guard on the left and player on the right.")]
        public bool sideShot;
        [Tooltip("Animation points (0-1) at which the camera starts leaving the guard, is fully on the player, starts returning, and has both again.")]
        public Vector4 followPlayer;
        [Tooltip("For throws to the side: animation points (0-1) between which the side shot swings round behind the player, and by how many degrees, so the throw crosses the picture. Zero degrees keeps it square.")]
        public Vector3 swing;
        [Tooltip("For moves that carry the bodies far from where they stood: keep only the bodies in the picture, not their starting points.")]
        public bool framesBodies;
        public bool FramesBodies => framesBodies || swing.z != 0f;
        [Tooltip("Space both bodies fill at even steps through the animation, measured from the guard's starting point and facing. Written by the setup tool; the camera uses it to pick the side that stays clear for the whole move.")]
        public Bounds[] path = Array.Empty<Bounds>();
        public float PathPhase(int step) => (step + 0.5f) / path.Length;
        [Header("Space needed")]
        [Tooltip("Clear height above the guard, in metres.")]
        [Min(0f)] public float headroom = 9.5f;
        [Tooltip("Clear floor beyond the guard, on the side away from the player, in metres.")]
        [Min(0f)] public float clearBeyond = 1.2f;
        [Tooltip("Further floor the bodies travel over, in metres from the guard: X to their right, Y ahead of them, after they break free.")]
        public Vector2[] clearFloor = Array.Empty<Vector2>();
        public SoundCue[] sounds = Array.Empty<SoundCue>();
        [Header("Effects")]
        [Tooltip("Dust and camera knocks. Left empty, the guard hitting the floor is still marked by itself.")]
        public VfxCue[] vfx = Array.Empty<VfxCue>();
        public VfxTrail trail = new VfxTrail();

        public bool HasTiming => timing != null && timing.Length > 1;

        // Animation point and playback speed (points per real second) after some real seconds.
        public float PhaseAt(float seconds, out float speed)
        {
            for (int index = 1; index < timing.Length; index++)
            {
                Vector2 from = timing[index - 1], to = timing[index];
                if (seconds > to.x && index < timing.Length - 1) continue;
                speed = (to.y - from.y) / Mathf.Max(0.001f, to.x - from.x);
                return Mathf.Clamp01(from.y + speed * (seconds - from.x));
            }
            speed = 0f;
            return 1f;
        }

        // Whether time is slowed at this point, given the animation's own length in seconds.
        public bool IsSlowAt(float phase, float clipLength)
        {
            if (!HasTiming) return airEnd > airStart && phase > airStart && phase < airEnd;
            for (int index = 1; index < timing.Length; index++)
            {
                Vector2 from = timing[index - 1], to = timing[index];
                if (phase >= to.y && index < timing.Length - 1) continue;
                return (to.y - from.y) * clipLength < 0.7f * (to.x - from.x);
            }
            return false;
        }

        public float FollowAt(float phase)
        {
            if (followPlayer.w <= followPlayer.x) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(followPlayer.x, followPlayer.y, phase)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(followPlayer.z, followPlayer.w, phase)));
        }

        public float SwingAt(float phase) =>
            swing.z == 0f ? 0f : swing.z * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(swing.x, swing.y, phase));

        public float TimeScaleAt(float phase)
        {
            if (airEnd <= airStart || phase <= airStart || phase >= airEnd) return 1f;
            float ramp = Mathf.Min(0.05f, (airEnd - airStart) * 0.5f);
            float weight = Mathf.SmoothStep(0f, 1f, (phase - airStart) / ramp) *
                Mathf.SmoothStep(0f, 1f, (airEnd - phase) / ramp);
            return Mathf.Lerp(1f, airTimeScale, weight);
        }
    }

    [Header("Failed primary takedown")]
    [Tooltip("How often a primary takedown fails: 0 never, 1 every time.")]
    [Range(0f, 1f)] public float failChance = 0.35f;
    public PairedTakedown failed = new PairedTakedown();
    public SoundCue[] failedSounds = Array.Empty<SoundCue>();
    [Tooltip("The failed clip loops, so it is left just before it returns to its first frame.")]
    [Range(0.5f, 0.98f)] public float failedEnd = 0.95f;
    [Tooltip("How far the guard steps forward while breaking free, in metres.")]
    [Min(0f)] public float guardTravel = 0.65f;

    [Header("Hold button (real time, unaffected by slow motion)")]
    [Tooltip("Animation range (0-1) stretched across the time allowed for the hold.")]
    [Range(0f, 1f)] public float struggleStart = 0.34f;
    [Range(0f, 1f)] public float struggleEnd = 0.58f;
    [Tooltip("Seconds the player must hold the button.")]
    [Min(0.1f)] public float holdSeconds = 1f;
    [Tooltip("Seconds before the chance is lost.")]
    [Min(0.2f)] public float windowSeconds = 2.5f;
    [Tooltip("How fast progress drains after letting go, relative to how fast it fills.")]
    [Min(0f)] public float drainRate = 1.5f;

    [Header("Secondary takedowns")]
    [Tooltip("Seconds used to blend from the broken grab into the secondary takedown.")]
    [Min(0f)] public float blendSeconds = 0.25f;
    public Move[] moves = Array.Empty<Move>();

    [Header("Secondary takedown effects")]
    public bool vfxEnabled = true;
    [Tooltip("Amount of dust and stone chips, and strength of the slow-motion look.")]
    [Range(0f, 1f)] public float vfxIntensity = 1f;
    [Range(0f, 1f)] public float trailIntensity = 1f;
    [Range(0f, 1f)] public float cameraKick = 1f;
    public TakedownVfxRig vfxRig;

    [Header("Hold button artwork")]
    public Sprite buttonPlate;
    public Sprite buttonRing;
    public TMPro.TMP_FontAsset font;

    static SecondaryTakedowns loaded;
    // Lets play tests choose the outcome. Null uses Fail Chance.
    public static bool? ForceFailure;
    // Lets play tests choose the secondary takedown by name. Null picks among those that fit.
    public static string ForceMove;

    public static SecondaryTakedowns Load()
    {
        if (loaded == null) loaded = Resources.Load<SecondaryTakedowns>("SecondaryTakedowns");
        return loaded;
    }

    public float ChanceAgainst(TakedownResistance guard) => guard == null ? failChance : guard.mode switch
    {
        TakedownResistance.Mode.NeverFails => 0f,
        TakedownResistance.Mode.AlwaysFails => 1f,
        TakedownResistance.Mode.CustomChance => guard.chance,
        _ => failChance
    };

    public bool RollFailure(TakedownResistance guard)
    {
        if (ForceFailure.HasValue) return ForceFailure.Value;
        float chance = ChanceAgainst(guard);
        return chance > 0f && UnityEngine.Random.value <= chance;
    }

    public IEnumerable<PairedTakedown> Pairs
    {
        get
        {
            if (failed != null) yield return failed;
            foreach (Move move in moves)
                if (move != null && move.pair != null) yield return move.pair;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { loaded = null; ForceFailure = null; ForceMove = null; }
}
