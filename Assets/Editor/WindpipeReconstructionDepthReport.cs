using System;
using System.Linq;
using LtAhmed.Missions;
using UnityEngine;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    static void BuildWindpipeReportPerformance(MissionClosingSequence sequence,WindpipeExchange local)
    {
        // Use the already tested one-handed standing recovery rig, including selected-character retargeting.
        sequence.showGameplayPlayer=false;local.reportCamera=null;
        var hero=Actor("ahmed",sequence.actors.transform,new Vector3(4,0,-4.68f),180);sequence.playerActor=hero;
        var poseRoot=hero.transform.parent;var bones=poseRoot.GetComponentsInChildren<Transform>(true);
        var positions=bones.Select(t=>t.localPosition).ToArray();var rotations=bones.Select(t=>t.localRotation).ToArray();
        Action reset=()=>{for(int i=0;i<bones.Length;i++){bones[i].localPosition=positions[i];bones[i].localRotation=rotations[i];}};
        var position=Floor(new Vector3(4,0,-4.68f));
        sequence.actorStaging=new[]{new MissionCinematicController.StagedActor{animator=hero,start=position,end=position,euler=new Vector3(0,180,0),groundFeet=true,yaw=AnimationCurve.Constant(0,23,180)}};
        var timeline=(TimelineAsset)sequence.director.playableAsset;
        var body=timeline.CreateTrack<AnimationTrack>(null,"One-handed pickup / standing review");body.trackOffset=TrackOffset.ApplyTransformOffsets;sequence.director.SetGenericBinding(body,hero);
        Motion(body,"Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/Standing_Idle.FBX",0,23);
        sequence.shotStaging=new[]{new MissionCinematicController.StagedShot{camera=sequence.cameras[0],actor=hero,focusBone=HumanBodyBones.Chest,offset=new Vector3(-3.8f,1,-2.6f)}};
        var book=Object.Instantiate(local.droppedManifest,sequence.actors.transform).transform;book.name="Recovered manifest / standing review";book.gameObject.SetActive(true);
        foreach(var child in book.GetComponentsInChildren<Transform>(true))child.gameObject.isStatic=false;
        var restPosition=book.position;var restRotation=book.rotation;
        var rest=Group("Manifest / resting pose",sequence.actors.transform);rest.SetPositionAndRotation(restPosition,restRotation);
        var action=sequence.gameObject.AddComponent<MissionCinematicWorldAction>();action.closing=sequence;action.closingActor=hero;action.recoveredFolder=book;action.documentRest=rest;
        action.alignDocumentAtContact=true;action.standingDocumentPickup=true;action.documentHoldEnd=23;action.documentReleaseEnd=24;action.documentPickupLean=15;action.documentReadingOffset=new Vector3(-.2f,-.65f,.6f);
        var bounds=new Bounds();bool found=false;
        foreach(var mesh in book.GetComponentsInChildren<MeshFilter>(true))for(int i=0;i<8;i++){
            var b=mesh.sharedMesh.bounds;var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));var point=book.InverseTransformPoint(mesh.transform.TransformPoint(corner));
            if(!found){bounds=new Bounds(point,Vector3.zero);found=true;}else bounds.Encapsulate(point);
        }
        Require(found,"Existing manifest mesh bounds resolve");
        var grip=Group("Manifest / edge grip",book);grip.localPosition=new Vector3(bounds.min.x+.012f/Mathf.Abs(book.lossyScale.x),bounds.min.y-.004f/Mathf.Abs(book.lossyScale.y),bounds.center.z);action.documentGrip=grip;
        sequence.actors.SetActive(true);sequence.director.time=0;sequence.director.Evaluate();MissionCinematicController.EvaluateStaging(sequence.director,sequence.actorStaging,sequence.shotStaging);
        var hand=hero.GetBoneTransform(HumanBodyBones.RightHand);var finger=hero.GetBoneTransform(HumanBodyBones.RightMiddleProximal);var palm=Group("Manifest / palm contact",hand);palm.position=Vector3.Lerp(hand.position,finger.position,.55f);action.documentPalm=palm;
        var index=hero.GetBoneTransform(HumanBodyBones.RightIndexProximal);var little=hero.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        var frame=Quaternion.LookRotation(hand.InverseTransformDirection((finger.position-hand.position).normalized),hand.InverseTransformDirection(Vector3.Cross(little.position-hand.position,index.position-hand.position).normalized));
        action.documentRotationInHand=Quaternion.Inverse(Quaternion.LookRotation(-book.forward,book.up)*Quaternion.Inverse(frame))*restRotation;
        float error=0;
        for(int pass=0;pass<8;pass++){
            reset();sequence.director.RebuildGraph();sequence.director.time=1.599;sequence.director.Evaluate();MissionCinematicController.EvaluateStaging(sequence.director,sequence.actorStaging,sequence.shotStaging);action.EvaluateDocumentPickup(1.599f);
            var delta=palm.position-grip.position;error=delta.magnitude;if(error<.025f)break;var shoulder=hero.GetBoneTransform(HumanBodyBones.RightUpperArm).position;var adjustment=new Vector3(delta.x,0,delta.z);
            if(pass==0&&error>.04f)adjustment+=new Vector3(shoulder.x-grip.position.x,0,shoulder.z-grip.position.z)*.7f;
            sequence.actorStaging[0].start-=adjustment;sequence.actorStaging[0].end-=adjustment;
        }
        Require(error<.04f,"Windpipe report palm contacts the page before lifting: "+error);
        System.IO.File.WriteAllText(Evidence+"/depth-report-rig.txt","Standing one-handed recovery using existing MissionCinematicWorldAction; contact error "+error+"m.\n");
        sequence.director.Stop();reset();book.SetPositionAndRotation(restPosition,restRotation);sequence.actors.SetActive(false);
    }
}
