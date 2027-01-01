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

// The guards, the thirteen steps, the papers and the cutscenes.
public static partial class VeinReconstruction
{
    static string walkClip;static string Walk{get{if(walkClip!=null)return walkClip;var probe=Group("Walk probe",null);var who=Actor("ahmed",probe,Start,0);var told="";foreach(var q in new[]{"Assets/Model/Character/1toonteen/Model/Female Walk.fbx","Assets/SoldierAnimationPack/Animations/Characters/Soldier/Soldier@Walk_Heavy.fbx","Assets/Model/Animations/TTBWalk2.FBX",Creep}){var c=AssetDatabase.LoadAllAssetsAtPath(q).OfType<AnimationClip>().FirstOrDefault(k=>!k.name.StartsWith("__preview__"));if(c==null||!c.isHumanMotion){told+=q+" is no human motion\n";continue;}float v=0;try{v=Pace(who,q);}catch(InvalidOperationException){}told+=q+" pace "+v.ToString("F2")+"\n";if(v>.5f&&v<2.4f&&walkClip==null)walkClip=q;}Object.DestroyImmediate(probe.gameObject);File.WriteAllText(Evidence+"/walk.txt",told+walkClip);return walkClip??=Creep;}}
    const float Sight=10;
    static readonly (string area,Vector3[] route)[] Posts={
        ("G1 south of the tracks",L(8,30.6f,28,29.6f,44,31)),("G2 south side of the train",L(28,45.4f,74,45.4f)),("G3 north side of the train",L(54,60,20,60)),("G4 between the wagons",L(32,73,76,73)),("G5 goods shed",L(98,96,56,96)),("G6 signal box",L(138,28.4f,166,28.4f)),
        ("G7 container, north step",L(30,56,46,56)),("G8 open boxcar",L(54.4f,52,66.4f,52)),("G9 tank, both steps",L(73,48,91,48,91,56,73,56)),("G10 red container, south step",L(133,48,119,48)),("G11 east end of the office",L(157,48.6f,157,55.4f)),
        // Only in the hunt: one wagon after the other, westwards, on opposite sides.
        ("G12 first hunter",L(190,52,170,52,148,52,126,48,104,52,82,56,60,52,44,56)),("G13 second hunter",L(184,52,168,52,148,56,126,56,104,48,82,48,60,56,44,48))};
    const int Yard=6,Aboard=5;
    // In the hunt the guards on the train search towards the east.
    static readonly Vector3[][] Search={L(46,56,71,56),L(62,52,77,48),L(84,48,104,52,84,56),L(119,48,137,48),L(157,48.6f,157,55.4f)};
    // Where they turn their heads: first point, then last point.
    static readonly float[][][] Turns={new[]{new[]{270f,340},new[]{90f,20}},new[]{new[]{270f,340},new[]{90f,20}},new[]{new[]{90f,160},new[]{270f,200}},new[]{new[]{270f,200},new[]{90f,20}},new[]{new[]{180f,90},new[]{270f,200}},new[]{new[]{270f,340},new[]{90f,20}},new[]{new[]{270f,180},new[]{90f,0}},new[]{new[]{270f,0},new[]{90f,180}},new[]{new[]{270f,0},new[]{270f,180}},new[]{new[]{90f,0},new[]{270f,340}},new[]{new[]{180f,270},new[]{0f,270}},new[]{new[]{270f},new[]{270f,90}},new[]{new[]{270f},new[]{270f,90}}};
    static Waypoint[][] searching;
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<Posts.Length;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);bool hunts=i>=Yard+Aboard,ring=i==8;var ws=hunts||ring?Route("Patrol / "+Posts[i].area,Posts[i].route,group,hunts?6:0):Beat("Patrol / "+Posts[i].area,Posts[i].route,group,i<Yard?9:8);if(ring){ws[0].idleDuration=7;ws[2].idleDuration=7;}g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));
            // Ordinary sight, ten units and ninety degrees, in both places.
            var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.viewRadius=Sight;f.viewAngle=90;f.ignoresDark=true;
            if(ring){looks.Add(new GuardLookouts.Look{stop=ws[0],yaw=Turns[i][0],hold=new[]{3f,2.6f}});looks.Add(new GuardLookouts.Look{stop=ws[2],yaw=new[]{90f,0},hold=new[]{3f,2.6f}});}else if(!hunts)for(int k=0;k<2;k++)looks.Add(new GuardLookouts.Look{stop=ws[k*(Posts[i].route.Length-1)],yaw=Turns[i][k],hold=new[]{3.4f,2.8f}});else foreach(var w in ws)looks.Add(new GuardLookouts.Look{stop=w,yaw=new[]{270f,0,180},hold=new[]{2f,1.8f,1.8f}});
        }
        searching=Search.Select((r,i)=>Beat("Search / "+Posts[Yard+i].area,r,group,6)).ToArray();Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){Pages();var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);foreach(var g in guards.Skip(Yard))g.gameObject.SetActive(false);barrier.GetComponent<NavMeshObstacle>().enabled=true;}
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_017";e.FindPropertyRelative("displayName").stringValue="VEIN VOYAGE";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=17;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="A rail yard in the bush, at night, and a freight train that is about to leave. Follow one shipment from the boat to the end of the line.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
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
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="VEIN VOYAGE";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,57,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        spots.Clear();MissionStage Job(string id,Vector3 at,string text,params string[] after){var p=spots[id]=Point("Work / "+id,at);var far=Group("LongWork decides / "+id,root);far.position=p.position+Vector3.up*9;return new MissionStage{objectiveId=id,required=true,condition=MissionCondition.Reach,destination=far,radius=.01f,actionLabel="",presentation=Objective("Work / "+id+" / words",text),prerequisites=after};}
        flow.stages=new[]{
            Stage(VeinSite.First,true,Point("Octane’s launch",LaunchAt),"Take the record",2.4f,Objective("01 / First shipment","Find the first shipment")),
            Stage(VeinSite.Key,true,Point("Table by the water tower",KeyAt),"Take the key",2.4f,Objective("02 / Signal key","Get the signal box key: water tower"),VeinSite.First),
            Job(VeinSite.WireBreak+"1",WireAt[0],"Mend the signal wire",VeinSite.Key),Job(VeinSite.WireBreak+"2",WireAt[1],"Mend the signal wire",VeinSite.Key),
            Stage(VeinSite.Signal,true,Point("Signal lever",SignalAt),"Set signal to green",2.6f,Objective("03 / Signal","Set the signal to green: signal box"),VeinSite.Key,VeinSite.WireBreak+"1",VeinSite.WireBreak+"2"),
            Job(VeinSite.Water,WaterAt,"Fill the engine tank: wheel at the water tower",VeinSite.Signal),
            Job(VeinSite.Crates+"1",CratesAt[0],"Search the goods shed",VeinSite.Water),Job(VeinSite.Crates+"2",CratesAt[1],"Search the goods shed",VeinSite.Water),Job(VeinSite.Crates+"3",CratesAt[2],"Search the goods shed",VeinSite.Water),
            Stage(VeinSite.Second,true,Point("Goods shed desk",SecondAt),"Take the record",2.4f,Objective("04 / Second shipment","Find the second shipment: desk in the goods shed"),VeinSite.Crates+"1",VeinSite.Crates+"2",VeinSite.Crates+"3"),
            Job(VeinSite.Points,PointsAt,"Set the points: lever between the wagons",VeinSite.Second),
            Job(VeinSite.Blocks+"1",BlocksAt[0],"Take away the wheel blocks, south side",VeinSite.Points),Job(VeinSite.Blocks+"2",BlocksAt[1],"Take away the wheel blocks, south side",VeinSite.Points),Job(VeinSite.Blocks+"3",BlocksAt[2],"Take away the wheel blocks, south side",VeinSite.Points),
            Stage(VeinSite.Board,true,Point("Behind the launch wagon",BoardAt),"Climb on",2.6f,Objective("06 / Train","Get on the train"),VeinSite.Blocks+"1",VeinSite.Blocks+"2",VeinSite.Blocks+"3"),
            Stage(VeinSite.Padlock,true,Point("Crate in the open boxcar",PadlockAt),"Take the key",2.4f,Objective("07 / Padlock key","Find the padlock key: open boxcar"),VeinSite.Board),
            Stage(VeinSite.Third,true,Point("Crate marked D-17",ThirdAt),"Open the padlock",2.4f,Objective("08 / Third shipment","Find the third shipment"),VeinSite.Padlock),
            Stage(VeinSite.Wire,true,Point("Alarm wire",AlarmAt),"Cut the wire",2.6f,Objective("09 / Alarm wire","Cut the office alarm: red container"),VeinSite.Third),
            Job(VeinSite.Safe,SafeAt,"Open the office safe",VeinSite.Wire),
            Stage(VeinSite.Ledger,true,Point("Office desk",LedgerAt),"Take the ledger",2.4f,Objective("10 / Route ledger","Find the route ledger"),VeinSite.Safe),
            Job(VeinSite.Brakes,BrakesAt,"Let the air out of the brakes",VeinSite.Ledger),Job(VeinSite.Brakes2,Brakes2At,"Let the air out of the brakes",VeinSite.Ledger),Job(VeinSite.Brakes3,Brakes3At,"Let the air out of the brakes",VeinSite.Ledger),
            Job(VeinSite.Chains+"1",ChainsAt[0],"Undo the safety chains",VeinSite.Brakes,VeinSite.Brakes2,VeinSite.Brakes3),Job(VeinSite.Chains+"2",ChainsAt[1],"Undo the safety chains",VeinSite.Brakes,VeinSite.Brakes2,VeinSite.Brakes3),
            Stage(VeinSite.Pin,true,Point("Coupling pin",PinAt),"Pull the pin",2.4f,Objective("12 / Last wagon","Uncouple the last wagon"),VeinSite.Chains+"1",VeinSite.Chains+"2"),
            Stage(VeinSite.Extra,false,Point("Box beside the signal box",ExtraAt),"Read the record",2.4f,Objective("Optional / extra record","Optional: read the extra cargo record."))};
        foreach(var (id,seconds) in new[]{(VeinSite.First,1.5f),(VeinSite.Signal,3f),(VeinSite.Second,1.5f),(VeinSite.Board,1f),(VeinSite.Third,2f),(VeinSite.Wire,3f),(VeinSite.Ledger,1.5f),(VeinSite.Pin,2f)})flow.stages.Single(s=>s.objectiveId==id).holdSeconds=seconds;
        flow.complications=Array.Empty<MissionComplication>();Transform At(string id)=>flow.stages.Single(s=>s.objectiveId==id).destination;
        var gate=Group("Extraction / the last wagon",root);gate.position=At(VeinSite.Pin).position+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(5.6f,3,6);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;flow.extraction=exit;
        flow.extractionBriefing=Objective("13 / Left behind","Stay on the last wagon");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var early=guards.Take(Yard).ToArray();var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=early;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;
        var site=root.gameObject.AddComponent<VeinSite>();site.flow=flow;site.lookouts=lookouts;site.sway=root.gameObject.AddComponent<TrainSway>();site.yard=yard;site.rest=rest;site.bush=bush.GetComponent<RollingScenery>();site.river=river.GetComponent<RollingScenery>();site.wagons=wagons;site.hangingLamp=hangingLamp;site.withYard=Enumerable.Range(1,3).SelectMany(i=>new[]{Named("BodyHide - 0"+i).gameObject,Named("Concealment for BodyHide - 0"+i).gameObject}).ToArray();site.aboard=Floor(new Vector3(23.4f,0,50));
        site.yardGuards=early;site.trainGuards=guards.Skip(Yard).Take(Aboard).ToArray();site.hunters=guards.Skip(Yard+Aboard).ToArray();site.search=searching.Select((r,i)=>new VeinSite.NewRoute{guard=guards[Yard+i],route=r}).ToArray();site.barrier=barrier;
        site.recordOne=recordOne;site.recordTwo=recordTwo;site.recordThree=recordThree;site.recordExtra=recordExtra;site.signalKey=yardKey;site.padlockKey=padlockKey;site.padlock=padlock;site.ledger=ledgerBook;site.alarmLamp=alarmLamp;site.brakeLamp=brakeLamp;site.radioLamp=radioLamp;site.signalRed=signalRed;site.signalGreen=signalGreen;site.tailLights=tailLights;site.signalLever=signalLever;site.pointsLever=pointsLever;
        site.signalAt=At(VeinSite.Signal);site.boardAt=At(VeinSite.Board);site.thirdAt=At(VeinSite.Third);site.ledgerAt=At(VeinSite.Ledger);site.wireAt=At(VeinSite.Wire);site.brakesAt=spots[VeinSite.Brakes];site.pinAt=At(VeinSite.Pin);site.halos=halos.ToArray();
        // Real lights: the moon, one over the player, two that stay with the nearest lamps.
        site.glow=Lamp("Light on the player",Start+new Vector3(0,4.6f,-1.2f),new Color(.86f,.92f,1),7,9);site.lampLights=Enumerable.Range(0,2).Select(_=>{var l=Lamp("Nearest lamp",new Vector3(0,-50,0),new Color(1,.68f,.36f),46,17);l.enabled=false;return l;}).ToArray();site.yardLamps=lampHeads.ToArray();site.trainLamps=new[]{Spot("wagon D-17",new Vector3(104,Deck+4.0f,52)),Spot("office",new Vector3(150,Deck+4.2f,52)),Spot("office, west",new Vector3(143.6f,Deck+4.2f,52))};
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(.72f,.80f,.90f));rim.SetFloat("_Power",2.6f);EditorUtility.SetDirty(rim);site.rim=rim;
        named.Clear();BuildLog(root,site);File.Delete(Evidence+"/feet.txt");BuildOpening(root,cine);BuildInterludes(root,flow,site,guards);
        BuildWork(root,flow,site);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=VeinSite.Ledger;save.saveAfterSequence=site.call;save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();site.save=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=10;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=VeinSite.First,text="SHIPMENT 1 / OCTANE’S LAUNCH\n"+Gold+"“CARGO: D-17. FROM: LARYNX. STATUS: REPORTED MISSING”\nBy hand: “I should have opened the box.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VeinSite.Second,text="SHIPMENT 2 / GOODS SHED\n"+Gold+"“CARGO: D-17. MOVED: LAUNCH TO TRAIN.\nCOUNT: 5”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VeinSite.Third,text="SHIPMENT 3 / WAGON D-17\n"+Gold+"“CARGO: D-17. CONTENTS: FOOD AND BEDS FOR 5.\nTO: END OF THE LINE”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VeinSite.Ledger,text="ROUTE LEDGER\n"+Gold+"“1 LARYNX. 2 LAUNCH. 3 VEIN. 4 THE CACHE”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VeinSite.Extra,text="EXTRA CARGO RECORD\n"+Gold+"“BEDS SENT: 6. SENT BACK: 1.\nREASON: NOT NEEDED”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        site.banner=Overlay("A short line",root,out var words,null);site.bannerWords=words;site.banner.sortingOrder=69;{var b=(RectTransform)words.transform.parent;b.anchorMin=new Vector2(.27f,.70f);b.anchorMax=new Vector2(.73f,.77f);foreach(var g in site.banner.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.banner.gameObject.SetActive(false);}
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=VeinSite.Extra;mastery.routeId=VeinSite.Third;mastery.timeTargetSeconds=1500;mastery.optionalIntelLabel="Extra cargo record";mastery.routeLabel="All three shipments";mastery.timeTargetLabel="Under 25:00";
        mastery.narrativeHandoff="One shipment went from LARYNX to the launch, from the launch to VEIN, and on to a cache. A search order has gone out.";mastery.completionObjective="You have the three records and the route ledger.\nNext: the cache at the end of the ledger.";manager.missionMastery=mastery;site.mastery=mastery;
        Transform Areas(string name,(string,Vector3,Vector2)[] list){var g=Group(name,root);foreach(var (n,at,size) in list){var area=Group(n,g).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}return g;}
        site.yardAreas=Areas("Yard areas",new[]{("Gate",new Vector3(-16,0,16),new Vector2(16,14)),("Launch",new Vector3(12,0,44),new Vector2(16,8)),("Water tower",new Vector3(64,0,15),new Vector2(16,16)),("Signal box",new Vector3(150,0,26),new Vector2(24,12)),("Goods shed",new Vector3(78,0,98),new Vector2(56,20)),("Points",new Vector3(112,0,73),new Vector2(14,6))}).gameObject;site.trainAreas=Areas("Train areas",new[]{("Launch",new Vector3(16,0,52),new Vector2(20,9)),("Container",new Vector3(38,0,52),new Vector2(20,9)),("Boxcar",new Vector3(60,0,52),new Vector2(20,9)),("Tank",new Vector3(82,0,52),new Vector2(20,9)),("D-17",new Vector3(104,0,52),new Vector2(20,9)),("Red container",new Vector3(126,0,52),new Vector2(20,9)),("Office",new Vector3(148,0,52),new Vector2(20,9)),("Crates",new Vector3(170,0,52),new Vector2(20,9))}).gameObject;site.trainAreas.SetActive(false);
        var cues=Group("Area cues",root);foreach(var k in flow.stages.Where(q=>!spots.ContainsKey(q.objectiveId)))CampaignReadabilityAuthoring.AddCue(cues,flow,k.destination,new[]{k.objectiveId},false,false,CampaignReadabilityAuthoring.CueMaterial());foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        site.named=named.ToArray();flow.ValidatePlan();ConfigureGameplayCamera(site);var main=Camera.main;main.clearFlags=CameraClearFlags.SolidColor;main.backgroundColor=RenderSettings.fogColor;
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,q) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=q;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }

    // ---- The long jobs
    static readonly Dictionary<string,Transform> spots=new Dictionary<string,Transform>();
    static void BuildWork(Transform root,MissionFlowController flow,VeinSite site)
    {
        var w=root.gameObject.AddComponent<LongWork>();w.flow=flow;w.site=site;LongWork.Job J(string id,string doing,float seconds,params float[] loud)=>new LongWork.Job{stageId=id,doing=doing,seconds=seconds,loud=loud,at=spots[id],off=jobLamps.TryGetValue(id,out var l)?l:null,reach=2.6f};
        var wheel=J(VeinSite.Water,"Filling the engine tank",50,.1f,.6f);wheel.moving=towerWheel;wheel.spin=new Vector3(0,0,120);var air=J(VeinSite.Brakes,"Letting the air out",18,.5f);air.off=brakeLamp;
        w.jobs=new[]{J(VeinSite.WireBreak+"1","Mending the wire",16),J(VeinSite.WireBreak+"2","Mending the wire",16,.5f),wheel,J(VeinSite.Crates+"1","Searching",13),J(VeinSite.Crates+"2","Searching",13,.5f),J(VeinSite.Crates+"3","Searching",13),J(VeinSite.Points,"Pulling the points over",26,.3f),J(VeinSite.Blocks+"1","Pulling the block away",14),J(VeinSite.Blocks+"2","Pulling the block away",14,.6f),J(VeinSite.Blocks+"3","Pulling the block away",14),J(VeinSite.Safe,"Working on the lock",45,.5f),air,J(VeinSite.Brakes2,"Letting the air out",18),J(VeinSite.Brakes3,"Letting the air out",18,.5f),J(VeinSite.Chains+"1","Undoing the chain",14),J(VeinSite.Chains+"2","Undoing the chain",14)};
        LongWork.Count C(string title,params string[] ids)=>new LongWork.Count{title=title,ids=ids};w.counts=new[]{C("Mend the signal wire, by the signal box",VeinSite.WireBreak+"1",VeinSite.WireBreak+"2"),C("Search the goods shed",VeinSite.Crates+"1",VeinSite.Crates+"2",VeinSite.Crates+"3"),C("Take away the wheel blocks, south side",VeinSite.Blocks+"1",VeinSite.Blocks+"2",VeinSite.Blocks+"3"),C("Let the air out of the brakes: red valves",VeinSite.Brakes,VeinSite.Brakes2,VeinSite.Brakes3),C("Undo the safety chains, last wagon",VeinSite.Chains+"1",VeinSite.Chains+"2")};
        w.panel=Overlay("Work in progress",root,out var label,null);w.panel.sortingOrder=64;var box=(RectTransform)label.transform.parent;box.anchorMin=new Vector2(.30f,.235f);box.anchorMax=new Vector2(.64f,.30f);w.words=label;label.fontSize=22;var track=Card(box,"Progress",Vector2.zero,new Vector2(1,.12f),new Color(1,1,1,.14f));w.fill=Card(track,"Fill",Vector2.zero,new Vector2(.002f,1),new Color(1,.76f,.25f));foreach(var g in w.panel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;w.panel.gameObject.SetActive(false);
        foreach(var j in w.jobs)CampaignReadabilityAuthoring.AddCue(root,flow,j.at,new[]{j.stageId},false,false,CampaignReadabilityAuthoring.CueMaterial());
        foreach(var cue in root.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
    }

    // ---- Papers
    static readonly List<TMP_Text> named=new List<TMP_Text>();static Texture2D paper;
    static void Pages(){var t=new Texture2D(300,256,TextureFormat.RGBA32,false);for(int y=0;y<256;y++)for(int x=0;x<300;x++){float u=(x+.5f)/300,v=(y+.5f)/256,e=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));var c=Aged(u,v,Color.white*(.94f+.06f*Mathf.PerlinNoise(u*34,v*30)),15);c*=Mathf.Lerp(.86f,1,Mathf.Clamp01(e*16));c.a=1;t.SetPixel(x,y,c);}paper=Store("Old paper",t);}
    static TMP_Text Name(TMP_Text l){if(l.text.Contains("{")||l.text.Contains("AHMED"))named.Add(l);return l;}
    static readonly Color BlueInk=new Color(.13f,.25f,.42f);
    static void PageCard(Transform parent,int page,float scale)
    {
        var size=new Vector2(600,512);var r=Card(parent,"Paper "+page,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.clear);r.sizeDelta=size;r.localScale=Vector3.one*scale;r.GetComponent<Image>().enabled=false;var shade=Card(r,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,.42f));shade.anchoredPosition=new Vector2(10,-12);var back=Picture(r,"Sheet",paper,Vector2.zero,Vector2.one);back.color=page==4?new Color(.80f,.86f,.80f):page==5?new Color(.92f,.87f,.71f):PaperC;
        void Head(string title,string under){Line(r,title,new Vector2(.055f,.855f),new Vector2(.95f,.96f),42,InkC);Line(r,under,new Vector2(.055f,.795f),new Vector2(.95f,.86f),23,SoftInk);Card(r,"Rule",new Vector2(.055f,.783f),new Vector2(.945f,.789f),SoftInk);}
        void Row(int i,string small,string words,Color ink,float step=.145f){float y=.70f-i*step;Line(r,small,new Vector2(.055f,y),new Vector2(.95f,y+.055f),21,SoftInk);var l=Line(r,words,new Vector2(.055f,y-.075f),new Vector2(.96f,y+.005f),34,ink);l.enableAutoSizing=true;l.fontSizeMax=34;l.fontSizeMin=18;}
        if(page==1){Head("SHIPMENT 1","Octane’s launch");Row(0,"CARGO","D-17",RedInk,.135f);Row(1,"FROM","LARYNX",InkC,.135f);Row(2,"STATUS","REPORTED MISSING",InkC,.135f);Row(3,"NOTE, BY HAND","“I should have opened the box.”",BlueInk,.135f);}
        else if(page==2){Head("SHIPMENT 2","Goods shed");Row(0,"CARGO","D-17",RedInk);Row(1,"MOVED","LAUNCH TO TRAIN",InkC);Row(2,"COUNT","5",RedInk);}
        else if(page==3){Head("SHIPMENT 3","Label on the crate");Row(0,"CARGO","D-17",RedInk);Row(1,"CONTENTS","FOOD AND BEDS FOR 5",InkC);Row(2,"TO","END OF THE LINE",BlueInk);}
        else if(page==4){Head("ROUTE LEDGER","One cargo, four stops");Row(0,"1","LARYNX",InkC,.15f);Row(1,"2","LAUNCH",InkC,.15f);Row(2,"3","VEIN",InkC,.15f);Row(3,"4","THE CACHE",RedInk,.15f);}
        else{Head("EXTRA CARGO RECORD","Signal box, not for the train");Row(0,"BEDS SENT","6",InkC);Row(1,"SENT BACK","1",RedInk);Row(2,"REASON","NOT NEEDED",RedInk);}
    }
    static RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
    static Button Press(Transform parent,string words,float x,float y,float w,float h,Color color,float letters=25){var r=Fixed(Card(parent,words,Vector2.zero,Vector2.one,color),x,y,w,h);var i=r.GetComponent<Image>();i.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;Line(r,words,Vector2.zero,Vector2.one,letters,Color.white,TextAlignmentOptions.Center);return b;}
    static RectTransform Sheet(Canvas c,float w,float h){var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(w,h);panel.GetComponent<Image>().raycastTarget=true;return panel;}
    // All papers and the recorded call can be read again at any time.
    static void BuildLog(Transform root,VeinSite site)
    {
        var c=Overlay("Papers",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=73;var tab=Press(c.transform,"PAPERS",0,0,116,54,new Color(.03f,.055f,.08f,.82f),21);var tr=(RectTransform)tab.transform;tr.anchorMin=new Vector2(.018f,.53f);tr.anchorMax=new Vector2(.090f,.59f);tr.offsetMin=tr.offsetMax=Vector2.zero;site.logOpen=tab;
        var p=Sheet(c,1500,660);Fixed(Line(p,"PAPERS",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-500,288,440,48);site.logClose=Press(p,"CLOSE",660,286,140,56,new Color(.17f,.22f,.26f));site.swayButton=Press(p,"SWAY: ON",470,286,200,56,new Color(.17f,.22f,.26f));site.swayWords=site.swayButton.GetComponentInChildren<TMP_Text>(true);var papers=new List<VeinSite.Paper>();RectTransform Slot(string id,string name,float x,float y,float w,float h){var r=Fixed(Card(p,name,Vector2.zero,Vector2.one,Color.clear),x,y,w,h);papers.Add(new VeinSite.Paper{stageId=id,page=r.gameObject});return r;}
        var ids=new[]{VeinSite.First,VeinSite.Second,VeinSite.Third,VeinSite.Ledger,VeinSite.Extra};for(int i=0;i<5;i++)PageCard(Slot(ids[i],"Page "+(i+1),-592+i*296,96,284,242),i+1,284/600f);
        {var box=Slot(VeinSite.Ledger,"The recorded call",0,-190,1440,220);box.GetComponent<Image>().color=new Color(.09f,.13f,.165f,1);var l=Line(box,"<color=#8A97A0>The recorded call</color>\nSWITCH (recorded): You said my people go home.\nCOMMANDER (recorded): When I have Ahmed.\nSWITCH (recorded): He follows the records. The next one is VEIN.",new Vector2(.03f,.06f),new Vector2(.97f,.94f),26,new Color(.92f,.93f,.90f),TextAlignmentOptions.TopLeft);l.richText=true;l.lineSpacing=10;named.Add(l);}
        site.log=c;site.logPanel=p.gameObject;site.papers=papers.ToArray();p.gameObject.SetActive(false);c.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("VeinOpening",9);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;const float yaw=57;var hero=Actor("ahmed",actors,Start,yaw);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Stand,0,9));cine.actorStaging=new[]{Still(hero,Start,yaw,Seen(Start))};
        var along=Shot(d,"01 / Along the train",new Vector3(121,3.6f,42.6f),new Vector3(104,4.2f,51.6f),0,5.6f,52);var gate=Shot(d,"02 / The gate",new Vector3(-24.4f,4.0f,10.6f),new Vector3(-3,2.6f,33),5.6f,3.4f,50);cine.shots=new[]{along,gate};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=1.6f;
        Dolly(d,along,"VeinYardShot",new Vector3(83,3.6f,42.6f),0,5.6f);Dolly(d,gate,"VeinGateShot",new Vector3(-24.9f,4.3f,10.2f),5.6f,3.4f,true);Say(d,words,(1.2,4.2,"KAIRO (recorded): Follow the records, not the orders."));
        cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    // The top of a roof or a deck at one place.
    static float TopAt(Transform part,float x,float z){float top=-99;foreach(var f in part.GetComponentsInChildren<MeshFilter>()){var v=f.sharedMesh.vertices.Select(q=>f.transform.TransformPoint(q)).ToArray();var t=f.sharedMesh.triangles;for(int i=0;i<t.Length;i+=3){var A=v[t[i]];var B=v[t[i+1]];var C=v[t[i+2]];float d=(B.z-C.z)*(A.x-C.x)+(C.x-B.x)*(A.z-C.z);if(Mathf.Abs(d)<1e-7f)continue;float a=((B.z-C.z)*(x-C.x)+(C.x-B.x)*(z-C.z))/d,c=((C.z-A.z)*(x-C.x)+(A.x-C.x)*(z-C.z))/d;if(a<0||c<0||a+c>1)continue;top=Mathf.Max(top,a*A.y+c*B.y+(1-a-c)*C.y);}}Require(top>-90,"A roof at "+x+" "+z);return top;}
    static void BuildInterludes(Transform root,MissionFlowController flow,VeinSite site,NPCController[] guards)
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
        var early=guards.Take(Yard).ToArray();var warm=new Color(1,.80f,.54f);
        // 2. Beside the last wagon.
        var boat=Scene("VeinLaunch",VeinSite.First,9,new Vector3(13.6f,0,45.6f),18,out var text,(Stand,0,9));var d=boat.director;var a=Shot(d,"02 / Octane’s launch",new Vector3(5.4f,2.7f,41.2f),new Vector3(15.6f,3.0f,50.4f),0,9,50);boat.cameras=new[]{a};Dolly(d,a,"VeinLaunchShot",new Vector3(6.6f,2.6f,40.6f),0,9,true);Fill(boat,new Vector3(11,4.6f,43.4f),warm,16,12);Lay(boat,1,new Vector2(.21f,.62f),380,-4,1.2,7.4);Say(d,text,(4.2,3.8,"OCTANE (recorded): I should have opened the box."));boat.keepClear=new Bounds(new Vector3(16,0,44),new Vector3(30,20,18));boat.guards=early;
        // 3. The yard begins to slide away.
        var leave=Scene("VeinLeaving",VeinSite.Board,8,new Vector3(23.2f,0,50.6f),282,out text,(Stand,0,8));d=leave.director;a=Shot(d,"03 / The train leaves",new Vector3(29.8f,6.0f,47.0f),new Vector3(12,2.7f,53.4f),0,8,58);leave.cameras=new[]{a};Dolly(d,a,"VeinLeavingShot",new Vector3(29.4f,5.6f,47.4f),0,8,true);Fill(leave,new Vector3(25.4f,5.4f,49),new Color(.80f,.88f,1),13,10);leave.guards=guards;site.leaving=leave;
        // 4. Food and beds for five.
        var wagon=Scene("VeinWagon",VeinSite.Third,5,new Vector3(106.2f,0,52),16,out text,(Stand,0,5));d=wagon.director;a=Shot(d,"04 / Wagon D-17",new Vector3(99.8f,Deck+2.5f,49.8f),new Vector3(106,Deck+1.8f,53.2f),0,5,54);wagon.cameras=new[]{a};Dolly(d,a,"VeinWagonShot",new Vector3(100.5f,Deck+2.45f,49.9f),0,5,true);Fill(wagon,new Vector3(103.4f,Deck+4.0f,51.4f),warm,13,10);Lay(wagon,3,new Vector2(.80f,.62f),350,4,.8,4);wagon.keepClear=new Bounds(new Vector3(104,0,52),new Vector3(26,20,14));wagon.guards=guards;
        // 5 and 6 in one piece: the call, then the river. Skip goes from one to the next.
        var call=Scene("VeinCall",VeinSite.Ledger,20,new Vector3(150.2f,0,52.2f),12,out text,(Stand,0,20));call.parts=new[]{15f};d=call.director;a=Shot(d,"05 / The office",new Vector3(144.2f,Deck+2.6f,50.0f),new Vector3(151,Deck+1.9f,53.4f),0,5.4f,52);var lamp=Shot(d,"05 / The red light",new Vector3(150.3f,Deck+2.2f,52.6f),new Vector3(151.6f,Deck+1.6f,54.2f),5.4f,3.6f,40);var face=Shot(d,"05 / The name",new Vector3(152.3f,Deck+2.9f,54.7f),new Vector3(150.1f,Deck+2.5f,52.1f),9,6,38);var roofs=Shot(d,"06 / Hunted",new Vector3(134.6f,11.2f,40.4f),new Vector3(154,6.2f,52),15,5,52);call.cameras=new[]{a,lamp,face,roofs};Dolly(d,a,"VeinOfficeShot",new Vector3(144.9f,Deck+2.55f,50.1f),0,5.4f,true);Dolly(d,face,"VeinFaceShot",new Vector3(152.0f,Deck+2.85f,54.4f),9,6,true);Dolly(d,roofs,"VeinRiverShot",new Vector3(137,10.8f,39.8f),15,5,true);
        Fill(call,new Vector3(148.6f,Deck+4.1f,51.4f),warm,13,11);Lay(call,4,new Vector2(.80f,.62f),350,4,.8,4.4);Say(d,text,(1.4,3.0,"SWITCH (recorded): You said my people go home."),(5.8,2.4,"COMMANDER (recorded): When I have Ahmed."),(11.0,3.6,"SWITCH (recorded): He follows the records. The next one is VEIN."),(15.8,3.8,"GUARD (radio): He’s on the train. Search every wagon."));call.keepClear=new Bounds(new Vector3(152,0,52),new Vector3(26,20,14));call.guards=guards;site.call=call;
        for(int i=0;i<2;i++){var at=new Vector3(149.4f+i*4.6f,0,52.0f);float roof=TopAt(wagons[6].Find("Train_Office_Carriage_Roof"),at.x,at.z);var man=Soldier(i,call.actors.transform,at,250-i*50);Motion(d,man,(Stand,0,20));call.actorStaging=call.actorStaging.Append(Still(man,at,250-i*50,roof)).ToArray();Between(d,man.gameObject,15,5);var torch=Torch(man);torch.transform.localRotation=Quaternion.identity;}
        // 7. The last wagon stays behind.
        var end=Scene("VeinLeftBehind","",9,new Vector3(23.4f,0,50.8f),84,out text,(Stand,0,9));d=end.director;a=Shot(d,"07 / Left behind",new Vector3(8.6f,8.6f,44.8f),new Vector3(42,1.4f,52.6f),0,9,50);end.cameras=new[]{a};Dolly(d,a,"VeinLeftBehindShot",new Vector3(7.4f,9.4f,44.2f),0,9,true);Fill(end,new Vector3(21.4f,5.6f,48.6f),new Color(.78f,.87f,1),13,11);end.guards=guards;
        flow.interludes=new[]{boat,leave,wagon,call};flow.closing=end;foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
