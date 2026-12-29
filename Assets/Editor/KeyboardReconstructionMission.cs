using System;
using System.Collections;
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

// Guards, objectives, the station and the seven cutscenes, plus the tests that play them.
public static partial class KeyboardReconstruction
{
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("G1 scar by the tail",L(46,47.4f,60,50,72,53.4f),8),("G2 path from the start",L(38,44,36,33,30.6f,27),8),("G3 north-west glade",L(64,82,70,88,80,83),7),("G4 west bank",L(78,48,88,46,86,38),7),
        ("G5 east door",L(129.4f,58,131,53,136,50),8),("G6 between the desks",L(128,37.6f,137,38,145,38),10),("G7 east side of the camp",L(146,34.6f,152,35.4f,154,39),8),("G8 cockpit",L(152,44,152,53,150,58),8),
        ("G9 north glade",L(122,76,130,76.6f,140,79.6f),8),("G10 truck",L(172,80.6f,184,80.6f,189,75),8),("G11 scar",L(134,52,142,54,148,52),8)};
    static KeyboardStation.Shift[] shifts;static KeyboardStation.Shift inspector,first;
    static NPCController[] Patrols()
    {
        Require(crew.Count==11,"Eleven guards");var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<11;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent G"+(i+1);g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,Posts[i].pause);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.viewRadius=9;f.viewAngle=80;f.sightHeight=1.6f;
            // Look along the way back, then to one side, before walking on.
            foreach(int s in new[]{0,Posts[i].route.Length-1}){var d=ws[s==0?1:s-1].transform.position-ws[s].transform.position;float y=Quaternion.LookRotation(new Vector3(d.x,0,d.z)).eulerAngles.y;looks.Add(new GuardLookouts.Look{stop=ws[s],yaw=new[]{y+150,y+40},hold=new[]{4f,3f}});}
        }
        KeyboardStation.Shift Send(int g,Vector3[] way,float pause,Vector3[] post){var home=post==null?crew[g].waypoints:Beat("Beside the generator / G"+(g+1),post,group,8);return new KeyboardStation.Shift{guard=crew[g],way=Route("Search at the generator / G"+(g+1),way,group,pause),post=home};}
        shifts=new[]{Send(4,L(155.4f,34),25,null),Send(5,L(149.4f,36),25,null),Send(6,L(155.6f,28.4f),25,L(155.6f,33.6f,155,28.4f))};
        var visit=Route("Inspection / G11",L(138,54,125.4f,57,108.5f,57,92,57,80,56.6f),group,0);visit[0].idleDuration=3;visit[2].idleDuration=22;looks.Add(new GuardLookouts.Look{stop=visit[2],yaw=new[]{180f,250f,110f},hold=new[]{12f,5f,5f}});inspector=new KeyboardStation.Shift{guard=crew[10],way=visit,post=Beat("West bank / G11",L(77.6f,66,78,75),group,8)};
        var wait=Route("Waits at first / G2",L(38,44),group,20);looks.Add(new GuardLookouts.Look{stop=wait[0],yaw=new[]{90f},hold=new[]{20f}});first=new KeyboardStation.Shift{guard=crew[1],post=crew[1].waypoints};crew[1].waypoints=wait;crew[1].transform.rotation=Quaternion.Euler(0,90,0);
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);}
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Bring the power back to a crashed records plane, read its archive, and keep a copy.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var q in All<DialogueManager>()){q.enabled=false;q.dialogueOnEnd=new UnityEvent();q.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var q in All<PlayableDirector>()){q.playOnAwake=false;q.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="KEYBOARD KAMIKAZE 1";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        var foot=Point("Foot of the back ramp",Foot);var gen=Point("Generator",GeneratorUse);var term=Point("Records terminal",new Vector3(TerminalUse.x,Deck,TerminalUse.z));var data=Point("Second dataset",DataUse);var stones=Point("North stones",new Vector3(97,0,83));
        // Steps that the station completes itself hang above the player: nobody can stand on them.
        Transform Above(Transform t){var u=Group(t.name+" / station decides",root);u.position=t.position+Vector3.up*7;return u;}var genStep=Above(gen);var termStep=Above(term);stones=Above(stones);
        flow.stages=new[]{
            Stage(KeyboardStation.Edge,true,foot,null,4,Objective("01 / Reach the station","01 / Reach the station\nFollow the scar to the back of the plane.")),
            Stage(KeyboardStation.Power,true,gen,"START GENERATOR",3,Objective("02 / Restore the power","02 / Restore the power\nThe terminal has no power. Find the generator."),KeyboardStation.Edge),
            Stage(KeyboardStation.Lit,true,genStep,null,.01f,Objective("02b / Start the generator","02 / Restore the power\nStay by the generator until it starts."),KeyboardStation.Power),
            Stage(KeyboardStation.Terminal,true,term,null,3,Objective("03 / Reach the terminal","03 / Reach the terminal\nGuards are coming. Get back to the plane."),KeyboardStation.Lit),
            Stage(KeyboardStation.Open,true,term,"OPEN ARCHIVE",3,Objective("04 / Open the archive","04 / Open the archive\nUse the terminal in the plane."),KeyboardStation.Terminal),
            Stage(KeyboardStation.Copy,true,termStep,null,.01f,Objective("04b / Keep a copy","04 / Read the archive\nRead to the last page, then keep a copy."),KeyboardStation.Open),
            Stage(KeyboardStation.Sent,true,termStep,null,.01f,Objective("04c / Send the report","04 / Send the report\nSend it to the Commander."),KeyboardStation.Copy),
            Stage(KeyboardStation.Wait,true,termStep,null,.01f,Objective("05 / Wait out the inspection","05 / Wait out the inspection\nStay out of sight until he leaves."),KeyboardStation.Sent),
            Stage(KeyboardStation.Data,false,data,"READ DATASET",3,Objective("Optional / second dataset","Optional: read the second dataset in the north glade."),KeyboardStation.Lit),
            Stage(KeyboardStation.North,false,stones,null,.01f,Objective("Mastery / north stones","You crossed the river below the waterfall."),KeyboardStation.Edge)};
        var gate=Group("Extraction / the road",root);gate.position=Exit+Vector3.up*.8f;var box=gate.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(6,3,8);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.position=Exit+Vector3.up*.1f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("KeyboardExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;Words("EXTRACT",beacon,Exit+Vector3.up*2.8f,Quaternion.Euler(40,0,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("06 / Exit","06 / Leave by the road\nPast the cockpit, or through the north glade.");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();
        var st=root.gameObject.AddComponent<KeyboardStation>();st.flow=flow;st.lookouts=lookouts;st.searchers=shifts;st.inspection=inspector;st.firstGuard=first;st.terminalScreen=terminalText;st.river=riverFlow;st.fall=fallFlow;st.plane=new Bounds(new Vector3(103,3,57),new Vector3(43,12,12));st.door=new Vector3(125,0,57);st.northStones=new Bounds(new Vector3(97,1,83),new Vector3(9,8,8));
        GameObject Bundle(string name,List<GameObject> parts){var g=Group(name,world);foreach(var p in parts)p.transform.SetParent(g,true);return g.gameObject;}
        st.lit=new[]{Bundle("Power / camp lamps on",lampLit),Bundle("Power / camp screens on",campLit),Bundle("Power / plane on",planeLit)};st.dark=new[]{Bundle("Power / camp lamps off",lampDark),Bundle("Power / camp screens off",campDark),Bundle("Power / plane off",planeDark)};
        st.pages=new[]{"RECORD 0417\nWRITTEN 21:04, SWITCH: HOLD ALL SIX.\nSENT 21:10: MOVE FIVE FROM LARYNX.","CHANGED AT DESK: DIAL.\nWARNING SENT LATER, SAME DESK.","APPROVED BY:\nNAME WITHHELD.","OPERATION VISIONS.\nFIELD UNIT 4.\nSTATUS: ERASED."};
        st.engine=Noise(root,"Generator sound","electric-noise-72954.mp3",.5f,20);st.engine.transform.position=Generator;st.engine.loop=true;st.powerUp=Noise(root,"Power up sound","electricity-sound-6066.mp3",.5f,0);st.radio=Noise(root,"Guard radio","short-circuit-154595.mp3",.3f,0);
        st.messages=Overlay("Station messages",root,out var said,null);st.messageLabel=said;st.messages.sortingOrder=65;var mp=(RectTransform)said.transform.parent;mp.anchorMin=new Vector2(.28f,.70f);mp.anchorMax=new Vector2(.72f,.80f);said.fontSize=24;foreach(var g in st.messages.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;st.messages.gameObject.SetActive(false);
        BuildOpening(root,cine);BuildInterludes(root,flow,st,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=KeyboardStation.Sent;save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();st.checkpoint=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=9;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=KeyboardStation.Copy,text="RECORD 0417, SWITCH: HOLD ALL SIX. SENT: MOVE FIVE FROM LARYNX.\nCHANGED AT DESK: DIAL. WARNING SENT LATER, SAME DESK.\n<color=#FFD98A>The unknown voice on the radio was DIAL.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=KeyboardStation.Sent,text="APPROVED BY: NAME WITHHELD.\nOPERATION VISIONS. FIELD UNIT 4. STATUS: ERASED.\n<color=#FFD98A>The report is sent. The copy stays with you.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=KeyboardStation.Data,text="SECOND DATASET\n<color=#FFD98A>“VISIONS, SITE PICTURES: 4 FILES. DELETED.”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.67f,.19f);label.fontSize=21;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;var cut=root.gameObject.AddComponent<MissionOccluders>();cut.flow=flow;cut.player=player.transform;cut.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=KeyboardStation.Data;mastery.routeId=KeyboardStation.North;mastery.timeTargetSeconds=840;mastery.optionalIntelLabel="Both datasets";mastery.routeLabel="North stones";mastery.timeTargetLabel="Under 14:00";
        mastery.narrativeHandoff="The archive names Dial, and an operation called VISIONS that somebody erased.";mastery.completionObjective="The archive was read and a copy was kept.\nKAIRO, about the order for no copies: “That’s why.”";manager.missionMastery=mastery;
        foreach(var (n,at,size) in new[]{("Path in",new Vector3(8,0,26),new Vector2(24,14)),("Broken tail",new Vector3(37,0,62),new Vector2(24,14)),("Engine",EngineAt,new Vector2(20,14)),("Plane",new Vector3(103,0,57),new Vector2(42,12)),("Records camp",new Vector3(140,0,37),new Vector2(34,22)),("Generator",Generator,new Vector2(10,10)),("North glade",new Vector3(127,0,78),new Vector2(28,14)),("South stones",new Vector3(109,0,31),new Vector2(20,8)),("North stones",new Vector3(97,0,83),new Vector2(20,8)),("Cockpit",new Vector3(161,0,51),new Vector2(14,12)),("Truck",new Vector3(176,0,71),new Vector2(20,14)),("Road",Exit,new Vector2(12,12))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,ids,required) in new[]{(foot,new[]{KeyboardStation.Edge},true),(gen,new[]{KeyboardStation.Power,KeyboardStation.Lit},true),(term,new[]{KeyboardStation.Terminal,KeyboardStation.Open,KeyboardStation.Copy,KeyboardStation.Sent},true),(data,new[]{KeyboardStation.Data},false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,ids,false,required,glow);CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,v) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=v;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("KeyboardOpening",18);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;var hero=Actor("ahmed",actors,Start,90);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Sprint,0,16.6),(Idle,16.6,1.4));cine.actorStaging=new[]{Place(hero,new Vector3(-30,0,24),Start,10.4f,16.6f,90,.07f)};
        var wide=Shot(d,"01 / The crash site",new Vector3(52,34,2),new Vector3(100,2,62),0,10,50);var run=Shot(d,"02 / Through the trees",new Vector3(-13,3.4f,17.6f),new Vector3(-6,1.6f,24),10,8,44);cine.shots=new[]{wide,run};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;
        Dolly(d,wide,"KeyboardWideShot",new Vector3(70,25,17),0,10,true);Dolly(d,run,"KeyboardRunShot",new Vector3(-3,3.2f,18),10,8);
        cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    // A page or a picture laid over a cutscene for a few seconds.
    static RectTransform Insert(MissionClosingSequence s,string name,Vector2 min,Vector2 max,string text,double start,double length)
    {
        var p=new GameObject(name,typeof(RectTransform),typeof(Image));p.transform.SetParent(s.overlay.transform,false);var r=(RectTransform)p.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var back=p.GetComponent<Image>();back.color=new Color(.03f,.12f,.15f,.95f);back.raycastTarget=false;
        if(text!=null){var c=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));c.transform.SetParent(p.transform,false);var l=c.GetComponent<TMP_Text>();l.font=font;l.fontSize=36;l.text=text;l.color=new Color(.62f,.94f,1);l.alignment=TextAlignmentOptions.Center;l.raycastTarget=false;l.rectTransform.anchorMin=Vector2.zero;l.rectTransform.anchorMax=Vector2.one;l.rectTransform.offsetMin=new Vector2(20,12);l.rectTransform.offsetMax=new Vector2(-20,-12);}
        if(length>0)Between(s.director,p,start,length);return r;
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,KeyboardStation st,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();var labels=new List<TMP_Text>();
        MissionClosingSequence Scene(string name,string objective,double duration,Vector3 at,float yaw,string pose,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);labels.Add(words);s.overlay.gameObject.SetActive(false);s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
            var hero=Actor("ahmed",s.actors.transform,at,yaw);hero.name="Ahmed";s.playerActor=hero;Motion(s.director,hero,(pose,0,duration));s.actorStaging=new[]{Still(hero,at,yaw,at.y+.06f)};return s;
        }
        var no=Scene("KeyboardNoPower",KeyboardStation.Edge,8,Foot+new Vector3(-.6f,0,0),90,Idle,out _);var a=Shot(no.director,"03a / Through the plane",new Vector3(74.5f,4.4f,58.6f),new Vector3(100,2.2f,56.4f),0,4.6,46);var b=Shot(no.director,"03b / The dead screen",new Vector3(106,4.5f,58.6f),new Vector3(108.8f,3.5f,53.4f),4.6,3.4,40);no.cameras=new[]{a,b};Dolly(no.director,a,"KeyboardRampShot",new Vector3(77,4.2f,58),0,4.6,true);
        var lights=Scene("KeyboardLights",KeyboardStation.Lit,8,GeneratorUse,90,Idle,out var text);a=Shot(lights.director,"04a / The camp",new Vector3(139,15,16),new Vector3(141,.5f,38.6f),0,4.2,54);b=Shot(lights.director,"04b / The plane",new Vector3(117.6f,4.6f,59.4f),new Vector3(107.4f,3,54.4f),4.2,3.8,46);lights.cameras=new[]{a,b};Dolly(lights.director,a,"KeyboardCampShot",new Vector3(142,13,19),0,4.2,true);Say(lights.director,text,(3,4.4,"GUARD (RADIO): Who started the generator?"));
        var desk=new Vector3(TerminalUse.x,Deck,TerminalUse.z-.5f);var read=Scene("KeyboardRead",KeyboardStation.Open,8,desk,180,Cinematics+"Typing.fbx",out text);read.playerActor.name="Ahmed";
        a=Shot(read.director,"05a / At the terminal",new Vector3(112.2f,4.6f,58.6f),new Vector3(108.4f,3.2f,54.8f),0,5,44);b=Shot(read.director,"05b / The screen",new Vector3(109.7f,4.1f,55.2f),new Vector3(108.8f,3.75f,53.5f),5,3,42);read.cameras=new[]{a,b};Say(read.director,text,(1.4,5.6,"KAIRO (RADIO): Read the archive before you hand it over."));
        var copy=Scene("KeyboardCopy",KeyboardStation.Copy,14,desk,180,Stand,out text);a=Shot(copy.director,"06 / No copies",new Vector3(106.4f,4.3f,53.6f),new Vector3(108.7f,3.9f,55.9f),0,14,42);copy.cameras=new[]{a};Dolly(copy.director,a,"KeyboardCopyShot",new Vector3(106.8f,4.25f,54),0,14,true);Say(copy.director,text,(.6,2.8,"KAIRO: Keep one for yourself."),(5.4,3,"AHMED: He told me no copies."),(9.4,3.6,"KAIRO: That’s why."));
        // Kairo in a small picture: the project's own model, on the phone, in front of a plain wall.
        var booth=Group("Kairo on the line",copy.actors.transform);var stand=new Vector3(60,-90,0);var kairo=Actor("kairo",booth,stand,180);kairo.name="Kairo";Motion(copy.director,kairo,(Phone,0,14));Box("Wall",booth,stand+new Vector3(0,2,2.4f),new Vector3(9,8,.2f),Material("Booth wall",new Color(.16f,.22f,.25f),true)).isStatic=false;var key=Lamp("Booth light",stand+new Vector3(1.6f,3.6f,-2.6f),new Color(1,.9f,.75f),34,8);key.transform.SetParent(booth,true);
        string rtPath=Folder+"/Kairo picture.renderTexture";var rt=AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);if(rt==null){rt=new RenderTexture(360,420,24);AssetDatabase.CreateAsset(rt,rtPath);}var cam=Group("Picture camera",booth).gameObject.AddComponent<Camera>();cam.targetTexture=rt;cam.fieldOfView=30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.22f,.25f);cam.farClipPlane=12;cam.transform.position=stand+new Vector3(.5f,2.9f,-3.4f);cam.transform.LookAt(stand+new Vector3(0,2.6f,0));
        var frame=Insert(copy,"Kairo's picture",new Vector2(.75f,.30f),new Vector2(.95f,.72f),null,0,0);var raw=new GameObject("Picture",typeof(RectTransform),typeof(RawImage));raw.transform.SetParent(frame,false);var rr=(RectTransform)raw.transform;rr.anchorMin=new Vector2(.03f,.03f);rr.anchorMax=new Vector2(.97f,.97f);rr.offsetMin=rr.offsetMax=Vector2.zero;raw.GetComponent<RawImage>().texture=rt;raw.GetComponent<RawImage>().raycastTarget=false;st.kairoPicture=frame.gameObject;
        var end=Scene("KeyboardRoad","",10,new Vector3(200,0,80),72,Stand,out text);a=Shot(end.director,"07 / The road out",new Vector3(206.4f,3.6f,82.8f),new Vector3(199.4f,2.5f,79.4f),0,10,46);end.cameras=new[]{a};Dolly(end.director,a,"KeyboardRoadShot",new Vector3(205.4f,3.4f,82.4f),0,10,true);Say(end.director,text,(1.2,4,"AHMED: Visions. Somebody erased it."));Insert(end,"Last page",new Vector2(.54f,.36f),new Vector2(.94f,.72f),"OPERATION VISIONS\nFIELD UNIT 4\nSTATUS: ERASED",5.6,4.4);
        flow.interludes=new[]{no,lights,read,copy};flow.closing=end;st.lightsScene=lights;st.readScene=read;st.copyScene=copy;st.subtitles=labels.ToArray();foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }

    // ---- Play tests
    static (GameManager m,MissionFlowController f,KeyboardStation w,PlayerScript p,MissionCheckpoint c) Now(){var f=All<MissionFlowController>().Single();return (f.manager,f,f.GetComponent<KeyboardStation>(),f.player,f.GetComponent<MissionCheckpoint>());}
    static partial void RunMission(string command){if(command=="play")Begin("story",Story());else if(command=="patrol")Begin("patrol",PatrolTest());else if(command=="cuts")Begin("cuts",Cuts());else throw new ArgumentException(command);}
    static IEnumerator Scene(MissionClosingSequence s,string picture,float at){float end=Time.time+4;while(Time.time<end&&!s.IsPlaying)yield return null;Check(s.IsPlaying,"Cutscene plays: "+picture);while(s.IsPlaying&&s.director.time<at)yield return null;RuntimeCapture("play-"+picture);s.Skip();end=Time.time+6;while(Time.time<end&&!Now().f.CanAct&&!Now().m.MissionEnded)yield return null;yield return Wait(.3f);}
    static IEnumerator Use(MissionFlowController f,string id){float end=Time.time+8;while(Time.time<end&&f.State(id)!=ObjectiveState.Satisfied){f.TryInteract(id,Now().p);yield return null;}Check(f.State(id)==ObjectiveState.Satisfied,"Used: "+id);}
    static IEnumerator Story()
    {
        bool knew=StoryFacts.Knows(StoryFacts.PrivateCopy);StoryFacts.Forget(StoryFacts.PrivateCopy);
        yield return Fresh();var (m,f,w,p,c)=Now();RuntimeCapture("play-start");Check(w.LightSteps==0,"No power at first");
        yield return WalkUntil(p,Foot,()=>f.State(KeyboardStation.Edge)==ObjectiveState.Satisfied,"The path leads to the back ramp");yield return Scene(f.interludes[0],"no-power",3);
        yield return Warp(p,new Vector3(92,0,33));yield return WalkUntil(p,new Vector3(126,0,31),()=>p.transform.position.x>123,"The south stones carry the player over");yield return Warp(p,GeneratorUse);yield return Use(f,KeyboardStation.Power);yield return Wait(1);RuntimeCapture("play-generator");
        float t=Time.time+20;while(Time.time<t&&f.State(KeyboardStation.Lit)!=ObjectiveState.Satisfied)yield return null;Check(w.Starts==1&&f.State(KeyboardStation.Lit)==ObjectiveState.Satisfied,"Three seconds of holding, then it catches, once");yield return Scene(w.lightsScene,"lights",5.4f);Check(w.LightSteps==3,"Three light steps");
        yield return Warp(p,new Vector3(128,0,57));RuntimeCapture("play-east-door");yield return WalkUntil(p,new Vector3(TerminalUse.x,Deck,TerminalUse.z),()=>f.State(KeyboardStation.Terminal)==ObjectiveState.Satisfied,"Through the east door to the terminal");t=Time.time+24;while(Time.time<t&&!w.TerminalReady)yield return null;Check(w.TerminalReady,"The terminal has started");yield return Use(f,KeyboardStation.Open);yield return Scene(w.readScene,"read",3);
        Check(w.ScreenOpen,"The archive is open");RuntimeCapture("play-archive");w.PressSend();yield return Wait(.3f);Check(f.State(KeyboardStation.Sent)!=ObjectiveState.Satisfied,"Send does nothing before the copy");for(int i=0;i<3;i++)w.Turn(1);yield return null;w.HoldCopy(true);t=Time.time+6;while(Time.time<t&&f.State(KeyboardStation.Copy)!=ObjectiveState.Satisfied)yield return null;Check(f.State(KeyboardStation.Copy)==ObjectiveState.Satisfied,"The copy is kept");yield return Scene(w.copyScene,"copy",10);Check(StoryFacts.Knows(StoryFacts.PrivateCopy),"The copy is stored as a story fact");
        w.PressSend();yield return Wait(1);Check(c.Saved,"Checkpoint after the report");
        m.TryFailMission("Test");t=Time.realtimeSinceStartup+12;while(Time.realtimeSinceStartup<t&&c.ContinueButton==null)yield return null;Check(c.ContinueButton!=null,"Continue is offered");yield return Wait(.5f);var old=f;c.ContinueButton.onClick.Invoke();t=Time.realtimeSinceStartup+20;while(Time.realtimeSinceStartup<t&&(old!=null||All<MissionFlowController>().Length==0))yield return null;yield return Wait(1.5f);(m,f,w,p,c)=Now();
        Check(c.Resumed&&w.LightSteps==3&&f.State(KeyboardStation.Sent)==ObjectiveState.Satisfied&&StoryFacts.Knows(StoryFacts.PrivateCopy),"A retry returns the power, the report and the copy");
        foreach(var g in All<NPCController>()){var v=g.GetComponent<FieldOfView>();if(v!=null)v.enabled=false;}w.lookouts.enabled=true;yield return Warp(p,new Vector3(110,Deck,60.6f));Time.timeScale=3;t=Time.time+120;bool pictured=false;while(Time.time<t&&f.State(KeyboardStation.Wait)!=ObjectiveState.Satisfied){foreach(var g in All<NPCController>())g.GetComponent<FieldOfView>().enabled=false;if(w.EnteredAt>0&&Time.time>w.EnteredAt+14&&!pictured){pictured=true;Time.timeScale=1;RuntimeCapture("play-inspection");Time.timeScale=3;}yield return null;}Time.timeScale=1;
        Check(f.State(KeyboardStation.Wait)==ObjectiveState.Satisfied&&w.LeftAt>0,"G11 walks through and leaves to the west");Check(w.EnteredAt-w.WarnedAt>=6,"He is heard "+(w.EnteredAt-w.WarnedAt).ToString("F1")+" s before he enters");validation.AppendLine("INFO: inspection "+(w.LeftAt-w.WarnedAt).ToString("F0")+" s");SuspendGuards();
        yield return Warp(p,DataUse);yield return Use(f,KeyboardStation.Data);yield return Wait(.5f);RuntimeCapture("play-dataset");yield return Warp(p,new Vector3(196,0,80));yield return WalkUntil(p,Exit,()=>f.closing.IsPlaying,"The last cutscene plays on the road");yield return Wait(6.4f);RuntimeCapture("play-road");f.closing.Skip();yield return Wait(1);Check(m.MissionSucceeded,"The mission is complete without a takedown");
        if(!knew)StoryFacts.Forget(StoryFacts.PrivateCopy);else StoryFacts.Record(StoryFacts.PrivateCopy);
    }
    static IEnumerator Cuts(){yield return Reload();var cine=All<GameManager>().Single().missionCinematic;var shots=new Queue<float>(new[]{1.5f,8,12,14.5f,17});while(cine.IsBlockingGameplay){if(shots.Count>0&&cine.opening.time>=shots.Peek())RuntimeCapture("cut-"+shots.Dequeue().ToString("00"));yield return null;}yield return Wait(2.6f);RuntimeCapture("cut-handover");Check(Now().f.CanAct,"The opening hands over to play");}
    static IEnumerator PatrolTest()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);var (m,f,w,p,c)=Now();var gs=w.lookouts.guards;foreach(var g in gs)g.GetComponent<FieldOfView>().enabled=false;yield return Warp(p,new Vector3(2,0,22));var far=new float[11];var last=gs.Select(g=>g.transform.position).ToArray();bool early=false;float at0=Time.time;
        yield return null;void Track(){for(int i=0;i<11;i++){var at=gs[i].transform.position;far[i]+=Flat(at,last[i]);last[i]=at;gs[i].GetComponent<FieldOfView>().enabled=false;}}
        while(Time.time<at0+12){Track();early|=Flat(gs[1].transform.position,new Vector3(38,0,44))>3;yield return null;}Check(!early,"G2 waits by the bend at first");Time.timeScale=4;while(Time.time<at0+70){Track();yield return null;}Check(far.All(x=>x>8),"All eleven walk: "+string.Join(" ",far.Select(x=>x.ToString("F0"))));
        // Power on: three go to the generator, two come back.
        Time.timeScale=1;foreach(var id in new[]{KeyboardStation.Edge,KeyboardStation.Power,KeyboardStation.Lit}){f.stages.First(s=>s.objectiveId==id).condition=MissionCondition.Reach;f.stages.First(s=>s.objectiveId==id).radius=400;float t=Time.time+20;while(Time.time<t&&(f.State(id)!=ObjectiveState.Satisfied||!f.CanAct)){foreach(var s in f.interludes)if(s.IsPlaying)s.Skip();f.stages.First(s=>s.objectiveId==id).radius=400;yield return null;}}
        Time.timeScale=4;float start=Time.time;var near=new float[3];for(int i=0;i<3;i++)near[i]=-1;while(Time.time<start+110){Track();for(int i=0;i<3;i++)if(near[i]<0&&Flat(gs[4+i].transform.position,Generator)<13)near[i]=Time.time-start;yield return null;}Time.timeScale=1;Check(near.All(x=>x>=0),"All three reach the generator after "+string.Join(", ",near.Select(x=>x.ToString("F0")+" s")));Check(Flat(gs[6].transform.position,Generator)<9,"G7 stays");Check(Flat(gs[4].transform.position,new Vector3(131,0,54))<14&&Flat(gs[5].transform.position,new Vector3(137,0,38))<14,"G5 and G6 go home: "+gs[4].transform.position+" "+gs[4].enemyState+", "+gs[5].transform.position+" "+gs[5].enemyState);
    }
}
