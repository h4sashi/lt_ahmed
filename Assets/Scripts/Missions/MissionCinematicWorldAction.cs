using UnityEngine;

namespace LtAhmed.Missions
{
    // Local physical continuity: the door stays open after arrival; the recovered folder follows Ahmed's hand.
    [DefaultExecutionOrder(75)]
    public sealed class MissionCinematicWorldAction : MonoBehaviour
    {
        public MissionCinematicController opening;
        public Transform doorHinge;
        public Transform doorHandle;
        public Animator openingActor;
        public Animator registryClerk;
        public MissionClosingSequence closing;
        public Animator closingActor;
        public Transform recoveredFolder;
        public bool refinedActing;
        Vector3 folderPosition;
        Quaternion folderRotation;
        void Awake(){if(recoveredFolder!=null){folderPosition=recoveredFolder.position;folderRotation=recoveredFolder.rotation;}}
        public void Evaluate()
        {
            if(doorHinge!=null&&opening!=null){float time=opening.IsBlockingGameplay?(float)opening.opening.time:30;float angle=Mathf.SmoothStep(0,-100,Mathf.InverseLerp(9,12,time));doorHinge.localRotation=Quaternion.Euler(0,angle,0);}
            if(opening!=null&&opening.IsBlockingGameplay&&openingActor!=null&&doorHandle!=null){float time=(float)opening.opening.time;float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.5f,8.5f,time))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(9.5f,10.3f,time)));Reach(openingActor,false,doorHandle.position,weight);}
            if(refinedActing&&opening!=null&&opening.IsBlockingGameplay&&openingActor!=null){
                float t=(float)opening.opening.time;float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(17,18,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,22,t)));
                var neck=openingActor.GetBoneTransform(HumanBodyBones.Neck);var head=openingActor.GetBoneTransform(HumanBodyBones.Head);
                float yaw=Mathf.Sin((t-17)*1.2f)*22*weight;
                if(neck!=null)neck.localRotation*=Quaternion.Euler(0,yaw*.35f,0);if(head!=null)head.localRotation*=Quaternion.Euler(-3*weight,yaw*.65f,0);
            }
            if(registryClerk!=null&&opening!=null&&!opening.IsBlockingGameplay){var head=registryClerk.GetBoneTransform(HumanBodyBones.Head);if(head!=null){var p=registryClerk.transform.position;p.x=32;p.z=8;p.y+=2.8f-head.position.y;registryClerk.transform.position=p;registryClerk.transform.rotation=Quaternion.Euler(0,180,0);}}
            if(closing!=null&&closing.IsPlaying&&closingActor!=null&&recoveredFolder!=null){float time=(float)closing.director.time;float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,2.8f,time));float held=t*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,8,time)));Reach(closingActor,true,new Vector3(89.45f,2.05f,14.8f),held);var hand=closingActor.GetBoneTransform(HumanBodyBones.RightHand);if(hand==null)return;recoveredFolder.position=Vector3.Lerp(folderPosition,hand.position+hand.forward*.1f,t);recoveredFolder.rotation=Quaternion.Slerp(folderRotation,hand.rotation*Quaternion.Euler(0,90,0),t);var head=closingActor.GetBoneTransform(HumanBodyBones.Head);if(head!=null)head.rotation=Quaternion.Slerp(head.rotation,Quaternion.LookRotation(recoveredFolder.position-head.position,Vector3.up),held*.35f);}
        }
        static void Reach(Animator actor,bool right,Vector3 target,float weight)
        {
            if(weight<=0)return;var upper=actor.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);var lower=actor.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);var hand=actor.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);if(upper==null||lower==null||hand==null)return;
            var a=upper.rotation;var b=lower.rotation;float length=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);target=upper.position+Vector3.ClampMagnitude(target-upper.position,length-.01f);
            for(int i=0;i<5;i++){lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;upper.rotation=Quaternion.FromToRotation(hand.position-upper.position,target-upper.position)*upper.rotation;}
            var solvedA=upper.rotation;var solvedB=lower.rotation;upper.rotation=Quaternion.Slerp(a,solvedA,weight);lower.rotation=Quaternion.Slerp(b,solvedB,weight);
        }
        void LateUpdate(){Evaluate();}
    }
}
