using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for BOARDROOM BREACH: the talk behind the hatch, the guard who looks in, the power cut, the doors and the search of the rooms.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class BoardroomSite : MonoBehaviour, ISiteVoice
    {
        public const string Lock = "kitchen-lock", Index = "file-index", Pantry = "tea-pantry", Talk = "listen-", Desk = "director-desk", Cabinet = "iron-cabinet", Records = "take-records", Accounts = "payment-book", Bolts = "side-door-bolts", Notes = "meeting-notes";
        [System.Serializable] public sealed class Paper { public string stageId; public GameObject page; }
        [System.Serializable] public sealed class NewRoute { public NPCController guard; public Waypoint[] route; }
        // Everything that belongs to one room, and the same materials without light.
        [System.Serializable] public sealed class Room { public string name; [Tooltip("The generator feeds it.")] public bool stays; public LightZone[] zones = System.Array.Empty<LightZone>(); public Renderer[] things = System.Array.Empty<Renderer>(); public Material[] lit = System.Array.Empty<Material>(), dark = System.Array.Empty<Material>(); public GameObject[] glows = System.Array.Empty<GameObject>(); [System.NonSerialized] public Material[][] bright, dim; [System.NonSerialized] public bool off; }
        [System.Serializable] public sealed class Line { public int part; public float from, until; public string words; }

        public MissionFlowController flow; public GuardLookouts lookouts; public MissionLightRules rules; public MissionMasteryTracker mastery; public MissionCheckpoint save; public LongWork work; public float grace = 7f, searchBlind = 10f;
        [Header("Light")] public Room[] rooms = System.Array.Empty<Room>(); public Canvas eyeCanvas; public RawImage eye; public Texture eyeOpen, eyeShut; public Light glow; public GameObject[] torches = System.Array.Empty<GameObject>(); public NPCController[] torchBearers = System.Array.Empty<NPCController>(); [Tooltip("These carry one only after the power cut.")] public int alwaysTorches = 2; public Transform[] fans = System.Array.Empty<Transform>(); public int fansStay = 2;
        [Header("Cutscenes")] public MissionClosingSequence hatchScene, meetingScene, aliveScene; public float lightsOut = 12.7f, generatorAt = 14.5f; public GameObject ceilings, roof; public Bounds roofBox; public Transform[] arriving = System.Array.Empty<Transform>(), leaving = System.Array.Empty<Transform>(); public Vector3[] arriveFrom = System.Array.Empty<Vector3>(), arriveTo = System.Array.Empty<Vector3>(); public float leaveSpeed = 7;
        [Header("The talk")] public Line[] talk = System.Array.Empty<Line>(); public GameObject people; public Transform hatch; public NPCController looker; public Waypoint[] lookRoute = System.Array.Empty<Waypoint>(); public float looksFor = 7;
        [Header("Doors")] public GameObject kitchenShut, kitchenOpen, yardSide, pantrySide, yardSideOpen, pantrySideOpen, sideShut, sideOpen; public Transform frontDoor, boardroomDoor, sideDoor;
        [Header("The search")] public NewRoute[] search = System.Array.Empty<NewRoute>(); public NewRoute lastSearch;
        [Header("Things")] public GameObject records, notes, book; public Material rim;
        [Header("Papers")] public TMP_Text[] named = System.Array.Empty<TMP_Text>(); public Canvas log; public Button logOpen, logClose; public GameObject logPanel; public Paper[] papers = System.Array.Empty<Paper>(); public Canvas banner; public TMP_Text bannerWords;

        public int Power { get; private set; }
        public int Cuts { get; private set; }
        public bool Searching { get; private set; }
        public int Searches { get; private set; }
        public int LookIns { get; private set; }
        public bool Looking { get; private set; }
        public bool IsRook { get; private set; }
        public string Said { get; private set; } = "";
        bool began, lastSent; float sayUntil, nextSay, inside, spin = 1; int heardParts, spoken = -1; AudioSource night, engine, once, murmur; AudioClip clunk, bolt; TMP_Text[] lines; Waypoint[] lookerBack;

        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        Vector3 Here => flow.player.transform.position;
        static void Turn(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave) { const int rate = 22050; int n = (int)(rate * seconds); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(wave(i / (float)rate), -1, 1); int b = 1500; if (seconds > 2) for (int i = 0; i < b; i++) d[i] = Mathf.Lerp(d[n - b + i], d[i], i / (float)b); var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c; }
        AudioSource Loop(AudioClip c, float volume) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.volume = volume; return s; }
        void Awake()
        {
            foreach (var c in new[] { log, banner, eyeCanvas }) if (c != null) c.gameObject.SetActive(false); if (logPanel != null) logPanel.SetActive(false); Turn(ceilings, false); Turn(people, false);
            foreach (var r in rooms) { r.bright = r.things.Select(q => q.sharedMaterials).ToArray(); r.dim = r.bright.Select(ms => ms.Select(m => { int i = System.Array.IndexOf(r.lit, m); return i < 0 ? m : r.dark[i]; }).ToArray()).ToArray(); }
            var dice = new System.Random(19); float N() => (float)dice.NextDouble() * 2 - 1; float h = 0, v = 0;
            // Crickets; a generator behind the kitchen; voices that cannot be understood.
            night = Loop(Clip("Crickets", 4f, t => { float q = t % .62f; return q < .30f ? Mathf.Sin(t * 2 * Mathf.PI * 4300) * Mathf.Max(0, Mathf.Sin(q * 2 * Mathf.PI * 33)) * .07f : 0; }), .5f);
            engine = Loop(Clip("Generator", 2.4f, t => { h += (N() - h) * .1f; return h * .4f + Mathf.Sin(t * 2 * Mathf.PI * 50) * .18f + Mathf.Sin(t * 2 * Mathf.PI * 100) * .10f; }), 0);
            murmur = Loop(Clip("Voices", 6f, t => { v += (N() - v) * .12f; float say = Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 2.5f) * Mathf.Sin(t * 2 * Mathf.PI * .5f)); return (v * .4f + Mathf.Sin(t * 2 * Mathf.PI * (118 + 14 * Mathf.Sin(t * 9))) * .22f) * say; }), 0);
            once = gameObject.AddComponent<AudioSource>(); once.playOnAwake = false; clunk = Clip("Power", .8f, t => (N() * .5f + Mathf.Sin(t * 2 * Mathf.PI * 70) * .6f) * Mathf.Exp(-t * 9)); bolt = Clip("Bolt", .5f, t => { float q = t % .2f; return (N() * .5f + Mathf.Sin(q * 2 * Mathf.PI * 520) * .4f) * Mathf.Exp(-q * 40); });
            foreach (var s in flow.interludes.Append(flow.closing)) if (s != null) Boots(s);
        }
        static void Boots(MissionClosingSequence s) { if (s.actorStaging.All(q => q.animator == s.playerActor)) return; s.actors.SetActive(true); foreach (var q in s.actorStaging) if (q.animator != null && q.animator != s.playerActor) { var g = q.animator.gameObject.AddComponent<MissionCinematicGrounding>(); g.Initialize(q.animator, q.animator.GetComponentsInChildren<SkinnedMeshRenderer>()); q.runtimeGrounding = g; } s.actors.SetActive(false); }
        void Start()
        {
            var who = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; IsRook = who != null && who.id.ToLowerInvariant() == "rook"; if (IsRook) foreach (var l in named) if (l != null && l.text.Contains("alive")) l.text = "";
            lines = flow.interludes.Append(flow.closing).Select(s => s.overlay.transform.Find("Subtitle")?.GetComponentInChildren<TMP_Text>(true)).Where(t => t != null).ToArray(); logOpen.onClick.AddListener(() => ShowLog(!logPanel.activeSelf)); logClose.onClick.AddListener(() => ShowLog(false));
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray(); if (looker != null) lookerBack = looker.waypoints;
            if (save != null && save.Resumed) { began = true; heardParts = 3; SetPower(2, false); StartSearch(); } Doors();
        }
        public void Say(string words, float seconds) { Said = words; bannerWords.text = words; sayUntil = Time.time + seconds; }
        void Tell(string words) { if (Time.time < nextSay && words == Said) return; nextSay = Time.time + 6; Say(words, 4); }
        public void ShowLog(bool on) { logPanel.SetActive(on); foreach (var p in papers) p.page.SetActive(p.stageId == "" || Done(p.stageId)); }
        // Only the nearest guard on duty hears it, and walks over to look.
        public void Loud(Vector3 at)
        {
            at.y = 0; if (NavMesh.SamplePosition(at, out var ground, 4f, NavMesh.AllAreas)) at = ground.position; float near = float.MaxValue; foreach (var g in lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy) near = Mathf.Min(near, Vector3.Distance(g.transform.position, at)); if (near < 200) Sounds.MakeSound(new Sound(at, near + .3f, Sound.SoundType.Interesting, 0, 4f));
        }

        // ---- Light. 0: as it was. 1: nothing. 2: what the generator feeds.
        void SetPower(int to, bool heard)
        {
            if (Power == to) return; if (to == 2) Cuts++; Power = to; if (heard) once.PlayOneShot(clunk);
            foreach (var r in rooms)
            {
                bool off = to == 1 || to == 2 && !r.stays; if (r.off == off) continue; r.off = off; for (int i = 0; i < r.things.Length; i++) if (r.things[i] != null) r.things[i].sharedMaterials = off ? r.dim[i] : r.bright[i]; foreach (var g in r.glows) Turn(g, !off); foreach (var z in r.zones) z.on = !off;
            }
        }
        void StartSearch()
        {
            if (Searching) return; Searching = true; Searches++; Looking = false; foreach (var s in search) if (s.guard != null && !s.guard.isDead) s.guard.StartRoute(s.route); lookouts.Blind(searchBlind);
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return; Staging(); Doors(); bool playing = flow.Initialized && flow.CanAct; Panels(playing); if (!playing) return;
            if (!began) { began = true; lookouts.Blind(grace); }
            if (Done(Talk + "3") && Power == 0 && meetingScene.ReadyToComplete) SetPower(2, false); if (Done(Records) && aliveScene.ReadyToComplete) StartSearch();
            if (Searching && !lastSent && Done(Accounts)) { lastSent = true; if (lastSearch.guard != null && !lastSearch.guard.isDead) lastSearch.guard.StartRoute(lastSearch.route); } Listen(); LookIn(); Hints();
        }
        // ---- The talk goes on only while somebody is near enough to hear it: LongWork keeps the time.
        void Listen()
        {
            var j = work.Current; int part = j != null && j.stageId.StartsWith(Talk) ? j.stageId[j.stageId.Length - 1] - '0' : 0; if (part == 0) { spoken = -1; return; }
            for (int i = 0; i < talk.Length; i++) if (talk[i].part == part && j.done >= talk[i].from && j.done < talk[i].until && spoken != i) { spoken = i; Say(talk[i].words, Mathf.Max(3.5f, talk[i].until - j.done)); }
        }
        // After the first and the second part one guard comes to look into the pantry. The steps are heard first.
        void LookIn()
        {
            int parts = Done(Talk + "3") ? 3 : Done(Talk + "2") ? 2 : Done(Talk + "1") ? 1 : 0;
            if (parts > heardParts) { heardParts = parts; if (parts < 3 && looker != null && !looker.isDead && !looker.SeesPlayer) { Looking = true; LookIns++; inside = 0; looker.StartRoute(lookRoute); Say("Steps. Somebody is coming to look.\nGet behind the shelves.", 5); nextSay = Time.time + 5; } }
            if (!Looking) return; if (looker == null || looker.isDead) { Looking = false; return; } if (looker.SeesPlayer) return; if (Flat(looker.transform.position, lookRoute[lookRoute.Length - 1].transform.position) < 2.4f) inside += Time.deltaTime; if (inside < looksFor) return; Looking = false; looker.StartRoute(lookerBack); Say("The guard has gone.", 3);
        }
        void Doors()
        {
            bool locked = Done(Records) && (!aliveScene.IsPlaying || aliveScene.director.time > 16.4), kitchen = Done(Lock) && !locked, side = Done(Bolts); if (kitchenOpen != null && kitchenOpen.activeSelf != kitchen && began) once.PlayOneShot(bolt); Turn(kitchenOpen, kitchen); Turn(kitchenShut, !kitchen); Turn(yardSide, locked); Turn(yardSideOpen, !locked); Turn(pantrySide, locked); Turn(pantrySideOpen, !locked); Turn(sideShut, !side); Turn(sideOpen, side);
            Turn(records, !Done(Records) && Done(Cabinet)); Turn(notes, !Done(Notes)); Turn(book, !Done(Accounts));
        }
        void Hints()
        {
            if (Flat(Here, frontDoor.position) < 3.2f) Tell("Locked, and too much light. Not this way."); if (Flat(Here, boardroomDoor.position) < 3f) Tell("They are behind this door. Listen from the pantry.");
            if (Searching && (Flat(Here, yardSide.transform.position) < 3.6f || Flat(Here, pantrySide.transform.position) < 3.6f)) Tell("Locked from the inside. Go round through the offices."); if (!Done(Bolts) && !Done(Accounts) && Flat(Here, sideDoor.position) < 2.6f) Tell("Two heavy bolts. That takes time.");
        }

        // ---- Cutscenes
        void Staging()
        {
            float d = Time.deltaTime; var cine = flow.manager.missionCinematic; bool opening = cine != null && cine.IsBlockingGameplay && !(save != null && save.Resumed), end = flow.closing != null && flow.closing.IsPlaying, indoors = flow.interludes.Any(s => s != null && s.IsPlaying);
            float t = opening ? (float)cine.opening.time : 99; for (int i = 0; i < arriving.Length; i++) { float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - i * .5f) / 7)); arriving[i].position = Vector3.Lerp(arriveFrom[i], arriveTo[i], k); }
            if (end) foreach (var g in lookouts.guards) if (g != null && g.gameObject.activeSelf) g.gameObject.SetActive(false); for (int i = 0; i < leaving.Length; i++) { Turn(leaving[i].gameObject, end); if (end) leaving[i].position += leaving[i].forward * leaveSpeed * d; }
            if (meetingScene.IsPlaying) { double m = meetingScene.director.time; if (m > generatorAt) { if (Power != 2) SetPower(2, true); } else if (m > lightsOut && Power == 0) SetPower(1, true); }
            // The roof is for looking at the house from outside; it never stands between the camera and the player.
            Turn(ceilings, indoors); bool lid = opening || end; if (!lid && !indoors) { var cam = Camera.main; if (cam != null) { var to = Here + Vector3.up - cam.transform.position; lid = !roofBox.Contains(new Vector3(Here.x, roofBox.center.y, Here.z)) && !(roofBox.IntersectRay(new Ray(cam.transform.position, to.normalized), out float far) && far < to.magnitude) && !roofBox.Contains(cam.transform.position); } } Turn(roof, lid);
            Turn(people, hatchScene.IsPlaying || meetingScene.IsPlaying || flow.Initialized && !Done(Talk + "3") && Flat(Here, hatch.position) < 15);
            spin = Mathf.MoveTowards(spin, Power == 1 ? 0 : 1, d / 1.4f); for (int i = 0; i < fans.Length; i++) { float s = Power == 2 && i >= fansStay ? 0 : spin; if (s > 0) fans[i].Rotate(0, 300 * s * d, 0, Space.World); }
            for (int i = 0; i < torches.Length; i++) { var g = torchBearers[i]; Turn(torches[i], g != null && !g.isDead && g.gameObject.activeInHierarchy && (i < alwaysTorches || Power == 2)); g.GetComponent<FieldOfView>().ignoresDark = i < alwaysTorches || Power == 2; }
            if (glow != null) glow.transform.position = Here + new Vector3(0, 4.6f, -1.2f);
            bool sound = !flow.manager.MissionEnded && Time.timeScale > 0 || end; foreach (var s in new[] { night, engine, murmur }) if (s.isPlaying != sound) { if (sound) s.Play(); else s.Pause(); }
            engine.volume = Power != 2 ? 0 : .05f + .35f * Mathf.Clamp01(1 - Flat(Here, new Vector3(-13, 0, 80)) / 40); murmur.volume = !flow.Initialized || Done(Talk + "3") ? 0 : .5f * Mathf.Clamp01(1 - Flat(Here, hatch.position) / 12);
        }
        void LateUpdate()
        {
            // The sitting motion has no place of its own: everybody stays in the chair they were given.
            if (people != null && people.activeSelf) foreach (Transform chair in people.transform) if (chair.childCount > 0) chair.GetChild(0).SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            // Nobody sees a picture of themselves and says so.
            if (IsRook && lines != null) foreach (var l in lines) if (l.isActiveAndEnabled && l.text.Contains("alive")) l.text = "";
        }
        void Panels(bool playing)
        {
            if (log.gameObject.activeSelf != playing) { log.gameObject.SetActive(playing); if (!playing) logPanel.SetActive(false); } bool told = playing && Time.time < sayUntil; if (banner.gameObject.activeSelf != told) banner.gameObject.SetActive(told);
            if (eyeCanvas.gameObject.activeSelf != playing) eyeCanvas.gameObject.SetActive(playing); if (!playing || !flow.player.TryGetComponent(out PlayerVisibility seen)) return;
            var e = seen.Lit ? eyeOpen : eyeShut; if (eye.texture != e) eye.texture = e; eye.color = Color.Lerp(new Color(.45f, .62f, .74f, .85f), new Color(1, .84f, .45f, 1), Mathf.InverseLerp(rules.darkSight, 1, seen.SightFactor));
        }
    }
}
