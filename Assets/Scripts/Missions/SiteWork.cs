using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // What has to be done around the clues of VISIONS & VAPOUR: listening, searching, carrying water, cutting power.
    // A job goes on only while the player is near it. Walking away keeps what is done, so hiding from a guard costs time and nothing else.
    [DefaultExecutionOrder(82)]
    public sealed class SiteWork : MonoBehaviour
    {
        public const string Listen = "overhear", Bed = "bed-", Page = "page-", Can = "water-can", Fill = "fill-can", Douse = "douse-barrel", Box = "power-box-", Key = "shutter-key", Truck = "stop-truck", Mast = "stop-radio", Gate = "unlock-gate";
        [System.Serializable] public sealed class Job
        {
            public string stageId; [Tooltip("Where it is, as the objective says it.")] public string place; public string text, doing; public Transform at; public float reach = 2.6f;
            [Tooltip("Zero: a clue, taken with the action button. It is only listed here for the objective text.")] public float seconds = 8;
            [Tooltip("Jobs of one group are counted together.")] public string group = "";
            [Tooltip("The job follows this guard. He must not be reached, only kept in hearing.")] public NPCController man;
            [Tooltip("Share of the job at which the nearest guard hears it.")] public float[] loud = System.Array.Empty<float>();
            [Tooltip("Said one after another while the job goes on.")] public string[] lines = System.Array.Empty<string>(); [Tooltip("Said when it is finished, or when the whole group is.")] public string after = "";
            public Transform moving; public float spin; [Tooltip("Go out when the job is finished.")] public GameObject[] off = System.Array.Empty<GameObject>();
            [System.NonSerialized] public float done; [System.NonSerialized] public int told, heard; [System.NonSerialized] public bool ended;
        }
        public VisionsSite site; public Job[] jobs = System.Array.Empty<Job>(); public Transform ring;
        [Header("The panel")] public Canvas panel; public TMP_Text words; public RectTransform fill;
        public Job Current { get; private set; }
        MissionFlowController flow; float nextText; string shownPlace = "", shownText = "";

        void Awake() { flow = site.flow; if (panel != null) panel.gameObject.SetActive(false); if (ring != null) ring.gameObject.SetActive(false); }
        public Job Find(string id) => jobs.FirstOrDefault(j => j.stageId == id);
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public Vector3 Place(Job j) => j.man != null ? j.man.transform.position : j.at.position;
        bool Active(Job j) => flow.State(j.stageId) == ObjectiveState.Active;
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;

        void Update()
        {
            if (flow == null || !flow.Initialized) return; bool act = flow.CanAct; Job now = null; float best = float.MaxValue; var here = flow.player.transform.position;
            foreach (var j in jobs)
            {
                if (j.ended) continue; if (Done(j.stageId)) { j.ended = true; foreach (var g in j.off) if (g != null) g.SetActive(false); continue; }
                if (!act || j.seconds <= 0 || !Active(j)) continue; if (j.man != null && j.man.isDead) { Finish(j); continue; }
                float d = Flat(here, Place(j)); if (d <= j.reach && d < best && !flow.player.IsCarryingBody && !flow.player.IsAttacking) { best = d; now = j; }
            }
            Current = now;
            if (now != null)
            {
                now.done += Time.deltaTime; float share = now.done / now.seconds; if (now.moving != null) now.moving.Rotate(0, 0, now.spin * Time.deltaTime, Space.Self);
                while (now.heard < now.loud.Length && share >= now.loud[now.heard]) { now.heard++; Loud(Place(now)); site.Say("That was loud. The nearest guard is coming to look.\nHide. The work done so far is kept.", 5); }
                while (now.told < now.lines.Length && share >= (now.told + .15f) / now.lines.Length) site.Say(now.lines[now.told++], 7);
                if (share >= 1) Finish(now);
            }
            Show(act, now); if (act && Time.time > nextText) { nextText = Time.time + .4f; Titles(); }
            if (ring != null) { var j = Find(Listen); bool on = act && j != null && Active(j) && !j.man.isDead; if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on); if (on) ring.position = Place(j) + Vector3.up * .14f; }
        }
        void Finish(Job j)
        {
            flow.stages.First(s => s.objectiveId == j.stageId).radius = 900;
            if (j.after != "" && (j.group == "" || jobs.Where(q => q.group == j.group).All(q => q == j || Done(q.stageId)))) site.Say(j.after, 6);
        }
        // The nearest guard, and only he, comes to look.
        public void Loud(Vector3 at)
        {
            if (NavMesh.SamplePosition(at, out var ground, 3f, NavMesh.AllAreas)) at = ground.position; float near = float.MaxValue;
            foreach (var g in site.lookouts.guards) if (g != null && !g.isDead && g.gameObject.activeInHierarchy) near = Mathf.Min(near, Vector3.Distance(g.transform.position, at));
            if (near < 200) Sounds.MakeSound(new Sound(at, near + .3f, Sound.SoundType.Interesting, 0, 4f));
        }
        void Show(bool act, Job now)
        {
            if (panel == null) return; var here = flow.player.transform.position; var j = now ?? jobs.Where(q => q.seconds > 0 && Active(q) && (q.man != null || q.done > 0)).OrderBy(q => Flat(here, Place(q))).FirstOrDefault();
            bool on = act && j != null; if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on); if (!on) return; float share = Mathf.Clamp01(j.done / j.seconds); fill.anchorMax = new Vector2(Mathf.Max(.002f, share), 1);
            string text = now != null ? j.doing + "  " + Mathf.FloorToInt(share * 100) + "%" : j.man != null ? "The guard on the road is " + Way(Place(j)) + ". Get within hearing." : j.doing + "  " + Mathf.FloorToInt(share * 100) + "%, stopped. Go back to it."; if (words.text != text) words.text = text;
        }
        string Way(Vector3 to)
        {
            var d = to - flow.player.transform.position; float turn = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 22.5f, 360); d.y = 0;
            return Mathf.RoundToInt(d.magnitude / 5) * 5 + " m " + new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[(int)(turn / 45)];
        }
        // The heading counts the clues; the line below it tells what is to be done where the player is just now.
        void Titles()
        {
            bool clues = !Done(VisionsSite.Found), way = Done(VisionsSite.Out) && !Done(Gate); if (!clues && !way) { shownText = ""; return; }
            var here = flow.player.transform.position; var open = jobs.Where(Active).ToArray(); if (open.Length == 0) return;
            var near = open.OrderBy(j => Flat(here, Place(j)) - (j.place == shownPlace ? 6 : 0)).First(); string line;
            if (near.stageId != Listen && Flat(here, Place(near)) > 40 && clues) { shownPlace = ""; line = "Search: " + string.Join(", ", new[] { "beds (north-east)", "burn yard (south-east)", "control building" }.Where((_, i) => !Done(VisionsSite.Clues[i]))) + "."; }
            else { shownPlace = near.place; line = near.place + ": " + near.text; if (near.group != "") { var g = jobs.Where(j => j.group == near.group).ToArray(); line += " (" + g.Count(j => Done(j.stageId)) + "/" + g.Length + ")"; } }
            string text = (clues ? "01 / Find out what happened here (" + VisionsSite.Clues.Count(Done) + " of 3)" : "03 / Get out by the east gate") + "\n" + line; if (text == shownText) return; shownText = text;
            foreach (var j in jobs) if (!Done(j.stageId)) flow.stages.First(s => s.objectiveId == j.stageId).presentation.Objectives = text;
            flow.stages.FirstOrDefault(s => s.required && flow.State(s.objectiveId) == ObjectiveState.Active)?.presentation.ShowObjective();
        }
    }
}
