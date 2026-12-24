using System;
using System.Collections.Generic;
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
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class VoiceReconstruction
{
    const string Cinematics="Assets/Animation/Cinematics/",Stealth="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/",Idle=Stealth+"H2H_Stealth_Idle.FBX",Creep=Stealth+"H2H_Stealth_WalkForward_rm.fbx",Stand=Cinematics+"Listening Idle.fbx",Talk=Cinematics+"Talking.fbx",Phone=Cinematics+"TalkingOnPhone.fbx",Stroll="Assets/Model/Character/1toonteen/Model/Female Walk.fbx";
    static Animator Actor(string id,Transform parent,Vector3 position,float yaw)
    {
        var entry=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.FirstOrDefault(c=>c.id==id);var source=entry!=null?entry.model:AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(id));var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent);assets.Add(AssetDatabase.GetAssetPath(source));var a=go.GetComponentInChildren<Animator>();Require(a!=null&&a.isHuman&&a.avatar.isValid,"Valid humanoid "+id);a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(go.transform,a,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()){s.updateWhenOffscreen=true;s.localBounds=new Bounds(Vector3.up,new Vector3(5,6,5));}foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;return a;
    }
    static TimelineAsset Timeline(string name,double duration){var path=Folder+"/"+name+".playable";var t=AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);if(t==null){t=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(t,path);}else foreach(var track in t.GetOutputTracks().ToArray())t.DeleteTrack(track);t.durationMode=TimelineAsset.DurationMode.FixedLength;t.fixedDuration=duration;return t;}
    static void Motion(PlayableDirector d,Animator actor,params (string path,double start,double length)[] motions)
    {
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,actor.name+" / performance");track.trackOffset=TrackOffset.ApplyTransformOffsets;d.SetGenericBinding(track,actor);
        foreach(var (path,start,length) in motions){var a=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));Require(a!=null&&a.isHumanMotion,"Verified motion: "+path);assets.Add(path);var c=track.CreateClip(a);c.start=start;c.duration=length;var p=(AnimationPlayableAsset)c.asset;p.removeStartOffset=true;p.applyFootIK=true;p.loop=AnimationPlayableAsset.LoopMode.On;}
    }
    static CinemachineVirtualCamera Shot(PlayableDirector d,string name,Vector3 position,Vector3 target,double start,double length,float fov)
    {
        var timeline=(TimelineAsset)d.playableAsset;var track=timeline.GetOutputTracks().OfType<CinemachineTrack>().FirstOrDefault()??timeline.CreateTrack<CinemachineTrack>(null,"Shots");d.SetGenericBinding(track,Camera.main.GetComponent<CinemachineBrain>()??Camera.main.gameObject.AddComponent<CinemachineBrain>());
        var go=Group(name,d.transform);go.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));var cam=go.gameObject.AddComponent<CinemachineVirtualCamera>();cam.Priority=-100;cam.m_Lens.FieldOfView=fov;cam.m_Lens.NearClipPlane=.08f;cam.m_Lens.FarClipPlane=1000;
        var clip=track.CreateClip<CinemachineShot>();clip.start=start;clip.duration=length;clip.displayName=name;var asset=(CinemachineShot)clip.asset;asset.VirtualCamera.exposedName=new PropertyName(timeline.name+name);d.SetReferenceValue(asset.VirtualCamera.exposedName,cam);return cam;
    }
    // Move one shot along a straight rail. The Animator sits on the rail, so its child camera needs no root motion.
    static void Dolly(PlayableDirector d,CinemachineVirtualCamera cam,string name,Vector3 to,double start,double length,bool linear=false)
    {
        var rail=Group("Rail / "+cam.name,cam.transform.parent);var from=cam.transform.position;cam.transform.SetParent(rail,true);var animator=rail.gameObject.AddComponent<Animator>();animator.applyRootMotion=false;
        string path=Folder+"/"+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.ClearCurves();
        for(int i=0;i<3;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(cam.name,typeof(Transform),"m_LocalPosition."+"xyz"[i]),linear?AnimationCurve.Linear(0,from[i],(float)length,to[i]):AnimationCurve.EaseInOut(0,from[i],(float)length,to[i]));EditorUtility.SetDirty(clip);
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,"Camera move / "+cam.name);d.SetGenericBinding(track,animator);var c=track.CreateClip(clip);c.start=start;c.duration=length;((AnimationPlayableAsset)c.asset).removeStartOffset=false;
    }
    static void Say(PlayableDirector d,TMP_Text label,params (double start,double length,string words)[] lines)
    {
        var track=((TimelineAsset)d.playableAsset).CreateTrack<MissionSubtitleTrack>(null,"Speaker labelled subtitles / voice slots not recorded");d.SetGenericBinding(track,label);
        foreach(var (start,length,words) in lines){var c=track.CreateClip<MissionSubtitleClip>();c.start=start;c.duration=length;c.displayName=words.Split('\n')[0];((MissionSubtitleClip)c.asset).subtitle=words;}
    }
    static MissionCinematicController.StagedActor Place(Animator a,Vector3 start,Vector3 end,float from,float to,float yaw,float height)=>new MissionCinematicController.StagedActor{animator=a,start=new Vector3(start.x,height,start.z),end=new Vector3(end.x,height,end.z),moveStart=from,moveEnd=to,euler=new Vector3(0,yaw,0),groundFeet=true};
    static MissionCinematicController.StagedActor Still(Animator a,Vector3 at,float yaw,float height)=>Place(a,at,at,0,1,yaw,height);
    static Canvas Overlay(string name,Transform parent,out TMP_Text text,UnityAction skip)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(parent,false);var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=100;var s=go.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1600,900);s.matchWidthOrHeight=.5f;
        GameObject Panel(string title,Vector2 min,Vector2 max){var p=new GameObject(title,typeof(RectTransform),typeof(Image));p.transform.SetParent(go.transform,false);var r=(RectTransform)p.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;p.GetComponent<Image>().color=new Color(.025f,.05f,.07f,.9f);return p;}
        TMP_Text Text(GameObject p,string content){var child=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));child.transform.SetParent(p.transform,false);var l=child.GetComponent<TMP_Text>();l.font=font;l.fontSize=27;l.alignment=TextAlignmentOptions.Center;l.color=new Color(.96f,.92f,.8f);l.text=content;l.raycastTarget=false;l.rectTransform.anchorMin=Vector2.zero;l.rectTransform.anchorMax=Vector2.one;l.rectTransform.offsetMin=new Vector2(25,8);l.rectTransform.offsetMax=new Vector2(-25,-8);return l;}
        text=Text(Panel("Subtitle",Vector2.zero,new Vector2(1,.2f)),"");if(skip!=null){Panel("Matte",new Vector2(0,.94f),Vector2.one);var p=Panel("Skip",new Vector2(.83f,.83f),new Vector2(.96f,.91f));var b=p.AddComponent<Button>();b.targetGraphic=p.GetComponent<Image>();UnityEventTools.AddPersistentListener(b.onClick,skip);Text(p,"SKIP  ›");}return c;
    }
    static void ConfigureGameplayCamera()
    {
        var player=All<PlayerScript>().Single();var zoom=player.GetComponent<CameraZoom>();Require(zoom!=null&&zoom.cam!=null,"Retain the existing zoom camera binding");var gameplay=zoom.cam;var flow=All<MissionFlowController>().Single();
        var staged=flow.manager.missionCinematic.shots.Concat(flow.interludes.Concat(new[]{flow.closing}).SelectMany(s=>s.cameras)).ToArray();
        gameplay.transform.SetParent(null,true);gameplay.name="Voicebox gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(-14,17,0);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",dressing,SaveMesh("VoiceMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList(),new[]{navigation.indices.ToList()}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }

    // ---- Guards
    static Waypoint[] Route(string name,Vector3[] points,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in points){var t=Group(name,group);t.position=Floor(p);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    static readonly List<GuardLookouts.Look> looks=new List<GuardLookouts.Look>();
    // G1 to G11 of the brief, in order. Lines, none shared.
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("G1 west road",L(40,45.6f,7,45.6f),8),("G2 kitchen north side",L(88,50.4f,54,50.4f),8),("G3 kitchen south side",L(72,34.4f,81,34.4f),9),("G4 the watcher",L(54.8f,14.4f),8),("G5 near the hidden car",L(85.4f,57.8f,93,57.8f),9),("G6 bridge",L(92.6f,43.4f,110.8f,43.4f),10),
        ("G7 east road",L(114.6f,45.8f,147,45.8f),8),("G8 garden lane",L(133,12.8f,113.4f,12.8f),9),("G9 closed road, west",L(158.4f,43.4f),8),("G10 closed road, south-west",L(159.6f,48.2f),8),("G11 winch post",L(145.6f,66.8f,127,66.8f),9)};
    static NPCController[] Patrols()
    {
        Require(crew.Count==11,"Eleven guards already in the scene");var group=Group("Patrol routes / one per guard",world);looks.Clear();
        for(int i=0;i<11;i++){
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent G"+(i+1);var ws=Route("Patrol / "+Posts[i].area,Posts[i].route,group,Posts[i].pause);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=ws.Length>1?Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up)):Quaternion.Euler(0,i==3?90:i==8?270:225,0);var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;}
        void Watch(int guard,float[] yaw,float[] hold,int at=0){var stop=crew[guard].waypoints[at];looks.Add(new GuardLookouts.Look{stop=stop,yaw=yaw,hold=hold});if(crew[guard].waypoints.Length==1)stop.idleDuration=hold.Sum();}
        // The watcher faces the meeting house and looks round every twelve seconds.
        Watch(3,new[]{90f,245f},new[]{12f,3.5f});// G6 looks outwards from both ends, so the bridge behind his back is free for a while.
        Watch(5,new[]{250f,290f},new[]{5f,5f});Watch(5,new[]{70f,120f},new[]{5f,5f},1);Watch(8,new[]{270f,300f},new[]{9f,6f});Watch(9,new[]{225f,250f},new[]{9f,6f});return crew.ToArray();
    }

    // ---- Lowtide
    static AnimationClip Clip(string path){var a=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));Require(a!=null&&a.isHumanMotion,"Verified motion: "+path);assets.Add(path);return a;}
    // Two of the clips are imported without looping. He needs his own looping copy; the shared import stays as it is.
    static AnimationClip Looping(AnimationClip source)
    {
        if(source.isLooping)return source;string path=Folder+"/Lowtide "+Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(source))+".anim";var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(c==null){c=new AnimationClip();AssetDatabase.CreateAsset(c,path);}EditorUtility.CopySerialized(source,c);c.name=Path.GetFileNameWithoutExtension(path);var s=AnimationUtility.GetAnimationClipSettings(c);s.loopTime=true;AnimationUtility.SetAnimationClipSettings(c,s);EditorUtility.SetDirty(c);return c;
    }
    static AnimatorController LowtideMotion()
    {
        string path=Folder+"/VoiceLowtide.controller";AssetDatabase.DeleteAsset(path);var c=AnimatorController.CreateAnimatorControllerAtPath(path);foreach(var p in new[]{"Speed","Crouch","Rate"})c.AddParameter(p,AnimatorControllerParameterType.Float);var m=c.layers[0].stateMachine;
        void State(string name,string clip,bool walk,bool crouch){var s=m.AddState(name);s.motion=Looping(Clip(clip));if(walk){s.speedParameterActive=true;s.speedParameter="Rate";}var t=m.AddAnyStateTransition(s);t.canTransitionToSelf=false;t.duration=.16f;t.hasExitTime=false;t.AddCondition(walk?AnimatorConditionMode.Greater:AnimatorConditionMode.Less,.35f,"Speed");t.AddCondition(crouch?AnimatorConditionMode.Greater:AnimatorConditionMode.Less,.5f,"Crouch");}
        State("Stand",Stand,false,false);State("Walk",Stroll,true,false);State("Crouch",Idle,false,true);State("Crouch walk",Creep,true,true);Require(m.states.All(s=>s.state.motion.isLooping),"Lowtide's clips loop");EditorUtility.SetDirty(c);return c;
    }
    static MissionEscort Lowtide(Transform root,MissionFlowController flow,PlayerScript player,NPCController[] guards)
    {
        var him=Group("Lowtide / informant",root);him.position=Floor(TraysAt);him.rotation=Quaternion.Euler(0,180,0);var a=him.gameObject.AddComponent<NavMeshAgent>();var like=player.GetComponent<NavMeshAgent>();a.agentTypeID=like.agentTypeID;a.radius=.5f;a.height=3;a.baseOffset=0;a.speed=5;a.acceleration=26;a.angularSpeed=540;a.stoppingDistance=.15f;a.autoBraking=true;a.avoidancePriority=99;a.obstacleAvoidanceType=ObstacleAvoidanceType.NoObstacleAvoidance;
        var body=Actor("lowtide",him,him.position,180);body.name="Lowtide";body.runtimeAnimatorController=LowtideMotion();
        var e=root.gameObject.AddComponent<MissionEscort>();e.flow=flow;e.agent=a;e.body=body;e.guards=guards;e.shelters=shelterPoints;return e;
    }
    static partial void Populate(){var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);}

    // ---- Mission
    static AudioSource Noise(Transform root,string name,string clip,float volume,float reach)
    {
        var a=Group(name,root).gameObject.AddComponent<AudioSource>();a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"/"+clip+".wav");Require(a.clip!=null,"Sound "+clip);a.playOnAwake=false;a.volume=volume;a.spatialBlend=reach>0?.75f:0;a.minDistance=reach*.4f+1;a.maxDistance=reach*2+2;a.rolloffMode=AudioRolloffMode.Linear;return a;
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Find out who is watching the field kitchen, meet LOWTIDE somewhere safer, and lead him out of the valley before the road closes.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var flow=missionRoot.GetComponent<MissionFlowController>();var exit=All<MissionExtractionGate>().Single();var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        var root=missionRoot;root.name=Mission;root.gameObject.SetActive(true);root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);flow.enabled=true;flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="VOICEBOX VALE";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string action,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=action==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=action??"",presentation=words,prerequisites=after};
        const string signs="\nThe old meeting house may be a trap. Find two signs.";
        var hill=Point("Lookout",LookoutAt);var seat=Point("Sign / the watcher's seat",SeatAt);var hidden=Point("Sign / the hidden car",HiddenCarAt);var meet=Point("Meeting point / pump shed",MeetAt);meet.rotation=Quaternion.Euler(0,250,0);var barn=Point("Barn waiting place",BarnAt);barn.rotation=Quaternion.Euler(0,300,0);var east=Point("East gate / planned way out",new Vector3(161,0,44));var winch=Point("Winch",WinchAt);var gateLine=Point("North gate / Lowtide is out",new Vector3(150.3f,0,90));var guide=Point("Marker / Lowtide, then the north gate",new Vector3(150.3f,0,88));var note=Point("Lowtide's note",NoteAt);var trays=Point("Trays",TraysAt);trays.rotation=Quaternion.Euler(0,180,0);var byCar=Point("Beside the car",new Vector3(153.4f,0,102.6f));
        var parked=Group("Bridge route / used with Lowtide",root);parked.position=new Vector3(101,-60,44);
        flow.stages=new[]{
            Stage(VoiceValley.Lookout,true,hill,null,4.2f,Objective("01 / Reach the lookout","01 / Reach the lookout\nFollow the goat path to the low hill.")),
            Stage(VoiceValley.Seat,true,seat,"LOOK",2.8f,Objective("02 / Sign / the watcher's seat","02 / Make sure he was not followed (0/2)"+signs),VoiceValley.Lookout),
            Stage(VoiceValley.HiddenCar,true,hidden,"CHECK CAR",2.8f,Objective("02 / Sign / the hidden car","02 / Make sure he was not followed (0/2)"+signs),VoiceValley.Lookout),
            Stage(VoiceValley.Meet,true,meet,"ASK ABOUT THE MEALS",3,Objective("03 / Meet Lowtide","03 / Meet Lowtide at the pump shed\nNot the old meeting house. It is being watched."),VoiceValley.Seat,VoiceValley.HiddenCar),
            Stage(VoiceValley.Barn,true,barn,null,.05f,Objective("04 / Lead Lowtide to the barn","04 / Lead Lowtide to the barn\nCross by the ford or by the bridge."),VoiceValley.Meet),
            Stage(VoiceValley.EastGate,true,east,null,3,Objective("East gate / planned way out","Take Lowtide to the east gate."),VoiceValley.Barn),
            Stage(VoiceValley.Winch,true,winch,"TURN WINCH",2.8f,Objective("05 / Open the north gate","05 / Open the north gate\nLeave Lowtide in the barn. Turn the winch."),VoiceValley.EastGate),
            Stage(VoiceValley.NorthGate,true,winch,null,.05f,Objective("05 / Stay at the winch","05 / Open the north gate\nStay at the winch until the gate is open."),VoiceValley.Winch),
            Stage(VoiceValley.Out,true,guide,null,.05f,Objective("06 / Get Lowtide out","06 / Get Lowtide out\nFetch him from the barn and go through the north gate."),VoiceValley.NorthGate),
            Stage(VoiceValley.Note,false,note,"READ NOTE",2.8f,Objective("Optional / Lowtide's note","Optional: Lowtide left a note in his tent."),VoiceValley.Lookout),
            Stage(VoiceValley.Bridge,false,parked,null,3.4f,Objective("Mastery / Bridge route","Lowtide was led over the bridge."),VoiceValley.Meet)};
        // The pilot's own gate, moved to the car.
        var gate=exit.transform;gate.SetParent(root,false);gate.name="Extraction / Ahmed's car";gate.SetPositionAndRotation(Car+Vector3.up*.8f,Quaternion.identity);gate.localScale=Vector3.one;gate.gameObject.layer=0;gate.gameObject.isStatic=false;gate.gameObject.SetActive(true);foreach(var r in gate.GetComponents<Renderer>())r.enabled=false;foreach(var a in gate.GetComponents<Animator>())a.enabled=false;var box=gate.gameObject.AddComponent<BoxCollider>();foreach(var c in gate.GetComponents<Collider>().Where(c=>c!=box))Object.DestroyImmediate(c);Require(gate.GetComponents<Collider>().Length==1,"One trigger on the exit");box.isTrigger=true;box.size=new Vector3(6,3,6);var rb=gate.GetComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.GetComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Car+Vector3.up*.08f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("VoiceExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;
        Words("EXTRACT",beacon,Car+Vector3.up*2.8f,Quaternion.Euler(40,90,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("06 / Get to the car","06 / Get to the car\nLowtide is out of the valley.");manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!=VoiceValley.EastGate).Select(s=>s.presentation).ToArray();
        var closing=root.GetComponent<MissionComplication>();closing.enabled=true;closing.afterStageId=VoiceValley.Barn;closing.supersededStageId=VoiceValley.EastGate;closing.replacementStageId=VoiceValley.Winch;closing.disableObjects=Array.Empty<GameObject>();closing.enableObjects=new[]{roadBlock,guards[8].gameObject,guards[9].gameObject};flow.complications=new[]{closing};
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        // Valley staging
        var escort=Lowtide(root,flow,player,guards);var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();
        var valley=root.gameObject.AddComponent<VoiceValley>();valley.flow=flow;valley.escort=escort;valley.lookouts=lookouts;valley.trays=trays;valley.shed=meet;valley.barn=barn;valley.barnInside=new Bounds(new Vector3(BarnRect.center.x,0,BarnRect.center.y),new Vector3(BarnRect.width+.6f,9,BarnRect.height+.6f));valley.car=byCar;valley.shelterMarks=shelterMarks.gameObject;valley.oneSignFound="02 / Make sure he was not followed (1/2)\nOne sign of a trap. Find another to be certain.";valley.seatText=flow.stages[1].presentation;valley.carText=flow.stages[2].presentation;
        valley.patrols=guards;valley.guardCount=All<TMP_Text>().First(t=>System.Text.RegularExpressions.Regex.IsMatch(t.text??"",@"^\d+\s*/\s*\d+$")&&!t.transform.IsChildOf(legacy)&&!t.transform.IsChildOf(player.transform));valley.guardCount.text="0/11";foreach(var t in All<TMP_Text>().Where(t=>t.text=="PACKAGES"&&!t.transform.IsChildOf(legacy)))t.text="OPERATIVES";
        valley.truck=closingTruck;valley.truckFrom=TruckFrom;valley.truckTo=TruckTo;valley.engine=Noise(root,"Truck sound","Truck arrives",.8f,0);valley.gateLeaves=northLeaves;valley.gateBlock=northBlock;valley.winchHandle=winchCrank;valley.gateLine=gateLine;valley.winchSound=Noise(winch,"Winch sound","Winch",.95f,26);valley.winchGuard=guards[10];valley.bridgeMark=parked;valley.bridge=new Bounds(new Vector3(101.3f,0,44.6f),new Vector3(9,2,9.6f));
        var water=Noise(root,"Stream sound","Stream",.34f,17);water.transform.position=new Vector3(101.3f,0,13.4f);water.loop=true;water.playOnAwake=true;water.spatialBlend=1;
        // The game can only load, and retry, a mission that is in the build list.
        var listed=EditorBuildSettings.scenes;foreach(var s in listed)if(s.path==ScenePath)s.enabled=true;EditorBuildSettings.scenes=listed;
        NoteProp(valley);Hud(root,valley);BuildOpening(root,cine);BuildInterludes(root,flow,valley,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=VoiceValley.Meet;save.saveAfterSequence=flow.interludes[0];save.guards=guards;save.hidingSpots=Enumerable.Range(1,6).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();save.objects=Named("Collectibles").Cast<Transform>().Select(t=>t.gameObject).Concat(new[]{valley.note}).ToArray();valley.checkpoint=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=9;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=VoiceValley.Seat,text="THE WATCHER'S SEAT\nA chair, a radio, a clear view of the meeting house door.\n<color=#FFD98A>Someone is waiting for them.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VoiceValley.HiddenCar,text="THE HIDDEN CAR\nEngine still warm. It came in after the kitchen staff.\n<color=#FFD98A>He was followed here.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VoiceValley.Meet,text="LOWTIDE / IDENTITY CONFIRMED\n“Six a day. Then they told me five.”\n<color=#FFD98A>It matches manifest D-17: 5 meals, 6 crossed out.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VoiceValley.Note,text="LOWTIDE'S NOTE\n“Six a day until the storm. Five after it.\nNothing after day 19. Nobody asked for the sixth tray back.”"},
            new EnvironmentalIntel.Cue{objectiveId=VoiceValley.Out,text="LOWTIDE IS OUT\n“The order came through the relay.”\n<color=#FFD98A>Relay: VOCAL CORD</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        var prompt=root.GetComponent<MissionInteractionPrompt>();prompt.enabled=true;prompt.flow=flow;prompt.escort=escort;var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.companion=escort.agent.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=VoiceValley.Note;mastery.routeId=VoiceValley.Bridge;mastery.timeTargetSeconds=840;mastery.optionalIntelLabel="Lowtide's note";mastery.routeLabel="Bridge route";mastery.timeTargetLabel="Under 14:00";mastery.extraLabel="Lowtide never seen";valley.mastery=mastery;
        mastery.narrativeHandoff="LOWTIDE is safe. He packed six meals a day, then five. The order came through the relay: VOCAL CORD.";mastery.completionObjective="LOWTIDE is out.\nThe order came through the relay: VOCAL CORD.";manager.missionMastery=mastery;
        foreach(var r in Areas){var area=Group(r.name,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=new Vector3((r.x0+r.x1)/2,0,(r.z0+r.z1)/2);area.title=r.name;area.size=new Vector2(r.x1-r.x0,r.z1-r.z0);}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,id,required) in new[]{(hill,VoiceValley.Lookout,true),(seat,VoiceValley.Seat,true),(hidden,VoiceValley.HiddenCar,true),(meet,VoiceValley.Meet,true),(barn,VoiceValley.Barn,true),(winch,VoiceValley.Winch,true),(guide,VoiceValley.Out,true),(note,VoiceValley.Note,false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,new[]{id},false,required,glow);
        CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();foreach(int g in new[]{8,9})guards[g].gameObject.SetActive(false);
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())c.enabled=false;
    }
    static void NoteProp(VoiceValley valley)
    {
        var p=Group("Lowtide's note / paper",dressing);p.SetPositionAndRotation(notePlace,Quaternion.Euler(90,80,0));var sheet=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(sheet.GetComponent<Collider>());sheet.name="Sheet";sheet.transform.SetParent(p,false);sheet.transform.localScale=new Vector3(.8f,1,1);sheet.GetComponent<Renderer>().sharedMaterial=Material("Note paper",new Color(.92f,.88f,.77f),true);
        var t=Words("Six a day\nuntil the storm.\nFive after it.",p,Vector3.zero,Quaternion.identity,new Vector2(.76f,.9f),1.05f,new Color(.15f,.14f,.18f));t.transform.localPosition=new Vector3(0,.02f,-.012f);t.transform.localRotation=Quaternion.identity;t.fontStyle=FontStyles.Italic;foreach(var r in p.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;valley.note=p.gameObject;
    }
    static void Hud(Transform root,VoiceValley valley)
    {
        valley.radio=Overlay("Valley messages",root,out var said,null);valley.radioLabel=said;valley.radio.sortingOrder=65;var panel=(RectTransform)said.transform.parent;panel.anchorMin=new Vector2(.24f,.2f);panel.anchorMax=new Vector2(.67f,.28f);said.fontSize=24;foreach(var g in valley.radio.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;valley.radio.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static AnimationCurve Curve(params (float t,float v)[] k){var c=new AnimationCurve(k.Select(x=>new Keyframe(x.t,x.v)).ToArray());for(int i=0;i<c.length;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
    // Walk straight from a to b at the pace of the walk clip, stand there, then face another way.
    const float Pace=1.62f;
    static MissionCinematicController.StagedActor WalkTo(PlayableDirector d,Animator a,Vector3 from,Vector3 to,float leave,float until,float face,string then)
    {
        float took=Vector3.Distance(from,to)/Pace,arrive=leave+took,yaw=Quaternion.LookRotation(to-from).eulerAngles.y,end=yaw+Mathf.DeltaAngle(yaw,face);Require(arrive<until,"Walk ends inside the shot");
        if(leave>.01f)Motion(d,a,(then,0,leave),(Stroll,leave,took+.12),(then,arrive+.12,until-arrive-.12));else Motion(d,a,(Stroll,0,took+.12),(then,arrive+.12,until-arrive-.12));foreach(var clip in ((TimelineAsset)d.playableAsset).GetOutputTracks().Last().GetClips())if(((AnimationPlayableAsset)clip.asset).clip==AssetDatabase.LoadAllAssetsAtPath(Stroll).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__")))clip.timeScale=.85;
        var s=Place(a,from,to,leave,arrive,yaw,.07f);s.yaw=Curve((0,yaw),(arrive-.1f,yaw),(arrive+.7f,end),(until,end));return s;
    }
    static void Finish(CinemachineVirtualCamera[] cams){foreach(var c in cams)c.gameObject.SetActive(false);}
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("VoiceOpening",26);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative and opening set",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Start,90);cine.playerActor=hero;hero.name="Ahmed";var low=Actor("lowtide",actors,TraysAt,180);low.name="Lowtide";var guard=Actor("SM_Chr_Insurgent_Male_03",actors,new Vector3(82,0,48.6f),200);
        Motion(d,low,(Stand,0,26));Motion(d,guard,(Stand,0,26));Motion(d,hero,(Creep,0,24.3),(Idle,24.3,1.7));
        var from=new Vector3(-13.2f,0,70);cine.actorStaging=new[]{Place(hero,from,Start,18,24.3f,Quaternion.LookRotation(Start-from).eulerAngles.y,.02f),Still(low,TraysAt+new Vector3(.8f,0,-.1f),182,0),Still(guard,new Vector3(82.6f,0,49.4f),205,0)};
        var wide=Shot(d,"01 / The valley",new Vector3(33,15.5f,55.6f),new Vector3(84,0,45),0,10,50);var trays=Shot(d,"02 / Six trays",new Vector3(69.4f,4.3f,41),new Vector3(75.4f,1.9f,48),10,8,44);var path=Shot(d,"03 / The goat path",new Vector3(-18.6f,3.5f,66.2f),new Vector3(6,1.4f,70),18,8,48);
        cine.shots=new[]{wide,trays,path};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();Dolly(d,wide,"VoiceValleyShot",new Vector3(39,13.6f,53.6f),0,10);Dolly(d,trays,"VoiceTraysShot",new Vector3(70.8f,4.1f,40.7f),10,8,true);Dolly(d,path,"VoicePathShot",new Vector3(-15.6f,3.7f,66),18,8);
        Say(d,words,(1.4,6.8,"COMMANDER: Lowtide collects here at first light. Bring him in."),(19.4,5,"COMMANDER: Make sure nobody followed him."));
        cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,VoiceValley valley,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();return s;
        }
        // 4 / Lowtide. South of the pump shed, the stream behind him.
        var talk=Scene("VoiceLowtide",VoiceValley.Meet,20,out var text);var d=talk.director;Vector3 a=new Vector3(89.7f,0,15.6f),b=new Vector3(92.8f,0,16.7f);var hero=Actor("ahmed",talk.actors.transform,a,70);hero.name="Ahmed";talk.playerActor=hero;var low=Actor("lowtide",talk.actors.transform,b,250);low.name="Lowtide";
        Motion(d,hero,(Stand,0,20));Motion(d,low,(Stand,0,.5),(Talk,.5,2.1),(Stand,2.6,2.3),(Talk,4.9,4.6),(Stand,9.5,10.5));talk.actorStaging=new[]{Still(hero,a,70,0),Still(low,b,250,0)};
        var over=Shot(d,"04a / Lowtide",new Vector3(87.7f,3.65f,13.9f),new Vector3(93.6f,2.3f,17),0,9.4,44);var ask=Shot(d,"04b / Ahmed",new Vector3(93.4f,3.15f,14.9f),new Vector3(89.5f,2.45f,15.7f),9.4,2.3,40);var none=Shot(d,"04c / Nobody would say",new Vector3(90.4f,3,14.4f),new Vector3(92.9f,2.5f,16.8f),11.7,2.1,42);var both=Shot(d,"04d / Trust",new Vector3(87.6f,3.2f,10.2f),new Vector3(91.1f,2.1f,16.4f),13.8,6.2,44);
        talk.cameras=new[]{over,ask,none,both};Dolly(d,over,"VoiceOverShoulderShot",new Vector3(88,3.55f,13.7f),0,9.4,true);Dolly(d,both,"VoiceTrustShot",new Vector3(88.1f,3.1f,10.9f),13.8,6.2,true);
        Say(d,text,(.6,1.9,"LOWTIDE: They know I talked."),(2.9,1.7,"AHMED: How many meals?"),(5,4.2,"LOWTIDE: I packed the meals. Six a day. Then they told me five."),(9.6,1.9,"AHMED: What happened to the sixth?"),(11.8,1.8,"LOWTIDE: Nobody would say."),(14.1,3.2,"COMMANDER (RADIO): You have my trust. Get him out."),(17.7,1.9,"AHMED: Stay close."));
        // 5 / The road closes. From behind the two of them, beside the containers.
        var shut=Scene("VoiceRoadCloses",VoiceValley.Barn,8,out text);d=shut.director;a=new Vector3(149.4f,0,37.6f);b=new Vector3(151.2f,0,36.4f);hero=Actor("ahmed",shut.actors.transform,a,66);hero.name="Ahmed";shut.playerActor=hero;low=Actor("lowtide",shut.actors.transform,b,62);low.name="Lowtide";Motion(d,hero,(Idle,0,8));Motion(d,low,(Idle,0,8));
        var nine=Actor("SM_Chr_Insurgent_Male_03",shut.actors.transform,new Vector3(158.4f,0,43.4f),270);var ten=Actor("SM_Chr_Insurgent_Male_02",shut.actors.transform,new Vector3(159.6f,0,48.2f),225);var seven=Actor("SM_Chr_Insurgent_Male_01",shut.actors.transform,new Vector3(154.6f,0,45.4f),90);Motion(d,seven,(Phone,0,8));
        shut.actorStaging=new[]{Still(hero,a,66,0),Still(low,b,62,0),WalkTo(d,nine,new Vector3(165.6f,0,41.4f),new Vector3(158.4f,0,43.4f),0,8,262,Stand),WalkTo(d,ten,new Vector3(166.8f,0,47.4f),new Vector3(159.6f,0,48.2f),0,8,225,Stand),Still(seven,new Vector3(154.4f,0,45.2f),112,0)};
        var road=Shot(d,"05 / The road closes",new Vector3(144.6f,4.5f,33.6f),new Vector3(163,1.5f,45.4f),0,8,46);shut.cameras=new[]{road};Dolly(d,road,"VoiceRoadShot",new Vector3(145.8f,4.2f,34.3f),0,8);Say(d,text,(3.4,3.9,"GUARD (RADIO): Close the road. Check every face."));valley.closeScene=shut;
        // 6 / Safe.
        var end=Scene("VoiceSafe","",12,out text);d=end.director;a=new Vector3(150.7f,0,103);b=new Vector3(153.6f,0,103.6f);hero=Actor("ahmed",end.actors.transform,a,78);hero.name="Ahmed";end.playerActor=hero;low=Actor("lowtide",end.actors.transform,b,258);low.name="Lowtide";Motion(d,hero,(Stand,0,12));Motion(d,low,(Stand,0,.8),(Talk,.8,5),(Stand,5.8,6.2));end.actorStaging=new[]{Still(hero,a,78,0),Still(low,b,258,0)};
        var safe=Shot(d,"06a / Safe",new Vector3(151.3f,3.5f,110.2f),new Vector3(152.2f,2,102.6f),0,6.6,46);var go6=Shot(d,"06b / Go",new Vector3(154.6f,3.2f,105.2f),new Vector3(150.6f,2.4f,103),6.6,5.4,42);end.cameras=new[]{safe,go6};Dolly(d,safe,"VoiceSafeShot",new Vector3(151.6f,3.3f,109.2f),0,6.6,true);
        Say(d,text,(1,4.8,"LOWTIDE: The order came through the relay. Vocal Cord."),(7.2,2.6,"AHMED: Go. Don’t stop."));
        flow.interludes=new[]{talk,shut};flow.closing=end;foreach(var s in new[]{talk,shut,end}){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
