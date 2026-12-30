using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // One wall switch for one whole room. The player can only turn the light off; a guard comes, looks round and turns it on again.
    [DefaultExecutionOrder(78)]
    public sealed class RoomLightSwitch : MonoBehaviour
    {
        public string room; public LightZone zone; [Tooltip("Where one stands to use it.")] public Transform at; public GuardLookouts lookouts; public MissionFlowController flow;
        [Tooltip("What the room looks like: every material that belongs to it, and the same material in the dark.")] public Renderer[] things = System.Array.Empty<Renderer>(); public Material[] lit = System.Array.Empty<Material>(), dark = System.Array.Empty<Material>();
        [Tooltip("Glowing panels and pools that go out.")] public GameObject[] glows = System.Array.Empty<GameObject>(); public Renderer lamp; public Material lampOn, lampOff;
        public float reach = 2.8f, noise = 8f, looksFor = 3f, about = 20f;
        public bool On { get; private set; } = true;
        public int Used { get; private set; }
        public int TurnedBack { get; private set; }
        public float DarkFor { get; private set; }
        public NPCController Walker { get; private set; }
        Material[][] bright, dim; float send, looked, lost; AudioSource click; System.Collections.Generic.HashSet<NPCController> locals;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }

        void Awake()
        {
            bright = things.Select(r => r.sharedMaterials).ToArray(); dim = bright.Select(ms => ms.Select(m => { int i = System.Array.IndexOf(lit, m); return i < 0 ? m : dark[i]; }).ToArray()).ToArray();
            click = gameObject.AddComponent<AudioSource>(); click.playOnAwake = false; click.spatialBlend = .7f; click.maxDistance = 30; click.rolloffMode = AudioRolloffMode.Linear;
            const int rate = 22050; var d = new float[rate / 12]; var dice = new System.Random(16); for (int i = 0; i < d.Length; i++) { float t = i / (float)rate; d[i] = ((float)dice.NextDouble() * 2 - 1) * Mathf.Exp(-t * 160) * .7f + Mathf.Sin(t * 2 * Mathf.PI * 900) * Mathf.Exp(-t * 90) * .3f; } click.clip = AudioClip.Create("Switch", d.Length, 1, rate, false); click.clip.SetData(d, 0);
        }
        public bool Offered(Vector3 here) => On && Flat(here, at.position) <= reach;
        public void TurnOff()
        {
            if (!On) return; On = false; Used++; DarkFor = 0; looked = lost = 0; Walker = null; Show();
            Sounds.MakeSound(new Sound(at.position, noise, Sound.SoundType.Interesting, 0, looksFor)); Choose();
        }
        void TurnOn() { On = true; TurnedBack++; Walker = null; Show(); }
        void Show()
        {
            zone.on = On; for (int i = 0; i < things.Length; i++) if (things[i] != null) things[i].sharedMaterials = On ? bright[i] : dim[i];
            foreach (var g in glows) if (g != null) g.SetActive(On); if (lamp != null) lamp.sharedMaterial = On ? lampOn : lampOff; click.Play();
        }
        // Does his way lead through this room?
        bool Crosses(NPCController g) { var w = g.waypoints; for (int i = 0; i < w.Length; i++) for (int k = 0; k < 8; k++) if (w[i] != null && w[(i + 1) % w.Length] != null && Covers(Vector3.Lerp(w[i].transform.position, w[(i + 1) % w.Length].transform.position, k / 8f))) return true; return false; }
        bool Covers(Vector3 p) { bool was = zone.on; zone.on = true; bool yes = zone.Lights(p); zone.on = was; return yes; }
        static bool Able(NPCController g) => g != null && !g.isDead && !g.IsBeingExecuted && g.gameObject.activeInHierarchy && g.enabled;
        static bool Free(NPCController g) => Able(g) && !g.SeesPlayer && (g.enemyState == EnemyState.Patrol || g.enemyState == EnemyState.Idle || g.enemyState == EnemyState.ReturningToPatrol);
        static float Way(NPCController g, Vector3 to) { var p = new NavMeshPath(); if (!NavMesh.CalculatePath(g.transform.position, to, NavMesh.AllAreas, p) || p.status != NavMeshPathStatus.PathComplete) return 999; float n = 0; for (int i = 1; i < p.corners.Length; i++) n += Vector3.Distance(p.corners[i - 1], p.corners[i]); return n; }
        // The nearest of those who walk through the room. If nobody is left who does, the nearest of all who can get there.
        void Choose()
        {
            locals ??= new System.Collections.Generic.HashSet<NPCController>(lookouts.guards.Where(g => g != null && Crosses(g)));
            Walker = lookouts.guards.Where(g => Able(g) && locals.Contains(g)).OrderBy(g => Way(g, at.position)).FirstOrDefault();
            if (Walker == null || Way(Walker, at.position) > 900) Walker = lookouts.guards.Where(Able).Where(g => Way(g, at.position) < 900).OrderBy(g => Way(g, at.position)).FirstOrDefault();
            // The whole thing takes about twenty seconds: somebody who is near takes his time first.
            if (Walker != null) send = Mathf.Clamp(about - looksFor - Way(Walker, at.position) / 2f - DarkFor, 1.2f, about * .6f); looked = lost = 0;
        }
        void Update()
        {
            if (On || flow == null || !flow.CanAct) return; DarkFor += Time.deltaTime; if (!Able(Walker)) { Choose(); return; }
            // He may already be on his way because he heard the click.
            if (Flat(Walker.transform.position, at.position) < 2.6f && !Walker.SeesPlayer) { looked += Time.deltaTime; if (looked >= looksFor) TurnOn(); else if (Free(Walker) && send <= 0 && looked < .1f) Go(); return; }
            Hurry(); looked = 0; if (send > 0) { send -= Time.deltaTime; if (send <= 0) Go(); return; }
            lost = Free(Walker) ? lost + Time.deltaTime : 0; if (lost > 2) { lost = 0; Go(); }
        }
        // From the far end of a large room he runs until he can walk the rest in time.
        void Hurry()
        {
            if (Walker.enemyState != EnemyState.SoundDetected || !Walker.TryGetComponent(out NavMeshAgent a) || !a.enabled || !a.isOnNavMesh || a.pathPending) return;
            float left = a.remainingDistance; if (float.IsInfinity(left)) left = Way(Walker, at.position); bool run = left > 7 && left / 2f > about - looksFor - DarkFor; float speed = run ? Walker.chaseSpeed : 2; if (Mathf.Abs(a.speed - speed) < .01f) return;
            a.speed = speed; Walker.GetComponentInChildren<Animator>().SetFloat("Speed", run ? .67f : .34f);
        }
        void Go() { if (Free(Walker)) Walker.RespondToSound(new Sound(at.position, 1, Sound.SoundType.Interesting, 0, looksFor + 1.2f)); }
    }
}
