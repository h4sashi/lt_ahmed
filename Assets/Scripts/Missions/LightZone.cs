using UnityEngine;

namespace LtAhmed.Missions
{
    // A pool of light on the ground, as large as it looks. Its trigger only gives the shape: nothing waits for physics events.
    [RequireComponent(typeof(Collider))]
    public sealed class LightZone : MonoBehaviour
    {
        [Tooltip("Off: the lamp of this pool has been switched off.")] public bool on = true;
        [Tooltip("Optional: the light comes from here, and whatever stands between is a shadow. Empty: the whole pool is lit.")] public Transform lamp; public LayerMask blocks;
        Collider shape;
        void Awake() { shape = GetComponent<Collider>(); shape.isTrigger = true; }
        public bool Lights(Vector3 at) => Covers(at) && (lamp == null || !Physics.Linecast(lamp.position, new Vector3(at.x, transform.position.y + 1.2f, at.z), blocks, QueryTriggerInteraction.Ignore));
        // Height does not matter: a pool lies on the ground and everybody walks on it.
        bool Covers(Vector3 at)
        {
            if (!on || !isActiveAndEnabled) return false; if (shape == null) shape = GetComponent<Collider>();
            var p = transform.InverseTransformPoint(new Vector3(at.x, transform.position.y, at.z));
            if (shape is SphereCollider s) { p -= s.center; return p.x * p.x + p.z * p.z <= s.radius * s.radius; }
            if (shape is BoxCollider b) { p -= b.center; return Mathf.Abs(p.x) <= b.size.x * .5f && Mathf.Abs(p.z) <= b.size.z * .5f; }
            return false;
        }
    }
}
