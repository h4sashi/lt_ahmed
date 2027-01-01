using System.Linq;
using TMPro;
using UnityEngine;

namespace LtAhmed.Missions
{
    // Whoever stages a mission lends its voice and its noise to the long jobs.
    public interface ISiteVoice { void Say(string words, float seconds); void Loud(Vector3 at); }

    // Long jobs for any mission. A job goes on only while the player is near it; walking away keeps what is done,
    // so hiding from a guard costs time and nothing else. A job is a Reach stage whose point hangs out of reach until the work is finished.
    [DefaultExecutionOrder(82)]
    public sealed class LongWork : MonoBehaviour
    {
        [System.Serializable] public sealed class Job
        {
            public string stageId, doing; public Transform at; public float reach = 2.6f, seconds = 10;
            [Tooltip("Share of the job at which the nearest guard hears it.")] public float[] loud = System.Array.Empty<float>();
            [Tooltip("Turns while the job goes on.")] public Transform moving; public Vector3 spin;
            [Tooltip("Gone when the job is finished.")] public GameObject off;
            [System.NonSerialized] public float done; [System.NonSerialized] public int heard;
        }
        [System.Serializable] public sealed class Count { public string title; public string[] ids; }

        public MissionFlowController flow; public MonoBehaviour site; public Job[] jobs = System.Array.Empty<Job>(); public Count[] counts = System.Array.Empty<Count>();
        public Canvas panel; public TMP_Text words; public RectTransform fill;
        public Job Current { get; private set; }
        public int Noises { get; private set; }
        AudioSource sound; bool ready; ISiteVoice voice;

        public Job Find(string id) => jobs.FirstOrDefault(j => j.stageId == id);
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public bool Near(Job j) => Flat(flow.player.transform.position, j.at.position) <= j.reach;
        void Awake()
        {
            voice = site as ISiteVoice; if (panel != null) panel.gameObject.SetActive(false); const int rate = 22050; var d = new float[rate]; var dice = new System.Random(5); float low = 0;
            for (int i = 0; i < d.Length; i++) { float t = i / (float)rate, q = t % .5f; low += ((float)dice.NextDouble() * 2 - 1 - low) * .3f; d[i] = (low * .6f + Mathf.Sin(q * 2 * Mathf.PI * 420) * .15f) * Mathf.Exp(-q * 9); }
            var clip = AudioClip.Create("Work", d.Length, 1, rate, false); clip.SetData(d, 0); sound = gameObject.AddComponent<AudioSource>(); sound.clip = clip; sound.loop = true; sound.playOnAwake = false; sound.volume = .3f;
        }
        void Update()
        {
            if (flow == null || !flow.Initialized) return; if (!ready) { ready = true; Titles(); flow.Changed += Titles; }
            bool act = flow.CanAct; Job now = null, begun = null;
            foreach (var j in jobs)
            {
                var state = flow.State(j.stageId); if (j.off != null && j.off.activeSelf != (state != ObjectiveState.Satisfied)) j.off.SetActive(state != ObjectiveState.Satisfied); if (state != ObjectiveState.Active) continue;
                if (now == null && act && !flow.player.IsCarryingBody && !flow.player.IsAttacking && Near(j)) now = j; if (begun == null && j.done > 0) begun = j;
            }
            Current = now; if (now != null)
            {
                now.done += Time.deltaTime; if (now.moving != null) now.moving.Rotate(now.spin * Time.deltaTime, Space.Self); float share = now.done / now.seconds;
                while (now.heard < now.loud.Length && share >= now.loud[now.heard]) { now.heard++; Noises++; voice?.Loud(now.at.position); voice?.Say("That was loud. A guard is coming to look.\nHide. The work so far is kept.", 5); }
                if (share >= 1) flow.stages.First(s => s.objectiveId == now.stageId).radius = 400;
            }
            bool noise = now != null && Time.timeScale > 0; if (sound.isPlaying != noise) { if (noise) sound.Play(); else sound.Stop(); }
            var shown = now ?? begun; bool on = act && shown != null; if (panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on); if (!on) return;
            float part = Mathf.Clamp01(shown.done / shown.seconds); fill.anchorMax = new Vector2(Mathf.Max(.002f, part), 1); string text = shown.doing + "  " + Mathf.FloorToInt(part * 100) + "%" + (now != null ? "" : ", stopped. Go back to it."); if (words.text != text) words.text = text;
        }
        // "Take away the wheel blocks (1/3)"
        void Titles()
        {
            foreach (var c in counts)
            {
                int n = c.ids.Count(i => flow.State(i) == ObjectiveState.Satisfied); MissionStage shown = null;
                foreach (var id in c.ids) { var s = flow.stages.First(q => q.objectiveId == id); string text = c.title + " (" + n + "/" + c.ids.Length + ")"; if (s.presentation.Objectives == text) continue; s.presentation.Objectives = text; if (shown == null && flow.State(id) == ObjectiveState.Active) shown = s; }
                if (shown != null) shown.presentation.ShowObjective();
            }
        }
        void OnDestroy() { if (flow != null && ready) flow.Changed -= Titles; }
    }
}
