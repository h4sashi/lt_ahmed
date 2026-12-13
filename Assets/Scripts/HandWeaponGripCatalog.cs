using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Lt Ahmed/Hand Weapon Grips")]
public sealed class HandWeaponGripCatalog : ScriptableObject
{
    public const string ResourcePath = "HandWeaponGrips";

    [Serializable]
    public sealed class Grip
    {
        public string weaponName;
        public Mesh mesh;
        [Tooltip("Centre of the handle, in the mesh's local coordinates.")]
        public Vector3 handle;
        public Vector3 bladeDirection;
        public Vector3 bladeNormal;
    }

    [Tooltip("Reference knife handle position in anatomical palm space, divided by palm length.")]
    public Vector3 palmOffset;
    public Quaternion palmRotation = Quaternion.identity;
    public Grip[] grips = Array.Empty<Grip>();
}
