using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LtAhmed.Missions
{
    // Local staging for VOICEBOX VALE: the two signs, Lowtide's walk, the road closing, the winch and the way out.
    // MissionFlowController keeps every objective decision; only the escort can fail the mission here.
    [DefaultExecutionOrder(80)]
    public sealed class VoiceValley : MonoBehaviour
    {
        public const string Lookout = "reach-lookout", Seat = "sign-seat", HiddenCar = "sign-car", Meet = "meet-lowtide", Barn = "lead-to-barn", EastGate = "east-gate",
            Winch = "turn-winch", NorthGate = "north-gate", Out = "lowtide-out", Note = "lowtide-note", Bridge = "bridge-route";
        public MissionFlowController flow;
        public MissionCheckpoint checkpoint;
        public MissionEscort escort;
        public GuardLookouts lookouts;
        public MissionMasteryTracker mastery;

        [Header("Lowtide")]
        public Transform trays;
        public Transform shed, barn, car;
        public Bounds barnInside;
        public GameObject note;
        [Tooltip("Ground frames, shown only while he is being led.")]
        public GameObject shelterMarks;
        [TextArea] public string oneSignFound;
        public MissionObjective seatText, carText;

        [Header("Messages")]
        public Canvas radio;
        public TMP_Text radioLabel;
        public TMP_Text guardCount;
        public NPCController[] patrols = System.Array.Empty<NPCController>();
        public float graceSeconds = 10f;

        [Header("The road closes")]
        public MissionClosingSequence closeScene;
        public Transform truck;
        public Vector3 truckFrom, truckTo;
        public float truckArrives = 4.6f;
        public AudioSource engine;
        [Tooltip("He never goes past this line while the road is still open, and never past the second one at all.")]
        public float eastBeforeBarn = 150f, eastAlways = 157f;

        [Header("North gate")]
        public float winchSeconds = 4f, winchReach = 3.4f, checkDelay = 5f, winchNoise = 32f;
        public Transform[] gateLeaves = System.Array.Empty<Transform>();
        public GameObject gateBlock;
        public Transform winchHandle, gateLine;
        public AudioSource winchSound;
        public NPCController winchGuard;
        public float Wound { get; private set; }
        public bool GateOpen { get; private set; }
        public bool GuardSent { get; private set; }

        [Header("Bridge")]
        [Tooltip("Parked out of the way. It moves to Ahmed once Lowtide has been led over the bridge.")]
        public Transform bridgeMark;
        public Bounds bridge;
        public bool CrossedBridge { get; private set; }

        MissionStage meet, lead, north, leave;
        string message = ""; float messageUntil, openedAt; int shownDown = -1; bool started, closed, announced, onBridge, sentToShed, toCar; int saidLeft;
        Vector3 leavePoint;

        MissionStage Stage(string id) { foreach (var s in flow.stages) if (s.objectiveId == id) return s; return null; }
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        bool Active(string id) => flow.State(id) == ObjectiveState.Active;
        public int SignsFound => (Done(Seat) ? 1 : 0) + (Done(HiddenCar) ? 1 : 0);
        public bool RoadClosed => Done(Barn);

        void Awake()
        {
            meet = Stage(Meet); lead = Stage(Barn); north = Stage(NorthGate); leave = Stage(Out);
            leavePoint = leave.destination.position;
            if (radio != null) radio.gameObject.SetActive(false);
            if (shelterMarks != null) shelterMarks.SetActive(false);
            escort.eastLimit = eastBeforeBarn;
            SetGate(0);
        }
        void Start() { escort.Place(trays.position, trays.eulerAngles.y); }
        void OnEnable() { if (flow != null) flow.Changed += Refresh; if (escort != null) escort.HeldAsked += Refuse; }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; if (escort != null) escort.HeldAsked -= Refuse; }
        void Refuse() => Say("Leave him here. The gate is shut.", 4f);

        void Refresh()
        {
            bool restoring = checkpoint != null && checkpoint.Resumed && !started;
            if (note != null && Done(Note)) note.SetActive(false);
            if (SignsFound == 1 && oneSignFound != "")
            {
                var left = Done(Seat) ? carText : seatText;
                if (left.Objectives != oneSignFound) { left.Objectives = oneSignFound; left.ShowObjective(); }
            }
            if (SignsFound == 2 && !sentToShed)
            {
                sentToShed = true;
                if (restoring || Done(Meet)) escort.Place(shed.position, shed.eulerAngles.y);
                else { escort.SendTo(shed.position, false); Say("The old meeting place is a trap. Lowtide is walking to the pump shed.", 6f); }
            }
        }

        void Update()
        {
            if (flow == null || flow.manager == null || !flow.Initialized) return;
            bool playing = flow.CanAct;
            if (playing)
            {
                if (Done(Meet) && !started && (checkpoint == null || checkpoint.Saved)) StartEscort();
                Meeting(); Leading(); Crossing(); TurnWinch(); Leaving();
                if (escort.LeftBehind) Say("LOWTIDE IS WAITING. Go back to him.", .4f);
                else if (escort.Limited) Say(RoadClosed ? "The east gate is watched. Take him to the north gate." : "Take him to the barn first.", .4f);
            }
            if (Done(Barn) && !closed && playing) CloseRoad();
            bool marks = started && !Done(Out);
            if (shelterMarks != null && shelterMarks.activeSelf != marks) shelterMarks.SetActive(marks);
            if (mastery != null) mastery.extraAchieved = escort.TimesSeen == 0;
            bool speak = playing && message != "" && Time.time < messageUntil;
            if (radio != null && radio.gameObject.activeSelf != speak) radio.gameObject.SetActive(speak);
        }

        // He has to be there before he can be asked anything.
        void Meeting()
        {
            if (!Active(Meet)) return;
            bool here = escort.ErrandDone, close = (flow.player.transform.position - shed.position).sqrMagnitude < 49f;
            bool open = here || !close;
            if (meet.destination.gameObject.activeSelf != open) meet.destination.gameObject.SetActive(open);
            if (!here && close) Say("Lowtide is on his way. Wait here.", .4f);
        }
        void StartEscort()
        {
            started = true;
            bool resumed = checkpoint != null && checkpoint.Resumed;
            escort.Place(shed.position, shed.eulerAngles.y); escort.Follow();
            if (resumed) lookouts.Blind(graceSeconds);
            Say(resumed ? "BACK AT THE CHECKPOINT. Lowtide is with you." : "CHECKPOINT SAVED. Lowtide follows you. At a marked shelter you can tell him to wait.", 7f);
        }
        void Leading()
        {
            if (!Active(Barn)) return;
            // Reaching the barn counts for Lowtide, not for Ahmed.
            bool inside = started && escort.State != EscortState.Off && barnInside.Contains(new Vector3(escort.Position.x, 0, escort.Position.z));
            lead.radius = inside ? 16f : .05f;
            if (!inside && Near(flow.player.transform.position, barn.position, 5f) && !Near(escort.Position, flow.player.transform.position, 12f)) Say("Bring Lowtide here.", .4f);
        }
        void Crossing()
        {
            if (!started || Done(Barn) || CrossedBridge) return;
            var p = escort.Position; bool on = escort.State == EscortState.Follow && bridge.Contains(new Vector3(p.x, bridge.center.y, p.z));
            if (on) onBridge = true;
            else if (onBridge)
            {
                onBridge = false;
                if (p.x > bridge.max.x) { CrossedBridge = true; bridgeMark.position = flow.player.transform.position; }
            }
        }
        void CloseRoad()
        {
            closed = true; escort.eastLimit = eastAlways;
            escort.Held = true; escort.WaitAt(barn, true);
            truck.SetPositionAndRotation(truckTo, Quaternion.identity); lookouts.Blind(graceSeconds);
            Say("The east gate is shut. Leave Lowtide in the barn and open the north gate.", 7f);
        }
        void TurnWinch()
        {
            if (!Done(Winch)) return;
            if (!GateOpen)
            {
                if (Near(flow.player.transform.position, Stage(Winch).destination.position, winchReach))
                {
                    Wound += Time.deltaTime;
                    if (winchSound != null && !winchSound.isPlaying) winchSound.Play();
                    Say("TURNING THE WINCH  " + Mathf.Min(100, Mathf.RoundToInt(Wound / winchSeconds * 100)) + "%", .3f);
                }
                else { if (winchSound != null) winchSound.Stop(); Say("Go back to the winch. The gate is not open yet.", .4f); }
                if (Wound >= winchSeconds)
                {
                    GateOpen = true; openedAt = Time.time; if (winchSound != null) winchSound.Stop();
                    gateBlock.SetActive(false); north.radius = 400f; escort.Held = false;
                    Say("THE NORTH GATE IS OPEN. That was loud: a guard is coming.", 5f);
                }
            }
            else if (!GuardSent && Time.time > openedAt + checkDelay)
            {
                GuardSent = true;
                if (winchGuard != null) winchGuard.RespondToSound(new Sound(Stage(Winch).destination.position, winchNoise, Sound.SoundType.Interesting, 0, 4f));
            }
        }
        void Leaving()
        {
            if (!Active(Out)) return;
            // The marker sits on Lowtide until he is on the way, then on the gate.
            bool waiting = escort.State == EscortState.Wait && escort.Shelter == barn;
            leave.destination.position = waiting ? barn.position : leavePoint;
            bool through = GateOpen && escort.State == EscortState.Follow && escort.Position.z > gateLine.position.z && !escort.LeftBehind;
            leave.radius = through ? 400f : .05f;
            if (GateOpen && !waiting && flow.player.transform.position.z > gateLine.position.z + 2f && escort.Position.z < gateLine.position.z - 14f) Say("Lowtide is still in the valley.", .4f);
        }
        static bool Near(Vector3 a, Vector3 b, float d) { a.y = b.y = 0; return (a - b).sqrMagnitude < d * d; }

        public void Say(string words, float length)
        {
            // A standing hint must not cut off a message that is still being read.
            if (length < 1f && Time.time < messageUntil - .5f) return;
            message = words; messageUntil = Time.time + length;
            if (radioLabel != null && radioLabel.text != words) radioLabel.text = words;
        }

        void SetGate(float open)
        {
            for (int i = 0; i < gateLeaves.Length; i++) if (gateLeaves[i] != null) gateLeaves[i].localRotation = Quaternion.Euler(0, open * (i % 2 == 0 ? 96 : -96), 0);
        }
        float shownGate;
        void LateUpdate()
        {
            if (guardCount != null)
            {
                int down = 0; foreach (var g in patrols) if (g != null && g.isDead) down++;
                if (down != shownDown) guardCount.text = (shownDown = down) + "/" + patrols.Length;
            }
            // Once he is out of the valley he walks on to the car by himself.
            if (Done(Out) && !toCar && flow.CanAct) { toCar = true; escort.SendTo(car.position, false); }
            float gate = Mathf.Clamp01(Wound / winchSeconds);
            if (!Mathf.Approximately(gate, shownGate)) { shownGate = gate; SetGate(Mathf.SmoothStep(0, 1, gate)); if (winchHandle != null) winchHandle.localRotation = Quaternion.Euler(Wound * 300f, 0, 0); }
            if (closeScene != null && closeScene.IsPlaying && truck != null)
            {
                float t = (float)closeScene.director.time;
                float way = Mathf.Sin(Mathf.Clamp01(t / truckArrives) * Mathf.PI * .5f);
                // It drives in nose first, then swings across the road.
                truck.position = Vector3.Lerp(truckFrom, truckTo, way);
                truck.rotation = Quaternion.Euler(0, Mathf.Lerp(-90, 0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, 1, way))), 0);
                if (engine != null && !engine.isPlaying && t < truckArrives) engine.Play();
            }
        }
    }
}
