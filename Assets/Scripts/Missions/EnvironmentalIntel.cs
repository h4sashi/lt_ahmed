using TMPro;
using UnityEngine;
namespace LtAhmed.Missions
{
    public sealed class EnvironmentalIntel : MonoBehaviour
    {
        [System.Serializable] public sealed class Cue { public string objectiveId;[TextArea] public string text; [Tooltip("Optional: further cards, shown one after another.")] [TextArea] public string[] then=System.Array.Empty<string>(); }
        readonly System.Collections.Generic.Queue<string> next=new System.Collections.Generic.Queue<string>();
        public Cue[] cues=System.Array.Empty<Cue>();
        readonly System.Collections.Generic.HashSet<string> shown=new System.Collections.Generic.HashSet<string>();
        public MissionFlowController flow;
        public TMP_Text label;
        public Canvas canvas;
        [Tooltip("Keep a card on screen for its full time after a cutscene. Off preserves existing missions.")]
        public bool holdDuringCutscenes;
        [Min(1f)] public float cardSeconds=10;
        bool memoShown, fileShown, indexShown;
        float until;
        void OnEnable(){if(flow!=null)flow.Changed+=Refresh;}
        void OnDisable(){if(flow!=null)flow.Changed-=Refresh;}
        void Refresh()
        {
            if(cues.Length>0){foreach(var cue in cues)if(flow.State(cue.objectiveId)==ObjectiveState.Satisfied&&shown.Add(cue.objectiveId)){next.Clear();Show(cue.text);foreach(var more in cue.then)next.Enqueue(more);}return;}
            if(flow.State("classified-file")==ObjectiveState.Satisfied && !fileShown){fileShown=true;Show("CLASSIFIED / GENESIS\nOperative missing. Last contact: Genesis station.\nAhmed: He was still reporting after the clearance order.");}
            else if(flow.State("d17-memo")==ObjectiveState.Satisfied && !memoShown){memoShown=true;Show("D-17 / INTERNAL MEMO\nTransfer the archive before the inspection.\nRetain the original clearance stamp. — Records Office");}
            else if(flow.State("archive-index")==ObjectiveState.Satisfied && !indexShown){indexShown=true;Show("DIRECTOR / ROUTING INDEX\nGENESIS personnel file: west archive, active transfer.\nClearance logged at 0210. This routing slip was signed at 0240.");}
        }
        // Evidence collected before a checkpoint stays collected, without its card opening again.
        internal void MarkShown(System.Collections.Generic.IReadOnlyDictionary<string,ObjectiveState> states){foreach(var s in states)if(s.Value==ObjectiveState.Satisfied)shown.Add(s.Key);}
        void Show(string text){label.text=text;canvas.gameObject.SetActive(true);until=Time.time+cardSeconds;}
        void Update(){if(holdDuringCutscenes&&flow!=null&&flow.manager!=null&&flow.manager.CinematicBlocksGameplay)until+=Time.deltaTime;if(canvas!=null && canvas.gameObject.activeSelf && (Time.time>=until || flow.manager.MissionEnded)){if(next.Count>0&&!flow.manager.MissionEnded)Show(next.Dequeue());else canvas.gameObject.SetActive(false);}}
    }
}
