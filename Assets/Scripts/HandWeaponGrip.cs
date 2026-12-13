using UnityEngine;

// A rigid hand attachment also follows the final wrist pose produced by
// TakedownContact. No competing Update/LateUpdate rotation or animation sampling.
public static class HandWeaponGrip
{
    public static bool TryGetPalm(Animator animator, out Transform hand, out Quaternion rotation, out float length)
    {
        hand = null;
        rotation = Quaternion.identity;
        length = 0f;
        if (animator == null || !animator.isHuman) return false;
        hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        Transform middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        Transform index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        Transform little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if (hand == null || middle == null || index == null || little == null) return false;
        Vector3 forward = middle.position - hand.position;
        Vector3 across = Vector3.ProjectOnPlane(index.position - little.position, forward);
        length = forward.magnitude;
        if (length < .00001f || across.sqrMagnitude < .00000001f) return false;
        rotation = Quaternion.LookRotation(forward, across);
        return true;
    }

    public static bool TryFind(Transform weapon, HandWeaponGripCatalog catalog,
        out MeshFilter geometry, out HandWeaponGripCatalog.Grip grip)
    {
        geometry = null;
        grip = null;
        if (weapon == null || catalog == null) return false;
        foreach (var mesh in weapon.GetComponentsInChildren<MeshFilter>(true))
            foreach (var candidate in catalog.grips)
                if (candidate != null && candidate.mesh != null && candidate.mesh == mesh.sharedMesh)
                {
                    geometry = mesh;
                    grip = candidate;
                    return true;
                }
        return false;
    }

    public static bool Attach(Transform weapon, Animator animator, HandWeaponGripCatalog catalog)
    {
        if (!TryFind(weapon, catalog, out var geometry, out var grip) ||
            !TryGetPalm(animator, out var hand, out var palm, out float length)) return false;

        // Mesh pivots and imported units vary independently of the character rig.
        // Cache geometry in weapon-root space before changing its parent.
        Vector3 handle = weapon.InverseTransformPoint(geometry.transform.TransformPoint(grip.handle));
        Vector3 forward = weapon.InverseTransformVector(geometry.transform.TransformVector(grip.bladeDirection));
        Vector3 normal = weapon.InverseTransformVector(geometry.transform.TransformVector(grip.bladeNormal));
        Vector3 size = weapon.lossyScale;
        weapon.SetParent(hand, false);
        Vector3 handScale = hand.lossyScale;
        weapon.localScale = new Vector3(size.x / handScale.x, size.y / handScale.y, size.z / handScale.z);

        // Use anatomical palm axes rather than copying another avatar's wrist
        // axes. This also handles the centimetre skeletons in Kenji and Kairo.
        Quaternion shape = Quaternion.LookRotation(Vector3.Scale(forward, size), Vector3.Scale(normal, size));
        weapon.rotation = palm * catalog.palmRotation * Quaternion.Inverse(shape);
        Vector3 centre = hand.position + palm * (catalog.palmOffset * length);
        weapon.position = centre - weapon.TransformVector(handle);
        return true;
    }
}
