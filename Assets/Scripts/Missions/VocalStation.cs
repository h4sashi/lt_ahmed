using TMPro;
using UnityEngine;

namespace LtAhmed.Missions
{
    public enum StationNetwork { OnAir, OffAir, Backup }

    // Local staging for VOCAL CORD VORTEX: the radio network, the fence power, the log, the backup and the way out.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class VocalStation : MonoBehaviour
    {
        public const string Enter = "enter-station", Gate = "find-relay-gate", Power = "cut-power", Relay = "reach-relay", OffAir = "relay-off", Leave = "leave-north",
            Cable = "pull-cable", CableOut = "cable-out", Set = "switch-set", SetOff = "set-off", Log = "full-log", LogDone = "log-copied", Service = "service-door", Lights = "barracks-lights";
        [System.Serializable] public sealed class Shift { public NPCController guard; public Waypoint[] way = System.Array.Empty<Waypoint>(); public Waypoint[] post = System.Array.Empty<Waypoint>(); [System.NonSerialized] public bool sent; }

        public MissionFlowController flow;
        public MissionCheckpoint checkpoint;
        public GuardLookouts lookouts;
        public NPCController[] patrols = System.Array.Empty<NPCController>();
        public TMP_Text guardCount;
        public MissionMasteryTracker mastery;

        [Header("Radio network")]
        public MissionClosingSequence relayScene;
        [Tooltip("In the relay cutscene: the tower goes dark, then the backup lights up.")]
        public float darkMoment = 24.4f, backupMoment = 27f;
        public GameObject[] towerLit = System.Array.Empty<GameObject>(), towerDark = System.Array.Empty<GameObject>();
        public GameObject[] backupLit = System.Array.Empty<GameObject>();
        public Canvas networkPanel;
        public TMP_Text networkLabel;
        public AudioSource powerDown, hiss;
        public StationNetwork Network { get; private set; }

        [Header("Fence power")]
        public GameObject fenceLit;
        public GameObject fenceDark;
        public GameObject[] innerBlocks = System.Array.Empty<GameObject>();
        [Tooltip("Relay gate, then service door.")]
        public Transform[] innerLeaves = System.Array.Empty<Transform>();
        public float[] innerSwing = System.Array.Empty<float>();
        [Tooltip("Marker at the generator. It only shows once the player has followed the cable this close.")]
        public GameObject switchHint;
        public float hintDistance = 17f;
        public bool PowerCut => Done(Power);

        [Header("Barracks lights")]
        public GameObject barracksLights;
        public NPCController barracksGuard;
        float flickerUntil;

        [Header("Service door")]
        public Transform serviceDoor;
        [Tooltip("Parked out of the way. It moves to the player once the service door has been used on the way in.")]
        public Transform serviceMark;
        public bool ServiceUsed { get; private set; }
        bool wasOutside;

        [Header("Relay room")]
        public Bounds room;
        public Transform[] waves = System.Array.Empty<Transform>();
        public GameObject screensLit, screensDark;
        public float logSeconds = 20f, reach = 3.6f;
        public float LogProgress { get; private set; }

        [Header("Backup")]
        public float cableSeconds = 2f, setSeconds = 4f, setNoise = 24f;
        public GameObject cablePlugged, cableLoose;
        public float CableProgress { get; private set; }
        public float SetProgress { get; private set; }

        [Header("North gate")]
        public Transform[] northLeaves = System.Array.Empty<Transform>();
        public GameObject northBlock;
        public Transform northGate;
        public bool NorthOpen { get; private set; }

        [Header("Guards after the relay")]
        public Shift[] shifts = System.Array.Empty<Shift>();
        [Tooltip("Waits until the player has left the relay room.")]
        public NPCController roomGuard;
        public float graceSeconds = 10f;
        public bool Shifted { get; private set; }

        [Header("Messages")]
        public Canvas radio;
        public TMP_Text radioLabel;
        string message = ""; float messageUntil; int shownDown = -1; bool wasPowered = true, ended;

        MissionStage Stage(string id) { foreach (var s in flow.stages) if (s.objectiveId == id) return s; return null; }
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        bool Active(string id) => flow.State(id) == ObjectiveState.Active;
        bool Restoring => checkpoint != null && (checkpoint.Restoring || checkpoint.Resumed && !Shifted);

        void Awake()
        {
            if (radio != null) radio.gameObject.SetActive(false);
            if (networkPanel != null) networkPanel.gameObject.SetActive(false);
            if (switchHint != null) switchHint.SetActive(false);
            ShowNetwork(StationNetwork.OnAir); ShowPower(true); ShowCable(true);
        }
        void OnEnable() { if (flow != null) flow.Changed += Refresh; }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; }

