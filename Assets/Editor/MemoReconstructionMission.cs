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

public static partial class MemoReconstruction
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
        gameplay.transform.SetParent(null,true);gameplay.name="Memo gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(-14,17,0);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",dressing,SaveMesh("MemoMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList(),new[]{navigation.indices.ToList()}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }

    // ---- Guards
    static Waypoint[] Route(string name,Vector3[] points,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in points){var t=Group(name,group);t.position=Floor(p);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    // G1 to G12 of the brief, in order. Lines and one loop each, none shared.
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("G1 west cabinet row",L(12,38.2f,4.6f,38.2f,4.6f,43.9f,22.6f,43.9f,22.6f,38.2f),6),("G2 administrative floor",L(43,45.4f,27.4f,45.4f,54,45.4f),7),("G3 lobby",L(47,6,32,6,54,6),7),("G4 corridor",L(63.8f,70),8),
        ("G5 records centre aisle",L(90,56.4f,72,56.4f,109,56.4f),7),("G6 east end of the rows",L(113.6f,66,113.6f,59.6f,113.6f,71.6f),7),("G7 mail hall",L(82,22.2f,72.4f,22.2f,72.4f,15.8f,91.6f,15.8f,91.6f,22.2f),6),("G8 copy room",L(114,22,114,18.6f,114,32.4f),8),
        ("G9 yard door",L(130.6f,45,130.6f,50,130.6f,28),8),("G10 fires and trucks",L(149.6f,66,149.6f,58.6f,149.6f,69.4f),7),("G11 yard south",L(150,26,150,18,150,30),7),("G12 yard north",L(134,72,134,70,134,82),7)};
    static readonly Dictionary<int,(Vector3[] way,Vector3[] post)> Moves=new Dictionary<int,(Vector3[],Vector3[])>{
        {1,(L(45.5f,45.4f,45.5f,24.3f,41.25f,24.3f,41.25f,19.6f,49.5f,19.6f,49.5f,11.25f,63.8f,11.25f),L(63.8f,31,63.8f,37,63.8f,25))},{2,(L(56,6,56,11.25f,63.2f,11.25f,63.2f,18.75f,69.9f,18.75f,69.9f,10.2f),L(71.2f,10.2f,92,10.2f))},{5,(L(113.6f,64.9f),L(97,64.9f,72,64.9f,112,64.9f))},{7,(L(114,33.2f,108.75f,33.2f,108.75f,41),L(103,41,72,41,112,41))}};
    static NPCController[] Patrols()
    {
        Require(crew.Count==12,"Twelve guards already in the scene");var group=Group("Patrol routes / one per guard",world);
        for(int i=0;i<12;i++){
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent G"+(i+1);var ws=Route("Patrol / "+Posts[i].area,Posts[i].route,group,Posts[i].pause);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=ws.Length>1?Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up)):Quaternion.Euler(0,180,0);var f=g.GetComponent<FieldOfView>();f.obstacleMask|=1;f.sightHeight=1.6f;}
        return crew.ToArray();
    }

    // ---- Mission
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Find out where the D-17 correspondence is filed, take it from the records room before it is burned, and drive out through the yard.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;a.gameObject.SetActive(false);}
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        var root=Group(Mission,null);var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="MEMO MELTDOWN";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        var side=Point("Side door / break room",new Vector3(3.4f,0,11.25f));var lobby=Point("Street door / lobby",new Vector3(41.25f,0,4.4f));var index=Point("Director's index / reading position",Index);var seal=Point("Records door / corridor",Seal);var direct=Point("Records room / corridor side",new Vector3(71,0,63.75f));var round=Point("Records room / south door",SouthDoor);var letter=Point("Correspondence / row D bay 3",Letter);var copier=Point("Backup copier",Copier);var collect=Point("Backup copier / finished copy",Copier);var store=Point("Storeroom / yard door",StoreExit);var signature=Point("Yard gate / signature page",new Vector3(167,0,14));
        MissionStage Stage(string id,bool required,Transform at,string action,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=action==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=action??"",presentation=words,prerequisites=after};
        var inside=Stage("get-inside",true,side,null,3.4f,Objective("01 / Get inside","Use the side door to the break room.\nThe street door is quicker, but the lobby is guarded."));inside.alternativeDestinations=new[]{lobby};
        flow.stages=new[]{inside,
            Stage("director-index",true,index,"READ INDEX",2.8f,Objective("02 / Read the director's index","Cross the administrative floor to the director's office.\nThe index says where the D-17 correspondence is filed."),"get-inside"),
            Stage("records-room",true,seal,null,3.6f,Objective("03 / Reach the records room","D-17: ROW D, BAY 3.\nTake the glass corridor to the records room."),"director-index"),
            Stage("corridor-door",true,direct,null,2.6f,Objective("Corridor door / planned way in","Enter by the corridor door."),"records-room"),
            Stage("another-way",true,round,null,3.2f,Objective("04 / Find another way in","The records door is sealed and they are burning the files.\nGo round: mail hall, storeroom, copy room."),"corridor-door"),
            Stage("correspondence",true,letter,"TAKE CORRESPONDENCE",2.8f,Objective("05 / Take the correspondence","Row D, bay 3. The rows are emptied from A to D.\nGet there before the clock runs out."),"another-way"),
            Stage("backup-start",false,copier,"START BACKUP",2.6f,Objective("Optional / Backup copy","Optional: copy the D-17 backup in the copy room.\nIt takes about a minute."),"records-room"),
            Stage("backup-copy",false,collect,"COLLECT COPY",2.6f,Objective("Optional / Collect the backup","Optional: collect the finished copy."),"backup-start"),
            Stage("storeroom-exit",false,store,null,2.8f,Objective("Optional / Storeroom escape","Optional: leave through the storeroom."),"correspondence"),
            Stage("signature-page",false,signature,null,9.5f,Objective("Evidence / Signature page","The signature page has been torn out."),"correspondence")};
        var gate=Group("Extraction / car outside the yard gate",root);gate.position=Exit+Vector3.up*.8f;var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(6,3,7);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Exit+Vector3.up*.08f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("MemoExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;
        Words("EXTRACT",beacon,Exit+Vector3.up*2.8f,Quaternion.Euler(40,90,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("06 / Escape by car","The yard gate is open. Get to the car.\nThrough the burn yard, or back by the storeroom.");manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!="corridor-door").Select(s=>s.presentation).ToArray();
        // Sealing the records door unlocks the mail hall: nothing else opens until the correspondence is taken.
        var sealing=root.gameObject.AddComponent<MissionComplication>();sealing.afterStageId="records-room";sealing.supersededStageId="corridor-door";sealing.replacementStageId="another-way";sealing.disableObjects=new[]{DoorAt(67.5f,18.75f).blocker};sealing.enableObjects=new[]{sealedLight};flow.complications=new[]{sealing};
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var purge=root.gameObject.AddComponent<MemoPurge>();purge.flow=flow;purge.recordsDoor=Point("Records door / notice",RecordsDoor);
        purge.doors=doors.Select(d=>new MemoPurge.Door{leaf=d.leaf,blocker=d.blocker,openYaw=OpenYaw}).ToArray();yardGate.SetActive(true);purge.gateBlocker=yardGate;purge.gateLeaves=gateLeaves;purge.openAfterLetter=new[]{yardGate,DoorAt(127.5f,3.75f).blocker};purge.doorLamp=waitLight;purge.sealGlow=sealedLight;
        purge.files=Enumerable.Range(0,9).Select(i=>files[i/3,i%3]).ToArray();purge.mess=mess;purge.fires=fires.ToArray();purge.copyPoint=collect.gameObject;purge.copierLight=Lamp("Copier light",new Vector3(118.5f,3.4f,35.2f),new Color(.6f,1,.85f),10,7);
        purge.joining=guards.Skip(10).ToArray();purge.guardCount=All<TMP_Text>().Single(t=>t.text=="28/28"&&t.transform.root!=legacy);purge.guardCount.text="0/12";purge.patrols=guards;var routes=All<Transform>().Single(t=>t.name=="Patrol routes / one per guard");purge.shifts=Moves.Select(m=>new MemoPurge.Shift{guard=guards[m.Key],way=Route("After the seal / G"+(m.Key+1)+" way",m.Value.way,routes,0),post=Route("After the seal / G"+(m.Key+1)+" post",m.Value.post,routes,7)}).ToArray();
        purge.doorBefore=new MemoPurge.Watch{guard=guards[3],yaw=new[]{180f,0},hold=new[]{10f,6}};purge.doorAfter=new MemoPurge.Watch{guard=guards[3],yaw=new[]{149.4f,180},hold=new[]{12f,5}};
        purge.warnings=new[]{new MemoPurge.Warning{at=180,words="GUARD (RADIO): Three minutes. Clear the last rows."},new MemoPurge.Warning{at=60,words="GUARD (RADIO): One minute. Row D is next."},new MemoPurge.Warning{at=30,words="GUARD (RADIO): Thirty seconds. Burn everything left."}};
        LetterProp(purge);Hud(root,purge);BuildOpening(root,cine);BuildInterludes(root,flow,purge,guards);
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=9;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId="director-index",text="DIRECTOR'S INDEX\nD-17: ROW D, BAY 3\nRecords room. Originals only, no copies held here."},
            new EnvironmentalIntel.Cue{objectiveId="correspondence",text="CORRESPONDENCE D-17  /  CLASS: RETURNED EQUIPMENT\nUNITS: 5  /  ROUTE: FREIGHT, D-17\nAPPROVED BY: SEE SIGNATURE PAGE"},
            new EnvironmentalIntel.Cue{objectiveId="signature-page",text="SIGNATURE PAGE / MISSING\nTorn out before the purge began. The edge is clean and fresh.\nNo name is left on the file."},
            new EnvironmentalIntel.Cue{objectiveId="backup-start",text="COPIER RUNNING\nThe D-17 backup needs about half a minute.\nKeep out of sight, then collect it."},
            new EnvironmentalIntel.Cue{objectiveId="backup-copy",text="BACKUP COPY / D-17\nFive units, returned equipment, by freight.\nThe signature page was never copied."}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;
        var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId="backup-copy";mastery.routeId="storeroom-exit";mastery.timeTargetSeconds=780;mastery.optionalIntelLabel="Backup copy";mastery.routeLabel="Storeroom escape";mastery.timeTargetLabel="Under 13:00";mastery.extraLabel="Within 6:30 of the seal";
        mastery.narrativeHandoff="Five people were filed as returned equipment and sent out by freight under D-17. The signature page is gone. Next: the D-17 shipment, SINUS SECRETS.";mastery.completionObjective="Correspondence D-17 recovered.\nFive people recorded as freight. No signature.";manager.missionMastery=mastery;
        foreach(var r in Rooms){var area=Group(r.name,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=new Vector3((r.x0+r.x1)/2,0,(r.z0+r.z1)/2);area.title=r.name;area.size=new Vector2(r.x1-r.x0,r.z1-r.z0);}
        foreach(var (title,at,size) in new[]{("Burn yard",new Vector3(151.5f,0,45),new Vector2(48,90)),("Car",new Vector3(187,0,14),new Vector2(20,24))}){var area=Group(title,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=title;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,id,required) in new[]{(side,"get-inside",true),(lobby,"get-inside",true),(index,"director-index",true),(seal,"records-room",true),(round,"another-way",true),(letter,"correspondence",true),(copier,"backup-start",false),(collect,"backup-copy",false),(store,"storeroom-exit",false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,new[]{id},false,required,glow);
        CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())c.enabled=false;
    }
    const float OpenYaw=165;
    // The page on its box in front of row D: the thing the player takes, and the thing the cutscene shows.
    static void LetterProp(MemoPurge purge)
    {
        var stand=Prop("Box_02",solid,new Vector3(104,0,67.3f),0,3.1f,true);stand.name="Box pulled from bay 3";var top=Bounds(stand).max.y;letterPlace=new Vector3(104,top+.02f,67.3f);
        var page=Page("Correspondence D-17 / to take",dressing,letterPlace,.42f);purge.letter=page.gameObject;var l=Group("Page light",page).gameObject.AddComponent<Light>();l.transform.position=letterPlace+Vector3.up*1.6f;l.type=LightType.Point;l.color=new Color(1,.88f,.66f);l.range=5;l.intensity=5;l.shadows=LightShadows.None;
    }
    // Drawn 1 unit wide and scaled: heading, four fields, and the torn strip where the signature page was.
    static Transform Page(string name,Transform parent,Vector3 at,float scale)
    {
        var p=Group(name,parent);p.SetPositionAndRotation(at,Quaternion.Euler(90,0,0));var cream=Material("Page",new Color(.95f,.86f,.68f),true);var ink=new Color(.15f,.13f,.12f);
        void Sheet(string n,float x0,float x1,float y0,float y1,bool torn){var v=new List<Vector3>();var t=new List<int>();int k=14;for(int i=0;i<=k;i++){float x=Mathf.Lerp(x0,x1,i/(float)k);v.Add(new Vector3(x,y1,0));v.Add(new Vector3(x,torn?y0+.045f*Mathf.Sin(i*2.3f)+.03f*Mathf.Sin(i*5.1f):y0,0));if(i<k)t.AddRange(new[]{i*2,i*2+2,i*2+1,i*2+2,i*2+3,i*2+1});}MeshObject(n,p,SaveMesh("Memo"+n.Replace(" ",""),v,new[]{t}),cream).isStatic=false;}
        Sheet("Letter sheet",-1,1,-.92f,1.2f,false);Sheet("Torn strip",-1,1,-1.28f,-.97f,true);
        void Text(string s,float x,float y,float w,float size,Color c,TextAlignmentOptions a){var t=Words(s,p,Vector3.zero,Quaternion.identity,new Vector2(w,.3f),size,c);t.transform.localPosition=new Vector3(x,y,-.012f);t.transform.localRotation=Quaternion.identity;t.alignment=a;}
        Text("CORRESPONDENCE",-.14f,.95f,1.5f,1.35f,ink,TextAlignmentOptions.Left);Text("D-17",.66f,.95f,.5f,1.6f,new Color(.65f,.14f,.12f),TextAlignmentOptions.Right);
        int row=0;foreach(var (a,b) in new[]{("CLASS","RETURNED EQUIPMENT"),("UNITS","5"),("ROUTE","FREIGHT, D-17"),("APPROVED BY","SEE SIGNATURE PAGE")}){float y=.55f-.3f*row++;Text(a,-.55f,y,.7f,.8f,new Color(.42f,.37f,.32f),TextAlignmentOptions.Left);Text(b,.36f,y,1.1f,1.08f,ink,TextAlignmentOptions.Left);}
        Text("SIGNATURE PAGE",-.45f,-1.09f,.9f,.8f,new Color(.42f,.37f,.32f),TextAlignmentOptions.Left);p.localScale=Vector3.one*scale;return p;
    }
    static void Hud(Transform root,MemoPurge purge)
    {
        purge.clock=Overlay("Purge clock",root,out var words,null);purge.clockLabel=words;purge.clock.sortingOrder=60;var panel=(RectTransform)words.transform.parent;panel.anchorMin=new Vector2(.545f,.905f);panel.anchorMax=new Vector2(.768f,.965f);words.fontSize=25;
        var bar=new GameObject("Time left",typeof(RectTransform),typeof(Image));bar.transform.SetParent(panel,false);var r=(RectTransform)bar.transform;r.anchorMin=Vector2.zero;r.anchorMax=new Vector2(1,.09f);r.offsetMin=r.offsetMax=Vector2.zero;purge.clockFill=bar.GetComponent<Image>();purge.clockFill.color=new Color(1,.42f,.16f);
        purge.radio=Overlay("Radio warnings",root,out var said,null);purge.radioLabel=said;purge.radio.sortingOrder=65;panel=(RectTransform)said.transform.parent;panel.anchorMin=new Vector2(.24f,.2f);panel.anchorMax=new Vector2(.67f,.28f);said.fontSize=23;
        foreach(var c in new[]{purge.clock,purge.radio}){foreach(var g in c.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;c.gameObject.SetActive(false);}
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Cold_State_Paper_Trail_Audio/SFX/Radio_Open.wav");Require(clip!=null,"Radio sound");purge.radioSound=root.gameObject.AddComponent<AudioSource>();purge.radioSound.clip=clip;purge.radioSound.playOnAwake=false;purge.radioSound.spatialBlend=0;purge.radioSound.volume=.7f;
    }

    // ---- Cutscenes
    static AnimationCurve Curve(params (float t,float v)[] k){var c=new AnimationCurve(k.Select(x=>new Keyframe(x.t,x.v)).ToArray());for(int i=0;i<c.length;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
    // Walk straight from a to b at the pace of the walk clip, stand there, then face another way.
    const float Pace=1.62f;
    static MissionCinematicController.StagedActor WalkTo(PlayableDirector d,Animator a,Vector3 from,Vector3 to,float leave,float until,float face,string then)
    {
        float took=Vector3.Distance(from,to)/Pace,arrive=leave+took,yaw=Quaternion.LookRotation(to-from).eulerAngles.y,end=yaw+Mathf.DeltaAngle(yaw,face);Require(arrive<until,"Walk ends inside the shot");
        if(leave>.01f)Motion(d,a,(then,0,leave),(Stroll,leave,took+.12),(then,arrive+.12,until-arrive-.12));else Motion(d,a,(Stroll,0,took+.12),(then,arrive+.12,until-arrive-.12));foreach(var clip in ((TimelineAsset)d.playableAsset).GetOutputTracks().Last().GetClips())if(clip.displayName.Contains("Walk")||((AnimationPlayableAsset)clip.asset).clip==AssetDatabase.LoadAllAssetsAtPath(Stroll).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__")))clip.timeScale=.85;
        var s=Place(a,from,to,leave,arrive,yaw,.07f);s.yaw=Curve((0,yaw),(arrive-.1f,yaw),(arrive+.7f,end),(until,end));return s;
    }
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("MemoOpening",30);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative and opening cast",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Start,90);cine.playerActor=hero;hero.name="Ahmed";
        var one=Actor("SM_Chr_Insurgent_Male_03",actors,Start,0);var two=Actor("SM_Chr_Insurgent_Male_02",actors,Start,0);var three=Actor("SM_Chr_Insurgent_Male_03",actors,Start,0);var four=Actor("SM_Chr_Insurgent_Male_02",actors,Start,0);
        // Nobody from our side is staged indoors: Papyrus shares a playable model, so she read as the player already inside.
        Motion(d,two,(Talk,0,30));Motion(d,four,(Stand,0,30));
        var reach=WalkTo(d,hero,new Vector3(-9.6f,0,-2.4f),new Vector3(-8.5f,0,9.5f),20,30,90,Stand);
        cine.actorStaging=new[]{reach,WalkTo(d,one,new Vector3(129.6f,0,56.2f),new Vector3(138.2f,0,57.2f),.6f,30,70,Stand),Still(two,new Vector3(141.4f,0,54.6f),55,0),WalkTo(d,three,new Vector3(111.8f,0,57.4f),new Vector3(123.4f,0,56.6f),11.6f,30,100,Stand),Still(four,new Vector3(120.6f,0,60),200,0)};
        var yard=Shot(d,"01 / The burn yard",new Vector3(153,5.4f,48.2f),new Vector3(135.6f,2.5f,59.4f),0,10,48);var room=Shot(d,"02 / The originals",new Vector3(91.6f,3.2f,57.4f),new Vector3(110,.7f,60),10,10,50);var door=Shot(d,"03 / The side door",new Vector3(-13.6f,4.5f,-6.4f),new Vector3(-3.4f,2.9f,11),20,10,50);
        cine.shots=new[]{yard,room,door};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();Dolly(d,yard,"MemoYardShot",new Vector3(151,4.8f,46.6f),0,10);Dolly(d,room,"MemoRecordsShot",new Vector3(92.6f,3.1f,57.6f),10,10);Dolly(d,door,"MemoDoorShot",new Vector3(-12.8f,4.2f,-2.6f),20,10);
        Say(d,words,(1.4,5.4,"AHMED: Five people were moved. Someone signed for it."),(11,7,"PAPYRUS: They’re removing the originals. They filed them as returned equipment."),(21.6,5.6,"COMMANDER: Get the correspondence before it disappears."));
        cine.overlay.gameObject.SetActive(false);foreach(var c in cine.shots)c.gameObject.SetActive(false);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,MemoPurge purge,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();return s;
        }
        // 4 / Sealed.
        var sealedScene=Scene("MemoSealed","records-room",12,out var text);var at=new Vector3(64.4f,0,57.2f);var hero=Actor("ahmed",sealedScene.actors.transform,at,20);hero.name="Ahmed";sealedScene.playerActor=hero;Motion(sealedScene.director,hero,(Stand,0,12));
        sealedScene.actorStaging=new[]{Still(hero,at,18,0)};
        var over=Shot(sealedScene.director,"01 / The light turns red",new Vector3(62.3f,4.3f,51),new Vector3(65.7f,3.3f,64),0,5.2,50);
        sealedScene.cameras=new[]{over,Shot(sealedScene.director,"02 / Sealed",new Vector3(61.6f,4.1f,60.4f),new Vector3(67.4f,4.6f,63.9f),5.2,3.8,48),Shot(sealedScene.director,"03 / Ahmed",new Vector3(66.2f,3.1f,61),new Vector3(64.4f,2.3f,57.2f),9,3,44)};Dolly(sealedScene.director,over,"MemoSealedShot",new Vector3(62.5f,4.1f,52.4f),0,5.2);
        Say(sealedScene.director,text,(5,4.4,"GUARD (RADIO): Records is sealed. Burn the rest."));purge.sealScene=sealedScene;purge.sealMoment=1.7f;
        // 5 / What it says. Nobody speaks: the page has to be read.
        var page=Scene("MemoWhatItSays","correspondence",10,out text);at=new Vector3(104,0,65.7f);hero=Actor("ahmed",page.actors.transform,at,0);hero.name="Ahmed";page.playerActor=hero;Motion(page.director,hero,(Stand,0,10));page.actorStaging=new[]{Still(hero,at,0,0)};var sheet=Page("Correspondence D-17 / read",page.actors.transform,letterPlace+Vector3.up*.01f,.42f);
        var read=Shot(page.director,"02 / What it says",letterPlace+new Vector3(0,1.74f,-.5f),letterPlace+new Vector3(0,0,-.14f),3,7,50);page.cameras=new[]{Shot(page.director,"01 / Row D, bay 3",new Vector3(99.8f,3.4f,64.6f),new Vector3(104.2f,1.9f,66.6f),0,3,46),read};Dolly(page.director,read,"MemoPageShot",letterPlace+new Vector3(0,1.62f,-.47f),3,7);Say(page.director,text);
        // 6 / No signature: at the gate, looking back at the fires.
        var end=Scene("MemoNoSignature","",12,out text);at=new Vector3(172.3f,0,11);hero=Actor("ahmed",end.actors.transform,at,326);hero.name="Ahmed";end.playerActor=hero;Motion(end.director,hero,(Stand,0,12));end.actorStaging=new[]{Still(hero,at,-34,0)};
        var back=Shot(end.director,"01 / Looking back",new Vector3(173.4f,4.7f,3.4f),new Vector3(154,2.4f,36),0,6,52);end.cameras=new[]{back,Shot(end.director,"02 / Someone got here first",new Vector3(168.8f,2.8f,12),new Vector3(172.3f,2.3f,11.1f),6,6,44)};Dolly(end.director,back,"MemoGateShot",new Vector3(173.1f,4.4f,4.4f),0,6);
        Say(end.director,text,(5.4,5.4,"AHMED: The signature page is gone. Someone got here first."));
        flow.interludes=new[]{sealedScene,page};flow.closing=end;
        foreach(var s in flow.interludes.Concat(new[]{end})){foreach(var c in s.cameras)c.gameObject.SetActive(false);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
