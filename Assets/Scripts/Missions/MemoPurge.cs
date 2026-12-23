using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for MEMO MELTDOWN: the records purge clock, the doors it moves and the guard shift.
    // MissionFlowController keeps every objective decision and GameManager keeps the failure.
    [DefaultExecutionOrder(80)]
    public sealed class MemoPurge : MonoBehaviour
    {
        [System.Serializable] public sealed class Door { public Transform leaf; public GameObject blocker; public float openYaw = 165f; }
        [System.Serializable] public sealed class Shift { public NPCController guard; public Waypoint[] way = System.Array.Empty<Waypoint>(); public Waypoint[] post = System.Array.Empty<Waypoint>(); }
        [System.Serializable] public sealed class Watch { public NPCController guard; public float[] yaw = System.Array.Empty<float>(), hold = System.Array.Empty<float>(); }
        [System.Serializable] public sealed class Warning { public float at; public string words; }
        [System.Serializable] public sealed class Card { public MissionClosingSequence sequence; public GameObject panel; public float start, end; }
        public MissionFlowController flow;

        [Header("Purge clock")]
        [Tooltip("Seconds from the end of the sealed-door cutscene until the records are gone.")]
        public float seconds = 510f;
        [Tooltip("Correspondence taken within this many seconds of the seal earns the replay mark.")]
        public float quickSeconds = 390f;
        public Canvas clock;
        public TMP_Text clockLabel;
        public Image clockFill;
        public Warning[] warnings = System.Array.Empty<Warning>();
        public Canvas radio;
        public TMP_Text radioLabel;
        public AudioSource radioSound;
        public GameObject[] files = System.Array.Empty<GameObject>();
        [Tooltip("Loose paper left behind after a whole row is cleared.")]
        public GameObject[] mess = System.Array.Empty<GameObject>();
        public float Remaining { get; private set; }
        public bool Sealed { get; private set; }
        public bool Running { get; private set; }
        public bool Taken { get; private set; }
        public int WarningsGiven { get; private set; }
        public int FilesCleared { get; private set; }

        [Header("Doors")]
        public Door[] doors = System.Array.Empty<Door>();
        [Tooltip("Shut until the correspondence is taken: storeroom to yard, and the yard gate.")]
        public GameObject[] openAfterLetter = System.Array.Empty<GameObject>();
        public Transform[] gateLeaves = System.Array.Empty<Transform>();
        public GameObject gateBlocker, doorLamp;
        public GameObject sealGlow;
        [Tooltip("The door lamp turns red this far into the sealed-door cutscene.")]
        public MissionClosingSequence sealScene;
        public float sealMoment = 1.7f;
        public Transform recordsDoor;
        public GameObject letter;

        [Header("Backup copier")]
        public GameObject copyPoint;
        public float copySeconds = 35f;
        public Light copierLight;
        public float CopyProgress { get; private set; }

        [Header("Guards")]
        public TMPro.TMP_Text guardCount;
        public Shift[] shifts = System.Array.Empty<Shift>();
        public NPCController[] joining = System.Array.Empty<NPCController>();
        public NPCController[] patrols = System.Array.Empty<NPCController>();
        public Watch doorBefore, doorAfter;
        public bool Shifted { get; private set; }

        [Header("Fires and cutscene cards")]
        public Light[] fires = System.Array.Empty<Light>();
        public Card[] cards = System.Array.Empty<Card>();
        EnvironmentalIntel intel;
        float[] fireBase, still, arrived;
        int watchStep; float watchTime, messageUntil; string message = "";
        bool hintShown;

        void Awake()
        {
            Remaining = seconds;
            intel = GetComponent<EnvironmentalIntel>();
            fireBase = new float[fires.Length];
            for (int i = 0; i < fires.Length; i++) if (fires[i] != null) fireBase[i] = fires[i].intensity;
            still = new float[patrols.Length]; arrived = new float[patrols.Length];
            foreach (var g in joining) if (g != null) g.gameObject.SetActive(false);
            foreach (var c in cards) if (c.panel != null) c.panel.SetActive(false);
            if (copyPoint != null) copyPoint.SetActive(false);
            if (copierLight != null) copierLight.enabled = false;
            foreach (var m in mess) if (m != null) m.SetActive(false);
            if (clock != null) clock.gameObject.SetActive(false);
            if (radio != null) radio.gameObject.SetActive(false);
            foreach (var d in doors) if (d.leaf != null) d.leaf.localRotation = Rest(d);
        }
        void OnEnable() { if (flow != null) flow.Changed += Refresh; }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; }
        static Quaternion Rest(Door d) => Quaternion.Euler(0, d.blocker != null && d.blocker.activeSelf ? 0 : d.openYaw, 0);
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;

        void Refresh()
        {
            if (!Sealed && Done("records-room")) Sealed = true;
            if (Taken || !Done("correspondence")) return;
            Taken = true; Running = false;
            if (letter != null) letter.SetActive(false);
            foreach (var o in openAfterLetter) if (o != null) o.SetActive(false);
            var mastery = GetComponent<MissionMasteryTracker>();
            if (mastery != null) mastery.extraAchieved = seconds - Remaining <= quickSeconds;
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return;
            bool playing = flow.Initialized && !flow.manager.CinematicBlocksGameplay && !flow.manager.MissionEnded && Time.timeScale > 0;
            // The guards move once control is back, never during the cutscene.
            if (Sealed && !Shifted && flow.CanAct) BeginShift();
            if (Shifted) FinishShift();
            RunClock(playing);
            RunCopier(playing);
            LookAround(playing);
        }

        void RunClock(bool playing)
        {
            bool reading = intel != null && intel.canvas != null && intel.canvas.gameObject.activeSelf;
            Running = Shifted && !Taken && playing && !reading;
            if (Running)
            {
                Remaining = Mathf.Max(0, Remaining - Time.deltaTime);
                while (WarningsGiven < warnings.Length && Remaining <= warnings[WarningsGiven].at) Say(warnings[WarningsGiven++].words, 5f);
                // Row A empties first and row C last. Row D goes when the clock does.
                int due = Mathf.Clamp(Mathf.FloorToInt((1f - Remaining / seconds) * (files.Length + 1)), 0, files.Length);
                while (FilesCleared < due)
                {
                    if (files[FilesCleared] != null) files[FilesCleared].SetActive(false);
                    FilesCleared++;
                    int row = FilesCleared / 3 - 1;
                    if (FilesCleared % 3 == 0 && row < mess.Length && mess[row] != null) mess[row].SetActive(true);
                }
                if (Remaining <= 0) { flow.manager.TryFailMission("The records were destroyed."); return; }
            }
            if (clock != null)
            {
                bool show = Shifted && !Taken && !flow.manager.MissionEnded;
                if (clock.gameObject.activeSelf != show) clock.gameObject.SetActive(show);
                if (show)
                {
                    int left = Mathf.CeilToInt(Remaining);
                    clockLabel.text = "RECORDS PURGE   " + left / 60 + ":" + (left % 60).ToString("00") + (Running ? "" : "   PAUSED");
                    clockLabel.color = left > 180 ? new Color(1f, .86f, .6f) : left > 60 ? new Color(1f, .62f, .26f) : Color.Lerp(new Color(1f, .2f, .14f), new Color(1f, .62f, .5f), Mathf.PingPong(Time.time * 2f, 1f));
                    if (clockFill != null) clockFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(Remaining / seconds), clockFill.rectTransform.anchorMax.y);
                }
            }
            // The records door explains itself until the player knows which file to ask for.
            if (playing && !Sealed && !Done("director-index") && recordsDoor != null)
            {
                bool near = (flow.player.transform.position - recordsDoor.position).sqrMagnitude < 30f;
                if (near && !hintShown) { hintShown = true; Say("RECORDS DOOR: Find out where the file is first.", 5f, false); }
                if (!near && Time.time > messageUntil) hintShown = false;
            }
            bool speak = playing && message != "" && Time.time < messageUntil;
            if (radio != null && radio.gameObject.activeSelf != speak) radio.gameObject.SetActive(speak);
        }
        void Say(string words, float length, bool sound = true)
        {
            message = words; messageUntil = Time.time + length;
            if (radioLabel != null) radioLabel.text = words;
            if (sound && radioSound != null) radioSound.Play();
        }

        void RunCopier(bool playing)
        {
            if (!Done("backup-start") || CopyProgress >= 1f) return;
            if (copierLight != null) { copierLight.enabled = true; copierLight.intensity = Mathf.Lerp(4f, 16f, Mathf.PingPong(Time.time * .9f, 1f)); }
            if (!playing) return;
            CopyProgress = Mathf.Min(1f, CopyProgress + Time.deltaTime / Mathf.Max(1f, copySeconds));
            if (CopyProgress < 1f) return;
            if (copyPoint != null) copyPoint.SetActive(true);
            if (copierLight != null) copierLight.intensity = 8f;
            Say("COPIER: Backup finished. Collect it.", 5f, false);
        }

        void BeginShift()
        {
            Shifted = true; watchStep = 0; watchTime = 0;
            foreach (var g in joining) if (g != null) g.gameObject.SetActive(true);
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

        // Halfway through each pause a guard turns to look back along the route, with the walk animation
        // stepping it round, so the player can read the turn before the guard moves.
        void LookAround(bool playing)
        {
            var post = Shifted ? doorAfter : doorBefore;
            for (int i = 0; i < patrols.Length; i++)
            {
                var g = patrols[i];
                if (!playing || g == null || g.isDead || !g.gameObject.activeInHierarchy || g.enemyState != EnemyState.Patrol || g.IsBeingExecuted) { arrived[i] = 0; continue; }
                var a = g.GetComponent<NavMeshAgent>();
                if (!a.enabled || !a.isOnNavMesh || !a.isStopped) { arrived[i] = 0; continue; }
                if (arrived[i] == 0) still[i] = g.transform.eulerAngles.y;
                arrived[i] += Time.deltaTime;
                float yaw;
                if (post != null && post.guard == g && post.yaw.Length > 0)
                {
                    watchTime += Time.deltaTime;
                    if (watchTime > post.hold[watchStep % post.hold.Length]) { watchTime = 0; watchStep = (watchStep + 1) % post.yaw.Length; }
                    yaw = post.yaw[watchStep % post.yaw.Length];
                }
                else if (arrived[i] < 2.2f) continue;
                else yaw = still[i] + 180f;
                float now = g.transform.eulerAngles.y, next = Mathf.MoveTowardsAngle(now, yaw, 130f * Time.deltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(now, yaw)) < .5f) continue;
                g.transform.rotation = Quaternion.Euler(0, next, 0);
                g.GetComponent<Animator>().SetFloat("Speed", .2f);
            }
        }

        int shownDown = -1;
        // The operatives counter in the corner was left over from the old mission and never moved.
        void CountGuards()
        {
            if (guardCount == null) return;
            int down = 0;
            foreach (var g in patrols) if (g != null && g.isDead) down++;
            if (down != shownDown) guardCount.text = (shownDown = down) + "/" + patrols.Length;
        }

        void LateUpdate()
        {
            CountGuards();
            foreach (var d in doors) if (d.leaf != null) d.leaf.localRotation = Quaternion.RotateTowards(d.leaf.localRotation, Rest(d), 150f * Time.deltaTime);
            for (int i = 0; i < gateLeaves.Length; i++) if (gateLeaves[i] != null)
                gateLeaves[i].localRotation = Quaternion.RotateTowards(gateLeaves[i].localRotation, Quaternion.Euler(0, gateBlocker != null && gateBlocker.activeSelf ? 0 : (i == 0 ? 95 : -95), 0), 70f * Time.deltaTime);
            for (int i = 0; i < fires.Length; i++) if (fires[i] != null) fires[i].intensity = fireBase[i] * (.78f + .4f * Mathf.PerlinNoise(Time.time * 3.1f, i * 7.3f));
            bool red = Sealed && (sealScene == null || !sealScene.IsPlaying || sealScene.director.time >= sealMoment);
            if (sealGlow != null && sealGlow.activeSelf != red) sealGlow.SetActive(red);
            if (doorLamp != null && doorLamp.activeSelf == red) doorLamp.SetActive(!red);
            foreach (var c in cards)
            {
                bool show = c.sequence != null && c.sequence.IsPlaying && c.sequence.director.time >= c.start && c.sequence.director.time < c.end;
                if (c.panel != null && c.panel.activeSelf != show) c.panel.SetActive(show);
            }
        }
    }
}