        void Refresh()
        {
            if (PowerCut && wasPowered)
            {
                wasPowered = false; ShowPower(false); Stage(Gate).radius = 400f;
                if (!Restoring) { Play(powerDown, Stage(Power).destination.position); Say("THE FENCE IS OFF. The relay gate and the service door are unlocked.", 6f); }
            }
            if (Done(Lights) && !Restoring && flickerUntil == 0)
            {
                flickerUntil = Time.time + 9f;
                if (barracksGuard != null) barracksGuard.RespondToSound(new Sound(Stage(Lights).destination.position, 30f, Sound.SoundType.Interesting, 0, 5f));
                Say("The blue cable only feeds the barracks lights. A guard is going to look.", 5f);
            }
            if (Done(CableOut)) ShowCable(false);
            // The recorder is dead once the relay is off air.
            if (Done(OffAir) && !Done(Log)) Stage(Log).radius = .01f;
        }

        void Update()
        {
            if (flow == null || flow.manager == null || !flow.Initialized) return;
            bool playing = flow.CanAct;
            SetNetwork();
            if (playing)
            {
                if (Done(OffAir) && !Shifted && (checkpoint == null || checkpoint.Saved)) BeginShift();
                if (Shifted) MoveGuards();
                GateHints(); ServiceRoute(); CopyLog();
                CableProgress = Hold(Cable, CableOut, CableProgress, cableSeconds, "PULLING THE CABLE", "Go back to the cable. It is still connected.");
                bool wasOff = Done(SetOff);
                SetProgress = Hold(Set, SetOff, SetProgress, setSeconds, "SWITCHING OFF THE SET", "Go back to the set. It is still on.");
                if (!wasOff && SetProgress >= setSeconds && !ended) EndBackup();
                if (Done(SetOff) && !NorthOpen) OpenNorth();
            }
            bool speak = playing && message != "" && Time.time < messageUntil;
            if (radio != null && radio.gameObject.activeSelf != speak) radio.gameObject.SetActive(speak);
            if (networkPanel != null && networkPanel.gameObject.activeSelf != playing) networkPanel.gameObject.SetActive(playing);
        }

        // ---- The network decides how far a call for help reaches.
        void SetNetwork()
        {
            StationNetwork now;
            if (!Done(OffAir)) now = StationNetwork.OnAir;
            else if (Done(SetOff) || SetProgress >= setSeconds) now = StationNetwork.OffAir;
            else if (relayScene != null && relayScene.IsPlaying) now = relayScene.director.time < darkMoment ? StationNetwork.OnAir : relayScene.director.time < backupMoment ? StationNetwork.OffAir : StationNetwork.Backup;
            // Before its cutscene the relay is still up; after it, and after a retry, the backup is.
            else now = Shifted || relayScene == null || relayScene.ReadyToComplete ? StationNetwork.Backup : StationNetwork.OnAir;
            if (now != Network)
            {
                if (now == StationNetwork.OffAir && relayScene != null && relayScene.IsPlaying) { Play(powerDown, transform.position); Play(hiss, transform.position); }
                ShowNetwork(now);
            }
            // The coordinator is made at run time, so it is told every frame rather than once.
            var guards = patrols.Length > 0 ? GuardAlertCoordinator.For(patrols[0]) : null;
            var wanted = now == StationNetwork.OffAir ? GuardEscalation.NearbyResponse : GuardEscalation.WiderSearch;
            if (guards != null && guards.Escalation != wanted) guards.SetEscalation(wanted);
        }
        void ShowNetwork(StationNetwork now)
        {
            Network = now;
            foreach (var g in towerLit) if (g != null) g.SetActive(now == StationNetwork.OnAir);
            foreach (var g in towerDark) if (g != null) g.SetActive(now != StationNetwork.OnAir);
            foreach (var g in backupLit) if (g != null) g.SetActive(now == StationNetwork.Backup);
            if (screensLit != null) screensLit.SetActive(now == StationNetwork.OnAir);
            if (screensDark != null) screensDark.SetActive(now != StationNetwork.OnAir);
            if (networkLabel != null) networkLabel.text = now == StationNetwork.OnAir ? "<color=#FF5A48>●</color> NETWORK: ON AIR" : now == StationNetwork.Backup ? "<color=#FF5A48>●</color> NETWORK: BACKUP" : "<color=#7E8A92>●</color> NETWORK: OFF AIR";
        }
        void ShowPower(bool on)
        {
            if (fenceLit != null) fenceLit.SetActive(on);
            if (fenceDark != null) fenceDark.SetActive(!on);
            foreach (var b in innerBlocks) if (b != null) b.SetActive(on);
        }
        void ShowCable(bool plugged)
        {
            if (cablePlugged != null) cablePlugged.SetActive(plugged);
            if (cableLoose != null) cableLoose.SetActive(!plugged);
        }

