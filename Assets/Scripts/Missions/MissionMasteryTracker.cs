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
        public float ElapsedSeconds { get; private set; }
        public int Detections => guards.Where(g=>g!=null).Sum(g=>g.PlayerDetectionCount);
        public int Eliminations => guards.Count(g=>g!=null && g.HasConfirmedDeath);
        public bool Ghost => Detections==0;
        public bool Nonlethal => Eliminations==0;
        public bool OptionalIntel => flow.State(optionalIntelId)==ObjectiveState.Satisfied;
        public bool ServiceRoute => flow.State(routeId)==ObjectiveState.Satisfied;
        public bool TimeTarget => ElapsedSeconds<=timeTargetSeconds;
        void Update(){if(Time.timeScale>0 && flow!=null && flow.manager!=null && flow.manager.Session!=null && !flow.manager.MissionEnded && (cinematic==null || !cinematic.IsBlockingGameplay))ElapsedSeconds+=Time.deltaTime;}
        public string Debrief => "GENESIS: a missing operative's last location is recorded in the file.\n"+
            "Mastery — Ghost: "+Mark(Ghost)+" · No eliminations: "+Mark(Nonlethal)+" · D-17 memo: "+Mark(OptionalIntel)+" · Service route: "+Mark(ServiceRoute)+" · Under 8 min: "+Mark(TimeTarget);
        public void PresentDebrief(MissionCompleteController view)
        {
            view.objective.text="File recovered.\nMissing operative: GENESIS.";
            var label=view.status;
            label.rectTransform.sizeDelta=new Vector2(label.rectTransform.sizeDelta.x,100);
            label.fontSize=label.fontSizeMax=23;label.fontSizeMin=18;
            view.SetStatus("MASTERY  Ghost: "+Mark(Ghost)+" · No eliminations: "+Mark(Nonlethal)+"\nD-17 memo: "+Mark(OptionalIntel)+" · Service route: "+Mark(ServiceRoute)+" · Under 8 min: "+Mark(TimeTarget));
        }
        static string Mark(bool value)=>value?"YES":"—";
    }
}
