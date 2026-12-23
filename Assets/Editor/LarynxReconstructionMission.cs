using System;
using System.Collections.Generic;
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

public static partial class LarynxReconstruction
{
    const string Cinematics="Assets/Animation/Cinematics/",Stealth="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/",Idle=Stealth+"H2H_Stealth_Idle.FBX",Creep=Stealth+"H2H_Stealth_WalkForward_rm.fbx",Stand=Cinematics+"Listening Idle.fbx",Talk=Cinematics+"Talking.fbx",Phone=Cinematics+"TalkingOnPhone.fbx",Stroll="Assets/Model/Character/1toonteen/Model/Female Walk.fbx";
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Read the yard register, find out who the food in D-17 is for, recover the transfer order and leave the island by sea.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var d in All<DialogueManager>()){d.enabled=false;d.dialogueOnEnd=new UnityEvent();d.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;a.gameObject.SetActive(false);}
        foreach(var d in All<PlayableDirector>()){d.playOnAwake=false;d.enabled=false;}
        foreach(var t in All<Transform>().Where(t=>t.name=="KillContainer"||t.name.StartsWith("Chopper")))t.gameObject.SetActive(false);
        var root=Group(Mission,null);var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="LARYNX LABYRINTH";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Insertion)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        var ashore=Point("West pier / ashore",Ashore);var register=Point("Yard register / reading position",Register);var seventeen=Point("D-17 / inspection position",D17);var eleven=Point("D-11 / ordinary stores",D11);var seventyOne=Point("D-71 / ordinary stores",D71);var holding=Point("Holding unit / doorway",UnitDoor);var order=Point("Radio table / transfer order",Order);var west=Point("West pier / planned exit",new Vector3(-14,0,-90.4f));var south=Point("South pier / approach",SouthPier);var ledger=Point("Ledger office / reading position",Ledger);var shore=Point("West shore / escape route",WestShore);
        MissionStage Stage(string id,bool required,Transform at,string action,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=action==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=action??"",presentation=words,prerequisites=after};
        flow.stages=new[]{
            Stage("get-ashore",true,ashore,null,5.5f,Objective("01 / Get ashore","Get off the west pier.\nTwo clerks are talking at the register tent.")),
            Stage("yard-register",true,register,"READ REGISTER",2.8f,Objective("02 / Read the yard register","Get close to the register tent and listen.\nWhen the clerks leave, check the entry for D-17."),"get-ashore"),
            Stage("inspect-d17",true,seventeen,"INSPECT D-17",2.8f,Objective("03 / Inspect D-17","Cross the lanes to the marked containers.\nFind D-17. Check the number before you open it."),"yard-register"),
            Stage("holding-unit",true,holding,null,2.8f,Objective("04 / Find who the food is for","A trolley was pushed from D-17 past the wreck.\nFollow the wheel tracks."),"inspect-d17"),
            Stage("transfer-order",true,order,"TAKE TRANSFER ORDER",2.8f,Objective("05 / Recover the transfer order","The order that moved them went through the radio post.\nFoot of the ruined tower, north side."),"holding-unit"),
            Stage("west-exit",true,west,null,4,Objective("West pier / planned exit","Return to the west pier."),"transfer-order"),
            Stage("south-pier",true,south,null,9,Objective("06 / Escape the lockdown","The west boat has been found. Reach the south pier.\nThrough the lanes, or by the west shore and the firing range."),"west-exit"),
            Stage("ledger",false,ledger,"READ LEDGER",2.8f,Objective("Optional / Stores ledger","Optional: read the stores ledger.\nSmall office north of the first lane.")),
            Stage("west-shore",false,shore,null,6,Objective("Optional / West shore","Optional: escape by the west shore."),"transfer-order"),
            Stage("decoy-d11",false,eleven,"INSPECT D-11",2.4f,Objective("Ordinary stores / D-11","D-11 checked: ordinary stores."),"yard-register"),
            Stage("decoy-d71",false,seventyOne,"INSPECT D-71",2.4f,Objective("Ordinary stores / D-71","D-71 checked: ordinary stores."),"yard-register")};
        var lockdown=root.gameObject.AddComponent<MissionComplication>();lockdown.afterStageId="transfer-order";lockdown.supersededStageId="west-exit";lockdown.replacementStageId="south-pier";flow.complications=new[]{lockdown};
        var gate=Group("Extraction / Octane's launch, south pier",root);gate.position=Exit+Vector3.up*.8f;var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(9,3,9);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Exit+Vector3.up*.08f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("LarynxExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;
        Words("EXTRACT",beacon,Exit+Vector3.up*2.8f,Quaternion.Euler(40,0,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("07 / Board the launch","Octane's crew has gone up to the crash site.\nTake the launch at the end of the south pier.");manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!="west-exit").Select(s=>s.presentation).ToArray();
        westBoat=Named("SM_Veh_Boat_01");launch=Named("SM_Veh_Boat_01 (1)");foreach(var b in new[]{westBoat,launch}){foreach(var t in b.GetComponentsInChildren<Transform>(true))t.gameObject.isStatic=false;foreach(var a in b.GetComponentsInChildren<Animator>(true))if(a.transform!=b)a.gameObject.SetActive(false);foreach(var k in b.GetComponentsInChildren<Transform>(true).Where(k=>k!=b&&(k.name.Contains("SM_Chr")||k.name.Contains("Character"))))k.gameObject.SetActive(false);}
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var island=root.gameObject.AddComponent<LarynxIsland>();island.flow=flow;island.westBoat=westBoat;island.launch=launch;island.registerPoint=register.gameObject;island.decoys=new[]{eleven.gameObject,seventyOne.gameObject};island.orderPapers=orderPaper;island.launchGuards=guards.Skip(9).Select(g=>g.gameObject).ToArray();
        BuildOpening(root,cine);ArrivalBoat(cine);BuildInterludes(root,flow,island,guards);DepartureBoat(flow);BuildClerks(root,island);
        var routes=All<Transform>().Single(t=>t.name.StartsWith("Patrol routes /"));island.search=Searches.Select(s=>new LarynxIsland.Search{guard=guards[s.guard],route=Route("Search / "+s.guard,s.loop,routes,1.6f)}).ToArray();
        island.alarms=new[]{new Vector3(-10,7,-90),new Vector3(66,9,-78),new Vector3(46,8,-104),new Vector3(20,8,-140)}.Select(p=>{var l=Group("Lockdown alarm light",root).gameObject.AddComponent<Light>();l.transform.position=p;l.type=LightType.Point;l.color=new Color(1,.16f,.1f);l.range=20;l.intensity=0;l.shadows=LightShadows.None;l.enabled=false;return l;}).ToArray();
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=9;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId="yard-register",text="YARD REGISTER / D-17\nListed: medical stores. Six meals a day, sent out by trolley.\nFive since the storm. None since last night."},
            new EnvironmentalIntel.Cue{objectiveId="inspect-d17",text="D-17 / INVENTORY\nFlour, grain, dried stores. No medicine.\nWheel tracks lead from the door, past the wreck."},
            new EnvironmentalIntel.Cue{objectiveId="holding-unit",text="WALL MARKS / UNMARKED CONTAINER\nSix beds. Nineteen marks, the last one fresh.\nA tower is scratched beside them."},
            new EnvironmentalIntel.Cue{objectiveId="transfer-order",text="HOLDING UNIT  /  5 TRANSFERRED  /  19 DAYS\nDESTINATION WITHHELD\nAUTHORITY: SEE CORRESPONDENCE"},
            new EnvironmentalIntel.Cue{objectiveId="ledger",text="STORES LEDGER\nD-17 paperwork is not kept on the island.\nCopies go to: Correspondence Office."},
            new EnvironmentalIntel.Cue{objectiveId="decoy-d11",text="D-11 / ORDINARY STORES\nTools and spare parts. It matches its label.\nWrong container."},
            new EnvironmentalIntel.Cue{objectiveId="decoy-d71",text="D-71 / ORDINARY STORES\nFuel and oil. It matches its label.\nWrong container."}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;
        var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId="ledger";mastery.routeId="west-shore";mastery.timeTargetSeconds=750;mastery.optionalIntelLabel="Stores ledger";mastery.routeLabel="West shore";mastery.timeTargetLabel="Under 12:30";mastery.wrongChoiceIds=new[]{"decoy-d11","decoy-d71"};mastery.cleanChoiceLabel="Correct cargo first";
        mastery.narrativeHandoff="Six beds, five moved. The transfer order names no one: “Authority: see correspondence.” Next: the office that wrote it, MEMO MELTDOWN.";mastery.completionObjective="Transfer order recovered.\nFive people moved. Destination withheld.";manager.missionMastery=mastery;
        foreach(var (title,at,size) in new[]{("West pier",new Vector3(-28,0,-90.4f),new Vector2(36,11)),("Register tent",new Vector3(2,0,-63),new Vector2(24,18)),("Lanes",new Vector3(36,0,-99),new Vector2(54,54)),("Marked containers",new Vector3(80,0,-99),new Vector2(20,40)),("Crash site / holding unit",new Vector3(84,0,-138),new Vector2(42,30)),("Radio post",new Vector3(70,0,-70),new Vector2(18,14)),("Firing range",new Vector3(12,0,-178),new Vector2(44,32)),("South pier",new Vector3(51.5f,0,-184),new Vector2(12,36))}){var area=Group(title,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=title;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,id,required) in new[]{(ashore,"get-ashore",true),(register,"yard-register",true),(holding,"holding-unit",true),(order,"transfer-order",true),(south,"south-pier",true),(ledger,"ledger",false),(shore,"west-shore",false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,new[]{id},false,required,glow);
        // One shared cue for the marked row: the player still has to read the right number.
        var row=Group("Marked containers / shared cue",root);row.position=Floor(new Vector3(67.4f,0,-99.4f));CampaignReadabilityAuthoring.AddCue(cues,flow,row,new[]{"inspect-d17"},false,true,glow);
        CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())c.enabled=false;
    }
    static Transform westBoat,launch;
    // Real deck height: the boats' own colliders are simplified hulls.
    static float Deck(Transform boat,float x,float z)
    {
        var f=boat.GetComponentInChildren<MeshFilter>();var probe=new GameObject("Temporary deck probe");probe.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);probe.transform.localScale=f.transform.lossyScale;var c=probe.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;Physics.SyncTransforms();
        try{Require(c.Raycast(new Ray(new Vector3(x,20,z),Vector3.down),out var hit,60),"Boat deck at "+x+", "+z);return hit.point.y;}finally{Object.DestroyImmediate(probe);}
    }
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
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("LarynxLandfall",36);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Landfall / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative / landfall role",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Insertion,90);cine.playerActor=hero;
        var aboard=new Vector3(-55.6f,0,-91);float deck=Deck(westBoat,aboard.x,aboard.z),pier=GroundAt(Insertion.x,Insertion.z);var far=aboard+new Vector3(0,0,-46);
        Motion(d,hero,(Stand,0,23),(Idle,23,13));
        // One operative, two places: in the boat while it drifts in, then on the pier once the camera has moved inland.
        AnimationCurve Step(params (float t,float v)[] k){var c=new AnimationCurve(k.Select(x=>new Keyframe(x.t,x.v)).ToArray());for(int i=0;i<c.length;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
        cine.actorStaging=new[]{new MissionCinematicController.StagedActor{animator=hero,start=new Vector3(far.x,deck,far.z),end=new Vector3(aboard.x,deck,aboard.z),moveStart=0,moveEnd=7,euler=new Vector3(0,90,0),groundFeet=false,groundedRootHeight=Step((0,deck),(9,deck),(9.05f,pier),(36,pier)),
            xPosition=Step((0,far.x),(9,aboard.x),(9.05f,Insertion.x),(36,Insertion.x)),zPosition=Step((0,far.z),(7,aboard.z),(9,aboard.z),(9.05f,Insertion.z),(36,Insertion.z)),yaw=Step((0,20),(9,20),(9.05f,90),(36,90))}};
        var drift=Shot(d,"01 / The boat drifts in",new Vector3(-45.6f,2.6f,-81),new Vector3(-55.6f,-4.5f,-108),0,8,50);
        var wide=Shot(d,"02 / The island",new Vector3(-34,40,-172),new Vector3(42,0,-108),8,7,50);
        var track=Shot(d,"03 / Along the containers",new Vector3(22,7.4f,-115),new Vector3(84,2.6f,-114.6f),15,8,48);
        var mark=Shot(d,"04 / D-17",new Vector3(72.6f,3.9f,-125.6f),new Vector3(79.6f,3,-117.8f),23,5,44);
        var hand=Shot(d,"05 / Ahmed on the west pier",new Vector3(-46.8f,4.5f,-91.6f),new Vector3(-20,-1.6f,-88.8f),28,8,52);
        cine.shots=new[]{drift,wide,track,mark,hand};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();Dolly(d,track,"LarynxTrackingShot",new Vector3(58,6.8f,-114.6f),15,8);Dolly(d,wide,"LarynxIslandShot",new Vector3(-26,36,-162),8,7);
        Say(d,words,(.8,5.6,"LARYNX LABYRINTH\nThe address on the D-17 manifest."),(8.4,6,"COMMANDER: Someone is stealing hospital supplies. Find out where they go."),(23.4,4,"AHMED: And if they’re still here?"),(28.4,4.6,"COMMANDER: Then count them, and come home."));
        cine.overlay.gameObject.SetActive(false);foreach(var c in cine.shots)c.gameObject.SetActive(false);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,LarynxIsland island,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();return s;
        }
        float G(Vector3 p)=>GroundAt(p.x,p.z);TMP_Text text;
        // 2 / Not medicine: from inside D-17, over the open sacks.
        var food=Scene("LarynxNotMedicine","inspect-d17",12,out text);var at=new Vector3(71.7f,0,-115.2f);var hero=Actor("ahmed",food.actors.transform,at,90);food.playerActor=hero;Motion(food.director,hero,(Stand,0,12));food.actorStaging=new[]{Still(hero,at,90,G(at))};
        food.cameras=new[]{Shot(food.director,"01 / Over the sacks",cargo.TransformPoint(new Vector3(.1f,3.35f,1.5f)),new Vector3(71.7f,1.0f,-115.1f),0,8,58),Shot(food.director,"02 / Ahmed",new Vector3(75.6f,3,-116.2f),new Vector3(71.7f,2.25f,-115.2f),8,4,46)};
        Say(food.director,text,(.4,4,"AHMED: These shipments aren’t on the register. This is food."),(4.6,2.6,"COMMANDER: For the garrison?"),(7.6,4.1,"AHMED: They eat in the tents. Who is this for?"));
        // 3 / Nineteen marks: inside the holding unit.
        var marks=Scene("LarynxNineteenMarks","holding-unit",30,out text);Vector3 U(float x,float y,float z)=>unit.TransformPoint(new Vector3(x,y,z));at=U(.85f,0,-3);hero=Actor("ahmed",marks.actors.transform,at,180);marks.playerActor=hero;Motion(marks.director,hero,(Stroll,0,5),(Stand,5,25));
        var walk=Place(hero,unit.TransformPoint(HoldingStart),at,0,4.6f,180,G(at)+.07f);walk.yaw=new AnimationCurve(new Keyframe(0,180),new Keyframe(22.9f,180),new Keyframe(23,180),new Keyframe(30,180));marks.actorStaging=new[]{walk};HoldingWalk(marks);
        var push=Shot(marks.director,"02 / Six beds",U(-.1f,3.7f,-6.6f),U(-.1f,2.55f,6),5,10,54);
        marks.cameras=new[]{Shot(marks.director,"01 / At the door",U(.3f,2.7f,1.6f),U(.3f,1.9f,-7),0,5,52),push,Shot(marks.director,"03 / Nineteen marks and a tower",U(-.05f,3.5f,3.1f),U(-.12f,3.3f,6.4f),15,5,48),Shot(marks.director,"04 / The roof vent",U(-.3f,2.2f,-1.6f),U(1,5,.9f),20,3,54),Shot(marks.director,"05 / Ahmed",U(-.35f,2.75f,-.2f),U(.85f,2.35f,-3),23,7,44)};
        Dolly(marks.director,push,"LarynxBedsShot",U(-.1f,3.5f,-4.4f),5,10);
        Say(marks.director,text,(.8,5.4,"AHMED: Sir. It isn’t cargo. They were keeping people in here."),(9.6,2.8,"COMMANDER: Are you certain?"),(15.3,5,"AHMED: Six beds. Nineteen marks. The last one is fresh."),(23.3,6.2,"COMMANDER: Then find me the paper that moved them. I’ll carry it upstairs myself."));
        // 4 / Every page: at the radio table.
        var page=Scene("LarynxEveryPage","transfer-order",12,out text);at=new Vector3(68.6f,0,-74.2f);hero=Actor("ahmed",page.actors.transform,at,25);page.playerActor=hero;Motion(page.director,hero,(Talk,0,4.4),(Stand,4.4,7.6));page.actorStaging=new[]{Still(hero,at,28,G(at))};
        page.cameras=new[]{Shot(page.director,"01 / The radio table",new Vector3(75.4f,3.7f,-78.2f),new Vector3(67.6f,1.9f,-71.4f),0,4.4,48),Shot(page.director,"02 / The order",tableTop+new Vector3(1.4f,1.5f,-1.9f),tableTop+new Vector3(.75f,0,-.1f),4.4,4,44),Shot(page.director,"03 / The radio wakes",tableTop+new Vector3(.3f,.95f,-2.3f),tableTop+new Vector3(-.95f,.3f,.1f),8.4,3.6,42)};
        Say(page.director,text,(.4,3.6,"AHMED: Five transferred. There were six beds."),(4.6,3.4,"COMMANDER: Bring me every page. No copies."),(8.5,3.4,"GUARD (RADIO): West boat. It isn’t ours. Lock the island down."));
        var paper=EvidencePanel(page.overlay.transform,"HOLDING UNIT\n\n5 TRANSFERRED\n19 DAYS\n\nDESTINATION WITHHELD\n\nAUTHORITY:\nSEE CORRESPONDENCE");
        // 5 / The courier: Octane and two guards come ashore.
        var courier=Scene("LarynxCourier","south-pier",14,out text);at=new Vector3(38.2f,0,-156.6f);hero=Actor("ahmed",courier.actors.transform,at,140);courier.playerActor=hero;Motion(courier.director,hero,(Idle,0,14));
        var octane=Actor("octane",courier.actors.transform,at,0);octane.name="Octane";var one=Actor("SM_Chr_Insurgent_Male_03",courier.actors.transform,at,0);var two=Actor("SM_Chr_Insurgent_Male_02",courier.actors.transform,at,0);
        MissionCinematicController.StagedActor Crew(Animator a,Vector3 stop,Vector3 leave,string pose){Motion(courier.director,a,(Stroll,0,2.4),(pose,2.4,7),(Stroll,9.4,4.6));var from=stop+new Vector3(0,0,-6);float h=G(stop);AnimationCurve C(float v0,float v1,float v2){var c=new AnimationCurve(new Keyframe(0,v0),new Keyframe(2.4f,v1),new Keyframe(9.4f,v1),new Keyframe(14,v2));for(int i=0;i<4;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
            float turn=a==octane?-38:a==one?65:-20,go=Quaternion.LookRotation(leave-stop).eulerAngles.y;if(go>180)go-=360;var s=Still(a,stop,0,h);s.xPosition=C(from.x,stop.x,leave.x);s.zPosition=C(from.z,stop.z,leave.z);s.yaw=new AnimationCurve(new Keyframe(0,0),new Keyframe(2.2f,0),new Keyframe(2.9f,turn),new Keyframe(9.2f,turn),new Keyframe(9.8f,go),new Keyframe(14,go));return s;}
        courier.actorStaging=new[]{Still(hero,at,140,G(at)),Crew(octane,new Vector3(51.4f,0,-169.2f),new Vector3(53.6f,0,-158.4f),Talk),Crew(one,new Vector3(48.7f,0,-168.4f),new Vector3(50.6f,0,-157.2f),Stand),Crew(two,new Vector3(53.6f,0,-172),new Vector3(56,0,-161.4f),Stand)};
        courier.cameras=new[]{Shot(courier.director,"01 / Over Ahmed's shoulder",new Vector3(35.6f,4.6f,-152.6f),new Vector3(49,0,-170),0,3.4,50),Shot(courier.director,"02 / Octane",new Vector3(48.8f,2.9f,-163.6f),new Vector3(51.4f,2.2f,-169.2f),3.4,5.8,42),Shot(courier.director,"03 / The crew leaves",new Vector3(35.6f,4.6f,-152.6f),new Vector3(50,0,-166),9.2,4.8,50)};
        Say(courier.director,text,(1,2.4,"GUARD: What was in it?"),(3.6,5.6,"OCTANE: I move them. I don’t open them. I want it gone before light."));
        // 6 / Five still out there: from the water, looking back.
        var end=Scene("LarynxFiveStillOutThere","",15,out text);var sail=island.departureOffset;at=new Vector3(56.6f,0,-207.4f);float deckY=Deck(launch,at.x,at.z);hero=Actor("ahmed",end.actors.transform,at,0);end.playerActor=hero;Motion(end.director,hero,(Stand,0,15));end.actorStaging=new[]{Place(hero,at,at+sail,0,15,-12,deckY)};
        // The patch lies on the flat locker beside him: find the locker top rather than guess its height.
        Vector3 spot=default;float best=99;for(float x=53;x<=62;x+=.3f)for(float z=-214;z<=-206;z+=.3f){float y=Deck(launch,x,z);float off=Vector2.Distance(new Vector2(x,z),new Vector2(57,-211));if(off>=best||y<deckY+.5f||y>deckY+2.6f)continue;bool flat=true;foreach(var (ox,oz) in new[]{(-.6f,-.5f),(.6f,-.5f),(-.6f,.5f),(.6f,.5f)})flat&=Mathf.Abs(Deck(launch,x+ox,z+oz)-y)<.04f;if(flat){best=off;spot=new Vector3(x,y,z);}}
        Require(best<90,"Flat locker for the patch");float seat=spot.y;var patch=UnitPatch(spot+Vector3.up*.03f);
        var back=Shot(end.director,"01 / Looking back",new Vector3(59.5f,deckY+6.2f,-223),new Vector3(51.6f,-3.4f,-196),0,6,56);var insert=Shot(end.director,"02 / The unit patch",new Vector3(spot.x+.1f,seat+1.5f,spot.z-.9f),new Vector3(spot.x,seat,spot.z),6,3.8,40);var last=Shot(end.director,"03 / Five of them",new Vector3(54.6f,deckY+3.3f,-202.6f),new Vector3(56.7f,deckY+2.35f,-207.4f),9.8,5.2,44);
        end.cameras=new[]{back,insert,last};Dolly(end.director,back,"LarynxDeparture1",back.transform.position+sail*.4f,0,6,true);
        Vector3 Now(Vector3 p,float t)=>p+sail*(t/15f);insert.transform.position=Now(insert.transform.position,6);Dolly(end.director,insert,"LarynxDeparture2",insert.transform.position+sail*(3.8f/15),6,3.8,true);last.transform.position=Now(last.transform.position,9.8f);Dolly(end.director,last,"LarynxDeparture3",last.transform.position+sail*(5.2f/15),9.8,5.2,true);
        Say(end.director,text,(1,3.6,"COMMANDER: You did well. Come home."),(10.2,4.2,"AHMED: Five of them are still out there, sir."));
        flow.interludes=new[]{food,marks,page,courier};flow.closing=end;island.courierSequence=courier;island.cards=new[]{new LarynxIsland.Card{sequence=page,panel=paper,start=4.4f,end=8.4f},new LarynxIsland.Card{sequence=end,panel=patch,start=0,end=15}};
        foreach(var s in flow.interludes.Concat(new[]{end})){foreach(var c in s.cameras)c.gameObject.SetActive(false);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
    // The missing sixth person's patch. The name strip has been cut away.
    static GameObject UnitPatch(Vector3 at)
    {
        var p=Group("Unit patch / name cut away",launch);p.SetPositionAndRotation(at,Quaternion.Euler(90,0,0));var s=launch.lossyScale;p.localScale=new Vector3(1/s.x,1/s.y,1/s.z);var cloth=Material("Patch cloth",new Color(.36f,.41f,.27f));var thread=Material("Patch thread",new Color(.86f,.8f,.6f));var dark=Material("Patch cut",new Color(.07f,.07f,.07f));
        void B(string n,Vector3 c,Vector3 z,Material m,float turn=0){var b=Box(n,p,c,z,m);b.transform.localRotation=Quaternion.Euler(0,0,turn);b.isStatic=false;}
        B("Border",new Vector3(0,0,.01f),new Vector3(.9f,.72f,.02f),thread);B("Cloth",Vector3.zero,new Vector3(.84f,.66f,.03f),cloth);
        foreach(int side in new[]{-1,1})for(int k=0;k<2;k++)B("Chevron",new Vector3(side*.13f,.17f-k*.14f,-.02f),new Vector3(.3f,.06f,.015f),thread,side*-28);
        B("Name removed",new Vector3(.02f,-.21f,-.02f),new Vector3(.62f,.13f,.012f),dark,1.5f);for(int i=0;i<7;i++)B("Loose thread",new Vector3(-.27f+i*.095f,-.145f-(i%2)*.13f,-.03f),new Vector3(.012f,.07f,.01f),thread,-30+i*17);
        p.gameObject.SetActive(false);return p.gameObject;
    }
    static void BuildClerks(Transform root,LarynxIsland island)
    {
        var group=Group("Register clerks / not guards",root);island.clerks=group.gameObject;var d=group.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("LarynxClerks",19);d.playOnAwake=true;d.extrapolationMode=DirectorWrapMode.Hold;island.clerkMotion=d;
        var a=Actor("SM_Chr_Contractor_Male_01",group,Register,0);var b=Actor("SM_Chr_Contractor_Male_02",group,Register,0);Motion(d,a,(Talk,0,12.4),(Stroll,12.4,6.6));Motion(d,b,(Stand,0,12.9),(Stroll,12.9,6.1));
        MissionCinematicController.StagedActor Leave(Animator x,Vector3 at,float face,float t){float h=GroundAt(at.x,at.z);var s=Still(x,at,face,h);AnimationCurve C(params float[] v){var c=new AnimationCurve(new Keyframe(0,v[0]),new Keyframe(t,v[0]),new Keyframe(t+2.2f,v[1]),new Keyframe(t+6.1f,v[2]));for(int i=0;i<4;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
            var corner=new Vector3(6.8f,0,-68.6f);var gone=new Vector3(7.2f,0,-56.5f);s.xPosition=C(at.x,corner.x,gone.x);s.zPosition=C(at.z,corner.z,gone.z);float y1=Quaternion.LookRotation(corner-at).eulerAngles.y;s.yaw=new AnimationCurve(new Keyframe(0,face),new Keyframe(t-.3f,face),new Keyframe(t+.3f,y1),new Keyframe(t+1.9f,y1),new Keyframe(t+2.5f,2),new Keyframe(t+6.1f,2));return s;}
        island.clerkStaging=new[]{Leave(a,new Vector3(1.4f,0,-70.2f),20,12.4f),Leave(b,new Vector3(2.6f,0,-68.4f),205,12.9f)};
        island.overheard=new[]{new LarynxIsland.Line{start=.4f,length=2.8f,words="CLERK: Seventeen’s down as medical."},new LarynxIsland.Line{start=3.5f,length=3.6f,words="CLERK 2: Then why was I carrying six plates a day?"},new LarynxIsland.Line{start=7.4f,length=4.6f,words="CLERK: Five, since the storm. None, since last night."}};
        island.chatter=Overlay("Overheard / clerks",root,out var words,null);island.chatterLabel=words;island.chatter.sortingOrder=65;var panel=(RectTransform)words.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.12f);words.fontSize=23;foreach(var g in island.chatter.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;island.chatter.gameObject.SetActive(false);
        // Posed in the editor too, so the scene view shows them where they stand.
        MissionCinematicController.EvaluateStaging(d,island.clerkStaging,Array.Empty<MissionCinematicController.StagedShot>());
    }
    static GameObject EvidencePanel(Transform overlay,string words)
    {
        var panel=new GameObject("Evidence / transfer order",typeof(RectTransform),typeof(Image));panel.transform.SetParent(overlay,false);var r=(RectTransform)panel.transform;r.anchorMin=new Vector2(.36f,.25f);r.anchorMax=new Vector2(.64f,.9f);r.offsetMin=r.offsetMax=Vector2.zero;var back=panel.GetComponent<Image>();back.color=new Color(.91f,.89f,.8f,.98f);back.raycastTarget=false;
        var go=new GameObject("Order text",typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(panel.transform,false);var t=go.GetComponent<TMP_Text>();t.font=font;t.fontSize=30;t.color=new Color(.12f,.13f,.14f);t.text=words;t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;t.rectTransform.anchorMin=new Vector2(.06f,.05f);t.rectTransform.anchorMax=new Vector2(.94f,.95f);t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;
        panel.SetActive(false);return panel;
    }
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
        gameplay.transform.SetParent(null,true);gameplay.name="Larynx gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(-14,17,0);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",dressing,SaveMesh("LarynxMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList(),new[]{navigation.indices.ToList()}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }
}