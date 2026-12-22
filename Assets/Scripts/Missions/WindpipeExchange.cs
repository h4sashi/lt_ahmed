using System.Linq;
using UnityEngine;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Local presentation of the existing observation/identification objective graph.
    [DefaultExecutionOrder(80)] // Stage actor roots before attaching the case and discarded page.
    public sealed class WindpipeExchange : MonoBehaviour
    {
        public MissionFlowController flow;
        public Transform westObservation,eastObservation;
        public GameObject droppedManifest;
        public GameObject archivedPortrait;
        public Animator courier,contact;
        public PlayableDirector exchangePresentation;
        public MissionClosingSequence observationSequence,identificationSequence,reportSequence;
        public Transform observationCamera,identificationCamera,reportCamera;
        public Transform stagedManifest;
        [Tooltip("Full-screen page shown during part of the recovery report.")]
        public GameObject reportPage;
        public float reportPageStart=7,reportPageEnd=15;
        public Transform redCase,observationReturnCamera;
        public Vector3 redCaseStart;
        public Vector3 redCaseGrip;
        public Vector3 bookGrip;
        public Quaternion bookRotationInHand=Quaternion.identity;
        public Vector3 bookRestScale;
        public MissionCinematicController.StagedActor[] participantStaging=System.Array.Empty<MissionCinematicController.StagedActor>();
        public bool ObservedFromEast {get;private set;}
        bool observed;
        void OnEnable(){if(flow!=null)flow.Changed+=Refresh;}
        void OnDisable(){if(flow!=null)flow.Changed-=Refresh;}
        void Start(){Refresh();}
        public bool ParticipantsDeparted {get;private set;}
        Vector3 pageRelease;
        bool pageReleased;
        WindpipeParticipantExit[] exits;
        public WindpipeParticipantExit[] Exits => exits;
        void MoveParticipants(float time)
        {
            if(time<14||ParticipantsDeparted)return;
            if(exits==null){
                exits=identificationSequence.actorStaging.Select(a=>new WindpipeParticipantExit(a,14)).ToArray();
                // The waiting cast must never resume its looping exchange after this departure.
                exchangePresentation.Stop();exchangePresentation.enabled=false;
                courier.gameObject.SetActive(false);contact.gameObject.SetActive(false);
            }
            foreach(var exit in exits)exit.Tick(time);
            if(exits[0].Arrived&&redCase!=null)redCase.gameObject.SetActive(false);
            if(exits.All(e=>e.Arrived))CompleteDeparture();
        }
        void LateUpdate()
        {
            if(reportPage!=null){
                bool show=reportSequence!=null&&reportSequence.IsPlaying&&reportSequence.director.time>=reportPageStart&&reportSequence.director.time<reportPageEnd;
                if(reportPage.activeSelf!=show)reportPage.SetActive(show);
            }
            bool presenting=(observationSequence!=null&&observationSequence.IsPlaying)||(identificationSequence!=null&&identificationSequence.IsPlaying);
            if(presenting){if(!ParticipantsDeparted)exchangePresentation.Pause();
                if(redCase!=null&&identificationSequence!=null&&identificationSequence.IsPlaying){
                    MoveParticipants((float)identificationSequence.director.time);
                    if(!ParticipantsDeparted){
                        FrameCourierFace();
                        float lift=Mathf.InverseLerp(13.7f,14.5f,(float)identificationSequence.director.time);
                        if(lift>0&&(exits==null||!exits[0].Arrived))CarryCase(identificationSequence.actorStaging[0].animator,lift);
                    }
                }
                if(stagedManifest!=null&&identificationSequence!=null&&identificationSequence.IsPlaying){
                    float time=(float)identificationSequence.director.time;
                    var actor=identificationSequence.actorStaging[0].animator;
                    var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
                    if(time<11){
                        var middle=actor.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                        var palm=middle!=null?Vector3.Lerp(hand.position,middle.position,.55f):hand.position;
                        stagedManifest.rotation=hand.rotation*bookRotationInHand;
                        stagedManifest.position+=palm-stagedManifest.TransformPoint(bookGrip);
                        pageRelease=stagedManifest.position;
                    }
                    else{
                        if(!pageReleased){pageReleased=true;if(pageRelease==Vector3.zero)pageRelease=hand.position;}
                        float fall=Mathf.InverseLerp(11,11.8f,time);
                        stagedManifest.rotation=Quaternion.Slerp(hand.rotation*bookRotationInHand,droppedManifest.transform.rotation,fall);
                        if(bookRestScale!=Vector3.zero)stagedManifest.localScale=Vector3.Lerp(stagedManifest.localScale,bookRestScale,fall);
                        stagedManifest.position=Vector3.Lerp(pageRelease,droppedManifest.transform.position,fall)+Vector3.up*(Mathf.Sin(fall*Mathf.PI)*.35f);
                    }
                }
            }
            else{
                if(identificationSequence!=null&&identificationSequence.ReadyToComplete)CompleteDeparture();
                if(!ParticipantsDeparted){
                    if(exchangePresentation.state!=PlayState.Playing)exchangePresentation.Play();
                    MissionCinematicController.EvaluateStaging(exchangePresentation,participantStaging,System.Array.Empty<MissionCinematicController.StagedShot>());
                }
            }
            if(droppedManifest!=null&&identificationSequence!=null)droppedManifest.SetActive(identificationSequence.ReadyToComplete&&flow.State("manifest")!=ObjectiveState.Satisfied);
        }
        void CompleteDeparture()
        {
            if(ParticipantsDeparted)return;
            if(exits!=null)foreach(var exit in exits)exit.Complete();
            ParticipantsDeparted=true;exchangePresentation.Stop();exchangePresentation.enabled=false;
            courier.gameObject.SetActive(false);contact.gameObject.SetActive(false);
            foreach(var actor in identificationSequence.actorStaging)actor.animator.gameObject.SetActive(false);
            if(redCase!=null)redCase.gameObject.SetActive(false);
        }
        void CarryCase(Animator actor,float lift)
        {
            var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
            if(hand!=null)redCase.position=Vector3.Lerp(redCaseStart,hand.position-redCase.TransformVector(redCaseGrip),lift);
        }
        void Refresh()
        {
            if(droppedManifest!=null)droppedManifest.SetActive(flow.State("identify-courier")==ObjectiveState.Satisfied&&flow.State("manifest")!=ObjectiveState.Satisfied);
            if(archivedPortrait!=null)archivedPortrait.SetActive(flow.State("manifest")==ObjectiveState.Satisfied);
            if(!observed&&flow.State("observe-exchange")==ObjectiveState.Satisfied){
                observed=true;ObservedFromEast=Vector3.SqrMagnitude(flow.player.transform.position-eastObservation.position)<Vector3.SqrMagnitude(flow.player.transform.position-westObservation.position);
                flow.stages.Single(s=>s.objectiveId=="second-observation").destination=ObservedFromEast?westObservation:eastObservation;
            }
            FramePlayer(observationCamera,new Vector3(1,1.8f,-2),true);
            FramePlayer(observationReturnCamera,flow.player.transform.position+Vector3.up*1.4f,false);
            FrameIdentification();
            FramePlayer(reportCamera,flow.player.transform.position+Vector3.up*1.4f,false);
        }
        void FrameIdentification()
        {
            if(identificationSequence==null||flow.State("identify-courier")!=ObjectiveState.Satisfied||identificationSequence.ReadyToComplete)return;
            // The optical close-ups originate at the player's covered position; the character never approaches the courier.
            FramePlayer(identificationCamera,new Vector3(3,2.2f,-2),true);
            var eye=flow.player.transform.position+Vector3.up*2.7f;
            Vector3[] targets={new Vector3(3,2.3f,-2),new Vector3(4,.45f,-5),new Vector3(2,1.8f,-4),new Vector3(4,.35f,-5)};
            float[] lenses={11,15,24,13};
            for(int i=1;i<identificationSequence.cameras.Length;i++){
                // Lift the evidence/departure inserts above intervening walls; the face match stays at the covered eye.
                var position=eye+Vector3.up*(i==1?0:i==2?2:3);
                var camera=identificationSequence.cameras[i];camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(targets[i-1]-position));camera.m_Lens.FieldOfView=i==1?2*Mathf.Atan(1.25f/Vector3.Distance(position,targets[i-1]))*Mathf.Rad2Deg:lenses[i-1];
            }
            var courierStage=identificationSequence.actorStaging[0];
            float bearing=270+Mathf.DeltaAngle(270,Quaternion.LookRotation(flow.player.transform.position-courierStage.start).eulerAngles.y);
            float exit=Quaternion.LookRotation(courierStage.end-courierStage.start).eulerAngles.y;
            courierStage.yaw=new AnimationCurve(new Keyframe(0,270),new Keyframe(3.5f,bearing),new Keyframe(10.5f,bearing),new Keyframe(14,bearing+Mathf.DeltaAngle(bearing,exit)));
        }
        void FrameCourierFace()
        {
            var actor=identificationSequence.actorStaging[0].animator;
            var head=actor.GetBoneTransform(HumanBodyBones.Head);
            var camera=identificationSequence.cameras[1];
            var eye=flow.player.transform.position+Vector3.up*2.7f;
            var focus=head.position-Vector3.up*.12f;
            // A shoulder offset inside the recess clears the exchange lamp pole in the eastern view.
            eye-=Vector3.Cross(Vector3.up,(focus-eye).normalized)*.9f;
            camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            camera.m_Lens.FieldOfView=2*Mathf.Atan(.7f/Vector3.Distance(eye,focus))*Mathf.Rad2Deg;
        }
        void FramePlayer(Transform shot,Vector3 focus,bool overShoulder)
        {
            if(shot==null)return;var head=flow.player.transform.position+Vector3.up*1.9f;
            var direction=(focus-head).normalized;
            var position=overShoulder?head-direction*2.4f+Vector3.up*.6f:head+new Vector3(-3,1,2.5f);
            shot.SetPositionAndRotation(position,Quaternion.LookRotation((overShoulder?focus:head)-position));
        }
    }
}
