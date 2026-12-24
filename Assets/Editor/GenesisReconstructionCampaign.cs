using System;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    const string CampaignRoot="Cold State | Genesis investigation";
    static void CampaignInstall()
    {
        Open();Require(All<Transform>().Any(t=>t.name==CampaignWorld),"Build the approved environment first.");
        var manager=All<GameManager>().Single();var player=All<PlayerScript>().Single();var guards=All<NPCController>();
        var original=All<MissionObjective>().First(o=>!Hierarchy(o.transform).StartsWith(CampaignRoot));font=original.objectiveText.font;
        var oldArrow=All<ArrowTrigger>().First(a=>!Hierarchy(a.transform).StartsWith(CampaignRoot));
        var line=oldArrow.lineRendererPrefab;
        var old=All<Transform>().FirstOrDefault(t=>t.name==CampaignRoot);if(old!=null)Object.DestroyImmediate(old.gameObject);
        foreach(var trigger in All<CameraTrigger>())trigger.enabled=false;
        foreach(var trigger in All<DialogueTrigger>())trigger.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;a.gameObject.SetActive(false);}
        foreach(var t in All<Transform>().Where(t=>t.name=="KillContainer"))t.gameObject.SetActive(false);
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        var root=Group(CampaignRoot,null);var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;
        player.enabled=true;player.GetComponent<PlayerHealth>().enabled=true;player.GetComponent<NavMeshAgent>().enabled=true;
        // The legacy briefing used to reveal these controls. Restore their authored hierarchy
        // now that Timeline owns the opening instead of those delayed callbacks.
        var zoomSource=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoomSource.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI}){
            if(ui==null)continue;
            for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        }
        RestoreGenesisHealthHud(player.GetComponent<PlayerHealth>());
        File.WriteAllText(CampaignEvidence+"/hud-bindings.txt","ZOOM "+Hierarchy(zoomSource.transform)+"\nOBJECTIVE "+Hierarchy(original.objectiveText.transform)+"\n"+string.Join("\n",All<Canvas>().Select(c=>Hierarchy(c.transform)+" enabled="+c.enabled+" active="+c.gameObject.activeInHierarchy)));
        foreach(var g in guards){g.enabled=true;g.gameObject.SetActive(true);}
        var aClue=EvidencePoint(root,"Disturbed workstation",new Vector3(-23.1f,0,-29.1f),"SM_Prop_Rubbish_Papers_01",.5f);
        var bClue=EvidencePoint(root,"Severed communications lead",new Vector3(24,0,-28),"SM_Prop_Cable_01",.1f);
        var log=EvidencePoint(root,"Discarded operative log / concealed beneath papers",new Vector3(16.8f,0,-63.5f),"SM_Prop_Book_Open_01",.05f);
        var note=EvidencePoint(root,"Personal note / service records",new Vector3(-23,0,-43.5f),"Notebook1_C1",.08f);
        var route=Group("Covered perimeter route",root);route.position=new Vector3(29,0,-45);
        MissionObjective Objective(string name,string text){var t=Group(name,root);var o=t.gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        flow.stages=new[]{
            new MissionStage{objectiveId="workstation",destination=aClue,condition=MissionCondition.Interact,radius=2.8f,actionLabel="EXAMINE DESK",presentation=Objective("01 / workstation","Investigate the disturbed duty desk in Listening and the severed lead in Workshop. Choose either clue first.")},
            new MissionStage{objectiveId="severed-lead",destination=bClue,condition=MissionCondition.Interact,radius=2.8f,actionLabel="EXAMINE LEAD",presentation=Objective("02 / lead","Investigate both clues: disturbed desk in Listening; severed lead in Workshop. Neither records a voluntary departure.")},
            new MissionStage{objectiveId="operative-log",destination=log,condition=MissionCondition.Interact,radius=2.8f,actionLabel="RECOVER LOG",prerequisites=new[]{"workstation","severed-lead"},presentation=Objective("03 / operative log","Both clues point to Operations. Search beneath the discarded papers for the operative’s report.")},
            new MissionStage{objectiveId="personal-note",destination=note,required=false,condition=MissionCondition.Interact,radius=2.6f,actionLabel="READ NOTE",presentation=Objective("Optional / personal note","Optional: recover the personal note in Service records. It will not block extraction.")},
            new MissionStage{objectiveId="covered-route",destination=route,required=false,condition=MissionCondition.Reach,radius=3,presentation=Objective("Optional / perimeter route","Optional: use the covered eastern perimeter. The central court is shorter and exposed.")}
        };
        flow.extractionBriefing=Objective("04 / ground extraction","Report recovered: D-17 exchange scheduled at first light, WINDPIPE SURREAL. Return to the abandoned communications checkpoint and leave by the ground exit.");
        var gate=Group("Ground exit / checkpoint lane",root);gate.position=new Vector3(0,.8f,17);var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(4,3,3);
        var extraction=gate.gameObject.AddComponent<MissionExtractionGate>();extraction.flow=flow;flow.extraction=extraction;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Prop("SM_Prop_Light_Portable_01",root,new Vector3(2.5f,0,17),180,.7f,false);extraction.beacon=beacon;
        BuildGenesisExtractionBeacon(extraction);
        manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();manager.missionDisplayName="GENESIS OF BREATH";
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;manager.missionCinematic=cine;
        BuildGenesisOpening(root,cine,log);
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId="personal-note";mastery.routeId="covered-route";mastery.timeTargetSeconds=540;mastery.optionalIntelLabel="Personal note";mastery.routeLabel="Covered route";mastery.timeTargetLabel="Under 9 min";
        mastery.allEvidenceIds=new[]{"workstation","severed-lead","operative-log","personal-note"};mastery.clueOrderIds=new[]{"workstation","severed-lead"};mastery.clueOrderLabels=new[]{"Desk","Lead"};
        mastery.narrativeHandoff="WINDPIPE SURREAL: D-17 exchange scheduled at first light. The operative recorded the meeting before his communications were cut.";
        mastery.completionObjective="Missing operative’s report recovered.\nD-17 exchange: first light / WINDPIPE SURREAL.";manager.missionMastery=mastery;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.canvas=GenesisOverlay("Evidence readout",root,out var label,null);intel.canvas.sortingOrder=70;intel.label=label;
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.22f,.04f);panel.anchorMax=new Vector2(.78f,.27f);label.fontSize=25;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId="workstation",text="AHMED / DISTURBED WORKSTATION\nChair dragged back. Papers scattered mid-report.\nHe was interrupted. Check the communications lead in Workshop."},
            new EnvironmentalIntel.Cue{objectiveId="severed-lead",text="AHMED / SEVERED LEAD\nA clean cut. The check-out channel never opened.\nCompare the duty desk, then search Operations for his report."},
            new EnvironmentalIntel.Cue{objectiveId="operative-log",text="OPERATIVE’S LOG / D-17\nScheduled exchange: FIRST LIGHT — WINDPIPE SURREAL.\nI copied the meeting schedule. Someone is outside.\nCOMMANDER: We have the location. Return by the checkpoint."},
            new EnvironmentalIntel.Cue{objectiveId="personal-note",text="PERSONAL NOTE\nIf I miss check-in, tell my sister I kept the promise.\nI left a copy with the report. — The missing operative\nAHMED: I’ll make sure someone reads it."}
        };intel.canvas.gameObject.SetActive(false);root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;
        BuildGenesisRecovery(flow);flow.ValidatePlan();Save();CampaignValidate();
    }
    static Transform EvidencePoint(Transform parent,string name,Vector3 position,string prefab,float height)
    {
        var point=Group(name,parent);point.position=position;var visual=Prop(prefab,point,position+Vector3.up*height,-13,1.2f,false);visual.name="Evidence visual / "+name;
        return point;
    }
    static void BuildGenesisOpening(Transform root,MissionCinematicController cine,Transform log)
    {
        var timeline=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Folder+"/GenesisOpening.playable");
        if(timeline!=null){foreach(var track in timeline.GetOutputTracks().ToArray())timeline.DeleteTrack(track);}
        else{timeline=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(timeline,Folder+"/GenesisOpening.playable");}
        timeline.name="Genesis / missing operative’s last location";timeline.durationMode=TimelineAsset.DurationMode.FixedLength;timeline.fixedDuration=32;
        var director=root.gameObject.AddComponent<PlayableDirector>();director.playableAsset=timeline;director.playOnAwake=false;director.extrapolationMode=DirectorWrapMode.None;cine.opening=director;
        cine.overlay=GenesisOverlay("Opening / subtitles and skip",root,out var subtitle,cine.Skip);cine.subtitle=subtitle;
        var actors=Group("Ahmed / staged opening actor",root);cine.stagedActors=actors.gameObject;
        var model=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.First(c=>c.id=="ahmed").model;
        var actor=(GameObject)PrefabUtility.InstantiatePrefab(model,actors);var hero=actor.GetComponentInChildren<Animator>();Require(hero!=null&&hero.isHuman&&hero.avatar.isValid,"Verified Ahmed humanoid required.");
        hero.runtimeAnimatorController=null;hero.applyRootMotion=false;hero.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        CharacterVisualScale.FitStanding(actor.transform,hero,actor.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);
        foreach(var t in actor.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
        foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.updateWhenOffscreen=true;skin.localBounds=new Bounds(Vector3.up,new Vector3(5,6,5));}
        cine.playerActor=hero;
        var anim=timeline.CreateTrack<AnimationTrack>(null,"Ahmed / approach, listen and acknowledge");anim.trackOffset=TrackOffset.ApplyTransformOffsets;director.SetGenericBinding(anim,hero);
        const string motion="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/";
        GenesisApproach(anim);
        GenesisMotion(anim,motion+"H2H_Stealth_Idle.FBX",19.3,12.7);
        BuildGenesisHeadGestures(timeline,anim);
        cine.actorStaging=new[]{GenesisApproachStage(hero)};
        var main=Camera.main;Require(main!=null,"Gameplay camera required.");var brain=main.GetComponent<CinemachineBrain>()??main.gameObject.AddComponent<CinemachineBrain>();
        var cameras=timeline.CreateTrack<CinemachineTrack>(null,"Post reveal → arrival → discarded log → Ahmed reaction → control");director.SetGenericBinding(cameras,brain);
        Vector3[] positions={new Vector3(42,48,52),new Vector3(2,3.2f,20),log.position+new Vector3(1.5f,2.7f,2.3f),new Vector3(-5.4f,3.1f,11.7f),new Vector3(-2.18f,14.47f,26.47f)};
        Vector3[] targets={new Vector3(0,0,-32),new Vector3(-2.18f,1.7f,14.07f),log.position+Vector3.up*.15f,new Vector3(-2.18f,2,14.07f),new Vector3(-2.18f,0,14.07f)};
        string[] names={"01 / Abandoned post reveal","02 / Ahmed reaches checkpoint","03 / Discarded log insert","04 / Ahmed acknowledges with a nod","05 / Gameplay handoff"};
        double[] starts={0,8,14,20,26},durations={8,6,6,6,6};cine.shots=new CinemachineVirtualCamera[5];
        for(int i=0;i<5;i++){
            var t=Group(names[i],root);t.SetPositionAndRotation(positions[i],Quaternion.LookRotation(targets[i]-positions[i]));var cam=t.gameObject.AddComponent<CinemachineVirtualCamera>();cam.Priority=-100;cam.m_Lens.FieldOfView=i==3?42:52;cam.m_Lens.NearClipPlane=.08f;cam.m_Lens.FarClipPlane=600;cine.shots[i]=cam;
            var clip=cameras.CreateClip<CinemachineShot>();clip.start=starts[i];clip.duration=durations[i];clip.displayName=names[i];var shot=(CinemachineShot)clip.asset;shot.DisplayName=names[i];var key=new PropertyName("genesis-shot-"+i);shot.VirtualCamera.exposedName=key;director.SetReferenceValue(key,cam);
        }
        cine.shotStaging=new[]{new MissionCinematicController.StagedShot{camera=cine.shots[3],actor=hero,focusBone=HumanBodyBones.Head,offset=new Vector3(-3.8f,.8f,-2.7f)}};
        // A slow dolly gives the reveal motion even when Ahmed is outside the wide frame.
        var reveal=timeline.CreateTrack<AnimationTrack>(null,"Slow station reveal / camera dolly");reveal.trackOffset=TrackOffset.ApplyTransformOffsets;
        var cameraAnimator=cine.shots[0].gameObject.AddComponent<Animator>();director.SetGenericBinding(reveal,cameraAnimator);
        var dolly=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/GenesisReveal.anim");if(dolly==null){dolly=new AnimationClip();AssetDatabase.CreateAsset(dolly,Folder+"/GenesisReveal.anim");}
        dolly.ClearCurves();dolly.SetCurve("",typeof(Transform),"localPosition.x",AnimationCurve.Linear(0,42,8,35));dolly.SetCurve("",typeof(Transform),"localPosition.y",AnimationCurve.Linear(0,48,8,41));dolly.SetCurve("",typeof(Transform),"localPosition.z",AnimationCurve.Linear(0,52,8,42));
        reveal.CreateClip(dolly).duration=8;EditorUtility.SetDirty(dolly);
        var words=timeline.CreateTrack<MissionSubtitleTrack>(null,"Speaker-labelled subtitles / unrecorded voice slots");director.SetGenericBinding(words,subtitle);
        GenesisCue(words,1,5,"GENESIS OF BREATH / 03:15\nThe missing operative’s last known location.");
        GenesisCue(words,9,4,"AHMED: The post is still lit. No one’s answering.");
        GenesisCue(words,15,4,"DISCARDED REPORT / D-17\nA page left where the operative fell silent.");
        GenesisCue(words,20,3,"Ahmed: He didn’t leave voluntarily.");
        GenesisCue(words,23,3,"Commander: Recover his report.");
        GenesisCue(words,27,5,"INVESTIGATE / CHOOSE EITHER CLUE FIRST\nListening: disturbed desk. Workshop: severed lead.\nRecover the log, then leave by the communications checkpoint.");
        // Foot grounding uses the existing staging path; opening ends at the actual insertion point.
        var playerAgent=cine.player.GetComponent<NavMeshAgent>();cine.player.transform.position=Floor(new Vector3(-2.18f,0,14.07f))+Vector3.up*playerAgent.baseOffset*Mathf.Abs(playerAgent.transform.lossyScale.y);cine.player.transform.rotation=Quaternion.Euler(0,180,0);
        director.time=0;director.Evaluate();cine.EvaluateStaging();actors.gameObject.SetActive(false);
        cine.overlay.gameObject.SetActive(false);EditorUtility.SetDirty(timeline);
        // Cutaway remains during this abandoned-post montage so the clue insert is never roof-occluded.
        var presentation=All<PaperTrailArchitecturalPresentation>().Single();presentation.opening=null;presentation.arrival=null;presentation.SetEnclosed(false);
    }
    static AnimationCurve GenesisCurve(params float[] values){var curve=new AnimationCurve();for(int i=0;i<values.Length;i+=2)curve.AddKey(values[i],values[i+1]);for(int i=0;i<curve.length;i++){AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Linear);}return curve;}
    // Ahmed creeps up in two whole steps, rises and listens. The plain walk clip keeps its soles on the
    // floor; its "_rm" twin sinks them by up to 40 cm mid-step, which correcting turned into bouncing.
    const float ApproachPace=.65f,ApproachSpeed=1.75f,ApproachEase=2.35f,ApproachStop=2.8f,ApproachEnd=14.07f;
    static void GenesisApproach(AnimationTrack track)
    {
        const string motion="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/";
        double steps=2*.9/ApproachPace;
        GenesisMotion(track,motion+"H2H_Stealth_WalkForward.FBX",0,steps);track.GetClips().Last().timeScale=ApproachPace;
        GenesisMotion(track,motion+"H2H_Stealth_to_Standing_Idle.FBX",steps-.4,.5/.36);var rise=track.GetClips().Last();rise.timeScale=.36;((AnimationPlayableAsset)rise.asset).loop=AnimationPlayableAsset.LoopMode.Off;
        double listen=rise.end-.4;GenesisMotion(track,"Assets/Animation/Cinematics/Listening Idle.fbx",listen,20-listen);
    }
    static MissionCinematicController.StagedActor GenesisApproachStage(Animator hero)
    {
        float easing=(ApproachStop-ApproachEase)*.5f,from=ApproachEnd+ApproachSpeed*(ApproachEase+easing);
        var path=new AnimationCurve(new Keyframe(0,from,-ApproachSpeed,-ApproachSpeed),new Keyframe(ApproachEase,ApproachEnd+ApproachSpeed*easing,-ApproachSpeed,-ApproachSpeed),new Keyframe(ApproachStop,ApproachEnd,0,0),new Keyframe(32,ApproachEnd,0,0));
        return new MissionCinematicController.StagedActor{animator=hero,start=new Vector3(-2.18f,0,from),end=new Vector3(-2.18f,0,ApproachEnd),moveStart=0,moveEnd=ApproachStop,euler=new Vector3(0,180,0),groundFeet=false,zPosition=path,yaw=AnimationCurve.Constant(0,32,180)};
    }
    // Refresh only the approach in the existing Timeline; the scene keeps every other binding.
    public static void SmoothOpening()
    {
        var timeline=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Folder+"/GenesisOpening.playable");var track=timeline.GetOutputTracks().OfType<AnimationTrack>().Single(t=>t.name.StartsWith("Ahmed /"));
        foreach(var clip in track.GetClips().Where(c=>c.start<19).ToArray())timeline.DeleteClip(clip);GenesisApproach(track);
        EditorUtility.SetDirty(timeline);AssetDatabase.SaveAssets();
    }
    static void GenesisMotion(AnimationTrack track,string path,double start,double length){var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));Require(clip!=null&&clip.isHumanMotion,"Compatible animation required: "+path);var c=track.CreateClip(clip);c.start=start;c.duration=length;var a=(AnimationPlayableAsset)c.asset;a.removeStartOffset=true;a.applyFootIK=true;a.loop=AnimationPlayableAsset.LoopMode.On;}
    static void GenesisCue(MissionSubtitleTrack track,double start,double length,string text){var c=track.CreateClip<MissionSubtitleClip>();c.start=start;c.duration=length;c.displayName=text.Split('\n')[0];((MissionSubtitleClip)c.asset).subtitle=text;}
    static Canvas GenesisOverlay(string name,Transform parent,out TMP_Text text,UnityAction skip)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(parent,false);var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        var scale=go.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=.5f;
        var panel=GenesisPanel(go.transform,"Subtitles",Vector2.zero,new Vector2(1,.18f));text=GenesisText(panel.transform,"",27);
        if(skip!=null){GenesisPanel(go.transform,"Upper matte",new Vector2(0,.93f),Vector2.one);var button=GenesisPanel(go.transform,"Skip",new Vector2(.82f,.82f),new Vector2(.95f,.9f));button.GetComponent<Image>().raycastTarget=true;var b=button.AddComponent<Button>();b.targetGraphic=button.GetComponent<Image>();UnityEventTools.AddPersistentListener(b.onClick,skip);GenesisText(button.transform,"SKIP  ›",24);}
        return canvas;
    }
    static GameObject GenesisPanel(Transform parent,string name,Vector2 low,Vector2 high){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=low;r.anchorMax=high;r.offsetMin=r.offsetMax=Vector2.zero;go.GetComponent<Image>().color=new Color(.025f,.04f,.05f,.96f);go.GetComponent<Image>().raycastTarget=false;return go;}
    static TMP_Text GenesisText(Transform parent,string value,float size){var go=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var t=go.GetComponent<TMP_Text>();t.font=font;t.text=value;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color(.97f,.92f,.81f);t.raycastTarget=false;t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=new Vector2(24,8);t.rectTransform.offsetMax=new Vector2(-24,-8);return t;}
}
