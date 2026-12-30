using UnityEngine;

namespace LtAhmed.Missions
{
    // How far guards can see the player just now, as a share of their full sight: 1 in the light, less in the dark.
    [DefaultExecutionOrder(-80), DisallowMultipleComponent]
    public sealed class PlayerVisibility : MonoBehaviour
    {
        static PlayerVisibility current;
        [System.NonSerialized] public MissionLightRules rules;
        float share = 1;
        public float SightFactor => rules == null || rules.zones.Length == 0 ? 1 : share;
        public bool Lit { get; private set; } = true;
        public static float Factor => current != null ? current.SightFactor : 1;
        public static bool Ruled => current != null && current.rules != null && current.rules.zones.Length > 0;
        public static float ChangeSeconds => current != null && current.rules != null ? current.rules.change : .25f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => current = null;
        void OnEnable() => current = this;
        void OnDisable() { if (current == this) current = null; }
        void Update()
        {
            if (rules == null || rules.zones.Length == 0) { share = 1; Lit = true; return; }
            Lit = rules.Lit(transform.position); float to = Lit ? 1 : rules.darkSight;
            share = Mathf.MoveTowards(share, to, (1 - rules.darkSight) * Time.deltaTime / Mathf.Max(.01f, rules.change));
        }
    }
}
