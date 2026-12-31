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

// The guards, the six steps, the papers and the cutscenes.
public static partial class PanicReconstruction
{
    // The first ordinary walk that is a real human motion on the spot; the careful walk of the levels before is the last choice.
    static string walkClip;static string Walk{get{if(walkClip!=null)return walkClip;var probe=Group("Walk probe",null);var who=Actor("ahmed",probe,Start,0);var told="";foreach(var q in new[]{"Assets/Model/Character/1toonteen/Model/Female Walk.fbx","Assets/SoldierAnimationPack/Animations/Characters/Soldier/Soldier@Walk_Heavy.fbx","Assets/Model/Animations/TTBWalk2.FBX",Creep}){var c=AssetDatabase.LoadAllAssetsAtPath(q).OfType<AnimationClip>().FirstOrDefault(k=>!k.name.StartsWith("__preview__"));if(c==null||!c.isHumanMotion){told+=q+" is no human motion\n";continue;}float v=0;try{v=Pace(who,q);}catch(InvalidOperationException){}told+=q+" pace "+v.ToString("F2")+"\n";if(v>.5f&&v<2.4f&&walkClip==null)walkClip=q;}Object.DestroyImmediate(probe.gameObject);File.WriteAllText(Evidence+"/walk.txt",told+walkClip);return walkClip??=Creep;}}
    const string Stroll="Assets/Model/Animations/TTBWalk2.FBX";
    const int Late=13;
    static readonly (string area,Vector3[] route)[] Posts={
        ("G1 lobby",L(24.4f,36.4f,12,36.4f,5,38.4f)),("G2 open office, torch",L(37,31.2f,54,31.2f,56.2f,23)),("G3 public shelves",L(56.6f,9.6f,74,9.6f,74.4f,20)),("G4 west and south corridor",L(32.4f,56.8f,31.6f,40,44,36.2f)),("G5 north corridor",L(47,57.6f,62,57.6f,76,57.6f)),("G6 east corridor",L(90.4f,55,90.4f,36.6f,79,36.2f)),
        ("G7 supervisor",L(73,69.6f,64.6f,72.4f,74,85.4f)),("G8 restricted records, torch",L(98.6f,80,98.6f,67.4f,126.6f,67.4f,128,80,144,78)),("G9 plant room",L(121,12,140,12,143,24)),("G10 staff room",L(23,24,23,7.4f,7,7.4f)),("G11 meeting room",L(55,65,55.4f,83.6f,35,83.6f)),("G12 old files",L(21,65.4f,21,76.4f,7,77.4f)),("G13 bridge",L(66,36.4f,66,47,66,55.4f)),
        ("G14 service corridor",L(92,38.4f,108,38.4f,128,38)),("G15 print room",L(81,28,82,20,104,21.4f))};
    // Where they turn their heads: first point, then last point.
    static readonly float[][][] Turns={
        new[]{new[]{90f,180},new[]{180f,120}},new[]{new[]{200f,270},new[]{200f,310}},new[]{new[]{270f,330},new[]{0f,60}},new[]{new[]{0f,90},new[]{90f,180}},new[]{new[]{270f,200},new[]{90f,20}},new[]{new[]{0f,270},new[]{180f,270}},
        new[]{new[]{180f,250},new[]{0f,300}},new[]{new[]{0f,270},new[]{90f,0}},new[]{new[]{270f,180},new[]{0f,330}},new[]{new[]{180f,270},new[]{0f,60}},new[]{new[]{270f,330},new[]{180f,120}},new[]{new[]{180f,270},new[]{90f,150}},new[]{new[]{180f,120},new[]{0f,60}},new[]{new[]{270f,0},new[]{90f,0}},new[]{new[]{0f,270},new[]{90f,180}}};
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<Posts.Length;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,8);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));
            // Glass stops people, not eyes.
            var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask=(f.obstacleMask|1)&~(1<<Glass);f.sightHeight=1.6f;f.viewRadius=Sight;f.viewAngle=100;f.ignoresDark=i==1||i==7;{var so=new SerializedObject(g);var mask=so.FindProperty("bodyObstructionMask");mask.intValue&=~(1<<Glass);so.ApplyModifiedPropertiesWithoutUndo();}
            for(int k=0;k<2;k++)looks.Add(new GuardLookouts.Look{stop=ws[k*(Posts[i].route.Length-1)],yaw=Turns[i][k],hold=new[]{3.4f,2.8f}});
        }
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));
        // The last two come up in the elevator later.
        for(int i=0;i<2;i++){var g=crew[Late+i];g.transform.position=Floor(LateAt[i])+Vector3.up*g.GetComponent<NavMeshAgent>().baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.Euler(0,90,0);}return crew.ToArray();
    }
    static readonly Vector3[] LateAt={new Vector3(4.4f,0,50.4f),new Vector3(5,0,46.6f)};
    static partial void PopulateMission(){Pages();var guards=Patrols();foreach(var g in guards)Require(g.gameObject.activeInHierarchy,g.name+" is switched off");BuildMission(All<PlayerScript>().Single(),guards);for(int i=0;i<2;i++)guards[Late+i].gameObject.SetActive(false);}
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_016";e.FindPropertyRelative("displayName").stringValue="PERFORMANCE REVIEW PANIC";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=16;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="The top floor of a government tower, at night. Find out what they wrote about Rook, and what they wrote it over.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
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
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="PERFORMANCE REVIEW PANIC";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,90,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        var tables=Point("Reading tables",TablesAt);tables.position=TablesAt+Vector3.up*2.4f;
        flow.stages=new[]{
            Stage(PanicSite.File,true,Point("Brown shelves",FileAt),"Take the file",2.4f,Objective("01 / Public record","Find {He}'s file")),
            Stage(PanicSite.Key,true,Point("Staff table",KeyAt),"Take the key",2.4f,Objective("02 / Drawer key","Find the supervisor’s key: staff room")),
            Stage(PanicSite.Pass,true,Point("Supervisor’s desk",PassAt),"Take the pass",2.4f,Objective("02 / Pass","Get a pass for the restricted room"),PanicSite.Key),
            Stage(PanicSite.Alarm,true,Point("Alarm cabinet",AlarmAt),"Cut the alarm",2.6f,Objective("04 / Alarm","Cut the shelf alarm: plant room"),PanicSite.Pass),
            Stage(PanicSite.Custody,true,Point("Grey shelves",CustodyAt),"Take the record",2.4f,Objective("03 / Custody record","Find the custody record"),PanicSite.Pass,PanicSite.Alarm),
            Stage(PanicSite.Compare,true,tables,null,.1f,Objective("04 / Two records","Compare the two records"),PanicSite.File,PanicSite.Custody),
            Stage(PanicSite.Order,true,Point("Copier tray",OrderAt),"Take the paper",2.4f,Objective("05 / Signature","Find who signed it: print room"),PanicSite.Compare),
            Stage(PanicSite.Send,true,Point("Supervisor’s computer",SendAt),"Send the records",2.6f,Objective("08 / Send","Send the records out: supervisor’s computer"),PanicSite.Order),
            Stage(PanicSite.Motor,true,Point("Cradle motor",MotorAt),"Start the motor",2.6f,Objective("09 / Motor","Start the window cradle: plant room"),PanicSite.Send),
            Stage(PanicSite.Minutes,false,Point("Meeting table",MinutesAt),"Read the notes",2.6f,Objective("Optional / meeting notes","Optional: read the meeting notes.")),
            Stage(PanicSite.Roster,false,Point("Old desk",RosterAt),"Read the roster",2.6f,Objective("Optional / old roster","Optional: read the old roster."))};
        foreach(var (id,seconds) in new[]{(PanicSite.File,1.2f),(PanicSite.Pass,1.5f),(PanicSite.Alarm,3f),(PanicSite.Custody,2f),(PanicSite.Order,1.5f),(PanicSite.Send,4f),(PanicSite.Motor,3f)})flow.stages.Single(s=>s.objectiveId==id).holdSeconds=seconds;
        flow.complications=Array.Empty<MissionComplication>();
        var gate=Group("Extraction / window cleaners’ cradle",root);gate.position=ExitAt+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(3,3,6);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;flow.extraction=exit;
        flow.extractionBriefing=Objective("06 / Way out","Find another way down");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var early=guards.Take(Late).ToArray();var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=early;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();
        var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;var rules=root.gameObject.AddComponent<MissionLightRules>();rules.player=player;rules.darkSight=.5f;rules.zones=zones.ToArray();
        var site=root.gameObject.AddComponent<PanicSite>();site.flow=flow;site.lookouts=lookouts;site.rules=rules;site.prompt=prompt;site.switches=switches.ToArray();foreach(var s in switches){s.flow=flow;s.lookouts=lookouts;}
        site.ceilings=ceilings;site.elevator=lift;site.floorNumbers=floorNumbers.ToArray();site.power=power.ToArray();site.elevatorFronts=fronts.ToArray();site.passDoor=passDoor;site.insideDoor=insideDoor;site.passDoorAt=passSide;site.insideDoorAt=insideSide;site.lockedLamp=lockedLamp;site.openLamp=openLamp;site.tables=tables;site.cradle=cradle;site.late=guards.Skip(Late).ToArray();site.lateAt=LateAt.Select(Floor).ToArray();
        site.onTable=new[]{TablePaper("Public file on the table",new Vector3(137.4f,1.47f,64.4f),PaperC,-8),TablePaper("Custody record on the table",new Vector3(138.4f,1.47f,69.6f),new Color(.80f,.88f,.90f),6)};
        // Real lights: the ceilings, a faint one over the player. Two are left for cutscenes.
        site.glow=Lamp("Light on the player",Start+new Vector3(0,4.6f,-1.2f),new Color(.86f,.92f,1),8,9);
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(.72f,.80f,.90f));rim.SetFloat("_Power",2.6f);EditorUtility.SetDirty(rim);site.rim=rim;site.torchBearers=new[]{guards[1],guards[7]};site.torches=site.torchBearers.Select(Torch).ToArray();
        named.Clear();BuildEye(root,site);BuildLog(root,site);BuildCompare(root,site);File.Delete(Evidence+"/feet.txt");BuildOpening(root,cine);BuildFight(root,cine);MoreWork(site,flow);BuildInterludes(root,flow,site,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=PanicSite.Compare;save.saveAfterSequence=site.records;save.laterSaves=new[]{new MissionCheckpoint.LaterSave{objectiveId=PanicSite.Send}};save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();site.save=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=10;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=PanicSite.File,text="PUBLIC FILE / ANYONE CAN READ THIS\n"+Gold+"“NAME: {HIM}. STATUS: DEAD.\nBODY: NOT FOUND.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=PanicSite.Custody,text="CUSTODY RECORD / RESTRICTED\n"+Gold+"“FROM: LARYNX, AFTER 19 DAYS. ARRIVED: 5, FILED AS EQUIPMENT.\n{HIM}: ALIVE. SIXTH PERSON: ESCAPED. HELD NOW AT: ■■■■■■■■”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=PanicSite.Order,text="SIGNED AUTHORIZATION\n"+Gold+"“MOVE: 5, AS SUPPLIES. ROUTE: VEIN.\nSIGNED FOR: THE DIRECTORATE.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=PanicSite.Send,text="SENT\n"+Gold+"“2 RECORDS, 1 ORDER.\nA COPY IS OUTSIDE THE BUILDING.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=PanicSite.Minutes,text="MEETING NOTES / DO NOT COPY\n"+Gold+"“POINT 1: THE FILE SAYS DEAD.\nPOINT 2: NOBODY ASKS WHY.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=PanicSite.Roster,text="OLD ROSTER / NEVER CHANGED\n"+Gold+"“FIELD UNIT 4. PEOPLE: 6.\n{HIM}: ON DUTY.”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        site.banner=Overlay("A short line",root,out var words,null);site.bannerWords=words;site.banner.sortingOrder=69;{var b=(RectTransform)words.transform.parent;b.anchorMin=new Vector2(.32f,.70f);b.anchorMax=new Vector2(.68f,.77f);foreach(var g in site.banner.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.banner.gameObject.SetActive(false);}
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=PanicSite.Roster;mastery.routeId=PanicSite.Compare;mastery.timeTargetSeconds=1320;mastery.optionalIntelLabel="Old roster";mastery.routeLabel="Both records";mastery.timeTargetLabel="Under 22:00";
        mastery.narrativeHandoff="{He} is dead in the public file and came in alive in the custody record. The order names a route that is still open: VEIN.";mastery.completionObjective="You have both records and the signed order.\nNext: the route called VEIN.";manager.missionMastery=mastery;site.mastery=mastery;
        foreach(var (n,at,size) in new[]{("Lobby",new Vector3(13,0,50),new Vector2(24,26)),("Open office",new Vector3(42,0,17),new Vector2(26,30)),("Public records",new Vector3(65,0,14),new Vector2(20,24)),("Bridge",new Vector3(66,0,47),new Vector2(6,16)),("Supervisor",new Vector3(76,0,76),new Vector2(28,26)),("Restricted records",new Vector3(122,0,62),new Vector2(50,44)),("Print room",new Vector3(94,0,20),new Vector2(28,28)),("Plant room",new Vector3(130,0,18),new Vector2(36,32)),("Old files",new Vector3(13,0,76),new Vector2(24,26)),("Meeting room",new Vector3(44,0,76),new Vector2(28,26)),("Staff room",new Vector3(13,0,15),new Vector2(24,26))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues",root);foreach(var k in flow.stages.Where(s=>s.objectiveId!=PanicSite.Compare))CampaignReadabilityAuthoring.AddCue(cues,flow,k.destination,new[]{k.objectiveId},false,false,CampaignReadabilityAuthoring.CueMaterial());foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        site.named=named.ToArray();flow.ValidatePlan();ConfigureGameplayCamera();var main=Camera.main;main.clearFlags=CameraClearFlags.SolidColor;main.backgroundColor=Night;main.cullingMask|=1<<Glass;
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,q) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=q;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }
    static GameObject TablePaper(string name,Vector3 at,Color c,float yaw){var g=Box(name,world,at,new Vector3(1.0f,.04f,1.3f),Material("Paper "+ColorUtility.ToHtmlStringRGB(c),c),false,yaw);g.isStatic=false;return g;}

    // ---- Papers, laid out with ordinary UI because of the names on them
    static readonly List<TMP_Text> named=new List<TMP_Text>();static Texture2D paper;
    static void Pages(){var t=new Texture2D(300,256,TextureFormat.RGBA32,false);for(int y=0;y<256;y++)for(int x=0;x<300;x++){float u=(x+.5f)/300,v=(y+.5f)/256,e=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));var c=Aged(u,v,Color.white*(.94f+.06f*Mathf.PerlinNoise(u*34,v*30)),15);c*=Mathf.Lerp(.86f,1,Mathf.Clamp01(e*16));c.a=1;t.SetPixel(x,y,c);}paper=Store("Old paper",t);}
    static TMP_Text Name(TMP_Text l){if(l.text.Contains("{")||l.text.Contains("AHMED"))named.Add(l);return l;}
    static readonly Color BlueInk=new Color(.13f,.25f,.42f);
    // Returns the big line of every row, in order, so that two of them can be tapped.
    static TMP_Text[] PageCard(Transform parent,int page,float scale)
    {
        var size=new Vector2(600,512);var r=Card(parent,"Paper "+page,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.clear);r.sizeDelta=size;r.localScale=Vector3.one*scale;r.GetComponent<Image>().enabled=false;var shade=Card(r,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,.42f));shade.anchoredPosition=new Vector2(10,-12);var back=Picture(r,"Sheet",paper,Vector2.zero,Vector2.one);back.color=page==2?new Color(.84f,.88f,.90f):page==4?new Color(.92f,.87f,.71f):PaperC;var big=new List<TMP_Text>();
        void Head(string title,string under){Line(r,title,new Vector2(.055f,.855f),new Vector2(.95f,.96f),42,InkC);Line(r,under,new Vector2(.055f,.795f),new Vector2(.95f,.86f),23,SoftInk);Card(r,"Rule",new Vector2(.055f,.783f),new Vector2(.945f,.789f),SoftInk);}
        void Row(int i,string small,string words,Color ink,float step=.145f){float y=.70f-i*step;Name(Line(r,small,new Vector2(.055f,y),new Vector2(.95f,y+.055f),21,SoftInk));var l=Name(Line(r,words,new Vector2(.055f,y-.075f),new Vector2(.96f,y+.005f),34,ink));l.enableAutoSizing=true;l.fontSizeMax=34;l.fontSizeMin=18;big.Add(l);}
        void Stamp(string words,Color c){var at=new Vector2(.63f,.155f);var box=Card(r,"Stamp",at,at,Color.clear,8);box.sizeDelta=new Vector2(360,82);foreach(var (a,b) in new[]{(new Vector2(0,0),new Vector2(1,0)),(new Vector2(1,0),new Vector2(1,1)),(new Vector2(1,1),new Vector2(0,1)),(new Vector2(0,1),new Vector2(0,0))})Stroke(box,box.sizeDelta,a,b,6,c);Line(box,words,Vector2.zero,Vector2.one,42,c,TextAlignmentOptions.Center);}
        if(page==1){Head("PUBLIC FILE","Anyone in the building can read this");Row(0,"NAME","{HIM}",InkC);Row(1,"STATUS","DEAD",RedInk);Row(2,"BODY","NOT FOUND",RedInk);Stamp("CLOSED",RedInk);}
        else if(page==2){Head("CUSTODY RECORD","Restricted");Row(0,"FROM","LARYNX, after 19 days",InkC,.138f);Row(1,"ARRIVED","5, filed as equipment",InkC,.138f);Row(2,"{HIM}","ALIVE",BlueInk,.138f);Row(3,"SIXTH PERSON","ESCAPED",BlueInk,.138f);Line(r,"HELD NOW AT",new Vector2(.055f,.148f),new Vector2(.95f,.203f),21,SoftInk);Card(r,"Black bar",new Vector2(.055f,.062f),new Vector2(.68f,.132f),new Color(.09f,.09f,.09f));}
        else if(page==3){Head("AUTHORIZATION","Print room, to be shredded");Row(0,"MOVE","5, as supplies",InkC);Row(1,"ROUTE","VEIN",BlueInk);Row(2,"SIGNED FOR","THE DIRECTORATE",RedInk);Stamp("APPROVED",RedInk);}
        else{Head("OLD ROSTER","Never changed");Row(0,"TEAM","FIELD UNIT 4",InkC);Row(1,"PEOPLE","6",InkC);Row(2,"{HIM}","ON DUTY",BlueInk);}
        return big.ToArray();
    }
    // The two records side by side. Every line can be tapped; only two of them answer.
    static void BuildCompare(Transform root,PanicSite site)
    {
        var c=Overlay("Two records",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=76;var veil=Card(c.transform,"Behind",Vector2.zero,Vector2.one,new Color(.01f,.02f,.03f,.72f));veil.GetComponent<Image>().raycastTarget=true;Fixed(Line(c.transform,"Tap the two lines that do not match",Vector2.zero,Vector2.one,34,Color.white,TextAlignmentOptions.Center).rectTransform,0,372,1200,52);
        (Button,Image) Tap(TMP_Text l){l.raycastTarget=true;l.ForceMeshUpdate();var mark=Card(l.transform,"Found",Vector2.zero,new Vector2(.34f,1),new Color(1,.80f,.20f,.42f));mark.GetComponent<Image>().enabled=false;var b=l.gameObject.AddComponent<Button>();b.transition=Selectable.Transition.None;b.targetGraphic=l;return (b,mark.GetComponent<Image>());}
        RectTransform Side(float x,float turn){var s=Fixed(Card(c.transform,"Side",Vector2.zero,Vector2.one,Color.clear),x,14,660,564);s.localRotation=Quaternion.Euler(0,0,turn);return s;}
        var one=PageCard(Side(-355,1.2f),1,1.1f);var two=PageCard(Side(355,-1.2f),2,1.1f);foreach(var l in one.Concat(two)){var (b,mark)=Tap(l);if(l==one[1]){site.dead=b;site.deadMark=mark;}if(l==two[2]){site.alive=b;site.aliveMark=mark;}}
        site.later=Press(c.transform,"LATER",0,-372,220,60,new Color(.17f,.22f,.26f));site.compare=c;c.gameObject.SetActive(false);
    }
    static RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
    static Button Press(Transform parent,string words,float x,float y,float w,float h,Color color,float letters=25){var r=Fixed(Card(parent,words,Vector2.zero,Vector2.one,color),x,y,w,h);var i=r.GetComponent<Image>();i.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;Line(r,words,Vector2.zero,Vector2.one,letters,Color.white,TextAlignmentOptions.Center);return b;}
    static RectTransform Sheet(Canvas c,float w,float h){var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(w,h);panel.GetComponent<Image>().raycastTarget=true;return panel;}
    // All four papers and the one line spoken can be read again at any time.
    static void BuildLog(Transform root,PanicSite site)
    {
        var c=Overlay("Papers",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=73;var tab=Press(c.transform,"PAPERS",0,0,116,54,new Color(.03f,.055f,.08f,.82f),21);var tr=(RectTransform)tab.transform;tr.anchorMin=new Vector2(.018f,.53f);tr.anchorMax=new Vector2(.090f,.59f);tr.offsetMin=tr.offsetMax=Vector2.zero;site.logOpen=tab;
        var p=Sheet(c,1480,640);Fixed(Line(p,"PAPERS",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-480,278,460,48);site.logClose=Press(p,"CLOSE",650,276,140,56,new Color(.17f,.22f,.26f));var papers=new List<PanicSite.Paper>();RectTransform Slot(string id,string name,float x,float y,float w,float h){var r=Fixed(Card(p,name,Vector2.zero,Vector2.one,Color.clear),x,y,w,h);papers.Add(new PanicSite.Paper{stageId=id,page=r.gameObject});return r;}
        var ids=new[]{PanicSite.File,PanicSite.Custody,PanicSite.Order,PanicSite.Roster};for(int i=0;i<4;i++)PageCard(Slot(ids[i],"Page "+(i+1),-540+i*360,70,345,294),i+1,345/600f);
        {var box=Slot(PanicSite.Compare,"At the reading tables",0,-200,1410,150);box.GetComponent<Image>().color=new Color(.09f,.13f,.165f,1);var l=Line(box,"<color=#8A97A0>At the reading tables</color>\nAHMED: They rewrote the casualty report.",new Vector2(.03f,.08f),new Vector2(.97f,.92f),27,new Color(.92f,.93f,.90f),TextAlignmentOptions.TopLeft);l.richText=true;l.lineSpacing=12;named.Add(l);}
        site.log=c;site.logPanel=p.gameObject;site.papers=papers.ToArray();p.gameObject.SetActive(false);c.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("PanicOpening",13.5);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        // The doors open on two guards. The opening halts there for the fight, and goes on with the player alone on the floor.
        const float turn=6.9f,doors=7.3f,after=9.3f,all=13.5f;var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;var cab=new Vector3(-2.9f,0,48.9f);const float yaw=128;var hero=Actor("ahmed",actors,cab,yaw);hero.name="Ahmed";cine.playerActor=hero;
        Motion(d,hero,(Stand,0,all));var way=Place(hero,cab,Start,after,after+.01f,yaw,Seen(Start));way.yaw=new AnimationCurve(new Keyframe(0,yaw,0,0),new Keyframe(turn,yaw,0,0),new Keyframe(doors+.4f,90,0,0));cine.actorStaging=new[]{way};
        for(int i=0;i<2;i++){var at=i==0?new Vector3(FightAt.x+2.84f,0,FightAt.z):new Vector3(15.4f,0,52.6f);var man=Soldier(ModelOf(FightMen[i]),actors,at,270);var rifle=man.GetBoneTransform(HumanBodyBones.RightHand).Find("Rifle");if(rifle!=null)Object.DestroyImmediate(rifle.gameObject);Motion(d,man,(Stand,0,all));cine.actorStaging=cine.actorStaging.Append(Place(man,at,new Vector3(-60,0,-60),after,after+.01f,270,Seen(at))).ToArray();}
        var near=Shot(d,"01 / The elevator",new Vector3(-.75f,2.35f,47.2f),new Vector3(-3.3f,2.35f,50.3f),0,doors,56);var wide=Shot(d,"02 / The doors open",new Vector3(-4.75f,2.75f,50.5f),new Vector3(10,1.6f,48.3f),doors,after-doors,60);var alone=Shot(d,"03 / The top floor",new Vector3(7.2f,2.5f,46.6f),new Vector3(2.6f,2.2f,49.3f),after,all-after,46);cine.shots=new[]{near,wide,alone};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;
        Dolly(d,near,"PanicCabShot",new Vector3(-.95f,2.35f,47.5f),0,doors,true);Dolly(d,wide,"PanicFloorShot",new Vector3(-3.4f,2.7f,50.3f),doors,after-doors,true);Dolly(d,alone,"PanicAloneShot",new Vector3(6.4f,2.45f,46.9f),after,all-after,true);
        Say(d,words);var fill=Lamp("Fill light / only in this scene",new Vector3(-1.6f,4.2f,48),new Color(1,.95f,.86f),9,8);fill.transform.SetParent(actors,true);cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,PanicSite site,NPCController[] guards)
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
        var early=guards.Take(Late).ToArray();
        // 3. Between the brown shelves.
        var file=Scene("PanicFile",PanicSite.File,5,new Vector3(64.4f,0,22.7f),70,out var text,(Stand,0,5));var d=file.director;var a=Shot(d,"03 / The public file",new Vector3(58.6f,2.6f,22.1f),new Vector3(66,2.0f,22.9f),0,5,48);file.cameras=new[]{a};Dolly(d,a,"PanicFileShot",new Vector3(59.4f,2.6f,22.2f),0,5,true);Fill(file,new Vector3(62.6f,4.2f,22.6f),new Color(1,.88f,.72f),11,9);Lay(file,1,new Vector2(.22f,.60f),360,-4,.7,4.2);file.keepClear=new Bounds(new Vector3(65,0,20),new Vector3(26,20,24));file.guards=early;
        // 4 and 5 in one piece: the two records, then the bell. Skip goes from one to the next.
        var two=Scene("PanicRecords",PanicSite.Compare,23,TablesAt,78,out text,(Stand,0,23));two.parts=new[]{15f};d=two.director;a=Shot(d,"04 / Two records",new Vector3(130.4f,2.7f,67.2f),new Vector3(141,2.3f,67),0,15,50);var b=Shot(d,"05 / The bell",new Vector3(11.4f,2.5f,44.6f),new Vector3(0,2.3f,49.6f),15,8,48);two.cameras=new[]{a,b};Dolly(d,a,"PanicRecordsShot",new Vector3(131.8f,2.6f,67.1f),0,15,true);Dolly(d,b,"PanicBellShot",new Vector3(10.6f,2.5f,45.0f),15,8,true);Fill(two,new Vector3(135.6f,4.2f,66),new Color(.90f,.95f,1),12,10);Fill(two,new Vector3(-1.8f,4.2f,49),new Color(1,.96f,.88f),16,10);
        Lay(two,1,new Vector2(.22f,.62f),350,-4,1.2,13.4);Lay(two,2,new Vector2(.78f,.62f),350,4,3.4,11.2);Say(d,text,(8.2,4.4,"AHMED: They rewrote the casualty report."));two.keepClear=new Bounds(new Vector3(138,0,67),new Vector3(30,20,30));two.guards=early;site.records=two;
        for(int i=0;i<2;i++)
        {
            var from=new Vector3(-3.0f,0,i==0?49.9f:48.1f);var to=LateAt[i];var man=Soldier(i,two.actors.transform,from,90);var sway=Pace(man,Walk)*man.humanScale*man.transform.lossyScale.y;var line=to-from;float leave=17+i*.7f,take=line.magnitude/sway,face=Quaternion.LookRotation(line).eulerAngles.y;Motion(d,man,(Stand,0,leave),(Walk,leave,take),(Stand,leave+take,Mathf.Max(.1f,23-leave-take)));var s=Place(man,from,to,leave,leave+take,face,Seen(to));two.actorStaging=two.actorStaging.Append(s).ToArray();
        }
        // 6. At the copier.
        var sign=Scene("PanicSignature",PanicSite.Order,6,new Vector3(95.6f,0,28.4f),18,out text,(Stand,0,6));d=sign.director;a=Shot(d,"06 / The signature",new Vector3(91.6f,2.8f,24.4f),new Vector3(96.4f,2.0f,30.2f),0,6,48);sign.cameras=new[]{a};Dolly(d,a,"PanicSignatureShot",new Vector3(92.2f,2.7f,25),0,6,true);Fill(sign,new Vector3(94,4.2f,27),new Color(.92f,.96f,1),11,9);Lay(sign,3,new Vector2(.22f,.60f),360,-4,.8,5);sign.keepClear=new Bounds(new Vector3(95,0,26),new Vector3(26,20,18));
        // 7. Down the wet face of the tower.
        var end=Scene("PanicWayDown","",9,new Vector3(152.7f,0,18.5f),96,out text,(Stand,0,9));d=end.director;a=Shot(d,"07 / Another way down",new Vector3(158.8f,3.2f,7.4f),new Vector3(152.4f,-1.6f,21),0,9,56);end.cameras=new[]{a};Dolly(d,a,"PanicWayDownShot",new Vector3(159.4f,-1.6f,8.4f),0,9,true);Fill(end,new Vector3(156.4f,2.4f,14.6f),new Color(.72f,.84f,1),16,14);end.keepClear=new Bounds(new Vector3(150,0,18),new Vector3(24,20,20));
        flow.interludes=new[]{file,two,sign};flow.closing=end;foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
