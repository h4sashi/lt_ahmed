using UnityEngine;

namespace LtAhmed.SecondaryMotion
{
    [CreateAssetMenu(menuName = "Lt Ahmed/Secondary Motion/Physics Profile")]
    public sealed class SpringBoneProfile : ScriptableObject
    {
        [Tooltip("Spring acceleration toward the authored pose, in 1/seconds squared.")]
        [Min(0)] public float stiffness = 100f;
        [Tooltip("Velocity decay per second. Higher values settle faster.")]
        [Min(0)] public float damping = 8f;
        [Tooltip("0 follows the anchor rigidly; 1 retains world-space momentum on movement and turns.")]
        [Range(0, 1)] public float inertia = .8f;
        [Tooltip("World-space acceleration, in metres/second squared.")]
        public Vector3 gravity = new Vector3(0, -2f, 0);
        [Range(0, 180)] public float maxAngle = 35f;
        [Tooltip("Collision thickness in character-root local units.")]
        [Min(0)] public float radius = .015f;
    }
}
