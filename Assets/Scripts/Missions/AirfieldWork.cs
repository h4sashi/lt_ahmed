using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // What has to be done on the airfield of VEILED SURGE around the signs, the archive and the way out.
    // A job goes on only while the player is near it. Walking away keeps what is done, so hiding from a guard costs time and nothing else.
    [DefaultExecutionOrder(82)]
    public sealed class AirfieldWork : MonoBehaviour
    {
        [System.Serializable] public sealed class Job
        {
            public string stageId; [Tooltip("What the objective says, and what the panel says while it is done.")] public string text, doing;
            [Tooltip("It can be done at any of these places.")] public Transform[] at = System.Array.Empty<Transform>(); public float reach = 2.6f, seconds = 8;
            [Tooltip("Jobs of one group are counted together.")] public string group = ""; [Tooltip("The job is no longer needed once this stage is done.")] public string until = "";
            [Tooltip("The job follows this guard. He must not be reached, only kept in hearing.")] public NPCController man;
            [Tooltip("Only from behind him: the player takes something off him.")] public bool behind;
            [Tooltip("What the panel calls him, and what it asks for while he is too far away.")] public string who = "Guard", ask = "Get within hearing.";
            [Tooltip("These pools of light go out when the job is finished.")] public LightZone[] dark = System.Array.Empty<LightZone>();
            [Tooltip("The job goes on anywhere, but only in the dark.")] public bool inTheDark;
            [Tooltip("Share of the job at which the nearest guard hears it.")] public float[] loud = System.Array.Empty<float>();
            [Tooltip("Said one after another while the job goes on.")] public string[] lines = System.Array.Empty<string>(); [Tooltip("Said when it is finished, or when the whole group is.")] public string after = "";
            public Transform moving; public float spin; public GameObject[] off = System.Array.Empty<GameObject>(), on = System.Array.Empty<GameObject>();
            [System.NonSerialized] public float done; [System.NonSerialized] public int told, heard; [System.NonSerialized] public bool ended;
        }
        [System.Serializable] public sealed class Goal { public string group, stageId; [Tooltip("So many of the group are enough.")] public int need = 1; }
        [System.Serializable] public sealed class Load { [Tooltip("In the left hand from the end of the first job to the end of the second.")] public Transform thing; public string from, to; [Tooltip("How far it hangs below the hand.")] public float drop = .5f; }
        public Load[] loads = System.Array.Empty<Load>();
        public VeiledSite site; public Job[] jobs = System.Array.Empty<Job>(); public Goal[] goals = System.Array.Empty<Goal>(); public Transform ring;
        [Header("The panel")] public Canvas panel; public TMP_Text words; public RectTransform fill;
        public Job Current { get; private set; }
        MissionFlowController flow; float nextText; string shownText = ""; Job shown;

        void Awake() { flow = site.flow; if (panel != null) panel.gameObject.SetActive(false); if (ring != null) ring.gameObject.SetActive(false); foreach (var j in jobs) foreach (var g in j.on) if (g != null) g.SetActive(false); }
        public Job Find(string id) => jobs.FirstOrDefault(j => j.stageId == id);
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public Vector3 Place(Job j) { if (j.man != null) return j.man.transform.position; var here = flow.player.transform.position; return j.inTheDark || j.at.Length == 0 ? here : j.at.OrderBy(t => Flat(t.position, here)).First().position; }
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        public int Count(string group) => jobs.Count(j => j.group == group && Done(j.stageId));
        Goal GoalOf(Job j) => goals.FirstOrDefault(g => g.group == j.group);
        public bool Wanted(Job j) => flow.State(j.stageId) == ObjectiveState.Active && (j.until == "" || !Done(j.until)) && (j.group == "" || GoalOf(j) == null || !Done(GoalOf(j).stageId));
        bool Hunted => site.lookouts.guards.Any(g => g != null && !g.isDead && g.gameObject.activeInHierarchy && g.SeesPlayer);

        static bool Behind(NPCController man, Vector3 at) { var d = at - man.transform.position; d.y = 0; return Vector3.Dot(man.transform.forward, d.normalized) < .2f; }

        // What is being carried hangs from the left hand, upright, and turns with the player.
        void LateUpdate()
        {
            if (loads.Length == 0 || flow == null || !flow.Initialized) return;
            foreach (var l in loads)
            {
                bool on = Done(l.from) && !Done(l.to) && flow.CanAct && !flow.player.IsCarryingBody; if (l.thing.gameObject.activeSelf != on) l.thing.gameObject.SetActive(on); if (!on) continue;
                var body = flow.player.CharacterAnimator; var hand = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.LeftHand) : null; if (hand == null) continue;
                l.thing.SetPositionAndRotation(hand.position + Vector3.down * l.drop, Quaternion.Euler(0, body.transform.eulerAngles.y + 90, 0));
            }
        }
        void Update()
        {
            if (flow == null || !flow.Initialized) return; bool act = flow.CanAct; Job now = null; float best = float.MaxValue; var here = flow.player.transform.position;
            foreach (var j in jobs)
            {
                if (j.ended) continue; if (Done(j.stageId)) { j.ended = true; foreach (var g in j.off) if (g != null) g.SetActive(false); foreach (var g in j.on) if (g != null) g.SetActive(true); foreach (var z in j.dark) if (z != null) z.on = false; continue; }
                if (!act || !Wanted(j)) continue; if (j.man != null && j.man.isDead) { Finish(j); continue; }
                float d = j.inTheDark ? 90 : Flat(here, Place(j)); bool can = j.inTheDark ? !site.rules.Lit(here) && !Hunted : d <= j.reach && (!j.behind || Behind(j.man, here)); if (can && d < best && !flow.player.IsCarryingBody && !flow.player.IsAttacking) { best = d; now = j; }
            }
            Current = now;
            if (now != null)
            {
                now.done += Time.deltaTime; float share = now.done / now.seconds; if (now.moving != null) now.moving.Rotate(0, 0, now.spin * Time.deltaTime, Space.Self);
                while (now.heard < now.loud.Length && share >= now.loud[now.heard]) { now.heard++; Loud(Place(now)); site.Say("That was loud. The nearest guard is coming to look.\nHide. The work done so far is kept.", 5); }
                while (now.told < now.lines.Length && share >= (now.told + .1f) / now.lines.Length) site.Say(now.lines[now.told++], 7);
                if (share >= 1) Finish(now);
            }
            if (act) foreach (var g in goals) if (flow.State(g.stageId) == ObjectiveState.Active && Count(g.group) >= g.need) Complete(g.stageId);
            Show(act, now); if (act && Time.time > nextText) { nextText = Time.time + .4f; Titles(); }
            if (ring != null) { var here2 = flow.player.transform.position; var j = jobs.Where(q => q.man != null && !q.man.isDead && Wanted(q)).OrderBy(q => Flat(here2, Place(q))).FirstOrDefault(); bool on = act && j != null && Wanted(j) && !j.man.isDead; if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on); if (on) ring.position = Place(j) + Vector3.up * .14f; }
        }
        public void Complete(string id) => flow.stages.First(s => s.objectiveId == id).radius = 9000;
        void Finish(Job j)
        {
            Complete(j.stageId); if (j.after == "") return; var g = GoalOf(j); int size = jobs.Count(q => q.group == j.group);
            if (j.group == "" || Count(j.group) + 1 >= (g != null ? g.need : size)) site.Say(j.after, 6);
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
            if (panel == null) return; var here = flow.player.transform.position; var j = now ?? jobs.Where(q => Wanted(q) && (q.man != null || q.inTheDark || q.done > 0)).OrderBy(q => Flat(here, Place(q))).FirstOrDefault();
            bool on = act && j != null; if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on); if (!on) return; float share = Mathf.Clamp01(j.done / j.seconds); fill.anchorMax = new Vector2(Mathf.Max(.002f, share), 1); string part = Mathf.FloorToInt(share * 100) + "%";
            string text = now != null ? j.doing + "  " + part : j.man != null ? j.who + ": " + Way(Place(j)) + ". " + j.ask : j.inTheDark ? (Hunted ? "They see you. " : "Too bright here. ") + "Listen from the dark.  " + part : j.doing + "  " + part + ", stopped. Go back to it."; if (words.text != text) words.text = text;
        }
        string Way(Vector3 to)
        {
            var d = to - flow.player.transform.position; float turn = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 22.5f, 360); d.y = 0;
            return Mathf.RoundToInt(d.magnitude / 5) * 5 + " m " + new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[(int)(turn / 45)];
        }
        // The heading is the objective of the mission; the line below it tells what can be done nearest to the player.
        void Titles()
        {
            var here = flow.player.transform.position; var open = jobs.Where(Wanted).ToArray(); var near = open.OrderBy(j => (j.inTheDark ? 30 : Flat(here, Place(j))) - (j == shown ? 6 : 0)).FirstOrDefault(); shown = near; string line = near != null ? near.text : site.Hint;
            if (near != null && near.group != "") { var g = GoalOf(near); line += " (" + Count(near.group) + "/" + (g != null ? g.need : jobs.Count(j => j.group == near.group)) + ")"; }
            string text = site.Heading + (string.IsNullOrEmpty(line) ? "" : "\n" + line); if (text == shownText) return; shownText = text;
            foreach (var s in flow.stages) if (s.required && !Done(s.objectiveId)) s.presentation.Objectives = text; if (flow.extractionBriefing != null) flow.extractionBriefing.Objectives = text;
            flow.stages.FirstOrDefault(s => s.required && flow.State(s.objectiveId) == ObjectiveState.Active)?.presentation.ShowObjective();
        }
    }
}
