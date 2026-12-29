using System.Linq;
using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for KEYBOARD KAMIKAZE 1: the generator, the terminal in the plane, the archive and the inspection.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class KeyboardStation : MonoBehaviour
    {
        public const string Edge = "reach-station", Power = "start-generator", Lit = "power-on", Terminal = "reach-terminal", Open = "open-archive", Copy = "keep-copy", Sent = "send-report", Wait = "wait-out", Data = "second-dataset", North = "north-stones";
        [System.Serializable] public sealed class Shift { public NPCController guard; public Waypoint[] way = System.Array.Empty<Waypoint>(), post = System.Array.Empty<Waypoint>(); [System.NonSerialized] public bool sent, home, visited; }

        public MissionFlowController flow;
        public MissionCheckpoint checkpoint;
        public GuardLookouts lookouts;

        [Header("Power")]
        public float holdSeconds = 3f, coughSeconds = 8f, bootSeconds = 20f, reach = 3.6f;
        [Tooltip("Camp lamps, camp screens, plane: switched on one after the other.")]
        public GameObject[] lit = System.Array.Empty<GameObject>(), dark = System.Array.Empty<GameObject>();
        public MissionClosingSequence lightsScene, readScene, copyScene;
        public float[] lightMoments = { 1.2f, 2.8f, 4.6f };
        public AudioSource engine, powerUp, radio, footsteps;
        public Shift[] searchers = System.Array.Empty<Shift>();
        public TMP_Text terminalScreen;
        public float HoldProgress { get; private set; }
        public int LightSteps { get; private set; }
        public int Starts { get; private set; }
        float coughUntil, booted = -1, boot;
        public bool TerminalReady => boot >= bootSeconds;

        [Header("Archive")]
        [TextArea] public string[] pages = System.Array.Empty<string>();
        public float copySeconds = 4f;
        public float CopyProgress { get; private set; }
        public int Page { get; private set; }
        public bool ReadAll { get; private set; }
        public bool ScreenOpen => panel != null && panel.gameObject.activeSelf;

        [Header("Inspection")]
        public Shift inspection;
        public float freeDistance = 20f;
        public Bounds plane;
        public Vector3 door;
        public bool Inspecting { get; private set; }
        public bool InspectorInside { get; private set; }
        public float WarnedAt { get; private set; } = -1;
        public float EnteredAt { get; private set; } = -1;
        public float LeftAt { get; private set; } = -1;
        int detectionsBefore; float quietUntil;

        [Header("Crossings and start")]
        public Bounds northStones;
        public Shift firstGuard;
        public float firstGuardWait = 15f, startGrace = 10f;
        float played; bool graceGiven;

        [Header("If the player is Kairo")]
        public GameObject kairoPicture;
        public TMP_Text[] subtitles = System.Array.Empty<TMP_Text>();
        bool playingAsKairo;

        [Header("Scenery")]
        public Transform river, fall;
        public float riverLoop = 24f, fallLoop = 6f;

        public Canvas messages; public TMP_Text messageLabel;
        string words = ""; float wordsUntil;
        Canvas ui; RectTransform panel; TMP_Text title, count, body, copyLabel, note; ColdShape copyPlate, sendPlate, copyFill; Button next, back, reopen; HoldButton hold; bool closedByPlayer; int shownPage = -1;

        MissionStage Stage(string id) => flow.stages.First(s => s.objectiveId == id);
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        bool Active(string id) => flow.State(id) == ObjectiveState.Active;
        static bool Near(Vector3 a, Vector3 b, float d) { a.y = b.y = 0; return (a - b).sqrMagnitude < d * d; }
        bool AtTerminal => Near(flow.player.transform.position, Stage(Open).destination.position, reach);

        void Awake() { ShowLight(0); if (messages != null) messages.gameObject.SetActive(false); BuildScreen(); }
        void OnEnable() { if (flow != null) flow.Changed += Refresh; }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; }
        void Start()
        {
            var active = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; playingAsKairo = active != null && active.id == "kairo";
            if (kairoPicture != null) kairoPicture.SetActive(!playingAsKairo);
            if (playingAsKairo && flow.manager.missionMastery != null) flow.manager.missionMastery.completionObjective = flow.manager.missionMastery.completionObjective.Replace("KAIRO", "SOURCE");
        }

        void Refresh()
        {
            // After a retry everything is already running.
            if (checkpoint != null && checkpoint.Resumed && Done(Lit) && booted < 0)
            {
                booted = Time.time; boot = bootSeconds; ShowLight(3); if (engine != null) engine.Play();
                if (searchers.Length > 0) { var last = searchers[searchers.Length - 1]; foreach (var s in searchers) s.sent = s.home = true; last.guard.StartRoute(last.post); }
                lookouts.Blind(startGrace); graceGiven = true;
            }
            if (Done(Copy)) StoryFacts.Record(StoryFacts.PrivateCopy);
        }

        void Update()
        {
            if (flow == null || flow.manager == null || !flow.Initialized) return;
            bool playing = flow.CanAct;
            if (playing) { played += Time.deltaTime; FirstMinutes(); Generator(); TerminalStart(); Searchers(); Inspection(); Crossing(); }
            ScreenState(playing);
            // The lights come on in front of the camera, and at once if the scene is skipped.
            if (Done(Lit) && LightSteps < 3)
            {
                float t = lightsScene != null && lightsScene.IsPlaying ? (float)lightsScene.director.time : 99;
                int now = lightMoments.Count(m => t >= m); if (now > LightSteps) { ShowLight(now); Play(powerUp); }
            }
            bool speak = playing && words != "" && Time.time < wordsUntil;
            if (messages != null && messages.gameObject.activeSelf != speak) messages.gameObject.SetActive(speak);
        }
        void FirstMinutes()
        {
            if (!graceGiven) { graceGiven = true; lookouts.Blind(startGrace); }
            if (firstGuard.guard != null && !firstGuard.sent && played > firstGuardWait) { firstGuard.sent = true; if (!firstGuard.guard.isDead) firstGuard.guard.StartRoute(firstGuard.post); }
        }

        // ---- Generator: hold for three seconds, it coughs for eight, then it catches. It never stops again.
        void Generator()
        {
            if (!Done(Power) || Done(Lit)) return;
            var at = Stage(Power).destination.position;
            if (coughUntil == 0)
            {
                if (Near(flow.player.transform.position, at, reach)) { HoldProgress += Time.deltaTime; Say("STARTING THE GENERATOR  " + Mathf.Min(100, Mathf.RoundToInt(HoldProgress / holdSeconds * 100)) + "%", .4f); }
                else Say("Go back to the generator. It has not started.", .4f);
                if (HoldProgress < holdSeconds) return;
                Starts++; coughUntil = Time.time + coughSeconds; if (engine != null) { engine.pitch = .55f; engine.Play(); }
                Say("It is coughing. They will hear it when it catches: get away.", 5f); return;
            }
            if (engine != null) engine.pitch = .55f + .25f * Mathf.PerlinNoise(Time.time * 5f, 0);
            if (Time.time < coughUntil) return;
            if (engine != null) engine.pitch = 1; booted = Time.time;
            Sounds.MakeSound(new Sound(at, 6f, Sound.SoundType.Interesting, 0, 4f));
            Stage(Lit).radius = 400f;
        }
        void TerminalStart()
        {
            if (Done(Lit)) { if (booted < 0) booted = Time.time; boot += Time.deltaTime; }
            var archive = Stage(Open); archive.radius = TerminalReady ? 3f : .01f;
            if (terminalScreen != null)
            {
                string text = LightSteps < 3 ? "" : !TerminalReady ? "STARTING\n" + Mathf.CeilToInt(bootSeconds - boot) + " s" : Done(Sent) ? "REPORT\nSENT" : "ARCHIVE\nREADY";
                if (terminalScreen.text != text) terminalScreen.text = text;
            }
            if (Active(Open) && !TerminalReady && AtTerminal) Say("THE TERMINAL IS STARTING. " + Mathf.CeilToInt(bootSeconds - boot) + " seconds.", .4f);
        }
        void ShowLight(int steps)
        {
            LightSteps = steps;
            for (int i = 0; i < lit.Length; i++) if (lit[i] != null) lit[i].SetActive(i < steps);
            for (int i = 0; i < dark.Length; i++) if (dark[i] != null) dark[i].SetActive(i >= steps);
        }
        // ---- Three guards walk to the noise, search, and go back. The last one stays. They never teleport.
        void Searchers()
        {
            if (!Done(Lit) || lightsScene != null && !lightsScene.ReadyToComplete) return;
            foreach (var s in searchers) Walk(s);
        }
        static void Walk(Shift s)
        {
            if (s.guard == null || s.guard.isDead) return;
            if (!s.sent) { s.sent = true; s.guard.StartRoute(s.way.Concat(s.post).ToArray()); return; }
            var at = s.guard.transform.position; if (!s.visited && Near(at, s.way[s.way.Length - 1].transform.position, 2.5f)) s.visited = true;
            // Once he has searched and set off, his route is his post alone: a guard who gives way to another turns back to an earlier stop.
            if (s.visited && !s.home && !Near(at, s.way[s.way.Length - 1].transform.position, 3f)) { s.home = true; s.guard.StartRoute(s.post); }
        }

        // ---- G11 walks through the plane. Staying hidden and slipping away both finish the stage.
        void Inspection()
        {
            if (!Done(Sent) || Done(Wait) || checkpoint != null && !checkpoint.Saved) return;
            var g = inspection.guard; var p = flow.player.transform.position; var terminal = Stage(Open).destination.position;
            if (!Inspecting)
            {
                Inspecting = true; detectionsBefore = g.PlayerDetectionCount; CloseScreen(); WarnedAt = Time.time; Play(radio);
                Say("GUARD (RADIO): Who switched that terminal on? I'll look.\nHide in the plane, or slip away.", 7f);
            }
            Walk(inspection);
            var at = g.transform.position; bool inside = plane.Contains(new Vector3(at.x, plane.center.y, at.z));
            if (inside && !InspectorInside) { InspectorInside = true; if (EnteredAt < 0) EnteredAt = Time.time; }
            if (footsteps != null)
            {
                bool walking = !g.isDead && g.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.sqrMagnitude > .2f; footsteps.transform.position = at;
                if (walking != footsteps.isPlaying) { if (walking) footsteps.Play(); else footsteps.Stop(); }
            }
            if (g.PlayerDetectionCount > detectionsBefore) { detectionsBefore = g.PlayerDetectionCount; quietUntil = Time.time + 4f; }
            bool gone = InspectorInside && at.x < plane.min.x - 1.5f, away = !Near(p, terminal, freeDistance) && Time.time > quietUntil;
            if (gone && LeftAt < 0) LeftAt = Time.time;
            if (gone || away || g.isDead)
            {
                Stage(Wait).radius = 400f; if (footsteps != null) footsteps.Stop();
                Say(gone ? "HE HAS GONE WEST. The way east is open." : "YOU ARE CLEAR OF THE PLANE. Leave by the road.", 5f);
            }
        }
        void Crossing()
        {
            if (Done(North)) return; var p = flow.player.transform.position;
            if (northStones.Contains(new Vector3(p.x, northStones.center.y, p.z))) Stage(North).radius = 400f;
        }

        // ---- The archive on the terminal. The game keeps running behind it.
        void ScreenState(bool playing)
        {
            if (panel == null) return;
            bool may = playing && Done(Open) && !Done(Sent) && (readScene == null || readScene.ReadyToComplete) && AtTerminal;
            if (!AtTerminal) closedByPlayer = false;
            bool show = may && !closedByPlayer;
            if (ui.gameObject.activeSelf != may) ui.gameObject.SetActive(may);
            if (panel.gameObject.activeSelf != show) { panel.gameObject.SetActive(show); if (show) Draw(); }
            reopen.gameObject.SetActive(may && closedByPlayer);
            if (Done(Open) && !Done(Sent) && playing && !AtTerminal && (readScene == null || readScene.ReadyToComplete)) Say("Go back to the terminal. " + (Done(Copy) ? "The report has not been sent." : "Keep a copy."), .4f);
            if (!show) return;
            if (shownPage != Page) Draw();
            if (Done(Copy)) return;
            if (ReadAll && hold.Held) CopyProgress += Time.deltaTime; else if (CopyProgress < copySeconds) CopyProgress = 0;
            copyFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(CopyProgress / copySeconds), 1);
            if (CopyProgress >= copySeconds) { Stage(Copy).radius = 400f; copyLabel.text = "COPY KEPT"; }
        }
        public void Turn(int by) { Page = Mathf.Clamp(Page + by, 0, pages.Length - 1); if (Page == pages.Length - 1) ReadAll = true; Draw(); }
        public void PressSend()
        {
            if (!Done(Copy))
            {
                copyPlate.color = ColdTheme.Yellow; copyLabel.color = ColdTheme.Ink;
                note.text = Voice + " (RADIO): Keep one for yourself." + (ReadAll ? "" : " Read to the last page first."); return;
            }
            Stage(Sent).radius = 400f; CloseScreen();
        }
        public void HoldCopy(bool held) => hold.Held = held;
        string Voice => playingAsKairo ? "SOURCE" : "KAIRO";
        void CloseScreen() { closedByPlayer = true; hold.Held = false; if (panel != null) panel.gameObject.SetActive(false); }
        void Draw()
        {
            shownPage = Page; count.text = Page + 1 + " / " + pages.Length; body.text = pages[Page]; next.interactable = Page < pages.Length - 1; back.interactable = Page > 0;
            bool copied = Done(Copy); copyPlate.color = ReadAll && !copied ? ColdTheme.Yellow : ColdTheme.Quiet; copyLabel.color = ReadAll && !copied ? ColdTheme.Ink : ColdTheme.Muted; copyLabel.text = copied ? "COPY KEPT" : ReadAll ? "HOLD: KEEP A COPY" : "KEEP A COPY";
            sendPlate.color = copied ? ColdTheme.Yellow : ColdTheme.Quiet; sendPlate.GetComponentInChildren<TMP_Text>().color = copied ? ColdTheme.Ink : ColdTheme.Text;
            note.text = copied ? "The copy is yours. The report can go." : ReadAll ? "Hold the button for four seconds." : "The guards keep walking while you read.";
        }
        void BuildScreen()
        {
            if (ColdUI.Kit == null) return;
            var go = new GameObject("Terminal / archive", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.transform.SetParent(transform, false); ui = go.GetComponent<Canvas>(); ui.renderMode = RenderMode.ScreenSpaceOverlay; ui.sortingOrder = 60;
            var page = ColdUI.Frame(ColdUI.Fill(go.transform, "Page"), true);
            var plate = ColdUI.Plate(page, "Archive", 1000, 128, 640, 600, ColdTheme.Ink); plate.raycastTarget = true; panel = plate.rectTransform;
            title = ColdUI.Text(panel, "Title", "ARCHIVE", 36, 26, 360, 54, 44, 800, ColdTheme.Yellow, true); count = ColdUI.Text(panel, "Count", "", 430, 32, 90, 44, 32, 700, ColdTheme.Muted);
            ColdUI.Button(panel, "×", 536, 24, 80, 64, 34, false, CloseScreen, true);
            body = ColdUI.Text(panel, "Words", "", 36, 104, 568, 210, 36, 600, ColdTheme.Text, false, TextAlignmentOptions.TopLeft, true);
            back = ColdUI.Button(panel, "BACK", 36, 326, 270, 70, 30, false, () => Turn(-1), true); next = ColdUI.Button(panel, "NEXT PAGE", 334, 326, 270, 70, 30, false, () => Turn(1), true);
            var copy = ColdUI.Button(panel, "KEEP A COPY", 36, 412, 568, 70, 32, false, null, true); copyPlate = copy.GetComponent<ColdShape>(); copyLabel = copy.GetComponentInChildren<TMP_Text>(); hold = copy.gameObject.AddComponent<HoldButton>();
            var fill = ColdUI.Fill(copy.transform, "Progress"); fill.anchorMax = new Vector2(0, 1); copyFill = ColdUI.Shape(fill, ColdShape.Kind.Box, 0, new Color(.2f, .75f, .55f, .55f)); copyLabel.transform.SetAsLastSibling();
            var send = ColdUI.Button(panel, "SEND TO THE COMMANDER", 36, 496, 568, 60, 30, false, PressSend, true); sendPlate = send.GetComponent<ColdShape>();
            note = ColdUI.Text(panel, "Note", "", 36, 560, 568, 34, 26, 600, ColdTheme.Muted);
            reopen = ColdUI.Button(page, "OPEN TERMINAL", 700, 500, 290, 76, 30, true, () => closedByPlayer = false, true);
            panel.gameObject.SetActive(false); go.SetActive(false);
        }

        static void Play(AudioSource source) { if (source != null) source.Play(); }
        public void Say(string text, float length)
        {
            if (length < 1f && Time.time < wordsUntil - .5f) return;
            words = text; wordsUntil = Time.time + length; if (messageLabel != null && messageLabel.text != text) messageLabel.text = text;
        }
        void LateUpdate()
        {
            if (river != null) river.localPosition = Vector3.back * Mathf.Repeat(Time.time * 2.4f, riverLoop) + Vector3.right * (Mathf.Repeat(Time.time * 2.4f, riverLoop) * .24f);
            if (fall != null) fall.localPosition = Vector3.down * Mathf.Repeat(Time.time * 7f, fallLoop);
            if (playingAsKairo) foreach (var t in subtitles) if (t != null && t.text.Contains("KAIRO (RADIO)")) t.text = t.text.Replace("KAIRO (RADIO)", "SOURCE (RADIO)");
        }
    }

    // A button that knows whether it is still held.
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; set; }
        public void OnPointerDown(PointerEventData e) => Held = true;
        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerExit(PointerEventData e) => Held = false;
        void OnDisable() => Held = false;
    }
}
