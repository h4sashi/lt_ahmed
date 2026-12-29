using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Local staging for ALVEOLI ABYSS: the seals on the doors, the tunnel switch, the shift change and the rain.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class AlveoliPit : MonoBehaviour
    {
        public const string Enter = "enter-pit", Book = "delivery-book", Slip = "seal-slip", Seal = "break-seal", Box = "recover-box", Recording = "recording", Outside = "leave-store", Back = "leave-by-steps", Shift = "shift-change", File = "extra-file", Switch = "tunnel-switch", Tunnel = "rail-tunnel", Wrong = "wrong-seal-";

        // One lead seal beside one door on the floor. Wrong ones belong to an optional stage of their own.
        [System.Serializable] public sealed class LeadSeal { public string stageId; public Transform at; public string number; public Texture picture; public GameObject lead; [System.NonSerialized] public bool broken; [System.NonSerialized] public float looked; }

        public MissionFlowController flow;
        public GuardLookouts lookouts;

        [Header("Seals")]
        public LeadSeal[] seals = System.Array.Empty<LeadSeal>();
        public Transform[] storeLeaves = System.Array.Empty<Transform>(); public GameObject storeShut;
        public Canvas slipCanvas; public RectTransform closeUp; public UnityEngine.UI.RawImage closePicture; public TMP_Text closeNumber, closeTitle; public float closeReach = 4.2f;
        [Tooltip("The slip is found in three pieces. Pictures: nothing, the mark, the notches, both.")]
        public UnityEngine.UI.RawImage slipPicture; public Texture[] slipPictures = System.Array.Empty<Texture>(); public TMP_Text slipNumber, slipText;
        [Tooltip("Seconds the player stands at a seal before its marks can be read.")] public float lookSeconds = 2.5f;

        [Header("Rail tunnel")]
        public Transform bars; public GameObject tunnelShut, redLamp, greenLamp; public Transform lever, tunnelMouth; public float barsLift = -5.3f;
        [Tooltip("The way out follows the player to the nearer open exit.")]
        public Transform gateExit, tunnelExit; public MissionClosingSequence gateClosing, tunnelClosing;

        [Header("Shift change")]
        public MissionClosingSequence hornScene;
        public NPCController[] firstShift = System.Array.Empty<NPCController>(), secondShift = System.Array.Empty<NPCController>();
        [Tooltip("Down the road, beyond the gate. The first shift is switched off here, out of sight.")]
        public Waypoint[] away;
        public float grace = 10f;
        public bool Changing { get; private set; }
        public float ShiftTime { get; private set; }
        public int Left { get; private set; }
        public bool AllLeft => Changing && firstShift.All(g => g == null || g.isDead || !g.gameObject.activeSelf);
        bool[] sent;

        [Header("The recording")]
        [Tooltip("Nobody meets himself: if the player is this person the recording has sound only.")]
        public string recordedId = "switch"; public GameObject recordedFigure, soundOnly;

        [Tooltip("The recording starts by itself once the papers have been read, or when the player turns to leave.")]
        public MissionClosingSequence papersScene, recordingScene; public Bounds store; public float readSeconds = 8f; float read;

        [Header("Weather and load")]
        public Transform rain; public float rainHeight = 13f; public Vector3 Eye { get; private set; } public bool Dry { get; private set; } public Transform hook;
        public Canvas messages; public TMP_Text messageLabel; float wordsUntil;
        AudioSource rainSound, once; AudioClip horn, snap, clank; float barsShut, open, lifted, hookYaw; bool began;

        MissionStage Stage(string id) => flow.stages.First(s => s.objectiveId == id);
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public bool TunnelOpen => Done(Switch);
        public bool DoorOpen => Done(Seal);
        public int Snaps { get; private set; }

        void Awake()
        {
            foreach (var g in secondShift) if (g != null) g.gameObject.SetActive(false);
            sent = new bool[firstShift.Length]; if (messages != null) messages.gameObject.SetActive(false); if (slipCanvas != null) slipCanvas.gameObject.SetActive(false);
            if (tunnelMouth != null) tunnelMouth.gameObject.SetActive(false);
            if (bars != null) barsShut = bars.localPosition.y; if (hook != null) hookYaw = hook.localEulerAngles.y;
            float low = 0, lower = 0; var dice = new System.Random(11);
            rainSound = gameObject.AddComponent<AudioSource>(); rainSound.clip = Clip("Rain in the pit", 7f, (t, k) => { float d = (float)dice.NextDouble() * 2 - 1; low += (d - low) * .32f; lower += (low - lower) * .05f; return low * .30f + lower * .75f + (dice.NextDouble() < .0012 ? d * .35f : 0); }, true); rainSound.loop = true; rainSound.playOnAwake = false; rainSound.volume = .34f;
            once = gameObject.AddComponent<AudioSource>(); once.playOnAwake = false;
            float rough = 0; horn = Clip("Shift horn", 3.4f, (t, k) => { float d = (float)dice.NextDouble() * 2 - 1; rough += (d - rough) * .1f; float env = Mathf.Clamp01(t / .12f) * Mathf.Clamp01((3.4f - t) / .7f); float v = 0; foreach (var f in new[] { 174f, 220f }) for (int h = 1; h < 6; h++) v += Mathf.Sin(2 * Mathf.PI * f * h * t) / h; return (v * .16f + rough * .14f) * env; }, false);
            snap = Clip("Seal breaks", .5f, (t, k) => ((float)dice.NextDouble() * 2 - 1) * Mathf.Exp(-t * 60) + Mathf.Sin(2 * Mathf.PI * 1850 * t) * .4f * Mathf.Exp(-t * 22) + Mathf.Sin(2 * Mathf.PI * 410 * t) * .5f * Mathf.Exp(-t * 14), false);
            clank = Clip("Iron", 1.3f, (t, k) => ((float)dice.NextDouble() * 2 - 1) * .3f * Mathf.Exp(-t * 9) + Mathf.Sin(2 * Mathf.PI * 96 * t) * .5f * Mathf.Exp(-t * 3) + Mathf.Sin(2 * Mathf.PI * 233 * t) * .3f * Mathf.Exp(-t * 5), false);
        }
        static AudioClip Clip(string name, float seconds, System.Func<float, float, float> wave, bool loop)
        {
            const int rate = 22050; int n = (int)(rate * seconds), blend = loop ? 1200 : 0; var data = new float[n + blend];
            for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate, i / (float)n);
            for (int i = 0; i < blend; i++) data[i] = Mathf.Lerp(data[n + i], data[i], i / (float)blend);
            var clip = AudioClip.Create(name, n, 1, rate, false); clip.SetData(data.Take(n).Select(v => Mathf.Clamp(v, -1, 1)).ToArray(), 0); return clip;
        }
        void Start()
        {
            flow.Changed += Changed;
            var active = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; bool self = active != null && active.id == recordedId;
            if (recordedFigure != null) recordedFigure.SetActive(!self); if (soundOnly != null) soundOnly.SetActive(self);
        }
        void OnDestroy() { if (flow != null) flow.Changed -= Changed; }

        // After a retry everything that was done before the save is simply in place: no sound and no waiting.
        void Changed()
        {
            bool quiet = !began;
            foreach (var s in seals)
            {
                if (s.broken || !Done(s.stageId)) continue; s.broken = true; if (s.lead != null) s.lead.SetActive(false); if (quiet) continue;
                Snaps++; Play(snap, .9f); if (s.stageId == Seal) { Play(clank, .6f); continue; }
                Say("The seal snaps, and the door stays shut. Someone heard that.", 4f); Loud(s.at.position);
            }
            if (Done(Seal)) { if (storeShut != null) storeShut.SetActive(false); if (quiet) open = 1; }
            if (Done(Switch)) { if (tunnelShut != null) tunnelShut.SetActive(false); if (tunnelMouth != null) tunnelMouth.gameObject.SetActive(true); if (redLamp != null) redLamp.SetActive(false); if (greenLamp != null) greenLamp.SetActive(true); if (lever != null) lever.localRotation = Quaternion.Euler(35, 0, 0); if (quiet) lifted = 1; else if (lifted == 0) { Play(clank, .8f); Say("Iron moves, far below. The rail tunnel is open.", 5f); } }
        }
        // Only the nearest guard on duty hears it.
        public void Loud(Vector3 at)
        {
            // Whoever comes has to be able to stand there: the ground below the seal, not the wall it hangs on.
            if (NavMesh.SamplePosition(at + new Vector3(0, -2.5f, -1.6f), out var ground, 3f, NavMesh.AllAreas)) at = ground.position;
            float near = float.MaxValue; foreach (var g in firstShift.Concat(secondShift)) if (g != null && !g.isDead && g.gameObject.activeInHierarchy) near = Mathf.Min(near, Vector3.Distance(g.transform.position, at));
            if (near < 200) Sounds.MakeSound(new Sound(at, near + .3f, Sound.SoundType.Interesting, 0, 4f));
        }
        void Play(AudioClip c, float volume) { if (once != null) once.PlayOneShot(c, volume); }
        void Update()
        {
            if (hook != null) hook.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * .8f) * 1.1f, hookYaw + Mathf.Sin(Time.time * .23f) * 9, Mathf.Cos(Time.time * .67f) * .9f);
            if (flow == null || flow.manager == null) return; Weather(); // It rains in the opening too.
            if (!flow.Initialized) return; bool playing = flow.CanAct;
            open = Mathf.MoveTowards(open, DoorOpen ? 1 : 0, Time.deltaTime / 1.6f); lifted = Mathf.MoveTowards(lifted, TunnelOpen ? 1 : 0, Time.deltaTime / 3f);
            for (int i = 0; i < storeLeaves.Length; i++) if (storeLeaves[i] != null) storeLeaves[i].localRotation = Quaternion.Euler(0, (i == 0 ? 1 : -1) * 112 * Mathf.SmoothStep(0, 1, open), 0);
            if (bars != null) { var b = bars.localPosition; b.y = barsShut + barsLift * Mathf.SmoothStep(0, 1, lifted); bars.localPosition = b; }
            Panels(playing);
            if (!playing) return;
            if (!began) { began = true; if (!Done(Box)) lookouts.Blind(grace); }
            var here = flow.player.transform.position;
            if (Done(Box) && flow.State(Recording) == ObjectiveState.Active && (papersScene == null || papersScene.ReadyToComplete)) { read += Time.deltaTime; if (read > readSeconds || here.z < store.min.z + .6f) Stage(Recording).radius = 400f; }
            Exits();
            if (!Done(Outside) || hornScene != null && !hornScene.ReadyToComplete) return;
            if (!Changing) Begin();
            ShiftTime += Time.deltaTime; Leaving();
        }

        void Panels(bool playing)
        {
            if (messages != null) { bool speak = playing && Time.time < wordsUntil; if (messages.gameObject.activeSelf != speak) messages.gameObject.SetActive(speak); }
            if (slipCanvas == null) return; bool number = Done(Slip), mark = Done(PitWork.Mark), edge = Done(PitWork.Notches); bool show = playing && (number || mark || edge) && !Done(Seal); LeadSeal near = null;
            if (playing && !Done(Seal) && Done(PitWork.Crane)) foreach (var s in seals) if (Vector3.Distance(flow.player.transform.position, s.at.position) < closeReach && (near == null || Flat(flow.player.transform.position, s.at.position) < Flat(flow.player.transform.position, near.at.position))) near = s;
            bool any = show || near != null; if (slipCanvas.gameObject.activeSelf != any) slipCanvas.gameObject.SetActive(any); if (!any) return;
            var slip = slipCanvas.transform.GetChild(0).gameObject; if (slip.activeSelf != show) slip.SetActive(show); if (closeUp.gameObject.activeSelf != (near != null)) closeUp.gameObject.SetActive(near != null);
            if (show && slipPictures.Length == 4) { var piece = slipPictures[(mark ? 1 : 0) + (edge ? 2 : 0)]; if (slipPicture.texture != piece || slipNumber.text != (number ? "6184" : "?")) { slipPicture.texture = piece; slipNumber.text = number ? "6184" : "?"; } string says = (number ? "6184" : "Number ?") + "\n" + (mark ? "Triangle" : "Mark ?") + "\n" + (edge ? "3 notches" : "Notches ?"); if (slipText.text != says) slipText.text = says; }
            // A seal is read by standing at it for a moment. Bars and water in front of it are gone by then.
            if (near == null) return; if (!flow.player.IsAttacking && Flat(flow.player.transform.position, near.at.position) < 3.4f) near.looked += Time.deltaTime; bool read = near.broken || near.looked >= lookSeconds;
            closePicture.texture = read || slipPictures.Length == 0 ? near.picture : slipPictures[0]; closeNumber.text = read ? near.number : new string('.', 1 + (int)(near.looked * 3) % 3); closeTitle.text = near.broken ? "SEAL BROKEN" : read ? "SEAL ON THIS DOOR" : "LOOKING CLOSER"; closePicture.color = near.broken ? new Color(.55f, .55f, .55f) : Color.white;
        }
        // Rain falls only round whoever is being watched.
        void Weather()
        {
            bool on = Time.timeScale > 0 && !flow.manager.MissionEnded; if (on != rainSound.isPlaying) { if (on) rainSound.Play(); else rainSound.Pause(); }
            bool roof = papersScene != null && papersScene.IsPlaying || recordingScene != null && recordingScene.IsPlaying || flow.CanAct && store.Contains(new Vector3(flow.player.transform.position.x, store.center.y, flow.player.transform.position.z));
            Dry = roof; if (rain != null && rain.gameObject.activeSelf == roof) rain.gameObject.SetActive(!roof);
            var cam = Camera.main; if (rain == null || cam == null) return; var f = cam.transform.forward; f.y = 0; f = f.sqrMagnitude > .01f ? f.normalized : Vector3.forward; bool scene = !flow.CanAct && !flow.manager.MissionEnded;
            var at = scene ? cam.transform.position + f * 11 : flow.player.transform.position + Vector3.forward * 2; at.y = scene ? cam.transform.position.y - 5 : flow.player.transform.position.y; Eye = at; rain.position = at + Vector3.up * rainHeight + (scene ? f * 13 : Vector3.zero); // In a scene no drop falls right before the lens.
        }

        // The horn: nine leave by the west ramps, eight come in on the same road and spread out.
        void Begin()
        {
            Changing = true; lookouts.Blind(grace);
            if (Done(Shift))
            {
                // Continued from the last save: the change is long over. Everybody is where he belongs, and the first shift is up on the road.
                ShiftTime = 100;
                for (int i = 0; i < firstShift.Length; i++) { var g = firstShift[i]; if (g == null || g.isDead) continue; g.GetComponent<NavMeshAgent>().Warp(away[i].transform.position); sent[i] = true; Left++; g.gameObject.SetActive(false); }
                foreach (var g in secondShift) if (g != null && !g.isDead) { g.gameObject.SetActive(true); g.GetComponent<NavMeshAgent>().Warp(g.waypoints[0].transform.position); g.StartRoute(g.waypoints); }
                return;
            }
            Play(horn, .8f); Say("SHIFT CHANGE\nThe guards are leaving. New ones are taking other posts.", 8f);
            // A waypoint holds one guard, so everyone has a place of their own on the road.
            for (int i = 0; i < firstShift.Length; i++) if (firstShift[i] != null && !firstShift[i].isDead) firstShift[i].StartRoute(new[] { away[i] });
            foreach (var g in secondShift) if (g != null && !g.isDead) { g.gameObject.SetActive(true); g.StartRoute(g.waypoints); }
        }
        void Leaving()
        {
            for (int i = 0; i < firstShift.Length; i++)
            {
                var g = firstShift[i]; if (sent[i] || g == null || !g.gameObject.activeSelf) continue; if (g.isDead) { sent[i] = true; continue; }
                // Whoever is chasing or searching finishes that first, then goes home.
                if (g.enemyState != EnemyState.Patrol || g.IsBeingExecuted || Flat(g.transform.position, away[i].transform.position) > 3.4f || Watched(g)) continue;
                sent[i] = true; Left++; g.gameObject.SetActive(false);
            }
        }
        static bool Watched(NPCController g) { var c = Camera.main; if (c == null) return false; var v = c.WorldToViewportPoint(g.transform.position + Vector3.up); return v.z > 0 && v.z < 60 && v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f; }

        // The marker stands at whichever open way out is nearer. Without the switch that is always the main gate.
        void Exits()
        {
            if (!TunnelOpen || tunnelExit == null) return; var p = flow.player.transform.position; bool tunnel = Flat(p, tunnelExit.position) < Flat(p, gateExit.position) - 6;
            var to = tunnel ? tunnelExit : gateExit; var gate = flow.extraction.transform;
            if ((gate.position - to.position).sqrMagnitude > .01f) { gate.position = to.position; flow.closing = tunnel ? tunnelClosing : gateClosing; }
            if (tunnel && flow.RequirementsSatisfied && p.x > tunnelMouth.position.x - 1 && !Done(Tunnel)) Stage(Tunnel).radius = 400f;
        }
        public void Say(string text, float length) { wordsUntil = Time.time + length; if (messageLabel != null) messageLabel.text = text; }
    }
}
