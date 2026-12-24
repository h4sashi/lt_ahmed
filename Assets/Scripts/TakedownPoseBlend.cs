using System.Collections.Generic;
using UnityEngine;

// Eases an actor from the pose it had when a paired clip was replaced into the new
// clip's pose, while its root has already moved to the new clip's origin.
public sealed class TakedownPoseBlend
{
    readonly List<Transform> bones = new List<Transform>();
    readonly List<Quaternion> from = new List<Quaternion>(), animated = new List<Quaternion>();
    readonly Transform hips;
    readonly Vector3 hipsPosition;
    readonly Quaternion hipsRotation;
    readonly float duration;
    Vector3 animatedHips;
    float elapsed;
    bool applied;

    public bool Done => elapsed >= duration;

    public TakedownPoseBlend(Animator actor, float seconds)
    {
        duration = seconds;
        hips = actor.isHuman ? actor.GetBoneTransform(HumanBodyBones.Hips) : null;
        if (hips == null) { elapsed = duration; return; }
        hipsPosition = hips.position;
        hipsRotation = hips.rotation;
        for (int index = 0; index < (int)HumanBodyBones.LastBone; index++)
        {
            Transform bone = actor.GetBoneTransform((HumanBodyBones)index);
            if (bone == null) continue;
            bones.Add(bone);
            from.Add(bone.localRotation);
            animated.Add(bone.localRotation);
        }
    }

    // Undo last frame's blend, so a paused animator cannot feed it back into itself.
    public void Restore()
    {
        if (!applied || hips == null) return;
        for (int index = 0; index < bones.Count; index++) bones[index].localRotation = animated[index];
        hips.localPosition = animatedHips;
        applied = false;
    }

    public void Apply(float deltaTime)
    {
        if (Done || hips == null) return;
        // Starting a new animation often costs a slow frame. It must not use up the blend, or the body snaps across.
        elapsed += Mathf.Min(deltaTime, duration * 0.2f);
        if (Done) return;
        float weight = 1f - Mathf.SmoothStep(0f, 1f, elapsed / duration);
        for (int index = 0; index < bones.Count; index++) animated[index] = bones[index].localRotation;
        animatedHips = hips.localPosition;
        Vector3 position = hips.position;
        Quaternion rotation = hips.rotation;
        for (int index = 0; index < bones.Count; index++)
            if (bones[index] != hips)
                bones[index].localRotation = Quaternion.Slerp(animated[index], from[index], weight);
        hips.SetPositionAndRotation(Vector3.Lerp(position, hipsPosition, weight), Quaternion.Slerp(rotation, hipsRotation, weight));
        applied = true;
    }
}
