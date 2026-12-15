using System;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class ColdStatePaperTrailSetup
{
    static void BuildCinematic(Transform root,MissionCinematicController controller)
    {
        var canvas=Canvas("Cinematic / landscape safe frame",root,100);controller.overlay=canvas;
        Panel(canvas.transform,"Upper matte",new Vector2(0,.9f),Vector2.one,Color.black);
        var lower=Panel(canvas.transform,"Subtitles",Vector2.zero,new Vector2(1,.16f),new Color(.01f,.02f,.025f,.97f));
        controller.subtitle=Text(lower.transform,"Speaker-labelled subtitle","",30,TextAlignmentOptions.Center);
        var title=Panel(canvas.transform,"Mission title",new Vector2(.04f,.80f),new Vector2(.56f,.89f),new Color(.02f,.04f,.05f,.85f));
        Text(title.transform,"Title","COLD STATE  /  01\nPAPER TRAIL PROTOCOL",24,TextAlignmentOptions.Left);
        var skip=Panel(canvas.transform,"Skip intro",new Vector2(.78f,.81f),new Vector2(.95f,.88f),new Color(.08f,.14f,.16f,.96f));
        skip.GetComponent<Image>().raycastTarget=true;var button=skip.AddComponent<Button>();button.targetGraphic=skip.GetComponent<Image>();UnityEventTools.AddPersistentListener(button.onClick,controller.Skip);Text(skip.transform,"Skip label","SKIP  ›",24,TextAlignmentOptions.Center);
        var actors=new GameObject("Opening actors / disabled on handoff");actors.transform.SetParent(root,false);controller.stagedActors=actors;
        var motion=new GameObject("Ahmed arrival path",typeof(Animator));motion.transform.SetParent(actors.transform,false);motion.transform.position=new Vector3(-24,.21f,-94);
        var ahmed=Actor("Ahmed",motion.transform,Vector3.zero,90);
        var clerk=Actor("Archive officer",actors.transform,new Vector3(-16,.21f,-88),180);
        var chair=Props("WorkChair1_C1",new Vector3(-16,.21f,-88),180,2.4f);chair.transform.SetParent(actors.transform,true);
        var timeline=ScriptableObject.CreateInstance<TimelineAsset>();timeline.name="Paper Trail / First contradiction";timeline.durationMode=TimelineAsset.DurationMode.FixedLength;timeline.fixedDuration=28;AssetDatabase.CreateAsset(timeline,Folder+"/PaperTrailOpening.playable");
        var director=root.gameObject.AddComponent<PlayableDirector>();controller.opening=director;director.playableAsset=timeline;director.playOnAwake=false;director.extrapolationMode=DirectorWrapMode.None;director.timeUpdateMode=DirectorUpdateMode.GameTime;
        var cameraTrack=timeline.CreateTrack<CinemachineTrack>(null,"Arrival → Ahmed → occupied desk → reaction → cover");
        director.SetGenericBinding(cameraTrack,Camera.main.GetComponent<CinemachineBrain>());
        Vector3[] pos={new Vector3(-32,12,-104),new Vector3(-23,4.8f,-98),new Vector3(-19,4.9f,-94),new Vector3(-23.8f,3.5f,-95.8f),new Vector3(-28,12,-108)};
        Vector3[] look={new Vector3(-8,2,-90),new Vector3(-22,1.9f,-94),new Vector3(-16,2.4f,-88.6f),new Vector3(-20,2.3f,-94),new Vector3(-20,1.8f,-94)};
        string[] names={"01-Facility-arrival","02-Ahmed-walking","03-Occupied-desk","04-First-contradiction","05-Blend-at-cover"};
        double[] starts={0,6,12,18,23};double[] lengths={6,6,6,5,5};
        controller.shots=new CinemachineVirtualCamera[5];
        for(int i=0;i<5;i++){
            var go=new GameObject(names[i]);go.transform.SetParent(root,false);go.transform.SetPositionAndRotation(pos[i],Quaternion.LookRotation(look[i]-pos[i]));
            var v=go.AddComponent<CinemachineVirtualCamera>();v.Priority=-100;v.m_Lens.FieldOfView=i==3?44:55;v.m_Lens.NearClipPlane=.1f;v.m_Lens.FarClipPlane=300;controller.shots[i]=v;
            var clip=cameraTrack.CreateClip<CinemachineShot>();clip.displayName=names[i];clip.start=starts[i];clip.duration=lengths[i];var shot=(CinemachineShot)clip.asset;shot.DisplayName=names[i];var key=new PropertyName("paper-shot-"+i);shot.VirtualCamera.exposedName=key;director.SetReferenceValue(key,v);
        }
        var subtitles=timeline.CreateTrack<MissionSubtitleTrack>(null,"Subtitles / voice slots unrecorded");director.SetGenericBinding(subtitles,controller.subtitle);
        Cue(subtitles,1,4,"ADMINISTRATIVE ARCHIVE / 0210\nRecover the classified file. Leave no trace.");
        Cue(subtitles,6.5,5,"COMMANDER: The building was cleared two hours ago.");
        Cue(subtitles,13,4,"AHMED: Then somebody forgot to tell them.");
        Cue(subtitles,18.5,4,"COMMANDER: Records room. Bring me that file.");
        Cue(subtitles,23,5,"RECORDS / CLASSIFIED FILE\nMain floor or service corridor. Your call.");
        var body=timeline.CreateTrack<AnimationTrack>(null,"Ahmed / walk, listen, react, crouch");body.trackOffset=TrackOffset.ApplySceneOffsets;director.SetGenericBinding(body,ahmed);
        Motion(body,"Assets/Animation/Cinematics/Listening Idle.fbx",0,8);
        Motion(body,"Assets/Model/Y Bot@Walk With Rifle.fbx",8,2);
        Motion(body,"Assets/Animation/Cinematics/Listening Idle.fbx",10,8);
        Motion(body,"Assets/Animation/Cinematics/Shaking Head No.fbx",18,5);
        Motion(body,"Assets/Model/Idle Crouching Aiming.fbx",23,5);
        var desk=timeline.CreateTrack<AnimationTrack>(null,"Occupied desk / records officer typing");desk.trackOffset=TrackOffset.ApplySceneOffsets;director.SetGenericBinding(desk,clerk);Motion(desk,"Assets/Animation/Cinematics/Typing.fbx",0,28);
        var move=new AnimationClip();move.name="Ahmed arrives at cover";move.SetCurve("",typeof(Transform),"localPosition.x",new AnimationCurve(new Keyframe(0,-24),new Keyframe(8,-24),new Keyframe(10,-20),new Keyframe(28,-20)));
        move.SetCurve("",typeof(Transform),"localPosition.y",AnimationCurve.Constant(0,28,.21f));move.SetCurve("",typeof(Transform),"localPosition.z",AnimationCurve.Constant(0,28,-94));AssetDatabase.CreateAsset(move,Folder+"/AhmedArrival.anim");
        var path=timeline.CreateTrack<AnimationTrack>(null,"Ahmed / staged walk to cover");path.trackOffset=TrackOffset.ApplyTransformOffsets;director.SetGenericBinding(path,motion.GetComponent<Animator>());var pathClip=path.CreateClip(move);pathClip.start=0;pathClip.duration=28;
        // Actual gameplay starts at the same cover used by the final staged actor.
        controller.player.transform.position=new Vector3(-20,.21f,-94);controller.player.transform.rotation=Quaternion.Euler(0,90,0);
        director.time=0;director.Evaluate();
        EditorUtility.SetDirty(timeline);
    }
    static Animator Actor(string name,Transform parent,Vector3 position,float yaw)
    {
        var entry=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.First(c=>c.id=="ahmed");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(entry.model,parent);go.name=name;go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(0,yaw,0);var animator=go.GetComponentInChildren<Animator>();
        if(animator==null || !animator.isHuman || animator.avatar==null || !animator.avatar.isValid)throw new Exception("Opening actor must have a verified humanoid Avatar.");
        animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        CharacterVisualScale.FitStanding(go.transform,animator,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,parent.TransformPoint(position).y);
        return animator;
    }
    static void Cue(MissionSubtitleTrack track,double start,double duration,string text){var c=track.CreateClip<MissionSubtitleClip>();c.start=start;c.duration=duration;c.displayName=text.Split('\n')[0];((MissionSubtitleClip)c.asset).subtitle=text;}
    static void Motion(AnimationTrack track,string path,double start,double duration)
    {
        var source=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));
        if(source==null || !source.isHumanMotion)throw new Exception("Missing compatible humanoid motion: "+path);
        var clip=track.CreateClip(source);clip.start=start;clip.duration=duration;var asset=(AnimationPlayableAsset)clip.asset;asset.removeStartOffset=true;asset.applyFootIK=true;asset.loop=AnimationPlayableAsset.LoopMode.On;
    }
}
