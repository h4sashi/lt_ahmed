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
        public float ElapsedSeconds { get; private set; }
        public int Detections => guards.Where(g=>g!=null).Sum(g=>g.PlayerDetectionCount);
        public int Eliminations => guards.Count(g=>g!=null && g.HasConfirmedDeath);
        public bool Ghost => Detections==0;
        public bool Nonlethal => Eliminations==0;
        public bool OptionalIntel => flow.State(optionalIntelId)==ObjectiveState.Satisfied;
        public bool ServiceRoute => flow.State(routeId)==ObjectiveState.Satisfied;
        public bool TimeTarget => ElapsedSeconds<=timeTargetSeconds;
        void Update(){if(Time.timeScale>0 && flow!=null && flow.manager!=null && flow.manager.Session!=null && !flow.manager.MissionEnded && !flow.manager.CinematicBlocksGameplay)ElapsedSeconds+=Time.deltaTime;}
        public string Debrief => narrativeHandoff+"\n"+
            "Mastery — Ghost: "+Mark(Ghost)+" · No eliminations: "+Mark(Nonlethal)+" · "+optionalIntelLabel+": "+Mark(OptionalIntel)+" · "+routeLabel+": "+Mark(ServiceRoute)+" · "+timeTargetLabel+": "+Mark(TimeTarget);
        public void PresentDebrief(MissionCompleteController view)
        {
            view.objective.text=completionObjective;
            var label=view.status;
            label.rectTransform.sizeDelta=new Vector2(label.rectTransform.sizeDelta.x,100);
            label.fontSize=label.fontSizeMax=23;label.fontSizeMin=18;
            view.SetStatus("MASTERY  Ghost: "+Mark(Ghost)+" · No eliminations: "+Mark(Nonlethal)+"\n"+optionalIntelLabel+": "+Mark(OptionalIntel)+" · "+routeLabel+": "+Mark(ServiceRoute)+" · "+timeTargetLabel+": "+Mark(TimeTarget));
        }
        static string Mark(bool value)=>value?"YES":"—";
    }
}
