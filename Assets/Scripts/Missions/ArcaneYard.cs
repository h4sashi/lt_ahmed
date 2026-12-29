using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Local staging for ARCANE BREEZE: the search of the deserted yard, the wind in the hideout and the pipe.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class ArcaneYard : MonoBehaviour
    {
        public const string Enter = "enter-yard", Shed = "equipment-shed", Stores = "stores", Board = "duty-board", Cloth = "sign-cloth", Can = "sign-can", Cross = "sign-cross", Hideout = "hideout", Tag = "operation-tag", Leave = "leave-by-gate", Slip = "slip-the-sweep", LoadList = "load-list", Pipe = "pipe-route";

        // One open container. Its cross appears once, and nobody opens it again.
        [System.Serializable] public sealed class Container { public Waypoint door; public Bounds inside; public GameObject cross; public Collider dark; [System.NonSerialized] public int marks, visits; public bool Marked => marks > 0; }
        [System.Serializable] public sealed class Lane
        {
            public NPCController guard; public Container[] containers = System.Array.Empty<Container>(); public Waypoint start; public Waypoint[] way = System.Array.Empty<Waypoint>(), after = System.Array.Empty<Waypoint>();
            [System.NonSerialized] public int next; [System.NonSerialized] public float looked; [System.NonSerialized] public int stop; [System.NonSerialized] public bool walking, done, warned, formed;
        }

        public MissionFlowController flow;
        public GuardLookouts lookouts;
        public MissionClosingSequence sweepScene;
        [Tooltip("The bridge guard makes way for the truck: this double stands beside the road while the scene plays.")]
        public NPCController bridgeGuard; public GameObject bridgeDouble;

        [Header("The search")]
        public Lane[] lanes = System.Array.Empty<Lane>();
        [Tooltip("Guards who come with the truck: searchers and the two at the gate.")]
        public NPCController[] arrivals = System.Array.Empty<NPCController>();
        [Tooltip("The line forms first. Then, at each container: listen at the door, look inside, spray the cross.")]
        public float formSeconds = 10f, listenSeconds = 4f, lookSeconds = 6f, spraySeconds = 4f, searchSpeed = 1.5f, grace = 10f;
        [Tooltip("Nobody sees into the hideout from outside. Each marked container gets the same.")]
        public Collider hideoutDark;
        public bool Sweeping { get; private set; }
        public bool LineHasPassed => Sweeping && lanes.All(l => l.done || l.guard == null || l.guard.isDead);
        public float SweepTime { get; private set; }

        [Header("Sounds")]
        [Tooltip("Engines and the radio belong to the working half: they begin at the bridge.")]
        public Transform[] engines = System.Array.Empty<Transform>(); public Transform radio; public float engineReach = 36f, radioReach = 24f;
        AudioSource wind, radioSource; AudioSource[] engineSources = System.Array.Empty<AudioSource>();

        [Header("Wind and pipe")]
        public Transform hum; public float humReach = 30f, humVolume = .35f;
        public Transform[] flutter = System.Array.Empty<Transform>();
        public Bounds pipe; public float loudSpeed = 3.2f;
        AudioSource humSource; Vector3 lastPlayer; float speed, clang; bool crossedPipe, began;
        float[] rest;

        [Header("The photograph")]
        public UnityEngine.UI.RawImage photograph; public Texture standInPhotograph;

        public Canvas messages; public TMP_Text messageLabel; float wordsUntil;

        MissionStage Stage(string id) => flow.stages.First(s => s.objectiveId == id);
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static bool Near(Vector3 a, Vector3 b, float d) { a.y = b.y = 0; return (a - b).sqrMagnitude < d * d; }

        void Awake()
        {
            foreach (var g in arrivals) if (g != null) g.gameObject.SetActive(false);
            foreach (var c in lanes.SelectMany(l => l.containers)) if (c.cross != null) c.cross.SetActive(false);
            if (messages != null) messages.gameObject.SetActive(false);
            rest = flutter.Select(t => t.localEulerAngles.y).ToArray();
            if (hum != null)
            {
                // A low, breathing note: wind over a hole in a roof. Made here, so no recording is needed.
                float gust = 0; humSource = Loop(hum, "Wind over the roof hole", 6, (t, k, d) => { gust += (d - gust) * .035f; return (Mathf.Sin(2 * Mathf.PI * 98 * t) * .34f + Mathf.Sin(2 * Mathf.PI * 147 * t) * .16f + gust * .9f) * (.55f + .45f * Mathf.Sin(k * Mathf.PI * 4)) * .5f; });
            }
            float low = 0, lower = 0; wind = Loop(transform, "Dry wind", 9, (t, k, d) => { low += (d - low) * .06f; lower += (low - lower) * .02f; return (low * .5f + lower * 2.4f) * (.6f + .4f * Mathf.Sin(k * Mathf.PI * 2) * Mathf.Sin(k * Mathf.PI * 6)); });
            float rumble = 0; engineSources = engines.Select((e, n) => Loop(e, "Engine " + (n + 1), 2, (t, k, d) => { rumble += (d - rumble) * .08f; float f = 27 + n * 4; return (Mathf.Sin(2 * Mathf.PI * f * t) * .3f + Mathf.Sin(4 * Mathf.PI * f * t) * .22f + Mathf.Sin(6 * Mathf.PI * f * t + 1) * .12f + rumble * .5f) * (.8f + .2f * Mathf.Sin(2 * Mathf.PI * f * .5f * t)); })).ToArray();
            float voice = 0, body = 0; if (radio != null) radioSource = Loop(radio, "Radio chatter", 14, (t, k, d) =>
            {
                // Two short calls with the click of a key before and after. No words can be made out.
                bool first = t > 1 && t < 3.6f, second = t > 5.2f && t < 6.8f; float key = Mathf.Min(Mathf.Abs(t - 1), Mathf.Abs(t - 3.6f), Mathf.Min(Mathf.Abs(t - 5.2f), Mathf.Abs(t - 6.8f))) < .03f ? d * .5f : 0;
                if (!first && !second) return key;
                float talk = Mathf.Max(0, Mathf.Sin(t * 23) * .6f + Mathf.Sin(t * 9.1f) * .5f), pitch = (first ? 132 : 108) + 16 * Mathf.Sin(t * 5.3f); float tone = Mathf.Repeat(t * pitch, 1) * 2 - 1; voice += (tone - voice) * .30f; body += (voice - body) * .04f; return key + (voice - body) * talk * .5f + d * .05f;
            });
        }
        // Loudness follows the player's distance, not the camera's, because the camera flies high above.
        AudioSource Loop(Transform at, string name, int seconds, System.Func<float, float, float, float> wave)
        {
            const int rate = 22050; int n = rate * seconds, blend = 1200; var data = new float[n + blend]; var dice = new System.Random(10);
            for (int i = 0; i < data.Length; i++) data[i] = wave(i % n / (float)rate, i % n / (float)n, (float)dice.NextDouble() * 2 - 1);
            for (int i = 0; i < blend; i++) data[i] = Mathf.Lerp(data[n + i], data[i], i / (float)blend);
            var clip = AudioClip.Create(name, n, 1, rate, false); clip.SetData(data.Take(n).ToArray(), 0);
            var a = at.gameObject.AddComponent<AudioSource>(); a.clip = clip; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; return a;
        }
        static void Hear(AudioSource a, Vector3 ear, float reach, float loud, bool on)
        {
            if (a == null) return; bool here = on && a.gameObject.activeInHierarchy; if (!here) { if (a.isPlaying) a.Pause(); return; }
            var d = a.transform.position - ear; d.y = 0; float near = Mathf.Clamp01(1 - d.magnitude / reach); a.volume = loud * near * near; a.panStereo = Mathf.Clamp(d.x / 25, -.7f, .7f); if (!a.isPlaying) a.Play();
        }
        void Sounding()
        {
            bool on = Time.timeScale > 0 && !flow.manager.MissionEnded, scene = flow.manager.CinematicBlocksGameplay || flow.interludes.Any(s => s != null && s.IsPlaying) || flow.closing != null && flow.closing.IsPlaying;
            var ear = scene && Camera.main != null ? Camera.main.transform.position : flow.player.transform.position;
            Hear(humSource, ear, humReach, humVolume, on); foreach (var e in engineSources) Hear(e, ear, engineReach, .5f, on); Hear(radioSource, ear, radioReach, .34f, on);
            if (wind != null) { wind.volume = Mathf.Lerp(.26f, .10f, Mathf.InverseLerp(86, 112, ear.x)); if (on != wind.isPlaying) { if (on) wind.Play(); else wind.Pause(); } }
        }
        void Start()
        {
            // The dark inside a container stops eyes, never feet.
            var solid = flow.player.GetComponentsInChildren<Collider>(true).Concat(lookouts.guards.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<Collider>(true))).ToArray();
            foreach (var d in lanes.SelectMany(l => l.containers).Select(c => c.dark).Append(hideoutDark)) if (d != null) { foreach (var c in solid) if (c != null) Physics.IgnoreCollision(d, c); if (d != hideoutDark) d.enabled = false; }
            flow.Changed += Count; Count();
            // Nobody meets their own picture.
            var active = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter;
            if (photograph != null && standInPhotograph != null && active != null && active.id == "taji") photograph.texture = standInPhotograph;
        }
        void OnDestroy() { if (flow != null) flow.Changed -= Count; }
        // Search the site (n/3): the heading counts, whichever place comes first.
        void Count()
        {
            if (!flow.Initialized) return; var places = new[] { Shed, Stores, Board }.Select(Stage).ToArray(); int n = places.Count(s => Done(s.objectiveId)); MissionStage shown = null;
            foreach (var s in places)
            {
                string before = s.presentation.Objectives; int cut = before.IndexOf('\n'); string text = "02 / Search the site (" + n + "/3)" + (cut < 0 ? "" : before.Substring(cut)); if (text == before) continue;
                s.presentation.Objectives = text; if (shown == null && flow.State(s.objectiveId) == ObjectiveState.Active) shown = s;
            }
            if (shown != null) shown.presentation.ShowObjective();
        }
        void Update()
        {
            for (int i = 0; i < flutter.Length; i++) if (flutter[i] != null) { var e = flutter[i].localEulerAngles; e.y = rest[i] + Mathf.Sin(Time.time * 3.1f + i) * 14 + Mathf.Sin(Time.time * 7.3f + i * 2) * 5; flutter[i].localEulerAngles = e; }
            if (flow == null || flow.manager == null || !flow.Initialized) return;
            bool playing = flow.CanAct; Sounding();
            if (bridgeDouble != null && bridgeGuard != null && sweepScene != null) { var b = bridgeGuard.transform.position; bool aside = sweepScene.IsPlaying && !bridgeGuard.isDead && sweepScene.keepClear.Contains(new Vector3(b.x, sweepScene.keepClear.center.y, b.z)); if (bridgeDouble.activeSelf != aside) bridgeDouble.SetActive(aside); }
            if (messages != null) { bool speak = playing && Time.time < wordsUntil; if (messages.gameObject.activeSelf != speak) messages.gameObject.SetActive(speak); }
            if (!playing) return;
            if (!began) { began = true; lookouts.Blind(grace); }
            Crossing();
            if (!Done(Tag) || sweepScene != null && !sweepScene.ReadyToComplete) return;
            if (!Sweeping) Begin();
            SweepTime += Time.deltaTime;
            foreach (var lane in lanes) Search(lane);
        }

        // The truck has brought five guards. The search always starts from its beginning, also after a retry.
        void Begin()
        {
            Sweeping = true; lookouts.Blind(grace);
            foreach (var g in arrivals) if (g != null) g.gameObject.SetActive(true);
            foreach (var l in lanes)
            {
                if (l.guard == null || l.guard.isDead) { l.done = true; continue; }
                var a = l.guard.GetComponent<NavMeshAgent>(); if (l.start != null && NavMesh.SamplePosition(l.start.transform.position, out var hit, 2, NavMesh.AllAreas)) a.Warp(hit.position);
                l.guard.transform.rotation = Quaternion.LookRotation(Vector3.left);
            }
            Say("They are searching from the bridge to the gate. A container with a cross is never opened again.", 8f);
        }
        void Search(Lane l)
        {
            var g = l.guard; if (l.done || g == null || g.isDead) { if (g != null) lookouts.Busy.Remove(g); l.done = true; return; }
            // Whatever took the guard away comes first. The list waits, and nothing on it is skipped.
            if (g.enemyState != EnemyState.Patrol || g.IsBeingExecuted) { l.walking = false; lookouts.Busy.Remove(g); return; }
            var agent = g.GetComponent<NavMeshAgent>(); if (!agent.enabled || !agent.isOnNavMesh) return;
            // They spread out by the bridge first, and see nothing yet.
            if (SweepTime < formSeconds) { if (!l.formed) { l.formed = true; g.StartRoute(new[] { l.start }); } return; }
            if (l.next >= l.containers.Length)
            {
                // No container left, or none in this lane: on to the west end, looking between the rows on the way.
                if (!l.walking) { l.walking = true; g.StartRoute(l.way.Skip(l.stop).ToArray()); }
                agent.speed = searchSpeed; if (l.stop < l.way.Length - 1 && g.transform.position.x < l.way[l.stop].transform.position.x - 2) l.stop++;
                if (Near(g.transform.position, l.way[l.way.Length - 1].transform.position, 1.6f)) Finish(l, agent); return;
            }
            var c = l.containers[l.next];
            if (!l.walking) { l.walking = true; g.StartRoute(new[] { c.door }); }
            if (!Near(g.transform.position, c.door.transform.position, 1.5f)) { agent.speed = searchSpeed; lookouts.Busy.Remove(g); return; }
            lookouts.Busy.Add(g); g.transform.rotation = Quaternion.RotateTowards(g.transform.rotation, c.door.transform.rotation, 160 * Time.deltaTime);
            if (l.looked < listenSeconds && l.looked + Time.deltaTime >= listenSeconds) c.visits++;
            l.looked += Time.deltaTime; float seen = listenSeconds + lookSeconds; bool looking = l.looked > listenSeconds + 1 && l.looked < seen;
            var p = flow.player.transform.position;
            if (looking && lookouts.Grace <= 0 && c.inside.Contains(new Vector3(p.x, c.inside.center.y, p.z))) { if (!l.warned) { l.warned = true; g.DetectedPlayer(true); } return; }
            if (looking && !c.Marked) foreach (var body in lookouts.guards) if (body != null && body.isDead && !body.IsBodyHidden && !found.Contains(body))
            {
                var at = body.BodyPosition; if (!c.inside.Contains(new Vector3(at.x, c.inside.center.y, at.z))) continue;
                found.Add(body); GuardAlertCoordinator.For(g)?.Report(g, new GuardIncident(body.GetInstanceID(), GuardEvidence.Body, body.transform.position)); return;
            }
            if (l.looked < seen) return;
            if (!c.Marked && l.looked >= seen + spraySeconds * .6f) { c.marks++; if (c.cross != null) c.cross.SetActive(true); if (c.dark != null) c.dark.enabled = true; }
            if (l.looked < seen + spraySeconds) return;
            l.looked = 0; l.walking = false; l.warned = false; lookouts.Busy.Remove(g); l.next++;
        }
        readonly System.Collections.Generic.HashSet<NPCController> found = new System.Collections.Generic.HashSet<NPCController>(); public int BodiesFound => found.Count;
        void Finish(Lane l, NavMeshAgent agent) { l.done = true; agent.speed = l.guard.patrolSpeed; l.guard.StartRoute(l.after); if (LineHasPassed) Say("The line has passed. They are walking their lanes now.", 5f); }

        public int Clangs { get; private set; }
        void Crossing()
        {
            var p = flow.player.transform.position; if (Time.deltaTime > 0) speed = Mathf.Lerp(speed, (p - lastPlayer).magnitude / Time.deltaTime, 8 * Time.deltaTime); lastPlayer = p;
            if (!pipe.Contains(new Vector3(p.x, pipe.center.y, p.z))) return;
            if (!crossedPipe && Done(Tag)) { crossedPipe = true; Stage(Pipe).radius = 400f; }
            if (speed > loudSpeed && speed < 20 && Time.time > clang) { clang = Time.time + .5f; Clangs++; Sounds.MakeSound(new Sound(p, 16f, Sound.SoundType.Interesting, 0, 2f)); Say("The pipe rings. Crouch to cross without a sound.", 1.5f); }
        }
        public void Say(string text, float length) { wordsUntil = Time.time + length; if (messageLabel != null) messageLabel.text = text; }
    }
}
