using System.Linq;
using UnityEngine;

namespace LtAhmed.Missions
{
    // A car that drives up and down one road and turns round at each end. Standing in its headlights calls guards. It never shoots and cannot be attacked.
    [DefaultExecutionOrder(-95)]
    public sealed class ArmouredCar : MonoBehaviour
    {
        public MissionFlowController flow; public GuardLookouts lookouts;
        [Tooltip("Fixed to the front. The guards see their full distance in it, and it is what notices the player.")] public LightZone zone;
        [Tooltip("The two ends of the road.")] public Vector3 from, to;
        public float speed = 6f, turnSeconds = 3.5f, touchSeconds = .8f, stay = 6f, rest = 3f;
        public Transform[] wheels = System.Array.Empty<Transform>(); public float wheelRadius = .9f;
        [Tooltip("How many guards come to look when it calls.")] public int callers = 2;
        public Light spot; public Transform[] glows = System.Array.Empty<Transform>();
        [Header("Sound")] public float heardFrom = 50f, volume = .75f;
        public int Calls { get; private set; }
        public bool Stopped => halt > 0;
        /// <summary>Set by a cutscene that drives the car itself.</summary>
        public bool Staged { get; set; }
        /// <summary>True on the way from the first end to the second.</summary>
        public bool Outward { get; private set; } = true;
        public float Along { get; private set; }
        float Whole => Vector3.Distance(from, to);
        float turning = -1, touched, halt, quiet, blocked; AudioSource engine; readonly Collider[] near = new Collider[12];

        void Awake()
        {
            engine = gameObject.AddComponent<AudioSource>(); engine.loop = true; engine.playOnAwake = false; engine.spatialBlend = 1; engine.rolloffMode = AudioRolloffMode.Linear; engine.minDistance = 6; engine.maxDistance = heardFrom; engine.dopplerLevel = 0; engine.volume = volume;
            const int rate = 22050, n = rate * 2; var dice = new System.Random(15); var data = new float[n]; float low = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)rate; low += ((float)dice.NextDouble() * 2 - 1 - low) * .08f; float beat = .75f + .25f * Mathf.Sin(2 * Mathf.PI * 14 * t); data[i] = Mathf.Clamp((Mathf.Sin(2 * Mathf.PI * 42 * t) * .4f + Mathf.Sin(2 * Mathf.PI * 84 * t) * .22f + Mathf.Sin(2 * Mathf.PI * 126 * t) * .1f) * beat + low * .8f, -1, 1); }
            engine.clip = AudioClip.Create("Diesel engine", n, 1, rate, false); engine.clip.SetData(data, 0);
            Along = 0; Set();
        }
        /// <summary>Puts the car at a place on its road, driving towards one end.</summary>
        public void Place(float along, bool outward) { Along = Mathf.Clamp(along, 0, Whole); Outward = outward; turning = -1; halt = touched = blocked = 0; Set(); }
        void Set() { var d = (to - from).normalized * (Outward ? 1 : -1); float yaw = Quaternion.LookRotation(d).eulerAngles.y; if (turning >= 0) yaw += 180 * Mathf.SmoothStep(0, 1, turning / turnSeconds); transform.SetPositionAndRotation(from + (to - from).normalized * Along, Quaternion.Euler(0, yaw, 0)); }
        bool SomebodyAhead()
        {
            int n = Physics.OverlapBoxNonAlloc(transform.position + transform.forward * 7.2f + Vector3.up * 1.4f, new Vector3(2, 1.2f, 1.7f), near, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (near[i].GetComponentInParent<PlayerScript>() != null || near[i].GetComponentInParent<NPCController>() is NPCController g && !g.isDead || near[i].GetComponentInParent<TownLife>() != null) return true; return false;
        }
        void Update()
        {
            bool sound = Time.timeScale > 0 && flow != null && flow.manager != null && !flow.manager.MissionEnded; if (engine.isPlaying != sound) { if (sound) engine.Play(); else engine.Pause(); }
            engine.pitch = Mathf.MoveTowards(engine.pitch, Stopped || turning >= 0 ? .8f : 1.05f, Time.deltaTime * .5f);
            if (Staged || flow == null || !flow.CanAct) return; float dt = Time.deltaTime; var player = flow.player.transform.position;
            quiet -= dt; touched = halt <= 0 && quiet <= 0 && zone.Lights(player) ? touched + dt : 0; if (touched >= touchSeconds) Call(player);
            if (halt > 0) { halt -= dt; if (halt <= 0) quiet = rest; return; }
            if (turning >= 0) { turning += dt; if (turning >= turnSeconds) { turning = -1; Outward = !Outward; } Set(); return; }
            if (blocked > 0) { blocked -= dt; return; }
            if (SomebodyAhead()) { blocked = .4f; return; }
            Drive(speed * dt); if (Outward ? Along >= Whole : Along <= 0) turning = 0;
        }
        public void Drive(float step) { Along = Mathf.Clamp(Along + (Outward ? step : -step), 0, Whole); Set(); foreach (var w in wheels) if (w != null) w.Rotate(step / wheelRadius * Mathf.Rad2Deg, 0, 0, Space.Self); }
        // The two nearest guards come to look, and nothing else happens.
        void Call(Vector3 player)
        {
            Calls++; touched = 0; halt = stay; player.y = 0; var d = lookouts.guards.Where(g => g != null && !g.isDead && g.gameObject.activeInHierarchy).Select(g => Vector3.Distance(g.transform.position, player)).OrderBy(q => q).ToArray();
            if (d.Length > 0) Sounds.MakeSound(new Sound(player, d[Mathf.Min(callers - 1, d.Length - 1)] + .3f, Sound.SoundType.Interesting, 0, 4f));
        }
        void LateUpdate() { var cam = Camera.main; if (cam != null) foreach (var g in glows) if (g != null) g.rotation = Quaternion.LookRotation(g.position - cam.transform.position); }
    }
}
