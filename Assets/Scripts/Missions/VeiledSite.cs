using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for VEILED SURGE: the numbered doors, the archive, the names on the pages, the search team, the few real lights and the papers one can read again.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class VeiledSite : MonoBehaviour
    {
        public const string Door = "open-archive", Read = "read-record", Quiet = "leave-quietly", Lose = "lose-the-team", Copy = "second-copy", Unseen = "unseen-exit", Wrong = "wrong-door",
            Overhear = "overhear", CaseKey = "case-key", List = "loading-list", Filter = "clear-filter", Generator = "start-generator", Board = "power-board", Shelf = "shelf-", Radio = "field-radio", Talk = "team-talk", Key = "car-key-", Keys = "car-keys", Wire = "cut-wire",
            LockKey = "lock-key", Alarm = "alarm-", Alarms = "alarms-off", Fuel = "fuel-can", Pour = "fill-generator", Fuse = "runway-", Dark = "runway-dark", Jam = "jam-radio";
        public const int Right = 16;
        [System.Serializable] public sealed class Container { public int number; public Transform at, left, right; [Tooltip("What lies behind a wrong door.")] public string cargo = ""; [Tooltip("Drawn only while the door stands open.")] public GameObject load; [System.NonSerialized] public float opened = -1; [System.NonSerialized] public bool banged; }
        [System.Serializable] public sealed class Lamp { public LightZone zone; public Transform bulb; public GameObject[] shine = System.Array.Empty<GameObject>(); public Color color = Color.white; public float power = 24; [Tooltip("Burns only while the archive is open.")] public bool archive; }
        [System.Serializable] public sealed class Round { public Waypoint[] stops; }

        public MissionFlowController flow; public GuardLookouts lookouts; public MissionLightRules rules; public MissionInteractionPrompt prompt; public MissionMasteryTracker mastery; public AirfieldWork work; public SearchlightSweep sweep;

        [Header("Doors")]
        public Container[] doors = System.Array.Empty<Container>(); [Tooltip("Marks the lane on the map until the player stands at the right door, so the map never tells which one it is.")] public Transform doorPoint; public Vector3 parked; public float reach = 3f, swing = 168f; public GameObject blocker; public Transform desk;
        public int WrongDoors { get; private set; }
        /// <summary>No door opens before the officer's keys are taken and the alarm is off.</summary>
        public bool Locked => !Done(LockKey) || !Done(Alarms);
        float nextLocked;
        public bool Opened { get; private set; }

        [Header("Light")]
        public Lamp[] lamps = System.Array.Empty<Lamp>(); public Light[] near = System.Array.Empty<Light>(); public float lampReach = 26f; public Light glow; float glowPower;
        public Material rim; public GameObject[] torches = System.Array.Empty<GameObject>(); public NPCController[] torchBearers = System.Array.Empty<NPCController>();
        public Canvas eyeCanvas; public RawImage eye; public Texture eyeOpen, eyeShut;

        [Header("The records")]
        public Canvas book; public Button bookRecord, bookClose; public TMP_Text bookList; public MissionClosingSequence refusal, doorScene;
        [Tooltip("Labels with {NAME} and {FROM}: the character being played, and whoever sent the first order.")] public TMP_Text[] named = System.Array.Empty<TMP_Text>();
        public Canvas log; public Button logOpen, logClose; public GameObject logPanel; public Paper[] papers = System.Array.Empty<Paper>();
        [System.Serializable] public sealed class Paper { public string stageId; public GameObject page; }

        [Header("The search team")]
        public NPCController[] team = System.Array.Empty<NPCController>(); public Vector3[] gate = System.Array.Empty<Vector3>(); public Waypoint[] via; public Round[] search = System.Array.Empty<Round>(); public NPCController[] lane = System.Array.Empty<NPCController>(); public Round[] laneSearch = System.Array.Empty<Round>();
        public Vector3 archiveDoor, laneEnd; public float laneEndReach = 5f, behindRow = 70f, unseenFor = 5f, grace = 10f;
        public bool Sent { get; private set; }
        public float SentTime { get; private set; }
        public float Hidden { get; private set; }
        bool[] there; bool warped, clicked, touching; int seenBefore = -1;

        [Header("Dust and words")]
        public Transform dust; public Transform[] fans = System.Array.Empty<Transform>(); public Canvas messages; public TMP_Text messageLabel; public MissionClosingSequence[] indoor = System.Array.Empty<MissionClosingSequence>();
        public Vector3 Eye { get; private set; }
        public string PlayerName { get; private set; } = "AHMED";
        public bool ByHangars { get; private set; }
        float wordsUntil; bool began, told; AudioSource wind, hum, once; AudioClip bang, creak, click;
        const string Routes = "cold-state.veiled-surge.routes";

        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        Vector3 Here => flow.player.transform.position;
        public bool ReadyToRead => flow.State(Read) == ObjectiveState.Active;
        public string Heading => !Done(Door) ? "01 / Find the container with the records" : !Done(Read) ? "02 / Read the record" : !Done(Lose) ? "03 / Get away from the team" : "04 / Reach the trees north of the runway";
        public string Hint => !Done(Door) ? (Done(List) && Done(Board) ? "List: north row, even number. Board: 13, 16, 17, 24." : "Try the doors along the lane.") : !Done(Read) ? "Open the records on the desk." : !Done(Lose) ? "To the east end, or behind the north row. Unseen for 5 s." : "The trees are in the north-west.";

        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave, int blend = 0)
        {
            const int rate = 22050; int n = (int)(rate * seconds); var data = new float[n + blend]; for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate);
            for (int i = 0; i < blend; i++) data[i] = Mathf.Lerp(data[n + i], data[i], i / (float)blend); var clip = AudioClip.Create(name, n, 1, rate, false); clip.SetData(data.Take(n).Select(v => Mathf.Clamp(v, -1, 1)).ToArray(), 0); return clip;
        }
        void Awake()
        {
            foreach (var c in new[] { messages, eyeCanvas, book, log }) if (c != null) c.gameObject.SetActive(false); if (logPanel != null) logPanel.SetActive(false); if (glow != null) { glowPower = glow.intensity; glow.intensity = 0; } foreach (var l in near) l.intensity = 0; there = new bool[team.Length]; foreach (var g in team) g.gameObject.SetActive(false);
            var dice = new System.Random(14); float a = 0, b = 0, c2 = 0; float D() => (float)dice.NextDouble() * 2 - 1;
            wind = Source(Clip("Dry wind", 9, t => { a += (D() - a) * .06f; b += (a - b) * .09f; return b * (2.1f + .9f * Mathf.Sin(t * .7f)); }, 3000), .5f); hum = Source(Clip("Cooling fans", 2, t => { c2 += (D() - c2) * .2f; return Mathf.Sin(2 * Mathf.PI * 50 * t) * .22f + Mathf.Sin(2 * Mathf.PI * 100 * t) * .16f + c2 * .12f; }, 500), 0); once = Source(null, 1); once.loop = false;
            bang = Clip("Container door", .9f, t => { float e = Mathf.Exp(-t * 9); return (Mathf.Sin(2 * Mathf.PI * 74 * t) * .6f + Mathf.Sin(2 * Mathf.PI * 187 * t) * .3f + Mathf.Sin(2 * Mathf.PI * 421 * t) * .14f) * e + D() * .5f * Mathf.Exp(-t * 34); }); creak = Clip("Hinge", 1.1f, t => Mathf.Sin(2 * Mathf.PI * (210 + 60 * Mathf.Sin(t * 5)) * t) * .10f * (Mathf.Sin(t * 70) > .1f ? 1 : .2f) * Mathf.Clamp01(t * 8) * Mathf.Clamp01((1.1f - t) * 4)); click = Clip("Radio off", .2f, t => D() * .5f * Mathf.Exp(-t * 80) + Mathf.Sin(2 * Mathf.PI * 900 * t) * .4f * Mathf.Exp(-t * 60));
        }
        AudioSource Source(AudioClip clip, float volume) { var s = gameObject.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.playOnAwake = false; s.volume = volume; return s; }
        void Start()
        {
            flow.Changed += Changed; var who = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; bool sender = who != null && who.id == "switch"; if (who != null && !string.IsNullOrEmpty(who.displayName)) PlayerName = who.displayName.ToUpperInvariant().Replace("LT. ", "");
            string Fill(string t) => t.Replace("{NAME}", PlayerName).Replace("{FROM}", sender ? "SIGNALS" : "SWITCH").Replace("AHMED:", (who != null ? who.displayName.ToUpperInvariant() : "AHMED") + ":");
            foreach (var l in named) if (l != null) l.text = Fill(l.text); if (TryGetComponent(out EnvironmentalIntel intel)) foreach (var c in intel.cues) { c.text = Fill(c.text); c.then = c.then.Select(Fill).ToArray(); }
            prompt.extraOffer = Offer; prompt.extraPress = Press; if (bookRecord != null) bookRecord.onClick.AddListener(OpenRecord); if (bookClose != null) bookClose.onClick.AddListener(() => book.gameObject.SetActive(false));
            if (logOpen != null) logOpen.onClick.AddListener(() => ShowLog(!logPanel.activeSelf)); if (logClose != null) logClose.onClick.AddListener(() => ShowLog(false));
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray();
        }
        void OnDestroy() { if (flow != null) flow.Changed -= Changed; }

        // ---- Doors
        public Container Nearest { get { Container best = null; float d = reach; foreach (var c in doors) { float q = Flat(Here, c.at.position); if (q < d) { d = q; best = c; } } return best; } }
        string Offer()
        {
            prompt.extraHold = 0; if (ReadyToRead && !book.gameObject.activeSelf && Flat(Here, desk.position) < 2.6f) return "Open the records";
            var c = Done(Door) ? null : Nearest; if (c == null || c.number == Right || c.opened >= 0 || Locked) return null; prompt.extraHold = 3; return "Open " + c.number;
        }
        void Press() { if (ReadyToRead) { OpenBook(); return; } var c = Nearest; if (c != null && c.number != Right) TryDoor(c); }
        // Ordinary cargo. The door falls shut again, and whoever is near comes to look.
        public void TryDoor(Container c) { if (c.opened >= 0 || c.number == Right || Done(Door) || Locked) return; WrongDoors++; c.opened = 0; c.banged = false; if (c.load != null) c.load.SetActive(true); once.PlayOneShot(creak, .8f); Say("Container " + c.number + ": " + c.cargo, 4); work.Complete(Wrong); }
        static void Swing(Container c, float k, float angle) { if (c.left != null) c.left.localRotation = Quaternion.Euler(0, angle * k, 0); if (c.right != null) c.right.localRotation = Quaternion.Euler(0, -angle * k, 0); }
        void Doors()
        {
            foreach (var c in doors)
            {
                if (c.opened < 0) continue; c.opened += Time.deltaTime; if (c.number == Right) { Swing(c, Mathf.SmoothStep(0, 1, c.opened / 2.6f), swing); continue; }
                float k = c.opened < .9f ? Mathf.SmoothStep(0, 1, c.opened / .9f) : c.opened < 2.5f ? 1 : Mathf.Clamp01(1 - (c.opened - 2.5f) / .28f); Swing(c, k, 78);
                if (c.opened > 2.78f && !c.banged) { c.banged = true; once.PlayOneShot(bang); Sounds.MakeSound(new Sound(c.at.position, 12, Sound.SoundType.Interesting, 0, 4f)); } if (c.opened > 3.2f) { c.opened = -1; if (c.load != null) c.load.SetActive(false); }
            }
        }
        void Changed()
        {
            if (Done(Door) && !Opened)
            {
                Opened = true; var c = doors.First(d => d.number == Right); c.opened = began ? 0 : 9; if (began) once.PlayOneShot(creak); if (blocker != null) blocker.SetActive(false);
            }
        }

        // ---- Records and papers
        public void OpenBook()
        {
            if (!ReadyToRead) return; book.gameObject.SetActive(true); var c = LtAhmed.Progression.CampaignProgressionManager.Current; var catalog = LtAhmed.Progression.CampaignProgressionManager.Catalog; if (bookList == null || catalog == null) return;
            // Only what the player has finished stands in the history. LARYNX LABYRINTH is always there: without it nobody would be here.
            var names = catalog.missions.Where(m => m != null && m.campaignOrder < 14 && m.displayName != "LARYNX LABYRINTH" && c != null && c.Ready && c.GetMissionState(m.missionId) == LtAhmed.Progression.MissionState.Completed).OrderBy(m => m.campaignOrder).Select(m => m.displayName + "   <color=#8A7E6A>SEALED</color>").ToArray(); bookList.text = names.Length > 0 ? string.Join("\n", names) : "<color=#8A7E6A>ALL OTHER RECORDS: SEALED</color>";
        }
        public void OpenRecord() { if (!ReadyToRead) return; book.gameObject.SetActive(false); work.Complete(Read); }
        public void ShowLog(bool on) { logPanel.SetActive(on); foreach (var p in papers) p.page.SetActive(Done(p.stageId)); }

        void Update()
        {
            if (flow == null || flow.manager == null) return; Air(); Lights(); Doors(); Staging();
            for (int i = 0; i < torches.Length; i++) { var g = torchBearers[i]; bool on = g != null && !g.isDead && g.gameObject.activeInHierarchy; if (torches[i] != null && torches[i].activeSelf != on) torches[i].SetActive(on); }
            bool playing = flow.Initialized && flow.CanAct; Panels(playing); if (!playing) return;
            if (!began) { began = true; lookouts.Blind(grace); if (Done(Read)) told = true; } if (!told && rules.Lit(Here)) { told = true; Say("Guards see less far in the dark.", 7); }
            var door = Nearest; if (door != null && !Done(Door) && Locked && Time.time > nextLocked) { nextLocked = Time.time + 14; Say(!Done(LockKey) ? "Locked. The duty officer has the keys. He is by the tower." : "This door is wired to the alarm.\nSwitch off all three alarm boxes first.", 5); }
            bool right = door != null && door.number == Right && !Done(Door) && !Locked; doorPoint.position = right ? door.at.position : Done(Door) ? archiveDoor : parked;
            if (book.gameObject.activeSelf && Flat(Here, desk.position) > 3) book.gameObject.SetActive(false);
            if (!Done(Read) || refusal != null && !refusal.ReadyToComplete) return;
            if (!Sent) Send(); SentTime += Time.deltaTime; March(); Leaving();
        }

        // ---- After the refusal
        void Send()
        {
            Sent = true; sweep.Switch(false); sweep.Switch(true); lookouts.Blind(grace); seenBefore = lookouts.guards.Sum(g => g.PlayerDetectionCount); Say("RADIO: Three men to the containers. Light on the lane.", 7);
            for (int i = 0; i < team.Length; i++) { var g = team[i]; if (g == null || g.isDead) continue; g.transform.position = gate[i]; g.gameObject.SetActive(true); var a = g.GetComponent<NavMeshAgent>(); a.enabled = true; a.Warp(gate[i]); g.StartRoute(new[] { via[i] }); }
            for (int i = 0; i < lane.Length; i++) if (lane[i] != null && !lane[i].isDead) lane[i].StartRoute(laneSearch[i].stops);
        }
        void March() { for (int i = 0; i < team.Length; i++) { var g = team[i]; if (there[i] || g == null || g.isDead || g.enemyState != EnemyState.Patrol || Flat(g.transform.position, via[i].transform.position) > 2.4f) continue; there[i] = true; g.StartRoute(search[i].stops); } }
        void Leaving()
        {
            var p = Here; bool seen = lookouts.guards.Any(g => g != null && !g.isDead && g.gameObject.activeInHierarchy && (g.SeesPlayer || g.enemyState == EnemyState.Chase)); Hidden = seen ? 0 : Hidden + Time.deltaTime;
            if (flow.State(Lose) == ObjectiveState.Active && Hidden >= unseenFor && (Flat(p, laneEnd) < laneEndReach || p.x > laneEnd.x - 3 && p.z < laneEnd.z || p.z > behindRow || p.z < 13.5f && p.x > 48)) work.Complete(Lose);
            // The two ways part before the field radio is taken. After that everybody has to cross to the mast and the runway.
            if (!Done(Radio)) { if (p.z > 68 && p.x > 90) ByHangars = true; else if (p.z < 30) ByHangars = false; }
            if (mastery != null && !touching) mastery.extraAchieved = RoutesTaken != 0 && (RoutesTaken | Way) == 3;
            if (flow.State(Unseen) == ObjectiveState.Active && flow.RequirementsSatisfied && Flat(p, flow.extraction.transform.position) < 16 && lookouts.guards.Sum(g => g.PlayerDetectionCount) == seenBefore) work.Complete(Unseen);
        }
        // The other way out is noticed the first time somebody has finished by both.
        public static int RoutesTaken { get => PlayerPrefs.GetInt(Routes, 0); set { if (value == 0) PlayerPrefs.DeleteKey(Routes); else PlayerPrefs.SetInt(Routes, value); } }
        void Staging()
        {
            if (refusal != null && refusal.IsPlaying)
            {
                float t = (float)refusal.director.time; if (!warped) { warped = true; flow.player.GetComponent<NavMeshAgent>().Warp(archiveDoor); flow.player.transform.rotation = Quaternion.Euler(0, 180, 0); }
                if (t > 27.7f && !clicked) { clicked = true; once.PlayOneShot(click); } if (t > 31.2f) { sweep.Switch(true); sweep.Aim(Vector3.Lerp(new Vector3(58, 0, 34), sweep.points[0], Mathf.SmoothStep(0, 1, (t - 31.8f) / 3.4f))); }
            }
            else if (flow.closing != null && flow.closing.IsPlaying)
            {
                float t = (float)flow.closing.director.time; sweep.Aim(Vector3.Lerp(new Vector3(62, 0, 82), new Vector3(20, 0, 88), Mathf.SmoothStep(0, 1, t / 8)));
                Remember();
            }
            // Skipped before it could begin: the way is remembered all the same.
            else if (flow.manager.MissionSucceeded) Remember();
        }
        int Way => ByHangars ? 2 : 1;
        void Remember() { if (touching) return; touching = true; RoutesTaken |= Way; }

        // ---- Looks
        void Panels(bool playing)
        {
            if (messages != null) { bool speak = playing && Time.time < wordsUntil; if (messages.gameObject.activeSelf != speak) messages.gameObject.SetActive(speak); }
            if (!playing && book.gameObject.activeSelf) book.gameObject.SetActive(false); if (log != null) { bool some = playing && papers.Any(p => Done(p.stageId)); if (log.gameObject.activeSelf != some) { log.gameObject.SetActive(some); if (!some) logPanel.SetActive(false); } }
            if (eyeCanvas == null) return; if (eyeCanvas.gameObject.activeSelf != playing) eyeCanvas.gameObject.SetActive(playing); if (!playing || !flow.player.TryGetComponent(out PlayerVisibility seen)) return;
            var t = seen.Lit ? eyeOpen : eyeShut; if (eye.texture != t) eye.texture = t; float k = Mathf.InverseLerp(rules.darkSight, 1, seen.SightFactor); eye.color = Color.Lerp(new Color(.45f, .62f, .74f, .85f), new Color(1, .84f, .45f, 1), k);
        }
        void Lights()
        {
            var at = Eye; bool playing = flow.CanAct; if (glow != null) { glow.transform.position = Here + new Vector3(0, 4.4f, -1.2f); glow.intensity = Mathf.MoveTowards(glow.intensity, playing ? glowPower : 0, glowPower * 3 * Time.deltaTime); }
            foreach (var l in lamps) if (l.archive && l.zone != null && l.zone.on != Opened) { l.zone.on = Opened; foreach (var g in l.shine) if (g != null) g.SetActive(Opened); }
            // With the tower light on, one lamp fewer is real: never more than four lights at once.
            int most = sweep != null && sweep.On ? 1 : near.Length; var want = lamps.Where(l => l.bulb != null && (!l.archive || Opened)).OrderBy(l => Flat(l.bulb.position, at)).Take(most).ToList();
            var free = near.Where(q => !want.Any(l => (l.bulb.position - q.transform.position).sqrMagnitude < .01f)).ToList(); var open = want.Where(l => !near.Any(q => (l.bulb.position - q.transform.position).sqrMagnitude < .01f)).ToList();
            foreach (var q in near) { var l = want.FirstOrDefault(w => (w.bulb.position - q.transform.position).sqrMagnitude < .01f); float to = l == null ? 0 : l.power * Mathf.Clamp01((lampReach - Flat(l.bulb.position, at)) / 6); if (l != null) q.color = l.color; q.intensity = Mathf.MoveTowards(q.intensity, to, 70 * Time.deltaTime); q.enabled = q.intensity > .01f; }
            for (int i = 0; i < free.Count && i < open.Count; i++) if (free[i].intensity <= .01f) free[i].transform.position = open[i].bulb.position;
        }
        // Dust is only a look. It drifts round whoever is being watched.
        void Air()
        {
            bool on = Time.timeScale > 0 && !flow.manager.MissionEnded; if (on != wind.isPlaying) { if (on) { wind.Play(); hum.Play(); } else { wind.Pause(); hum.Pause(); } }
            bool scene = !flow.CanAct && !flow.manager.MissionEnded, cooled = flow.Initialized && Done(Generator); foreach (var f in fans) if (cooled) f.Rotate(0, 0, 420 * Time.deltaTime, Space.Self); float close = fans.Length == 0 ? 99 : fans.Min(f => Flat(f.position, Here)); hum.volume = Mathf.MoveTowards(hum.volume, cooled ? .30f * Mathf.Clamp01(1 - close / 16) : 0, Time.deltaTime * .4f);
            var cam = Camera.main; if (cam == null) return; var d = cam.transform.forward; d.y = 0; d = d.sqrMagnitude > .01f ? d.normalized : Vector3.forward; var at = scene ? cam.transform.position + d * 14 : Here + d * 2; at.y = 0; Eye = at; if (dust != null) dust.position = at + Vector3.up * (scene ? Mathf.Max(4, cam.transform.position.y) : 5);
        }
        public void Say(string text, float length) { wordsUntil = Time.time + length; if (messageLabel != null) messageLabel.text = text; }
    }
}