        void GateHints()
        {
            var p = flow.player.transform.position;
            if (!PowerCut)
            {
                if (Near(p, Stage(Gate).destination.position, 5f)) Say("LOCKED. Two cables leave this box: yellow F for the fence, blue B for the barracks.", .4f);
                else if (serviceDoor != null && Near(p, serviceDoor.position, 4.5f)) Say("LOCKED. The door has no handle, only a power lock.", .4f);
            }
            if (switchHint != null)
            {
                bool show = Active(Power) && Near(p, switchHint.transform.position, hintDistance);
                if (switchHint.activeSelf != show) switchHint.SetActive(show);
            }
            if (!NorthOpen && Done(Enter) && Near(p, northGate.position, 7f)) Say(Done(OffAir) ? "THE NORTH GATE IS SHUT. It opens when the backup is off." : "THE NORTH GATE IS SHUT. It is locked from the network.", .4f);
        }

        void ServiceRoute()
        {
            if (serviceDoor == null || ServiceUsed || !PowerCut || Done(Relay)) return;
            var d = flow.player.transform.position - serviceDoor.position; d.y = 0;
            float depth = Vector3.Dot(d, serviceDoor.forward), side = Mathf.Abs(Vector3.Dot(d, serviceDoor.right));
            if (side > 3.2f || Mathf.Abs(depth) > 6f) { wasOutside = false; return; }
            if (depth < -.4f) wasOutside = true;
            else if (wasOutside && depth > 1.2f) { ServiceUsed = true; serviceMark.position = flow.player.transform.position; }
        }

        void CopyLog()
        {
            if (!Done(Log) || Done(LogDone)) return;
            if (Done(OffAir)) return;
            if (LogProgress < logSeconds)
            {
                if (!Near(flow.player.transform.position, Stage(Log).destination.position, reach)) { Say("COPY PAUSED  " + Percent(LogProgress, logSeconds) + ". Stay at the recorder.", .4f); return; }
                LogProgress += Time.deltaTime; Say("COPYING THE FULL LOG  " + Percent(LogProgress, logSeconds), .4f);
            }
            if (LogProgress >= logSeconds) Stage(LogDone).radius = 400f;
        }

        // A job that needs the player to stay beside it. Leaving pauses it.
        float Hold(string start, string finish, float progress, float needed, string busy, string away)
        {
            if (!Done(start) || Done(finish)) return progress;
            var stage = Stage(finish);
            if (progress < needed)
            {
                if (Near(flow.player.transform.position, Stage(start).destination.position, reach)) { progress += Time.deltaTime; Say(busy + "  " + Percent(progress, needed), .4f); }
                else Say(away, .4f);
            }
            if (progress >= needed) stage.radius = 400f;
            return progress;
        }
        static string Percent(float now, float all) => Mathf.Min(100, Mathf.RoundToInt(now / all * 100)) + "%";

