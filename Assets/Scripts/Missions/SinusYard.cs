using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Local staging for SINUS SECRETS: clue notes, the outbound doors, the lockdown and the guard shift.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class SinusYard : MonoBehaviour
    {
        [System.Serializable] public sealed class Clue { public string id, place, words; }
        [System.Serializable] public sealed class Outbound { public string id; public Transform point; public Transform[] leaves = System.Array.Empty<Transform>(); public GameObject cargo; [System.NonSerialized] public bool open; }
        [System.Serializable] public sealed class Shift { public NPCController guard; public Waypoint[] way = System.Array.Empty<Waypoint>(); public Waypoint[] post = System.Array.Empty<Waypoint>(); }
        [Tooltip("Directions a guard looks while standing at this stop. Stops not listed get one look back along the route.")]
        [System.Serializable] public sealed class Look { public Waypoint stop; public float[] yaw = System.Array.Empty<float>(), hold = System.Array.Empty<float>(); }
        public MissionFlowController flow;
        [Tooltip("The lockdown waits until the checkpoint is saved.")]
        public MissionCheckpoint checkpoint;

        [Header("Clue notes")]
        public Canvas notes;
        public TMP_Text notesLabel;
        public Clue[] clues = System.Array.Empty<Clue>();
        public string keyId = "container-key", manifestId = "manifest";
        public GameObject key, secondManifest;
        public string secondId = "second-manifest";

        [Header("Outbound containers")]
        public Outbound[] outbound = System.Array.Empty<Outbound>();
        public string rightId = "manifest";
        public NPCController outboundGuard;
        public float doorNoise = 30f;
        public AudioSource doorSound;
        public AudioSource gateSound;

        [Header("Messages")]
        public Canvas radio;
        public TMP_Text radioLabel;

        [Header("Lockdown")]
        public MissionClosingSequence lockScene;
        [Tooltip("The gates start to shut this far into the container cutscene.")]
        public float gateMoment = 20.8f;
        public Transform[] gateLeaves = System.Array.Empty<Transform>();
        public GameObject gateLamps;
        public Light passageLight;
        public Shift[] shifts = System.Array.Empty<Shift>();
        [Tooltip("Guards are busy with the radio call for this long after the lockdown and see nobody.")]
        public float graceSeconds = 10f;
        public bool Locked { get; private set; }
        public bool Shifted { get; private set; }
        public float Grace { get; private set; }

        [Header("Hollow passage")]
        public Transform passageWest, passageEast;
        [Tooltip("Parked away from the yard. It moves to the player once the passage has been used on the way in.")]
        public Transform passageMark;
        public NPCController passageGuard;
        public AudioSource footsteps;
        public bool PassageUsed { get; private set; }

        [Header("Guards")]
        public TMP_Text guardCount;
        public NPCController[] patrols = System.Array.Empty<NPCController>();
        public Look[] looks = System.Array.Empty<Look>();
        float[] still, arrived;
        int[] lookStep; float[] lookTime;
        bool wasWest, hintShown, sightOff;
        float messageUntil, nextStep; string message = "";
        Vector3 lastGuardPosition; float quietFor; int cue;

        void Awake()
        {
            still = new float[patrols.Length]; arrived = new float[patrols.Length]; lookStep = new int[patrols.Length]; lookTime = new float[patrols.Length];
            foreach (var o in outbound) if (o.cargo != null) o.cargo.SetActive(false);
            if (gateLamps != null) gateLamps.SetActive(false);
            if (passageLight != null) passageLight.enabled = false;
            if (notes != null) notes.gameObject.SetActive(false);
            if (radio != null) radio.gameObject.SetActive(false);
            for (int i = 0; i < gateLeaves.Length; i++) if (gateLeaves[i] != null) gateLeaves[i].localRotation = GateRest(i, false);
        }
        void OnEnable() { if (flow != null) flow.Changed += Refresh; }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; }
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        public int LabelsRead { get { int n = 0; foreach (var c in clues) if (Done(c.id)) n++; return n; } }
        public bool HasKey => Done(keyId);

        void Refresh()
        {
            if (key != null && Done(keyId)) key.SetActive(false);
            if (secondManifest != null && Done(secondId)) secondManifest.SetActive(false);
            foreach (var o in outbound)
            {
                if (o.open || !Done(o.id)) continue;
                o.open = true;
                if (o.cargo != null) o.cargo.SetActive(true);
                if (o.id == rightId) continue;
                // Restoring a checkpoint opens the same doors quietly.
                if (checkpoint != null && checkpoint.Restoring) continue;
                if (doorSound != null) { doorSound.transform.position = o.point.position; doorSound.Play(); }
                if (outboundGuard != null) outboundGuard.RespondToSound(new Sound(o.point.position, doorNoise, Sound.SoundType.Interesting, 0, 4f));
                Say("ORDINARY CARGO. The door was loud: a guard is coming.", 5f);
            }
            // The manifest is out: the other doors are no longer a question.
            if (Done(manifestId))
            {
                Locked = true;
                foreach (var o in outbound) if (o.id != rightId && o.point != null) o.point.gameObject.SetActive(false);
            }
            WriteNotes();
        }

        void WriteNotes()
        {
            if (notesLabel == null) return;
            var text = new System.Text.StringBuilder();
            text.Append("<b>LABELS ").Append(LabelsRead).Append('/').Append(clues.Length).Append("     KEY: ").Append(HasKey ? "TAKEN" : "NOT YET").Append("</b>");
            foreach (var c in clues)
                text.Append('\n').Append(Done(c.id) ? "<color=#FFD98A>" + c.place + ":</color> " + c.words : "<color=#93A2AB>" + c.place + ": not read</color>");
            notesLabel.text = text.ToString();
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return;
            bool playing = flow.Initialized && !flow.manager.CinematicBlocksGameplay && !flow.manager.MissionEnded && Time.timeScale > 0;
            // The guards move once control is back and the checkpoint is safe, never during the cutscene.
            if (Locked && !Shifted && flow.CanAct && (checkpoint == null || checkpoint.Saved)) BeginShift();
            if (Shifted) FinishShift();
            if (Grace > 0 && playing) Grace -= Time.deltaTime;
            Sight(Grace > 0);
            bool show = playing && Done("get-inside") && !Done(manifestId);
            if (notes != null && notes.gameObject.activeSelf != show) { if (show) WriteNotes(); notes.gameObject.SetActive(show); }
            if (playing) { DoorHint(); Passage(); }
            bool speak = playing && message != "" && Time.time < messageUntil;
            if (radio != null && radio.gameObject.activeSelf != speak) radio.gameObject.SetActive(speak);
            LookAround(playing);
        }

        // While the guards listen to the radio their cones are gone, so the player can read that nobody is watching.
        void Sight(bool off)
        {
            if (off == sightOff) return;
            if (!off && flow.manager.CinematicBlocksGameplay) return;
            sightOff = off;
            foreach (var g in patrols)
            {
                if (g == null || g.isDead || !g.TryGetComponent(out FieldOfView view)) continue;
                view.enabled = !off;
                if (view.fovMesh != null) view.fovMesh.gameObject.SetActive(!off);
            }
        }

        public void Say(string words, float length)
        {
            message = words; messageUntil = Time.time + length;
            if (radioLabel != null) radioLabel.text = words;
        }

        void DoorHint()
        {
            if (Done(manifestId)) return;
            bool all = LabelsRead == clues.Length;
            if (all && HasKey) return;
            bool near = false;
            foreach (var o in outbound) if (o.point != null && (flow.player.transform.position - o.point.position).sqrMagnitude < 9f) near = true;
            if (near && !hintShown) { hintShown = true; Say(all ? "Padlocked. Find the key." : "Find out which container first.", 5f); }
            if (!near && Time.time > messageUntil) hintShown = false;
        }

        void Passage()
        {
            if (passageWest == null || passageEast == null) return;
            var p = flow.player.transform.position; var west = passageWest.position; var east = passageEast.position;
            bool inside = Mathf.Abs(p.z - west.z) < 2.9f && p.x > west.x && p.x < east.x + 1.2f;
            if (!inside) wasWest = false;
            else if (p.x < west.x + 8f) wasWest = true;
            if (inside && wasWest && !PassageUsed && !Done(manifestId) && p.x > east.x - 2.5f)
            {
                PassageUsed = true;
                if (passageMark != null) passageMark.position = p;
            }
            Footsteps(inside && p.x > west.x + 14f);
        }

        // The guard at the east doors cannot be seen from inside, so the player hears him, and reads it with the sound off.
        void Footsteps(bool listening)
        {
            if (passageGuard == null || passageGuard.isDead) return;
            var g = passageGuard.transform.position; bool walking = (g - lastGuardPosition).sqrMagnitude > .0001f * Mathf.Max(1f, Time.timeScale); lastGuardPosition = g;
            quietFor = walking ? 0 : quietFor + Time.deltaTime;
            if (walking && Time.time >= nextStep && footsteps != null)
            {
                nextStep = Time.time + .46f; footsteps.transform.position = g; footsteps.pitch = Random.Range(.92f, 1.08f); footsteps.Play();
            }
            if (!listening || Shifted) { cue = 0; return; }
            bool atDoors = (g - passageEast.position).sqrMagnitude < 30f && Mathf.Abs(g.z - passageEast.position.z) < 1.5f;
            int now = atDoors ? 1 : 2;
            if (now == cue) return;
            cue = now;
            Say(now == 1 ? "FOOTSTEPS STOP AT THE DOORS. Wait." : "FOOTSTEPS MOVE AWAY. Go now.", now == 1 ? 4.5f : 3.5f);
        }

        void BeginShift()
        {
            Shifted = true; Grace = graceSeconds;
            Say(checkpoint != null && checkpoint.Resumed ? "BACK AT THE CHECKPOINT. Both gates are shut." : "CHECKPOINT SAVED. Both gates are shut.", 6f);
            foreach (var s in shifts)
            {
                if (s.guard == null || s.guard.isDead) continue;
                var route = new Waypoint[s.way.Length + s.post.Length];
                s.way.CopyTo(route, 0); s.post.CopyTo(route, s.way.Length);
                s.guard.StartRoute(route);
            }
        }
        // Once a guard has walked to the new post, the way there leaves the loop.
        void FinishShift()
        {
            foreach (var s in shifts)
            {
                if (s.guard == null || s.guard.isDead || s.way.Length == 0 || s.guard.waypoints.Length == s.post.Length) continue;
                var d = s.guard.transform.position - s.post[0].transform.position; d.y = 0;
                if (d.sqrMagnitude < 1f) s.guard.waypoints = s.post;
            }
        }

        // A standing guard turns with the walk animation stepping it round, so the turn can be read before the guard moves.
        void LookAround(bool playing)
        {
            for (int i = 0; i < patrols.Length; i++)
            {
                var g = patrols[i];
                if (!playing || g == null || g.isDead || !g.gameObject.activeInHierarchy || g.enemyState != EnemyState.Patrol || g.IsBeingExecuted) { arrived[i] = 0; continue; }
                var a = g.GetComponent<NavMeshAgent>();
                if (!a.enabled || !a.isOnNavMesh || !a.isStopped) { arrived[i] = 0; continue; }
                if (arrived[i] == 0) { still[i] = g.transform.eulerAngles.y; lookStep[i] = 0; lookTime[i] = 0; }
                arrived[i] += Time.deltaTime;
                Look look = null;
                foreach (var l in looks)
                {
                    if (l.stop == null || System.Array.IndexOf(g.waypoints, l.stop) < 0) continue;
                    var d = g.transform.position - l.stop.transform.position; d.y = 0;
                    if (d.sqrMagnitude < 2.2f) { look = l; break; }
                }
                float yaw;
                if (look != null && look.yaw.Length > 0)
                {
                    lookTime[i] += Time.deltaTime;
                    if (lookTime[i] > look.hold[lookStep[i] % look.hold.Length]) { lookTime[i] = 0; lookStep[i] = (lookStep[i] + 1) % look.yaw.Length; }
                    yaw = look.yaw[lookStep[i] % look.yaw.Length];
                }
                else if (arrived[i] < 2.2f) continue;
                else yaw = still[i] + 180f;
                float now = g.transform.eulerAngles.y, next = Mathf.MoveTowardsAngle(now, yaw, 130f * Time.deltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(now, yaw)) < .5f) continue;
                g.transform.rotation = Quaternion.Euler(0, next, 0);
                g.GetComponent<Animator>().SetFloat("Speed", .2f);
            }
        }

        static Quaternion GateRest(int leaf, bool shut) => Quaternion.Euler(0, shut ? 0 : leaf % 2 == 0 ? 95 : -95, 0);
        int shownDown = -1; bool shutting;
        void LateUpdate()
        {
            if (guardCount != null)
            {
                int down = 0; foreach (var g in patrols) if (g != null && g.isDead) down++;
                if (down != shownDown) guardCount.text = (shownDown = down) + "/" + patrols.Length;
            }
            bool shut = Locked && (lockScene == null || !lockScene.IsPlaying || lockScene.director.time >= gateMoment);
            if (shut && !shutting && gateSound != null && lockScene != null && lockScene.IsPlaying) gateSound.Play();
            shutting = shut;
            for (int i = 0; i < gateLeaves.Length; i++) if (gateLeaves[i] != null)
                gateLeaves[i].localRotation = Quaternion.RotateTowards(gateLeaves[i].localRotation, GateRest(i, shut), 62f * Time.deltaTime);
            if (gateLamps != null && gateLamps.activeSelf != shut) gateLamps.SetActive(shut);
            if (passageLight != null) passageLight.enabled = shut;
            foreach (var o in outbound) if (o.open) for (int i = 0; i < o.leaves.Length; i++) if (o.leaves[i] != null)
                o.leaves[i].localRotation = Quaternion.RotateTowards(o.leaves[i].localRotation, Quaternion.Euler(0, i % 2 == 0 ? 104 : -104, 0), 95f * Time.deltaTime);
        }
    }
}
