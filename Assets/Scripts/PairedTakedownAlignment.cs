using System;
using UnityEngine;

// Contacts are baked from the same humanoid clips as the controllers. Keeping
// them in Animator space handles a nested, resized playable model and any actor
// scale without moving navigation agents or sampling live gameplay animations.
public sealed class PairedTakedownAlignment : ScriptableObject
{
    [Serializable]
    public sealed class Pose
    {
        public Avatar avatar;
        public string state;
        public Vector3 contact;
        public Vector3 openingFoot;
    }
    public Pose[] poses = Array.Empty<Pose>();
    [Serializable]
    public sealed class CalibrationSource
    {
        public Avatar avatar;
        public string dependencyHash;
    }
    // Editor provenance: an FBX replacement can retain its Avatar GUID while
    // changing every cached contact. Presence of eight poses alone is insufficient.
    public CalibrationSource[] sources = Array.Empty<CalibrationSource>();
    static PairedTakedownAlignment shared;

    public static bool TryGetOffset(Animator attacker, Animator victim, PairedTakedown pair,
        Transform playerRoot, Transform victimRoot, out Vector3 offset)
    {
        offset = default;
        if (pair.overrideAlignment || attacker == null || victim == null) return false;
        if (shared == null) shared = Resources.Load<PairedTakedownAlignment>("PairedTakedownAlignment");
        if (shared == null) return false;
        Pose a = shared.Find(attacker.avatar, pair.AttackerStatePath);
        Pose v = shared.Find(victim.avatar, pair.VictimStatePath);
        if (a == null || v == null) return false;
        Quaternion facing = victimRoot.rotation * Quaternion.Inverse(playerRoot.rotation);
        Vector3 attackerContact = facing * (attacker.transform.TransformPoint(a.contact) - playerRoot.position);
        var replacement = victim.GetComponent<EnemyModelReplacement>();
        Transform victimSpace = replacement != null && replacement.VisualRoot != null
            ? replacement.VisualRoot : victim.transform;
        Vector3 target = victimSpace.TransformPoint(v.contact) - victimRoot.position;
        offset = Quaternion.Inverse(victimRoot.rotation) * (target - attackerContact);
        // Ground height belongs to navigation. A separate visual adjustment
        // preserves the opening foot height after the new animation is evaluated.
        offset.y = 0f;
        return true;
    }

    Pose Find(Avatar avatar, string path)
    {
        foreach (Pose pose in poses)
            if (pose.avatar == avatar && path == PairedTakedown.StatePathFor(pose.state)) return pose;
        return null;
    }
}
