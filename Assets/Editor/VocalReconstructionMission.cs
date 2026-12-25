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

public static partial class VocalReconstruction
{
    const string Cinematics="Assets/Animation/Cinematics/",Stealth="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/",Idle=Stealth+"H2H_Stealth_Idle.FBX",Creep=Stealth+"H2H_Stealth_WalkForward_rm.fbx",Stand=Cinematics+"Listening Idle.fbx",Talk=Cinematics+"Talking.fbx",Phone=Cinematics+"TalkingOnPhone.fbx",Sprint="Assets/Model/Humanoid/Running.fbx";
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
        gameplay.transform.SetParent(null,true);gameplay.name="Vocal Cord gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(-14,17,0);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",dressing,SaveMesh("VocalMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList(),new[]{navigation.indices.ToList()}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }

    // ---- Guards
    static Waypoint[] Route(string name,Vector3[] points,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in points){var t=Group(name,group);t.position=Floor(p);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    static readonly List<GuardLookouts.Look> looks=new List<GuardLookouts.Look>();
    static Vector3[] Arc(float r,params float[] bearings)=>bearings.Select(b=>At(b,r)).ToArray();
    static Vector3[] Sweep(float r,float a,float b,int steps)=>Enumerable.Range(0,steps+1).Select(i=>At(Mathf.Lerp(a,b,i/(float)steps),r)).ToArray();
    // G1 to G10 of the brief, in order. None shared. Curved routes go there and back and only pause at the two ends.
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("G1 west gate",L(37,47.4f,26,47.4f),8),("G2 south-west track",Sweep(28,207,231,3),8),("G3 north-west track",Sweep(29,289,311,3),9),("G4 generators",Sweep(29.2f,321,341,3),8),("G5 north track",Sweep(28.6f,350,369,2),8),
        ("G6 relay gate",L(106.2f,54.6f),16),("G7 container lane",Sweep(36.4f,75,110,4),8),("G8 dish field",Sweep(37,183,200,2),9),("G9 tower yard",Sweep(13.4f,320,364,4),9),("G10 behind the relay room",L(70.4f,30.4f,87,30.4f),8)};
    static Waypoint[] Beat(string name,Vector3[] line,Transform group,float pause)
    {
        var points=line.Concat(line.Reverse().Skip(1).Take(Mathf.Max(0,line.Length-2))).ToArray();var ws=Route(name,points,group,0);ws[0].idleDuration=pause;if(line.Length>1)ws[line.Length-1].idleDuration=pause;return ws;
    }
    static NPCController[] Patrols()
    {
        Require(crew.Count==10,"Ten guards already in the scene");var group=Group("Patrol routes / one per guard",world);looks.Clear();
        for(int i=0;i<10;i++){
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent G"+(i+1);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,Posts[i].pause);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=ws.Length>1?Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up)):Quaternion.Euler(0,340,0);var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;}
        // The gate guard looks north along the track, then south.
        looks.Add(new GuardLookouts.Look{stop=crew[5].waypoints[0],yaw=new[]{350f,165f},hold=new[]{8f,8f}});
        // At the ends of these three routes the guard looks onward and out to the fence, not back along the track, so the track is free for a while.
        foreach(var (i,a,b) in new[]{(1,207f,231f),(2,289f,311f),(3,321f,341f)}){int end=Posts[i].route.Length-1;looks.Add(new GuardLookouts.Look{stop=crew[i].waypoints[0],yaw=new[]{a-90,a},hold=new[]{5f,5f}});looks.Add(new GuardLookouts.Look{stop=crew[i].waypoints[end],yaw=new[]{b+90,b},hold=new[]{5f,5f}});}return crew.ToArray();
    }
    // Where five of them go when the backup is switched on. They walk there.
    static VocalStation.Shift[] Shifts(NPCController[] g)
    {
        var group=Group("Patrol routes / after the relay",world);VocalStation.Shift To(int i,Vector3[] way,Vector3[] post,float pause)=>new VocalStation.Shift{guard=g[i-1],way=Route("Walk / G"+i,way,group,0),post=Beat("New post / G"+i,post,group,pause)};
        var all=new[]{To(1,Arc(23.8f,262,250,238,226,214),Sweep(25.6f,198,180,2),8),To(3,Arc(27,276),Sweep(27.3f,257,243,1),8),To(5,new[]{At(22,25.4f),At(46,26),At(62,29.2f),At(76,29.8f),At(85,28)},Sweep(25,86,102,2),8),To(6,new[]{At(72,24.6f),At(72,18.6f)},L(80.4f,37.4f),14),To(7,Array.Empty<Vector3>(),L(105.4f,28.4f),15)};
        looks.Add(new GuardLookouts.Look{stop=all[3].post[0],yaw=new[]{95f,330f},hold=new[]{9f,5f}});looks.Add(new GuardLookouts.Look{stop=all[4].post[0],yaw=new[]{330f,235f},hold=new[]{10f,5f}});looks.Add(new GuardLookouts.Look{stop=all[2].post[0],yaw=new[]{-4f,86f},hold=new[]{5f,5f}});looks.Add(new GuardLookouts.Look{stop=all[2].post[2],yaw=new[]{192f,102f},hold=new[]{5f,5f}});return all;
    }
    static partial void Populate(){var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);}

    // ---- Mission
    static AudioSource Noise(Transform root,string name,string path,float volume,float reach)
    {
        var a=Group(name,root).gameObject.AddComponent<AudioSource>();a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/"+path);Require(a.clip!=null,"Sound "+path);assets.Add("Assets/Sound/"+path);a.playOnAwake=false;a.volume=volume;a.spatialBlend=reach>0?.75f:0;a.minDistance=reach*.4f+1;a.maxDistance=reach*2+2;a.rolloffMode=AudioRolloffMode.Linear;return a;
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Cut the power to the relay fence, take the enemy relay off air, stop its backup, and leave by the north gate.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="VOCAL CORD VORTEX";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string action,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=action==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=action??"",presentation=words,prerequisites=after};
        var enter=Point("West gate / inside",EnterAt);var gap=Point("Cut fence / inside",GapAt);var gateAt=Point("Relay gate / outside",RelayGateAt);var power=Point("Fence switch",SwitchAt);var relay=Point("Relay room",new Vector3(81.6f,0,37.2f));var console=Point("Relay console",ConsoleAt);var north=Point("North gate / planned way out",new Vector3(76,0,90));var cable=Point("Backup cable",CableAt);var set=Point("Backup radio set",SetAt);var log=Point("Recorder",RecorderAt);var lights=Point("Barracks lights box",LightsAt);
        var parked=Group("Service door route / used on the way in",root);parked.position=new Vector3(60,-60,34);
        flow.stages=new[]{
            Stage(VocalStation.Enter,true,enter,null,5,Objective("01 / Enter the station","01 / Enter the station\nWest gate, or the cut fence at the end of the rim path.")),
            Stage(VocalStation.Gate,true,gateAt,null,4.6f,Objective("02 / Find a way through the relay fence","02 / Get through the relay fence\nThe relay gate is on the far side of the ring."),VocalStation.Enter),
            Stage(VocalStation.Power,true,power,"CUT POWER",3,Objective("02 / Cut the power to the fence","02 / Cut the power to the relay fence\nThe gate is locked. Follow the yellow cable."),VocalStation.Enter),
            Stage(VocalStation.Relay,true,relay,null,5,Objective("03 / Reach the relay","03 / Reach the relay room\nGo by the relay gate or by the service door."),VocalStation.Gate,VocalStation.Power),
            Stage(VocalStation.OffAir,true,console,"TAKE OFF AIR",2.8f,Objective("04 / Take the relay off air","04 / Take the relay off air\nCopying the full log first is optional."),VocalStation.Relay),
            Stage(VocalStation.Leave,true,north,null,3,Objective("North gate / planned way out","Leave by the north gate."),VocalStation.OffAir),
            Stage(VocalStation.Cable,true,cable,"PULL CABLE",2.8f,Objective("05 / Backup / the cable","05 / Stop the backup (0/2)\nPull the aerial cable at the radar truck."),VocalStation.Leave),
            Stage(VocalStation.CableOut,true,cable,null,.05f,Objective("05 / Stay at the cable","05 / Stop the backup\nStay at the cable until it is out."),VocalStation.Cable),
            Stage(VocalStation.Set,true,set,"SWITCH OFF SET",2.8f,Objective("05 / Backup / the radio set","05 / Stop the backup (1/2)\nThe cable is out. Switch off the radio set at the cabin."),VocalStation.CableOut),
            Stage(VocalStation.SetOff,true,set,null,.05f,Objective("05 / Stay at the set","05 / Stop the backup\nStay at the set until it is off."),VocalStation.Set),
            Stage(VocalStation.Log,false,log,"COPY FULL LOG",2.8f,Objective("Optional / the full log","Optional: copy the full log before the relay goes off air."),VocalStation.Relay),
            Stage(VocalStation.LogDone,false,log,null,.05f,Objective("Optional / log copied","Optional: the full log is copied."),VocalStation.Log),
            Stage(VocalStation.Lights,false,lights,"SWITCH LIGHTS",2.6f,Objective("Optional / the blue switch","The blue switch works the barracks lights."),VocalStation.Enter),
            Stage(VocalStation.Service,false,parked,null,3.4f,Objective("Mastery / service door route","The relay was reached by the service door."),VocalStation.Power)};
        flow.stages[0].alternativeDestinations=new[]{gap};
        var gate=Group("Extraction / Ahmed's car",root);gate.position=Car+Vector3.up*.8f;var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(6,3,6);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Car+Vector3.up*.08f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("VocalExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;
        Words("EXTRACT",beacon,Car+Vector3.up*2.8f,Quaternion.Euler(40,90,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("06 / Escape by the north gate","06 / Leave by the north gate\nThe network is off air and the gate is open.");manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!=VocalStation.Leave).Select(s=>s.presentation).ToArray();
        var backup=root.gameObject.AddComponent<MissionComplication>();backup.afterStageId=VocalStation.OffAir;backup.supersededStageId=VocalStation.Leave;backup.replacementStageId=VocalStation.Cable;flow.complications=new[]{backup};
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;cine.withheldSpeakers=new[]{"Dial"};manager.missionCinematic=cine;
        // The station
        var station=root.gameObject.AddComponent<VocalStation>();station.flow=flow;station.patrols=guards;station.shifts=Shifts(guards);station.roomGuard=guards[5];station.barracksGuard=guards[2];
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();station.lookouts=lookouts;
        station.guardCount=All<TMP_Text>().First(t=>System.Text.RegularExpressions.Regex.IsMatch(t.text??"",@"^\d+\s*/\s*\d+$")&&!t.transform.IsChildOf(legacy)&&!t.transform.IsChildOf(player.transform));station.guardCount.text="0/10";foreach(var t in All<TMP_Text>().Where(t=>t.text=="PACKAGES"&&!t.transform.IsChildOf(legacy)))t.text="OPERATIVES";
        station.towerLit=towerLit;station.towerDark=towerDark;station.backupLit=new[]{backupLights};station.fenceLit=fenceLit;station.fenceDark=fenceDark;station.innerBlocks=new[]{relayBlock,serviceBlock};station.innerLeaves=new[]{relayLeaf,serviceLeaf};station.innerSwing=new[]{-104f,96f};station.barracksLights=barracksLights;station.serviceMark=parked;
        var door=Point("Service door / facing in",ServiceAt);door.rotation=Quaternion.Euler(0,234+180,0);station.serviceDoor=door;station.room=new Bounds(new Vector3(RoomRect.center.x,0,RoomRect.center.y),new Vector3(RoomRect.width+1.6f,9,RoomRect.height+1.6f));station.waves=waves;station.screensLit=screensLit;station.screensDark=screensDark;station.cablePlugged=cablePlugged;station.cableLoose=cableLoose;station.northLeaves=northLeaves;station.northBlock=northBlock;var ng=Point("North gate / middle",At(354,OuterR-2));station.northGate=ng;
        
        station.powerDown=Noise(root,"Power down sound","power-down-89297.mp3",.8f,30);station.hiss=Noise(root,"Radio hiss","electric-noise-72954.mp3",.4f,0);
        // The game can only load, and retry, a mission that is in the build list.
        var listed=EditorBuildSettings.scenes;foreach(var s in listed)if(s.path==ScenePath)s.enabled=true;EditorBuildSettings.scenes=listed;
        Hud(root,station);BuildOpening(root,cine);BuildInterludes(root,flow,station,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=VocalStation.OffAir;save.saveAfterSequence=flow.interludes[0];save.guards=guards;save.hidingSpots=Enumerable.Range(1,6).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();save.objects=Named("Collectibles").Cast<Transform>().Select(t=>t.gameObject).ToArray();station.checkpoint=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=9;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=VocalStation.OffAir,text="RECORD 0417 / SENT UNDER: SWITCH\nMove five from Larynx. Route D-17. Sent 21:10. Authorised 21:40.\n<color=#FFD98A>It was sent thirty minutes before it was signed.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VocalStation.LogDone,text="THE FULL LOG\nEleven other orders were sent under the same name that night.\n<color=#FFD98A>None was signed before it was sent.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VocalStation.CableOut,text="UNKNOWN MESSAGE\n“That transmission was altered.”\n<color=#FFD98A>Someone else is listening. The voice is not in our files.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VocalStation.SetOff,text="NEXT LEAD\nThe order was copied to a second team.\n<color=#FFD98A>Copy to: WATCH TEAM, WHIRLWIND</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=VocalStation.LogDone;mastery.routeId=VocalStation.Service;mastery.timeTargetSeconds=840;mastery.optionalIntelLabel="Full log";mastery.routeLabel="Service door";mastery.timeTargetLabel="Under 14:00";mastery.extraLabel="Not seen before the relay";station.mastery=mastery;
        mastery.narrativeHandoff="The order to move five was sent at 21:10 and signed at 21:40. Someone used SWITCH's name. A copy went to WHIRLWIND.";mastery.completionObjective="The relay is off air.\nThe order was sent before it was signed.";manager.missionMastery=mastery;
        foreach(var (n,at,size) in new[]{("West gate",new Vector3(30,0,48),new Vector2(18,12)),("Rim path",At(228,51.5f),new Vector2(30,12)),("Barracks",new Vector3(47,0,42),new Vector2(20,52)),("Generators",At(328,37),new Vector2(28,16)),("Containers",new Vector3(103,0,75),new Vector2(32,22)),("Container lane",At(97,37),new Vector2(20,32)),("Relay gate",At(72,25),new Vector2(10,12)),("Relay tower",Tower,new Vector2(24,16)),("Relay room",new Vector3(RoomRect.center.x,0,RoomRect.center.y),new Vector2(13,9)),("Radar truck",new Vector3(103,0,20),new Vector2(20,18)),("Backup cabin",new Vector3(88,0,14),new Vector2(14,14)),("Dish field",new Vector3(73,0,11),new Vector2(16,20)),("North gate",new Vector3(75.6f,0,94),new Vector2(10,14)),("North road",new Vector3(75.4f,0,112),new Vector2(10,20))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,id,required) in new[]{(enter,VocalStation.Enter,true),(gap,VocalStation.Enter,true),(gateAt,VocalStation.Gate,true),(relay,VocalStation.Relay,true),(console,VocalStation.OffAir,true),(cable,VocalStation.Cable,true),(set,VocalStation.Set,true),(log,VocalStation.Log,false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,new[]{id},false,required,glow);
        // The switch is only marked once the cable has led the player to it.
        var hint=Group("Switch marker / shown when close",cues);hint.position=power.position;CampaignReadabilityAuthoring.AddCue(hint,flow,power,new[]{VocalStation.Power},false,true,glow);station.switchHint=hint.gameObject;
        CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())c.enabled=false;
    }
    static void Hud(Transform root,VocalStation station)
    {
        station.radio=Overlay("Station messages",root,out var said,null);station.radioLabel=said;station.radio.sortingOrder=65;var panel=(RectTransform)said.transform.parent;panel.anchorMin=new Vector2(.24f,.2f);panel.anchorMax=new Vector2(.67f,.28f);said.fontSize=24;foreach(var g in station.radio.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;station.radio.gameObject.SetActive(false);
        station.networkPanel=Overlay("Network state",root,out var net,null);station.networkLabel=net;station.networkPanel.sortingOrder=60;panel=(RectTransform)net.transform.parent;panel.anchorMin=new Vector2(.2f,.935f);panel.anchorMax=new Vector2(.38f,.985f);panel.GetComponent<Image>().color=new Color(.025f,.05f,.07f,.72f);net.fontSize=22;net.fontStyle=FontStyles.Bold;net.enableWordWrapping=false;net.text="NETWORK: ON AIR";foreach(var g in station.networkPanel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;station.networkPanel.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static void Finish(CinemachineVirtualCamera[] cams){foreach(var c in cams)c.gameObject.SetActive(false);}
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("VocalOpening",26);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative and opening set",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Start,90);cine.playerActor=hero;hero.name="Ahmed";Motion(d,hero,(Creep,0,24.3),(Idle,24.3,1.7));
        var from=new Vector3(-8.4f,0,45.8f);cine.actorStaging=new[]{Place(hero,from,Start,18,24.3f,Quaternion.LookRotation(Start-from).eulerAngles.y,.02f)};
        var wide=Shot(d,"01 / The station",new Vector3(7,34,43),new Vector3(84,3,49),0,10,46);var fence=Shot(d,"02 / The fence",new Vector3(110,5.6f,57.2f),new Vector3(100.6f,3.1f,57.6f),10,8,58);var rim=Shot(d,"03 / The rim",new Vector3(-13.4f,3.5f,47.4f),new Vector3(4,1.5f,45),18,8,48);
        cine.shots=new[]{wide,fence,rim};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();Dolly(d,wide,"VocalStationShot",new Vector3(16,30,44),0,10);Dolly(d,fence,"VocalFenceShot",new Vector3(108.8f,5.3f,57.3f),10,8,true);Dolly(d,rim,"VocalRimShot",new Vector3(-9.6f,3.4f,47.6f),18,8);
        Say(d,words,(2,5,"COMMANDER: Take the relay offline."),(19.4,4.6,"AHMED: I’ll copy its records first."));
        cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    // The record stands far below the mesa with its own dark backing, so nothing else is in the picture.
    static readonly Vector3 RecordAt=new Vector3(80,-20,48);
    static void Record(Transform actors)
    {
        var r=Group("Archived order / record screen",actors);r.position=RecordAt;Box("Dark",r,new Vector3(0,0,1.5f),new Vector3(30,18,.1f),Material("Record dark",new Color(.045f,.06f,.07f),true));Box("Screen",r,new Vector3(0,0,.05f),new Vector3(5.4f,3.3f,.05f),Material("Record screen",new Color(.02f,.055f,.06f),true));Box("Head",r,new Vector3(0,1.38f,0),new Vector3(5.4f,.54f,.05f),Material("Record head",new Color(.07f,.22f,.25f),true));
        void Line(string s,float x,float y,float size,Color c){var t=Words(s,r,RecordAt+new Vector3(x,y,-.06f),Quaternion.identity,new Vector2(3.6f,.4f),size,c);t.alignment=TextAlignmentOptions.Left;t.transform.position+=Vector3.right*1.8f;}
        var pale=new Color(.62f,.86f,.84f);var dim=new Color(.42f,.66f,.65f);var white=new Color(.93f,.96f,.95f);var amber=new Color(1,.68f,.26f);Line("ARCHIVED ORDER",-2.5f,1.38f,2.1f,pale);Line("RECORD 0417",1.15f,1.38f,1.7f,pale);
        int i=0;foreach(var (k,v,c) in new[]{("ORDER","MOVE FIVE FROM LARYNX",white),("ROUTE","D-17",white),("SENT UNDER","SWITCH",white),("SENT","21:10",amber),("AUTHORISED","21:40",amber),("COPY TO","WATCH TEAM, WHIRLWIND",white)}){float y=.82f-i++*.42f;Line(k,-2.5f,y,1.35f,dim);Line(v,-.75f,y,1.9f,c);}
        foreach(var q in r.GetComponentsInChildren<Renderer>())q.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,VocalStation station,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();return s;
        }
        // 4 to 6 / At the relay: the voice, the record, the backup.
        var relay=Scene("VocalRelay",VocalStation.OffAir,32,out var text);var d=relay.director;var at=new Vector3(83.4f,0,38.6f);var hero=Actor("ahmed",relay.actors.transform,at,0);hero.name="Ahmed";relay.playerActor=hero;Motion(d,hero,(Stand,0,32));Vector3 g1=new Vector3(99.4f,0,26.8f),g2=new Vector3(96.8f,0,20.2f);var one=Actor("SM_Chr_Insurgent_Male_03",relay.actors.transform,g1,140);var two=Actor("SM_Chr_Insurgent_Male_02",relay.actors.transform,g2,80);Motion(d,one,(Sprint,0,26.3),(Phone,26.3,5.7));Motion(d,two,(Sprint,0,25.8),(Stand,25.8,6.2));
        // Both guards run in from outside the picture and stop at the truck.
        MissionCinematicController.StagedActor Runs(Animator a,Vector3 from,Vector3 to,float start,float stop,float face){var s=Place(a,from,to,start,stop,0,0);float way=Quaternion.LookRotation(to-from).eulerAngles.y;s.yaw=new AnimationCurve(new Keyframe(0,way,0,0),new Keyframe(stop-.1f,way,0,0),new Keyframe(stop+.35f,way+Mathf.DeltaAngle(way,face),0,0));return s;}
        relay.actorStaging=new[]{Still(hero,at,350,.08f),Runs(one,new Vector3(104.6f,0,34.3f),g1,24.2f,26.3f,140),Runs(two,new Vector3(92.4f,0,17.6f),g2,24.4f,25.8f,80)};Record(relay.actors.transform);
        var voice=Shot(d,"04 / The voice",new Vector3(79.2f,4.3f,34.3f),new Vector3(82.9f,2.75f,40.8f),0,16,48);var record=Shot(d,"05 / The record",RecordAt+new Vector3(-.5f,-.2f,-6.8f),RecordAt+new Vector3(-.05f,-.42f,0),16,8,44);var backup=Shot(d,"06 / The backup",new Vector3(89.6f,5,25.2f),new Vector3(102,4.2f,19),24,8,56);relay.cameras=new[]{voice,record,backup};
        Dolly(d,voice,"VocalVoiceShot",new Vector3(80.2f,4.1f,35.3f),0,16);Dolly(d,record,"VocalRecordShot",RecordAt+new Vector3(-.4f,-.22f,-6.2f),16,8,true);Dolly(d,backup,"VocalBackupShot",new Vector3(90.4f,4.6f,24.9f),24,8);
        Say(d,text,(1,4.4,"UNKNOWN: That transmission was altered."),(6.4,2.4,"AHMED: Who is this?"),(24.7,2.2,"GUARD (RADIO): Say again? Say again?"),(27.2,3.9,"GUARD (RADIO): Main’s down. Bring up the backup."));station.relayScene=relay;
        // 7 / Off air.
        var end=Scene("VocalOffAir","",10,out text);d=end.director;at=new Vector3(77.2f,0,110.6f);hero=Actor("ahmed",end.actors.transform,at,180);hero.name="Ahmed";end.playerActor=hero;Motion(d,hero,(Stand,0,10));end.actorStaging=new[]{Still(hero,at,186,0)};
        var off=Shot(d,"07 / Off air",new Vector3(78.8f,3.9f,118.8f),new Vector3(76.4f,3.5f,103),0,10,50);end.cameras=new[]{off};Dolly(d,off,"VocalOffAirShot",new Vector3(78.6f,3.7f,117.4f),0,10,true);
        Say(d,text,(.8,4.6,"AHMED: Sir, that order was sent before it was signed."),(6,3.2,"COMMANDER: Then leave it with me."));
        flow.interludes=new[]{relay};flow.closing=end;foreach(var s in new[]{relay,end}){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
