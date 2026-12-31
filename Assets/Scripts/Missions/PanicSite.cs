using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for PERFORMANCE REVIEW PANIC: the elevator, the two doors of the restricted room, the light switches, the comparison of the two records, the two late guards, the cradle.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class PanicSite : MonoBehaviour
    {
        public const string File = "public-file", Pass = "room-pass", Custody = "custody-record", Compare = "compare-records", Order = "authorization", Roster = "old-roster", Key = "drawer-key", Alarm = "shelf-alarm", Send = "send-records", Motor = "cradle-motor", Minutes = "meeting-notes";
        [System.Serializable] public sealed class Paper { public string stageId; public GameObject page; }
        public MissionFlowController flow; public GuardLookouts lookouts; public MissionLightRules rules; public MissionMasteryTracker mastery; public MissionInteractionPrompt prompt; public MissionCheckpoint save; public RoomLightSwitch[] switches = System.Array.Empty<RoomLightSwitch>();
        public float grace = 7f;
        [Header("More work")] public Transform drawerAt, shelvesAt, alarmAt, motorAt; public GameObject key, notes, alarmLamp, motorLamp, screen; public float alarmNoise = 13, motorNoise = 20; bool alarmHeard, motorHeard;
        [Header("Looks")] public Canvas eyeCanvas; public RawImage eye; public Texture eyeOpen, eyeShut; public Light glow; public GameObject ceilings; public GameObject[] torches = System.Array.Empty<GameObject>(); public NPCController[] torchBearers = System.Array.Empty<NPCController>(); public Material rim;
        [Header("The elevator")] public SlidingDoor elevator; public TMP_Text[] floorNumbers = System.Array.Empty<TMP_Text>(); public GameObject[] power = System.Array.Empty<GameObject>(); public Transform[] elevatorFronts = System.Array.Empty<Transform>();
        [Header("The restricted room")] public SlidingDoor passDoor, insideDoor; public Transform passDoorAt, insideDoorAt; public GameObject lockedLamp, openLamp;
        [Header("Comparing")] public MissionClosingSequence records; public Transform tables; public Canvas compare; public Button dead, alive, later; public Image deadMark, aliveMark; public GameObject[] onTable = System.Array.Empty<GameObject>();
        [Header("Two more guards")] public NPCController[] late = System.Array.Empty<NPCController>(); public Vector3[] lateAt = System.Array.Empty<Vector3>();
        [Header("The way out")] public Transform cradle; public float drop = 1.1f;
        [Header("Papers")] public TMP_Text[] named = System.Array.Empty<TMP_Text>(); public Canvas log; public Button logOpen, logClose; public GameObject logPanel; public Paper[] papers = System.Array.Empty<Paper>(); public Canvas banner; public TMP_Text bannerWords;

        public string Him { get; private set; } = "ROOK";
        public bool Dark { get; private set; }
        public bool Comparing => compare != null && compare.gameObject.activeSelf;
        public bool LateHere { get; private set; }
        public int Arrivals { get; private set; }
        public string Said { get; private set; } = "";
        bool began, bell, foundDead, foundAlive; float sayUntil, nextSay, matched = -1, control; AudioSource once, rain; AudioClip ding; Vector3 cradleAt; float scale = 1;

        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        Vector3 Here => flow.player.transform.position;

        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave) { const int rate = 22050; int n = (int)(rate * seconds); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(wave(i / (float)rate), -1, 1); int b = 1500; if (seconds > 3) for (int i = 0; i < b; i++) d[i] = Mathf.Lerp(d[n - b + i], d[i], i / (float)b); var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c; }
        void Awake()
        {
            foreach (var c in new[] { eyeCanvas, log, compare, banner }) if (c != null) c.gameObject.SetActive(false); if (logPanel != null) logPanel.SetActive(false); if (ceilings != null) ceilings.SetActive(false); foreach (var g in late) g.gameObject.SetActive(false); foreach (var g in onTable) g.SetActive(false); cradleAt = cradle.position;
            Boots(); var dice = new System.Random(16); float a = 0; once = gameObject.AddComponent<AudioSource>(); once.playOnAwake = false; rain = gameObject.AddComponent<AudioSource>(); rain.loop = true; rain.playOnAwake = false; rain.volume = .22f; rain.clip = Clip("Rain on the glass", 6, t => { a += ((float)dice.NextDouble() * 2 - 1 - a) * .32f; return a * .5f; });
            ding = Clip("Elevator bell", 1.6f, t => (Mathf.Sin(t * 2 * Mathf.PI * 1318) * .5f + Mathf.Sin(t * 2 * Mathf.PI * 2637) * .2f) * Mathf.Exp(-t * 3.4f));
        }
        // The two guards from the elevator stand on their own boots, as the player does. Measured once, in the pose they were saved in.
        void Boots()
        {
            if (records == null) return; records.actors.SetActive(true);
            foreach (var s in records.actorStaging) if (s.animator != null && s.animator != records.playerActor) { var g = s.animator.gameObject.AddComponent<MissionCinematicGrounding>(); g.Initialize(s.animator, s.animator.GetComponentsInChildren<SkinnedMeshRenderer>()); s.runtimeGrounding = g; }
            records.actors.SetActive(false);
        }
        void Start()
        {
            var who = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; if (who != null && who.id == "rook") Him = "OPERATIVE 02"; string Fill(string t) => t.Replace("{HIM}", Him).Replace("{He}", Him == "ROOK" ? "Rook" : "Operative 02").Replace("AHMED:", (who != null ? who.displayName.ToUpperInvariant() : "AHMED") + ":");
            foreach (var l in named) if (l != null) l.text = Fill(l.text); foreach (var s in flow.stages) if (s.presentation != null) s.presentation.Objectives = Fill(s.presentation.Objectives); if (TryGetComponent(out EnvironmentalIntel intel)) foreach (var c in intel.cues) { c.text = Fill(c.text); c.then = c.then.Select(Fill).ToArray(); } if (mastery != null) { mastery.narrativeHandoff = Fill(mastery.narrativeHandoff); mastery.completionObjective = Fill(mastery.completionObjective); }
            logOpen.onClick.AddListener(() => ShowLog(!logPanel.activeSelf)); logClose.onClick.AddListener(() => ShowLog(false)); dead.onClick.AddListener(() => Tap(true)); alive.onClick.AddListener(() => Tap(false)); later.onClick.AddListener(CloseCompare);
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray();
            prompt.extraOffer = Offer; prompt.extraPress = Press; if (save != null && save.Resumed) { Dark = true; Come(); alarmHeard = Done(Alarm); motorHeard = Done(Motor); } Power();
        }
        void OnDestroy() { if (Comparing) Time.timeScale = scale; }
        public void Say(string words, float seconds) { Said = words; bannerWords.text = words; sayUntil = Time.time + seconds; }
        public void ShowLog(bool on) { logPanel.SetActive(on); foreach (var p in papers) p.page.SetActive(p.stageId == "" || Done(p.stageId)); }

        // ---- One button for the switches and for the tables
        RoomLightSwitch NearSwitch() => switches.Where(s => s.Offered(Here)).OrderBy(s => Flat(Here, s.at.position)).FirstOrDefault();
        bool AtTables => flow.State(Compare) == ObjectiveState.Active && Flat(Here, tables.position) < 3.4f;
        string Offer() { if (flow.player.IsCarryingBody) return null; if (AtTables) { prompt.extraHold = 0; return "Compare the records"; } if (NearSwitch() == null) return null; prompt.extraHold = 1; return "Lights off"; }
        void Press() { if (AtTables) OpenCompare(); else NearSwitch()?.TurnOff(); }

        // ---- The two records side by side. The game waits.
        public void OpenCompare() { if (Comparing || !AtTables) return; foundDead = foundAlive = false; matched = -1; Marks(); compare.gameObject.SetActive(true); scale = Time.timeScale; Time.timeScale = 0; }
        void CloseCompare() { if (!Comparing || matched >= 0) return; compare.gameObject.SetActive(false); Time.timeScale = scale; }
        void Tap(bool isDead) { if (!Comparing || matched >= 0) return; if (isDead) foundDead = true; else foundAlive = true; Marks(); if (foundDead && foundAlive) matched = 0; }
        void Marks() { deadMark.enabled = foundDead; aliveMark.enabled = foundAlive; }

        void Update()
        {
            if (flow == null || flow.manager == null) return;
            if (Comparing && matched >= 0) { matched += Time.unscaledDeltaTime; if (matched > .7f) { matched = -1; compare.gameObject.SetActive(false); Time.timeScale = scale; flow.stages.First(s => s.objectiveId == Compare).radius = 9000; } }
            if (Comparing && flow.manager.MissionEnded) { compare.gameObject.SetActive(false); }
            Staging(); if (glow != null) glow.transform.position = Here + new Vector3(0, 4.6f, -1.2f);
            for (int i = 0; i < torches.Length; i++) { var g = torchBearers[i]; bool on = g != null && !g.isDead && g.gameObject.activeInHierarchy; if (torches[i] != null && torches[i].activeSelf != on) torches[i].SetActive(on); }
            bool sound = !flow.manager.MissionEnded && Time.timeScale > 0; if (rain.isPlaying != sound) { if (sound) rain.Play(); else rain.Pause(); }
            bool playing = flow.Initialized && flow.CanAct; Panels(playing); if (!playing) return;
            if (!began) { began = true; lookouts.Blind(grace); } control += Time.deltaTime;
            if (Done(Compare) && records.ReadyToComplete && !LateHere) { Dark = true; Power(); Come(); }
            Work(); Doors(); foreach (var g in onTable) if (g.activeSelf != Done(Custody)) g.SetActive(Done(Custody));
        }
        void Come()
        {
            if (LateHere) return; LateHere = true; Arrivals++;
            for (int i = 0; i < late.Length; i++) { var g = late[i]; if (g == null || g.isDead) continue; g.transform.position = lateAt[i]; g.gameObject.SetActive(true); var a = g.GetComponent<NavMeshAgent>(); a.enabled = true; a.Warp(lateAt[i]); g.StartRoute(g.waypoints); }
        }

        // ---- What is locked says so and names the room, and what is loud brings somebody.
        static void Turn(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
        void Work()
        {
            Turn(key, !Done(Key)); Turn(notes, !Done(Minutes)); Turn(alarmLamp, !Done(Alarm)); Turn(motorLamp, Done(Motor)); Turn(screen, Done(Order) && !Done(Send));
            if (!alarmHeard && Done(Alarm)) { alarmHeard = true; Loud(alarmAt, alarmNoise, "The alarm is off. Somebody heard it."); }
            if (!motorHeard && Done(Motor)) { motorHeard = true; Loud(motorAt, motorNoise, "The motor is loud. Get out."); }
            if (!Done(Key) && Flat(Here, drawerAt.position) < 3) Tell("The drawer is locked. The key is in the staff room.");
            if (Done(Pass) && !Done(Alarm) && Flat(Here, shelvesAt.position) < 3) Tell("These shelves have an alarm. Cut its power in the plant room.");
        }
        void Loud(Transform at, float far, string words) { Say(words, 4); nextSay = Time.time + 4; Sounds.MakeSound(new Sound(at.position, far, Sound.SoundType.Interesting, 0, 4)); }

        // ---- Doors
        void Doors()
        {
            // The doors behind the player close, and never open for the player again.
            if (elevator.open && (control > 7 || Flat(Here, elevatorFronts[0].position) > 6)) elevator.open = false;
            bool pass = Done(Pass); if (lockedLamp.activeSelf == pass) { lockedLamp.SetActive(!pass); openLamp.SetActive(pass); }
            if (!passDoor.open && Flat(Here, passDoorAt.position) < (pass ? 6 : 3.6f)) { if (pass) passDoor.open = true; else Tell("Locked. You need a pass."); }
            if (!insideDoor.open && Flat(Here, insideDoorAt.position) < 3.4f) { if (Here.z > insideDoorAt.position.z) insideDoor.open = true; else Tell("This door opens from inside."); }
            if (Dark && elevatorFronts.Any(t => Flat(Here, t.position) < 3.2f)) Tell("No power. Find another way down.");
        }
        void Tell(string words) { if (Time.time < nextSay && words == Said) return; nextSay = Time.time + 6; Say(words, 4); }
        void Power() { foreach (var g in power) if (g != null) g.SetActive(!Dark); }

        // ---- Cutscenes
        void Staging()
        {
            var cine = flow.manager.missionCinematic; bool opening = cine != null && cine.IsBlockingGameplay && !(save != null && save.Resumed); float t = opening ? (float)cine.opening.time : 0; bool inside = false;
            if (opening) { inside = t > 8; Number(Mathf.Clamp(38 + Mathf.FloorToInt(t / 1.05f), 38, 44)); if (t > 7.4f) Ring(); elevator.open = t > 7.9f; } else if (!began) { Number(44); elevator.open = !(save != null && save.Resumed); elevator.Place(elevator.open ? 1 : 0); bell = false; }
            foreach (var s in flow.interludes) if (s != null && s.IsPlaying) inside = true;
            if (records != null && records.IsPlaying)
            {
                float r = (float)records.director.time - 15; if (r > .8f) Ring(); elevator.open = r > 1.3f && r < 5.6f; if (r > 6.5f && !Dark) { Dark = true; Power(); }
            }
            if (ceilings != null && ceilings.activeSelf != inside) ceilings.SetActive(inside);
        }
        void Number(int n) { foreach (var l in floorNumbers) if (l.text != n.ToString()) l.text = n.ToString(); }
        void Ring() { if (bell) return; bell = true; once.PlayOneShot(ding, .8f); }
        void LateUpdate()
        {
            if (flow == null || flow.closing == null || !flow.closing.IsPlaying) return; float t = (float)flow.closing.director.time; var down = Vector3.down * Mathf.Max(0, t - .8f) * drop * Mathf.Clamp01((t - .8f) / 1.2f);
            cradle.position = cradleAt + down; if (flow.closing.playerActor != null) flow.closing.playerActor.transform.position += down;
        }

        void Panels(bool playing)
        {
            if (log.gameObject.activeSelf != playing) { log.gameObject.SetActive(playing); if (!playing) logPanel.SetActive(false); } bool told = playing && Time.time < sayUntil; if (banner.gameObject.activeSelf != told) banner.gameObject.SetActive(told);
            if (eyeCanvas.gameObject.activeSelf != playing) eyeCanvas.gameObject.SetActive(playing); if (!playing || !flow.player.TryGetComponent(out PlayerVisibility seen)) return;
            var e = seen.Lit ? eyeOpen : eyeShut; if (eye.texture != e) eye.texture = e; eye.color = Color.Lerp(new Color(.45f, .62f, .74f, .85f), new Color(1, .84f, .45f, 1), Mathf.InverseLerp(rules.darkSight, 1, seen.SightFactor));
        }
    }
}
