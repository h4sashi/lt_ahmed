using UnityEngine;
using UnityEngine.Rendering;

namespace LtAhmed.Missions
{
    // Large scenery between the gameplay camera and the player drops to a low outline.
    // Only drawing changes: shadows, colliders, navigation and guard sight stay as authored.
    [DefaultExecutionOrder(120)]
    public sealed class MissionOccluders : MonoBehaviour
    {
        [System.Serializable] public sealed class Entry
        {
            public Transform space;
            [Tooltip("Solid volume in the local space of the object above.")]
            public Bounds volume;
            [Tooltip("Optional tighter boxes inside the volume, for shapes that do not fill it. Empty: the whole volume counts.")]
            public Bounds[] parts = System.Array.Empty<Bounds>();
            public Renderer[] shell = System.Array.Empty<Renderer>();
            public GameObject outline;
            [System.NonSerialized] public ShadowCastingMode[] shadows;
            [System.NonSerialized] public bool open;
            [System.NonSerialized] public float changed;
        }
        public MissionFlowController flow;
        public Transform player;
        [Tooltip("Optional second person who must stay visible too.")]
        public Transform companion;
        public Entry[] entries = System.Array.Empty<Entry>();
        public int OpenCount { get { int n = 0; foreach (var e in entries) if (e.open) n++; return n; } }
        void Start()
        {
            foreach (var e in entries)
            {
                e.shadows = new ShadowCastingMode[e.shell.Length];
                for (int i = 0; i < e.shell.Length; i++) if (e.shell[i] != null) e.shadows[i] = e.shell[i].shadowCastingMode;
                if (e.outline != null) e.outline.SetActive(false);
            }
        }
        void LateUpdate()
        {
            var view = Camera.main;
            bool playing = view != null && player != null && flow != null && flow.manager != null && !flow.manager.CinematicBlocksGameplay;
            foreach (var e in entries)
            {
                if (e.space == null || e.shadows == null) continue;
                bool hidden = playing && (Blocks(e, view.transform.position, player.position + Vector3.up * .8f) || Blocks(e, view.transform.position, player.position + Vector3.up * 2.6f)
                    || companion != null && (Blocks(e, view.transform.position, companion.position + Vector3.up * .8f) || Blocks(e, view.transform.position, companion.position + Vector3.up * 2.2f)));
                // Open at once, close after a moment, so walking along an edge does not flicker.
                if (hidden) { e.changed = Time.unscaledTime; if (!e.open) Present(e, true); }
                else if (e.open && (!playing || Time.unscaledTime - e.changed > .3f)) Present(e, false);
            }
        }
        public static bool Blocks(Entry e, Vector3 from, Vector3 to)
        {
            Vector3 a = e.space.InverseTransformPoint(from), b = e.space.InverseTransformPoint(to);
            if (!Meets(e.volume, a, b)) return false;
            if (e.parts == null || e.parts.Length == 0) return true;
            foreach (var part in e.parts) if (Meets(part, a, b)) return true;
            return false;
        }
        static bool Meets(Bounds box, Vector3 a, Vector3 b)
        {
            if (box.Contains(b)) return true;
            Vector3 d = b - a;
            return box.IntersectRay(new Ray(a, d), out float hit) && hit < d.magnitude;
        }
        static void Present(Entry e, bool open)
        {
            e.open = open;
            for (int i = 0; i < e.shell.Length; i++)
            {
                if (e.shell[i] == null) continue;
                // Scenery that never cast a shadow must not start casting one while hidden.
                if (e.shadows[i] == ShadowCastingMode.Off) e.shell[i].forceRenderingOff = open;
                else e.shell[i].shadowCastingMode = open ? ShadowCastingMode.ShadowsOnly : e.shadows[i];
            }
            if (e.outline != null) e.outline.SetActive(open);
        }
    }
}
