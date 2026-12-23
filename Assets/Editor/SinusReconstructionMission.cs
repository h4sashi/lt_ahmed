using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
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

public static partial class SinusReconstruction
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
        gameplay.transform.SetParent(null,true);gameplay.name="Sinus gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(-14,17,0);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",dressing,SaveMesh("SinusMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList(),new[]{navigation.indices.ToList()}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }

    // ---- Guards
    static Waypoint[] Route(string name,Vector3[] points,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in points){var t=Group(name,group);t.position=Floor(p);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    // G1 to G10 of the brief, in order. Lines, none shared.
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("G1 water yard",L(15.4f,24,30,24),8),("G2 water yard east",L(50.4f,21.5f,50.4f,32),8),("G3 street west",L(30,46.4f,8,46.4f,58,46.4f),7),("G4 street east",L(84,47.4f,64,47.4f,94,47.4f),7),("G5 stores aisle",L(26.4f,71,11,71,43,71),8),("G6 stores, near the label",L(43.6f,78,56,78),8),
        ("G7 passage doors",L(101,14.2f,104,19),5),("G8 outbound yard",L(117.5f,24,117.5f,7,117.5f,37),8),("G9 exit yard",L(114,69,102,69,128,69),8),("G10 exit gate",L(145,73),8)};
    static readonly Dictionary<int,(Vector3[] way,Vector3[] post)> Moves=new Dictionary<int,(Vector3[],Vector3[])>{
        {2,(L(18.6f,46.4f),L(18.6f,36,18.6f,28,18.6f,42))},{3,(L(94,47.4f),L(95,46))},{6,(L(101,30),L(107,30,101.4f,30,117,30))},{7,(L(117.5f,26.4f,123.6f,26.4f),L(123.6f,29.4f,123.6f,36))},{8,(L(102,69),L(102,40))}};
    static readonly List<SinusYard.Look> looks=new List<SinusYard.Look>();
    static NPCController[] Patrols()
    {
        Require(crew.Count==10,"Ten guards already in the scene");var group=Group("Patrol routes / one per guard",world);looks.Clear();
        for(int i=0;i<10;i++){
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent G"+(i+1);var ws=Route("Patrol / "+Posts[i].area,Posts[i].route,group,Posts[i].pause);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=ws.Length>1?Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up)):Quaternion.Euler(0,270,0);var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;}
        // G7 looks into the passage for five seconds, then is away for twelve. G10 watches the yard, then the fence.
        var seven=crew[6].waypoints;seven[0].idleDuration=5;seven[1].idleDuration=6.6f;looks.Add(new SinusYard.Look{stop=seven[0],yaw=new[]{270f},hold=new[]{60f}});looks.Add(new SinusYard.Look{stop=seven[1],yaw=new[]{60f,20f},hold=new[]{3.4f,3f}});
        looks.Add(new SinusYard.Look{stop=crew[9].waypoints[0],yaw=new[]{270f,180f},hold=new[]{8f,6f}});return crew.ToArray();
    }

    // Seen only during the opening, as in MEMO MELTDOWN: the two buildings are closed from above until play starts.
    static void Roofs(MissionCinematicController cine)
    {
        var root=Group("Roofs / opening cutscene only",world);foreach(var (r,name) in new[]{(StoresRect,"Stores"),(DispatchRect,"Dispatch")}){var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>()};Cube(v,t[0],new Vector3(r.center.x,High+.42f,r.center.y),new Vector3(r.width+.5f,.24f,r.height+.5f));for(float x=r.xMin+1.2f;x<r.xMax;x+=2.4f)Cube(v,t[1],new Vector3(x,High+.6f,r.center.y),new Vector3(.34f,.16f,r.height+.4f));MeshObject(name+" roof",root,SaveMesh("SinusRoof"+name,v,t),Material("Roof sheet",new Color(.55f,.53f,.52f)),Material("Roof rib",new Color(.46f,.44f,.44f))).isStatic=false;}
        root.gameObject.SetActive(false);cine.openingScenery=root.gameObject;cine.keepOpeningSceneryEnabled=false;
    }
    static partial void Populate(){var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);Roofs(All<MissionCinematicController>().Single());}

    // ---- Mission
    static AudioSource Noise(Transform root,string name,string clip,float volume,float reach)
    {
        var a=Group(name,root).gameObject.AddComponent<AudioSource>();a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"/"+clip+".wav");Require(a.clip!=null,"Sound "+clip);a.playOnAwake=false;a.volume=volume;a.spatialBlend=reach>0?.75f:0;a.minDistance=reach*.4f+1;a.maxDistance=reach*2+2;a.rolloffMode=AudioRolloffMode.Linear;return a;
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Read the four D-17 shipment labels, work out which container is the odd one, and get its manifest out of the yard.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;a.gameObject.SetActive(false);}
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        var root=Group(Mission,null);var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="SINUS SECRETS";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string action,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=action==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=action??"",presentation=words,prerequisites=after};
        var fence=Point("Cut fence / inside",new Vector3(2.6f,0,14.8f));string[] labelIds={"label-water","label-stores","label-street","label-exit"},places={"WATER YARD","BOX STORES","LOADING STREET","EXIT YARD"};var labels=LabelAt.Select((p,i)=>Point("Label / "+places[i].ToLowerInvariant(),p)).ToArray();
        var desk=Point("Container key / dispatch desk",KeyAt);var fronts=OutZ.Select((z,i)=>Point("OUT "+(i+1)+" / doors",new Vector3(124.9f,0,z))).ToArray();var exitPoint=Point("Exit gate / planned way out",new Vector3(148.6f,0,76));var stacks=Point("Cargo stacks / east doors",new Vector3(95.6f,0,14.2f));var tent=Point("Records tent / second manifest",SecondAt);
        var parked=Group("Hollow passage / used on the way in",root);parked.position=new Vector3(75,-60,14.2f);
        const string read="02 / Inspect the shipment labels\nRead all four D-17 labels, in any order.\nEach one says something about the container.";
        string[] four=labelIds.Concat(new[]{"container-key"}).ToArray();var stages=new List<MissionStage>{Stage("get-inside",true,fence,null,3.2f,Objective("01 / Get inside","01 / Get inside\nGo through the cut fence on the west side."))};
        for(int i=0;i<4;i++)stages.Add(Stage(labelIds[i],true,labels[i],"READ LABEL",2.8f,Objective("02 / Label / "+places[i],read),"get-inside"));
        stages.Add(Stage("container-key",true,desk,"TAKE KEY",2.8f,Objective("03 / Get the container key","03 / Get the container key\nIt is on the desk in the dispatch office."),"get-inside"));
        stages.Add(Stage("manifest",true,fronts[2],"OPEN CONTAINER",2.5f,Objective("04 / Recover the manifest","04 / Open the right container\nCheck your four clues against the doors in the outbound yard."),four));
        foreach(int i in new[]{0,1,3,4})stages.Add(Stage("out-"+(i+1),false,fronts[i],"OPEN CONTAINER",2.5f,Objective("Outbound / OUT "+(i+1),"Ordinary cargo."),four));
        stages.Add(Stage("leave-by-gate",true,exitPoint,null,3,Objective("Exit gate / planned way out","Leave by the exit gate."),"manifest"));
        stages.Add(Stage("through-stacks",true,stacks,null,3,Objective("05 / Get out of the yard","05 / Get out through the cargo stacks\nBoth gates are shut. Use the lit container doors."),"leave-by-gate"));
        stages.Add(Stage("second-manifest",false,tent,"TAKE COPY",2.8f,Objective("Optional / Second manifest","Optional: there is a second manifest in the tent."),"get-inside"));
        stages.Add(Stage("hollow-passage",false,parked,null,3.4f,Objective("Mastery / Hollow passage","Hollow passage used on the way in."),"get-inside"));flow.stages=stages.ToArray();
        var gate=Group("Extraction / Ahmed's car",root);gate.position=Car+Vector3.up*.8f;var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(6,3,6);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Car+Vector3.up*.08f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("SinusExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;
        Words("EXTRACT",beacon,Car+Vector3.up*2.8f,Quaternion.Euler(40,90,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("06 / Get to the car","06 / Get to the car\nCross the water yard and leave by the cut fence.");manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!="leave-by-gate").Select(s=>s.presentation).ToArray();
        var shutting=root.gameObject.AddComponent<MissionComplication>();shutting.afterStageId="manifest";shutting.supersededStageId="leave-by-gate";shutting.replacementStageId="through-stacks";shutting.enableObjects=new[]{streetBlock,exitBlock};flow.complications=new[]{shutting};
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        // Yard staging
        var yard=root.gameObject.AddComponent<SinusYard>();yard.flow=flow;yard.clues=labelIds.Select((id,i)=>new SinusYard.Clue{id=id,place=places[i],words=Labelled[i].clue}).ToArray();yard.key=Named("Container key").gameObject;
        yard.outbound=outs.Select((o,i)=>new SinusYard.Outbound{id=i==2?"manifest":"out-"+(i+1),point=fronts[i],leaves=o.leaves,cargo=o.cargo}).ToArray();yard.outboundGuard=guards[7];yard.doorSound=Noise(root,"Container door sound","Container door",.9f,26);yard.gateSound=Noise(root,"Gate sound","Yard gate",.8f,0);yard.footsteps=Noise(root,"G7 footsteps","Boot step",.95f,15);
        yard.gateLeaves=streetLeaves.Concat(exitLeaves).ToArray();yard.gateLamps=gateLamps;yard.passageLight=All<Light>().Single(l=>l.name.StartsWith("Passage east light"));yard.passageLight.intensity=22;yard.passageLight.range=16;yard.passageGuard=guards[6];yard.passageWest=Point("Hollow passage / west end",new Vector3(54,0,14.2f));yard.passageEast=Point("Hollow passage / east end",new Vector3(96.4f,0,14.2f));yard.passageMark=parked;
        yard.patrols=guards;yard.guardCount=All<TMP_Text>().Single(t=>t.text=="0/4"&&t.transform.root!=legacy);yard.guardCount.text="0/10";var routes=All<Transform>().Single(t=>t.name=="Patrol routes / one per guard");yard.shifts=Moves.Select(m=>new SinusYard.Shift{guard=guards[m.Key],way=Route("After the lockdown / G"+(m.Key+1)+" way",m.Value.way,routes,0),post=Route("After the lockdown / G"+(m.Key+1)+" post",m.Value.post,routes,8)}).ToArray();
        SinusYard.Shift Of(int g)=>yard.shifts.Single(s=>s.guard==guards[g]);looks.Add(new SinusYard.Look{stop=Of(3).post[0],yaw=new[]{270f,200f},hold=new[]{8f,8f}});looks.Add(new SinusYard.Look{stop=Of(8).post[0],yaw=new[]{120f,20f},hold=new[]{8f,8f}});// A guard with one stop looks both ways before that stop starts over.
        foreach(var l in looks.Where(l=>l.hold.All(h=>h<20)&&guards.Any(g=>g.waypoints.Length==1&&g.waypoints[0]==l.stop)||yard.shifts.Any(s=>s.post.Length==1&&s.post[0]==l.stop)))l.stop.idleDuration=l.hold.Sum();yard.looks=looks.ToArray();
        // The game can only load, and retry, a mission that is in the build list.
        var listed=EditorBuildSettings.scenes;foreach(var s in listed)if(s.path==ScenePath)s.enabled=true;EditorBuildSettings.scenes=listed;
        SecondProp(yard);Hud(root,yard);BuildOpening(root,cine);BuildInterludes(root,flow,yard,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId="manifest";save.saveAfterSequence=flow.interludes[0];save.guards=guards;save.hidingSpots=Enumerable.Range(1,6).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();save.objects=Named("Collectibles").Cast<Transform>().Select(t=>t.gameObject).Concat(new[]{streetBlock,exitBlock,yard.key,yard.secondManifest}).ToArray();yard.checkpoint=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=9;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        var cards=labelIds.Select((id,i)=>new EnvironmentalIntel.Cue{objectiveId=id,text="SHIPMENT D-17  /  "+Labelled[i].to+"\nCONTENTS: "+Labelled[i].holds+"\n<color=#FFD98A>"+Labelled[i].clue+"</color>"}).ToList();
        cards.Add(new EnvironmentalIntel.Cue{objectiveId="container-key",text="CONTAINER KEY\nOne key for all five outbound containers.\nThe labels say which one matters."});
        cards.Add(new EnvironmentalIntel.Cue{objectiveId="manifest",text="MANIFEST D-17   /   MEALS A DAY: 5 (6 crossed out)\nUNIT 1: EMPTIED   /   UNIT 2: READY\nSIGNED: LOWTIDE   /   COLLECTS AT: VOICEBOX VALE"});
        cards.Add(new EnvironmentalIntel.Cue{objectiveId="second-manifest",text="MANIFEST D-17 / CARBON COPY   MEALS A DAY: 5 (6 crossed out)\nUNIT 1: EMPTIED   UNIT 2: READY   SIGNED: LOWTIDE\nCOLLECTS AT: VOICEBOX VALE   <color=#FFD98A>COPY TO: DIRECTORATE</color>"});intel.cues=cards.ToArray();
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId="second-manifest";mastery.routeId="hollow-passage";mastery.timeTargetSeconds=840;mastery.optionalIntelLabel="Second manifest";mastery.routeLabel="Hollow passage in";mastery.timeTargetLabel="Under 14:00";mastery.wrongChoiceIds=new[]{"out-1","out-2","out-4","out-5"};mastery.cleanChoiceLabel="No wrong cargo";
        mastery.narrativeHandoff="D-17 fed six people, then five. A second unit is ready. LOWTIDE signed for the meals and collects at VOICEBOX VALE.";mastery.completionObjective="Manifest D-17 recovered.\nSix meals a day, then five. Signed: LOWTIDE.";manager.missionMastery=mastery;
        foreach(var r in Areas){var area=Group(r.name,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=new Vector3((r.x0+r.x1)/2,0,(r.z0+r.z1)/2);area.title=r.name;area.size=new Vector2(r.x1-r.x0,r.z1-r.z0);}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,id,required) in new[]{(fence,"get-inside",true)}.Concat(labels.Select((l,i)=>(l,labelIds[i],true))).Concat(new[]{(desk,"container-key",true)}).Concat(fronts.Select((o,i)=>(o,i==2?"manifest":"out-"+(i+1),true))).Concat(new[]{(stacks,"through-stacks",true),(tent,"second-manifest",false)}))CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,new[]{id},false,required,glow);
        CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())c.enabled=false;
    }
    // Drawn about 2 units wide and scaled down. The struck-out six is the point of the page.
    static Transform Page(string name,Transform parent,Vector3 at,Quaternion rotation,float scale,bool carbon)
    {
        var p=Group(name,parent);p.SetPositionAndRotation(at,rotation);var sheet=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(sheet.GetComponent<Collider>());sheet.name="Sheet";sheet.transform.SetParent(p,false);sheet.transform.localScale=new Vector3(2.1f,2.7f,1);sheet.GetComponent<Renderer>().sharedMaterial=Material(carbon?"Carbon page":"Page",carbon?new Color(.78f,.82f,.90f):new Color(.93f,.90f,.84f),true);
        var ink=new Color(.13f,.13f,.15f);var red=new Color(.66f,.12f,.12f);var pale=new Color(.42f,.41f,.42f);void Rule(float x,float y,float w,float h,Color c,float turn=0){var q=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(q.GetComponent<Collider>());q.name="Rule";q.transform.SetParent(p,false);q.transform.localPosition=new Vector3(x,y,-.014f);q.transform.localRotation=Quaternion.Euler(0,0,turn);q.transform.localScale=new Vector3(w,h,1);q.GetComponent<Renderer>().sharedMaterial=Material(c==red?"Page red":"Page ink",c,true);}
        void Text(string s,float x,float y,float w,float size,Color c,TextAlignmentOptions a=TextAlignmentOptions.Left){var t=Words(s,p,Vector3.zero,Quaternion.identity,new Vector2(w,.3f),size,c);t.transform.localPosition=new Vector3(x,y,-.012f);t.transform.localRotation=Quaternion.identity;t.alignment=a;}
        Text("MANIFEST",-.32f,1.08f,1.1f,1.75f,ink);Text("D-17",.58f,1.08f,.6f,1.75f,red,TextAlignmentOptions.Right);Rule(0,.9f,1.8f,.016f,ink);
        int row=0;foreach(var (a,b,c) in new[]{("MEALS A DAY","6",ink),("UNIT 1","EMPTIED",ink),("UNIT 2","READY",red),("SIGNED","LOWTIDE",ink),("COLLECTS AT","VOICEBOX VALE",ink)}.Concat(carbon?new[]{("COPY TO","DIRECTORATE",red)}:Array.Empty<(string,string,Color)>())){float y=.64f-(carbon?.33f:.38f)*row++;Text(a,-.56f,y,.72f,.86f,pale);Text(b,.4f,y,1.16f,1.24f,c);}
        Text("5",.62f,.64f,1.16f,1.5f,red);Rule(-.12f,.645f,.22f,.026f,red,6);foreach(var t in p.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;foreach(var r in p.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;p.localScale=Vector3.one*scale;return p;
    }
    static void SecondProp(SinusYard yard)
    {
        // Lying on the crate, its top edge to the east so it reads from the high camera.
        var page=Page("Second manifest / carbon copy",dressing,secondPlace,Quaternion.Euler(90,90,0),.42f,true);yard.secondManifest=page.gameObject;
    }
    static void Hud(Transform root,SinusYard yard)
    {
        yard.notes=Overlay("Clue notes",root,out var words,null);yard.notesLabel=words;yard.notes.sortingOrder=60;var panel=(RectTransform)words.transform.parent;panel.anchorMin=new Vector2(.015f,.455f);panel.anchorMax=new Vector2(.325f,.655f);words.fontSize=24;words.alignment=TextAlignmentOptions.Left;words.textWrappingMode=TextWrappingModes.NoWrap;words.rectTransform.offsetMin=new Vector2(18,8);panel.GetComponent<Image>().color=new Color(.025f,.05f,.07f,.78f);
        yard.radio=Overlay("Yard messages",root,out var said,null);yard.radioLabel=said;yard.radio.sortingOrder=65;panel=(RectTransform)said.transform.parent;panel.anchorMin=new Vector2(.24f,.2f);panel.anchorMax=new Vector2(.67f,.28f);said.fontSize=24;
        foreach(var c in new[]{yard.notes,yard.radio}){foreach(var g in c.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;c.gameObject.SetActive(false);}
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
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("SinusOpening",26);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative and opening set",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Start,90);cine.playerActor=hero;hero.name="Ahmed";
        cine.actorStaging=new[]{WalkTo(d,hero,new Vector3(-13.6f,0,17.2f),Start,18.2f,26,90,Stand)};
        // Two cartons on the water yard floor, there only for the second shot.
        var set=Group("Two D-17 cartons",actors);set.position=new Vector3(23.4f,0,21.4f);var card=Material("Label card",new Color(.93f,.90f,.83f));var ink=new Color(.12f,.11f,.11f);var side=Quaternion.Euler(0,90,0);
        foreach(var (z,to,yaw) in new[]{(1.45f,"EAST CAMP",3f),(-1.45f,"NORTH DEPOT",-3f)}){for(int h=0;h<2;h++){var b=Prop("Box_02",set,set.position+new Vector3(0,h*1.72f,z),yaw+90+h*2,5.95f,false);foreach(var t in b.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;}
            var s=Group("Shipment card / "+to,set);s.position=set.position+new Vector3(-.98f,1.02f,z);s.rotation=Quaternion.Euler(0,90+yaw,0);Box("Card",s,Vector3.zero,new Vector3(1.85f,1.3f,.03f),card).isStatic=false;void T(string w,float x,float y,float size,Color c){var t=Words(w,s,s.TransformPoint(new Vector3(x,y,-.03f)),s.rotation,new Vector2(1.7f,.35f),size,c);t.alignment=TextAlignmentOptions.Left;}
            T("SHIPMENT",0,.42f,1.05f,ink);T("D-17",.86f,.42f,2.6f,new Color(.66f,.12f,.1f));Box("Rule",s,new Vector3(0,.2f,-.02f),new Vector3(1.75f,.018f,.01f),Material("Page ink",new Color(.13f,.13f,.15f),true)).isStatic=false;T("DESTINATION",0,.03f,1.05f,ink);T(to,0,-.32f,2.5f,ink);}
        foreach(var (x,z,y) in new[]{(1.7f,3.9f,20f),(1.6f,-4f,-14f)}){var b=Prop("Box_02",set,set.position+new Vector3(x,0,z),y,5.6f,false);foreach(var t in b.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;}
        var wide=Shot(d,"01 / The yard",new Vector3(-7,19,41),new Vector3(56,0,34),0,10,52);var boxes=Shot(d,"02 / The labels",set.position+new Vector3(-5,1.9f,.35f),set.position+new Vector3(0,1.5f,0),10,8,42);var gap=Shot(d,"03 / The cut fence",new Vector3(-15.4f,3.9f,10.2f),new Vector3(-1,2.5f,16.6f),18,8,50);
        cine.shots=new[]{wide,boxes,gap};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();Dolly(d,wide,"SinusYardShot",new Vector3(1,17,40.4f),0,10);Dolly(d,boxes,"SinusLabelShot",set.position+new Vector3(-4.6f,1.85f,-.35f),10,8,true);Dolly(d,gap,"SinusFenceShot",new Vector3(-14,3.7f,11.4f),18,8);
        Say(d,words,(1.4,6.4,"COMMANDER: D-17 came through this yard. Find the manifest."),(11.2,5.6,"AHMED: Same shipment. Different destination."));
        cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,SinusYard yard,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();return s;
        }
        // 4 to 6 / The clean container, the manifest, locked in.
        var found=Scene("SinusContainer","manifest",28,out var text);var d=found.director;var unit=outs[2].root;Vector3 U(float x,float y,float z)=>unit.TransformPoint(new Vector3(x,y,z));
        var hero=Actor("ahmed",found.actors.transform,U(0,0,-3),90);hero.name="Ahmed";found.playerActor=hero;var stand=U(.1f,0,-2.3f);float took=2.6f/Pace;var cover=new Vector3(109.6f,0,44.2f);
        Motion(d,hero,(Stroll,0,took+.12),(Stand,took+.12,20-took-.12),(Idle,20,8));var walk=Place(hero,U(.1f,0,-4.9f),stand,0,took,90,.07f);var from=U(.1f,0,-4.9f);
        walk.xPosition=Curve((0,from.x),(took,stand.x),(19.99f,stand.x),(20,cover.x),(28,cover.x));walk.zPosition=Curve((0,from.z),(took,stand.z),(19.99f,stand.z),(20,cover.z),(28,cover.z));walk.yaw=Curve((0,90),(19.99f,90),(20,291),(28,291));
        var one=Actor("SM_Chr_Insurgent_Male_03",found.actors.transform,new Vector3(100.6f,0,46.4f),90);var two=Actor("SM_Chr_Insurgent_Male_02",found.actors.transform,new Vector3(101,0,50),90);Motion(d,one,(Stand,0,28));Motion(d,two,(Phone,0,28));found.actorStaging=new[]{walk,Still(one,new Vector3(100.6f,0,46.2f),84,0),Still(two,new Vector3(101,0,50),104,0)};
        var crate=Prop("Military/SM_Prop_Crate_Stack_01",found.actors.transform,new Vector3(107.4f,0,44.4f),12,1.45f,false);foreach(var t in crate.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
        // The page lies on a carton just inside the doors.
        var stool=Prop("Box_02",outs[2].cargo.transform,U(1.45f,.07f,-1.7f),90,3.4f,false);foreach(var t in stool.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;outs[2].cargo.SetActive(true);var top=Bounds(stool).max.y+.02f;outs[2].cargo.SetActive(false);var spot=new Vector3(stool.transform.position.x,top,stool.transform.position.z);spot=new Vector3(U(1.45f,0,-1.7f).x,top,U(1.45f,0,-1.7f).z);var flat=unit.rotation*Quaternion.Euler(90,0,0);
        var page=Page("Manifest D-17",found.actors.transform,spot,flat,.4f,false);Vector3 Near(float x,float y,float z)=>spot+unit.TransformDirection(new Vector3(x,y,z));
        var beds=Shot(d,"04a / The clean container",U(-.1f,3.7f,-6.6f),U(-.1f,2.55f,6),0,8,54);var face=Shot(d,"04b / Ahmed",U(-.55f,2.75f,1.4f),U(.15f,2.45f,-2.3f),8,4,46);var read=Shot(d,"05 / The manifest",Near(0,1.62f,-.62f),Near(0,0,-.05f),12,8,48);var locked=Shot(d,"06 / Locked in",new Vector3(113.6f,4.3f,45.4f),new Vector3(99,2.2f,48.6f),20,8,46);
        found.cameras=new[]{beds,face,read,locked};Dolly(d,beds,"SinusBedsShot",U(-.1f,3.55f,-6.1f),0,8,true);Dolly(d,read,"SinusPageShot",Near(0,1.5f,-.58f),12,8,true);Dolly(d,locked,"SinusGateShot",new Vector3(112.4f,4.1f,45.2f),20,8);
        Say(d,text,(8,3.8,"AHMED: They’re getting ready to do it again."),(21.6,5,"GUARD (RADIO): Both gates are shut. Nobody leaves."));yard.lockScene=found;yard.gateMoment=20.7f;
        // 7 / The name.
        var end=Scene("SinusTheName","",10,out text);var at=new Vector3(-23.4f,0,13.6f);hero=Actor("ahmed",end.actors.transform,at,84);hero.name="Ahmed";end.playerActor=hero;Motion(end.director,hero,(Stand,0,10));end.actorStaging=new[]{Still(hero,at,84,0)};
        var back=Shot(end.director,"07a / Looking back",new Vector3(-31.6f,4.4f,10.6f),new Vector3(-8,3,16.4f),0,5.4,48);end.cameras=new[]{back,Shot(end.director,"07b / Ahmed",new Vector3(-19.6f,2.9f,12.2f),new Vector3(-23.4f,2.4f,13.6f),5.4,4.6,44)};Dolly(end.director,back,"SinusEndShot",new Vector3(-30.4f,4.2f,11),0,5.4);
        Say(end.director,text,(3.2,5.6,"AHMED: Lowtide signed for the meals. I need to find him."));
        flow.interludes=new[]{found};flow.closing=end;foreach(var s in new[]{found,end}){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
