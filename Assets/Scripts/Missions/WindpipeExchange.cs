using System.Linq;
using UnityEngine;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Local presentation of the existing observation/identification objective graph.
    public sealed class WindpipeExchange : MonoBehaviour
    {
        public MissionFlowController flow;
        public Transform westObservation,eastObservation;
        public GameObject droppedManifest;
        public GameObject archivedPortrait;
        public Animator courier,contact;
        public PlayableDirector exchangePresentation;
        public MissionCinematicController.StagedActor[] participantStaging=System.Array.Empty<MissionCinematicController.StagedActor>();
        public bool ObservedFromEast {get;private set;}
        bool observed;
        void OnEnable(){if(flow!=null)flow.Changed+=Refresh;}
        void OnDisable(){if(flow!=null)flow.Changed-=Refresh;}
        void Start(){Refresh();}
        void LateUpdate(){MissionCinematicController.EvaluateStaging(exchangePresentation,participantStaging,System.Array.Empty<MissionCinematicController.StagedShot>());}
        void Refresh()
        {
            if(droppedManifest!=null)droppedManifest.SetActive(flow.State("identify-courier")==ObjectiveState.Satisfied&&flow.State("manifest")!=ObjectiveState.Satisfied);
            if(archivedPortrait!=null)archivedPortrait.SetActive(flow.State("manifest")==ObjectiveState.Satisfied);
            if(!observed&&flow.State("observe-exchange")==ObjectiveState.Satisfied){
                observed=true;ObservedFromEast=Vector3.SqrMagnitude(flow.player.transform.position-eastObservation.position)<Vector3.SqrMagnitude(flow.player.transform.position-westObservation.position);
                flow.stages.Single(s=>s.objectiveId=="second-observation").destination=ObservedFromEast?westObservation:eastObservation;
            }
        }
    }
}
