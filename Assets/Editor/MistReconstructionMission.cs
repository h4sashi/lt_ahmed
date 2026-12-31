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

// The guards, the five steps, the papers and the cutscenes.
public static partial class MistReconstruction
{
    // The first ordinary walk that is a real human motion on the spot; the careful walk of the levels before is the last choice.
    static string walkClip;static string Walk{get{if(walkClip!=null)return walkClip;var probe=Group("Walk probe",null);var who=Actor("ahmed",probe,Start,0);var told="";foreach(var q in new[]{"Assets/Model/Character/1toonteen/Model/Female Walk.fbx","Assets/SoldierAnimationPack/Animations/Characters/Soldier/Soldier@Walk_Heavy.fbx","Assets/Model/Animations/TTBWalk2.FBX",Creep}){var c=AssetDatabase.LoadAllAssetsAtPath(q).OfType<AnimationClip>().FirstOrDefault(k=>!k.name.StartsWith("__preview__"));if(c==null||!c.isHumanMotion){told+=q+" is no human motion\n";continue;}float v=0;try{v=Pace(who,q);}catch(InvalidOperationException){}told+=q+" pace "+v.ToString("F2")+"\n";if(v>.5f&&v<2.4f&&walkClip==null)walkClip=q;}Object.DestroyImmediate(probe.gameObject);File.WriteAllText(Evidence+"/walk.txt",told+walkClip);return walkClip??=Creep;}}
    static readonly (string area,Vector3[] route)[] Posts={
        ("G1 south street, torch",L(36,24.4f,46,24.2f,54,24)),("G2 back lane",L(68,-6.6f,56,-7.4f,40,-6.4f)),("G3 2nd Street",L(79.4f,14,79.8f,27,79.8f,43)),("G4 tower",L(71,26,76.6f,12,76.6f,0)),("G5 south street, east",L(103,25.4f,118,25.6f,134,25.2f)),("G6 raised road",L(101,28,100.6f,34,101,41)),
        ("G7 main road",L(70,61,82,61,95,61)),("G8 north street, east",L(114,87,128,87.2f,138,86.8f)),("G9 3rd Street",L(140,68,140.4f,78,147,85)),("G10 north street, west",L(74,87.1f,62,87.3f,46,87)),("G11 1st Street, torch",L(29,82,30.6f,92,29,104))};
    // Where they turn their heads: first point, then last point.
    static readonly float[][][] Turns={
        new[]{new[]{270f,200},new[]{90f,30}},new[]{new[]{90f,20},new[]{270f,340}},new[]{new[]{180f,250},new[]{0f,300}},new[]{new[]{300f,240},new[]{180f,120}},new[]{new[]{270f,330},new[]{90f,30}},new[]{new[]{180f,240},new[]{0f,330}},
        new[]{new[]{270f,200},new[]{90f,150}},new[]{new[]{270f,200},new[]{90f,170}},new[]{new[]{180f,250},new[]{20f,330}},new[]{new[]{90f,160},new[]{270f,200}},new[]{new[]{180f,240},new[]{0f,200}}};
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<Posts.Length;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,10);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.viewRadius=10;f.viewAngle=90;f.ignoresDark=i==0||i==10;
            for(int k=0;k<2;k++)looks.Add(new GuardLookouts.Look{stop=ws[k*2],yaw=Turns[i][k],hold=new[]{5.5f,4.5f}});
        }
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){Pages();var guards=Patrols();foreach(var g in guards)Require(g.gameObject.activeInHierarchy,g.name+" is switched off");BuildMission(All<PlayerScript>().Single(),guards);}
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_015";e.FindPropertyRelative("displayName").stringValue="VEIL OF MIST";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=15;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="Nobody answers the radio. Find a way through a dark, empty town in the fog by three lights, and bring its power back on the way.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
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
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="VEIL OF MIST";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        MissionStage Job(string id,Vector3 at,string label,float hold,string words,params string[] after){var s=Stage(id,true,Point("Task / "+id,at),label,3.4f,Objective("Task / "+id,words),after);s.holdSeconds=hold;return s;}
        var over=Group("The far side of the road / the site decides",root);over.position=Crossing+Vector3.up*400;
        flow.stages=new[]{
            Stage(MistSite.Red,true,Point("Under the red light",TowerAt+new Vector3(0,0,-4)),null,7,Objective("01 / Red light","Find the red light")),
            Job(TownLife.Valve,ValveAt,"Shut the valve",4,"Restore the power\nThe water floods the fuse box: shut the valve, east side of the tower",MistSite.Red),
            Job(TownLife.ToolBox,TapAt,"Take the tool box",0,"Restore the power\nTool box at the water tap, west side of the tower",MistSite.Red),
            Job(TownLife.FuseBox,FuseAt,"Repair the fuse box",5,"Restore the power\nFuse box, corner of South street and 2nd Street",TownLife.Valve,TownLife.ToolBox),
            Stage(MistSite.Amber,true,Point("Under the amber light",AmberAt),null,6,Objective("02 / Amber light","Find the amber light"),MistSite.Red,TownLife.FuseBox),
            Job(TownLife.AlarmBox,AlarmAt,"Cut the wires",5,"Cut the soldiers’ alarm\nAlarm box, south side of the main road",MistSite.Amber),
            Stage(MistSite.Cross,true,over,null,.1f,Objective("03 / The road","Cross the road"),MistSite.Amber,TownLife.AlarmBox),
            Job(TownLife.Can,CanAt,"Take the fuel can",0,"Find the green light\nIt needs fuel: can behind the van, North street",MistSite.Cross),
            Job(TownLife.Generator,GeneratorAt,"Fill the generator",6,"Find the green light\nFill the generator at the station",TownLife.Can),
            Stage(MistSite.Green,true,Point("Under the green light",GreenAt),null,4,Objective("04 / Green light","Find the green light\nSomebody waits under the station roof"),MistSite.Cross,TownLife.Generator),
            Job(TownLife.Tickets,StallAt,"Search the stall",4,"Look for signs of the five people\nEmpty market stall, North street",MistSite.Green),
            Job(TownLife.Register,SchoolAt,"Read the register",3,"Look for signs of the five people\nSchool, North street west",TownLife.Tickets),
            Stage(MistSite.Log,false,Point("Radio on a desk",LogAt),"Read the log",2.6f,Objective("Optional / signal log","Optional: read the signal log."))};
        flow.complications=Array.Empty<MissionComplication>();
        var gate=Group("Extraction / north end of 1st Street",root);gate.position=ExitAt+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(9,3,5);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;flow.extraction=exit;
        flow.extractionBriefing=Objective("05 / Way out","1st Street, north end");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();
        var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;var rules=root.gameObject.AddComponent<MissionLightRules>();rules.player=player;rules.darkSight=.7f;rules.zones=life.cars.Select(q=>q.zone).Prepend(car.zone).ToArray();car.flow=flow;car.lookouts=lookouts;
        var site=root.gameObject.AddComponent<MistSite>();site.flow=flow;site.lookouts=lookouts;site.rules=rules;site.car=car;Townspeople(root,flow,lookouts);site.wayOut=ExitAt;site.sheets=sheets.ToArray();
        MistSite.Landmark Mark(int i,string id,Vector3 lamp,MistSite.Blink how,Color c){var at=Group("Landmark "+(i+1),root);at.position=lamp;return new MistSite.Landmark{stageId=id,lamp=at,blink=how,color=c,shine=shine[i].ToArray(),halos=halos[i].ToArray()};}
        site.lights=new[]{Mark(0,MistSite.Red,RedLamp,MistSite.Blink.Slow,new Color(1,.20f,.14f)),Mark(1,MistSite.Amber,AmberLamp,MistSite.Blink.Pairs,new Color(1,.64f,.18f)),Mark(2,MistSite.Green,GreenLamp,MistSite.Blink.Steady,new Color(.25f,1,.58f))};
        // Real lights: the dawn, a faint one over the player, the headlights. One is left for cutscenes.
        site.glow=Lamp("Light on the player",Start+new Vector3(0,4.6f,-1.2f),new Color(.80f,.88f,1),13,10);
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(1.05f,1.18f,1.35f));rim.SetFloat("_Power",2.6f);EditorUtility.SetDirty(rim);site.rim=rim;site.torchBearers=new[]{guards[0],guards[10]};site.torches=site.torchBearers.Select(Torch).ToArray();
        {var c=Overlay("Glow in the fog",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=-5;var g=Picture(c.transform,"Glow",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Soft glow.png"),new Vector2(.5f,.5f),new Vector2(.5f,.5f));g.rectTransform.sizeDelta=new Vector2(720,720);site.glowCanvas=c;site.glowPicture=g;c.gameObject.SetActive(false);}
        named.Clear();BuildEye(root,site);BuildLog(root,site);File.Delete(Evidence+"/feet.txt");BuildOpening(root,cine);BuildInterludes(root,flow,site,guards);site.named=named.ToArray();site.watcher=guards[8];site.watcherPost=Floor(new Vector3(147,0,85));
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=MistSite.Amber;save.saveAfterSequence=site.amberScene;save.laterSaves=new[]{new MissionCheckpoint.LaterSave{objectiveId=MistSite.Green,sequence=site.meeting}};save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=10;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=MistSite.Green,text="ARRIVALS / WHAT WAS SIGNED\n"+Gold+"“FROM: LARYNX. PEOPLE: 5.\nSIGNED BY: {CONTACT}.”</color>",then=new[]{"PERSONNEL FILE / WHAT THE FILE SAYS\n"+Gold+"“FROM: LARYNX. PEOPLE: 0.\nNOTE: NONE ARRIVED.”</color>","WHERE TO LOOK\n"+Gold+"“PERSONNEL RECORDS OFFICE. GRID 16-04.\nWAY OUT: 1st Street, north end.”</color>"}},
            new EnvironmentalIntel.Cue{objectiveId=MistSite.Log,text="SIGNAL LOG\n"+Gold+"“TO: ALL STATIONS.\nORDER: DO NOT ANSWER {NAME}.\nFROM: THE COMMANDER.”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=MistSite.Log;mastery.routeId=MistSite.Green;mastery.timeTargetSeconds=1020;mastery.optionalIntelLabel="Signal log";mastery.routeLabel="All three lights";mastery.timeTargetLabel="Under 17:00";
        mastery.narrativeHandoff="Five people came in alive. The file says nobody did. {CONTACT} gave you a place: the personnel records office.";mastery.completionObjective="You found the way without anybody's help.\nNext: the personnel records office.";manager.missionMastery=mastery;site.mastery=mastery;
        // The map names streets and nothing else.
        foreach(var (n,at,size) in new[]{("1st Street",new Vector3(30,0,72),new Vector2(9,40)),("2nd Street",new Vector3(80,0,36),new Vector2(9,24)),("3rd Street",new Vector3(140,0,72),new Vector2(9,20)),("4th Street",new Vector3(190,0,72),new Vector2(9,40)),("South street",new Vector3(110,0,23.5f),new Vector2(60,8)),("North street",new Vector3(110,0,87.5f),new Vector2(60,8)),("Main road",new Vector3(60,0,56),new Vector2(60,11)),("Back lane",new Vector3(56,0,-7),new Vector2(40,6))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / the log only",root);CampaignReadabilityAuthoring.AddCue(cues,flow,flow.stages.Last().destination,new[]{MistSite.Log},false,false,CampaignReadabilityAuthoring.CueMaterial());foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        // The stall stands between the player and the papers at its two back corners.
        flow.stages.First(s=>s.objectiveId==TownLife.Tickets).alternativeDestinations=new[]{-1.55f,1.55f}.Select(x=>Point("Task / "+TownLife.Tickets+" / corner "+(x<0?"west":"east"),StallAt+new Vector3(x,0,1.55f))).ToArray();
        var steps=Group("Area cues / every task",root);foreach(var s in flow.stages.Where(q=>q.required&&q.condition==MissionCondition.Interact))CampaignReadabilityAuthoring.AddCue(steps,flow,s.destination,new[]{s.objectiveId},false,true,CampaignReadabilityAuthoring.CueMaterial());CampaignReadabilityAuthoring.AddCue(steps,flow,gate,Array.Empty<string>(),true,true,CampaignReadabilityAuthoring.CueMaterial());foreach(var cue in steps.GetComponentsInChildren<MissionAreaCue>(true)){cue.color=new Color(1,.80f,.25f);if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}}
        BuildGuide(root,flow,over);flow.ValidatePlan();ConfigureGameplayCamera();var main=Camera.main;main.clearFlags=CameraClearFlags.SolidColor;main.backgroundColor=RenderSettings.fogColor;
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,q) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=q;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }

    // The way to the next step, on the screen and on the ground.
    static void BuildGuide(Transform root,MissionFlowController flow,Transform over)
    {
        var guide=root.gameObject.AddComponent<MissionGuide>();guide.flow=flow;var c=Overlay("Way to the next step",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=-2;guide.canvas=c;guide.crossingId=MistSite.Cross;var north=Group("North side of the crossing",root);north.position=Crossing+Vector3.forward*10;guide.crossing=north;var gold=new Color(1,.82f,.30f,1);
        var mark=Card(c.transform,"Next step",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.clear);mark.GetComponent<Image>().enabled=false;mark.sizeDelta=new Vector2(120,120);guide.mark=mark;var tip=Painted("Way pointer",128,128,(x,y)=>Mathf.Clamp01(Mathf.Min((.92f-y)*1.0f-Mathf.Abs(x-.5f)*1.25f,y-.30f+Mathf.Abs(x-.5f)*.35f)*30));
        var shade=Picture(mark,"Shade",tip,new Vector2(.5f,.5f),new Vector2(.5f,.5f));shade.rectTransform.sizeDelta=new Vector2(86,86);shade.color=new Color(.02f,.03f,.05f,.85f);var top=Picture(shade.transform,"Pointer",tip,new Vector2(.5f,.5f),new Vector2(.5f,.5f));top.rectTransform.sizeDelta=new Vector2(62,62);top.rectTransform.anchoredPosition=new Vector2(0,1);top.color=gold;guide.pointer=shade.rectTransform;
        var box=Card(mark,"Distance",new Vector2(.5f,0),new Vector2(.5f,0),new Color(.02f,.03f,.05f,.72f));box.sizeDelta=new Vector2(92,34);box.anchoredPosition=new Vector2(0,-6);guide.distance=Line(box,"0 m",Vector2.zero,Vector2.one,24,gold,TextAlignmentOptions.Center);
        var chevron=Painted("Way arrow",128,128,(x,y)=>{float line=.86f-Mathf.Abs(x-.5f)*1.1f-y;return Mathf.Clamp01(Mathf.Min(line,.30f-line)*24)*Mathf.Clamp01((.46f-Mathf.Abs(x-.5f))*30);});var m=Halo("Way arrow",new Color(1,.80f,.28f,.85f),-10);m.mainTexture=chevron;EditorUtility.SetDirty(m);var hold=Group("Arrows on the ground",root);
        guide.arrows=Enumerable.Range(0,7).Select(i=>{var g=MeshObject("Way arrow",hold,cardMesh,m);g.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;g.SetActive(false);return g.transform;}).ToArray();c.gameObject.SetActive(false);
    }

    // ---- Papers, laid out with ordinary UI because of the names on them
    static readonly List<TMP_Text> named=new List<TMP_Text>();static Texture2D paper;
    static void Pages(){var t=new Texture2D(300,256,TextureFormat.RGBA32,false);for(int y=0;y<256;y++)for(int x=0;x<300;x++){float u=(x+.5f)/300,v=(y+.5f)/256,e=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));var c=Aged(u,v,Color.white*(.94f+.06f*Mathf.PerlinNoise(u*34,v*30)),15);c*=Mathf.Lerp(.86f,1,Mathf.Clamp01(e*16));c.a=1;t.SetPixel(x,y,c);}paper=Store("Old paper",t);}
    static TMP_Text Name(TMP_Text l){if(l.text.Contains("{")||l.text.Contains("AHMED"))named.Add(l);return l;}
    static readonly Color BlueInk=new Color(.13f,.25f,.42f);
    static void PageCard(Transform parent,int page,float scale)
    {
        var size=new Vector2(600,512);var r=Card(parent,"Paper "+page,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.clear);r.sizeDelta=size;r.localScale=Vector3.one*scale;r.GetComponent<Image>().enabled=false;var shade=Card(r,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,.42f));shade.anchoredPosition=new Vector2(10,-12);var back=Picture(r,"Sheet",paper,Vector2.zero,Vector2.one);back.color=page==3?new Color(.92f,.87f,.71f):PaperC;
        void Head(string title,string under){Line(r,title,new Vector2(.055f,.855f),new Vector2(.95f,.96f),42,InkC);Name(Line(r,under,new Vector2(.055f,.795f),new Vector2(.95f,.86f),23,SoftInk));Card(r,"Rule",new Vector2(.055f,.783f),new Vector2(.945f,.789f),SoftInk);}
        void Row(int i,string small,string big,Color ink){float y=.70f-i*.145f;Line(r,small,new Vector2(.055f,y),new Vector2(.95f,y+.055f),21,SoftInk);var l=Name(Line(r,big,new Vector2(.055f,y-.075f),new Vector2(.96f,y+.005f),36,ink));l.enableAutoSizing=true;l.fontSizeMax=36;l.fontSizeMin=20;}
        void Stamp(string words,Color c){var at=new Vector2(.63f,.155f);var box=Card(r,"Stamp",at,at,Color.clear,8);box.sizeDelta=new Vector2(360,82);foreach(var (a,b) in new[]{(new Vector2(0,0),new Vector2(1,0)),(new Vector2(1,0),new Vector2(1,1)),(new Vector2(1,1),new Vector2(0,1)),(new Vector2(0,1),new Vector2(0,0))})Stroke(box,box.sizeDelta,a,b,6,c);Line(box,words,Vector2.zero,Vector2.one,42,c,TextAlignmentOptions.Center);}
        if(page==1){Head("ARRIVALS","What was signed");Row(0,"FROM","LARYNX",InkC);Row(1,"PEOPLE","5",InkC);Row(2,"SIGNED BY","{CONTACT}",BlueInk);Stamp("RECEIVED",BlueInk);}
        else if(page==2){Head("PERSONNEL FILE","What the file says");Row(0,"FROM","LARYNX",InkC);Row(1,"PEOPLE","0",RedInk);Row(2,"NOTE","NONE ARRIVED",RedInk);Stamp("CLOSED",RedInk);}
        else if(page==3){Head("WHERE TO LOOK","{HAND}");Row(0,"PLACE","Personnel records office",InkC);Row(1,"GRID","16-04",BlueInk);Row(2,"WAY OUT","1st Street, north end",InkC);}
        else{Head("SIGNAL LOG","Sent to every station");Row(0,"TO","ALL STATIONS",InkC);Row(1,"ORDER","DO NOT ANSWER {NAME}",RedInk);Row(2,"FROM","THE COMMANDER",InkC);}
    }
    static RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
    static Button Press(Transform parent,string words,float x,float y,float w,float h,Color color,float letters=25){var r=Fixed(Card(parent,words,Vector2.zero,Vector2.one,color),x,y,w,h);var i=r.GetComponent<Image>();i.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;Line(r,words,Vector2.zero,Vector2.one,letters,Color.white,TextAlignmentOptions.Center);return b;}
    static RectTransform Sheet(Canvas c,float w,float h){var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(w,h);panel.GetComponent<Image>().raycastTarget=true;return panel;}
    // All four papers and every word spoken can be read again at any time.
    static void BuildLog(Transform root,MistSite site)
    {
        var c=Overlay("Papers",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=73;var tab=Press(c.transform,"PAPERS",0,0,116,54,new Color(.03f,.055f,.08f,.82f),21);var tr=(RectTransform)tab.transform;tr.anchorMin=new Vector2(.018f,.53f);tr.anchorMax=new Vector2(.090f,.59f);tr.offsetMin=tr.offsetMax=Vector2.zero;site.logOpen=tab;
        var p=Sheet(c,1480,760);Fixed(Line(p,"PAPERS",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-480,338,460,48);site.logClose=Press(p,"CLOSE",650,336,140,56,new Color(.17f,.22f,.26f));var papers=new List<MistSite.Paper>();RectTransform Slot(string id,string name,float x,float y,float w,float h){var r=Fixed(Card(p,name,Vector2.zero,Vector2.one,Color.clear),x,y,w,h);papers.Add(new MistSite.Paper{stageId=id,page=r.gameObject});return r;}
        for(int i=1;i<=4;i++)PageCard(Slot(i==4?MistSite.Log:MistSite.Green,"Page "+i,-540+(i-1)*360,130,345,294),i,345/600f);
        void Told(string id,string name,float x,string words){var box=Slot(id,name,x,-200,690,270);box.GetComponent<Image>().color=new Color(.09f,.13f,.165f,1);var l=Line(box,words,new Vector2(.04f,.05f),new Vector2(.96f,.95f),25,new Color(.92f,.93f,.90f),TextAlignmentOptions.TopLeft);l.richText=true;l.enableWordWrapping=true;l.lineSpacing=12;named.Add(l);}
        Told("","Radio",-355,"<color=#8A97A0>South street, dawn</color>\nAHMED: Commander?\n<color=#8A97A0>Nobody answers.</color>\nAHMED: I'll find my own way.");Told(MistSite.Green,"Under the green light",355,"<color=#8A97A0>Under the green light</color>\n{CONTACT}: I signed for five from the island. The file says none arrived.\n{CONTACT}: The records don't match what happened.");
        site.log=c;site.logPanel=p.gameObject;site.papers=papers.ToArray();p.gameObject.SetActive(false);c.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("MistOpening",17);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;const float yaw=90;var hero=Actor("ahmed",actors,Start,yaw);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Phone,0,13.2),(Idle,13.2,3.8));cine.actorStaging=new[]{Still(hero,Start,yaw,Seen(Start))};
        var wide=Shot(d,"01 / The town",new Vector3(-16,25,-20),new Vector3(92,4,48),0,8,52);var near=Shot(d,"02 / No answer",new Vector3(-7.4f,2.3f,21.6f),new Vector3(-14,2.15f,23.9f),8,9,40);cine.shots=new[]{wide,near};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;Dolly(d,wide,"MistWideShot",new Vector3(-4,22,-12),0,8,true);Dolly(d,near,"MistNearShot",new Vector3(-8.6f,2.3f,22),8,9,true);
        Say(d,words,(8.8,1.4,"AHMED: Commander?"),(13.4,2.8,"AHMED: I'll find my own way."));var fill=Lamp("Fill light / only in this scene",Start+new Vector3(3.4f,3.4f,-2),new Color(.90f,.95f,1),12,9);fill.transform.SetParent(actors,true);cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static Animator StandIn(Transform parent,Vector3 at,float yaw){var a=Soldier(1,parent,at,yaw);var rifle=a.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Rifle");Object.DestroyImmediate(rifle.gameObject);a.name="Source";return a;}
    static void BuildInterludes(Transform root,MissionFlowController flow,MistSite site,NPCController[] guards)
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
        // 3. Up the tower to the lamp, then the amber glow far away.
        var red=Scene("MistRed",MistSite.Red,5,new Vector3(52.2f,0,7),20,out var text,(Stand,0,5));var d=red.director;var a=Shot(d,"03a / The red light",new Vector3(49.4f,1.5f,1),new Vector3(55.4f,9.6f,13),0,2.8,58);var b=Shot(d,"03b / The next one",new Vector3(61.6f,13.4f,14),new Vector3(110,12.6f,49),2.8,2.2,34);red.cameras=new[]{a,b};Dolly(d,a,"MistRedShot",new Vector3(49.8f,1.9f,1.8f),0,2.8,true);Fill(red,new Vector3(54,3.6f,5),new Color(1,.36f,.28f),12,9);red.keepClear=new Bounds(new Vector3(54,0,8),new Vector3(22,20,20));
        // 4 and 5 in one piece. Skip goes from one to the next.
        var amber=Scene("MistAmber",MistSite.Amber,12,new Vector3(107.4f,0,43),30,out text,(Stand,0,12));amber.parts=new[]{6f};d=amber.director;a=Shot(d,"04a / The broken road",new Vector3(103.6f,1.7f,37.6f),new Vector3(109.4f,8.2f,49),0,3.2,60);b=Shot(d,"04b / Beyond the road",new Vector3(117.6f,3.4f,55),new Vector3(147.6f,9.4f,65.6f),3.2,2.8,38);var c=Shot(d,"05 / The armoured car",new Vector3(88,2.3f,52.4f),new Vector3(124,2.2f,56.4f),6,6,40);amber.cameras=new[]{a,b,c};Dolly(d,a,"MistAmberShot",new Vector3(103.8f,2.1f,38.6f),0,3.2,true);Dolly(d,c,"MistCarShot",new Vector3(86.6f,2.2f,52),6,6,true);Fill(amber,new Vector3(108.6f,3.8f,41),new Color(1,.70f,.34f),14,10);amber.keepClear=new Bounds(new Vector3(106,0,46),new Vector3(34,20,30));site.amberScene=amber;
        // 6. She signed for five.
        Vector3 me=new Vector3(152.2f,0,69.4f);float mine=Quaternion.LookRotation(YaazAt-me).eulerAngles.y,hers=mine+180;var meet=Scene("MistYaaz",MistSite.Green,20,me,mine,out text,(Stand,0,20));d=meet.director;var away=new Vector3(172,0,66);
        MissionCinematicController.StagedActor Leaves(Animator q,float sole){Motion(d,q,(Talk,0,11.6),(Idle,11.6,1.6),(Walk,13.2,6.8));float pace=Pace(q,Walk)*q.humanScale*q.transform.lossyScale.y;var way=(away-YaazAt).normalized;var s=Place(q,YaazAt,YaazAt+way*pace*6.8f,13.2f,20,0,Seen(YaazAt));s.soleCorrection=AnimationCurve.Constant(0,30,sole);float go=Quaternion.LookRotation(way).eulerAngles.y;s.yaw=new AnimationCurve(new Keyframe(0,hers,0,0),new Keyframe(12.2f,hers,0,0),new Keyframe(13.3f,hers+Mathf.DeltaAngle(hers,go),0,0));return s;}
        var yaaz=Actor("yaaz",meet.actors.transform,YaazAt,hers);yaaz.name="Yaaz";var source=StandIn(meet.actors.transform,YaazAt,hers);meet.actorStaging=meet.actorStaging.Concat(new[]{Leaves(yaaz,.143f),Leaves(source,.208f)}).ToArray();site.stagedYaaz=yaaz;site.stagedStandIn=source;
        a=Shot(d,"06a / Under the green light",new Vector3(149.4f,2.9f,66.4f),new Vector3(154.4f,2.15f,69.6f),0,12.6,46);b=Shot(d,"06b / She goes",new Vector3(149.8f,2.8f,71.4f),new Vector3(161,2,67.6f),12.6,7.4,46);meet.cameras=new[]{a,b};Dolly(d,a,"MistYaazShot",new Vector3(150,2.8f,66),0,12.6,true);Dolly(d,b,"MistYaazLeavesShot",new Vector3(150.2f,2.7f,71.2f),12.6,7.4,true);Fill(meet,new Vector3(153.4f,4.6f,67),new Color(.42f,1,.70f),20,12);meet.keepClear=new Bounds(new Vector3(154,0,70),new Vector3(24,20,20));
        Say(d,text,(1.4,5.2,"YAAZ: I signed for five from the island. The file says none arrived."),(7.6,4,"YAAZ: The records don't match what happened."));Lay(meet,1,new Vector2(.80f,.62f),330,-4,3,4.2);Lay(meet,2,new Vector2(.80f,.62f),330,3,7.4,4.2);Lay(meet,3,new Vector2(.80f,.62f),330,-2,14,4.6);site.meeting=meet;
        // She waits there from the beginning.
        var place=Group("Waiting under the green light",root);site.yaaz=Actor("yaaz",place,YaazAt+Vector3.up*Seen(YaazAt),250);site.yaaz.name="Yaaz, waiting";site.standIn=StandIn(place,YaazAt+Vector3.up*Seen(YaazAt),250);foreach(var q in new[]{site.stagedStandIn,site.standIn})q.gameObject.SetActive(false);site.waiting=AssetDatabase.LoadAllAssetsAtPath(Stand).OfType<AnimationClip>().First(q=>!q.name.StartsWith("__preview__"));
        // 7. Past the sign and into the fog.
        var end=Scene("MistOwnWay","",7,new Vector3(30.4f,0,108),0,out text,(Walk,0,7));d=end.director;a=Shot(d,"07 / His own way",new Vector3(27.6f,2.7f,101.8f),new Vector3(31.8f,2.5f,113),0,7,50);end.cameras=new[]{a};Dolly(d,a,"MistOwnWayShot",new Vector3(28,2.8f,103.4f),0,7,true);var walk=end.gameObject.AddComponent<CinematicWalk>();walk.closing=end;walk.clipSpeed=Pace(end.playerActor,Walk);walk.lower=.085f;float far=walk.clipSpeed*end.playerActor.humanScale*end.playerActor.transform.lossyScale.y*7;walk.legs=new[]{new CinematicWalk.Leg{start=0,stop=7,slow=0,until=7.2f,end=new Vector3(30.4f,0,107+far),yaw=0,look=1.2f}};Fill(end,new Vector3(28.6f,3.8f,108),new Color(.88f,.94f,1),12,10);end.keepClear=new Bounds(new Vector3(30,0,110),new Vector3(24,20,30));
        flow.interludes=new[]{red,amber,meet};flow.closing=end;foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
