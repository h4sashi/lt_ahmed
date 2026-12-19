using UnityEngine;

namespace LtAhmed.Missions
{
    // Local physical continuity: the door stays open after arrival; the folder follows the active actor's hand.
    [DefaultExecutionOrder(75)]
    public sealed class MissionCinematicWorldAction : MonoBehaviour
    {
        public MissionCinematicController opening;
        public Transform doorHinge;
        public Transform doorHandle;
        public Animator openingActor;
        public Animator registryClerk;
        public Vector3 clerkPosition=new Vector3(32,0,8);
        public float clerkYaw=180;
        public MissionClosingSequence closing;
        public Animator closingActor;
        public Transform recoveredFolder;
        public Transform documentGrip;
        public Transform documentPalm;
        public Transform documentRest;
        public Quaternion documentRotationInHand=Quaternion.identity;
        public bool refinedActing;
        // Enabled only by the Paper Trail arrival authoring pass.
        public bool briskEntry;
        // Use the authored hand motion without a second arm solver fighting it.
        public bool authoredDoorEntry;
        public bool settleEntryRightArm;
        public Quaternion entryRightUpperRest=Quaternion.identity;
        public Quaternion entryRightForearmRest=Quaternion.identity;
        public Quaternion entryRightWristRest=Quaternion.identity;
        public bool restrainedCommanderGestures;
        public float radioGestureStart=21.95f, radioGestureEnd=26.4f;
        public float observationStart=17, observationEnd=22;
        public Quaternion[] commanderArmPose=System.Array.Empty<Quaternion>();
        static readonly HumanBodyBones[] CommanderArmBones={
            HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand
        };
        Vector3 folderPosition;
        Quaternion folderRotation;
        void Awake(){if(recoveredFolder!=null){folderPosition=recoveredFolder.position;folderRotation=recoveredFolder.rotation;}}
        public void RebindActor(Animator previous,Animator current)
        {
            if(previous==null || current==null || (openingActor!=previous && closingActor!=previous))return;
            previous.Rebind();EnemyModelReplacement.SetNeutralPose(previous);
            if(openingActor==previous)
            {
                entryRightUpperRest=RetargetRotation(previous,current,HumanBodyBones.RightUpperArm,entryRightUpperRest,false);
                entryRightForearmRest=RetargetRotation(previous,current,HumanBodyBones.RightLowerArm,entryRightForearmRest,false);
                entryRightWristRest=RetargetRotation(previous,current,HumanBodyBones.RightHand,entryRightWristRest,true);
                if(commanderArmPose!=null && commanderArmPose.Length==CommanderArmBones.Length)
                {
                    var pose=new Quaternion[CommanderArmBones.Length];
                    for(int i=0;i<pose.Length;i++)pose[i]=RetargetRotation(previous,current,CommanderArmBones[i],commanderArmPose[i],true);
                    commanderArmPose=pose;
                }
                openingActor=current;
            }
            if(closingActor==previous)
            {
                var oldHand=previous.GetBoneTransform(HumanBodyBones.RightHand);
                var hand=current.GetBoneTransform(HumanBodyBones.RightHand);
                if(oldHand!=null && hand!=null)
                {
                    var oldRotation=Quaternion.Inverse(previous.transform.rotation)*oldHand.rotation;
                    var newRotation=Quaternion.Inverse(current.transform.rotation)*hand.rotation;
                    documentRotationInHand=Quaternion.Inverse(newRotation)*oldRotation*documentRotationInHand;
                    if(documentPalm!=null && documentPalm.IsChildOf(previous.transform))
                    {
                        var palm=new GameObject(documentPalm.name).transform;
                        palm.SetParent(hand,false);
                        var middle=current.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                        palm.position=middle!=null?Vector3.Lerp(hand.position,middle.position,.55f):hand.position;
                        documentPalm=palm;
                    }
                }
                closingActor=current;
            }
        }
        static Quaternion RetargetRotation(Animator previous,Animator current,HumanBodyBones bone,Quaternion rotation,bool local)
        {
            var from=previous.GetBoneTransform(bone);var to=current.GetBoneTransform(bone);
            if(from==null || to==null)return rotation;
            var before=local?from.localRotation:Quaternion.Inverse(previous.transform.rotation)*from.rotation;
            var after=local?to.localRotation:Quaternion.Inverse(current.transform.rotation)*to.rotation;
            return after*Quaternion.Inverse(before)*rotation;
        }
        public void Evaluate()
        {
            if(doorHinge!=null&&opening!=null){float time=opening.IsBlockingGameplay?(float)opening.opening.time:30;float angle=Mathf.SmoothStep(0,-100,Mathf.InverseLerp(authoredDoorEntry?6.95f:briskEntry?6.85f:9,authoredDoorEntry?7.85f:briskEntry?7.5f:12,time));doorHinge.localRotation=Quaternion.Euler(0,angle,0);}
            if(!authoredDoorEntry&&opening!=null&&opening.IsBlockingGameplay&&openingActor!=null&&doorHandle!=null){float time=(float)opening.opening.time;float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(briskEntry?6.5f:7.5f,briskEntry?6.8f:8.5f,time))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(briskEntry?7.1f:9.5f,briskEntry?7.5f:10.3f,time)));Reach(openingActor,false,doorHandle.position,weight);}
            if(authoredDoorEntry&&settleEntryRightArm&&opening!=null&&opening.IsBlockingGameplay&&openingActor!=null&&openingActor.isHuman)
                SettleRightArm((float)opening.opening.time);
            if(restrainedCommanderGestures&&opening!=null&&opening.IsBlockingGameplay&&openingActor!=null&&openingActor.isHuman)
                RestrainCommanderGestures((float)opening.opening.time);
            if(refinedActing&&opening!=null&&opening.IsBlockingGameplay&&openingActor!=null){
                float t=(float)opening.opening.time;float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(observationStart,observationStart+1,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(observationEnd-1,observationEnd,t)));
                var neck=openingActor.GetBoneTransform(HumanBodyBones.Neck);var head=openingActor.GetBoneTransform(HumanBodyBones.Head);
                float yaw=Mathf.Sin((t-observationStart)*1.2f)*22*weight;
                if(neck!=null)neck.localRotation*=Quaternion.Euler(0,yaw*.35f,0);if(head!=null)head.localRotation*=Quaternion.Euler(-3*weight,yaw*.65f,0);
            }
            if(registryClerk!=null&&opening!=null&&!opening.IsBlockingGameplay){var head=registryClerk.GetBoneTransform(HumanBodyBones.Head);if(head!=null){var p=registryClerk.transform.position;p.x=clerkPosition.x;p.z=clerkPosition.z;p.y+=2.8f-head.position.y;registryClerk.transform.position=p;registryClerk.transform.rotation=Quaternion.Euler(0,clerkYaw,0);}}
            if(closing!=null&&closing.IsPlaying&&closingActor!=null&&recoveredFolder!=null){
                float time=(float)closing.director.time;
                if(documentGrip!=null&&documentRest!=null)EvaluateDocumentPickup(time);
                else {float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,2.8f,time));float held=t*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,8,time)));Reach(closingActor,true,new Vector3(89.45f,2.05f,14.8f),held);var hand=closingActor.GetBoneTransform(HumanBodyBones.RightHand);if(hand==null)return;recoveredFolder.position=Vector3.Lerp(folderPosition,hand.position+hand.forward*.1f,t);recoveredFolder.rotation=Quaternion.Slerp(folderRotation,hand.rotation*Quaternion.Euler(0,90,0),t);var head=closingActor.GetBoneTransform(HumanBodyBones.Head);if(head!=null)head.rotation=Quaternion.Slerp(head.rotation,Quaternion.LookRotation(recoveredFolder.position-head.position,Vector3.up),held*.35f);}
            }
        }
        public void EvaluateDocumentPickup(float time)
        {
            if(closingActor==null||recoveredFolder==null||documentGrip==null||documentRest==null)return;
            var hand=closingActor.GetBoneTransform(HumanBodyBones.RightHand);var head=closingActor.GetBoneTransform(HumanBodyBones.Head);
            if(hand==null||head==null)return;
            recoveredFolder.SetPositionAndRotation(documentRest.position,documentRest.rotation);
            var contact=documentGrip.position;
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.6f,2.65f,time));
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1.6f,time))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,9.3f,time)));
            var spine=closingActor.GetBoneTransform(HumanBodyBones.Spine);
            float lean=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1.3f,time))*(1-lift);
            if(spine!=null)spine.rotation=Quaternion.AngleAxis(42*lean,closingActor.transform.right)*spine.rotation;
            var reading=head.position-Vector3.up*.55f+closingActor.transform.forward*.35f+closingActor.transform.right*.50f;
            Reach(closingActor,true,Vector3.Lerp(contact,reading,lift),weight,documentPalm);
            if(time>=1.6f){
                var normal=(-closingActor.transform.forward+Vector3.up*.35f).normalized;
                var readingRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(closingActor.transform.forward,normal).normalized,normal);
                var folderRotation=Quaternion.Slerp(documentRest.rotation,readingRotation,lift);
                hand.rotation=Quaternion.Slerp(hand.rotation,folderRotation*Quaternion.Inverse(documentRotationInHand),weight);
                recoveredFolder.rotation=hand.rotation*documentRotationInHand;
                // The actual edge grip, rather than the folder's centre, follows the palm.
                recoveredFolder.position+=(documentPalm!=null?documentPalm.position:hand.position)-documentGrip.position;
            }
            if(weight>0)head.rotation=Quaternion.Slerp(head.rotation,Quaternion.LookRotation(recoveredFolder.position-head.position,Vector3.up),lift*weight*.45f);
        }
        void RestrainCommanderGestures(float time)
        {
            if(commanderArmPose==null||commanderArmPose.Length!=CommanderArmBones.Length)return;
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(radioGestureStart,radioGestureStart+.7f,time))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(radioGestureEnd-.8f,radioGestureEnd,time)));
            if(weight<=0)return;
            for(int i=0;i<CommanderArmBones.Length;i++){
                var bone=openingActor.GetBoneTransform(CommanderArmBones[i]);
                if(bone!=null)bone.localRotation=Quaternion.Slerp(bone.localRotation,commanderArmPose[i],weight*(i<3?.85f:.65f));
            }
        }
        void SettleRightArm(float time)
        {
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.35f,7.8f,time))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.05f,8.65f,time)));
            if(weight<=0)return;
            var upper=openingActor.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var lower=openingActor.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var hand=openingActor.GetBoneTransform(HumanBodyBones.RightHand);
            if(upper==null||lower==null||hand==null)return;
            // Settle beside the torso with a soft elbow; do not chase the moving handle.
            var relaxedUpper=openingActor.transform.rotation*entryRightUpperRest;
            upper.rotation=Quaternion.Slerp(upper.rotation,relaxedUpper,weight);
            var relaxedLower=openingActor.transform.rotation*entryRightForearmRest;
            lower.rotation=Quaternion.Slerp(lower.rotation,relaxedLower,weight);
            hand.localRotation=Quaternion.Slerp(hand.localRotation,entryRightWristRest,weight);
        }
        static void Reach(Animator actor,bool right,Vector3 target,float weight,Transform contact=null)
        {
            if(weight<=0)return;var upper=actor.GetBoneTransform(right?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);var lower=actor.GetBoneTransform(right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);var hand=actor.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);if(upper==null||lower==null||hand==null)return;
            var tip=contact!=null?contact:hand;
            var a=upper.rotation;var b=lower.rotation;float length=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,tip.position);target=upper.position+Vector3.ClampMagnitude(target-upper.position,length-.01f);
            for(int i=0;i<5;i++){lower.rotation=Quaternion.FromToRotation(tip.position-lower.position,target-lower.position)*lower.rotation;upper.rotation=Quaternion.FromToRotation(tip.position-upper.position,target-upper.position)*upper.rotation;}
            var solvedA=upper.rotation;var solvedB=lower.rotation;upper.rotation=Quaternion.Slerp(a,solvedA,weight);lower.rotation=Quaternion.Slerp(b,solvedB,weight);
        }
        void LateUpdate(){Evaluate();}
    }
}