        void EndBackup()
        {
            ended = true; var at = Stage(Set).destination.position;
            Play(powerDown, at); Play(hiss, at);
            foreach (var g in patrols) if (g != null && !g.isDead && g.gameObject.activeInHierarchy && Near(g.transform.position, at, setNoise)) g.RespondToSound(new Sound(at, setNoise, Sound.SoundType.Interesting, 0, 4f));
            Say("GUARD (RADIO): Say again? Say again?\nThe network is off air. They cannot call for help.", 6f);
        }
        void OpenNorth() { NorthOpen = true; northBlock.SetActive(false); }

        // ---- Five guards walk to new posts. They never teleport.
        void BeginShift()
        {
            if (mastery != null) mastery.extraAchieved = mastery.Detections == 0;
            Shifted = true; lookouts.Blind(graceSeconds);
            Say(checkpoint != null && checkpoint.Resumed ? "BACK AT THE CHECKPOINT. The backup is on air." : "CHECKPOINT SAVED. The backup is on air: every guard can call for help again.", 7f);
        }
        void MoveGuards()
        {
            foreach (var s in shifts)
            {
                if (s.guard == null || s.guard.isDead) continue;
                if (!s.sent)
                {
                    if (s.guard == roomGuard) { var p = flow.player.transform.position; if (room.Contains(new Vector3(p.x, room.center.y, p.z))) continue; }
                    s.sent = true;
                    var route = new Waypoint[s.way.Length + s.post.Length]; s.way.CopyTo(route, 0); s.post.CopyTo(route, s.way.Length);
                    s.guard.StartRoute(route);
                }
                else if (s.way.Length > 0 && s.guard.waypoints.Length != s.post.Length && Near(s.guard.transform.position, s.post[0].transform.position, 1f)) s.guard.waypoints = s.post;
            }
        }

        static bool Near(Vector3 a, Vector3 b, float d) { a.y = b.y = 0; return (a - b).sqrMagnitude < d * d; }
        static void Play(AudioSource source, Vector3 at) { if (source == null) return; source.transform.position = at; source.Play(); }
        public void Say(string words, float length)
        {
            // A standing hint must not cut off a message that is still being read.
            if (length < 1f && Time.time < messageUntil - .5f) return;
            message = words; messageUntil = Time.time + length;
            if (radioLabel != null && radioLabel.text != words) radioLabel.text = words;
        }

        void LateUpdate()
        {
            if (guardCount != null)
            {
                int down = 0; foreach (var g in patrols) if (g != null && g.isDead) down++;
                if (down != shownDown) guardCount.text = (shownDown = down) + "/" + patrols.Length;
            }
            if (flow == null || !flow.Initialized) return;
            for (int i = 0; i < innerLeaves.Length; i++) if (innerLeaves[i] != null)
                innerLeaves[i].localRotation = Quaternion.RotateTowards(innerLeaves[i].localRotation, Quaternion.Euler(0, PowerCut ? innerSwing[i] : 0, 0), 80f * Time.deltaTime);
            for (int i = 0; i < northLeaves.Length; i++) if (northLeaves[i] != null)
                northLeaves[i].localRotation = Quaternion.RotateTowards(northLeaves[i].localRotation, Quaternion.Euler(0, !NorthOpen ? 0 : i % 2 == 0 ? -98 : 98, 0), 60f * Time.deltaTime);
            if (barracksLights != null)
            {
                bool lit = Time.time >= flickerUntil || Mathf.PerlinNoise(Time.time * 9f, 3f) > .55f;
                if (barracksLights.activeSelf != lit) barracksLights.SetActive(lit);
            }
            // The sound waves on the console. They jump while the unknown voice speaks.
            bool voice = relayScene != null && relayScene.IsPlaying && relayScene.director.time < 5.5;
            for (int i = 0; i < waves.Length; i++) if (waves[i] != null)
            {
                var s = waves[i].localScale; s.y = Mathf.Lerp(.12f, voice ? 1f : .55f, Mathf.PerlinNoise(i * .73f, Time.time * (voice ? 9f : 2.6f))); waves[i].localScale = s;
            }
        }
    }
}
