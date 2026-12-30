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

// Eleven guards, the objectives, the clues, the board and the seven cutscenes.
public static partial class VisionsReconstruction
{
    // Name, line walked there and back, and the seconds he stands at its first and its last point.
    static readonly (string area,Vector3[] route,float first,float last)[] Posts={
        ("G1 road",L(24,24,40,25,56,24),10,10),("G2 tanks",L(50,62,40,63.4f,30,63),10,10),("G3 under the pipes, torch",L(72,61.6f,84,62,92,60),10,10),("G4 north of the building",L(98,53,109,52.6f,120,51.6f),10,10),("G5 pipes, east",L(124,61,134,63.4f,146,64),10,10),("G6 pipes to yard",L(138.4f,56,138.4f,43,138.4f,33),10,10),
        ("G7 yard, west",L(153.6f,30,153.6f,23.4f,160,20.6f),10,10),("G8 yard, east",L(166,24.6f,171,23.6f,178,26),10,10),("G9 hangar, torch",L(150,75.6f,158,79,165,77),12,10),("G10 east gate",L(186,60,192,58,192,46),10,10),("G11 south of the building",L(112,21,126,20.6f,139,24),10,10)};
    // Where they turn their heads: first point, then last point.
    static readonly float[][][] Turns={
        new[]{new[]{270f,200},new[]{90f,150}},new[]{new[]{90f,20},new[]{270f,200}},new[]{new[]{270f,330},new[]{90f,150}},new[]{new[]{270f,330},new[]{90f,30}},new[]{new[]{270f,200},new[]{90f,30}},new[]{new[]{0f,300},new[]{180f,120}},
        new[]{new[]{65f,300},new[]{150f,200}},new[]{new[]{250f,200},new[]{70f,130}},new[]{new[]{330f,290},new[]{40f,150}},new[]{new[]{300f,240},new[]{180f,120}},new[]{new[]{270f,320},new[]{80f,150}}};
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<11;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,8);ws[0].idleDuration=Posts[i].first;ws[2].idleDuration=Posts[i].last;g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.viewRadius=10;f.viewAngle=90;f.ignoresDark=i==2||i==8;
            for(int k=0;k<2;k++){float stay=k==0?Posts[i].first:Posts[i].last;looks.Add(new GuardLookouts.Look{stop=ws[k*2],yaw=Turns[i][k],hold=new[]{stay*.55f,stay*.45f}});}
        }
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){Papers();var guards=Patrols();foreach(var g in guards)Require(g.gameObject.activeInHierarchy,g.name+" is switched off");BuildMission(All<PlayerScript>().Single(),guards);}

    // A torch is a beam that can be seen, and a pool of light that walks ahead of the man.
    static GameObject Torch(NPCController g)
    {
        var light=Additive("Torch beam",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light beam.png"),new Color(1,.93f,.72f,.34f));var spot=Additive("Torch pool",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(1,.92f,.70f,.42f));
        var root=Group("Torch",g.transform);root.position=g.transform.position;root.rotation=g.transform.rotation;float s=1/g.transform.lossyScale.y;root.localScale=Vector3.one*s;var hand=new Vector3(.45f,2.1f,.7f);var end=new Vector3(0,.35f,9.4f);var cone=MeshObject("Beam",root,coneMesh,light);cone.transform.localPosition=end;cone.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(hand-end).normalized);cone.transform.localScale=new Vector3(2.5f,(hand-end).magnitude,1.5f);
        var pool=MeshObject("Pool",root,cardMesh,spot);pool.transform.localPosition=new Vector3(0,.09f,7);pool.transform.localScale=new Vector3(3,1,4.2f);var head=Box("Lens",root,hand,new Vector3(.2f,.2f,.3f),Glow("Headlight",new Color(1,.96f,.82f),3.4f));foreach(var r in root.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.gameObject.isStatic=false;}return root.gameObject;
    }
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_013";e.FindPropertyRelative("displayName").stringValue="VISIONS & VAPOUR";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=13;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="Slip into an old fuel plant at night, find out who lived there, put three clues in the right order, and get out past the team that is clearing it.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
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
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="VISIONS & VAPOUR";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,80,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        MissionStage Held(MissionStage s,float seconds){s.holdSeconds=seconds;return s;}
        const string First="01 / Find out what happened here (0 of 3)",Last="03 / Get out by the east gate\nBy the south side, or by the north door and the pipes.";
        var duty=Point("Duty sheet",DutyAt);var order=Point("Burned order",OrderAt);var photo=Point("Photograph",BoardAt);var patch=Point("Torn patch",PatchAt);var switches=SwitchAt.Select((p,i)=>Point("Switch "+(i+1),p)).ToArray();var doors=new[]{new Vector3(101.5f,0,23),new Vector3(112,0,52),new Vector3(127.4f,0,38)}.Select((p,i)=>Point("Outside door "+(i+1),p)).ToArray();var south=Point("South side",new Vector3(156,0,6));
        Transform High(string name){var t=Group(name,root);t.position=photo.position+Vector3.up*400;return t;}var all=High("All three / the site decides");var solved=High("In order / the board decides");var wrong=High("Wrong order / the board decides");
        flow.stages=new[]{
            Held(Stage(VisionsSite.Duty,true,duty,"DUTY SHEET",3,Objective("01 / Duty sheet",First),Six(SiteWork.Bed,6)),2),
            Held(Stage(VisionsSite.Order,true,order,"BURNED ORDER",2.6f,Objective("01 / Burned order",First),Six(SiteWork.Page,6).Append(SiteWork.Douse).ToArray()),2),
            Held(Stage(VisionsSite.Photo,true,photo,"PHOTOGRAPH",2.6f,Objective("01 / Photograph",First),SiteWork.Key),2),
            Stage(VisionsSite.Found,true,all,null,900,Objective("01 / All three","01 / Find out what happened here (3 of 3)"),VisionsSite.Clues),
            Stage(VisionsSite.Rebuild,true,solved,null,.01f,Objective("02 / Rebuild","02 / Put it in order\nUse the board in the control building."),VisionsSite.Found),
            Stage(VisionsSite.Leave,true,doors[0],null,3,Objective("03 / Leave",Last),VisionsSite.Rebuild),
            Stage(VisionsSite.Out,true,doors[0],null,3.4f,Objective("03 / Leave past the team",Last),VisionsSite.Leave),
            Held(Stage(VisionsSite.Patch,false,patch,"TORN PATCH",3,Objective("Optional / torn patch","Optional: something is caught on the ladder of the big tank.")),2),
            Stage(VisionsSite.Wrong,false,wrong,null,.01f,Objective("Board / wrong order","The first order was wrong."),VisionsSite.Found),
            Stage(VisionsSite.South,false,south,null,9,Objective("Route / south side","You left by the south side."),VisionsSite.Rebuild)}
            .Concat(WorkStages(root,Objective)).Concat(switches.Select((s,i)=>Held(Stage(VisionsSite.Lamp+(i+1),false,s,"LAMP OFF",2.4f,Objective("Lamp "+(i+1),"This lamp can be switched off.")),1))).ToArray();
        flow.stages.First(s=>s.objectiveId==VisionsSite.Out).alternativeDestinations=doors.Skip(1).ToArray();
        var change=root.gameObject.AddComponent<MissionComplication>();change.afterStageId=VisionsSite.Rebuild;change.supersededStageId=VisionsSite.Leave;change.replacementStageId=VisionsSite.Out;flow.complications=new[]{change};
        var gate=Group("Extraction / east gate",root);gate.position=GateAt+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(5,3,8);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.localPosition=Vector3.down*.7f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("VisionsExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;Words("EXTRACT",beacon,gate.position+Vector3.up*2,Quaternion.Euler(40,0,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("03 / Get out",Last);manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!=VisionsSite.Leave&&s.objectiveId!=VisionsSite.Found).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;
        var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;var rules=root.gameObject.AddComponent<MissionLightRules>();rules.player=player;rules.zones=lamps.Where(l=>l.zone!=null).Select(l=>l.zone).ToArray();
        var site=root.gameObject.AddComponent<VisionsSite>();site.flow=flow;site.lookouts=lookouts;site.rules=rules;site.prompt=prompt;site.boardAt=photo;site.lamps=lamps.ToArray();site.rain=rain;storm.site=site;site.roofs=Roofs;site.horn=truck.transform;foreach(var l in leaks)l.flow=flow;
        // Four real lights in view at most: the moon, two that follow the nearest lamps, and a faint one over the player.
        site.near=Enumerable.Range(0,2).Select(i=>{var l=Lamp("Lamp near the player "+(i+1),new Vector3(0,6,0),Amber,0,17);return l;}).ToArray();site.glow=Lamp("Cool light on the player",Start+Vector3.up*4.4f,new Color(.58f,.76f,1),9,9);
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(.42f,.68f,.95f));rim.SetFloat("_Power",2.4f);EditorUtility.SetDirty(rim);site.rim=rim;site.torchBearers=new[]{guards[2],guards[8]};site.torches=site.torchBearers.Select(Torch).ToArray();
        // The clearing team: together outside the south door, then room by room.
        var ways=Group("The clearing team",world);site.team=new[]{guards[5],guards[6],guards[7]};site.gather=Route("Outside the south door",L(98.4f,21.4f,101.5f,20.4f,104.6f,21.4f),ways,99);site.via=Route("Round the corner",L(130.4f,22.6f),ways,0);site.search=new[]{L(101.5f,30,93,30,90,42,100,44),L(108,36,111,44,120,43,121,37),L(102,33.6f,107,33,118,31.4f,112,40)}.Select((r,i)=>new VisionsSite.Round{stops=Route("Search "+(i+1),r,ways,5)}).ToArray();site.watcher=guards[8];site.watcherPost=new VisionsSite.Round{stops=Route("G9 at the pipes",L(150,60),ways,999)};looks.Add(new GuardLookouts.Look{stop=site.watcherPost.stops[0],yaw=new[]{250f,120,180},hold=new[]{7f,7,7}});Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));lookouts.looks=looks.ToArray();
        site.messages=Overlay("Site messages",root,out var said,null);site.messageLabel=said;site.messages.sortingOrder=65;var mp=(RectTransform)said.transform.parent;mp.anchorMin=new Vector2(.28f,.70f);mp.anchorMax=new Vector2(.72f,.79f);said.fontSize=25;foreach(var g in site.messages.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.messages.gameObject.SetActive(false);
        BuildWork(root,site,guards[0],duty,order,photo);BuildEye(root,site);BuildBoard(root,site);File.Delete(Evidence+"/feet.txt");BuildPhotoProps();BuildOpening(root,cine);BuildInterludes(root,flow,site,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=VisionsSite.Found;save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=11;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=VisionsSite.Duty,text="DUTY SHEET / SLEEPING QUARTERS\n"+Gold+"“FIELD UNIT 4.”</color> Six beds. Six names, all blacked out.\nLast entry: "+Gold+"14 SEPT, 21:00.</color>"},
            new EnvironmentalIntel.Cue{objectiveId=VisionsSite.Order,text="HALF-BURNED ORDER / BURN YARD\n"+Gold+"“CLEARANCE ORDER, 15 SEPT. MOVE ALL SIX. BURN THE RECORDS. REPORT AS: NO TEAM PRESENT. MOVE TO: LAR…”</color>\nThe rest is burned."},
            new EnvironmentalIntel.Cue{objectiveId=VisionsSite.Photo,text="PHOTOGRAPH / CONTROL BUILDING\n"+Gold+"“FIELD UNIT 4, 2 SEPT.”</color> Six people before the hangar. A tower on their patch.\nAHMED: The tower. He was on the island."},
            new EnvironmentalIntel.Cue{objectiveId=VisionsSite.Rebuild,text="INCIDENT REPORT: 2 SEPT, six arrive. 14 SEPT, six sleep here. 15 SEPT, six moved.\n"+Gold+"NEXT SITE TO CLEAR: VEILED SURGE. ORDERED BY: THE COMMANDER.</color>\nAHMED: The report left out an entire team."},
            new EnvironmentalIntel.Cue{objectiveId=VisionsSite.Patch,text="TORN PATCH / BIG TANK\n"+Gold+"“UNIT 4.”</color> A tower on a shield.\nThe same tower is scratched into a wall on LARYNX."}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=VisionsSite.Patch;mastery.routeId=VisionsSite.South;mastery.timeTargetSeconds=1080;mastery.optionalIntelLabel="Torn patch";mastery.routeLabel="South side";mastery.timeTargetLabel="Under 18:00";mastery.wrongChoiceIds=new[]{VisionsSite.Wrong};mastery.cleanChoiceLabel="Right order first time";mastery.extraLabel="Control building first";mastery.allEvidenceIds=VisionsSite.Clues.Append(VisionsSite.Patch).ToArray();
        mastery.narrativeHandoff="The report names the next site to be cleared: VEILED SURGE. The Commander ordered it.";mastery.completionObjective="The report left out an entire team.\nNext site to be cleared: VEILED SURGE.";manager.missionMastery=mastery;site.mastery=mastery;
        foreach(var (n,at,size) in new[]{("Gap in the fence",Start,new Vector2(10,10)),("Small tanks",new Vector3(48,0,48),new Vector2(54,26)),("Big tanks",new Vector3(61,0,88),new Vector2(76,38)),("Sleeping quarters",new Vector3(158,0,88),new Vector2(32,38)),("Burn yard",new Vector3(161,0,27),new Vector2(38,30)),("Control building",new Vector3(105,0,37.6f),new Vector2(40,24)),("Pipes",new Vector3(108,0,66),new Vector2(180,8)),("Water tank",new Vector3(188,0,34),new Vector2(8,8)),("East gate",GateAt,new Vector2(12,14))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();
        foreach(var (anchor,ids,required) in new[]{(duty,new[]{VisionsSite.Duty},true),(order,new[]{VisionsSite.Order},true),(photo,new[]{VisionsSite.Photo,VisionsSite.Rebuild},true),(patch,new[]{VisionsSite.Patch},false)}.Concat(switches.Select((s,i)=>(s,new[]{VisionsSite.Lamp+(i+1)},false))).Concat(Tasks.Where(t=>t.id!=SiteWork.Listen).Select(t=>(workPoints[t.id],new[]{t.id},true))))CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,ids,false,required,glow);CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        // The ring glows by itself; its own light would be one real light too many here.
        foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,v) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=v;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }
    static void BuildEye(Transform root,VisionsSite site)
    {
        float Lid(float x,float k)=>k*(1-Mathf.Pow(Mathf.Abs(x-.5f)/.44f,2));float Edge(float d)=>Mathf.Clamp01(1-Mathf.Abs(d)*26);
        var open=Painted("Eye open",128,128,(x,y)=>{float d=y-.5f,l=Lid(x,.24f);if(l<-.01f)return 0;float r=new Vector2(x-.5f,d).magnitude;return Mathf.Max(Mathf.Max(Edge(d-l),Edge(d+l)),Mathf.Abs(d)<l?Mathf.Clamp01((.15f-r)*40)*(1-Mathf.Clamp01((.055f-r)*60)):0);});var shut=Painted("Eye shut",128,128,(x,y)=>{float d=y-.5f,l=Lid(x,.17f),a=l>-.01f?Edge(d+l):0;foreach(float q in new[]{.22f,.36f,.5f,.64f,.78f}){float ly=.5f-Lid(q,.17f);var from=new Vector2(q,ly);var to=from+new Vector2((q-.5f)*.32f,-.13f);var e=to-from;float k=Mathf.Clamp01(Vector2.Dot(new Vector2(x,y)-from,e)/e.sqrMagnitude);a=Mathf.Max(a,Mathf.Clamp01(1.4f-(new Vector2(x,y)-from-e*k).magnitude*36));}return a;});
        var c=Overlay("Light and dark / eye",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=58;var plate=Card(c.transform,"Plate",new Vector2(.018f,.60f),new Vector2(.074f,.70f),new Color(.03f,.055f,.08f,.62f));var fit=Picture(plate,"Eye",open,new Vector2(.06f,.06f),new Vector2(.94f,.94f));foreach(var g in c.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.eyeCanvas=c;site.eye=fit;site.eyeOpen=open;site.eyeShut=shut;c.gameObject.SetActive(false);
    }
    static readonly List<RawImage> photographs=new List<RawImage>();
    static void BuildBoard(Transform root,VisionsSite site)
    {
        photographs.Clear();var c=Overlay("Rebuild the incident",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=62;var board=c.gameObject.AddComponent<IncidentBoard>();var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(1120,820);panel.GetComponent<Image>().raycastTarget=true;
        RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
        Fixed(Line(panel,"PUT IT IN ORDER",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-250,376,560,48);var hint=Line(panel,"Drag or tap each one into its place.",Vector2.zero,Vector2.one,24,new Color(.72f,.80f,.86f));Fixed(hint.rectTransform,-250,338,560,36);board.hint=hint;
        var slots=new List<RectTransform>();for(int i=0;i<3;i++){var edge=Fixed(Card(panel,"Place "+(i+1),Vector2.zero,Vector2.one,new Color(.36f,.44f,.49f)),(i-1)*362,122,346,362);var inner=Card(edge,"Inside",Vector2.zero,Vector2.one,new Color(.115f,.155f,.185f));inner.offsetMin=Vector2.one*3;inner.offsetMax=-Vector2.one*3;Line(edge,new[]{"1  They arrive","2  They live here","3  They are taken"}[i],new Vector2(0,.015f),new Vector2(1,.13f),27,new Color(1,.78f,.25f),TextAlignmentOptions.Center);slots.Add(edge);}
        // Picture, sheet, order: that is the right way round. They lie on the table in another.
        var cards=new RectTransform[3];foreach(var (i,name,t,w,h,x) in new[]{(1,"Duty sheet",dutyPicture,245f,290f,-362f),(2,"Burned order",orderPicture,268,285,0),(0,"Photograph",photoPicture,322,194.5f,362)}){var p=Picture(panel,name,t,Vector2.zero,Vector2.one);p.raycastTarget=true;cards[i]=Fixed(p.rectTransform,x,-232,w,h);if(i==0)photographs.Add(p);}
        var close=Fixed(Card(panel,"Close",Vector2.zero,Vector2.one,new Color(.17f,.22f,.26f)),470,368,140,58);close.GetComponent<Image>().raycastTarget=true;var b=close.gameObject.AddComponent<Button>();b.targetGraphic=close.GetComponent<Image>();Line(close,"CLOSE",Vector2.zero,Vector2.one,25,Color.white,TextAlignmentOptions.Center);board.close=b;board.slots=slots.ToArray();board.cards=cards;site.board=board;c.gameObject.SetActive(false);
    }
    static void BuildPhotoProps()
    {
        GameObject Sheet(string name,Texture2D t,Vector3 at,Quaternion turn,Vector2 size,Transform parent){var m=Material(name+" / in the world",Color.white,true,true);m.SetTexture("_BaseMap",t);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.5f);m.EnableKeyword("_ALPHATEST_ON");m.SetColor("_BaseColor",new Color(.62f,.66f,.68f));m.renderQueue=2450;var g=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(g.GetComponent<Collider>());g.name=name;g.transform.SetParent(parent,false);g.transform.SetPositionAndRotation(at,turn);g.transform.localScale=new Vector3(size.x,size.y,1);g.GetComponent<Renderer>().sharedMaterial=m;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return g;}
        // The board faces the room; from the camera's side the player sees its back and the light on it.
        Sheet("Photograph",photoPicture,boardProp.position+new Vector3(.2f,2.6f,.09f),Quaternion.Euler(0,180,3),new Vector2(1.9f,1.15f),boardProp);
        Sheet("Unit patch",patchPicture,new Vector3(46.6f,2.3f,71.72f),Quaternion.Euler(0,0,-9),new Vector2(1.1f,1.2f),dressing);Sheet("Burned order",orderPicture,new Vector3(159.9f,2.02f,31.5f),Quaternion.Euler(62,28,0),new Vector2(.8f,.85f),dressing);
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("VisionsOpening",17);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;const float yaw=80;var hero=Actor("ahmed",actors,Start,yaw);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Creep,0,14.2),(Idle,14.2,2.8));cine.actorStaging=new[]{Still(hero,Start,yaw,Seen(Start))};
        var wide=Shot(d,"01 / The fuel plant",new Vector3(-34,17,-26),new Vector3(66,13,54),0,10,50);var low=Shot(d,"02 / Through the fence",new Vector3(12,1.8f,13),new Vector3(5,1.2f,8),10,7,42);cine.shots=new[]{wide,low};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;Dolly(d,wide,"VisionsWideShot",new Vector3(-22,14.4f,-20),0,10,true);
        var walk=root.gameObject.AddComponent<CinematicWalk>();walk.cinematic=cine;walk.clipSpeed=Pace(hero,Creep);walk.lower=.034f;float s45=Mathf.Sin(45*Mathf.Deg2Rad);Vector3 Front(float far,float high)=>new Vector3(-s45*far,high,s45*far);walk.legs=new[]{new CinematicWalk.Leg{start=10,stop=14.6f,slow=1,until=17,end=Start,yaw=yaw,shot=low,from=Front(7.6f,2.1f),to=Front(5.6f,1.9f),look=1.1f}};
        var fill=Lamp("Fill light / only in this scene",Start+new Vector3(1.4f,3.2f,3.6f),new Color(1,.74f,.46f),11,9);fill.transform.SetParent(actors,true);cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    // A page or a picture laid over a cutscene for a few seconds.
    static RectTransform Insert(MissionClosingSequence s,string name,Vector2 min,Vector2 max,string text,double start,double length)
    {
        var p=new GameObject(name,typeof(RectTransform),typeof(Image));p.transform.SetParent(s.overlay.transform,false);var r=(RectTransform)p.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var back=p.GetComponent<Image>();back.color=new Color(.03f,.12f,.15f,.95f);back.raycastTarget=false;
        if(text!=null){var c=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));c.transform.SetParent(p.transform,false);var l=c.GetComponent<TMP_Text>();l.font=font;l.fontSize=36;l.text=text;l.color=new Color(.62f,.94f,1);l.alignment=TextAlignmentOptions.Center;l.raycastTarget=false;l.rectTransform.anchorMin=Vector2.zero;l.rectTransform.anchorMax=Vector2.one;l.rectTransform.offsetMin=new Vector2(20,12);l.rectTransform.offsetMax=new Vector2(-20,-12);}
        if(length>0)Between(s.director,p,start,length);return r;
    }
    const string March="Assets/Model/Y Bot@Walk With Rifle.fbx";
    static Animator Soldier(int n,Transform parent,Vector3 at,float yaw)
    {
        var models=Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath).models.Where(m=>m!=null&&m.model!=null).ToArray();var source=models[n%models.Length].model;var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent)??Object.Instantiate(source,parent);assets.Add(AssetDatabase.GetAssetPath(source));var a=go.GetComponentInChildren<Animator>();a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(go.transform,a,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));go.name="Soldier "+(n+1);var held=crew[0].GetComponent<Weapon>().origin.parent;var grip=models[n%models.Length];var rifle=Object.Instantiate(held.gameObject,a.GetBoneTransform(HumanBodyBones.RightHand),false).transform;rifle.name="Rifle";rifle.localPosition=grip.riflePosition;rifle.localRotation=grip.rifleRotation;rifle.localScale=grip.rifleScale;rifle.gameObject.SetActive(true);foreach(var q in rifle.GetComponentsInChildren<Behaviour>(true))if(!(q is Animator))q.enabled=false;foreach(var q in rifle.GetComponentsInChildren<ParticleSystem>(true))q.gameObject.SetActive(false);foreach(var q in go.GetComponentsInChildren<Transform>(true))q.gameObject.layer=0;foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var s in go.GetComponentsInChildren<SkinnedMeshRenderer>())s.updateWhenOffscreen=true;return a;
    }
    static float Pace(Animator hero,string path)
    {
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));var copy=Object.Instantiate(hero.gameObject);var a=copy.GetComponent<Animator>();copy.SetActive(true);var graph=PlayableGraph.Create("Pace");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(true);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pace",a).SetSourcePlayable(play);a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;var bones=new[]{a.GetBoneTransform(HumanBodyBones.LeftFoot),a.GetBoneTransform(HumanBodyBones.RightFoot)};
        const int n=120;float dt=clip.length/n;var last=new Vector3[2];var speeds=new List<float>();for(int i=0;i<=n;i++){play.SetTime(i*dt);graph.Evaluate();var at=bones.Select(b=>copy.transform.InverseTransformPoint(b.position)*copy.transform.lossyScale.y).ToArray();if(i>0){int k=at[0].y<at[1].y?0:1;speeds.Add((last[k].z-at[k].z)/dt);}last=at;}
        graph.Destroy();Object.DestroyImmediate(copy);speeds.Sort();float mid=speeds[speeds.Count/2];Require(mid>.1f,"The walk clip shows no pace: "+mid);File.WriteAllText(Evidence+"/pace.txt",clip.length+" s; "+string.Join(" ",speeds.Where((_,i)=>i%10==0).Select(q=>q.ToString("F2"))));return mid/(hero.humanScale*hero.transform.lossyScale.y);
    }
    // The character is swapped in memory only, never in the saved selection, and put back when the test ends.
    static PlayableCharacterCatalog.Entry[] roster;
    static void Cast(string id){var c=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);if(id==null){if(roster!=null)c.characters=roster;roster=null;return;}roster??=c.characters;c.characters=roster.Where(q=>q.id==id).ToArray();Require(c.characters.Length==1,"Character "+id);}
    // Height of the ground that is really seen under somebody's feet, with floors, paint and puddles on it.
    static float Seen(Vector3 at)
    {
        float top=0;string what="";foreach(var f in world.GetComponentsInChildren<MeshFilter>())
        {
            var r=f.GetComponent<Renderer>();if(f.sharedMesh==null||r==null||!r.enabled||f.name=="Light pool"||f.name=="Papers"||r.bounds.min.y>.2f)continue;var b=r.bounds;if(at.x<b.min.x-.3f||at.x>b.max.x+.3f||at.z<b.min.z-.3f||at.z>b.max.z+.3f)continue;var v=f.sharedMesh.vertices.Select(q=>f.transform.TransformPoint(q)).ToArray();var t=f.sharedMesh.triangles;
            foreach(var o in new[]{Vector2.zero,new Vector2(.25f,0),new Vector2(-.25f,0),new Vector2(0,.25f),new Vector2(0,-.25f)}){var p=new Vector2(at.x,at.z)+o;for(int i=0;i<t.Length;i+=3){var A=v[t[i]];var B=v[t[i+1]];var C=v[t[i+2]];float d=(B.z-C.z)*(A.x-C.x)+(C.x-B.x)*(A.z-C.z);if(Mathf.Abs(d)<1e-7f)continue;float a=((B.z-C.z)*(p.x-C.x)+(C.x-B.x)*(p.y-C.z))/d,c=((C.z-A.z)*(p.x-C.x)+(A.x-C.x)*(p.y-C.z))/d;if(a<0||c<0||a+c>1)continue;float y=a*A.y+c*B.y+(1-a-c)*C.y;if(y<.2f&&y>top){top=y;what=f.name;}}}
        }
        File.AppendAllText(Evidence+"/feet.txt",at.ToString("F1")+" stands on "+what+" at "+top.ToString("F3")+"\n");return top+.004f;
    }
    // A picture that grows towards one of its corners while it is shown.
    static void Closer(PlayableDirector d,RectTransform what,string name,Vector2 by,float scale,double start,double length)
    {
        var rail=new GameObject("Rail / "+what.name,typeof(RectTransform));rail.transform.SetParent(what.parent,false);var r=(RectTransform)rail.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;what.SetParent(r,false);var from=what.anchoredPosition;var animator=rail.AddComponent<Animator>();animator.applyRootMotion=false;string path=Folder+"/"+Safe(name)+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.ClearCurves();
        void Curve(string property,Type type,float a,float b)=>AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(what.name,type,property),AnimationCurve.EaseInOut(0,a,(float)length,b));foreach(var q in "xyz")Curve("m_LocalScale."+q,typeof(Transform),1,scale);Curve("m_AnchoredPosition.x",typeof(RectTransform),from.x,from.x+by.x);Curve("m_AnchoredPosition.y",typeof(RectTransform),from.y,from.y+by.y);EditorUtility.SetDirty(clip);
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,"Closer / "+what.name);d.SetGenericBinding(track,animator);var c=track.CreateClip(clip);c.start=start;c.duration=length;((AnimationPlayableAsset)c.asset).removeStartOffset=false;
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,VisionsSite site,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,Vector3 at,float yaw,string pose,out TMP_Text words)
        {
            var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.allowPatrols=true;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
            var hero=Actor("ahmed",s.actors.transform,at,yaw);hero.name="Ahmed";s.playerActor=hero;Motion(s.director,hero,(pose,0,duration));s.actorStaging=new[]{Still(hero,at,yaw,Seen(at))};return s;
        }
        void Fill(MissionClosingSequence s,Vector3 at,Color color,float power,float range){var l=Lamp("Fill light / only in this scene",at,color,power,range);l.transform.SetParent(s.actors.transform,true);}
        // Every paper lies on the picture at its own size, a little askew, below the skip button.
        RectTransform Lay(MissionClosingSequence s,string name,Texture2D t,Vector2 at,float high,float turn,double start,double length){var box=Insert(s,name,at,at,null,start,length);box.sizeDelta=new Vector2(high*t.width/t.height,high);box.localRotation=Quaternion.Euler(0,0,turn);Object.DestroyImmediate(box.GetComponent<Image>());var shade=Card(box,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,t==orderPicture||t==patchPicture?0:.42f));shade.anchoredPosition=new Vector2(9,-11);var p=Picture(box,"Paper",t,Vector2.zero,Vector2.one);if(t==photoPicture)photographs.Add(p);return box;}
        var beds=Scene("VisionsSixBeds",VisionsSite.Duty,8,DutyAt,8,Stand,out var text);var a=Shot(beds.director,"03 / Six beds",new Vector3(152.2f,2.7f,84.4f),new Vector3(157.6f,2,92),0,8,50);beds.cameras=new[]{a};Dolly(beds.director,a,"VisionsBedsShot",new Vector3(152.8f,2.6f,85.4f),0,8,true);Fill(beds,new Vector3(152.6f,4.2f,94.6f),new Color(.82f,.95f,1),30,13);Lay(beds,"Duty sheet",dutyPicture,new Vector2(.74f,.48f),520,3,1.8,6.2);
        var burned=Scene("VisionsBurnedOrder",VisionsSite.Order,8,OrderAt,208,Stand,out text);a=Shot(burned.director,"04 / The burned order",new Vector3(154.6f,2.5f,29.2f),new Vector3(162.8f,2.2f,33),0,8,46);burned.cameras=new[]{a};Dolly(burned.director,a,"VisionsBurnedShot",new Vector3(155.2f,2.4f,29.6f),0,8,true);Fill(burned,new Vector3(159.6f,3.1f,30.6f),new Color(1,.52f,.20f),26,9);burned.keepClear=new Bounds(new Vector3(161,0,28),new Vector3(30,20,24));Lay(burned,"Burned order",orderPicture,new Vector2(.215f,.53f),560,-3,1.6,6.4);
        var photo=Scene("VisionsPhotograph",VisionsSite.Photo,13,BoardAt,180,Stand,out text);a=Shot(photo.director,"05 / The photograph",new Vector3(106.4f,3,35.6f),new Vector3(115.1f,2.1f,30.6f),0,13,48);photo.cameras=new[]{a};Dolly(photo.director,a,"VisionsPhotoShot",new Vector3(107.2f,2.9f,34.8f),0,13,true);Fill(photo,new Vector3(109.6f,4.2f,31.6f),new Color(.86f,1,.96f),22,10);photo.keepClear=new Bounds(new Vector3(112,0,34),new Vector3(16,20,18));
        var card=Lay(photo,"Photograph",photoPicture,new Vector2(.285f,.54f),440,-2.4f,1.6,11.4);Closer(photo.director,card,"VisionsPatchCloser",new Vector2(-560,500),3.1f,8.2,2.4);Say(photo.director,text,(4,4.4,"AHMED: The tower. He was on the island."));
        var report=Scene("VisionsMissingTeam",VisionsSite.Rebuild,10,BoardAt,118,Stand,out text);a=Shot(report.director,"06 / The missing team",new Vector3(115.9f,3,31.9f),new Vector3(112.9f,2.5f,31.4f),0,10,46);report.cameras=new[]{a};Dolly(report.director,a,"VisionsReportShot",new Vector3(115.5f,2.95f,31.7f),0,10,true);Fill(report,new Vector3(114.6f,4.1f,33.6f),new Color(1,.88f,.72f),15,8);report.keepClear=new Bounds(new Vector3(112,0,34),new Vector3(18,20,20));Lay(report,"Incident report",reportPicture,new Vector2(.235f,.53f),580,-2.4f,1.8,8.2);Say(report.director,text,(3.4,5,"AHMED: The report left out an entire team."));
        var away=new Vector3(221,0,56.6f);var end=Scene("VisionsOutOfTheGate","",8,away,92,Creep,out text);a=Shot(end.director,"07 / Out of the gate",away+new Vector3(9,2.6f,-3),away+Vector3.up*2,0,8,46);end.cameras=new[]{a};Fill(end,away+new Vector3(-2,4,-4),new Color(.62f,.78f,1),14,12);end.actorStaging=new[]{Still(end.playerActor,away,92,Seen(away))};end.keepClear=new Bounds(new Vector3(212,0,57),new Vector3(30,40,30));
        var step=end.gameObject.AddComponent<CinematicWalk>();step.closing=end;step.clipSpeed=Pace(end.playerActor,Creep);step.legs=new[]{new CinematicWalk.Leg{start=0,stop=8,slow=0,until=8.2f,end=away,yaw=92,shot=a,from=new Vector3(2.4f,2.5f,8.4f),to=new Vector3(3.2f,2.9f,9.6f),look=2.3f}};
        flow.interludes=new[]{beds,burned,photo,report};flow.closing=end;site.reportScene=report;site.indoor=new[]{beds,photo,report};site.photographs=photographs.ToArray();site.photo=photoPicture;site.photoWithoutRook=photoNoRook;site.photoWithoutTaji=photoNoTaji;foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
}
