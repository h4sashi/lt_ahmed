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

// The guards, the objectives, the doors, the records, the tower light and the cutscenes.
public static partial class VeiledReconstruction
{
    // Name, line walked there and back, and the seconds a guard stands at its first and its last point.
    static readonly (string area,Vector3[] route,float first,float last)[] Posts={
        ("G1 west gate",L(33,31,33,41,33,52),10,10),("G2 lane west, torch",L(60,41,72,44,84,40),10,10),("G3 lane middle",L(92,40,104,44.6f,114,40),10,10),("G4 lane east",L(124,41,136,44,146,41),10,10),("G5 apron west",L(54,79,70,79.6f,84,79),10,10),("G6 apron east",L(112,79,128,80,146,78),10,10),("G7 east side",L(153.4f,68,152.6f,56,154,48),10,10),("G8 bush",L(182,22,190,16,178,11),10,10),
        ("T1 search, lane, torch",L(104,37.6f,126,46,144,37),7,7),("T2 search, bush edge",L(160,36,166,33,161,30),7,7),("T3 search, hangars",L(154,78,164,79,172,79),7,7),
        // Asked for on 30 December 2026: more of them. The officer carries the keys of all containers.
        ("G9 duty officer, keys",L(44,55,45.4f,63,42,71),9,9),("G10 barracks",L(6,30,14,30.8f,25,30.6f),9,9),("G11 fence path",L(66,10,83,9.6f,100,10.8f),9,9),("G12 warehouse",L(174.6f,40.4f,184,39.4f,194,40.6f),9,9),("G13 runway, east",L(160,88,161,98,158.6f,106),9,9),("G14 north side",L(72,112.6f,84,113,96,112.4f),9,9),
        ("T4 search, tower",L(30,57,30.4f,66,28,72.6f),7,7),("T5 search, runway west",L(46,90,60,92,74,90),7,7)};
    // The five who come after the refusal, in the order in which they walk in.
    static readonly int[] Team={8,9,10,17,18};
    // Where they turn their heads: first point, then last point.
    static readonly float[][][] Turns={
        new[]{new[]{180f,250},new[]{0f,60}},new[]{new[]{270f,200},new[]{90f,150}},new[]{new[]{270f,330},new[]{90f,30}},new[]{new[]{270f,200},new[]{90f,150}},new[]{new[]{270f,180},new[]{90f,20}},new[]{new[]{270f,200},new[]{90f,150}},new[]{new[]{0f,60},new[]{180f,240}},new[]{new[]{40f,310},new[]{270f,200}},
        new[]{new[]{270f,330},new[]{90f,150}},new[]{new[]{0f,300},new[]{200f,120}},new[]{new[]{270f,180},new[]{90f,20}},
        new[]{new[]{180f,130},new[]{0f,50}},new[]{new[]{270f,200},new[]{90f,30}},new[]{new[]{270f,340},new[]{90f,20}},new[]{new[]{270f,200},new[]{90f,160}},new[]{new[]{180f,250},new[]{0f,290}},new[]{new[]{270f,200},new[]{90f,170}},new[]{new[]{180f,90},new[]{0f,70}},new[]{new[]{270f,340},new[]{90f,30}}};
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<Posts.Length;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,8);ws[0].idleDuration=Posts[i].first;ws[2].idleDuration=Posts[i].last;g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.viewRadius=10;f.viewAngle=90;f.ignoresDark=i==1||i==8;
            for(int k=0;k<2;k++){float stay=k==0?Posts[i].first:Posts[i].last;looks.Add(new GuardLookouts.Look{stop=ws[k*2],yaw=Turns[i][k],hold=new[]{stay*.55f,stay*.45f}});}
        }
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission()
    {
        Pages();var guards=Patrols();foreach(var g in guards)Require(g.gameObject.activeInHierarchy,g.name+" is switched off");BuildMission(All<PlayerScript>().Single(),guards);
    }
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_014";e.FindPropertyRelative("displayName").stringValue="VEILED SURGE";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=14;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="Cross a dusty airfield at dusk, read two signs to find one container among eighteen, open the record, and get out under the tower light.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        Catalog();var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var q in All<DialogueManager>()){q.enabled=false;q.dialogueOnEnd=new UnityEvent();q.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var q in All<PlayableDirector>()){q.playOnAwake=false;q.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="VEILED SURGE";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,25,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        MissionStage Held(MissionStage s,float seconds){s.holdSeconds=seconds;return s;}
        const string First="01 / Find the container with the records",Second="02 / Read the record",Third="03 / Get away from the team",Last="04 / Reach the trees north of the runway";
        var parked=new Vector3(100,400,41);Transform High(string name,Vector3 over){var t=Group(name,root);t.position=over+Vector3.up*400;return t;}
        var doorPoint=Group("The right door / shown only when the player stands at it",root);doorPoint.position=parked;var desk=Point("Desk",DeskAt);var scanner=Point("Scanner",ScannerAt);var east=High("East end of the lane / the site decides",LaneEnd);var shelves=Six(VeiledSite.Shelf,6);
        flow.stages=new[]{
            Held(Stage(VeiledSite.Door,true,doorPoint,"Open 16",3,Objective("01 / Door",First),VeiledSite.LockKey,VeiledSite.Alarms),3),
            Stage(VeiledSite.Read,true,High("The record / the site decides",DeskAt),null,.001f,Objective("02 / Record",Second),shelves),
            Stage(VeiledSite.Quiet,true,High("The quiet way / never needed",new Vector3(110,0,49)),null,.001f,Objective("03 / Leave",Third),VeiledSite.Read),
            Stage(VeiledSite.Lose,true,east,null,.001f,Objective("03 / Lose the team",Third),VeiledSite.Quiet),
            Held(Stage(VeiledSite.Copy,false,scanner,"Copy the file",3,Objective("Optional / second copy","Optional: make a second copy at the scanner."),VeiledSite.Read),5),
            Stage(VeiledSite.Unseen,false,High("Unseen / the site decides",ExitAt),null,.001f,Objective("Unseen","Nobody saw you leave."),VeiledSite.Read),
            Stage(VeiledSite.Wrong,false,High("Wrong door / the site decides",LaneEnd),null,.001f,Objective("Wrong door","That was not the one."))}
            .Concat(WorkStages(root,Objective)).ToArray();
        var change=root.gameObject.AddComponent<MissionComplication>();change.afterStageId=VeiledSite.Read;change.supersededStageId=VeiledSite.Quiet;change.replacementStageId=VeiledSite.Lose;flow.complications=new[]{change};
        var gate=Group("Extraction / trees north of the runway",root);gate.position=ExitAt+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(8,3,4);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.localPosition=Vector3.down*.7f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("VeiledExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;Words("EXTRACT",beacon,gate.position+Vector3.up*2,Quaternion.Euler(40,0,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("04 / Get out",Last);manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!=VeiledSite.Quiet).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;
        var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;var rules=root.gameObject.AddComponent<MissionLightRules>();rules.player=player;rules.zones=lamps.Where(l=>l.zone!=null).Select(l=>l.zone).Append(sweep.zone).ToArray();sweep.flow=flow;sweep.lookouts=lookouts;
        var site=root.gameObject.AddComponent<VeiledSite>();site.flow=flow;site.lookouts=lookouts;site.rules=rules;site.prompt=prompt;site.sweep=sweep;site.lamps=lamps.ToArray();site.dust=dust;site.fans=fans.Append(generatorWheel).ToArray();
        foreach(var b in boxes)b.at=Point("Door "+b.number,DoorAt(b.number));site.doors=boxes.ToArray();site.doorPoint=doorPoint;site.parked=parked;site.blocker=doorStop;site.desk=desk;
        // At most four real lights: the sun, a faint one over the player, and two that follow the nearest lamps. One of those two rests while the tower light is on.
        site.near=Enumerable.Range(0,2).Select(i=>Lamp("Lamp near the player "+(i+1),new Vector3(0,6,0),Warm,0,19)).ToArray();site.glow=Lamp("Light on the player",Start+Vector3.up*4.4f,new Color(1,.80f,.60f),8,9);
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(1,.72f,.42f));rim.SetFloat("_Power",2.6f);EditorUtility.SetDirty(rim);site.rim=rim;site.torchBearers=new[]{guards[1],guards[8]};site.torches=site.torchBearers.Select(Torch).ToArray();
        // The search team: in by the west gate, along the lane or the apron, then each to its own place. G3 and G4 leave the lane to them.
        var ways=Group("The search team",world);VeiledSite.Round Beaten(string name,Vector3[] q,float stay,float[][] turn){var ws=Beat(name,q,ways,stay);for(int k=0;k<2;k++)looks.Add(new GuardLookouts.Look{stop=ws[k*(q.Length-1)],yaw=turn[k],hold=new[]{stay*.55f,stay*.45f}});return new VeiledSite.Round{stops=ws};}
        site.team=Team.Select(i=>guards[i]).ToArray();site.gate=L(6,39,5,41.6f,6,44.2f,8.6f,40.3f,8.6f,43).Select(Floor).ToArray();site.via=new[]{Route("T1 in the lane",L(98,41),ways,0)[0],Route("T2 in the lane",L(150,41.4f),ways,0)[0],Route("T3 on the apron",L(60,79),ways,0)[0],Route("T4 to the tower",L(30,56),ways,0)[0],Route("T5 to the runway",L(42,88),ways,0)[0]};site.search=Team.Select(i=>Beaten("Search / "+Posts[i].area,Posts[i].route,7,Turns[i])).ToArray();
        site.lane=new[]{guards[2],guards[3]};site.laneSearch=new[]{Beaten("G3 searches the south row",L(94.6f,31.6f,94.6f,22,94.6f,14.4f),8,new[]{new[]{300f,60},new[]{150f,210}}),Beaten("G4 searches the south row",L(125.4f,31.6f,125.4f,22,125.4f,14.4f),8,new[]{new[]{300f,60},new[]{150f,210}})};
        site.archiveDoor=Floor(new Vector3(110,0,49.4f));site.laneEnd=LaneEnd;Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));lookouts.looks=looks.ToArray();
        site.messages=Overlay("Site messages",root,out var said,null);site.messageLabel=said;site.messages.sortingOrder=65;var mp=(RectTransform)said.transform.parent;mp.anchorMin=new Vector2(.28f,.70f);mp.anchorMax=new Vector2(.72f,.79f);said.fontSize=25;foreach(var g in site.messages.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.messages.gameObject.SetActive(false);
        named.Clear();BuildWork(root,site,guards[0],guards[11]);BuildEye(root,site);BuildBook(root,site);BuildLog(root,site);File.Delete(Evidence+"/feet.txt");BuildOpening(root,cine);BuildInterludes(root,flow,site,guards);site.named=named.ToArray();
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=VeiledSite.Read;save.saveAfterSequence=site.refusal;save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=11;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=VeiledSite.List,text="LOADING LIST / WEST END OF THE LANE\n"+Gold+"“RECORDS: NORTH ROW, EVEN NUMBER.”</color>\n"+Gold+"“Keep cool and dry.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VeiledSite.Board,text="POWER BOARD / EAST END OF THE LANE\n"+Gold+"“COOLED UNITS: 13, 16, 17, 24.”</color>\nOld paper does not last in heat and dust."},
            new EnvironmentalIntel.Cue{objectiveId=VeiledSite.Read,text="PAGE 1 / THE REAL ORDER\n"+Gold+"“SENT 21:04. SITE: LARYNX.\nHOLD ALL SIX. FROM: {FROM}.”</color>",then=new[]{
                "PAGE 2 / SIX MINUTES LATER\n"+Gold+"“SENT 21:10. SITE: LARYNX.\nMOVE FIVE. APPROVED BY: {NAME}.”</color>",
                "PAGE 3 / INTERNAL. OFFICER: {NAME}\n"+Gold+"“1: Collect every record. 2: Destroy the records. 3: Takes the blame. Alone. SIGNED: THE COMMANDER.”</color>"}},
            new EnvironmentalIntel.Cue{objectiveId=VeiledSite.Copy,text="SECOND COPY / WAREHOUSE\nAll three pages, scanned and kept in another place."}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=VeiledSite.Copy;mastery.routeId=VeiledSite.Unseen;mastery.timeTargetSeconds=1200;mastery.optionalIntelLabel="Second copy";mastery.routeLabel="Unseen exit";mastery.timeTargetLabel="Under 20:00";mastery.wrongChoiceIds=new[]{VeiledSite.Wrong};mastery.cleanChoiceLabel="Right door first time";mastery.extraLabel="Alternate route";mastery.allEvidenceIds=new[]{VeiledSite.List,VeiledSite.Board,VeiledSite.Read,VeiledSite.Copy};
        mastery.narrativeHandoff="The file is yours. It names the officer who was to take the blame. The Commander is no longer on your side.";mastery.completionObjective="You have proof. You were chosen to take the blame.\nFrom here you work alone.";manager.missionMastery=mastery;site.mastery=mastery;
        foreach(var (n,at,size) in new[]{("Cut in the fence",Start,new Vector2(10,10)),("Barracks",new Vector3(21,0,22),new Vector2(20,12)),("The lane",new Vector3(100,0,41),new Vector2(108,14)),("North row",new Vector3(100,0,60),new Vector2(92,16)),("South row",new Vector3(100,0,22),new Vector2(92,16)),("Bush",new Vector3(181,0,19),new Vector2(46,26)),("Control tower",new Vector3(16,0,64),new Vector2(12,12)),("Warehouse",new Vector3(178,0,56),new Vector2(24,24)),("Hangars",new Vector3(188,0,98),new Vector2(32,36)),("Runway",new Vector3(86,0,96),new Vector2(170,24)),("Fence path",new Vector3(108,0,11),new Vector2(116,6)),("Trees",ExitAt,new Vector2(16,8)),("Radio mast",new Vector3(152,0,113),new Vector2(10,8))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,id,required) in new[]{(desk,VeiledSite.Read,true),(scanner,VeiledSite.Copy,false)}.Concat(Tasks.Where(t=>t.at.Length>0).SelectMany(t=>workPoints[t.id].Select(q=>(q,t.id,t.required)))))CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,new[]{id},false,required,glow);CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        // Six shelves stand close together: small rings, one before each.
        foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(ShelfAt.Any(q=>Flat(q,cue.transform.position)<.5f))cue.transform.localScale*=.42f;
        // The ring glows by itself; its own light would be one real light too many here.
        foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,q) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=q;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("VeiledOpening",15);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        // The first cutscene is watched to its end: no button and no key leaves it.
        cine.skippable=false;Object.DestroyImmediate(cine.overlay.transform.Find("Skip").gameObject);cine.overlay.name="Opening / subtitles";
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;const float yaw=25;var hero=Actor("ahmed",actors,Start,yaw);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Creep,0,12.2),(Idle,12.2,2.8));cine.actorStaging=new[]{Still(hero,Start,yaw,Seen(Start))};
        var wide=Shot(d,"01 / The airfield",new Vector3(-20,16,0),new Vector3(60,9,67),0,9,50);var low=Shot(d,"02 / Inside the fence",new Vector3(3,1.8f,14),new Vector3(6,1.2f,8),9,6,42);cine.shots=new[]{wide,low};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;Dolly(d,wide,"VeiledWideShot",new Vector3(-10,14,6),0,9,true);
        var walk=root.gameObject.AddComponent<CinematicWalk>();walk.cinematic=cine;walk.clipSpeed=Pace(hero,Creep);walk.lower=0;float s45=Mathf.Sin(45*Mathf.Deg2Rad);Vector3 Front(float far,float high)=>new Vector3(-s45*far,high,s45*far);walk.legs=new[]{new CinematicWalk.Leg{start=9,stop=12.6f,slow=1,until=15,end=Start,yaw=yaw,shot=low,from=Front(7,1.9f),to=Front(5.4f,1.8f),look=1.15f}};
        var fill=Lamp("Fill light / only in this scene",Start+new Vector3(-1.4f,3.2f,3.6f),new Color(1,.76f,.50f),10,9);fill.transform.SetParent(actors,true);cine.overlay.gameObject.SetActive(false);BuildFight(root,cine);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    // Stays at one value until the given second, then jumps to the next.
    static AnimationCurve Jump(float a,float b,float at)=>new AnimationCurve(new Keyframe(0,a,0,float.PositiveInfinity),new Keyframe(at,b,float.PositiveInfinity,0));
    static void BuildInterludes(Transform root,MissionFlowController flow,VeiledSite site,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,Vector3 at,float yaw,out TMP_Text words,params (string,double,double)[] moves)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.allowPatrols=true;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
            var hero=Actor("ahmed",s.actors.transform,at,yaw);hero.name="Ahmed";s.playerActor=hero;Motion(s.director,hero,moves);s.actorStaging=new[]{Still(hero,at,yaw,Seen(at))};return s;
        }
        void Fill(MissionClosingSequence s,Vector3 at,Color color,float power,float range){var l=Lamp("Fill light / only in this scene",at,color,power,range);l.transform.SetParent(s.actors.transform,true);}
        void Lay(MissionClosingSequence s,int page,Vector2 at,float high,float turn,double start,double length){var box=Insert(s,"Page "+page,at,at,null,start,length);Object.DestroyImmediate(box.GetComponent<Image>());box.sizeDelta=new Vector2(high*600/710,high);box.localRotation=Quaternion.Euler(0,0,turn);PageCard(box,page,high/710);}
        // 3. The door swings out; the site moves its leaves while this plays.
        var open=Scene("VeiledDoor",VeiledSite.Door,7,new Vector3(111.4f,0,46.6f),350,out var text,(Stand,0,7));var a=Shot(open.director,"03 / Door 16",new Vector3(102.4f,2.6f,41.4f),new Vector3(110.6f,2.5f,53),0,7,48);open.cameras=new[]{a};Dolly(open.director,a,"VeiledDoorShot",new Vector3(103.6f,2.5f,42.6f),0,7,true);Fill(open,new Vector3(109.6f,3.2f,50.4f),new Color(1,.68f,.34f),34,13);open.keepClear=new Bounds(new Vector3(108,0,45),new Vector3(30,20,20));
        // 4 to 6 in one piece: the file, the refusal, the light on the tower. Skip goes from one to the next.
        var no=Scene("VeiledRefusal",VeiledSite.Read,37,DeskAt,0,out text,(Stand,0,37));no.parts=new[]{10f,30f};var staged=no.actorStaging[0];staged.xPosition=Jump(DeskAt.x,109,30);staged.zPosition=Jump(DeskAt.z,48.8f,30);staged.yaw=new AnimationCurve(new Keyframe(0,0,0,float.PositiveInfinity),new Keyframe(10,24,float.PositiveInfinity,float.PositiveInfinity),new Keyframe(30,282,float.PositiveInfinity,0));
        var file=Shot(no.director,"04 / The file",new Vector3(111.5f,3.5f,60.8f),new Vector3(109.7f,1.9f,65.6f),0,10,50);var face=Shot(no.director,"05 / The refusal",new Vector3(111.7f,2.75f,67.3f),new Vector3(110,2.45f,64),10,20,40);var tower=Shot(no.director,"06 / The light on the tower",new Vector3(121,3,42.4f),new Vector3(70,12.6f,51),30,7,46);no.cameras=new[]{file,face,tower};Dolly(no.director,file,"VeiledFileShot",new Vector3(111.2f,3.3f,61.6f),0,10,true);Dolly(no.director,face,"VeiledRefusalShot",new Vector3(111.3f,2.7f,66.7f),10,20,true);
        Fill(no,new Vector3(111,3.3f,65.8f),new Color(1,.70f,.36f),14,8);Fill(no,new Vector3(111.6f,3.4f,47),new Color(1,.70f,.40f),14,9);no.keepClear=new Bounds(new Vector3(112,0,46),new Vector3(26,20,20));
        Lay(no,1,new Vector2(.73f,.47f),640,2,1,2.6);Lay(no,2,new Vector2(.73f,.47f),640,-1.6f,3.6,2.8);Lay(no,3,new Vector2(.73f,.47f),640,1.2f,6.4,3.6);
        Say(no.director,text,(11,2,"COMMANDER (RADIO): Destroy that file."),(13.6,2.2,"AHMED: Why is my name on it?"),(16.4,3.2,"COMMANDER (RADIO): I can still protect you. Do as I say."),(20.2,4,"AHMED: Every page. No copies. You already knew what I'd find."));
        // 7. A look back over the runway.
        var end=Scene("VeiledOnTheirOwn","",8,ExitAt+new Vector3(0,0,1),196,out text,(Stand,0,8));a=Shot(end.director,"07 / On his own",new Vector3(34.2f,2.9f,120.6f),new Vector3(24,6.4f,94),0,8,50);end.cameras=new[]{a};Dolly(end.director,a,"VeiledEndShot",new Vector3(33.6f,3.1f,121.2f),0,8,true);Fill(end,new Vector3(33,3.6f,118),new Color(1,.80f,.58f),12,9);end.keepClear=new Bounds(new Vector3(30,0,113),new Vector3(30,20,24));Lay(end,2,new Vector2(.80f,.46f),470,-3,4.4,3.6);
        flow.interludes=new[]{open,no};flow.closing=end;site.doorScene=open;site.refusal=no;site.indoor=new[]{no};foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
