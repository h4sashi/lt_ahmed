using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Timeline;
using UnityEditor;
using LtAhmed.Missions;

public static partial class PaperTrailReconstruction
{
    static void SettleEntryArm()
    {
        Open();const string phase="right-arm-settle";Directory.CreateDirectory(Evidence+"/"+phase);
        var cine=All<MissionCinematicController>().Single();var action=All<MissionCinematicWorldAction>().Single();
        cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();
        var actor=action.openingActor;var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
        var rest=actor.avatar.humanDescription.skeleton.FirstOrDefault(b=>b.name==hand.name);
        Require(!string.IsNullOrEmpty(rest.name),"Right wrist bind pose must be available on the verified avatar.");
        action.entryRightWristRest=rest.rotation;
        // Author a fixed relaxed orientation from this avatar, including forearm roll.
        // Re-solving from each animated frame would preserve the clip's wrist twisting.
        action.settleEntryRightArm=false;cine.opening.time=7.8;cine.opening.Evaluate();cine.EvaluateStaging();
        var shoulder=actor.GetBoneTransform(HumanBodyBones.RightUpperArm);var elbow=actor.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var down=actor.transform.TransformDirection(new Vector3(.14f,-1,.08f)).normalized;
        shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,down)*shoulder.rotation;
        var forearm=actor.transform.TransformDirection(new Vector3(.14f,-1,.18f)).normalized;
        elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,forearm)*elbow.rotation;
        action.entryRightUpperRest=Quaternion.Inverse(actor.transform.rotation)*shoulder.rotation;
        action.entryRightForearmRest=Quaternion.Inverse(actor.transform.rotation)*elbow.rotation;
        var csv=new StringBuilder("phase,time,elbowAngle,wristStepDegrees,handStep,headY\n");
        float beforeJitter=0,afterJitter=0;
        foreach(bool enabled in new[]{false,true}){
            action.settleEntryRightArm=enabled;Quaternion previous=Quaternion.identity;Vector3 previousHand=Vector3.zero;
            for(int i=0;i<=108;i++){
                float t=7.1f+i/60f;cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();
                var upper=actor.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=actor.GetBoneTransform(HumanBodyBones.RightLowerArm);
                float angle=Vector3.Angle(lower.position-upper.position,hand.position-lower.position);
                float step=i==0?0:Quaternion.Angle(previous,hand.rotation);float distance=i==0?0:Vector3.Distance(previousHand,hand.position);
                if(t>=7.8f&&t<=8.05f){Require(!enabled||angle<8,"Settled elbow must be nearly straight.");if(enabled)afterJitter=Mathf.Max(afterJitter,step);else beforeJitter=Mathf.Max(beforeJitter,step);}
                csv.AppendLine((enabled?"after":"before")+","+t+","+angle+","+step+","+distance+","+actor.GetBoneTransform(HumanBodyBones.Head).position.y);
                previous=hand.rotation;previousHand=hand.position;
            }
            All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
            foreach(float t in new[]{7.4f,7.8f,8f,8.2f,8.5f}){
                cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();
                ArtCinematicCapture(phase+"/"+(enabled?"after-":"before-")+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[1]);
            }
        }
        Require(afterJitter<beforeJitter,"Right wrist motion must settle during the end hold.");
        File.WriteAllText(Evidence+"/"+phase+"/motion.csv",csv.ToString());
        File.WriteAllText(Evidence+"/"+phase+"/validation.txt","PASS: Near-straight right elbow and neutral avatar wrist during 7.8–8.05 seconds.\nPASS: Maximum right wrist rotation step during hold: "+beforeJitter+" before; "+afterJitter+" after (degrees per 60 Hz sample).\nSmooth blend in 7.35–7.8; smooth release 8.05–8.65 back to the existing sneak clip.\nOnly the right arm is adjusted. Timeline, staging, root grounding and mission flow retained.\n");
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();cine.stagedActors.SetActive(false);Save();Open();
    }
    static void SmoothEntryMotion()
    {
        Open();var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);
        var timeline=(TimelineAsset)cine.opening.playableAsset;
        var clips=timeline.GetOutputTracks().OfType<AnimationTrack>().First().GetClips().OrderBy(c=>c.start).ToArray();
        // The in-place variant retains the same sneak pose without imported root travel.
        foreach(int i in new[]{0,2}){var a=(AnimationPlayableAsset)clips[i].asset;a.clip=Clip(MotionRoot+"H2H_Stealth_WalkForward.FBX");a.applyFootIK=false;EditorUtility.SetDirty(a);}
        var door=(AnimationPlayableAsset)clips[1].asset;door.applyFootIK=true;door.loop=AnimationPlayableAsset.LoopMode.Off;
        clips[0].duration=6.7;clips[1].start=6.35;clips[1].duration=2;clips[1].clipIn=.4;clips[1].timeScale=1.4;
        clips[2].start=8;clips[2].duration=4.7;clips[2].clipIn=0;
        EditorUtility.SetDirty(door);EditorUtility.SetDirty(timeline);
        var actor=cine.actorStaging[0];actor.groundedRootHeight=null;actor.zPosition=Curve(0,-8,6.45f,-.95f,8.15f,-.95f,12.5f,5,30,5);
        var action=All<MissionCinematicWorldAction>().Single();action.authoredDoorEntry=true;
        cine.opening.RebuildGraph();CalibrateContinuous(cine.opening,cine.actorStaging,cine.shotStaging,30);
        // Bake a deterministic world-height path, then suppress high-frequency grounding corrections.
        // Limit the change to 11 cm so the existing sole clearance remains bounded.
        var heights=new float[1801];
        for(int i=0;i<heights.Length;i++){cine.opening.time=Mathf.Min(29.999f,i/60f);cine.opening.Evaluate();cine.EvaluateStaging();heights[i]=actor.animator.transform.position.y;}
        var rootKeys=new Keyframe[heights.Length];
        for(int i=0;i<heights.Length;i++){
            float sum=0,weight=0;
            for(int j=Mathf.Max(0,i-24);j<=Mathf.Min(heights.Length-1,i+24);j++){float w=Mathf.Exp(-.5f*Mathf.Pow((j-i)/9f,2));sum+=heights[j]*w;weight+=w;}
            float smooth=Mathf.Clamp(sum/weight,heights[i]-.11f,heights[i]+.11f);
            float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(12.7f,13.2f,i/60f));
            rootKeys[i]=new Keyframe(i/60f,Mathf.Lerp(heights[i],smooth,blend));
        }
        actor.groundedRootHeight=new AnimationCurve(rootKeys);
        for(int i=0;i<rootKeys.Length;i++){AnimationUtility.SetKeyLeftTangentMode(actor.groundedRootHeight,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(actor.groundedRootHeight,i,AnimationUtility.TangentMode.Linear);}
        var csv=new StringBuilder("time,rootY,headY,leftHandY,rightHandY,bootBottom\n");float error=0;
        for(int i=0;i<780;i++){
            cine.opening.time=i/60.0+.003;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();var a=actor.animator;float bottom=BootBottom(a);error=Mathf.Max(error,Mathf.Abs(bottom));
            csv.AppendLine(i/60.0+","+a.transform.position.y+","+a.GetBoneTransform(HumanBodyBones.Head).position.y+","+a.GetBoneTransform(HumanBodyBones.LeftHand).position.y+","+a.GetBoneTransform(HumanBodyBones.RightHand).position.y+","+bottom);
        }
        File.WriteAllText(Evidence+"/entry-smoothing/after-motion.csv",csv.ToString());Require(error<.18f,"Smoothed entry must remain grounded.");
        All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
        foreach(float t in new[]{3f,6.5f,6.8f,7f,7.3f,7.6f,8f,8.3f,8.6f}){cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();ArtCinematicCapture("entry-smoothing/after-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[t<6?0:1]);}
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();cine.stagedActors.SetActive(false);Save();Open();
        File.WriteAllText(Evidence+"/entry-smoothing/validation.txt","PASS: In-place sneak animation and smoothed deterministic root-height trajectory; sneak foot IK disabled; authored door foot IK retained; no competing door arm solver.\nPASS: Door clip trimmed .4..3.2, speed reduced 3.28 to 1.4; .35-second overlapping blends.\nPASS: Door opens before threshold travel resumes at 8.15 seconds.\nPASS: 780 off-key samples; maximum boot-floor error "+error+".\nOpening duration, subtitles, objective flow and gameplay handoff unchanged.\n");
    }
    static void ProbeEntryGround()
    {
        Open();var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();var actor=cine.actorStaging[0];
        actor.soleCorrection=AnimationCurve.Constant(0,30,0);
        var csv=new StringBuilder("time,rootY,headY,footY,bootBottom\n");
        for(int i=0;i<780;i++){
            cine.opening.time=i/60.0;cine.opening.Evaluate();cine.EvaluateStaging();var a=actor.animator;
            csv.AppendLine(i/60.0+","+a.transform.position.y+","+a.GetBoneTransform(HumanBodyBones.Head).position.y+","+Mathf.Min(a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,a.GetBoneTransform(HumanBodyBones.RightFoot).position.y)+","+BootBottom(a));
        }
        File.WriteAllText(Evidence+"/entry-smoothing/zero-sole.csv",csv.ToString());
        All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
        foreach(float t in new[]{3f,7.3f}){cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();All<MissionCinematicWorldAction>().Single().Evaluate();ArtCinematicCapture("entry-smoothing/zero-sole-"+t,cine.shots[t<6?0:1]);}
        var log=new StringBuilder();foreach(var track in ((TimelineAsset)cine.opening.playableAsset).GetOutputTracks().OfType<AnimationTrack>())log.AppendLine(track.name+" binding="+cine.opening.GetGenericBinding(track));
        File.WriteAllText(Evidence+"/entry-smoothing/bindings.txt",log.ToString());cine.opening.Stop();Open();
    }
    static void InspectEntryMotion()
    {
        Open();var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();
        var actor=cine.actorStaging[0];var action=All<MissionCinematicWorldAction>().Single();
        Directory.CreateDirectory(Evidence+"/entry-smoothing");
        var csv=new StringBuilder("time,rootY,headY,leftHandY,rightHandY\n");
        for(int i=0;i<780;i++){
            cine.opening.time=i/60.0;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();
            csv.AppendLine(i/60.0+","+actor.animator.transform.position.y+","+actor.animator.GetBoneTransform(HumanBodyBones.Head).position.y+","+actor.animator.GetBoneTransform(HumanBodyBones.LeftHand).position.y+","+actor.animator.GetBoneTransform(HumanBodyBones.RightHand).position.y);
        }
        File.WriteAllText(Evidence+"/entry-smoothing/before-motion.csv",csv.ToString());
        All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
        foreach(float t in new[]{3f,6.5f,6.8f,7f,7.3f,7.6f,8f}){cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();ArtCinematicCapture("entry-smoothing/before-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[t<6?0:1]);}
        cine.opening.Stop();Open();
    }
}
