using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // The long jobs in ALVEOLI ABYSS: turning a valve, keeping a pump alive, working the crane, listening to a man on his rounds.
    // A job goes on only while the player is near it. Walking away keeps what is done, so hiding from a guard costs time and nothing else.
    [DefaultExecutionOrder(82)]
    public sealed class PitWork : MonoBehaviour
    {
        public const string Mark = "slip-mark", Notches = "slip-notches", Foreman = "foreman", ValveNorth = "valve-north", ValveEast = "valve-east", Pump = "pump", Fuse = "crane-fuse", Key = "crane-key", Crane = "crane", Alarm = "alarm-", Gate = "open-gate";
        [System.Serializable] public sealed class Job
        {
            public string stageId, doing; public Transform at; public float reach = 2.8f, seconds = 8;
            [Tooltip("The job follows this guard. He must not be reached, only kept in hearing.")] public NPCController man;
            [Tooltip("Share of the job at which the nearest guard hears it.")] public float[] loud = System.Array.Empty<float>();
            [Tooltip("Said one after another while the job goes on.")] public string[] lines = System.Array.Empty<string>();
            [Tooltip("Turns or shakes while the job goes on.")] public Transform moving; public float spin;
            [Tooltip("Goes out when the job is finished.")] public GameObject off;
            [System.NonSerialized] public float done; [System.NonSerialized] public int told, heard;
        }
        [System.Serializable] public sealed class Count { public string title; public string[] ids; }

        public AlveoliPit pit; public Job[] jobs = System.Array.Empty<Job>(); public Count[] counts = System.Array.Empty<Count>();
        [Header("The panel")] public Canvas panel; public TMP_Text words; public RectTransform fill;
        [Header("What the jobs move")]
        [Tooltip("Water in front of the doors. It sinks while the pump runs.")] public Transform water; public float waterDrop = .5f;
        [Tooltip("The steel bar across the six doors. The crane lifts it.")] public Transform bar; public float barLift = 6.2f;
        [Tooltip("Ring under the man to be followed.")] public Transform ring;
        [Tooltip("Barrier of the main gate: down after the horn, up again from the office.")] public Transform barrier;
        [Header("The first shift comes back")]
        [Tooltip("Numbers of the first shift who return to their old rounds once the gates are open.")] public int[] searchers = System.Array.Empty<int>();
        public bool Searching { get; private set; }
        public Job Current { get; private set; }

        MissionFlowController flow; AudioSource motor; Waypoint[][] rounds; float waterY, barY, arm = 66, listening; bool ready;

        void Awake()
        {
            flow = pit.flow; rounds = pit.firstShift.Select(g => g != null ? g.waypoints : null).ToArray(); if (water != null) waterY = water.position.y; if (bar != null) barY = bar.position.y;
            if (panel != null) panel.gameObject.SetActive(false); if (ring != null) ring.gameObject.SetActive(false);
            const int rate = 22050; var data = new float[rate * 2]; var dice = new System.Random(3); float low = 0;
            for (int i = 0; i < data.Length; i++) { float t = i / (float)rate, d = (float)dice.NextDouble() * 2 - 1; low += (d - low) * .12f; float beat = Mathf.Repeat(t * 9, 1); data[i] = Mathf.Sin(2 * Mathf.PI * 55 * t) * .22f + Mathf.Sin(2 * Mathf.PI * 110 * t) * .10f + low * .30f * Mathf.Exp(-beat * 5); }
            var clip = AudioClip.Create("Motor", data.Length, 1, rate, false); clip.SetData(data, 0); motor = gameObject.AddComponent<AudioSource>(); motor.clip = clip; motor.loop = true; motor.playOnAwake = false; motor.volume = 0;
        }
        public Job Find(string id) => jobs.FirstOrDefault(j => j.stageId == id);
        float Share(string id) { if (flow.State(id) == ObjectiveState.Satisfied) return 1; var j = Find(id); return j == null || flow.State(id) != ObjectiveState.Active ? 0 : Mathf.Clamp01(j.done / j.seconds); }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public Vector3 Place(Job j) => j.man != null ? j.man.transform.position : j.at.position;
        public bool Near(Job j) { var a = flow.player.transform.position; var b = Place(j); return Flat(a, b) <= j.reach && Mathf.Abs(a.y - b.y) < 5; }

        void Update()
        {
            if (flow == null || !flow.Initialized) return;
            if (!ready) { ready = true; Titles(); flow.Changed += Titles; }
            bool act = flow.CanAct; Job now = null, wanted = null; float dt = Time.deltaTime;
            foreach (var j in jobs)
            {
                if (flow.State(j.stageId) != ObjectiveState.Active) continue; if (wanted == null) wanted = j;
                if (now == null && act && !flow.player.IsCarryingBody && !flow.player.IsAttacking && Near(j)) now = j;
            }
            Current = now; bool noisy = false;
            if (now != null)
            {
                now.done += dt; float share = now.done / now.seconds; noisy = now.loud.Length > 0; if (now.moving != null) now.moving.Rotate(0, 0, now.spin * dt, Space.Self);
                while (now.heard < now.loud.Length && share >= now.loud[now.heard]) { now.heard++; pit.Loud(Place(now)); pit.Say("That is loud. The nearest guard is coming to look.\nHide. The work done so far is kept.", 5); }
                while (now.told < now.lines.Length && share >= (now.told + .15f) / now.lines.Length) pit.Say(now.lines[now.told++], 6);
                if (share >= 1) flow.stages.First(s => s.objectiveId == now.stageId).radius = 400;
            }
            Show(act, now, wanted); World(dt, noisy, act); if (act) Return();
        }
        void Show(bool act, Job now, Job wanted)
        {
            if (panel == null) return; var j = now ?? (wanted != null && (wanted.man != null || wanted.done > 0) ? wanted : null); bool on = act && j != null; if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on); if (!on) return;
            float share = Mathf.Clamp01(j.done / j.seconds); fill.anchorMax = new Vector2(Mathf.Max(.002f, share), 1); string text = now != null ? j.doing + "  " + Mathf.FloorToInt(share * 100) + "%" : j.man != null ? "The foreman is " + Way(Place(j)) + ". Get within hearing." : j.doing + "  " + Mathf.FloorToInt(share * 100) + "%, stopped. Go back to it.";
            if (words.text != text) words.text = text;
        }
        string Way(Vector3 to)
        {
            var d = to - flow.player.transform.position; float turn = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 22.5f, 360); d.y = 0;
            return Mathf.RoundToInt(d.magnitude / 5) * 5 + " m " + new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[(int)(turn / 45)];
        }
        void World(float dt, bool noisy, bool act)
        {
            motor.volume = Mathf.MoveTowards(motor.volume, noisy && act ? .35f : 0, dt); if (motor.volume > 0 && !motor.isPlaying) motor.Play(); else if (motor.volume <= 0 && motor.isPlaying) motor.Stop();
            foreach (var j in jobs) if (j.off != null) { bool lit = flow.State(j.stageId) != ObjectiveState.Satisfied; if (j.off.activeSelf != lit) j.off.SetActive(lit); }
            if (water != null) { float s = Share(Pump); var p = water.position; p.y = Mathf.MoveTowards(p.y, waterY - waterDrop * s, dt * .3f); water.position = p; bool wet = s < 1 || p.y > waterY - waterDrop + .01f; if (water.gameObject.activeSelf != wet) water.gameObject.SetActive(wet); }
            if (bar != null) { var p = bar.position; p.y = Mathf.MoveTowards(p.y, barY + barLift * Mathf.SmoothStep(0, 1, Share(Crane)), dt * 3); bar.position = p; }
            if (ring != null) { var j = Find(Foreman); bool on = j != null && act && flow.State(Foreman) == ObjectiveState.Active; if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on); if (on) { ring.position = Place(j) + Vector3.up * .14f; float k = 1 + .08f * Mathf.Sin(Time.time * 3); ring.localScale = new Vector3(k, 1, k); } }
            if (barrier != null) { bool shut = pit.Changing && pit.ShiftTime > 60 && flow.State(Gate) != ObjectiveState.Satisfied; arm = Mathf.MoveTowards(arm, shut ? 0 : 66, dt * 40); barrier.localRotation = Quaternion.Euler(arm, 0, 0); }
        }
        // The gates open, and part of the first shift is sent back down to see why.
        void Return()
        {
            if (Searching || flow.State(Gate) != ObjectiveState.Satisfied) return; Searching = true; int n = 0; pit.lookouts.Blind(8);
            foreach (int i in searchers) { var g = pit.firstShift[i]; if (g == null || g.isDead || g.gameObject.activeSelf || rounds[i] == null) continue; g.gameObject.SetActive(true); g.StartRoute(rounds[i]); n++; }
            if (n > 0) pit.Say("THE GATES ARE OPEN\nThe first shift is coming back down to look.", 8);
        }
        // "03 / Bring the water down (1/2)": the first line counts, whichever comes first.
        void Titles()
        {
            foreach (var c in counts)
            {
                int n = c.ids.Count(i => flow.State(i) == ObjectiveState.Satisfied); MissionStage shown = null;
                foreach (var id in c.ids)
                {
                    var s = flow.stages.First(q => q.objectiveId == id); string old = s.presentation.Objectives; int cut = old.IndexOf('\n'); string text = c.title + " (" + n + "/" + c.ids.Length + ")" + (cut < 0 ? "" : old.Substring(cut)); if (text == old) continue;
                    s.presentation.Objectives = text; if (shown == null && flow.State(id) == ObjectiveState.Active) shown = s;
                }
                if (shown != null) shown.presentation.ShowObjective();
            }
        }
        void OnDestroy() { if (flow != null && ready) flow.Changed -= Titles; }
    }
}
