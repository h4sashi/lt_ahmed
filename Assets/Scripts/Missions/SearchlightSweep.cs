using System.Linq;
using UnityEngine;

namespace LtAhmed.Missions
{
    // A light that stands in one place and follows one fixed path over the ground, so the path can be learned.
    // Whatever stands between the lamp and the ground throws a real shadow into the patch. Being touched is not being seen: two guards come to look, no more.
    [DefaultExecutionOrder(-95)]
    public sealed class SearchlightSweep : MonoBehaviour
    {
        public MissionFlowController flow; public GuardLookouts lookouts; public LightZone zone;
        [Tooltip("Where the light really comes from.")] public Transform lamp; public LayerMask blocks = 1;
        [Tooltip("One fixed loop on the ground.")] public Vector3[] points = System.Array.Empty<Vector3>();
        public float pause = 3f, speed = 9.6f, radius = 4.7f, firstWait = 10f, touchSeconds = .6f, stay = 6f, rest = 2f;
        [Header("Looks")]
        public Transform beam, head; public MeshFilter patch; public Light spot; public float spotHeight = 13f; public Renderer[] tinted = System.Array.Empty<Renderer>(); public GameObject[] shown = System.Array.Empty<GameObject>();
        public Color white = Color.white, red = Color.red;
        public bool On { get; private set; }
        public bool Red => redLeft > 0;
        public int Touches { get; private set; }
        public Vector3 At { get; private set; }
        public int Next { get; private set; }
        // Share of the patch that reaches the ground.
        public float Open { get; private set; }
        float wait, touched, redLeft, quiet, power, shade; Mesh mesh; Vector3[] spots; Color[] colours; MaterialPropertyBlock block; Vector3 drawn = Vector3.one * 999;
        const int Rings = 5, Sides = 32;

        void Awake()
        {
            block = new MaterialPropertyBlock(); power = spot != null ? spot.intensity : 0; if (points.Length > 0) At = points[0];
            mesh = new Mesh { name = "Patch of light" }; mesh.MarkDynamic(); spots = new Vector3[1 + Rings * Sides]; colours = new Color[spots.Length]; var uv = new Vector2[spots.Length]; var tris = new System.Collections.Generic.List<int>(); uv[0] = Vector2.one * .5f;
            for (int r = 0; r < Rings; r++) for (int s = 0; s < Sides; s++)
            {
                float a = s * 2 * Mathf.PI / Sides, k = (r + 1f) / Rings; int i = 1 + r * Sides + s, side = 1 + r * Sides + (s + 1) % Sides; spots[i] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * k * radius; uv[i] = Vector2.one * .5f + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * k * .5f;
                if (r == 0) tris.AddRange(new[] { 0, i, side }); else tris.AddRange(new[] { i - Sides, i, side, i - Sides, side, side - Sides });
            }
            mesh.vertices = spots; mesh.uv = uv; mesh.colors = colours; mesh.SetTriangles(tris, 0); mesh.bounds = new Bounds(Vector3.zero, new Vector3(radius * 2, 2, radius * 2)); if (patch != null) patch.sharedMesh = mesh; Show(false);
        }
        void Show(bool on) { On = on; if (zone != null) zone.on = on; foreach (var g in shown) if (g != null) g.SetActive(on); if (spot != null) spot.enabled = on; }
        public void Switch(bool on) { if (On == on) return; Show(on); if (!on) return; At = points[0]; Next = 0; wait = firstWait; touched = redLeft = quiet = 0; drawn = Vector3.one * 999; Draw(); }
        // For a cutscene: the light looks at this place and nothing else happens.
        public void Aim(Vector3 at) { At = at; Draw(); }
        void Update()
        {
            if (!On || flow == null || !flow.CanAct) return; float dt = Time.deltaTime; var player = flow.player.transform.position;
            if (redLeft > 0) { redLeft -= dt; if (redLeft <= 0) quiet = rest; }
            else
            {
                if (wait > 0) { wait -= dt; if (wait <= 0) Next = (Next + 1) % points.Length; }
                else { At = Vector3.MoveTowards(At, points[Next], speed * dt); if ((At - points[Next]).sqrMagnitude < .001f) wait = pause; }
                quiet -= dt; touched = quiet <= 0 && zone.Lights(player) ? touched + dt : 0; if (touched >= touchSeconds) Touch(player);
            }
            Draw();
        }
        void Touch(Vector3 player)
        {
            Touches++; touched = 0; redLeft = stay; player.y = 0; var near = lookouts.guards.Where(g => g != null && !g.isDead && g.gameObject.activeInHierarchy).Select(g => Vector3.Distance(g.transform.position, player)).OrderBy(d => d).ToArray();
            if (near.Length > 0) Sounds.MakeSound(new Sound(player, near[Mathf.Min(1, near.Length - 1)] + .3f, Sound.SoundType.Interesting, 0, 4f));
        }
        void Draw()
        {
            if (zone != null) zone.transform.position = new Vector3(At.x, 0, At.z); shade -= Time.unscaledDeltaTime;
            if (patch != null)
            {
                patch.transform.position = new Vector3(At.x, .085f, At.z);
                if (shade <= 0 && (drawn - At).sqrMagnitude > .0004f)
                {
                    shade = .05f; drawn = At; float open = 0; for (int i = 0; i < spots.Length; i++) { bool lit = !Physics.Linecast(lamp.position, new Vector3(At.x + spots[i].x, .25f, At.z + spots[i].z), blocks, QueryTriggerInteraction.Ignore); colours[i] = new Color(1, 1, 1, lit ? 1 : 0); if (lit) open++; }
                    mesh.colors = colours; Open = open / spots.Length;
                }
            }
            var to = new Vector3(At.x, .1f, At.z); if (beam != null) { var d = lamp.position - to; beam.position = to; beam.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized); beam.localScale = new Vector3(radius, d.magnitude, radius); }
            if (head != null) head.rotation = Quaternion.LookRotation(to - head.position);
            var c = Red ? red : white; block.SetColor("_BaseColor", c); foreach (var r in tinted) if (r != null) r.SetPropertyBlock(block);
            if (spot != null) { spot.transform.position = to + Vector3.up * spotHeight; spot.color = new Color(c.r, c.g, c.b); spot.intensity = power * Mathf.Clamp01(Open * 1.4f); }
        }
    }
}
