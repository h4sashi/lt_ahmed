using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for CRYPTIC AIRFLOW: the five seals, the search, the empty jetty, the small gate and the bus.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class CrypticSite : MonoBehaviour, ISiteVoice
    {
        public const string Register = "yard-register", Cutters = "seal-cutters", Alarm = "seal-alarm-", Seal = "real-seal", Cache = "take-cache", Chain = "jetty-chain", Jetty = "signal-lamp", Gate = "small-gate", Message = "yard-message", Wrong = "copied-seal-";
        [System.Serializable] public sealed class Paper { public string stageId; public GameObject page; }
        [System.Serializable] public sealed class NewRoute { public NPCController guard; public Waypoint[] route; }

        public MissionFlowController flow; public GuardLookouts lookouts; public MissionMasteryTracker mastery; public MissionCheckpoint save; public float grace = 7f, searchBlind = 10f;
        [Header("Seals")] public AlveoliPit.LeadSeal[] seals = System.Array.Empty<AlveoliPit.LeadSeal>(); public Canvas slipCanvas; public RectTransform closeUp; public RawImage closePicture; public TMP_Text closeNumber, closeTitle; public Texture blank; public float closeReach = 4.4f, lookSeconds = 1f;
        [Header("Cutscenes")] public MissionClosingSequence cacheScene, jettyScene, gateScene; public Vector3 outside, farFromJetty; public float doorsOpen = 1.2f, gateOpens = 15.4f, gateShuts = 8.6f;
        [Header("Guards")] public NPCController[] yardGuards = System.Array.Empty<NPCController>(), late = System.Array.Empty<NPCController>(), streetGuards = System.Array.Empty<NPCController>(); public NewRoute[] search = System.Array.Empty<NewRoute>(); public NewRoute afterJetty;
        [Header("Work")] public GameObject cutters, cachePapers, message, chain, signalLight, jettyBlock; public Transform mainGate, smallGate; public Transform[] leaves = System.Array.Empty<Transform>(); public Transform sealAt, chainAt, gateAt, rattleAt; public Transform[] sealSpots = System.Array.Empty<Transform>(); public float mainSlide = 8.2f;
        [Header("Ending")] public GameObject parkedBus; public Transform movingBus; public float busFrom = 20, busSpeed = 10;
        [Header("Taji")] public Animator[] friends = System.Array.Empty<Animator>(), standIns = System.Array.Empty<Animator>(); public float[] blows = System.Array.Empty<float>(); public float grief = 22;
        [Header("Looks")] public Renderer water; public Transform[] afloat = System.Array.Empty<Transform>(); public Material rim; public Transform sunDisc; public Light glow; public Transform canoe; public float canoeFrom = -43.4f, canoeTo = -31.4f, canoeLands = 3.8f;
        [Header("Papers")] public TMP_Text[] named = System.Array.Empty<TMP_Text>(); public Canvas log; public Button logOpen, logClose; public GameObject logPanel; public Paper[] papers = System.Array.Empty<Paper>(); public Canvas banner; public TMP_Text bannerWords;

        public bool Searching { get; private set; }
        public int Searches { get; private set; }
        public int Snaps { get; private set; }
        public int Rattles { get; private set; }
        public bool InStreet { get; private set; }
        public string Said { get; private set; } = "";
        public string Voice { get; private set; } = "";
        public bool DoorsOpen => open > .9f;
        bool began, heardSiren; float sayUntil, nextSay, open, slide, swing, streetTime; AudioSource lap, motor, once; AudioClip snap, rattle, creak, click, thud, low; TMP_Text[] lines; float[] rest; Vector3 mainShut; MaterialPropertyBlock block; 

        bool AlarmOff => Done(Alarm + "1") && Done(Alarm + "2") && Done(Alarm + "3");
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        Vector3 Here => flow.player.transform.position;
        static void Turn(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave) { const int rate = 22050; int n = (int)(rate * seconds); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(wave(i / (float)rate), -1, 1); int b = 1500; if (seconds > 2) for (int i = 0; i < b; i++) d[i] = Mathf.Lerp(d[n - b + i], d[i], i / (float)b); var c = AudioClip.Create(name, n, 1, rate, false); c.SetData(d, 0); return c; }
        AudioSource Loop(AudioClip c, float volume) { var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.volume = volume; return s; }
        void Awake()
        {
            foreach (var c in new[] { log, banner, slipCanvas }) if (c != null) c.gameObject.SetActive(false); if (logPanel != null) logPanel.SetActive(false);
            foreach (var g in late.Concat(streetGuards)) g.gameObject.SetActive(false); mainShut = mainGate.localPosition; rest = afloat.Select(t => t.position.y).ToArray(); block = new MaterialPropertyBlock();
            var dice = new System.Random(18); float N() => (float)dice.NextDouble() * 2 - 1; float a = 0, b = 0, h = 0;
            // Small waves against the quay; birds far away.
            lap = Loop(Clip("Water and birds", 8f, t => { a += (N() - a) * .07f; b += (a - b) * .2f; float w = b * (.9f + .7f * Mathf.Sin(t * 2 * Mathf.PI / 2f)); foreach (float at in new[] { 1.3f, 1.62f, 5.1f }) { float k = t - at; if (k > 0 && k < .2f) w += Mathf.Sin(k * 2 * Mathf.PI * (2300 - 3200 * k)) * Mathf.Sin(k / .2f * Mathf.PI) * .05f; } return w; }), .5f);
            motor = Loop(Clip("Bus engine", 2.4f, t => { h += (N() - h) * .08f; return h * .5f + Mathf.Sin(t * 2 * Mathf.PI * 55) * .16f + Mathf.Sin(t * 2 * Mathf.PI * 82.5f) * .08f; }), 0);
            once = gameObject.AddComponent<AudioSource>(); once.playOnAwake = false;
            snap = Clip("Seal", .5f, t => (N() * .6f + Mathf.Sin(t * 2 * Mathf.PI * 1700) * .4f) * Mathf.Exp(-t * 24)); click = Clip("Switch", .2f, t => N() * Mathf.Exp(-t * 60) * .7f);
            creak = Clip("Steel doors", 1.9f, t => (Mathf.Sin(t * 2 * Mathf.PI * (190 + 60 * Mathf.Sin(t * 7))) * .25f + N() * .1f) * Mathf.Sin(t / 1.9f * Mathf.PI)); rattle = Clip("Gate", 1.1f, t => { float q = t % .13f; return (N() * .5f + Mathf.Sin(q * 2 * Mathf.PI * 640) * .5f) * Mathf.Exp(-q * 45) * Mathf.Exp(-t * 1.5f); });
            // A dull blow; and, when she falls, one low chord that swells and goes.
            thud = Clip("Blow", .28f, t => (Mathf.Sin(t * 2 * Mathf.PI * (95 - 130 * t)) * .8f + N() * .25f * Mathf.Exp(-t * 60)) * Mathf.Exp(-t * 17));
            low = Clip("Low chord", 11, t => { float v = 0; foreach (float hz in new[] { 110f, 130.8f, 164.8f, 220f }) v += Mathf.Sin(t * 2 * Mathf.PI * hz) + .5f * Mathf.Sin(t * 2 * Mathf.PI * hz * 1.003f); return v * .07f * Mathf.Sin(Mathf.Clamp01(t / 11) * Mathf.PI); });
            foreach (var s in flow.interludes.Append(flow.closing)) if (s != null) Boots(s);
        }
        // Other people in a cutscene stand on their own boots, as the player does.
        static void Boots(MissionClosingSequence s) { if (s.actorStaging.All(q => q.animator == s.playerActor)) return; s.actors.SetActive(true); foreach (var q in s.actorStaging) if (q.animator != null && q.animator != s.playerActor) { bool on = q.animator.gameObject.activeSelf; q.animator.gameObject.SetActive(true); var g = q.animator.gameObject.AddComponent<MissionCinematicGrounding>(); g.Initialize(q.animator, q.animator.GetComponentsInChildren<SkinnedMeshRenderer>()); q.runtimeGrounding = g; q.animator.gameObject.SetActive(on); } s.actors.SetActive(false); }
        void Start()
        {
            // Nobody hears or meets themselves: that voice becomes SOURCE, and somebody else stands at the gate.
            var who = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; string id = who != null ? who.id.ToLowerInvariant() : ""; foreach (var n in new[] { "kenji", "taji" }) if (id == n) Voice = n.ToUpperInvariant();
            foreach (var a in friends) a.gameObject.SetActive(Voice != "TAJI"); foreach (var a in standIns) a.gameObject.SetActive(Voice == "TAJI"); for (int i = 0; i < calls.Length; i++) told[i] = save != null && save.Resumed && Done(calls[i].after);
            foreach (var l in named) if (l != null) l.text = Fill(l.text); lines = flow.interludes.Append(flow.closing).Select(s => s.overlay).Append(flow.manager.missionCinematic.overlay).Select(o => o.transform.Find("Subtitle")?.GetComponentInChildren<TMP_Text>(true)).Where(t => t != null).ToArray();
            logOpen.onClick.AddListener(() => ShowLog(!logPanel.activeSelf)); logClose.onClick.AddListener(() => ShowLog(false));
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray();
            flow.Changed += Changed; if (save != null && save.Resumed) { heardSiren = true; began = true; foreach (var s in seals) { s.broken = Done(s.stageId); if (s.broken && s.lead != null) s.lead.SetActive(false); } open = slide = 1; StartSearch(); }
        }
        void OnDestroy() { if (flow != null) flow.Changed -= Changed; }
        string Fill(string t) => Voice == "" ? t : t.Replace(Voice + " (radio)", "SOURCE (radio)").Replace(Voice + ":", "SOURCE:");
        // In a cutscene two spaces after the name mark somebody else than the player.
        string Heard(string t) => t.Replace(Voice + " (radio)", "SOURCE (radio)").Replace(Voice + ":  ", "SOURCE:  ");
        // She stays on the radio until the gate.
        readonly (string after, string words)[] calls = { (Register, "TAJI (radio): I’m at the small gate. Nobody has looked my way yet."), (Alarm + "1", "TAJI (radio): It went quiet. Was that you? Rook would laugh."), (Cache, "TAJI (radio): You have their names? Then it was worth nineteen days."), (Chain, "TAJI (radio): They are closer now. I’m not leaving without you.") };
        readonly bool[] told = new bool[4]; float callAt; int struck;
        public int Calls { get; private set; }
        void Radio()
        {
            int i = 0; while (i < calls.Length && (told[i] || (i == 1 ? !AlarmOff : !Done(calls[i].after)))) i++; if (i == calls.Length || InStreet) { callAt = Time.time + 4; return; }
            if (Time.time < callAt || Time.time < sayUntil || Time.time < nextSay) return; told[i] = true; Calls++; callAt = Time.time + 8; once.PlayOneShot(click); Say(Fill(calls[i].words), 5);
        }
        void Blows()
        {
            if (!gateScene.IsPlaying) { struck = 0; return; } float t = (float)gateScene.director.time; lap.volume = t > grief - 5 ? .12f : .5f; while (struck < blows.Length && t >= blows[struck]) { if (t - blows[struck] < .25f) once.PlayOneShot(thud); struck++; } if (struck <= blows.Length && t >= grief && !mourned) { mourned = true; if (t < grief + 2) once.PlayOneShot(low, .8f); }
        }
        bool mourned;
        public void Say(string words, float seconds) { Said = words; bannerWords.text = words; sayUntil = Time.time + seconds; }
        void Tell(string words) { if (Time.time < nextSay && words == Said) return; nextSay = Time.time + 6; Say(words, 4); }
        public void ShowLog(bool on) { logPanel.SetActive(on); foreach (var p in papers) p.page.SetActive(p.stageId == "" || Done(p.stageId)); }

        void Changed()
        {
            if (!began) return;
            foreach (var s in seals)
            {
                if (s.broken || !Done(s.stageId)) continue; s.broken = true; if (s.lead != null) s.lead.SetActive(false); Snaps++; once.PlayOneShot(snap); if (s.stageId == Seal) { Say("The seal is off. Open the doors.", 4); continue; }
                Say("A copy. The doors stay shut, and somebody heard that.", 4); nextSay = Time.time + 4; Loud(s.at.position);
            }
            if (AlarmOff && !heardSiren) { heardSiren = true; once.PlayOneShot(click); Say("The seal alarm is off.", 3); }
        }
        // Only the nearest guard on duty hears it, and walks over to look.
        public void Loud(Vector3 at)
        {
            at.y = 0; if (NavMesh.SamplePosition(at, out var ground, 4f, NavMesh.AllAreas)) at = ground.position; float near = float.MaxValue; foreach (var g in lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy) near = Mathf.Min(near, Vector3.Distance(g.transform.position, at)); if (near < 200) Sounds.MakeSound(new Sound(at, near + .3f, Sound.SoundType.Interesting, 0, 4f));
        }
        static void Bring(NPCController g, Waypoint[] route) { if (g == null || g.isDead) return; g.gameObject.SetActive(true); var a = g.GetComponent<NavMeshAgent>(); a.enabled = true; if (route.Length > 0) a.Warp(route[0].transform.position); g.StartRoute(route); }
        // A search, not an alarm: nobody knows where the player is.
        void StartSearch() { if (Searching) return; Searching = true; Searches++; foreach (var s in search) if (s.guard != null && !s.guard.isDead) s.guard.StartRoute(s.route); foreach (var g in late) Bring(g, g.waypoints); lookouts.Blind(searchBlind); }
        void Street()
        {
            if (InStreet) return; InStreet = true; streetTime = 0; foreach (var g in yardGuards.Concat(late)) if (g != null) g.gameObject.SetActive(false); foreach (var g in streetGuards) Bring(g, g.waypoints); lookouts.Blind(6);
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return; Water(); Staging(); Blows(); Props(); bool playing = flow.Initialized && flow.CanAct; Panels(playing); if (!playing) return;
            if (!began) { began = true; lookouts.Blind(grace); }
            if (Done(Cache) && cacheScene.ReadyToComplete) StartSearch(); if (Done(Gate) && gateScene.ReadyToComplete) Street(); Hints(); Radio();
            if (!InStreet) return; streetTime += Time.deltaTime; if (Rattles < 2 && streetTime > (Rattles == 0 ? 6 : 15)) { Rattles++; AudioSource.PlayClipAtPoint(rattle, Vector3.Lerp(rattleAt.position, Here, .55f) + Vector3.up * 2, 1); Say(Rattles == 1 ? "Behind you, they are shaking the gate." : "She never let go of it.", 3); }
        }
        void Props()
        {
            Turn(cutters, !Done(Cutters)); Turn(cachePapers, !Done(Cache) || cacheScene.IsPlaying && cacheScene.director.time < 12); Turn(message, !Done(Message)); Turn(chain, !Done(Chain)); Turn(jettyBlock, !Done(Chain)); Turn(signalLight, Done(Jetty)); Turn(parkedBus, !(flow.closing != null && flow.closing.IsPlaying));
            float d = Time.deltaTime; bool cacheOpen = Done(Cache) && (!cacheScene.IsPlaying || cacheScene.director.time > doorsOpen); if (cacheOpen && open == 0) once.PlayOneShot(creak); open = Mathf.MoveTowards(open, cacheOpen ? 1 : 0, d / (cacheScene.IsPlaying ? 2.2f : .1f)); for (int i = 0; i < leaves.Length; i++) leaves[i].localRotation = Quaternion.Euler(0, (i == 0 ? 1 : -1) * 118 * Mathf.SmoothStep(0, 1, open), 0);
            bool main = Done(Cache) && (!cacheScene.IsPlaying || cacheScene.director.time > gateOpens); slide = Mathf.MoveTowards(slide, main ? 1 : 0, d / (cacheScene.IsPlaying ? 2.6f : .1f)); mainGate.localPosition = mainShut + Vector3.right * mainSlide * Mathf.SmoothStep(0, 1, slide);
            // The small gate: shut, held open when there is no other way, and shut again behind the player.
            bool held = Done(Jetty) && !InStreet && !(Done(Gate) && (!gateScene.IsPlaying || gateScene.director.time > gateShuts)); if (!held && swing > .99f) once.PlayOneShot(rattle); swing = Mathf.MoveTowards(swing, held ? 1 : 0, d / (gateScene.IsPlaying ? 1.3f : .1f)); smallGate.localRotation = Quaternion.Euler(0, 90 + 92 * Mathf.SmoothStep(0, 1, swing), 0);
            
        }
        void Hints()
        {
            if (!Done(Cutters)) { foreach (var s in sealSpots) if (Flat(Here, s.position) < 2.6f) { Tell("It needs a tool. The cutters are by the truck, north-east."); break; } return; }
            if (!AlarmOff) { foreach (var s in sealSpots) if (Flat(Here, s.position) < 2.6f) { Tell("A wire runs from the seal. Cut all three alarm boxes first."); break; } return; }
            if (Done(Cache) && !Done(Chain) && Flat(Here, jettyBlock.transform.position) < 3.6f) Tell("A chain. The winch is on the quay, a little east."); if (!Done(Jetty) && Flat(Here, gateAt.position) < 3.4f) Tell("Locked from outside.");
        }

        // ---- Cutscenes
        void Staging()
        {
            if (jettyScene.IsPlaying && jettyScene.director.time < .5f && afterJetty.guard != null && !afterJetty.guard.isDead && Flat(afterJetty.guard.transform.position, chainAt.position) < 40) { var a = afterJetty.guard.GetComponent<NavMeshAgent>(); if (a.enabled) a.Warp(farFromJetty); afterJetty.guard.StartRoute(afterJetty.route); }
            if (gateScene.IsPlaying && Flat(Here, outside) > 1) { var a = flow.player.GetComponent<NavMeshAgent>(); if (a.enabled) a.Warp(outside); }
            var end = flow.closing; bool leaving = end != null && end.IsPlaying; if (leaving) { foreach (var g in lookouts.guards) if (g != null && g.gameObject.activeSelf) g.gameObject.SetActive(false); var p = movingBus.position; p.x = busFrom + busSpeed * (float)end.director.time; movingBus.position = p; }
            Turn(movingBus.gameObject, leaving); bool sound = !flow.manager.MissionEnded && Time.timeScale > 0 || leaving; if (lap.isPlaying != sound) { if (sound) lap.Play(); else lap.Pause(); } motor.volume = leaving ? .3f : 0; if (motor.isPlaying != leaving) { if (leaving) motor.Play(); else motor.Stop(); }
        }
        void Water()
        {
            if (glow != null) glow.transform.position = Here + new Vector3(0, 4.6f, -1.2f); var open0 = flow.manager.missionCinematic; if (canoe != null) { var p = canoe.position; p.x = open0.IsBlockingGameplay ? Mathf.Lerp(canoeFrom, canoeTo, (float)open0.opening.time / canoeLands) : canoeTo; canoe.position = p; }
            if (water != null) { water.GetPropertyBlock(block); block.SetVector("_BaseMap_ST", new Vector4(1, 1, Time.time * .006f, Time.time * .004f)); water.SetPropertyBlock(block); }
            for (int i = 0; i < afloat.Length; i++) if (afloat[i] != null && !flow.manager.missionCinematic.IsBlockingGameplay) { var p = afloat[i].position; p.y = rest[i] + Mathf.Sin(Time.time * .9f + i * 1.7f) * .05f; afloat[i].position = p; }
        }
        void LateUpdate()
        {
            var view = Camera.main; if (view == null || flow == null) return; if (sunDisc != null) sunDisc.rotation = Quaternion.LookRotation(sunDisc.position - view.transform.position);
            if (lines != null && Voice != "") foreach (var l in lines) if (l.isActiveAndEnabled && l.text.StartsWith(Voice)) l.text = Heard(l.text);
            // Outside, the player's character turns back to the gate.
            if (gateScene.IsPlaying && gateScene.playerActor != null) { float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.4f, 4.4f, (float)gateScene.director.time)); gateScene.playerActor.transform.rotation = Quaternion.Euler(0, Mathf.Lerp(94, 285, k), 0); }
        }
        void Panels(bool playing)
        {
            if (log.gameObject.activeSelf != playing) { log.gameObject.SetActive(playing); if (!playing) logPanel.SetActive(false); } bool told = playing && Time.time < sayUntil; if (banner.gameObject.activeSelf != told) banner.gameObject.SetActive(told);
            bool show = playing && !Done(Seal) && !logPanel.activeSelf; if (slipCanvas.gameObject.activeSelf != show) slipCanvas.gameObject.SetActive(show); if (!show) return;
            AlveoliPit.LeadSeal near = null; foreach (var s in seals) if (Flat(Here, s.at.position) < closeReach && (near == null || Flat(Here, s.at.position) < Flat(Here, near.at.position))) near = s; Turn(closeUp.gameObject, near != null); if (near == null) return;
            if (!flow.player.IsAttacking) near.looked += Time.deltaTime; bool read = near.broken || near.looked >= lookSeconds; closePicture.texture = read ? near.picture : blank; closeNumber.text = read ? near.number : new string('.', 1 + (int)(near.looked * 4) % 3); closeTitle.text = near.broken ? "SEAL BROKEN" : read ? "THIS CONTAINER" : "LOOKING CLOSER"; closePicture.color = near.broken ? new Color(.55f, .55f, .55f) : Color.white;
        }
    }
}
