using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.Rendering;
using LtAhmed.Missions;
using TMPro;

public static partial class PaperTrailReconstruction
{
    const string SecurityEvidence=ArtisticEvidence+"/security-motion";
    static void SecurityMotionFix()
    {
        Open();var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);var timeline=(TimelineAsset)cine.opening.playableAsset;
        var track=timeline.GetOutputTracks().OfType<AnimationTrack>().First();
        foreach(var c in track.GetClips().ToArray())track.DeleteClip(c);
        string walk=File.Exists("Library/PaperTrailEntryWalk.txt")?File.ReadAllText("Library/PaperTrailEntryWalk.txt").Trim():"Assets/Ultimate_Ninja_Anims/Animations/Ninja_Walk_Forward.fbx";
        AddMotion(track,walk,0,6.65);
        AddMotion(track,MotionRoot+"Standing_Idle.FBX",6.45,1.25);
        AddMotion(track,walk,7.5,5.2);
        AddMotion(track,MotionRoot+"Standing_Idle.FBX",12.5,9.65);
        AddMotion(track,"Assets/Animation/Cinematics/TalkingOnPhone.fbx",21.95,4.2,false);
        AddMotion(track,"Assets/Animation/Cinematics/Head Nod.fbx",25.95,2.2,false);
        AddMotion(track,"Assets/Animation/Cinematics/Listening Idle.fbx",27.95,2.05);
        // Overlapping clips hold a fully weighted pose throughout the transition.
        // Isolated ease-outs previously exposed the retargeted bind pose.
        foreach(var t in timeline.GetOutputTracks().OfType<AnimationTrack>())foreach(var c in t.GetClips()){
            c.easeInDuration=0;c.easeOutDuration=0;
            var a=(AnimationPlayableAsset)c.asset;a.applyFootIK=true;EditorUtility.SetDirty(a);
        }
        var actor=cine.actorStaging[0];actor.start=new Vector3(12.5f,0,-8);actor.end=new Vector3(13,0,5);
        actor.xPosition=Curve(0,12.5f,7.5f,12.5f,12.5f,13,30,13);
        actor.zPosition=Curve(0,-8,6.45f,-.95f,7.5f,-.95f,12.5f,5,30,5);
        actor.yaw=Curve(0,0,17,0,19,-16,21,12,22,0,30,0);
        foreach(var close in All<MissionClosingSequence>()){
            close.actors.SetActive(true);
            var ending=(TimelineAsset)close.director.playableAsset;
            var motions=ending.GetOutputTracks().OfType<AnimationTrack>().First().GetClips().OrderBy(c=>c.start).ToArray();
            for(int i=0;i<motions.Length;i++){motions[i].easeInDuration=0;motions[i].easeOutDuration=0;if(i>0&&motions[i].start>=motions[i-1].end){double end=motions[i].end;motions[i].start=motions[i-1].end-.15;motions[i].duration=end-motions[i].start;}}
            EditorUtility.SetDirty(ending);CalibrateContinuous(close.director,close.actorStaging,close.shotStaging,10);
            close.actors.SetActive(false);
        }
        var action=All<MissionCinematicWorldAction>().Single();action.briskEntry=true;
        foreach(var text in world.GetComponentsInChildren<TextMeshPro>(true)){
            if(text.text.StartsWith("CLEARANCE LOG")){
                text.transform.SetPositionAndRotation(new Vector3(31,2.65f,.45f),Quaternion.Euler(0,180,0));
                text.rectTransform.sizeDelta=new Vector2(4.5f,1.6f);text.fontSizeMin=1.8f;text.fontSizeMax=2.8f;
            }
            if(text.text=="SECURITY\nSCREENING IN PROGRESS"){
                text.rectTransform.sizeDelta=new Vector2(4.2f,.8f);text.fontSizeMin=1.8f;text.fontSizeMax=2.8f;
            }
        }
        foreach(var light in All<Light>().Where(l=>l.name=="03 Security checkpoint / task lighting")){light.intensity=5.1f;light.color=new Color(.76f,.85f,1);}
        CalibrateContinuous(cine.opening,cine.actorStaging,cine.shotStaging,30);EditorUtility.SetDirty(timeline);
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();cine.stagedActors.SetActive(false);Save();
        SecurityMotionAudit("after");
    }
    static void SecurityMotionCandidates()
    {
        Open();Directory.CreateDirectory(SecurityEvidence+"/motion-candidates");var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);var actor=cine.actorStaging[0];actor.soleCorrection=AnimationCurve.Constant(0,30,0);
        var timeline=(TimelineAsset)cine.opening.playableAsset;var track=timeline.GetOutputTracks().OfType<AnimationTrack>().First();var asset=(AnimationPlayableAsset)track.GetClips().First().asset;var original=asset.clip;var log=new StringBuilder();
        string[] paths={"Assets/Model/Animations/TTBWalk2.FBX","Assets/Model/Y Bot@Walk With Rifle.fbx","Assets/SoldierAnimationPack/Animations/Characters/Soldier/Soldier@Walk_Pistol.FBX","Assets/Ultimate_Ninja_Anims/Animations/Ninja_Walk_Forward.fbx"};
        try{foreach(var path in paths){var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")&&c.isHumanMotion).ToArray();if(clips.Length==0){log.AppendLine("INCOMPATIBLE "+path);continue;}asset.clip=clips[0];cine.opening.RebuildGraph();
            foreach(float t in new[]{.1f,.5f,.9f}){cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();actor.animator.transform.position-=Vector3.up*BootBottom(actor.animator);Capture("security-motion/motion-candidates/"+Path.GetFileNameWithoutExtension(path)+"-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),new Vector3(17,3.4f,-12),Quaternion.LookRotation(new Vector3(12.5f,1.6f,-7)-new Vector3(17,3.4f,-12)),false,30,50);}log.AppendLine(path+" | "+clips[0].name);
        }}finally{asset.clip=original;cine.opening.Stop();Open();}File.WriteAllText(SecurityEvidence+"/motion-candidates.txt",log.ToString());
    }
    static void CalibrateContinuous(UnityEngine.Playables.PlayableDirector director,MissionCinematicController.StagedActor[] actors,MissionCinematicController.StagedShot[] shots,float duration)
    {
        var actor=actors[0];actor.soleCorrection=AnimationCurve.Constant(0,duration,0);
        var keys=new System.Collections.Generic.List<Keyframe>();
        for(int frame=0;frame<=duration*60;frame++){
            float t=Mathf.Min(duration-.001f,frame/60f);director.time=t;director.Evaluate();MissionCinematicController.EvaluateStaging(director,actors,shots);
            keys.Add(new Keyframe(frame/60f,-BootBottom(actor.animator)));
        }
        actor.soleCorrection=new AnimationCurve(keys.ToArray());
        for(int i=0;i<keys.Count;i++){AnimationUtility.SetKeyLeftTangentMode(actor.soleCorrection,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(actor.soleCorrection,i,AnimationUtility.TangentMode.Linear);}
        director.Stop();
    }
    static void SecurityMotionAudit(string phase)
    {
        Open();Directory.CreateDirectory(SecurityEvidence+"/"+phase);
        var cine=All<MissionCinematicController>().Single();var actor=cine.actorStaging[0];
        var timeline=(TimelineAsset)cine.opening.playableAsset;
        File.WriteAllText(SecurityEvidence+"/"+phase+"-clips.txt",string.Join("\n",timeline.GetOutputTracks().OfType<AnimationTrack>().SelectMany(t=>t.GetClips().Select(c=>t.name+" | "+c.displayName+" | "+c.start+".."+c.end+" ease="+c.easeInDuration+","+c.easeOutDuration))));
        var csv=new StringBuilder("time,rootY,headY,footY,meshBottom,soleCorrection\n");cine.stagedActors.SetActive(true);
        for(int frame=0;frame<1800;frame++){
            // Offset the audit from the 60 Hz calibration keys to check interpolation too.
            float time=frame/60f+.007f;cine.opening.time=time;cine.opening.Evaluate();cine.EvaluateStaging();
            var a=actor.animator;var l=a.GetBoneTransform(HumanBodyBones.LeftFoot);var r=a.GetBoneTransform(HumanBodyBones.RightFoot);
            csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:F4},{1:F4},{2:F4},{3:F4},{4:F4},{5:F4}",time,a.transform.position.y,a.GetBoneTransform(HumanBodyBones.Head).position.y,Mathf.Min(l.position.y,r.position.y),BootBottom(a),actor.soleCorrection.Evaluate(time)));
        }
        File.WriteAllText(SecurityEvidence+"/"+phase+"-grounding.csv",csv.ToString());
        foreach(var renderer in All<PlayerScript>().Single().GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
        foreach(float t in new[]{0f,.1f,6.9f,7f,7.1f,8f,9f,11.9f,12f,12.1f,16.9f,17f,17.1f,21.9f,22f,22.1f,25.9f,26f,26.1f,27.9f,28f,28.1f}){
            cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();All<MissionCinematicWorldAction>().Single().Evaluate();
            var p=actor.animator.GetBoneTransform(HumanBodyBones.Head).position;
            Capture("security-motion/"+phase+"/actor-"+t.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),new Vector3(17,3.4f,p.z-4),Quaternion.LookRotation(new Vector3(12.5f,1.6f,p.z)-new Vector3(17,3.4f,p.z-4)),false,30,50);
        }
        cine.opening.Stop();cine.stagedActors.SetActive(false);
        var presentation=All<PaperTrailArchitecturalPresentation>().Single();presentation.SetEnclosed(true);
        ReviewCapture("security-motion/"+phase+"/security-eye",new Vector3(46,3.5f,5),Quaternion.LookRotation(new Vector3(32,2,14)-new Vector3(46,3.5f,5)));
        presentation.SetEnclosed(false);ReviewCapture("security-motion/"+phase+"/security-overview",new Vector3(53,22,-1),Quaternion.LookRotation(new Vector3(35,1,12)-new Vector3(53,22,-1)));presentation.SetEnclosed(true);
        Open();
    }
    static MissionCinematicController observedEntry;
    static StringBuilder observedFrames;
    static int observedFrame,observedCount;
    static float observedBottomError,observedHeadMax,observedHeadStep,previousHead,previousTime;
    static void BeginSecurityObservation(MissionCinematicController cine)
    {
        observedEntry=cine;observedFrames=new StringBuilder("time,rootY,headY,meshBottom\n");observedFrame=-1;observedCount=0;observedBottomError=observedHeadMax=observedHeadStep=0;previousTime=-1;
        Camera.onPreCull-=ObserveSecurityFrame;Camera.onPreCull+=ObserveSecurityFrame;
        RenderPipelineManager.beginCameraRendering-=ObserveSecurityPipelineFrame;RenderPipelineManager.beginCameraRendering+=ObserveSecurityPipelineFrame;
    }
    static void ObserveSecurityPipelineFrame(ScriptableRenderContext context,Camera camera){ObserveSecurityFrame(camera);}
    static void ObserveSecurityFrame(Camera camera)
    {
        if(observedEntry==null||camera!=Camera.main||!observedEntry.IsBlockingGameplay||observedFrame==Time.frameCount)return;
        observedFrame=Time.frameCount;var actor=observedEntry.actorStaging[0].animator;float t=(float)observedEntry.opening.time,head=actor.GetBoneTransform(HumanBodyBones.Head).position.y,bottom=BootBottom(actor);
        if(previousTime>=0&&t>previousTime&&t-previousTime<.15f)observedHeadStep=Mathf.Max(observedHeadStep,Mathf.Abs(head-previousHead));
        observedCount++;observedBottomError=Mathf.Max(observedBottomError,Mathf.Abs(bottom));observedHeadMax=Mathf.Max(observedHeadMax,head);previousTime=t;previousHead=head;
        observedFrames.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:F4},{1:F4},{2:F4},{3:F4}",t,actor.transform.position.y,head,bottom));
    }
    static void EndSecurityObservation()
    {
        Camera.onPreCull-=ObserveSecurityFrame;RenderPipelineManager.beginCameraRendering-=ObserveSecurityPipelineFrame;observedEntry=null;File.WriteAllText(SecurityEvidence+"/runtime-grounding.csv",observedFrames.ToString());
        Check(observedCount>=60&&previousTime>=29,"Actual rendered opening sampled through its final second: "+observedCount+" frames");
        Check(observedBottomError<.12f,"Rendered boots remain on floor; worst error "+observedBottomError.ToString("F4"));
        Check(observedHeadMax<3.5f,"Rendered Ahmed stays below ceiling; maximum head "+observedHeadMax.ToString("F3"));
        Check(observedHeadStep<.35f,"No abrupt transition height jump; largest neighboring head step "+observedHeadStep.ToString("F3"));
    }
}
