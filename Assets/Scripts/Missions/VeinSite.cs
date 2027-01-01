using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for VEIN VOYAGE: the yard that slides away, the bush and the river that go by, the two groups of guards, the hunt, the locks and the pin.
    // The train itself never moves. MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class VeinSite : MonoBehaviour, ISiteVoice
    {
        public const string First = "first-shipment", Key = "signal-key", Signal = "signal-green", Second = "second-shipment", Points = "points-lever", Board = "climb-on", Padlock = "padlock-key", Third = "third-shipment", Wire = "alarm-wire", Ledger = "route-ledger", Brakes = "brake-air", Pin = "pull-pin", Extra = "extra-record", WireBreak = "signal-wire-", Water = "engine-water", Crates = "shed-crates-", Blocks = "wheel-blocks-", Safe = "office-safe", Brakes2 = "brake-air-2", Brakes3 = "brake-air-3", Chains = "safety-chain-";
        bool AirOut => Done(Brakes) && Done(Brakes2) && Done(Brakes3);
        [System.Serializable] public sealed class Paper { public string stageId; public GameObject page; }
        [System.Serializable] public sealed class NewRoute { public NPCController guard; public Waypoint[] route; }
        public enum Place { Yard, Bush, River }

        public MissionFlowController flow; public GuardLookouts lookouts; public MissionMasteryTracker mastery; public MissionCheckpoint save; public TrainSway sway;
        public float grace = 7f, speed = 18f;
        [Header("What moves")] public Transform yard, rest; public RollingScenery bush, river; public GameObject[] withYard = System.Array.Empty<GameObject>(); public Transform[] wagons = System.Array.Empty<Transform>(); public Transform hangingLamp; public float wagonSight = 62;
        [Header("Cutscenes")] public MissionClosingSequence leaving, call; public Vector3 aboard; public float yardGone = 5.2f, bridgeAt = 15;
        [Header("Guards")] public NPCController[] yardGuards = System.Array.Empty<NPCController>(), trainGuards = System.Array.Empty<NPCController>(), hunters = System.Array.Empty<NPCController>(); public NewRoute[] search = System.Array.Empty<NewRoute>(); public GameObject barrier; public float headStart = 12, secondHunter = 20;
        [Header("Work")] public GameObject recordOne, recordTwo, recordThree, recordExtra, signalKey, padlockKey, padlock, ledger, alarmLamp, brakeLamp, radioLamp, signalRed, signalGreen, tailLights; public Transform signalLever, pointsLever; public Transform signalAt, boardAt, thirdAt, ledgerAt, wireAt, brakesAt, pinAt; public float loud = 14;
        [Header("Looks")] public Light glow; public Light[] lampLights = System.Array.Empty<Light>(); public Transform[] yardLamps = System.Array.Empty<Transform>(), trainLamps = System.Array.Empty<Transform>(), halos = System.Array.Empty<Transform>(); public Material rim; public GameObject[] torches = System.Array.Empty<GameObject>();
        [Header("Map")] public MeshFilter mapFloor; public Mesh mapTrain; public GameObject yardAreas, trainAreas;
        [Header("Papers")] public TMP_Text[] named = System.Array.Empty<TMP_Text>(); public Canvas log; public Button logOpen, logClose, swayButton; public TMP_Text swayWords; public GameObject logPanel; public Paper[] papers = System.Array.Empty<Paper>(); public Canvas banner; public TMP_Text bannerWords;

        public Place Now { get; private set; } = Place.Yard;
        public bool Hunt { get; private set; }
        public int Hunts { get; private set; }
        public string Said { get; private set; } = "";
        public string Voice { get; private set; } = "";
        public bool Watched => lookouts.guards.Any(g => g != null && !g.isDead && g.gameObject.activeInHierarchy && g.SeesPlayer);
        bool began, gone, wireHeard, brakesHeard, placed; float sayUntil, nextSay, hunted, wheelSpeed; AudioSource wheels, night, once; AudioClip hiss, snap; TMP_Text[] lines; Vector3 restAt; Quaternion lever1, lever2; float turn1, turn2;

        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        Vector3 Here => flow.player.transform.position;
        static void Turn(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave) { const int rate = 22050; int n = (int)(rate * seconds); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(wave(i / (float)rate), -1, 1); int b = 1500; if (seconds > 2) for (int i = 0; i < b; i++) d[i] = Mathf.Lerp(d[n - b + i], d[i], i / (float)b); var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c; }
        AudioSource Loop(AudioClip c, float volume) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.volume = volume; return s; }
        void Awake()
        {
            foreach (var c in new[] { log, banner }) if (c != null) c.gameObject.SetActive(false); if (logPanel != null) logPanel.SetActive(false); foreach (var g in trainGuards.Concat(hunters)) g.gameObject.SetActive(false); restAt = rest.localPosition; lever1 = signalLever.localRotation; lever2 = pointsLever.localRotation; Turn(tailLights, false);
            var dice = new System.Random(17); float N() => (float)dice.NextDouble() * 2 - 1; float a = 0, b = 0;
            // Two axles over a joint, twice in each stretch of rail, on a low rumble.
            wheels = Loop(Clip("Train wheels", 3.2f, t => { a += (N() - a) * .05f; b += (a - b) * .12f; float v = b * 1.5f + Mathf.Sin(t * 2 * Mathf.PI * 47) * .05f; float q = t % .8f; foreach (float at in new[] { .02f, .15f }) { float k = q - at; if (k > 0 && k < .12f) v += (N() * .5f + Mathf.Sin(k * 2 * Mathf.PI * 130)) * Mathf.Exp(-k * 42) * .55f; } return v; }), 0);
            night = Loop(Clip("Night insects", 4f, t => Mathf.Sin(t * 2 * Mathf.PI * 4300) * .05f * Mathf.Clamp01(Mathf.Sin(t * 2 * Mathf.PI * 11.5f)) * (t % 1.3f < .8f ? 1 : 0) + Mathf.Sin(t * 2 * Mathf.PI * 3600) * .03f * Mathf.Clamp01(Mathf.Sin(t * 2 * Mathf.PI * 17)) * (t % 2f > .9f ? 1 : 0)), .5f);
            once = gameObject.AddComponent<AudioSource>(); once.playOnAwake = false; float h = 0; hiss = Clip("Air out of the brakes", 1.9f, t => { h += (N() - h) * .7f; return h * .7f * Mathf.Exp(-t * 1.6f); }); snap = Clip("Wire", .5f, t => (N() * .6f + Mathf.Sin(t * 2 * Mathf.PI * 1900) * .4f) * Mathf.Exp(-t * 26));
            foreach (var s in flow.interludes.Append(flow.closing)) if (s != null) Boots(s);
        }
        // Soldiers in a cutscene stand on their own boots, as the player does.
        static void Boots(MissionClosingSequence s) { if (s.actorStaging.All(q => q.animator == s.playerActor)) return; s.actors.SetActive(true); foreach (var q in s.actorStaging) if (q.animator != null && q.animator != s.playerActor) { var g = q.animator.gameObject.AddComponent<MissionCinematicGrounding>(); g.Initialize(q.animator, q.animator.GetComponentsInChildren<SkinnedMeshRenderer>()); q.runtimeGrounding = g; } s.actors.SetActive(false); }
        void OnDestroy() { if (TacticalMapView.Only == mapTrain) TacticalMapView.Only = null; }
        void Start()
        {
            // Nobody hears a recording of themselves: that voice becomes SOURCE.
            var who = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; string id = who != null ? who.id.ToLowerInvariant() : ""; foreach (var n in new[] { "kairo", "octane", "switch" }) if (id.Contains(n)) Voice = n.ToUpperInvariant();
            foreach (var l in named) if (l != null) l.text = Fill(l.text); lines = flow.interludes.Append(flow.closing).Select(s => s.overlay).Append(flow.manager.missionCinematic.overlay).Select(o => o.transform.Find("Subtitle")?.GetComponentInChildren<TMP_Text>(true)).Where(t => t != null).ToArray();
            logOpen.onClick.AddListener(() => ShowLog(!logPanel.activeSelf)); logClose.onClick.AddListener(() => ShowLog(false)); swayButton.onClick.AddListener(() => { TrainSway.On = !TrainSway.On; swayWords.text = Sway; }); swayWords.text = Sway;
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray();
            Go(Place.Yard); if (save != null && save.Resumed) { wireHeard = Done(Wire); brakesHeard = AirOut; Change(); Go(Place.River); StartHunt(); }
        }
        static string Sway => TrainSway.On ? "SWAY: ON" : "SWAY: OFF";
        string Fill(string t) => Voice == "" ? t : t.Replace(Voice + " (recorded)", "SOURCE (recorded)");
        public void Say(string words, float seconds) { Said = words; bannerWords.text = words; sayUntil = Time.time + seconds; }
        // Only the nearest guard on duty hears a long job.
        public void Loud(Vector3 at) { float near = float.MaxValue; foreach (var g in lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy) near = Mathf.Min(near, Vector3.Distance(g.transform.position, at)); if (near < 90) Sounds.MakeSound(new Sound(at, near + .3f, Sound.SoundType.Interesting, 0, 4)); }
        void Tell(string words) { if (Time.time < nextSay && words == Said) return; nextSay = Time.time + 6; Say(words, 4); }
        void Loud(Transform at, AudioClip clip, string words) { Say(words, 4); nextSay = Time.time + 4; once.PlayOneShot(clip); Sounds.MakeSound(new Sound(at.position, loud, Sound.SoundType.Interesting, 0, 4)); }
        public void ShowLog(bool on) { logPanel.SetActive(on); foreach (var p in papers) p.page.SetActive(p.stageId == "" || Done(p.stageId)); }

        // ---- What lies round the train
        void Go(Place place) { Now = place; yard.gameObject.SetActive(place == Place.Yard); foreach (var g in withYard) Turn(g, place == Place.Yard); bush.gameObject.SetActive(place == Place.Bush); river.gameObject.SetActive(place == Place.River); }
        void Change()
        {
            if (gone) return; gone = true; foreach (var g in yardGuards) if (g != null) g.gameObject.SetActive(false); if (mapFloor != null) mapFloor.sharedMesh = TacticalMapView.Only = mapTrain; Turn(yardAreas, false); Turn(trainAreas, true);
            foreach (var g in trainGuards) Bring(g, g.waypoints);
        }
        static void Bring(NPCController g, Waypoint[] route) { if (g == null || g.isDead) return; g.gameObject.SetActive(true); var a = g.GetComponent<NavMeshAgent>(); a.enabled = true; if (route.Length > 0) a.Warp(route[0].transform.position); g.StartRoute(route); }
        void StartHunt()
        {
            if (Hunt) return; Hunt = true; Hunts++; hunted = 0; Turn(barrier, false); foreach (var s in search) if (s.guard != null && !s.guard.isDead) s.guard.StartRoute(s.route); Bring(hunters[0], hunters[0].waypoints); lookouts.Blind(10);
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return; Staging(); Sounding(); Props();
            if (glow != null) glow.transform.position = Here + new Vector3(0, 4.6f, -1.2f); bool playing = flow.Initialized && flow.CanAct; Panels(playing); sway.Moving = playing && gone; if (!playing) return;
            if (!began) { began = true; lookouts.Blind(grace); }
            if (Done(Board) && leaving.ReadyToComplete && !gone) { Change(); if (Now == Place.Yard) Go(Place.Bush); bush.speed = speed; lookouts.Blind(4); }
            if (Done(Ledger) && call.ReadyToComplete && !Hunt) { Go(Place.River); StartHunt(); }
            if (Hunt) { hunted += Time.deltaTime; if (hunted > secondHunter && hunters.Length > 1 && !hunters[1].gameObject.activeSelf && !hunters[1].isDead) Bring(hunters[1], hunters[1].waypoints); }
            Hints();
            for (int i = 0; i < wagons.Length; i++) Turn(wagons[i].gameObject, !gone || Mathf.Abs(wagons[i].position.x - Here.x) < wagonSight);
        }
        void Props()
        {
            Turn(recordOne, !Done(First)); Turn(recordTwo, !Done(Second)); Turn(recordThree, !Done(Third)); Turn(recordExtra, !Done(Extra)); Turn(signalKey, !Done(Key)); Turn(padlockKey, !Done(Padlock)); Turn(padlock, !Done(Third)); Turn(ledger, !Done(Ledger)); Turn(alarmLamp, !Done(Wire)); Turn(signalRed, !Done(Signal)); Turn(signalGreen, Done(Signal)); Turn(radioLamp, Mathf.Repeat(Time.time, 1) < .6f);
            turn1 = Mathf.MoveTowards(turn1, Done(Signal) ? 1 : 0, Time.deltaTime * 2); turn2 = Mathf.MoveTowards(turn2, Done(Points) ? 1 : 0, Time.deltaTime * 2); signalLever.localRotation = lever1 * Quaternion.Euler(0, 0, -56 * turn1); pointsLever.localRotation = lever2 * Quaternion.Euler(0, 0, -56 * turn2);
            if (hangingLamp != null) hangingLamp.localRotation = gone ? Quaternion.Euler(Mathf.Sin(Time.time * 1.9f) * 7, 0, Mathf.Sin(Time.time * 1.3f) * 4) : Quaternion.identity;
            // The pin: only while nobody sees the player.
            if (!placed && pinAt != null) placed = true; if (placed && flow.Initialized) Turn(pinAt.gameObject, !Watched);
        }
        void Hints()
        {
            if (!wireHeard && Done(Wire)) { wireHeard = true; Loud(wireAt, snap, "The wire is cut. Somebody heard it."); } if (!brakesHeard && AirOut) { brakesHeard = true; once.PlayOneShot(hiss); Say("The air is out. Nothing holds the last wagon now.", 4); }
            if (!gone) { if (Done(First) && !Done(Key) && Flat(Here, signalAt.position) < 3.4f) Tell("Locked. The key is on the table by the water tower."); if (Done(Second) && !Done(Points) && Flat(Here, boardAt.position) < 3.6f) Tell("The points are set wrong. The lever is east, between the standing wagons."); if (Done(Points) && !(Done(Blocks + "1") && Done(Blocks + "2") && Done(Blocks + "3")) && Flat(Here, boardAt.position) < 3.6f) Tell("The wheels are still blocked, on the south side."); return; }
            if (!Done(Padlock) && Flat(Here, thirdAt.position) < 3) Tell("A padlock. The key is in the open boxcar."); if (Done(Third) && !Done(Wire) && Flat(Here, ledgerAt.position) < 3) Tell("The safe has an alarm. Cut the wire at the red container.");
            if (!Hunt || Done(Pin) || Flat(Here, pinAt.position) > 3) return; if (!AirOut) Tell("The brakes hold this wagon. Let the air out: three red valves."); else if (Watched) Tell("Not while they see you.");
        }

        // ---- Cutscenes: here the world begins to move, and here it stops again
        void Staging()
        {
            wheelSpeed = gone ? 1 : 0;
            if (leaving.IsPlaying)
            {
                float t = (float)leaving.director.time; wheelSpeed = Mathf.Clamp01(t / yardGone); if (Flat(Here, aboard) > 1) { var a = flow.player.GetComponent<NavMeshAgent>(); if (a.enabled) a.Warp(aboard); } foreach (var g in yardGuards) if (g != null && g.gameObject.activeSelf && t > .1f) g.gameObject.SetActive(false);
                if (t < yardGone) { var p = yard.localPosition; float m = Mathf.Max(0, t - .5f); p.x = -.5f * speed / yardGone * m * m; yard.localPosition = p; } else if (Now == Place.Yard) { bush.speed = speed; Go(Place.Bush); }
            }
            if (call.IsPlaying && call.director.time >= bridgeAt && Now != Place.River) { Go(Place.River); foreach (var w in wagons) Turn(w.gameObject, true); }
            var end = flow.closing;
            if (end != null && end.IsPlaying)
            {
                float t = (float)end.director.time; foreach (var g in lookouts.guards) if (g != null && g.gameObject.activeSelf) g.gameObject.SetActive(false); if (Now != Place.Bush) { Go(Place.Bush); foreach (var w in wagons) Turn(w.gameObject, true); } Turn(tailLights, true);
                // The last wagon rolls out in seven seconds; the rest of the train keeps its speed.
                float k = Mathf.Clamp01(t / 7); bush.speed = speed * (1 - k); wheelSpeed = 1 - k; float left = t < 7 ? speed * t * t / 14 : speed * (t - 3.5f); rest.localPosition = restAt + Vector3.right * left;
            }
            foreach (var s in flow.interludes) if (s != null && s.IsPlaying && s != leaving) foreach (var w in wagons) Turn(w.gameObject, true);
        }
        void Sounding()
        {
            bool sound = !flow.manager.MissionEnded && Time.timeScale > 0 || flow.closing != null && flow.closing.IsPlaying; wheels.volume = .34f * wheelSpeed; wheels.pitch = Mathf.Lerp(.35f, 1, wheelSpeed); if (wheels.isPlaying != sound) { if (sound) wheels.Play(); else wheels.Pause(); } if (night.isPlaying != sound) { if (sound) night.Play(); else night.Pause(); } night.volume = gone ? .12f : .5f;
        }
        void LateUpdate()
        {
            var view = Camera.main; if (view == null || flow == null) return; foreach (var h in halos) if (h != null && h.gameObject.activeInHierarchy) h.rotation = Quaternion.LookRotation(h.position - view.transform.position);
            if (lines != null && Voice != "") foreach (var l in lines) if (l.isActiveAndEnabled && l.text.StartsWith(Voice)) l.text = Fill(l.text);
            // Two real lights, always at the nearest lamps.
            var near = (gone ? trainLamps : yardLamps).Where(t => t != null && t.gameObject.activeInHierarchy).OrderBy(t => Flat(t.position, Here)).Take(lampLights.Length).ToArray(); for (int i = 0; i < lampLights.Length; i++) { bool on = i < near.Length && Flat(near[i].position, Here) < 34; if (lampLights[i].enabled != on) lampLights[i].enabled = on; if (on) lampLights[i].transform.position = near[i].position + Vector3.down * .6f; }
        }
        void Panels(bool playing)
        {
            if (log.gameObject.activeSelf != playing) { log.gameObject.SetActive(playing); if (!playing) logPanel.SetActive(false); } bool told = playing && Time.time < sayUntil; if (banner.gameObject.activeSelf != told) banner.gameObject.SetActive(told);
        }
    }
}
