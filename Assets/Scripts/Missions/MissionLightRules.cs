using UnityEngine;

namespace LtAhmed.Missions
{
    // Switches light and dark on for one mission. A scene without it plays as it always did.
    [DefaultExecutionOrder(-90)]
    public sealed class MissionLightRules : MonoBehaviour
    {
        public PlayerScript player;
        public LightZone[] zones = System.Array.Empty<LightZone>();
        [Tooltip("Share of a guard's sight that is left while the player stands in the dark."), Range(.1f, 1)] public float darkSight = .5f;
        [Tooltip("Seconds a cone needs to shrink or grow.")] public float change = .25f;
        void OnEnable() { if (player == null) return; if (!player.TryGetComponent(out PlayerVisibility seen)) seen = player.gameObject.AddComponent<PlayerVisibility>(); seen.rules = this; }
        void OnDisable() { if (player != null && player.TryGetComponent(out PlayerVisibility seen) && seen.rules == this) seen.rules = null; }
        public bool Lit(Vector3 at) { foreach (var z in zones) if (z != null && z.Lights(at)) return true; return false; }
    }
}
