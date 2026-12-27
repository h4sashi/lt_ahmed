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

public static partial class WhirlwindReconstruction
{
    const string Cinematics="Assets/Animation/Cinematics/",Stealth="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/",Idle=Stealth+"H2H_Stealth_Idle.FBX",Creep=Stealth+"H2H_Stealth_WalkForward.FBX",Stand=Cinematics+"Listening Idle.fbx",Talk=Cinematics+"Talking.fbx",Phone=Cinematics+"TalkingOnPhone.fbx",Sprint="Assets/Model/Humanoid/Running.fbx";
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
        gameplay.transform.SetParent(null,true);gameplay.name="Silent Whirlwind gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(-14,17,0);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",dressing,SaveMesh("WhirlwindMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList(),new[]{navigation.indices.ToList()}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }

    // ---- Guards
    static Waypoint[] Route(string name,Vector3[] points,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in points){var t=Group(name,group);t.position=Floor(p);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    static readonly List<GuardLookouts.Look> looks=new List<GuardLookouts.Look>();
    static Waypoint[] Beat(string name,Vector3[] line,Transform group,float pause)
    {
        var points=line.Concat(line.Reverse().Skip(1).Take(Mathf.Max(0,line.Length-2))).ToArray();var ws=Route(name,points,group,0);ws[0].idleDuration=pause;if(line.Length>1)ws[line.Length-1].idleDuration=pause;return ws;
    }
    static AudioSource Noise(Transform root,string name,string path,float volume,float reach)
    {
        var a=Group(name,root).gameObject.AddComponent<AudioSource>();a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/"+path);Require(a.clip!=null,"Sound "+path);assets.Add("Assets/Sound/"+path);a.playOnAwake=false;a.volume=volume;a.spatialBlend=reach>0?.75f:0;a.minDistance=reach*.4f+1;a.maxDistance=reach*2+2;a.rolloffMode=AudioRolloffMode.Linear;return a;
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Watch three clearings without being seen, follow the truck, and leave by car.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="SILENT WHIRLWIND";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,FirstSteps,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at,bool snap=true){var t=Group(name,root);t.position=snap?Floor(at):at;return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        var spots=HideAt.Select((h,i)=>{var t=Point("Hide "+(i+1),h);var d=HideLook[i]+Vector3.up*1.1f-(h+Vector3.up*2.7f);t.rotation=Quaternion.Euler(0,Quaternion.LookRotation(d).eulerAngles.y,0);var look=Group("Eye / hide "+(i+1),root);look.SetPositionAndRotation(t.position,Quaternion.LookRotation(d));return (at:t,look);}).ToArray();
        var follow=Point("Edge of the third clearing",new Vector3(117,0,19.6f));var log=Point("Watchers' logbook",LogAt);var parked=Group("All near hides / parked",root);parked.position=new Vector3(60,-60,34);
        flow.stages=new[]{
            Stage(WhirlwindWatch.Edge,true,spots[0].at,null,3,Objective("01 / Reach the edge","01 / Reach the edge\nDon't be seen.")),
            Stage(WhirlwindWatch.Records,true,spots[0].at,null,.01f,Objective("02 / Watch the records camp","02 / Watch the records camp\nThe south log is close. The west trees are safer."),WhirlwindWatch.Edge),
            Stage(WhirlwindWatch.Packs,true,spots[2].at,null,.01f,Objective("03 / Watch the six packs","03 / Watch the six packs\nMove round the second clearing to a hide."),WhirlwindWatch.Records),
            Stage(WhirlwindWatch.Follow,true,follow,null,.01f,Objective("04 / Follow the truck","04 / Follow the truck\nKeep it in sight from the footpath."),WhirlwindWatch.Packs),
            Stage(WhirlwindWatch.Beds,true,spots[4].at,null,.01f,Objective("05 / Watch the burn pit","05 / Watch the burn pit\nThe south log is close. The north log is safer."),WhirlwindWatch.Follow),
            Stage(WhirlwindWatch.Log,false,log,"READ LOGBOOK",3,Objective("Optional / the logbook","Optional: read the watchers' logbook at the look-out."),WhirlwindWatch.Edge),
            Stage(WhirlwindWatch.NearHides,false,parked,null,.01f,Objective("Mastery / near hides","All three events were watched from the near hides."),WhirlwindWatch.Beds)};
        flow.stages[0].alternativeDestinations=flow.stages[1].alternativeDestinations=new[]{spots[1].at};flow.stages[2].alternativeDestinations=new[]{spots[3].at};flow.stages[4].alternativeDestinations=new[]{spots[5].at};
        var gate=Group("Extraction / Ahmed's car",root);gate.position=Car+Vector3.up*.8f;var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(6,3,6);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Car+Vector3.up*.08f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("WhirlwindExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;
        Words("EXTRACT",beacon,Car+Vector3.up*2.8f,Quaternion.Euler(40,90,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("06 / Withdraw","06 / Withdraw to the car\nLeave by the south or the north path.");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var watch=root.gameObject.AddComponent<WhirlwindWatch>();watch.flow=flow;watch.cinematic=cine;watch.guards=guards;watch.font=font;watch.latecomer=guards[11];
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards.Take(11).ToArray();lookouts.looks=looks.ToArray();
        WhirlwindWatch.Hide HideOf(int i)=>new WhirlwindWatch.Hide{spot=spots[i].look,near=i%2==0,seconds=i%2==0?14:26,cover=covers[i].ToArray()};
        foreach(var b in boxes)b.SetParent(truck,true);for(int i=0;i<2;i++)boxFrom[i]=boxes[i].position=truck.TransformPoint(boxTo[i]);for(int i=3;i<6;i++)beds[i].position=bedTo[i];var tail=Road[Road.Length-1]+(Road[Road.Length-2]-Road[Road.Length-1]).normalized*6+Vector3.up*1.6f;
        var fireLook=Group("Fire / look here",root);fireLook.position=new Vector3(131.8f,1.6f,35.4f);var campLook=Group("Records / look here",root);campLook.position=new Vector3(39.4f,1.4f,60.6f);
        watch.events=new[]{
            new WhirlwindWatch.Event{stageId=WhirlwindWatch.Records,hint="Tap the label on the last box.",hides=new[]{HideOf(0),HideOf(1)},focus=campLook,actor=guards[0],details=new[]{boxes[5]},movers=boxes.Select((b,i)=>new WhirlwindWatch.Mover{item=b,from=boxFrom[i],to=boxTo[i],carried=i>1}).ToArray()},
            new WhirlwindWatch.Event{stageId=WhirlwindWatch.Packs,hint="Tap the pack he stopped at.",hides=new[]{HideOf(2),HideOf(3)},focus=guards[3].transform,actor=guards[3],details=new[]{packDetail}},
            new WhirlwindWatch.Event{stageId=WhirlwindWatch.Beds,hint="Tap one of the beds.",hides=new[]{HideOf(4),HideOf(5)},focus=fireLook,actor=guards[8],details=beds,movers=beds.Select((b,i)=>new WhirlwindWatch.Mover{item=b,from=i<3?tail:bedTo[i],to=bedTo[i],carried=i<3}).ToArray()}};Carriers(root,watch,guards);
        watch.drifts=Leafy;watch.truck=truck;watch.road=Road;watch.stops=RoadStops;watch.headlights=headlights;Laid(root,"Truck",truck,truck.GetChild(0).gameObject,Road,1.72f,.74f,3.5f,false);watch.gust=Gust(root);
        var glasses=Prop("Military/SM_Item_Binoculars_01",root,Vector3.zero,0,1.8f,false);glasses.name="Ahmed's binoculars";foreach(var t in glasses.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;watch.binoculars=glasses;
        var listed=EditorBuildSettings.scenes;foreach(var s in listed)if(s.path==ScenePath&&!s.enabled){s.enabled=true;EditorBuildSettings.scenes=listed;}
        BuildOpening(root,cine);BuildInterludes(root,flow,watch,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=WhirlwindWatch.Records;save.laterSaves=new[]{new MissionCheckpoint.LaterSave{objectiveId=WhirlwindWatch.Packs},new MissionCheckpoint.LaterSave{objectiveId=WhirlwindWatch.Beds,sequence=flow.interludes[1]}};save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();watch.checkpoint=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=8;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=WhirlwindWatch.Records,text="THE RECORDS\n<color=#FFD98A>They are moving the D-17 files.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=WhirlwindWatch.Packs,text="SIX FIELD PACKS\n<color=#FFD98A>Six packs. One has been emptied.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=WhirlwindWatch.Beds,text="SIX FOLDED BEDS\nThe same as on LARYNX.\n<color=#FFD98A>They are burning them.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=WhirlwindWatch.Log,text="WATCHERS’ LOGBOOK\n<color=#FFD98A>“Day 20. Nobody in. Nobody out. One still not found. Keep watching.”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=WhirlwindWatch.Log;mastery.routeId=WhirlwindWatch.NearHides;mastery.timeTargetSeconds=840;mastery.optionalIntelLabel="Logbook";mastery.routeLabel="Near hides";mastery.timeTargetLabel="Under 14:00";watch.mastery=mastery;
        mastery.narrativeHandoff="That truck came from the old storage site. It is supposed to be closed.";mastery.completionObjective="Three events were watched.\nThe truck came from the old storage site.";manager.missionMastery=mastery;
        foreach(var (n,at,size) in new[]{("Records camp",RecordsAt,new Vector2(36,26)),("Six packs",PacksAt,new Vector2(32,24)),("Burn pit",PitAt,new Vector2(38,28)),("Road gate",new Vector3(103,0,46),new Vector2(12,12)),("Fallen tree",new Vector3(94,0,60),new Vector2(12,12)),("Look-out",new Vector3(106,0,77),new Vector2(14,12)),("Footpath",new Vector3(6,0,33),new Vector2(28,14)),("Ahmed's car",Car,new Vector2(12,14))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,ids,required) in new[]{(spots[0].at,new[]{WhirlwindWatch.Edge,WhirlwindWatch.Records},true),(spots[1].at,new[]{WhirlwindWatch.Edge,WhirlwindWatch.Records},true),(spots[2].at,new[]{WhirlwindWatch.Packs},true),(spots[3].at,new[]{WhirlwindWatch.Packs},true),(spots[4].at,new[]{WhirlwindWatch.Beds},true),(spots[5].at,new[]{WhirlwindWatch.Beds},true),(log,new[]{WhirlwindWatch.Log},false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,ids,false,required,glow);
        CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())c.enabled=false;
    }
    // Two of the guards do the work with their hands: G1 fills the truck, G9 empties it at the fire.
    static void Carriers(Transform root,WhirlwindWatch watch,NPCController[] guards)
    {
        Vector3 On(Vector3 p){Require(NavMesh.SamplePosition(p,out var hit,1.4f,NavMesh.AllAreas),"A carrier can stand at "+p);return hit.position;}
        float half=Bounds(truck.GetChild(0).gameObject).size.x/2;var start=truck.position;var turn=truck.rotation;Vector3 AtTruck(Vector3 o,Quaternion t,Vector3 local)=>o+t*local;
        var g1=root.gameObject.AddComponent<LoadCarrier>();g1.watch=watch;g1.carrier=guards[0];g1.stage=WhirlwindWatch.Records;g1.settledAfter=WhirlwindWatch.Packs;g1.holdHeight=1.4f;g1.holdAhead=.92f;g1.grip=.36f;g1.half=.56f;g1.back=.4f;
        var stand=new[]{(new Vector3(1.4f,0,0),270f),(new Vector3(0,0,1.3f),180f),(new Vector3(1.4f,0,0),270f),(new Vector3(1.4f,0,0),270f)};float rear=-half;
        g1.loads=Enumerable.Range(2,4).Select(i=>new LoadCarrier.Load{item=boxes[i],at=new[]{0,.12f,.45f,2}[i-2],pickAt=On(boxFrom[i]+stand[i-2].Item1),pickYaw=stand[i-2].Item2,dropAt=On(AtTruck(start,turn,new Vector3(boxTo[i].x*.9f,0,rear-1f))),dropYaw=turn.eulerAngles.y,edge=AtTruck(start,turn,new Vector3(boxTo[i].x,boxTo[i].y,rear+.75f)),parent=truck,to=boxTo[i],symmetry=90}).ToArray();
        // The road's last bend gives the truck its place at the fire.
        var end=Road[Road.Length-1];var back=Quaternion.LookRotation(end-Road[Road.Length-2]);for(int i=0;i<3;i++){beds[i].SetParent(truck,true);beds[i].localPosition=new Vector3(0,BedHigh,rear+.5f+i*.62f);beds[i].localRotation=Quaternion.identity;}
        var g9=root.gameObject.AddComponent<LoadCarrier>();g9.watch=watch;g9.carrier=guards[8];g9.stage=WhirlwindWatch.Beds;g9.settledAfter=WhirlwindWatch.Beds;g9.comesWithTruck=true;g9.holdHeight=1.05f;g9.holdAhead=.7f;g9.grip=.75f;g9.half=.6f;g9.back=.2f;
        var lie=beds.Select((b,i)=>i==0?Quaternion.Euler(28,40,18):Quaternion.Euler(0,(i%3-1)*7,0)).ToArray();
        // Nearest the tail first. The last one goes into the fire.
        g9.loads=new[]{(0,1,0f),(1,2,0f),(2,0,.3f)}.Select(q=>{var (k,i,at)=q;var to=bedTo[i];var from=i==0?new Vector3(-3.9f,0,-.6f):new Vector3(0,0,-1.1f);return new LoadCarrier.Load{item=beds[k],at=at,pickAt=On(AtTruck(end,back,new Vector3(0,0,rear-1.05f))),pickYaw=back.eulerAngles.y,dropAt=On(to+from),dropYaw=Quaternion.LookRotation(-from).eulerAngles.y,edge=i==0?to+new Vector3(-1.8f,1.3f,-.3f):to+Vector3.up*.05f,to=to,turn=lie[i],symmetry=180};}).ToArray();
    }
    // One pooled system. It only runs while the wind blows.
    static ParticleSystem Gust(Transform root)
    {
        var p=Group("Gust of leaves",root).gameObject.AddComponent<ParticleSystem>();p.Stop();var m=p.main;m.playOnAwake=false;m.loop=true;m.maxParticles=260;m.startLifetime=new ParticleSystem.MinMaxCurve(2.4f,3.6f);m.startSpeed=0;m.startSize=new ParticleSystem.MinMaxCurve(.28f,.5f);m.startRotation3D=true;m.startRotationX=m.startRotationY=m.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);m.simulationSpace=ParticleSystemSimulationSpace.World;m.startColor=new ParticleSystem.MinMaxGradient(new Color(.85f,.70f,.42f),new Color(.50f,.34f,.22f));
        var e=p.emission;e.rateOverTime=75;var s=p.shape;s.shapeType=ParticleSystemShapeType.Box;s.scale=new Vector3(14,10,40);var v=p.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.World;v.x=new ParticleSystem.MinMaxCurve(9,14);v.y=new ParticleSystem.MinMaxCurve(-1.8f,.4f);v.z=new ParticleSystem.MinMaxCurve(-3,2);var r=p.rotationOverLifetime;r.enabled=true;r.separateAxes=true;r.x=r.y=r.z=new ParticleSystem.MinMaxCurve(2,6);
        var q=p.GetComponent<ParticleSystemRenderer>();q.renderMode=ParticleSystemRenderMode.Mesh;q.mesh=SaveMesh("WhirlwindLeafPiece",new List<Vector3>{new Vector3(0,0,.5f),new Vector3(.28f,0,0),new Vector3(0,0,-.5f),new Vector3(-.28f,0,0)},new[]{new List<int>{0,1,2,0,2,3,2,1,0,3,2,0}});q.sharedMaterial=Material("Leaf 1",new Color(.80f,.66f,.38f),false,true);q.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return p;
    }

    // ---- Guards
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("G1 loads the truck",L(38.6f,63.4f,40,67),4),("G2 south of the records camp",L(30,54,56,54.6f),8),("G3 west of the records camp",L(23.4f,57,23.4f,76),8),("G4 officer at the packs",L(66.4f,26.4f,70,26.4f,74,26.4f,78,26.4f,82,26.4f),6),("G5 west of the packs",L(58.6f,14.6f,58.6f,35.4f),8),("G6 east of the packs",L(88.6f,13.4f,88.6f,24.6f),8),
        ("G7 road gate",L(108.6f,48.8f),16),("G8 on the road",L(86.2f,64.5f,95.4f,66.6f),8),("G9 at the fire",L(136.4f,43.2f,133.6f,41),6),("G10 north of the burn pit",L(127,54.4f,146.4f,54.8f),8),("G11 south of the burn pit",L(125,25.4f,149,25.4f),8),("G12 arrives for the way out",L(164.6f,66,161,57,158,50,158,31),8)};
    static NPCController[] Patrols()
    {
        Require(crew.Count==12,"Twelve guards already in the scene");var group=Group("Patrol routes / one per guard",world);looks.Clear();var report="";
        for(int i=0;i<12;i++){
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent G"+(i+1);g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,Posts[i].pause);if(i==3)foreach(var w in ws)w.idleDuration=3;g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=ws.Length>1?Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up)):Quaternion.Euler(0,250,0);var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.recognitionDelay=1;report+=g.name+" sees "+f.viewRadius+" at "+f.viewAngle+" speed "+a.speed+" scale "+g.transform.lossyScale.y+"\n";}
        File.WriteAllText(Evidence+"/guards.txt",report);
        void Two(int g,int stop,float a,float b)=>looks.Add(new GuardLookouts.Look{stop=crew[g].waypoints[stop],yaw=new[]{a,b},hold=new[]{4f,4f}});
        looks.Add(new GuardLookouts.Look{stop=crew[6].waypoints[0],yaw=new[]{300f,200f},hold=new[]{8f,8f}});Two(1,0,270,330);Two(1,1,90,30);Two(2,0,140,80);Two(2,1,40,100);Two(4,0,90,150);Two(4,1,30,90);Two(5,0,250,190);Two(5,1,300,250);Two(9,0,240,300);Two(9,1,90,120);Two(10,0,300,340);Two(10,1,60,20);foreach(int s in Enumerable.Range(0,5))Two(3,s,180,180);
        return crew.ToArray();
    }
    static partial void Populate(){var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);}

    // ---- Cutscenes
    static void Finish(CinemachineVirtualCamera[] cams){foreach(var c in cams)c.gameObject.SetActive(false);}
    // A vehicle along a path, on the timeline: no driving and no physics.
    static void Drive(PlayableDirector d,Transform vehicle,string name,Vector3[] way,double start,double length)
    {
        var rail=Group("Rail / "+vehicle.name,vehicle.parent);vehicle.SetParent(rail,true);var animator=rail.gameObject.AddComponent<Animator>();animator.applyRootMotion=false;string path=Folder+"/"+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.ClearCurves();clip.legacy=false;
        var p=Smooth(way,2);var far=new float[p.Count];for(int i=1;i<p.Count;i++)far[i]=far[i-1]+Vector3.Distance(p[i-1],p[i]);Vector3 On(float s){int i=1;while(i<p.Count-1&&far[i]<s)i++;return Vector3.Lerp(p[i-1],p[i],Mathf.InverseLerp(far[i-1],far[i],s));}
        var curves=Enumerable.Range(0,7).Select(_=>new AnimationCurve()).ToArray();float end=far[p.Count-1];Quaternion last=Quaternion.identity;int n=40;for(int i=0;i<=n;i++){float k=i/(float)n,s=(k-.42f*k*k*k)/.58f*end;var at=On(s);var dir=On(Mathf.Min(end,s+3))-On(Mathf.Max(0,Mathf.Min(end-1,s-2)));var q=Quaternion.LookRotation(new Vector3(dir.x,0,dir.z));if(i>0&&Quaternion.Dot(q,last)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);last=q;float t=k*(float)length;foreach(var (c,v) in new[]{(0,at.x),(1,at.y),(2,at.z),(3,q.x),(4,q.y),(5,q.z),(6,q.w)})curves[c].AddKey(new Keyframe(t,v));if(i==0)vehicle.SetPositionAndRotation(at,q);}
        for(int c=0;c<7;c++){for(int i=0;i<curves[c].length;i++)AnimationUtility.SetKeyLeftTangentMode(curves[c],i,AnimationUtility.TangentMode.Linear);for(int i=0;i<curves[c].length;i++)AnimationUtility.SetKeyRightTangentMode(curves[c],i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(vehicle.name,typeof(Transform),c<3?"m_LocalPosition."+"xyz"[c]:"m_LocalRotation."+"xyzw"[c-3]),curves[c]);}EditorUtility.SetDirty(clip);
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,"Drive / "+vehicle.name);d.SetGenericBinding(track,animator);var clipOn=track.CreateClip(clip);clipOn.start=start;clipOn.duration=length;((AnimationPlayableAsset)clipOn.asset).removeStartOffset=false;
    }
    // The last pose fades in over the end of the clip before it.
    static void Settle(PlayableDirector d,Animator actor,string path,double start,double length,double blend)
    {
        var track=((TimelineAsset)d.playableAsset).GetOutputTracks().OfType<AnimationTrack>().First(t=>d.GetGenericBinding(t)==actor);var before=track.GetClips().OrderBy(c=>c.start).Last();var a=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));var clip=track.CreateClip(a);clip.start=start;clip.duration=length;var p=(AnimationPlayableAsset)clip.asset;p.removeStartOffset=true;p.applyFootIK=true;p.loop=AnimationPlayableAsset.LoopMode.On;clip.blendInDuration=blend;before.blendOutDuration=blend;
    }
    // Ground a walk clip covers per second at a human scale of 1: how fast the standing foot moves back under the body.
    static float Pace(Animator hero,string path)
    {
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));var copy=Object.Instantiate(hero.gameObject);var a=copy.GetComponent<Animator>();copy.SetActive(true);var graph=PlayableGraph.Create("Pace");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(true);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pace",a).SetSourcePlayable(play);a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;var bones=new[]{a.GetBoneTransform(HumanBodyBones.LeftFoot),a.GetBoneTransform(HumanBodyBones.RightFoot)};
        const int n=120;float dt=clip.length/n;var last=new Vector3[2];var speeds=new List<float>();for(int i=0;i<=n;i++){play.SetTime(i*dt);graph.Evaluate();var at=bones.Select(b=>copy.transform.InverseTransformPoint(b.position)*copy.transform.lossyScale.y).ToArray();if(i>0){int k=at[0].y<at[1].y?0:1;speeds.Add((last[k].z-at[k].z)/dt);}last=at;}
        graph.Destroy();Object.DestroyImmediate(copy);speeds.Sort();float mid=speeds[speeds.Count/2];Require(mid>.1f,"The walk clip shows no pace: "+mid);File.WriteAllText(Evidence+"/pace.txt",clip.length+" s; "+string.Join(" ",speeds.Where((_,i)=>i%10==0).Select(q=>q.ToString("F2"))));return mid/(hero.humanScale*hero.transform.lossyScale.y);
    }
    static Material Clear(string name,Color c){var m=Material(name,c);SeeThrough(m);return m;}
    // Marks that a vehicle leaves while it drives, its turning wheels, and dust at the rear axle.
    static VehicleTracks Laid(Transform root,string name,Transform vehicle,GameObject body,Vector3[] way,float side,float wide,float axle,bool dusty)
    {
        var fine=new List<Vector3>();var curve=Smooth(way,2);fine.Add(curve[0]);for(int i=1;i<curve.Count;i++){float d=Vector3.Distance(curve[i-1],curve[i]);int n=Mathf.Max(1,Mathf.CeilToInt(d/.7f));for(int k=1;k<=n;k++)fine.Add(Vector3.Lerp(curve[i-1],curve[i],k/(float)n));}
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();float far=0;for(int i=0;i<fine.Count;i++){if(i>0)far+=Vector3.Distance(fine[i-1],fine[i]);var f=(fine[Mathf.Min(i+1,fine.Count-1)]-fine[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);foreach(int e in new[]{-1,1})foreach(int q in new[]{-1,1}){var p=fine[i]+s*(e*side+q*wide/2);p.y=.074f;v.Add(p);uv.Add(new Vector2(q<0?0:1,far/1.1f));}if(i>0){int k=v.Count-8;foreach(int o in new[]{0,2})t.AddRange(new[]{k+o,k+o+4,k+o+5,k+o,k+o+5,k+o+1});}}
        var holder=Group("Tyre marks / "+name,root);var g=MeshObject("Fresh marks",holder,SaveMesh("WhirlwindMarks "+name,v,new[]{t},uv),TyreMaterial(true));g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var c=holder.gameObject.AddComponent<VehicleTracks>();c.vehicle=vehicle;c.marks=g.GetComponent<MeshFilter>();c.route=fine.ToArray();c.indicesPerStep=12;c.axle=axle;var round=body.GetComponentsInChildren<Renderer>().Where(r=>r.name.Contains("_Wheel_")).ToArray();c.wheels=round.Select(r=>r.transform).ToArray();if(round.Length>0)c.wheelRadius=round[0].bounds.extents.y;if(!dusty)return c;
        var dust=Group("Dust behind the wheels",vehicle).gameObject.AddComponent<ParticleSystem>();dust.Stop();dust.transform.localPosition=new Vector3(0,.4f,-axle-.6f);var m=dust.main;m.playOnAwake=false;m.maxParticles=90;m.startLifetime=new ParticleSystem.MinMaxCurve(1.2f,2.2f);m.startSpeed=new ParticleSystem.MinMaxCurve(.2f,.8f);m.startSize=new ParticleSystem.MinMaxCurve(1.2f,2.4f);m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);m.simulationSpace=ParticleSystemSimulationSpace.World;m.startColor=new Color(.50f,.38f,.36f,.30f);var em=dust.emission;em.rateOverTime=26;var sh=dust.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(side*2.4f,.2f,.4f);var grow=dust.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.5f,1,1.6f));var fade=dust.colorOverLifetime;fade.enabled=true;var gr=new Gradient();gr.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});fade.color=gr;var pr=dust.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=DustMaterial();pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;c.dust=dust;return c;
    }
    static void Between(PlayableDirector d,GameObject what,double start,double length){var track=((TimelineAsset)d.playableAsset).CreateTrack<ActivationTrack>(null,"Shown / "+what.name);track.postPlaybackState=ActivationTrack.PostPlaybackState.Inactive;d.SetGenericBinding(track,what);var c=track.CreateDefaultClip();c.start=start;c.duration=length;}
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("WhirlwindOpening",40);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative and opening set",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Start,90);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Cinematics+"Sitting Idle.fbx",0,10),(Creep,10,4),(Stand,14,17),(Creep,31,7.2));Settle(d,hero,Idle,37.2,2.8,1);
        // The car he arrives in, and a loaded truck waiting at the fallen tree. Neither stays after the opening.
        var set=Group("Opening scenery",root);cine.openingScenery=set.gameObject;var car=Group("Arriving car",set);var body=Prop("Military/SM_Veh_SUV_01",car,Vector3.zero,0,1.55f,false);var b=Bounds(body);body.transform.position-=new Vector3(b.center.x,0,b.center.z);foreach(var t in car.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;foreach(var g in body.GetComponentsInChildren<Renderer>().Where(q=>q.name.Contains("Glass")))g.sharedMaterials=g.sharedMaterials.Select(_=>Clear("Car glass",new Color(.30f,.42f,.52f,.26f))).ToArray();
        var beams=Group("Car headlights",car).gameObject;foreach(int s in new[]{-1,1})Box("Headlight",beams.transform,new Vector3(s*1.1f,1.45f,b.size.z/2),new Vector3(.5f,.3f,.15f),Glow("Headlight",new Color(1,.86f,.55f),3)).isStatic=false;var cone=Lamp("Car headlight cone",Vector3.zero,new Color(1,.86f,.62f),520,46,true,58);cone.transform.SetParent(beams.transform,false);cone.transform.localPosition=new Vector3(0,1.8f,b.size.z/2+.3f);cone.transform.localRotation=Quaternion.Euler(6,0,0);
        var way=L(262,22,238,25,220,30,205,32.4f,192,30.6f,181,33.4f,176.8f,37.6f);Drive(d,car,"WhirlwindArrival",way,0,10);Between(d,beams,0,6.4);Laid(root,"Arriving car",car,body,way,1.18f,.52f,b.size.z*.3f,true).transform.SetParent(set,true);
        var other=(GameObject)Object.Instantiate(truck.gameObject,set);other.name="Loaded truck at the fallen tree";Object.DestroyImmediate(other.GetComponent<Rigidbody>());foreach(var c in other.GetComponentsInChildren<Collider>())c.enabled=false;other.transform.SetPositionAndRotation(Road[RoadStops[0]],Quaternion.LookRotation(Road[RoadStops[0]+1]-Road[RoadStops[0]]));foreach(var t in other.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Folded bed")).ToArray())Object.DestroyImmediate(t.gameObject);var load=other.transform.Cast<Transform>().Where(t=>t.name.StartsWith("File box")).ToArray();for(int i=0;i<load.Length;i++)load[i].localPosition=i<3?boxTo[i]:boxTo[i-3]+Vector3.up*1.03f;Between(d,other,24,8);
        // The parked car hides until the arriving one has stopped.
        var walkOn=new Vector3(162.6f,0,37.2f);
        var drive=Shot(d,"01a / The drive",new Vector3(271,8,18),new Vector3(240,.5f,25.5f),0,6,50);var dark=Shot(d,"01b / Lights off",new Vector3(181,3.6f,24),new Vector3(183,1.8f,34),6,4,46);var foot=Shot(d,"01c / On foot",new Vector3(158,3,32),new Vector3(166,1,36),10,4,42);
        var forest=Shot(d,"02 / The forest",new Vector3(18,34,36),new Vector3(46,0,66),14,10,50);var wind=Shot(d,"03 / The wind",new Vector3(82.4f,4.6f,48),new Vector3(93,2.4f,57),24,8,50);var path=Shot(d,"04 / The path",new Vector3(-9,3,22),new Vector3(-14,1,26),32,8,42);cine.shots=new[]{drive,dark,foot,forest,wind,path};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
        Dolly(d,drive,"WhirlwindDriveShot",new Vector3(207,7,25.5f),0,6,true);Dolly(d,dark,"WhirlwindDarkShot",new Vector3(178,3.4f,24.6f),6,4,true);Dolly(d,forest,"WhirlwindForestShot",new Vector3(30,14,45),14,10);Dolly(d,wind,"WhirlwindWindShot",new Vector3(84,4.3f,47.4f),24,8,true);
        // One actor: he sits, walks away from the car, then walks the path. The clip track holds the poses; CinematicWalk moves him at their pace.
        cine.actorStaging=new[]{Still(hero,Start,FirstSteps,.062f)};cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;
        var walk=root.gameObject.AddComponent<CinematicWalk>();walk.cinematic=cine;walk.clipSpeed=Pace(hero,Creep);File.WriteAllText(Evidence+"/walk.txt","clip speed "+walk.clipSpeed+" human scale "+hero.humanScale+" scale "+hero.transform.lossyScale.y);
        // Seen from in front, 45 degrees to one side, at walking pace.
        float s45=Mathf.Sin(45*Mathf.Deg2Rad);Vector3 Front(float far,float high,float side)=>new Vector3(side*s45*far,high,s45*far);
        walk.legs=new[]{new CinematicWalk.Leg{start=10,stop=14,slow=0,until=14,end=walkOn,yaw=285,shot=foot,from=Front(7.4f,2.3f,-1),to=Front(6.4f,2.1f,-1),look=1.05f},new CinematicWalk.Leg{start=31,stop=38.2f,slow=1,until=40,end=Start,yaw=FirstSteps,shot=path,from=Front(7.8f,2.5f,1),to=Front(6.2f,2.2f,1),look=1.05f}};
        var wheel=Group("Driver's seat",car);wheel.localPosition=new Vector3(-.75f,0,.1f);var w=root.GetComponent<WhirlwindWatch>();w.driverSeat=wheel;w.parkedCar=exitCar;
        Say(d,words,(16,5,"AHMED: No contact. I need to see what they’re doing."));cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static GameObject TopUnder(Transform t,Transform root){while(t.parent!=root)t=t.parent;return t.gameObject;}
    static void BuildInterludes(Transform root,MissionFlowController flow,WhirlwindWatch watch,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();var labels=new List<TMP_Text>();
        MissionClosingSequence Scene(string name,string objective,double duration,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);labels.Add(words);s.overlay.gameObject.SetActive(false);s.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();return s;
        }
        // 5 / Kenji, beside the first hide and on the side away from the camp, out of every guard's sight; then gone.
        var meet=Scene("WhirlwindKenji",WhirlwindWatch.Edge,12,out var text);var d=meet.director;var at=new Vector3(43.6f,0,47.4f);var hero=Actor("ahmed",meet.actors.transform,at,142);hero.name="Ahmed";meet.playerActor=hero;Motion(d,hero,(Idle,0,12));Vector3 there=new Vector3(46.8f,0,43.4f),away=new Vector3(51,0,35.4f);
        var kenji=Actor("kenji",meet.actors.transform,there,0);kenji.name="Kenji";var stranger=Actor("SM_Chr_Insurgent_Male_02",meet.actors.transform,there,0);stranger.name="Stranger";foreach(var a in new[]{kenji,stranger})Motion(d,a,(Talk,0,7.6),(Creep,7.6,4.4));
        MissionCinematicController.StagedActor Leaves(Animator a){var s=Place(a,there,away,7.8f,12,0,0);float face=Quaternion.LookRotation(at-there).eulerAngles.y,go=Quaternion.LookRotation(away-there).eulerAngles.y;s.yaw=new AnimationCurve(new Keyframe(0,face,0,0),new Keyframe(7.2f,face,0,0),new Keyframe(8,face+Mathf.DeltaAngle(face,go),0,0));return s;}meet.actorStaging=new[]{Still(hero,at,142,.02f),Leaves(kenji),Leaves(stranger)};
        var over=Shot(d,"05 / Kenji",new Vector3(41,3.8f,50.6f),new Vector3(46.4f,1.9f,43.8f),0,12,44);meet.cameras=new[]{over};Dolly(d,over,"WhirlwindKenjiShot",new Vector3(41.4f,3.6f,50),0,12,true);Say(d,text,(2.2,4.6,"KENJI: Watch the records they’re moving."));watch.kenji=TopUnder(kenji.transform,meet.actors.transform);watch.standIn=TopUnder(stranger.transform,meet.actors.transform);watch.standIn.SetActive(false);
        // 6 / The beds.
        var burn=Scene("WhirlwindBeds",WhirlwindWatch.Beds,14,out text);d=burn.director;at=new Vector3(128,0,18.6f);hero=Actor("ahmed",burn.actors.transform,at,20);hero.name="Ahmed";burn.playerActor=hero;Motion(d,hero,(Idle,0,14));burn.actorStaging=new[]{Still(hero,at,20,.02f)};
        var row=Shot(d,"06a / Five in a row",new Vector3(125.6f,3.2f,27.2f),new Vector3(134,1,34),0,7,46);var near=Shot(d,"06b / One in the fire",new Vector3(136,3.1f,29.4f),new Vector3(139,1.2f,37.6f),7,7,42);burn.cameras=new[]{row,near};Dolly(d,row,"WhirlwindRowShot",new Vector3(129,3,27),0,7,true);Dolly(d,near,"WhirlwindFireShot",new Vector3(136.8f,2.8f,31),7,7,true);Say(d,text,(7.6,4.6,"AHMED: Those beds were on LARYNX."));
        // 7 / The old site.
        var end=Scene("WhirlwindOldSite","",10,out text);d=end.director;at=new Vector3(172,0,38.6f);hero=Actor("ahmed",end.actors.transform,at,270);hero.name="Ahmed";end.playerActor=hero;Motion(d,hero,(Stand,0,10));end.actorStaging=new[]{Still(hero,at,274,.02f)};
        var back=Shot(d,"07 / The old site",new Vector3(163.6f,3.2f,35.4f),new Vector3(172.6f,2.4f,38.8f),0,10,44);end.cameras=new[]{back};Dolly(d,back,"WhirlwindOldSiteShot",new Vector3(165,3,36),0,10,true);Say(d,text,(1.4,6.6,"KENJI (RADIO): That truck came from the old storage site. It’s supposed to be closed."));
        flow.interludes=new[]{meet,burn};flow.closing=end;watch.subtitles=labels.ToArray();foreach(var s in new[]{meet,burn,end}){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
