using System.Linq;
using UnityEngine;
using LtAhmed.MissionCompleteUI;

namespace LtAhmed.Missions
{
    // Results travel through the existing attempt receipt; this component never grants currency or XP.
    public sealed class MissionMasteryTracker : MonoBehaviour
    {
        public MissionFlowController flow;
        public MissionCinematicController cinematic;
        public NPCController[] guards;
        public string optionalIntelId="d17-memo", routeId="service-route";
        public float timeTargetSeconds=480;
        [TextArea] public string narrativeHandoff="GENESIS: a missing operative's last location is recorded in the file.";
        [TextArea] public string completionObjective="File recovered.\nMissing operative: GENESIS.";
        public string optionalIntelLabel="D-17 memo", routeLabel="Service route", timeTargetLabel="Under 8 min";
        [Tooltip("Optional scene-authored evidence set. Empty preserves existing mission debriefs.")]
        public string[] allEvidenceIds=System.Array.Empty<string>();
        [Tooltip("Optional wrong-choice interactions. Empty preserves existing mission debriefs.")]
        public string[] wrongChoiceIds=System.Array.Empty<string>();
        public string cleanChoiceLabel="Correct first time";
        public bool CleanChoice => wrongChoiceIds.All(id=>flow.State(id)!=ObjectiveState.Satisfied);
        string ChoiceDebrief => wrongChoiceIds.Length==0 ? "" : " · "+cleanChoiceLabel+": "+Mark(CleanChoice);
        [Tooltip("Optional scene-owned replay mark, set by that scene's own controller. Empty preserves existing mission debriefs.")]
        public string extraLabel="";
        [System.NonSerialized] public bool extraAchieved;
        string ExtraDebrief => string.IsNullOrEmpty(extraLabel) ? "" : " · "+extraLabel+": "+Mark(extraAchieved);
        public string[] clueOrderIds=System.Array.Empty<string>();
        public string[] clueOrderLabels=System.Array.Empty<string>();
        readonly System.Collections.Generic.List<string> clueOrder=new System.Collections.Generic.List<string>();
        public bool AllEvidence => allEvidenceIds.Length>0 && allEvidenceIds.All(id=>flow.State(id)==ObjectiveState.Satisfied);
        public string ClueOrder => string.Join(" → ",clueOrder);
        public string ClueOrderDisplay => string.Join(" → ",clueOrder.Select(id=>{
            int index=System.Array.IndexOf(clueOrderIds,id);
            return index>=0&&index<clueOrderLabels.Length&&!string.IsNullOrEmpty(clueOrderLabels[index])?clueOrderLabels[index]:id;
        }));
        void OnEnable(){if(flow!=null)flow.Changed+=RecordClueOrder;}
        void OnDisable(){if(flow!=null)flow.Changed-=RecordClueOrder;}
        void RecordClueOrder(){foreach(var id in clueOrderIds)if(flow.State(id)==ObjectiveState.Satisfied&&!clueOrder.Contains(id))clueOrder.Add(id);}
        string EvidenceDebrief => allEvidenceIds.Length==0 ? "" : "\nAll evidence: "+Mark(AllEvidence)+(wrongChoiceIds.Length>0&&clueOrderIds.Length==0?"":" · Clue order: "+ClueOrderDisplay);
        public float ElapsedSeconds { get; private set; }
        internal void RestoreElapsed(float seconds)=>ElapsedSeconds=seconds;
        public int Detections => guards.Where(g=>g!=null).Sum(g=>g.PlayerDetectionCount);
        public int Eliminations => guards.Count(g=>g!=null && g.HasConfirmedDeath);
        public bool Ghost => Detections==0;
        public bool Nonlethal => Eliminations==0;
        public bool OptionalIntel => flow.State(optionalIntelId)==ObjectiveState.Satisfied;
        public bool ServiceRoute => flow.State(routeId)==ObjectiveState.Satisfied;
        public bool TimeTarget => ElapsedSeconds<=timeTargetSeconds;
        void Update(){if(Time.timeScale>0 && flow!=null && flow.manager!=null && flow.manager.Session!=null && !flow.manager.MissionEnded && !flow.manager.CinematicBlocksGameplay)ElapsedSeconds+=Time.deltaTime;}
        public string Debrief => narrativeHandoff+"\n"+
            "Mastery — Ghost: "+Mark(Ghost)+" · No eliminations: "+Mark(Nonlethal)+" · "+optionalIntelLabel+": "+Mark(OptionalIntel)+" · "+routeLabel+": "+Mark(ServiceRoute)+" · "+timeTargetLabel+": "+Mark(TimeTarget)+ChoiceDebrief+ExtraDebrief+EvidenceDebrief;
        public void PresentDebrief(MissionCompleteController view)
        {
            if(view.objective!=null)view.objective.text=completionObjective;
            var label=view.status;
            label.rectTransform.sizeDelta=new Vector2(label.rectTransform.sizeDelta.x,allEvidenceIds.Length==0?100:135);
            label.fontSize=label.fontSizeMax=23;label.fontSizeMin=18;
            view.SetStatus("MASTERY  Ghost: "+Mark(Ghost)+" · No eliminations: "+Mark(Nonlethal)+"\n"+optionalIntelLabel+": "+Mark(OptionalIntel)+" · "+routeLabel+": "+Mark(ServiceRoute)+" · "+timeTargetLabel+": "+Mark(TimeTarget)+ChoiceDebrief+ExtraDebrief+EvidenceDebrief);
        }
        static string Mark(bool value)=>value?"YES":"—";
    }
}
