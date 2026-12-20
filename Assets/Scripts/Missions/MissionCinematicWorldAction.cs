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
        [Tooltip("Align the wrist before contact and solve the palm against the document edge. Scene opt-in.")]
        public bool alignDocumentAtContact;
        [Tooltip("Bend from standing for a one-handed pickup, preserving both planted feet. Scene opt-in.")]
        public bool standingDocumentPickup;
        public float documentHoldEnd=8,documentReleaseEnd=9.3f;
        public float documentPickupLean=42;
        public Vector3 documentReadingOffset=new Vector3(.5f,-.55f,.35f);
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
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1.6f,time))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(documentHoldEnd,documentReleaseEnd,time)));
            var spine=closingActor.GetBoneTransform(HumanBodyBones.Spine);
            float lean=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1.3f,time))*(1-lift);
            if(standingDocumentPickup&&lean>0)PositionDocumentHips(-(Vector3.up*.46f+closingActor.transform.forward*.16f)*lean,75*lean);
            if(spine!=null)spine.rotation=Quaternion.AngleAxis(documentPickupLean*lean,closingActor.transform.right)*spine.rotation;
            if(alignDocumentAtContact&&spine!=null&&lean>0&&documentPalm!=null) {
                var upper=closingActor.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=closingActor.GetBoneTransform(HumanBodyBones.RightLowerArm);
                float arm=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
                var contactWrist=documentRest.rotation*Quaternion.Inverse(documentRotationInHand);
                var contactOffset=contactWrist*Quaternion.Inverse(hand.rotation)*(documentPalm.position-hand.position);
                // Different selected rigs have different shoulder heights and arm lengths.
                // Add only enough bend to reach the resting book, keeping feet/root fixed.
                for(int pass=0;pass<18&&Vector3.Distance(upper.position,contact-contactOffset)>arm-.012f;pass++)
                    spine.rotation=Quaternion.AngleAxis(1.25f*lean,closingActor.transform.right)*Quaternion.AngleAxis(-1.5f*lean,closingActor.transform.forward)*spine.rotation;
                if(standingDocumentPickup) {
                    // Accommodate a taller selected rig with a small knee flex instead
                    // of stretching the arm or leaving the palm above the book.
                    var delta=upper.position-(contact-contactOffset);var horizontal=Vector3.ProjectOnPlane(delta,Vector3.up);
                    float vertical=Mathf.Sqrt(Mathf.Max(0,(arm-.018f)*(arm-.018f)-horizontal.sqrMagnitude));
                    float drop=Mathf.Clamp(delta.y-vertical,0,.15f)*lean;
                    if(drop>0)PositionDocumentHips(Vector3.down*drop,0);
                }
            }
            if(standingDocumentPickup&&lean>0) {
                var hips=closingActor.GetBoneTransform(HumanBodyBones.Hips);
                var upper=closingActor.GetBoneTransform(HumanBodyBones.LeftUpperArm);var lower=closingActor.GetBoneTransform(HumanBodyBones.LeftLowerArm);var wrist=closingActor.GetBoneTransform(HumanBodyBones.LeftHand);
                // The free hand stays at the belt instead of reaching for the book.
                SolveDocumentLimb(upper,lower,wrist,hips.position-closingActor.transform.right*.32f+closingActor.transform.forward*.2f,lean);
            }
            if(standingDocumentPickup) {
                // Imported faces also use neck/chest skin weights. Move the complete
                // facial rig together instead of twisting just the mapped head bone.
                var chest=closingActor.GetBoneTransform(HumanBodyBones.Chest);
                if(chest!=null)chest.rotation=Quaternion.AngleAxis(7*lift,closingActor.transform.right)*chest.rotation;
            }
            var reading=head.position+Vector3.up*documentReadingOffset.y+closingActor.transform.forward*documentReadingOffset.z+closingActor.transform.right*documentReadingOffset.x;
            if(standingDocumentPickup) {
                var upper=closingActor.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=closingActor.GetBoneTransform(HumanBodyBones.RightLowerArm);
                float arm=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
                // Hold out from the shoulder on the same side as the pickup hand.
                // A head-centred target made shorter rigs fold the hand across the chest.
                reading=upper.position+closingActor.transform.forward*(arm*.9f)+Vector3.down*(arm*.1f);
            }
            var normal=(-closingActor.transform.forward+Vector3.up*.35f).normalized;
            var pageDirection=alignDocumentAtContact?-closingActor.transform.forward:closingActor.transform.forward;
            var readingRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(pageDirection,normal).normalized,normal);
            var alignedRotation=Quaternion.Slerp(documentRest.rotation,readingRotation,lift);
            if(alignDocumentAtContact) {
                // Solve the wrist joint with the rotated palm offset removed. Solving
                // directly to a finger/palm child shortens the apparent forearm when the
                // wrist turns and can leave the hand hovering above the resting book.
                var wrist=Quaternion.Slerp(hand.rotation,alignedRotation*Quaternion.Inverse(documentRotationInHand),weight);
                hand.rotation=wrist;
                var palmOffset=documentPalm!=null?documentPalm.position-hand.position:Vector3.zero;
                var wristTarget=Vector3.Lerp(contact,reading,lift)-palmOffset;
                ReachDocumentWrist(closingActor,wristTarget,weight);
                hand.rotation=wrist;
            }
            else Reach(closingActor,true,Vector3.Lerp(contact,reading,lift),weight,documentPalm);
            if(time>=1.6f){
                var folderRotation=Quaternion.Slerp(documentRest.rotation,readingRotation,lift);
                if(!alignDocumentAtContact)hand.rotation=Quaternion.Slerp(hand.rotation,folderRotation*Quaternion.Inverse(documentRotationInHand),weight);
                recoveredFolder.rotation=hand.rotation*documentRotationInHand;
                // The actual edge grip, rather than the folder's centre, follows the palm.
                recoveredFolder.position+=(documentPalm!=null?documentPalm.position:hand.position)-documentGrip.position;
            }
            if(weight>0&&!standingDocumentPickup) {
                var direction=(recoveredFolder.position-head.position).normalized;
                var look=alignDocumentAtContact?Quaternion.FromToRotation(closingActor.transform.forward,direction)*head.rotation:Quaternion.LookRotation(direction,Vector3.up);
                head.rotation=Quaternion.Slerp(head.rotation,look,lift*weight*(alignDocumentAtContact ? .3f : .45f));
            }
        }
        void PositionDocumentHips(Vector3 translation,float pitch)
        {
            var hips=closingActor.GetBoneTransform(HumanBodyBones.Hips);
            var left=closingActor.GetBoneTransform(HumanBodyBones.LeftFoot);var right=closingActor.GetBoneTransform(HumanBodyBones.RightFoot);
            if(hips==null||left==null||right==null)return;
            var leftPosition=left.position;var rightPosition=right.position;var leftRotation=left.rotation;var rightRotation=right.rotation;
            var leftKnee=closingActor.GetBoneTransform(HumanBodyBones.LeftLowerLeg);var rightKnee=closingActor.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            var leftHint=leftKnee.position+closingActor.transform.forward*.5f;var rightHint=rightKnee.position+closingActor.transform.forward*.5f;
            hips.position+=translation;
            hips.rotation=Quaternion.AngleAxis(pitch,closingActor.transform.right)*hips.rotation;
            SolveDocumentLimb(closingActor.GetBoneTransform(HumanBodyBones.LeftUpperLeg),leftKnee,left,leftPosition,1,leftHint);
            SolveDocumentLimb(closingActor.GetBoneTransform(HumanBodyBones.RightUpperLeg),rightKnee,right,rightPosition,1,rightHint);
            left.rotation=leftRotation;right.rotation=rightRotation;
        }
        static void ReachDocumentWrist(Animator actor,Vector3 target,float weight)
        {
            var upper=actor.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=actor.GetBoneTransform(HumanBodyBones.RightLowerArm);var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
            SolveDocumentLimb(upper,lower,hand,target,weight);
        }
        static void SolveDocumentLimb(Transform upper,Transform lower,Transform hand,Vector3 target,float weight,Vector3? hint=null)
        {
            if(weight<=0||upper==null||lower==null||hand==null)return;
            var a=upper.position;float first=Vector3.Distance(a,lower.position),second=Vector3.Distance(lower.position,hand.position);
            var direction=target-a;float distance=Mathf.Clamp(direction.magnitude,Mathf.Abs(first-second)+.001f,first+second-.001f);direction=direction.normalized;target=a+direction*distance;
            var bend=Vector3.ProjectOnPlane((hint??lower.position)-a,direction);if(bend.sqrMagnitude<.000001f)bend=Vector3.Cross(direction,upper.forward);
            float along=(first*first-second*second+distance*distance)/(2*distance);float height=Mathf.Sqrt(Mathf.Max(0,first*first-along*along));
            var elbow=a+direction*along+bend.normalized*height;var originalUpper=upper.rotation;var originalLower=lower.rotation;
            upper.rotation=Quaternion.FromToRotation(lower.position-a,elbow-a)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
            var solvedUpper=upper.rotation;var solvedLower=lower.rotation;upper.rotation=Quaternion.Slerp(originalUpper,solvedUpper,weight);lower.rotation=Quaternion.Slerp(originalLower,solvedLower,weight);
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
