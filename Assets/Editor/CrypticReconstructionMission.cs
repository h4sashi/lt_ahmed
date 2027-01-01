using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// The guards and their two rounds, the steps, the seals, the papers and the cutscenes.
public static partial class CrypticReconstruction
{
    static string walkClip;static string Walk{get{if(walkClip!=null)return walkClip;var probe=Group("Walk probe",null);var who=Actor("ahmed",probe,Start,0);var told="";foreach(var q in new[]{"Assets/Model/Character/1toonteen/Model/Female Walk.fbx","Assets/SoldierAnimationPack/Animations/Characters/Soldier/Soldier@Walk_Heavy.fbx","Assets/Model/Animations/TTBWalk2.FBX",Creep}){var c=AssetDatabase.LoadAllAssetsAtPath(q).OfType<AnimationClip>().FirstOrDefault(k=>!k.name.StartsWith("__preview__"));if(c==null||!c.isHumanMotion){told+=q+" is no human motion\n";continue;}float v=0;try{v=Pace(who,q);}catch(InvalidOperationException){}told+=q+" pace "+v.ToString("F2")+"\n";if(v>.5f&&v<2.4f&&walkClip==null)walkClip=q;}Object.DestroyImmediate(probe.gameObject);File.WriteAllText(Evidence+"/walk.txt",told+walkClip);return walkClip??=Creep;}}
    const float Sight=10;
    static readonly (string area,Vector3[] route)[] Posts={
        ("G1 south quay",L(8,9,62,9)),("G2 lane at 31",L(12,31,70,31)),("G3 lane at 46",L(70,46,12,46)),("G4 cross lane",L(79.4f,16,79.4f,62)),("G5 lane at 67",L(20,67,72,67)),("G6 north lane",L(66,86,22,86)),("G7 round the east stacks",L(88,46.6f,124,46.6f,124,67.2f,88,67.2f)),("G8 east side",L(142,16,142,56)),
        ("G9 from the main gate",L(24,98,24,87,64,87)),("G10 from the main gate",L(28,98,6,84,6,34)),("G11 main lane",L(228,73.4f,192,70)),("G12 side lane",L(214,91.2f,186,89))};
    const int Yard=8,Late=2;
    // In the search six of the eight walk somewhere else; G2 and G3 keep their lanes.
    static readonly (int who,Vector3[] route)[] Search={(0,L(52,8,82,10)),(3,L(79.4f,46,79.4f,86)),(4,L(96,31,124,31)),(5,L(-15,22,-15,12)),(6,L(88,67.2f,124,67.2f)),(7,L(142,56,142,16))};
    static Waypoint[][] searching;static Waypoint[] fromJetty;
    // At the end of a round a guard looks outwards, to one side and to the other.
    static void EndLooks(Waypoint[] ws,Vector3[] line,float a=3.4f,float b=2.8f){foreach(var (k,to,from) in new[]{(0,line[0],line[1]),(line.Length-1,line[line.Length-1],line[line.Length-2])}){float y=Quaternion.LookRotation(to-from).eulerAngles.y;looks.Add(new GuardLookouts.Look{stop=ws[k],yaw=new[]{Mathf.Repeat(y+62,360),Mathf.Repeat(y-62,360)},hold=new[]{a,b}});}}
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<Posts.Length;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);bool ring=i==6;var ws=ring?Route("Patrol / "+Posts[i].area,Posts[i].route,group,5):Beat("Patrol / "+Posts[i].area,Posts[i].route,group,9);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));
            var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.viewRadius=Sight;f.viewAngle=90;f.ignoresDark=true;
            if(!ring)EndLooks(ws,Posts[i].route);else for(int k=0;k<4;k++){var to=Posts[i].route[k]-new Vector3(106,0,57);float y=Quaternion.LookRotation(to).eulerAngles.y;looks.Add(new GuardLookouts.Look{stop=ws[k],yaw=new[]{Mathf.Repeat(y-30,360),Mathf.Repeat(y+30,360)},hold=new[]{2.2f,2}});}
        }
        searching=Search.Select(s=>{var ws=Beat("Search / "+Posts[s.who].area,s.route,group,9);EndLooks(ws,s.route);return ws;}).ToArray();{var back=L(82,10,52,8);fromJetty=Beat("After the jetty / G1",back,group,9);EndLooks(fromJetty,back);}
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){Pages();var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);foreach(var g in guards.Skip(Yard))g.gameObject.SetActive(false);chainBlock.GetComponent<NavMeshObstacle>().enabled=true;var b=Group("The small gate stays shut",world);b.position=new Vector3(152.4f,0,66);var stop=b.gameObject.AddComponent<NavMeshObstacle>();stop.shape=NavMeshObstacleShape.Box;stop.center=Vector3.up;stop.size=new Vector3(1,2.4f,4);stop.carving=true;}
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_018";e.FindPropertyRelative("displayName").stringValue="CRYPTIC AIRFLOW";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=18;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="A container yard on a lagoon, at first light. Five containers carry the same mark, and four of them are copies. Find the real one, and a way out.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        Catalog();var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var q in All<DialogueManager>()){q.enabled=false;q.dialogueOnEnd=new UnityEvent();q.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var q in All<PlayableDirector>()){q.playOnAwake=false;q.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="CRYPTIC AIRFLOW";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,62,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        spots.Clear();MissionStage Job(string id,Vector3 at,string text,params string[] after){var p=spots[id]=Point("Work / "+id,at);var far=Group("LongWork decides / "+id,root);far.position=p.position+Vector3.up*9;return new MissionStage{objectiveId=id,required=true,condition=MissionCondition.Reach,destination=far,radius=.01f,actionLabel="",presentation=Objective("Work / "+id+" / words",text),prerequisites=after};}
        MissionStage SealStage(int i){bool real=i==2;string id=real?CrypticSite.Seal:CrypticSite.Wrong+(i+1);return Stage(id,real,Point("Seal on container "+(i+1),D17[i].seal),"Cut the seal",2.6f,Objective("04 / Seal "+(i+1),"Find the real D-17 container"),Three(CrypticSite.Alarm));}
        flow.stages=new[]{
            Job(CrypticSite.Register,RegisterAt,"Read the yard register: office wall"),
            Stage(CrypticSite.Cutters,true,Point("Tool box by the truck",CutAt),"Take the cutters",2.4f,Objective("02 / Cutters","Get the seal cutters: truck, north-east"),CrypticSite.Register),
            Job(CrypticSite.Alarm+"1",AlarmAt[0],"Switch off the seal alarm",CrypticSite.Cutters),Job(CrypticSite.Alarm+"2",AlarmAt[1],"Switch off the seal alarm",CrypticSite.Cutters),Job(CrypticSite.Alarm+"3",AlarmAt[2],"Switch off the seal alarm",CrypticSite.Cutters),
            SealStage(2),
            Job(CrypticSite.Cache,D17[2].seal,"Take the cache",CrypticSite.Seal),
            Job(CrypticSite.Chain,WinchAt,"Get to the jetty: wind the chain down",CrypticSite.Cache),
            Job(CrypticSite.Jetty,JettyAt,"Get to the jetty: light the signal lamp",CrypticSite.Chain),
            Stage(CrypticSite.Gate,true,Point("Small gate",GateAt),null,2.8f,Objective("09 / Small gate","Find another way out"),CrypticSite.Jetty),
            SealStage(0),SealStage(1),SealStage(3),SealStage(4),
            Stage(CrypticSite.Message,false,Point("Table under the awning",MessageAt),"Read the message",2.4f,Objective("Optional / message","Optional: read the message on the table"))};
        foreach(var s in flow.stages)if(s.condition==MissionCondition.Interact)s.holdSeconds=s.objectiveId.Contains("seal-")&&s.objectiveId!=CrypticSite.Cutters?2:1;
        flow.complications=Array.Empty<MissionComplication>();Transform At(string id)=>flow.stages.Single(s=>s.objectiveId==id).destination;
        var gate=Group("Extraction / the bus",root);gate.position=Floor(ExitAt)+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(6,3,7);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;flow.extraction=exit;
        flow.extractionBriefing=Objective("10 / Main street","Get to the main street");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var early=guards.Take(Yard).ToArray();var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=early;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;
        var site=root.gameObject.AddComponent<CrypticSite>();site.flow=flow;site.lookouts=lookouts;site.yardGuards=early;site.late=guards.Skip(Yard).Take(Late).ToArray();site.streetGuards=guards.Skip(Yard+Late).ToArray();site.search=searching.Select((r,i)=>new CrypticSite.NewRoute{guard=guards[Search[i].who],route=r}).ToArray();site.afterJetty=new CrypticSite.NewRoute{guard=guards[0],route=fromJetty};site.farFromJetty=Floor(new Vector3(82,0,10));site.outside=Floor(OutsideAt);
        site.seals=Enumerable.Range(0,5).Select(i=>SealProp(i,i==2?CrypticSite.Seal:CrypticSite.Wrong+(i+1))).ToArray();site.sealAt=At(CrypticSite.Seal);site.sealSpots=Enumerable.Range(0,5).Select(i=>At(i==2?CrypticSite.Seal:CrypticSite.Wrong+(i+1))).ToArray();
        site.cutters=cuttersProp;site.cachePapers=cachePapers;site.message=messagePaper;site.chain=chain;site.jettyBlock=chainBlock;site.signalLight=signalLight;site.mainGate=mainGate;site.smallGate=smallGate;site.leaves=leaves.ToArray();site.chainAt=Point("Mouth of the jetty",ChainAt);site.gateAt=At(CrypticSite.Gate);site.rattleAt=smallGate;site.parkedBus=parkedBus;site.water=water;site.afloat=afloat.ToArray();site.sunDisc=sunDisc;site.canoe=world.Find("Canoe at the steps");
        site.movingBus=Bus("Bus on the bridge",world,new Vector3(0,BridgeY+.03f,BridgeZ-2.7f),90).transform;
        {var near=Lamp("Light on the player",Start+new Vector3(0,4.6f,-1.2f),new Color(1,.93f,.82f),5,9);site.glow=near;}
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(1,.86f,.62f));rim.SetFloat("_Power",2.6f);EditorUtility.SetDirty(rim);site.rim=rim;
        named.Clear();BuildLog(root,site);File.Delete(Evidence+"/feet.txt");BuildOpening(root,cine,site);BuildInterludes(root,flow,site,guards);
        BuildWork(root,flow,site);BuildSlip(root,site);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=CrypticSite.Cache;save.saveAfterSequence=site.cacheScene;save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();site.save=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=10;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=CrypticSite.Register,text="YARD REGISTER\n"+Gold+"“D-17: FIVE CONTAINERS. ONE SEAL IS GENUINE.”</color>\nThe seal reference stays on screen. Compare it at each D-17 container."},
            new EnvironmentalIntel.Cue{objectiveId=CrypticSite.Cache,text="CACHE LIST: "+Gold+"“D-17. LARYNX, LAUNCH, VEIN. APPROVED BY:” and seven signatures.</color>\nMEETING CARD: "+Gold+"“ALL MEMBERS. BRING EVERY D-17 RECORD.\nPLACE: THE BOARDROOM. AFTER: BURN”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=CrypticSite.Message,text="MESSAGE TO THE YARD\n"+Gold+"“HE WILL COME FOR THE CACHE. WATCH THE JETTY.\nSOURCE: SWITCH”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        site.banner=Overlay("A short line",root,out var words,null);site.bannerWords=words;site.banner.sortingOrder=69;{var b=(RectTransform)words.transform.parent;b.anchorMin=new Vector2(.27f,.70f);b.anchorMax=new Vector2(.73f,.77f);foreach(var g in site.banner.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.banner.gameObject.SetActive(false);}
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=CrypticSite.Message;mastery.routeId=CrypticSite.Cache;mastery.timeTargetSeconds=1260;mastery.optionalIntelLabel="Message to the yard";mastery.routeLabel="The real cache";mastery.timeTargetLabel="Under 21:00";
        mastery.narrativeHandoff="A guard on the radio: one woman, at the small gate. She is dead. It was Taji. The meeting card names the boardroom.";mastery.completionObjective="You have the seven signatures and the meeting card.\nRadio: “One woman, at the small gate. She’s dead.”\nNext: the boardroom.";manager.missionMastery=mastery;site.mastery=mastery;
        foreach(var (n,at,size) in new[]{("Landing steps",new Vector3(-20,0,16),new Vector2(12,10)),("Office",new Vector3(-9,0,88),new Vector2(20,13)),("Cross lane",new Vector3(79.4f,0,46),new Vector2(10,60)),("Main gate",new Vector3(26,0,100),new Vector2(12,7)),("Jetty",new Vector3(44,0,-26),new Vector2(12,52)),("Small gate",new Vector3(149,0,66),new Vector2(8,8)),("Streets",new Vector3(206,0,74),new Vector2(90,30)),("Main street",new Vector3(262,0,80),new Vector2(10,30))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues",root);foreach(var k in flow.stages.Where(q=>!spots.ContainsKey(q.objectiveId)))CampaignReadabilityAuthoring.AddCue(cues,flow,k.destination,new[]{k.objectiveId},false,false,CampaignReadabilityAuthoring.CueMaterial());foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        site.named=named.ToArray();flow.ValidatePlan();ConfigureGameplayCamera(site);var main=Camera.main;main.clearFlags=CameraClearFlags.SolidColor;main.backgroundColor=RenderSettings.fogColor;
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,q) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=q;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }

    // ---- The long jobs
    static string[] Three(string id,int n=3)=>Enumerable.Range(1,n).Select(i=>id+i).ToArray();
    static readonly Dictionary<string,Transform> spots=new Dictionary<string,Transform>();
    static void BuildWork(Transform root,MissionFlowController flow,CrypticSite site)
    {
        var w=root.gameObject.AddComponent<LongWork>();w.flow=flow;w.site=site;LongWork.Job J(string id,string doing,float seconds,params float[] loud)=>new LongWork.Job{stageId=id,doing=doing,seconds=seconds,loud=loud,at=spots[id],off=jobLamps.TryGetValue(id,out var l)?l:null,reach=2.6f};
        var wind=J(CrypticSite.Chain,"Winding the chain down",36,.15f,.65f);wind.moving=winch;wind.spin=new Vector3(0,0,150);
        w.jobs=new[]{J(CrypticSite.Register,"Reading the register",28),J(CrypticSite.Alarm+"1","Cutting alarm wire 1",16),J(CrypticSite.Alarm+"2","Cutting alarm wire 2",16,.5f),J(CrypticSite.Alarm+"3","Cutting alarm wire 3",16),J(CrypticSite.Cache,"Forcing the doors",34,.4f),wind,J(CrypticSite.Jetty,"Signalling to the lagoon",24)};
        w.counts=new[]{new LongWork.Count{title="Switch off the seal alarm: red lamps",ids=Three(CrypticSite.Alarm)}};
        w.panel=Overlay("Work in progress",root,out var label,null);w.panel.sortingOrder=64;var box=(RectTransform)label.transform.parent;box.anchorMin=new Vector2(.30f,.235f);box.anchorMax=new Vector2(.64f,.30f);w.words=label;label.fontSize=22;var track=Card(box,"Progress",Vector2.zero,new Vector2(1,.12f),new Color(1,1,1,.14f));w.fill=Card(track,"Fill",Vector2.zero,new Vector2(.002f,1),new Color(1,.76f,.25f));foreach(var g in w.panel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;w.panel.gameObject.SetActive(false);
        foreach(var j in w.jobs)CampaignReadabilityAuthoring.AddCue(root,flow,j.at,new[]{j.stageId},false,false,CampaignReadabilityAuthoring.CueMaterial());
        foreach(var cue in root.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
    }

    // ---- Lead seals: one picture for the container, for the reference and for the close-up
    static readonly Color Mark1=new Color(.90f,.92f,.92f);
    static RawImage SealImage(Transform parent,Texture picture,Vector2 centre,float size,string number,float letters,out TMP_Text label){var g=new GameObject("Seal",typeof(RectTransform),typeof(RawImage));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=centre;r.sizeDelta=Vector2.one*size;var i=g.GetComponent<RawImage>();i.texture=picture;i.raycastTarget=false;label=Line(g.transform,number,new Vector2(0,.17f),new Vector2(1,.42f),letters,Mark1,TextAlignmentOptions.Center);return i;}
    static AlveoliPit.LeadSeal SealProp(int i,string id)
    {
        var (_,_,_,number,shape,notches)=D17[i];var picture=SealPicture(shape,notches);var s=seals[i];var m=Material("Seal face "+shape+" "+notches,Color.white,true);m.SetTexture("_BaseMap",picture);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.5f);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;EditorUtility.SetDirty(m);
        var face=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(face.GetComponent<Collider>());face.name="Lead";face.transform.SetParent(s,false);face.transform.localPosition=new Vector3(0,0,-.05f);face.transform.localScale=Vector3.one*1.15f;face.GetComponent<Renderer>().sharedMaterial=m;Words(number,face.transform,s.TransformPoint(new Vector3(0,-.24f,-.08f)),s.rotation,new Vector2(1,.4f),2.4f,Mark1).transform.localScale=Vector3.one/1.15f;
        return new AlveoliPit.LeadSeal{stageId=id,at=s,number=number,picture=picture,lead=face};
    }
    static void BuildSlip(Transform root,CrypticSite site)
    {
        var c=Overlay("Seal reference and close-up",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=60;var slip=Card(c.transform,"Reference",new Vector2(.015f,.205f),new Vector2(.145f,.51f),PaperC);Line(slip,"SEAL REFERENCE",new Vector2(0,.88f),new Vector2(1,.99f),20,InkC,TextAlignmentOptions.Center);SealImage(slip,SealPicture("Triangle",3),new Vector2(.5f,.60f),168,"6184",36,out _);Line(slip,"6184\nTriangle\n3 notches",new Vector2(0,.02f),new Vector2(1,.29f),21,InkC,TextAlignmentOptions.Center);
        var near=Card(c.transform,"Seal close up",new Vector2(.155f,.205f),new Vector2(.285f,.51f),new Color(.12f,.15f,.15f,.95f));site.closeTitle=Line(near,"THIS CONTAINER",new Vector2(0,.88f),new Vector2(1,.99f),19,new Color(1,.80f,.30f),TextAlignmentOptions.Center);site.closePicture=SealImage(near,SealPicture("Triangle",3),new Vector2(.5f,.60f),168,"",36,out var number);site.closeNumber=number;Line(near,"Number\nMark\nNotches",new Vector2(0,.02f),new Vector2(1,.29f),21,new Color(.80f,.86f,.86f),TextAlignmentOptions.Center);site.closeUp=near;site.blank=SealPicture("None",0);site.slipCanvas=c;c.gameObject.SetActive(false);
    }
    static readonly Color Lead0=new Color(.50f,.53f,.55f),Lead1=new Color(.34f,.37f,.40f);
    static Texture2D SealPicture(string shape,int notches)
    {
        string path=Folder+"/Seal "+shape+" "+notches+".png";const int n=256;var e=new ArcaneReconstruction.Easel(n*2,n*2);var c=new Vector2(.5f,.5f);Vector2 D(float a)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        void Disc(Vector2 at,float r,Color q,int k=48){for(int i=0;i<k;i++)e.Poly(q,at,at+D(i*6.2832f/k)*r,at+D((i+1)*6.2832f/k)*r);}void Line(Vector2 a,Vector2 b,float w,Color q){var d=(b-a).normalized*w/2;var s=new Vector2(d.y,-d.x);e.Poly(q,a-d-s,b+d-s,b+d+s,a-d+s);}void Ring(float r,float w,Color q){for(int i=0;i<48;i++){Vector2 a=D(i*6.2832f/48),b=D((i+1)*6.2832f/48);e.Poly(q,c+a*(r-w/2),c+b*(r-w/2),c+b*(r+w/2),c+a*(r+w/2));}}
        Disc(c,.485f,Lead1);Disc(c,.468f,Lead0);Ring(.385f,.012f,Lead1);var m=new Vector2(.5f,.60f);
        if(shape=="Triangle"){var p=new[]{m+new Vector2(0,.155f),m+new Vector2(.165f,-.125f),m+new Vector2(-.165f,-.125f)};for(int i=0;i<3;i++)Line(p[i],p[(i+1)%3],.042f,Mark1);}else if(shape=="Square"){var p=new[]{m+new Vector2(-.12f,.12f),m+new Vector2(.12f,.12f),m+new Vector2(.12f,-.12f),m+new Vector2(-.12f,-.12f)};for(int i=0;i<4;i++)Line(p[i],p[(i+1)%4],.042f,Mark1);}else if(shape=="Circle")for(int i=0;i<32;i++){Vector2 a=D(i*6.2832f/32),b=D((i+1)*6.2832f/32);e.Poly(Mark1,m+a*.115f,m+b*.115f,m+b*.158f,m+a*.158f);}
        // The notches are bites out of the edge: nothing is left there at all.
        for(int i=0;i<notches;i++){var at=c+D((i-(notches-1)/2f)*.44f)*.475f;int w=e.w;for(int y=0;y<w;y++)for(int x=0;x<w;x++)if((new Vector2((x+.5f)/w,(y+.5f)/w)-at).magnitude<.068f)e.px[y*w+x]=Color.clear;}
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false);t.SetPixels(e.Down());t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=true;imp.alphaIsTransparency=true;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // ---- Papers
    static readonly List<TMP_Text> named=new List<TMP_Text>();static Texture2D paper;
    static void Pages(){var t=new Texture2D(300,256,TextureFormat.RGBA32,false);for(int y=0;y<256;y++)for(int x=0;x<300;x++){float u=(x+.5f)/300,v=(y+.5f)/256,e=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));var c=Aged(u,v,Color.white*(.94f+.06f*Mathf.PerlinNoise(u*34,v*30)),15);c*=Mathf.Lerp(.86f,1,Mathf.Clamp01(e*16));c.a=1;t.SetPixel(x,y,c);}paper=Store("Old paper",t);}
    static TMP_Text Name(TMP_Text l){if(l.text.Contains("{")||l.text.Contains("AHMED"))named.Add(l);return l;}
    static readonly Color BlueInk=new Color(.13f,.25f,.42f);
    static void PageCard(Transform parent,int page,float scale)
    {
        var size=new Vector2(600,512);var r=Card(parent,"Paper "+page,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.clear);r.sizeDelta=size;r.localScale=Vector3.one*scale;r.GetComponent<Image>().enabled=false;var shade=Card(r,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,.42f));shade.anchoredPosition=new Vector2(10,-12);var back=Picture(r,"Sheet",paper,Vector2.zero,Vector2.one);back.color=page==3?new Color(.79f,.86f,.89f):page==4?new Color(.92f,.87f,.71f):page==5?new Color(.80f,.86f,.80f):PaperC;
        void Head(string title,string under){Line(r,title,new Vector2(.055f,.855f),new Vector2(.95f,.96f),42,InkC);Line(r,under,new Vector2(.055f,.795f),new Vector2(.95f,.86f),23,SoftInk);Card(r,"Rule",new Vector2(.055f,.783f),new Vector2(.945f,.789f),SoftInk);}
        void Row(int i,string small,string words,Color ink,float step=.145f){float y=.70f-i*step;Line(r,small,new Vector2(.055f,y),new Vector2(.95f,y+.055f),21,SoftInk);var l=Name(Line(r,words,new Vector2(.055f,y-.075f),new Vector2(.96f,y+.005f),34,ink));l.enableAutoSizing=true;l.fontSizeMax=34;l.fontSizeMin=18;}
        if(page==1){Head("MESSAGE","On the handset");Row(0,"PLACE","JETTY, SOUTH SIDE.",InkC);Row(1,"","I’LL BE THERE.",InkC);Row(2,"FROM","K.",BlueInk);}
        else if(page==2)
        {
            Head("CACHE LIST","Steel box, container 3");Row(0,"CARGO","D-17",RedInk,.135f);Row(1,"ROUTE","LARYNX, LAUNCH, VEIN",InkC,.135f);Line(r,"APPROVED BY",new Vector2(.055f,.395f),new Vector2(.95f,.45f),21,SoftInk);
            // Seven people signed. Nobody can read who.
            var l=new System.Random(7);for(int k=0;k<7;k++){var at=new Vector2(.07f+(k%4)*.235f,k<4?.27f:.10f);var last=at+new Vector2(0,.04f);for(int q=1;q<11;q++){var next=at+new Vector2(q*.0175f,.045f+U(l,-.045f,.05f)*(q<4?1.5f:.9f));Stroke(r,size,last,next,3,BlueInk);last=next;}Stroke(r,size,at+new Vector2(0,-.01f),at+new Vector2(.19f,-.01f),1.4f,SoftInk);}
        }
        else if(page==3){Head("ALL MEMBERS","Meeting card");Row(0,"BRING","EVERY D-17 RECORD",InkC);Row(1,"PLACE","THE BOARDROOM",RedInk);Row(2,"AFTER","BURN",RedInk);}
        else if(page==4){Head("TO THE YARD","Table under the awning");Row(0,"","HE WILL COME FOR THE CACHE.",InkC);Row(1,"ORDER","WATCH THE JETTY",RedInk);Row(2,"SOURCE","SWITCH",RedInk);}
        else{Head("YARD REGISTER","Office wall");Row(0,"CARGO","D-17",RedInk);Row(1,"IN THE YARD","FIVE CONTAINERS",InkC);Row(2,"GENUINE SEALS","ONE",RedInk);}
    }
    static RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
    static Button Press(Transform parent,string words,float x,float y,float w,float h,Color color,float letters=25){var r=Fixed(Card(parent,words,Vector2.zero,Vector2.one,color),x,y,w,h);var i=r.GetComponent<Image>();i.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;Line(r,words,Vector2.zero,Vector2.one,letters,Color.white,TextAlignmentOptions.Center);return b;}
    static RectTransform Sheet(Canvas c,float w,float h){var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(w,h);panel.GetComponent<Image>().raycastTarget=true;return panel;}
    // All papers and the recorded call can be read again at any time.
    static void BuildLog(Transform root,CrypticSite site)
    {
        var c=Overlay("Papers",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=73;var tab=Press(c.transform,"PAPERS",0,0,116,54,new Color(.03f,.055f,.08f,.82f),21);var tr=(RectTransform)tab.transform;tr.anchorMin=new Vector2(.018f,.53f);tr.anchorMax=new Vector2(.090f,.59f);tr.offsetMin=tr.offsetMax=Vector2.zero;site.logOpen=tab;
        var p=Sheet(c,1500,660);Fixed(Line(p,"PAPERS",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-500,288,440,48);site.logClose=Press(p,"CLOSE",660,286,140,56,new Color(.17f,.22f,.26f));var papers=new List<CrypticSite.Paper>();RectTransform Slot(string id,string name,float x,float y,float w,float h){var r=Fixed(Card(p,name,Vector2.zero,Vector2.one,Color.clear),x,y,w,h);papers.Add(new CrypticSite.Paper{stageId=id,page=r.gameObject});return r;}
        var ids=new[]{"",CrypticSite.Cache,CrypticSite.Cache,CrypticSite.Message,CrypticSite.Register};for(int i=0;i<5;i++)PageCard(Slot(ids[i],"Page "+(i+1),-592+i*296,96,284,242),i+1,284/600f);
        {var box=Slot("","What was said",0,-190,1440,220);box.GetComponent<Image>().color=new Color(.09f,.13f,.165f,1);}
        void Talk2(string id,string words,float y){var box=Slot(id,"Said / "+id,0,y,1400,50);var l=Line(box,words,Vector2.zero,Vector2.one,26,new Color(.92f,.93f,.90f));named.Add(l);}Talk2("","Seal reference: 6184, a triangle, three notches.",-118);Talk2(CrypticSite.Cache,"GUARD (radio): Shut the yard. Check every lane.",-166);Talk2(CrypticSite.Jetty,"KENJI (radio): The pickup is gone. They knew.",-214);Talk2(CrypticSite.Gate,"TAJI: Six beds. I was the one who got out. Go. Get it out.",-262);
        site.log=c;site.logPanel=p.gameObject;site.papers=papers.ToArray();p.gameObject.SetActive(false);c.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    const string Punch="Assets/CampaignRedesign/VeiledSurge/AS_AB_T_TriplePunch.fbx",Struck="Assets/CampaignRedesign/VeiledSurge/AS_AB_T_TriplePunch_React.fbx",Falls="Assets/Model/Humanoid/Y Bot@Falling Back Death.fbx",Sits=Cinematics+"Sitting Idle.fbx";
    const float Ride=19,RideFrom=-61.4f,RideTo=-31.4f;
    // A way with corners, walked at an even pace between them.
    static AnimationCurve Way(params (float t,float v)[] k){var c=new AnimationCurve();for(int i=0;i<k.Length;i++){float Slope(int a,int b)=>(k[b].v-k[a].v)/Mathf.Max(.001f,k[b].t-k[a].t);c.AddKey(new Keyframe(k[i].t,k[i].v,i>0?Slope(i-1,i):0,i<k.Length-1?Slope(i,i+1):0));}return c;}
    // A motion that is played once and then held.
    static void Once(PlayableDirector d,Animator actor,params (string path,double start,double length)[] motions){Motion(d,actor,motions);foreach(var c in ((TimelineAsset)d.playableAsset).GetOutputTracks().OfType<AnimationTrack>().Last().GetClips())((AnimationPlayableAsset)c.asset).loop=AnimationPlayableAsset.LoopMode.Off;}
    // Six knots in a cord, one for each of them. It is shown three times: when she gives it, when she dies, and on the bridge.
    static void Cord(RectTransform box,string words)
    {
        var cord=Made("Cord with six knots","1",512,true,(u,w)=>{float mid=.5f+.07f*Mathf.Sin(u*7.2f)+.03f*Mathf.Sin(u*17+1),off=Mathf.Abs(w-mid);float half=.016f;for(int i=0;i<6;i++){float q=(u-(.15f+i*.14f))/.030f;half=Mathf.Max(half,.052f*Mathf.Sqrt(Mathf.Max(0,1-q*q)));}float twist=.5f+.5f*Mathf.Sin((u*2.2f+(w-mid)*3)*95);var c=Color.Lerp(new Color(.42f,.12f,.09f),new Color(.78f,.30f,.18f),twist*.7f+.3f*Mathf.Clamp01((w-mid)/half*.5f+.5f));c.a=Mathf.Clamp01((half-off)/.006f)*Mathf.Clamp01((u-.03f)/.01f)*Mathf.Clamp01((.97f-u)/.01f);return c;});
        box.GetComponent<Image>().color=new Color(.12f,.10f,.09f,.92f);Picture(box,"Cord",cord,new Vector2(.02f,.14f),new Vector2(.98f,1));Line(box,words,new Vector2(.04f,.05f),new Vector2(.96f,.24f),24,new Color(1,.80f,.45f),TextAlignmentOptions.Center);
    }
    static void BuildOpening(Transform root,MissionCinematicController cine,CrypticSite site)
    {
        const double rest=Ride;var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("CrypticOpening",rest+5.2);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        // The two of them in the canoe, face to face; the canoe itself is moved by the site script, at the same speed.
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;Vector3 P(float x,float off)=>new Vector3(x+off,Sea,16);var hero=Actor("ahmed",actors,P(RideFrom,-1.3f),90);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Idle,0,rest+5.2));
        cine.actorStaging=new[]{Place(hero,P(RideFrom,-1.3f),P(RideTo,-1.3f),0,Ride,90,Sea+.02f)};var she=Actor("taji",actors,P(RideFrom,1.5f),270);she.name="Taji";var other=Actor("yaaz",actors,P(RideFrom,1.5f),270);other.name="Source";foreach(var q in new[]{she,other}){Motion(d,q,(Sits,0,rest+5.2));cine.actorStaging=cine.actorStaging.Append(Place(q,P(RideFrom,1.5f),P(RideTo,1.5f),0,Ride,270,Sea+.02f)).ToArray();}other.gameObject.SetActive(false);site.friends=new[]{she};site.standIns=new[]{other};
        float At(double t)=>Mathf.Lerp(RideFrom,RideTo,(float)t/Ride);var rides=new List<CinemachineVirtualCamera>();
        void Ride2(string name,string clip,double from,double to,Vector3 eye,Vector3 look,float fov){var s=Shot(d,name,new Vector3(At(from),Sea,16)+eye,new Vector3(At(from),Sea,16)+look,from,to-from,fov);Dolly(d,s,clip,new Vector3(At(to),Sea,16)+eye,from,to-from,true);rides.Add(s);}
        Ride2("01 / Two in a canoe","CrypticCanoeShot",0,6.3,new Vector3(3.2f,3.1f,-7.2f),new Vector3(.1f,1.2f,0),40);Ride2("01 / Taji","CrypticFriendShot",6.3,8.7,new Vector3(-2.6f,2.9f,-1.7f),new Vector3(1.5f,1.75f,0),36);Ride2("01 / Six knots","CrypticKnotShot",8.7,12.6,new Vector3(-1.6f,2.6f,-2.2f),new Vector3(1.5f,1.7f,.1f),32);Ride2("01 / The answer","CrypticAnswerShot",12.6,15.1,new Vector3(2.7f,2.8f,-1.9f),new Vector3(-1.3f,1.75f,0),36);Ride2("01 / The promise","CrypticPromiseShot",15.1,rest,new Vector3(-2.6f,2.8f,-1.6f),new Vector3(1.5f,1.75f,0),32);
        var wide=Shot(d,"02 / The yard",new Vector3(-34,8.5f,-16),new Vector3(38,3,42),rest,2.6f,50);var mark=Shot(d,"03 / The mark",new Vector3(-20,3.2f,45),new Vector3(-8.6f,3.1f,56.6f),rest+2.6,2.6f,46);cine.shots=rides.Append(wide).Append(mark).ToArray();cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=1.6f;
        Dolly(d,wide,"CrypticYardShot",new Vector3(-31,9.4f,-15),rest,2.6f,true);Dolly(d,mark,"CrypticMarkShot",new Vector3(-18.6f,3.2f,46.4f),rest+2.6,2.6f,true);
        // Two spaces after the name: somebody else than the player speaks.
        Say(d,words,(.9,3.4,"TAJI:  Nineteen days in that box. Rook sang, so we could sleep."),(4.6,1.5,"AHMED: Was he any good?"),(6.5,2.1,"TAJI:  Terrible. We never let him stop."),(9,3.5,"TAJI:  I tied a knot for each of us. Six. Keep it for me."),(12.8,2.1,"AHMED: Give it to him yourself."),(15.3,3.5,"TAJI:  Then come back to the small gate. I\u2019ll hold it open."));
        var gift=Card(cine.overlay.transform,"The cord",new Vector2(.62f,.58f),new Vector2(.93f,.82f),Color.clear,4);Cord(gift,"SIX KNOTS");Between(d,gift.gameObject,9.4,3.1);
        var box=Card(cine.overlay.transform,"Message",new Vector2(.19f,.64f),new Vector2(.19f,.64f),Color.clear,4);box.GetComponent<Image>().enabled=false;box.sizeDelta=new Vector2(430,367);PageCard(box,1,430/600f);Between(d,box.gameObject,rest+.2,4.8);
        site.canoeFrom=RideFrom;site.canoeTo=RideTo;site.canoeLands=Ride;cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,CrypticSite site,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,Vector3 at,float yaw,out TMP_Text words,params (string,double,double)[] moves)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.allowPatrols=true;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
            var hero=Actor("ahmed",s.actors.transform,at,yaw);hero.name="Ahmed";s.playerActor=hero;Motion(s.director,hero,moves);s.actorStaging=new[]{Still(hero,at,yaw,Seen(at))};return s;
        }
        void Fill(MissionClosingSequence s,Vector3 at,Color color,float power,float range){var l=Lamp("Fill light / only in this scene",at,color,power,range);l.transform.SetParent(s.actors.transform,true);}
        void Lay(MissionClosingSequence s,int page,Vector2 at,float high,float turn,double start,double length){var box=Insert(s,"Page "+page,at,at,null,start,length);Object.DestroyImmediate(box.GetComponent<Image>());box.sizeDelta=new Vector2(high*600/512,high);box.localRotation=Quaternion.Euler(0,0,turn);PageCard(box,page,high/512);}
        // 2, 3 and 4 in one piece: the seal, the cache, the search. Skip goes from one to the next.
        var inside=new Vector3(45.3f,0,92);var cache=Scene("CrypticCache",CrypticSite.Cache,21,new Vector3(57.9f,0,92),270,out var text,(Stand,0,21));cache.parts=new[]{5f,15};cache.playerActor.transform.localPosition+=Vector3.zero;cache.actorStaging=new[]{Place(cache.playerActor,new Vector3(57.9f,0,92),inside,4.99f,5,270,.17f)};var d=cache.director;
        var a=Shot(d,"02 / The real seal",new Vector3(65.4f,3.5f,86.6f),new Vector3(55.4f,2.7f,92.8f),0,5,48);var b=Shot(d,"03 / The cache",new Vector3(50.9f,3.9f,93.7f),new Vector3(43.6f,2.0f,91.5f),5,10,56);var c=Shot(d,"04 / The search",new Vector3(33.6f,3.1f,88.4f),new Vector3(25.4f,2.1f,102),15,6,50);cache.cameras=new[]{a,b,c};Dolly(d,a,"CrypticSealShot",new Vector3(64.2f,3.4f,87.4f),0,5,true);Dolly(d,b,"CrypticCacheShot",new Vector3(49.9f,3.7f,93.5f),5,10,true);Dolly(d,c,"CrypticSearchShot",new Vector3(32.6f,3.0f,89.4f),15,6,true);Fill(cache,new Vector3(49.4f,4.9f,92),new Color(1,.90f,.74f),11,11);
        {var pair=Insert(cache,"Two seals",new Vector2(.05f,.52f),new Vector2(.33f,.90f),null,.3,4.2);pair.GetComponent<Image>().color=new Color(.12f,.15f,.15f,.95f);foreach(var (x,words) in new[]{(.27f,"REFERENCE"),(.73f,"CONTAINER 3")}){SealImage(pair,SealPicture("Triangle",3),new Vector2(x,.56f),190,"6184",38,out _);Line(pair,words,new Vector2(x-.24f,.04f),new Vector2(x+.24f,.18f),22,new Color(1,.80f,.30f),TextAlignmentOptions.Center);}}
        Lay(cache,2,new Vector2(.19f,.62f),360,4,6,8.6);Lay(cache,3,new Vector2(.80f,.60f),330,-4,8.6,6);Say(d,text,(10.8,3.6,"AHMED: This is enough to name them."),(16.2,4.2,"GUARD (radio): Shut the yard. Check every lane."));cache.guards=guards;cache.keepClear=new Bounds(new Vector3(44,0,94),new Vector3(50,20,20));site.cacheScene=cache;
        for(int i=0;i<3;i++){var at=new Vector3(24.2f+i*1.9f,0,105.6f+i*1.5f);var man=Soldier(i,cache.actors.transform,at,180+(i-1)*6);float pace=Pace(man,March);Motion(d,man,(March,15,6));var end0=at+Quaternion.Euler(0,180+(i-1)*6,0)*Vector3.forward*pace*5;cache.actorStaging=cache.actorStaging.Append(Place(man,at,end0,16,21,180+(i-1)*6,0)).ToArray();Between(d,man.gameObject,15,6);}
        // 5. Nobody is coming.
        var jetty=Scene("CrypticJetty",CrypticSite.Jetty,10,new Vector3(44,0,-52.8f),172,out text,(Stand,0,10));d=jetty.director;a=Shot(d,"05 / The empty jetty",new Vector3(40.2f,2.9f,-44.6f),new Vector3(48,2.0f,-64),0,6.2f,52);b=Shot(d,"05 / They knew",new Vector3(46.4f,2.9f,-56.4f),new Vector3(44,2.45f,-52.8f),6.2f,3.8f,42);jetty.cameras=new[]{a,b};Dolly(d,a,"CrypticJettyShot",new Vector3(40.6f,2.8f,-46),0,6.2f,true);Say(d,text,(3.2,3.6,"KENJI (radio): The pickup is gone. They knew."));jetty.guards=guards;site.jettyScene=jetty;
        // 6. Taji holds the gate, shuts it, and does not get away. The blows are seen from behind her; the fall is seen only in the player's face.
        const double hold=33.5;var gate=Scene("CrypticTaji",CrypticSite.Gate,hold,new Vector3(148,0,65.2f),94,out text,(Walk,0,3.7),(Stand,3.7,13.1),(Sprint,16.8,1),(Stand,17.8,hold-17.8));d=gate.director;gate.parts=new[]{13f};float go=Pace(gate.playerActor,Walk)*3.2f;var mine=Place(gate.playerActor,new Vector3(156.4f-go,0,65.2f),new Vector3(156.4f,0,65.2f),.3f,3.5f,94,0);mine.xPosition=Way((0,156.4f-go),(.3f,156.4f-go),(3.5f,156.4f),(16.8f,156.4f),(17.8f,153.9f));mine.zPosition=Way((0,65.2f),(16.8f,65.2f),(17.8f,66.75f));gate.actorStaging=new[]{mine};
        a=Shot(d,"06 / The small gate",new Vector3(161.2f,3.2f,60.4f),new Vector3(152.8f,2.1f,66.2f),0,6,48);b=Shot(d,"06 / Between them",new Vector3(158.9f,3.3f,63.5f),new Vector3(151,2.35f,66.7f),6,7,40);c=Shot(d,"06 / They come",new Vector3(158.6f,3.4f,64.0f),new Vector3(147,1.9f,66.4f),13,4,44);
        var beat=Shot(d,"06 / Through her",new Vector3(145.7f,3.0f,61.2f),new Vector3(151.2f,1.9f,66.4f),17,5.2f,42);var face=Shot(d,"06 / Nothing to do",new Vector3(151.7f,2.9f,66.5f),new Vector3(153.9f,2.55f,66.7f),22.2f,3.6f,44);var still=Shot(d,"06 / Six",new Vector3(155.3f,1.9f,64.0f),new Vector3(151.0f,.6f,66.5f),25.8f,(float)hold-25.8f,42);
        gate.cameras=new[]{a,b,c,beat,face,still};Dolly(d,a,"CrypticGateShot",new Vector3(160.4f,3.15f,61),0,6,true);Dolly(d,b,"CrypticTajiShot",new Vector3(158.5f,3.25f,63.8f),6,7,true);Dolly(d,c,"CrypticComeShot",new Vector3(157.6f,3.2f,64.4f),13,4,true);Dolly(d,beat,"CrypticBeatShot",new Vector3(146.5f,2.7f,62.0f),17,5.2f,true);Dolly(d,face,"CrypticFaceShot",new Vector3(152.0f,2.85f,66.48f),22.2f,3.6f,true);Dolly(d,still,"CrypticStillShot",new Vector3(154.7f,1.65f,64.4f),25.8f,hold-25.8,true);
        var she=new Vector3(150.9f,0,66.5f);var taji=Actor("taji",gate.actors.transform,she,104);taji.name="Taji";var other=Actor("yaaz",gate.actors.transform,she,104);other.name="Source";
        foreach(var q in new[]{taji,other}){Once(d,q,(Stand,0,17.2),(Struck,17.2,1.25),(Struck,18.45,1.25),(Struck,19.7,1.25),(Struck,20.95,1.25),(Falls,22.2,hold-22.2));var w=Still(q,she,104,0);w.yaw=Way((0,104),(13.3f,104),(14.1f,266));w.xPosition=Way((0,150.9f),(13.4f,150.9f),(14.1f,150.3f));gate.actorStaging=gate.actorStaging.Append(w).ToArray();}other.gameObject.SetActive(false);site.friends=site.friends.Append(taji).ToArray();site.standIns=site.standIns.Append(other).ToArray();
        // Three run in; two strike in turn, the third keeps watch. Then they walk away and leave her there.
        foreach(var (i,from,at,turn,first) in new[]{(0,new Vector3(137.5f,0,66.2f),new Vector3(148.55f,0,66.35f),86f,17.2),(1,new Vector3(136,0,62.4f),new Vector3(149.3f,0,64.9f),38f,19.7),(2,new Vector3(134.5f,0,69),new Vector3(146.6f,0,69),112f,99.0)})
        {
            var man=Soldier(i,gate.actors.transform,from,90);if(i<2)Object.DestroyImmediate(man.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Rifle").gameObject);float run=i==2?16.6f:16.2f+.3f*i,away=26.6f+.5f*i;
            if(i<2)Motion(d,man,(Sprint,13,run-13),(Stand,run,first-run),(Punch,first,1.25),(Punch,first+1.25,1.25),(Stand,first+2.5,2.6-i*2.5),(Punch,22.3,1.25),(Stand,23.55,away-23.55),(Walk,away,hold-away));else Motion(d,man,(Sprint,13,run-13),(Stand,run,away-run),(March,away,hold-away));
            var w=Place(man,from,at,13,run,90,0);float far=at.x-.95f*(float)(hold-away);w.xPosition=Way((13,from.x),(run,at.x),(away,at.x),((float)hold,far));w.zPosition=Way((13,from.z),(run,at.z),(away,at.z),((float)hold,at.z-1.2f));w.yaw=Way((13,90),(run-.3f,90),(run,turn),(away,turn),(away+.5f,266));gate.actorStaging=gate.actorStaging.Append(w).ToArray();Between(d,man.gameObject,13,hold-13);
        }
        Say(d,text,(4.4,3.4,"TAJI:  Six beds. I was the one who got out."),(9.9,2.4,"TAJI:  Go. Get it out."),(13.3,1.6,"GUARD: There! At the gate!"),(15.1,2,"TAJI:  You don\u2019t get past me."),(22.5,1.6,"AHMED: No!"),(27,3.6,"TAJI:  Tell Rook\u2026 I kept count."));{var six=Insert(gate,"The cord",new Vector2(.03f,.60f),new Vector2(.25f,.80f),null,28.4,4.8);Cord(six,"SIX KNOTS");}
        site.blows=new[]{17.75f,18.05f,19.0f,19.3f,20.25f,20.55f,21.5f,21.8f,22.85f,23.15f};site.grief=22.2f;gate.guards=guards;gate.keepClear=new Bounds(new Vector3(146,0,66),new Vector3(44,20,30));site.gateScene=gate;
        // 7. The long bridge. After the call nobody says anything.
        var end=Scene("CrypticBridge","",12,ExitAt,0,out text,(Stand,0,12));d=end.director;a=Shot(d,"07 / Over the bridge",new Vector3(92,BridgeY+6.6f,BridgeZ-21),new Vector3(66,BridgeY+1.4f,BridgeZ+4),0,12,46);end.cameras=new[]{a};Dolly(d,a,"CrypticBridgeShot",new Vector3(126,BridgeY+8.4f,BridgeZ-24),0,12,true);Say(d,text,(4.2,4.4,"GUARD (radio): One woman, at the small gate. She’s dead."));{var six=Insert(end,"The cord",new Vector2(.62f,.58f),new Vector2(.93f,.82f),null,7.4,4.2);Cord(six,"KEEP IT FOR ME");}end.guards=guards;
        flow.interludes=new[]{cache,jetty,gate};flow.closing=end;foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
