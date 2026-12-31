using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // The army vehicles that search the empty town for the player, and what changes around a finished task.
    // MissionFlowController decides every task. Nothing here can fail the mission, be attacked, or call a guard.
    [DefaultExecutionOrder(83)]
    public sealed class TownLife : MonoBehaviour
    {
        public const string Valve = "water-valve", ToolBox = "tool-box", FuseBox = "fuse-box", AlarmBox = "alarm-box", Can = "fuel-can", Generator = "generator", Tickets = "food-tickets", Register = "school-register";
        [Serializable] public sealed class Car
        {
            public Transform body; public Vector3 from, to; public float along, speed = 6.5f, length = 7, width = 3; public Transform[] wheels = Array.Empty<Transform>(); public float wheelRadius = .55f; [Tooltip("What its headlights reach, exactly as drawn. Standing in it gives the player away.")] public LightZone zone;
            [NonSerialized] public float now, touched, halt, quiet; [NonSerialized] public AudioSource engine; [NonSerialized] public List<Junction> junctions;
            public float Whole => Vector3.Distance(from, to); public Vector3 Way => (to - from).normalized;
        }
        public sealed class Junction { public Vector3 at; public float place, reach; public Crossing crossing; }
        public sealed class Crossing { public Car owner; public bool mainRoad; }
        [Serializable] public sealed class Change { public string stageId; public GameObject[] on = Array.Empty<GameObject>(), off = Array.Empty<GameObject>(); public string who = ""; [TextArea] public string words = ""; }
        [Serializable] public sealed class Load { [Tooltip("In the left hand from the end of the first task to the end of the second.")] public Transform thing; public string from, to; public float drop = .4f; }

        public MissionFlowController flow; public GuardLookouts lookouts; public ArmouredCar patrol; public StreetPeople folk;
        public Car[] cars = Array.Empty<Car>(); public Change[] changes = Array.Empty<Change>(); public Load[] loads = Array.Empty<Load>(); public Transform[] glows = Array.Empty<Transform>();
        [Header("What the player finds")] public Canvas speech; public TMP_Text words;
        [Header("The search")] public float touchSeconds = 1f, stay = 5f, quietSeconds = 6f, hunt = 1.35f, huntSeconds = 15f, grace = 10f;
        /// <summary>How often a vehicle has found the player.</summary>
        public int Calls { get; private set; }
        public bool Hunting => Time.time < alarm;
        float alarm;
        [Tooltip("Off: the traffic stands. Used by checks.")] public bool driving = true;
        /// <summary>How near a car came to somebody in front of it, for checks.</summary>
        public float Nearest { get; private set; } = 99;
        readonly List<(Vector3 at, float size, bool player)> inWay = new List<(Vector3, float, bool)>(); bool[] shown; float until; AudioClip hum;

        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public bool Finished(string id) => Done(id);
        public string Speaking => speech != null && speech.gameObject.activeSelf ? words.text : "";

        void Awake()
        {
            if (speech != null) speech.gameObject.SetActive(false); foreach (var l in loads) l.thing.gameObject.SetActive(false); shown = new bool[changes.Length]; foreach (var c in changes) foreach (var g in c.on) g.SetActive(false);
            const int rate = 22050, n = rate * 2; var dice = new System.Random(31); var data = new float[n]; float low = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)rate; low += ((float)dice.NextDouble() * 2 - 1 - low) * .06f; data[i] = Mathf.Clamp((Mathf.Sin(2 * Mathf.PI * 58 * t) * .28f + Mathf.Sin(2 * Mathf.PI * 116 * t) * .16f + Mathf.Sin(2 * Mathf.PI * 29 * t) * .2f) * (.8f + .2f * Mathf.Sin(2 * Mathf.PI * 9 * t)) + low * .7f, -1, 1); }
            var hum = AudioClip.Create("Car engine", n, 1, rate, false); hum.SetData(data, 0);
            var made = new Dictionary<string, Crossing>();
            foreach (var c in cars)
            {
                c.engine = c.body.gameObject.AddComponent<AudioSource>(); c.engine.clip = hum; c.engine.loop = true; c.engine.playOnAwake = false; c.engine.spatialBlend = 1; c.engine.rolloffMode = AudioRolloffMode.Linear; c.engine.minDistance = 4; c.engine.maxDistance = 30; c.engine.dopplerLevel = 0; c.engine.volume = .42f; c.engine.pitch = .85f + Array.IndexOf(cars, c) % 4 * .12f; c.now = c.speed; c.quiet = grace; Junctions(c, made); Put(c, 0);
            }
            this.hum = hum;
        }
        void Update()
        {
            if (flow == null || flow.manager == null || Time.timeScale <= 0) { foreach (var c in cars) if (c.engine.isPlaying) c.engine.Pause(); return; }
            float dt = Mathf.Min(Time.deltaTime, .1f); if (flow.Initialized) Tasks(); Traffic(dt);
            if (speech != null) { bool on = Time.time < until && flow.CanAct; if (speech.gameObject.activeSelf != on) speech.gameObject.SetActive(on); }
        }

        // ---- Tasks
        bool first = true;
        void Tasks()
        {
            for (int i = 0; i < changes.Length; i++) { var c = changes[i]; if (shown[i] || !Done(c.stageId)) continue; shown[i] = true; foreach (var g in c.off) g.SetActive(false); foreach (var g in c.on) g.SetActive(true); if (c.stageId == Generator && c.on.Length > 0) Run(c.on[0]); if (c.stageId == AlarmBox && patrol != null) patrol.callers = 1; if (!first && c.words != "") Say(c.who, c.words); }
            first = false; Missing();
        }
        void Run(GameObject g) { var s = g.AddComponent<AudioSource>(); s.clip = hum; s.loop = true; s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3; s.maxDistance = 24; s.volume = .4f; s.pitch = 1.25f; s.Play(); }
        // At a place whose turn has not come yet, the player is told what to do first instead of finding nothing to press.
        string told = "";
        void Missing()
        {
            if (!flow.CanAct) return; var here = flow.player.transform.position; var s = flow.stages.FirstOrDefault(q => q.required && q.condition == MissionCondition.Interact && flow.State(q.objectiveId) == ObjectiveState.Inactive && Flat(q.destination.position, here) < 3.6f);
            if (s == null) { told = ""; return; } if (told == s.objectiveId) return; var now = flow.stages.FirstOrDefault(q => q.required && flow.State(q.objectiveId) == ObjectiveState.Active); if (now == null) return; told = s.objectiveId; string text = now.presentation.Objectives; Say("NOT YET", "Do this first: " + text.Substring(text.IndexOf('\n') + 1) + ".");
        }
        public void Say(string who, string what) { if (speech == null) return; words.text = "<color=#FFD98A>" + who + "</color>\n" + what; until = Time.time + 4 + what.Length * .055f; }

        // ---- Cars
        static float Along(Car c, Vector3 at) => Vector3.Dot(at - c.from, c.Way);
        // Where two streets meet, one car at a time. On the main road the armoured car goes first, always.
        void Junctions(Car c, Dictionary<string, Crossing> made)
        {
            c.junctions = new List<Junction>(); bool east = Mathf.Abs(c.Way.x) > .5f;
            foreach (var o in cars) { bool other = Mathf.Abs(o.Way.x) > .5f; if (other == east) continue; var at = east ? new Vector3(o.from.x, 0, c.from.z) : new Vector3(c.from.x, 0, o.from.z); Add(at, 3.6f, false); }
            if (!east && patrol != null) Add(new Vector3(c.from.x, 0, patrol.from.z), 6.2f, true); c.junctions.Sort((a, b) => a.place.CompareTo(b.place));
            void Add(Vector3 at, float reach, bool main) { string key = at.ToString("F0"); if (c.junctions.Any(j => j.at.ToString("F0") == key)) return; if (!made.TryGetValue(key, out var x)) made[key] = x = new Crossing { mainRoad = main }; c.junctions.Add(new Junction { at = at, place = Along(c, at), reach = reach, crossing = x }); }
        }
        bool RoadFree(Vector3 at) { if (patrol.Staged || patrol.Stopped) return false; float d = (at.x - patrol.transform.position.x) * (patrol.Outward ? 1 : -1); return d < -11 || d > 52; }
        void Traffic(float dt)
        {
            bool sound = !flow.manager.MissionEnded; inWay.Clear(); inWay.Add((flow.player.transform.position, .5f, flow.CanAct)); foreach (var g in lookouts.guards) if (g != null && g.gameObject.activeInHierarchy) { var at = g.transform.position; inWay.Add((at, .5f, false)); if (!g.isDead && g.TryGetComponent(out NavMeshAgent walk) && walk.enabled) { inWay.Add((at + walk.velocity * .6f, .5f, false)); inWay.Add((at + walk.velocity * 1.2f, .5f, false)); } }
            if (folk != null) foreach (var p in folk.people) if (!p.gone) { var at = p.body.transform.position; inWay.Add((at, .5f, false)); inWay.Add((at + p.agent.velocity * .5f, .5f, false)); inWay.Add((at + p.agent.velocity, .5f, false)); }
            if (!flow.CanAct) { if (Camera.main != null) inWay.Add((Camera.main.transform.position, 1.6f, false)); var cine = flow.manager.missionCinematic; if (cine != null && cine.IsBlockingGameplay && cine.playerActor != null) inWay.Add((cine.playerActor.transform.position, 1, false)); }
            foreach (var c in cars)
            {
                if (sound != c.engine.isPlaying) { if (sound) c.engine.Play(); else c.engine.Pause(); }
                Search(c, dt); float front = c.along + c.length / 2, room = 99; var turn = Quaternion.Inverse(c.body.rotation);
                foreach (var (at, size, player) in inWay) { var q = turn * (at - c.body.position); if (Mathf.Abs(q.x) > c.width / 2 + size + .25f || q.z < 0) continue; float gap = q.z - c.length / 2 - size; if (gap < room) { room = gap; } }
                if (room < 90 && c.now > .4f) Nearest = Mathf.Min(Nearest, room);
                foreach (var o in cars) { if (o == c || (o.from - c.from).sqrMagnitude > .01f) continue; float gap = o.along - c.along; if (gap < 0) gap += c.Whole; gap -= (o.length + c.length) / 2 + 1.5f; if (gap < room) { room = gap; } }
                foreach (var j in c.junctions)
                {
                    float line = j.place - j.reach - front, past = c.along - c.length / 2 - j.place - j.reach; if (past > 0 || line > 9) { if (j.crossing.owner == c) j.crossing.owner = null; continue; }
                    bool clear = room > line + 2 * j.reach + c.length + 2.5f; if (line > 0 && !clear) { if (j.crossing.owner == c) j.crossing.owner = null; } // never waits in the middle
                    if (line < 0 && j.crossing.owner == null) j.crossing.owner = c; if (clear && j.crossing.owner == null && (!j.crossing.mainRoad || RoadFree(j.at))) j.crossing.owner = c; if (j.crossing.owner != c && line >= -.5f && line + 2 < room) { room = line + 2; }
                }
                float want = driving && c.halt <= 0 ? c.speed * (Hunting ? hunt : 1) * Mathf.Clamp01((room - 2) / 5.5f) : 0; c.now = Mathf.MoveTowards(c.now, want, dt * (room < 2 ? 40 : want < c.now ? 11 : 3.2f)); Put(c, c.now * dt);
            }
        }
        // Seen in the headlights for a second: the vehicle stops, the nearest guard comes to look, and all vehicles search faster for a while.
        void Search(Car c, float dt)
        {
            if (!flow.CanAct || c.zone == null) return; var player = flow.player.transform.position; foreach (var g in lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy && g.SeesPlayer) { alarm = Time.time + huntSeconds; break; }
            if (c.halt > 0) { c.halt -= dt; if (c.halt <= 0) c.quiet = quietSeconds; return; } c.quiet -= dt; c.touched = c.quiet <= 0 && c.zone.Lights(player) ? c.touched + dt : 0; if (c.touched < touchSeconds) return;
            Calls++; c.touched = 0; c.halt = stay; alarm = Time.time + huntSeconds; player.y = 0; float near = 999; foreach (var g in lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy) near = Mathf.Min(near, Vector3.Distance(g.transform.position, player)); if (near < 900) Sounds.MakeSound(new Sound(player, near + .3f, Sound.SoundType.Interesting, 0, 4f));
        }
        void Put(Car c, float step)
        {
            c.along += step; if (c.along > c.Whole) { if (cars.Any(o => o != c && (o.from - c.from).sqrMagnitude < .01f && o.along < 16)) c.along = c.Whole; else c.along = 0; }
            var at = c.from + c.Way * c.along; at.y = c.from.y + .012f * Mathf.Sin(c.along * 2.1f); c.body.SetPositionAndRotation(at, Quaternion.LookRotation(c.Way)); foreach (var w in c.wheels) if (w != null) w.Rotate(step / c.wheelRadius * Mathf.Rad2Deg, 0, 0, Space.Self);
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam != null) foreach (var g in glows) if (g != null) g.rotation = Quaternion.LookRotation(g.position - cam.transform.position); if (flow == null || !flow.Initialized) return; bool act = flow.CanAct;
            foreach (var l in loads)
            {
                bool on = Done(l.from) && !Done(l.to) && act && !flow.player.IsCarryingBody; if (l.thing.gameObject.activeSelf != on) l.thing.gameObject.SetActive(on); if (!on) continue;
                var body = flow.player.CharacterAnimator; var hand = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.LeftHand) : null; if (hand != null) l.thing.SetPositionAndRotation(hand.position + Vector3.down * l.drop, Quaternion.Euler(0, body.transform.eulerAngles.y + 90, 0));
            }
            // Nobody walks through a car: whoever does is put back beside them.
            foreach (var g in lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy && g.TryGetComponent(out NavMeshAgent walk) && walk.enabled && walk.isOnNavMesh) foreach (var c in cars) Beside(c, walk);
            if (folk != null) foreach (var p in folk.people) if (!p.gone && p.agent.isOnNavMesh) foreach (var c in cars) Beside(c, p.agent);
            if (!act || !flow.player.TryGetComponent(out NavMeshAgent feet) || !feet.enabled || !feet.isOnNavMesh) return; var here = flow.player.transform.position;
            foreach (var c in cars) Beside(c, feet);
        }
        static void Beside(Car c, NavMeshAgent who)
        {
            var here = who.transform.position; { var q = Quaternion.Inverse(c.body.rotation) * (here - c.body.position); float x = c.width / 2 + .45f - Mathf.Abs(q.x), z = c.length / 2 + .45f - Mathf.Abs(q.z); if (x <= 0 || z <= 0) return; who.Move(c.body.rotation * (x < z ? new Vector3(Mathf.Sign(q.x) * x, 0, 0) : new Vector3(0, 0, Mathf.Sign(q.z) * z))); }
        }
    }
}
