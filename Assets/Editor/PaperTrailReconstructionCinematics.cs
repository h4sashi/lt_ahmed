using System;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    const string MotionRoot="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/";
    static partial void Cinematics()
    {
        Require(File.Exists(Evidence+"/dress.done"),"Cinematics must follow the completed environment.");Open();props=world.Find("Final furnishings");var flow=All<MissionFlowController>().Single();var manager=flow.manager;font=flow.stages[0].presentation.objectiveText.font;
        var prior=GameObject.Find("Cold State | Mission Direction");if(prior!=null)Object.DestroyImmediate(prior);
        foreach(var name in new[]{"RebuiltOpening.playable","RebuiltClosing.playable","RegistryClerk.controller"})AssetDatabase.DeleteAsset(Folder+"/"+name);
        var root=new GameObject("Cold State | Mission Direction");var cine=root.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=flow.player;cine.guards=All<NPCController>();manager.missionCinematic=cine;
        var actors=new GameObject("Arrival / Ahmed");actors.transform.SetParent(root.transform,false);cine.stagedActors=actors;
        var hero=CreateActor("Ahmed / opens the registry",actors.transform,false,Vector3.zero);
        var clerk=CreateActor("Registry clerk / seated",root.transform,true,new Vector3(32,0,8));
        var clerkMotion=Clip("Assets/Animation/Cinematics/Typing.fbx");var controller=AnimatorController.CreateAnimatorControllerAtPath(Folder+"/RegistryClerk.controller");controller.AddMotion(clerkMotion);clerk.runtimeAnimatorController=controller;
        var timeline=Timeline("Registry arrival / a cleared building still at work",30,"RebuiltOpening.playable");
        var director=root.AddComponent<PlayableDirector>();director.playableAsset=timeline;director.playOnAwake=false;director.extrapolationMode=DirectorWrapMode.None;cine.opening=director;
        cine.overlay=Overlay("Arrival / subtitles and skip",root.transform,out var subtitles,cine.Skip);cine.subtitle=subtitles;
        Vector3[] positions={new Vector3(25,22,-33),new Vector3(18,4,-4),new Vector3(38,4.5f,12),new Vector3(18,3.5f,7),new Vector3(13,24,-8)};
        Vector3[] targets={new Vector3(23,1.7f,7),new Vector3(13,2,-.5f),new Vector3(32,2.6f,7),new Vector3(13,2.4f,5),new Vector3(13,2.2f,5)};
        cine.shots=CameraTrack(timeline,director,root.transform,new[]{"01-Registry-facade","02-Ahmed-pushes-entry","03-Staff-still-working","04-Clearance-contradiction","05-Reception-handoff"},new[]{0d,6d,12d,18d,24d},new[]{6d,6d,6d,6d,6d},positions,targets);
        var heroTrack=timeline.CreateTrack<AnimationTrack>(null,"Ahmed / approach, physically open door, cross threshold, react");heroTrack.trackOffset=TrackOffset.ApplyTransformOffsets;director.SetGenericBinding(heroTrack,hero);
        AddMotion(heroTrack,MotionRoot+"H2H_Stealth_WalkForward_rm.fbx",0,7);
        AddMotion(heroTrack,MotionRoot+"Standing_Idle.FBX",7,5);
        AddMotion(heroTrack,MotionRoot+"H2H_Stealth_WalkForward_rm.fbx",12,5);
        AddMotion(heroTrack,MotionRoot+"H2H_Stealth_TurnRight90.FBX",17,5,false);
        AddMotion(heroTrack,MotionRoot+"H2H_Stealth_Idle.FBX",22,8);
        var clerkTrack=timeline.CreateTrack<AnimationTrack>(null,"Registry clerk / processing transfer");clerkTrack.trackOffset=TrackOffset.ApplyTransformOffsets;director.SetGenericBinding(clerkTrack,clerk);AddMotion(clerkTrack,"Assets/Animation/Cinematics/Typing.fbx",0,30);
        var words=timeline.CreateTrack<MissionSubtitleTrack>(null,"Arrival dialogue / unrecorded voice slots");director.SetGenericBinding(words,subtitles);
        Subtitle(words,1,4.5,"COMMANDER: The building was cleared two hours ago.");
        Subtitle(words,7,4.5,"AHMED: The front entrance is still unlocked.");
        Subtitle(words,13,4.5,"AHMED: Then somebody forgot to tell them.");
        Subtitle(words,19,4.5,"COMMANDER: Find the director's routing index. Then the classified file.");
        Subtitle(words,25,5,"REGISTRY / RECEPTION\nPublic offices or east service corridor. Observe before you move.");
        cine.actorStaging=new[]{
            new MissionCinematicController.StagedActor{animator=hero,start=new Vector3(12,0,-8),end=new Vector3(13,0,5),groundFeet=true,xPosition=Curve(0,12,12,12,17,13,30,13),zPosition=Curve(0,-8,7,-1.2f,12,-1.2f,17,5,30,5),yaw=Curve(0,0,17,0,22,90,24,0,30,0)},
            new MissionCinematicController.StagedActor{animator=clerk,start=new Vector3(32,0,8),end=new Vector3(32,0,8),euler=new Vector3(0,180,0),seatedHeadHeight=2.8f}
        };
        cine.shotStaging=new[]{new MissionCinematicController.StagedShot{camera=cine.shots[1],actor=hero,focusBone=HumanBodyBones.Chest,offset=new Vector3(5,1.3f,-3)},new MissionCinematicController.StagedShot{camera=cine.shots[3],actor=hero,focusBone=HumanBodyBones.Head,offset=new Vector3(5,.8f,2)}};
        flow.player.transform.SetPositionAndRotation(new Vector3(13,0,5),Quaternion.identity);
        var mastery=root.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=cine.guards;manager.missionMastery=mastery;
        var intel=root.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.canvas=Overlay("Recovered intelligence",root.transform,out var readout,null);intel.label=readout;var panel=(RectTransform)readout.transform.parent;panel.anchorMin=new Vector2(.22f,.02f);panel.anchorMax=new Vector2(.78f,.24f);panel.offsetMin=panel.offsetMax=Vector2.zero;intel.canvas.gameObject.SetActive(false);
        var closing=root.AddComponent<MissionClosingSequence>();closing.flow=flow;closing.guards=cine.guards;flow.closing=closing;
        var ending=Timeline("Extraction / the Genesis operative was still reporting",10,"RebuiltClosing.playable");var endObject=new GameObject("Extraction Timeline");endObject.transform.SetParent(root.transform,false);var closeDirector=endObject.AddComponent<PlayableDirector>();closeDirector.playOnAwake=false;closeDirector.playableAsset=ending;closing.director=closeDirector;
        var endingActors=new GameObject("Extraction / Ahmed with recovered file");endingActors.transform.SetParent(root.transform,false);closing.actors=endingActors;var endHero=CreateActor("Ahmed / checks the recovered file",endingActors.transform,false,new Vector3(89,0,14.2f));
        closing.overlay=Overlay("Extraction / subtitles and skip",root.transform,out var closingWords,closing.Skip);
        closing.cameras=CameraTrack(ending,closeDirector,root.transform,new[]{"06-Extraction-evidence","07-Genesis-reaction","08-Loading-bay-departure"},new[]{0d,3.5d,7d},new[]{3.5d,3.5d,3d},new[]{new Vector3(92,4,13),new Vector3(94,3.6f,16),new Vector3(94,16,0)},new[]{new Vector3(89,1.8f,14.7f),new Vector3(89,2.6f,14.2f),new Vector3(89,1.5f,12)});
        var motion=ending.CreateTrack<AnimationTrack>(null,"Ahmed / inspect recovered document, react");motion.trackOffset=TrackOffset.ApplyTransformOffsets;closeDirector.SetGenericBinding(motion,endHero);AddMotion(motion,MotionRoot+"Standing_Idle.FBX",0,7);AddMotion(motion,"Assets/Animation/Cinematics/Head Nod.fbx",7,3,false);
        var endWords=ending.CreateTrack<MissionSubtitleTrack>(null,"Extraction dialogue / unrecorded voice slots");closeDirector.SetGenericBinding(endWords,closingWords);Subtitle(endWords,.2,3.2,"AHMED: He was still reporting after the clearance order.");Subtitle(endWords,3.7,3,"COMMANDER: Recover his report. Bring it in.");Subtitle(endWords,7,3,"AHMED: His last signal came from Genesis.");
        closing.actorStaging=new[]{new MissionCinematicController.StagedActor{animator=endHero,start=new Vector3(89,0,14.2f),end=new Vector3(89,0,14.2f),groundFeet=true}};
        closing.shotStaging=new[]{new MissionCinematicController.StagedShot{camera=closing.cameras[1],actor=endHero,focusBone=HumanBodyBones.Head,offset=new Vector3(4.8f,.7f,2)}};
        var action=root.AddComponent<MissionCinematicWorldAction>();action.opening=cine;action.closing=closing;action.closingActor=endHero;action.registryClerk=clerk;action.openingActor=hero;
        var hinge=new GameObject("Entrance leaf / physical hinge");hinge.transform.SetParent(root.transform,false);hinge.transform.position=new Vector3(10,0,0);action.doorHinge=hinge.transform;
        var door=Box("Registry door leaf",new Vector3(11.5f,2.2f,0),new Vector3(3,4.4f,.18f),AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityCharcoal.mat"),hinge.transform);Object.DestroyImmediate(door.GetComponent<Collider>());
        var handle=Box("Entry push plate",new Vector3(12.5f,2.0f,-.15f),new Vector3(.22f,.7f,.1f),AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityBrass.mat"),hinge.transform);Object.DestroyImmediate(handle.GetComponent<Collider>());action.doorHandle=handle.transform;
        var copy=Box("Recovered GENESIS dossier",new Vector3(89,1.58f,15.1f),new Vector3(.8f,.07f,1.1f),AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityBrass.mat"),endingActors.transform);Object.DestroyImmediate(copy.GetComponent<Collider>());action.recoveredFolder=copy.transform;
        Calibrate(director,cine.actorStaging,cine.shotStaging,30);Calibrate(closeDirector,closing.actorStaging,closing.shotStaging,10);
        for(int i=0;i<cine.shots.Length;i++){director.time=i*6+3;director.Evaluate();cine.EvaluateStaging();action.Evaluate();Capture("opening-"+(i+1),cine.shots[i].transform.position,cine.shots[i].transform.rotation);}
        for(int i=0;i<closing.cameras.Length;i++){closeDirector.time=i*3.3+1.5;closeDirector.Evaluate();MissionCinematicController.EvaluateStaging(closeDirector,closing.actorStaging,closing.shotStaging);Capture("closing-"+(i+1),closing.cameras[i].transform.position,closing.cameras[i].transform.rotation);}
        director.time=0;director.Evaluate();cine.EvaluateStaging();director.Stop();closeDirector.Stop();endingActors.SetActive(false);closing.overlay.gameObject.SetActive(false);foreach(var c in closing.cameras)c.gameObject.SetActive(false);
        Save();File.WriteAllText(Evidence+"/cinematic-direction.txt","New 30s opening: facade reveal; physical entry; occupied checkpoint; Ahmed reaction; reception handoff. New 10s extraction: document handling; Genesis reaction; loading bay departure. Real Timeline camera, humanoid and subtitle tracks. No recorded voices. Entry leaf and recovered folder have scene-local physical continuity.\n");
    }
    static Animator CreateActor(string name,Transform parent,bool enemy,Vector3 position)
    {
        GameObject source=enemy?Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath).models.First(m=>m.id=="faceoff").model:Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.First(c=>c.id=="ahmed").model;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent);go.name=name;go.transform.position=position;var a=go.GetComponentInChildren<Animator>();Require(a!=null&&a.isHuman&&a.avatar.isValid,"Verified humanoid actor required.");a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(go.transform,a,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,position.y);
        foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.renderingLayerMask=1;foreach(var s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){s.updateWhenOffscreen=true;s.localBounds=new Bounds(Vector3.up,new Vector3(5,6,5));}return a;
    }
    static TimelineAsset Timeline(string name,double duration,string file){var t=ScriptableObject.CreateInstance<TimelineAsset>();t.name=name;t.durationMode=TimelineAsset.DurationMode.FixedLength;t.fixedDuration=duration;AssetDatabase.CreateAsset(t,Folder+"/"+file);return t;}
    static AnimationClip Clip(string path){var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));Require(clip!=null&&clip.isHumanMotion,"Compatible humanoid motion missing: "+path);return clip;}
    static void AddMotion(AnimationTrack track,string path,double start,double duration,bool loop=true){var c=track.CreateClip(Clip(path));c.start=start;c.duration=duration;var a=(AnimationPlayableAsset)c.asset;a.removeStartOffset=true;a.applyFootIK=false;a.loop=loop?AnimationPlayableAsset.LoopMode.On:AnimationPlayableAsset.LoopMode.Off;}
    static void Subtitle(MissionSubtitleTrack track,double start,double length,string line){var c=track.CreateClip<MissionSubtitleClip>();c.start=start;c.duration=length;c.displayName=line;((MissionSubtitleClip)c.asset).subtitle=line;}
    static AnimationCurve Curve(params float[] pairs){var c=new AnimationCurve();for(int i=0;i<pairs.Length;i+=2)c.AddKey(new Keyframe(pairs[i],pairs[i+1]));for(int i=0;i<c.length;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
    static CinemachineVirtualCamera[] CameraTrack(TimelineAsset timeline,PlayableDirector director,Transform parent,string[] names,double[] starts,double[] durations,Vector3[] positions,Vector3[] targets)
    {
        var track=timeline.CreateTrack<CinemachineTrack>(null,"Directed architectural and character shots");director.SetGenericBinding(track,Camera.main.GetComponent<CinemachineBrain>());var result=new CinemachineVirtualCamera[names.Length];
        for(int i=0;i<names.Length;i++){var go=new GameObject(names[i]);go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(positions[i],Quaternion.LookRotation(targets[i]-positions[i]));var camera=go.AddComponent<CinemachineVirtualCamera>();camera.Priority=-100;camera.m_Lens.FieldOfView=i==0?55:48;camera.m_Lens.NearClipPlane=.1f;camera.m_Lens.FarClipPlane=300;result[i]=camera;var c=track.CreateClip<CinemachineShot>();c.start=starts[i];c.duration=durations[i];c.displayName=names[i];var shot=(CinemachineShot)c.asset;shot.DisplayName=names[i];var key=new PropertyName(names[i]);shot.VirtualCamera.exposedName=key;director.SetReferenceValue(key,camera);}
        return result;
    }
    static Canvas Overlay(string name,Transform parent,out TMP_Text text,UnityEngine.Events.UnityAction skip)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(parent,false);var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=100;var scale=go.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=.5f;
        var panel=UIPanel(c.transform,"Speaker-labelled subtitles",Vector2.zero,new Vector2(1,.17f));text=UIText(panel.transform,"",28);
        if(skip!=null){UIPanel(c.transform,"Upper matte",new Vector2(0,.92f),Vector2.one);var title=UIPanel(c.transform,"Mission title",new Vector2(.04f,.81f),new Vector2(.58f,.91f));UIText(title.transform,"COLD STATE / 01  —  PAPER TRAIL PROTOCOL",23);var button=UIPanel(c.transform,"Skip",new Vector2(.81f,.82f),new Vector2(.96f,.90f));button.GetComponent<Image>().raycastTarget=true;var b=button.AddComponent<Button>();b.targetGraphic=button.GetComponent<Image>();UnityEventTools.AddPersistentListener(b.onClick,skip);UIText(button.transform,"SKIP  ›",23);}
        return c;
    }
    static GameObject UIPanel(Transform parent,string name,Vector2 low,Vector2 high){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=low;r.anchorMax=high;r.offsetMin=r.offsetMax=Vector2.zero;go.GetComponent<Image>().color=new Color(.025f,.045f,.05f,.96f);go.GetComponent<Image>().raycastTarget=false;return go;}
    static TMP_Text UIText(Transform parent,string value,float size){var go=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var t=go.GetComponent<TMP_Text>();t.font=font;t.text=value;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color(.96f,.91f,.8f);t.raycastTarget=false;t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=new Vector2(24,8);t.rectTransform.offsetMax=new Vector2(-24,-8);return t;}
    static void Calibrate(PlayableDirector director,MissionCinematicController.StagedActor[] actors,MissionCinematicController.StagedShot[] shots,float duration)
    {
        var actor=actors[0];actor.soleCorrection=AnimationCurve.Constant(0,duration,0);var curve=new AnimationCurve();var mesh=new Mesh();
        for(float time=0;time<=duration;time+=.25f){director.time=Math.Min(duration-.01f,time);director.Evaluate();MissionCinematicController.EvaluateStaging(director,actors,shots);float bottom=float.PositiveInfinity;foreach(var skin in actor.animator.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.BakeMesh(mesh,false);foreach(var v in mesh.vertices)bottom=Mathf.Min(bottom,skin.transform.TransformPoint(v).y);}Require(!float.IsInfinity(bottom),"No boot geometry for floor calibration.");curve.AddKey(time,-bottom);}
        actor.soleCorrection=curve;Object.DestroyImmediate(mesh);EditorUtility.SetDirty(director.playableAsset);
    }
}
