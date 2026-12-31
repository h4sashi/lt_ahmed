using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Opt-in. Shows the way to the next step: a mark over it with the distance, which waits at the edge of the screen while the step is out of view,
    // and arrows on the ground that follow the streets. MissionFlowController keeps every decision.
    [DefaultExecutionOrder(95)]
    public sealed class MissionGuide : MonoBehaviour
    {
        public MissionFlowController flow; public Canvas canvas; public RectTransform mark, pointer; public TMP_Text distance;
        [Tooltip("Lie on the ground, one behind the other, on the way to the step.")] public Transform[] arrows = System.Array.Empty<Transform>(); public float firstArrow = 2.4f, spacing = 2.1f, height = 3.4f, ground = .1f;
        [Tooltip("Part of the screen the mark stays in, so that it never covers the heading or the buttons.")] public Rect inside = new Rect(.13f, .24f, .70f, .52f);
        [Tooltip("A step the site decides itself has its place in the air. The guide leads here instead.")] public string crossingId; public Transform crossing;
        public bool Showing { get; private set; }
        public Vector3 Target { get; private set; }
        NavMeshPath path; float next; Vector3[] corners = System.Array.Empty<Vector3>();

        void Awake() { path = new NavMeshPath(); Hide(); }
        void Hide() { Showing = false; if (canvas != null && canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false); foreach (var a in arrows) if (a.gameObject.activeSelf) a.gameObject.SetActive(false); }
        bool Find(out Vector3 at)
        {
            at = default; var here = flow.player.transform.position; float best = float.MaxValue;
            foreach (var s in flow.stages) { if (!s.required || s.destination == null || flow.State(s.objectiveId) != ObjectiveState.Active) continue; var p = s.objectiveId == crossingId && crossing != null ? crossing.position : s.destination.position; p.y = 0; float d = Flat(p, here); if (d < best) { best = d; at = p; } }
            if (best < float.MaxValue) return true; if (flow.extraction == null || !flow.extraction.Available || flow.ExtractionReached) return false; at = flow.extraction.transform.position; at.y = 0; return true;
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        void LateUpdate()
        {
            var cam = Camera.main; if (flow == null || !flow.Initialized || !flow.CanAct || cam == null || !Find(out var at)) { Hide(); return; }
            Showing = true; Target = at; if (!canvas.gameObject.activeSelf) canvas.gameObject.SetActive(true); var here = flow.player.transform.position; float far = Flat(here, at); string text = Mathf.RoundToInt(far) + " m"; if (distance.text != text) distance.text = text;
            // Over the step while it is in view, else at the edge, on the side where it lies.
            var v = cam.WorldToViewportPoint(at + Vector3.up * height); bool seen = v.z > 0 && inside.Contains(new Vector2(v.x, v.y)); Vector2 place = v; float turn = 180;
            if (!seen) { var to = Quaternion.Euler(0, -cam.transform.eulerAngles.y, 0) * (at - here); var d = new Vector2(to.x, to.z).normalized; float k = Mathf.Min(inside.width / 2 / Mathf.Max(.001f, Mathf.Abs(d.x)), inside.height / 2 / Mathf.Max(.001f, Mathf.Abs(d.y))); place = inside.center + d * k; turn = -Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }
            mark.anchorMin = mark.anchorMax = place; pointer.localRotation = Quaternion.Euler(0, 0, turn); mark.localScale = Vector3.one * (1 + .06f * Mathf.Sin(Time.unscaledTime * 4));
            if (Time.time >= next) { next = Time.time + .35f; corners = NavMesh.SamplePosition(here, out var a, 2, NavMesh.AllAreas) && NavMesh.SamplePosition(at, out var b, 3, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) ? path.corners : System.Array.Empty<Vector3>(); }
            Lay(here);
        }
        // They move forward a little all the time, and end before the step itself.
        void Lay(Vector3 here)
        {
            int n = 0; float run = Mathf.Repeat(Time.time * 1.6f, spacing), want = firstArrow + run, gone = 0; float reach = firstArrow + spacing * arrows.Length;
            for (int i = 1; i < corners.Length && n < arrows.Length; i++)
            {
                var from = i == 1 ? here : corners[i - 1]; var to = corners[i]; from.y = to.y = 0; float part = Vector3.Distance(from, to); if (part < .01f) continue; bool last = i == corners.Length - 1;
                while (n < arrows.Length && want <= gone + part - (last ? 1.2f : 0)) { var a = arrows[n++]; var p = Vector3.Lerp(from, to, (want - gone) / part); p.y = ground; a.SetPositionAndRotation(p, Quaternion.LookRotation(to - from)); float edge = Mathf.Clamp01(Mathf.Min((want - firstArrow) / spacing, (reach - want) / (spacing * 2))); a.localScale = new Vector3(.62f, 1, .62f) * Mathf.Lerp(.35f, 1, edge); if (!a.gameObject.activeSelf) a.gameObject.SetActive(true); want += spacing; }
                gone += part;
            }
            for (; n < arrows.Length; n++) if (arrows[n].gameObject.activeSelf) arrows[n].gameObject.SetActive(false);
        }
        void OnDisable() => Hide();
    }
}
