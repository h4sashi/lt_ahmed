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
using UnityEngine.Rendering;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// The guards and their two rounds, the steps, the people at the table, the papers and the cutscenes.
public static partial class BoardroomReconstruction
{
    const float Sight=10;const string Sit=Cinematics+"Sitting Idle.fbx";
    static readonly (string area,Vector3[] route)[] Posts={
        ("G1 back yard",L(-2,16,-2,60)),("G2 kitchen",L(24,45.4f,39,43.6f)),("G3 stores",L(25,58,42,60)),("G4 old files",L(29,84,29,68)),("G5 west veranda",L(49,40,49,65)),("G6 north veranda",L(66,67,98,67)),
        ("G7 south and east veranda",L(56,37,101,37,101,63)),("G8 lobby",L(73,24,85,30.4f)),("G9 secretary",L(112.4f,50,126,49.6f)),("G10 drivers",L(58,-4.6f,96,-4.6f)),("G11 east side",L(138,20,138,72)),("G12 typing pool",L(56,24,24,24))};
    static readonly (int who,Vector3[] route)[] Search={(1,L(30,41.5f,41,41.5f)),(2,L(40,67,40,80)),(3,L(51,77,58,77)),(4,L(49,66,49,52)),(5,L(66,67,101,67,101,54)),(6,L(100,37,56,37)),(10,L(138,72,138,20)),(11,L(24,24,46,24))};
    static readonly Vector3[] LookLine=L(43.6f,82,49.6f,81.6f),LastLine=L(115.6f,68,121,72);
    static Waypoint[][] searching;static Waypoint[] looking,lastLook;
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<Posts.Length;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var ws=Beat("Patrol / "+Posts[i].area,Posts[i].route,group,9);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));
            var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;f.viewRadius=Sight;f.viewAngle=90;f.ignoresDark=i==0||i==10;EndLooks(ws,Posts[i].route);
        }
        searching=Search.Select(s=>{var ws=Beat("Search / "+Posts[s.who].area,s.route,group,8);EndLooks(ws,s.route);return ws;}).ToArray();lastLook=Beat("Search / director's office",LastLine,group,9);EndLooks(lastLook,LastLine);looking=Beat("Looks into the pantry",LookLine,group,0);looking[1].idleDuration=9;looks.Add(new GuardLookouts.Look{stop=looking[1],yaw=new[]{100f,135f},hold=new[]{3.4f,3f}});
        Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){Pages();Photo();var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);foreach(var g in shutDoors)g.SetActive(true);yardSide.SetActive(false);pantrySide.SetActive(false);kitchenOpen.SetActive(false);sideOpen.SetActive(false);}
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        Catalog();var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var q in All<DialogueManager>()){q.enabled=false;q.dialogueOnEnd=new UnityEvent();q.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var q in All<PlayableDirector>()){q.playOnAwake=false;q.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="BOARDROOM BREACH";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,48,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        spots.Clear();MissionStage Job(string id,Vector3 at,string text,params string[] after){var p=spots[id]=Point("Work / "+id,at);var far=Group("LongWork decides / "+id,root);far.position=p.position+Vector3.up*9;return new MissionStage{objectiveId=id,required=true,condition=MissionCondition.Reach,destination=far,radius=.01f,actionLabel="",presentation=Objective("Work / "+id+" / words",text),prerequisites=after};}
        const string In_="Get inside",Place_="Find a place to listen",Office="Search the director's office",Other="Find another way out";flow.stages=new[]{
            Job(BoardroomSite.Lock,LockAt,In_+": open the kitchen door"),
            Job(BoardroomSite.Index,IndexAt,Place_+": file index, old files",BoardroomSite.Lock),
            Stage(BoardroomSite.Pantry,true,Point("Tea pantry",PantryAt),null,4.2f,Objective("03 / Pantry",Place_+": the tea pantry"),BoardroomSite.Index),
            Job(BoardroomSite.Talk+"1",HatchAt,"Listen to the meeting",BoardroomSite.Pantry),Job(BoardroomSite.Talk+"2",HatchAt,"Listen to the meeting",BoardroomSite.Talk+"1"),Job(BoardroomSite.Talk+"3",HatchAt,"Listen to the meeting",BoardroomSite.Talk+"2"),
            Job(BoardroomSite.Cabinet,CabinetAt,Office+": iron cabinet",BoardroomSite.Talk+"3"),
            Job(BoardroomSite.Desk,DeskAt,Office+": desk drawer",BoardroomSite.Cabinet),
            Stage(BoardroomSite.Records,true,Point("Leadership records",DeskAt),"Take the records",2.8f,Objective("09 / Records",Office+": take the records"),BoardroomSite.Desk),
            Job(BoardroomSite.Accounts,AccountsAt,Other+": payment book, accounts",BoardroomSite.Records),
            Job(BoardroomSite.Bolts,BoltsAt,Other+": side door, typing pool",BoardroomSite.Accounts),
            Stage(BoardroomSite.Notes,false,Point("Desk in the typing pool",NotesAt),"Read the meeting notes",2.6f,Objective("Optional / notes","Optional: meeting notes, typing pool"))};
        foreach(var s in flow.stages)if(s.condition==MissionCondition.Interact)s.holdSeconds=1;
        flow.complications=Array.Empty<MissionComplication>();
        var gate=Group("Extraction / side gate",root);gate.position=Floor(ExitAt)+Vector3.up*.8f;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(4,3,5);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;flow.extraction=exit;
        flow.extractionBriefing=Objective("12 / Side gate","Leave by the side gate");manager.requiredObjectives=flow.stages.Where(s=>s.required).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();var prompt=root.gameObject.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;var rules=root.gameObject.AddComponent<MissionLightRules>();rules.player=player;rules.darkSight=.5f;rules.zones=zones.ToArray();
        var site=root.gameObject.AddComponent<BoardroomSite>();site.flow=flow;site.lookouts=lookouts;site.rules=rules;site.rooms=looksOf.ToArray();site.fans=fans.ToArray();site.fansStay=3;site.ceilings=ceilings;site.roof=roof;site.roofBox=new Bounds(new Vector3(75,7.2f,54),new Vector3(111,4.2f,69));
        site.arriving=arriving.ToArray();site.arriveTo=Slots;site.arriveFrom=Coming;site.leaving=leaving.ToArray();foreach(var c in leaving)c.gameObject.SetActive(false);site.search=searching.Select((r,i)=>new BoardroomSite.NewRoute{guard=guards[Search[i].who],route=r}).ToArray();site.lastSearch=new BoardroomSite.NewRoute{guard=guards[8],route=lastLook};site.looker=guards[3];site.lookRoute=looking.Take(2).ToArray();
        site.torchBearers=new[]{guards[0],guards[10],guards[7],guards[11]};site.torches=site.torchBearers.Select(g=>Torch(g)).ToArray();site.alwaysTorches=2;foreach(var t in site.torches.Skip(2))t.SetActive(false);
        site.kitchenShut=kitchenShut;site.kitchenOpen=kitchenOpen;site.yardSide=yardSide;site.yardSideOpen=yardSideOpen;site.pantrySide=pantrySide;site.pantrySideOpen=pantrySideOpen;site.sideShut=sideShut;site.sideOpen=sideOpen;site.frontDoor=Point("Front door",new Vector3(75,0,18.4f));site.boardroomDoor=Point("Boardroom doors",new Vector3(83,0,68.6f));site.sideDoor=Point("Side door",BoltsAt);site.hatch=Point("Hatch",HatchAt);
        site.records=recordsProp;site.notes=notesProp;site.book=bookProp;
        site.talk=new[]{new BoardroomSite.Line{part=1,from=2,until=8.5f,words="MEMBER: Seven of us signed."},new BoardroomSite.Line{part=1,from=11,until=18.5f,words="OFFICIAL: Seven of us signed for supplies."},new BoardroomSite.Line{part=2,from=2,until=8.5f,words="MEMBER: And the men?"},new BoardroomSite.Line{part=2,from=10.5f,until=18.5f,words="OFFICIAL: Move them tonight.\nThe one at RIBCAGE stays."},new BoardroomSite.Line{part=3,from=6,until=18.5f,words="MEMBER: And if somebody asks?"}};
        {var near=Lamp("Light on the player",Start+new Vector3(0,4.6f,-1.2f),new Color(1,.90f,.74f),6,9);site.glow=near;}
        var rim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Guard rim.mat");if(rim==null){rim=new Material(Shader.Find("Cold State/Guard Rim"));AssetDatabase.CreateAsset(rim,Folder+"/Guard rim.mat");}rim.SetColor("_Color",new Color(1,.80f,.52f));rim.SetFloat("_Power",2.4f);EditorUtility.SetDirty(rim);site.rim=rim;
        named.Clear();BuildEye(root,site);BuildLog(root,site);BuildPeople(root,site);File.Delete(Evidence+"/feet.txt");BuildOpening(root,cine);BuildInterludes(root,flow,site,guards);BuildWork(root,flow,site);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=BoardroomSite.Records;save.saveAfterSequence=site.aliveScene;save.guards=guards;save.hidingSpots=Enumerable.Range(1,5).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();site.save=save;
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=10;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=BoardroomSite.Index,text="FILE INDEX\n"+Gold+"“D-17: TAKEN OUT TONIGHT. TO THE DIRECTOR. TO BE BURNED.”</color>\nThe tea pantry has a hatch to the boardroom."},
            new EnvironmentalIntel.Cue{objectiveId=BoardroomSite.Records,text="DECISION: "+Gold+"“D-17. NO RECORD TO BE KEPT. AGREED: 7 OF 7. BURN TONIGHT”</color>\nTRANSFER SLIP: "+Gold+"“NAME: ROOK. TO: RIBCAGE.\nMOVED: 24 DAYS AGO. CONDITION: ALIVE”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=BoardroomSite.Accounts,text="PAYMENT BOOK\n"+Gold+"“RIBCAGE. FOOD FOR ONE. PAID EVERY WEEK.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=BoardroomSite.Notes,text="MEETING NOTES\n"+Gold+"“ITEM 3, STRUCK OUT: WHAT DO WE TELL THE FAMILIES?\nNO ANSWER”</color>"}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=24;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        site.banner=Overlay("A short line",root,out var words,null);site.bannerWords=words;site.banner.sortingOrder=69;{var b=(RectTransform)words.transform.parent;b.anchorMin=new Vector2(.27f,.70f);b.anchorMax=new Vector2(.73f,.77f);foreach(var g in site.banner.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.banner.gameObject.SetActive(false);}
        var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=BoardroomSite.Notes;mastery.routeId=BoardroomSite.Talk+"3";mastery.timeTargetSeconds=1320;mastery.optionalIntelLabel="Meeting notes";mastery.routeLabel="The whole talk heard";mastery.timeTargetLabel="Under 22:00";
        mastery.narrativeHandoff="The leaders knew, and lied together. The slip names RIBCAGE, and the photograph is from yesterday.";mastery.completionObjective="You have the decision, the transfer slip and the photograph.\nThe one at RIBCAGE is alive.\nNext: RIBCAGE.";manager.missionMastery=mastery;site.mastery=mastery;
        foreach(var (n,at,size) in new[]{("Back yard",new Vector3(-4,0,40),new Vector2(38,80)),("Kitchen",new Vector3(33,0,42),new Vector2(26,16)),("Stores",new Vector3(33,0,57),new Vector2(26,14)),("Old files",new Vector3(33,0,76),new Vector2(26,24)),("Pantry",new Vector3(54,0,79),new Vector2(16,18)),("Boardroom",new Vector3(83,0,79),new Vector2(42,18)),("Courtyard",new Vector3(75,0,52),new Vector2(46,24)),("Director",new Vector3(117,0,74),new Vector2(26,28)),("Secretary",new Vector3(117,0,53),new Vector2(26,14)),("Accounts",new Vector3(117,0,33),new Vector2(26,26)),("Waiting",new Vector3(96,0,27),new Vector2(16,14)),("Lobby",new Vector3(75,0,27),new Vector2(26,14)),("Typing pool",new Vector3(41,0,27),new Vector2(42,14)),("Front garden",new Vector3(75,0,-4),new Vector2(150,34)),("Side gate",new Vector3(152,0,4),new Vector2(8,8))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues",root);foreach(var k in flow.stages.Where(q=>!spots.ContainsKey(q.objectiveId)))CampaignReadabilityAuthoring.AddCue(cues,flow,k.destination,new[]{k.objectiveId},false,false,CampaignReadabilityAuthoring.CueMaterial());foreach(var cue in cues.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
        site.named=named.ToArray();flow.ValidatePlan();ConfigureGameplayCamera(site);var main=Camera.main;main.clearFlags=CameraClearFlags.SolidColor;main.backgroundColor=RenderSettings.fogColor;
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,q) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=q;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }

    // ---- The long jobs. The three parts of the talk are jobs as well: they wait for whoever has to hide.
    static readonly Dictionary<string,Transform> spots=new Dictionary<string,Transform>();
    static void BuildWork(Transform root,MissionFlowController flow,BoardroomSite site)
    {
        var w=root.gameObject.AddComponent<LongWork>();w.flow=flow;w.site=site;site.work=w;LongWork.Job J(string id,string doing,float seconds,params float[] loud)=>new LongWork.Job{stageId=id,doing=doing,seconds=seconds,loud=loud,at=spots[id],off=jobLamps.TryGetValue(id,out var l)?l:null,reach=id.StartsWith(BoardroomSite.Talk)?3:2.6f};
        w.jobs=new[]{J(BoardroomSite.Lock,"Opening the lock",20),J(BoardroomSite.Index,"Reading the file index",24),J(BoardroomSite.Talk+"1","Listening, part 1",20),J(BoardroomSite.Talk+"2","Listening, part 2",20),J(BoardroomSite.Talk+"3","Listening, part 3",20),J(BoardroomSite.Cabinet,"Searching the iron cabinet",32,.5f),J(BoardroomSite.Desk,"Opening the desk drawer",26),J(BoardroomSite.Accounts,"Copying the payment book",26),J(BoardroomSite.Bolts,"Drawing the bolts",22,.55f)};
        w.counts=new[]{new LongWork.Count{title="Listen to the meeting",ids=Three(BoardroomSite.Talk)}};
        w.panel=Overlay("Work in progress",root,out var label,null);w.panel.sortingOrder=64;var box=(RectTransform)label.transform.parent;box.anchorMin=new Vector2(.30f,.235f);box.anchorMax=new Vector2(.64f,.30f);w.words=label;label.fontSize=22;var track=Card(box,"Progress",Vector2.zero,new Vector2(1,.12f),new Color(1,1,1,.14f));w.fill=Card(track,"Fill",Vector2.zero,new Vector2(.002f,1),new Color(1,.76f,.25f));foreach(var g in w.panel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;w.panel.gameObject.SetActive(false);
        foreach(var j in w.jobs)CampaignReadabilityAuthoring.AddCue(root,flow,j.at,new[]{j.stageId},false,false,CampaignReadabilityAuthoring.CueMaterial());
        foreach(var cue in root.GetComponentsInChildren<MissionAreaCue>(true))if(cue.localLight!=null){Object.DestroyImmediate(cue.localLight.gameObject);cue.localLight=null;}
    }

    // ---- The people at the table. Nobody has a name or a title.
    static Animator Sitter(int n,Transform parent,Vector3 at,float yaw)
    {
        var a=Actor(new[]{"SM_Chr_Civilian_Male_01","SM_Chr_Civilian_Male_02"}[n%2],parent,at,yaw);a.name=n==7?"Official":"Member "+(n+1);
        // A second material: brown skin, dark hair. The shared one stays as it is.
        foreach(var r in a.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>{if(m==null)return m;string path=Folder+"/"+Safe("Member "+m.name)+".mat";var c=AssetDatabase.LoadAssetAtPath<Material>(path);if(c==null){c=new Material(m);AssetDatabase.CreateAsset(c,path);}else c.CopyPropertiesFromMaterial(m);if(c.HasProperty("_BaseColor"))c.SetColor("_BaseColor",new Color(.50f,.40f,.34f));EditorUtility.SetDirty(c);return c;}).ToArray();
        return a;
    }
    static void BuildPeople(Transform root,BoardroomSite site)
    {
        var group=Group("People at the table / cannot be targeted",root);var d=group.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("BoardroomPeople",24);d.playOnAwake=true;d.extrapolationMode=DirectorWrapMode.Loop;for(int i=0;i<8;i++){var (at,yaw)=Seats[i];var chair=Group("Seat "+(i+1),group);chair.SetPositionAndRotation(at+Quaternion.Euler(0,yaw,0)*new Vector3(0,.50f,.12f),Quaternion.Euler(0,yaw,0));var who=Sitter(i,chair,chair.position,yaw);Motion(d,who,(Sit,0,24));}
        EditorUtility.SetDirty(d.playableAsset);site.people=group.gameObject;group.gameObject.SetActive(false);
    }

    // ---- Papers
    static readonly List<TMP_Text> named=new List<TMP_Text>();static Texture2D paper,photo;
    static readonly Color BlueInk=new Color(.13f,.25f,.42f);
    // The photograph is taken here once: the man himself, a bare wall, a tower and twenty-three marks.
    static void Photo()
    {
        var set=Group("Photograph",null);set.position=new Vector3(0,-400,0);var wall=Material("Photo wall",new Color(.62f,.60f,.56f));var ink=Material("Photo ink",new Color(.13f,.12f,.11f));Box("Wall",set,new Vector3(0,3,0),new Vector3(16,8,.2f),wall);Box("Floor",set,new Vector3(0,-.1f,-3),new Vector3(16,.2f,6),Material("Photo floor",new Color(.33f,.31f,.28f)));
        void Stick(float x,float y,float w,float h,float turn=0){var b=Box("Mark",set,new Vector3(x,y,-.12f),new Vector3(w,h,.03f),ink);b.transform.localRotation=Quaternion.Euler(0,0,turn);}for(int i=0;i<23;i++)Stick(1.35f+(i%12)*.24f+(i>11?.06f:0),i<12?3.15f:2.35f,.05f,.52f,i*37%11-5);
        foreach(var (x,y,w,h) in new[]{(-2.6f,1.9f,1.1f,.06f),(-2.45f,2.5f,.06f,1.2f),(-2.75f+.95f,2.5f,.06f,1.2f),(-2.1f,3.1f,1.1f,.06f),(-2.62f,3.3f,.06f,.4f),(-1.6f,3.3f,.06f,.4f),(-2.42f,3.48f,.4f,.06f),(-1.8f,3.48f,.4f,.06f),(-2.1f,3.3f,.06f,.3f)})Stick(x,y,w,h);
        var man=Actor("rook",set,set.position+new Vector3(-.15f,0,-1.2f),180);var clip=AssetDatabase.LoadAllAssetsAtPath(Stand).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));var graph=PlayableGraph.Create("Photo");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Photo",man).SetSourcePlayable(play);play.SetTime(.5);graph.Evaluate();man.transform.SetPositionAndRotation(set.position+new Vector3(-.15f,0,-1.2f),Quaternion.Euler(0,176,0));
        var lamp=Lamp("Flash",set.position+new Vector3(1.5f,4,-6),Color.white,40,16);var was=(RenderSettings.fogDensity,lamp);RenderSettings.fogDensity=0;string shot=Evidence+"/photograph.png";Capture("photograph",set.position+new Vector3(0,2.3f,-7.4f),set.position+new Vector3(0,2.1f,0),false,0,38);RenderSettings.fogDensity=was.Item1;graph.Destroy();Object.DestroyImmediate(lamp.gameObject);Object.DestroyImmediate(set.gameObject);
        var raw=new Texture2D(2,2);raw.LoadImage(File.ReadAllBytes(shot));var t=new Texture2D(600,450,TextureFormat.RGBA32,false);for(int y=0;y<450;y++)for(int x=0;x<600;x++){float u=(x+.5f)/600,v=(y+.5f)/450;var c=raw.GetPixelBilinear(.5f+(u-.5f)*(600f/450*9/16),v);float g=Mathf.Pow(c.grayscale,.85f)*(1-.5f*new Vector2(u-.5f,v-.5f).sqrMagnitude*1.6f)+(Rnd(x,y,9)-.5f)*.05f;t.SetPixel(x,y,new Color(g*.98f,g*.93f,g*.82f,1));}Object.DestroyImmediate(raw);photo=Store("Photograph of Rook",t);
    }
    static void PageCard(Transform parent,int page,float scale)
    {
        var size=new Vector2(600,512);var r=Card(parent,"Paper "+page,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.clear);r.sizeDelta=size;r.localScale=Vector3.one*scale;r.GetComponent<Image>().enabled=false;var shade=Card(r,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,.42f));shade.anchoredPosition=new Vector2(10,-12);var back=Picture(r,"Sheet",paper,Vector2.zero,Vector2.one);back.color=page==3?new Color(.96f,.95f,.91f):page==4?new Color(.92f,.87f,.71f):page==5?new Color(.80f,.86f,.80f):PaperC;
        void Head(string title,string under){Line(r,title,new Vector2(.055f,.855f),new Vector2(.95f,.96f),42,InkC);Line(r,under,new Vector2(.055f,.795f),new Vector2(.95f,.86f),23,SoftInk);Card(r,"Rule",new Vector2(.055f,.783f),new Vector2(.945f,.789f),SoftInk);}
        void Row(int i,string small,string words,Color ink,float step=.145f){float y=.70f-i*step;Line(r,small,new Vector2(.055f,y),new Vector2(.95f,y+.055f),21,SoftInk);var l=Line(r,words,new Vector2(.055f,y-.075f),new Vector2(.96f,y+.005f),34,ink);l.enableAutoSizing=true;l.fontSizeMax=34;l.fontSizeMin=18;}
        if(page==1){Head("DECISION","D-17");Row(0,"","NO RECORD TO BE KEPT",InkC);Row(1,"AGREED","7 OF 7",InkC);Row(2,"","BURN TONIGHT",RedInk);}
        else if(page==2){Head("TRANSFER SLIP","One prisoner");Row(0,"NAME","ROOK",InkC,.165f);Row(1,"TO","RIBCAGE",RedInk,.165f);Row(2,"MOVED","24 DAYS AGO",InkC,.165f);Row(3,"CONDITION","ALIVE",BlueInk,.165f);}
        else if(page==3){var p=Picture(r,"Photograph",photo,new Vector2(.04f,.15f),new Vector2(.96f,.95f));p.color=Color.white;Line(r,"RIBCAGE, yesterday",new Vector2(.06f,.02f),new Vector2(.95f,.13f),30,InkC);}
        else if(page==4){Head("MEETING NOTES","Typing pool");Row(0,"ITEM 3, STRUCK OUT","WHAT DO WE TELL THE FAMILIES?",InkC);Stroke(r,size,new Vector2(.05f,.665f),new Vector2(.93f,.672f),4,RedInk);Row(2,"","NO ANSWER",RedInk);}
        else{Head("FILE INDEX","Old files");Row(0,"FILE","D-17",RedInk);Row(1,"TAKEN OUT","TONIGHT, TO THE DIRECTOR",InkC);Row(2,"AFTER","TO BE BURNED",RedInk);}
    }
    // All papers and the talk can be read again at any time.
    static void BuildLog(Transform root,BoardroomSite site)
    {
        var c=Overlay("Papers",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=73;var tab=Press(c.transform,"PAPERS",0,0,116,54,new Color(.03f,.055f,.08f,.82f),21);var tr=(RectTransform)tab.transform;tr.anchorMin=new Vector2(.018f,.53f);tr.anchorMax=new Vector2(.090f,.59f);tr.offsetMin=tr.offsetMax=Vector2.zero;site.logOpen=tab;
        var p=Sheet(c,1500,700);Fixed(Line(p,"PAPERS",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-500,308,440,48);site.logClose=Press(p,"CLOSE",660,306,140,56,new Color(.17f,.22f,.26f));var papers=new List<BoardroomSite.Paper>();RectTransform Slot(string id,string name,float x,float y,float w,float h){var r=Fixed(Card(p,name,Vector2.zero,Vector2.one,Color.clear),x,y,w,h);papers.Add(new BoardroomSite.Paper{stageId=id,page=r.gameObject});return r;}
        var ids=new[]{BoardroomSite.Records,BoardroomSite.Records,BoardroomSite.Records,BoardroomSite.Notes,BoardroomSite.Index};for(int i=0;i<5;i++)PageCard(Slot(ids[i],"Page "+(i+1),-592+i*296,116,284,242),i+1,284/600f);{var box=Slot("","What was said",0,-190,1440,280);box.GetComponent<Image>().color=new Color(.09f,.13f,.165f,1);}
        void Said(string id,string words,float y){var box=Slot(id,"Said / "+id,0,y,1400,46);Line(box,words,Vector2.zero,Vector2.one,24,new Color(.92f,.93f,.90f));}Said("","The meeting, heard through the pantry hatch:",-80);Said(BoardroomSite.Talk+"1","MEMBER: Seven of us signed.   OFFICIAL: Seven of us signed for supplies.",-126);Said(BoardroomSite.Talk+"2","MEMBER: And the men?   OFFICIAL: Move them tonight. The one at RIBCAGE stays.",-172);Said(BoardroomSite.Talk+"3","MEMBER: And if somebody asks?   OFFICIAL: The operation never existed.",-218);Said(BoardroomSite.Records,"GUARD: Lock the back. Check the rooms.",-264);Said(BoardroomSite.Accounts,"Payment book: RIBCAGE. Food for one. Paid every week.",-310);
        site.log=c;site.logPanel=p.gameObject;site.papers=papers.ToArray();p.gameObject.SetActive(false);c.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("BoardroomOpening",9);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;var at=new Vector3(42,0,-11.4f);var hero=Actor("ahmed",actors,at,38);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Idle,0,9));cine.actorStaging=new[]{Still(hero,at,38,Seen(at))};
        var cars=Shot(d,"01 / The cars",new Vector3(34.6f,5.2f,-19),new Vector3(66,1.2f,2),0,5.4f,50);var near=Shot(d,"02 / Behind the hedge",new Vector3(46.4f,2.9f,-7.4f),new Vector3(42,1.7f,-11.4f),5.4f,1.8f,42);var door=Shot(d,"03 / The front door",new Vector3(76.6f,3.1f,-3),new Vector3(75,2.5f,20),7.2f,1.8f,44);cine.shots=new[]{cars,near,door};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=1.6f;
        Dolly(d,cars,"BoardroomCarsShot",new Vector3(36.4f,4.9f,-18),0,5.4f,true);Dolly(d,near,"BoardroomHedgeShot",new Vector3(46,2.8f,-7.8f),5.4f,1.8f,true);Dolly(d,door,"BoardroomDoorShot",new Vector3(76.4f,3,-1),7.2f,1.8f,true);cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,BoardroomSite site,NPCController[] guards)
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
        // 2. The hatch.
        var hatch=Scene("BoardroomHatch",BoardroomSite.Pantry,6,new Vector3(59.5f,0,80.4f),90,out var text,(Stand,0,6));var d=hatch.director;var a=Shot(d,"02 / The hatch",new Vector3(54.6f,3.5f,77.8f),new Vector3(63,2.5f,80.8f),0,3.4f,46);var b=Shot(d,"02 / Through the gap",new Vector3(61.1f,2.95f,80.4f),new Vector3(82,1.7f,79.2f),3.4f,2.6f,46);hatch.cameras=new[]{a,b};Dolly(d,a,"BoardroomHatchShot",new Vector3(55.4f,3.4f,78.3f),0,3.4f,true);Dolly(d,b,"BoardroomGapShot",new Vector3(61.5f,2.9f,80.4f),3.4f,2.6f,true);site.hatchScene=hatch;Fill(hatch,new Vector3(57,4.4f,78.4f),new Color(1,.92f,.78f),7,9);
        // 3 and 4 in one piece: the last words, and the light goes. Skip goes from one to the next.
        var meet=Scene("BoardroomMeeting",BoardroomSite.Talk+"3",18,new Vector3(59.5f,0,80.4f),90,out text,(Stand,0,18));meet.parts=new[]{12f};d=meet.director;a=Shot(d,"03 / The table",new Vector3(71.4f,3.7f,76.2f),new Vector3(92,1.7f,79.6f),0,6.4f,50);b=Shot(d,"03 / It never existed",new Vector3(87.6f,2.9f,77.6f),new Vector3(93.8f,2.05f,79.1f),6.4f,5.6f,36);var c=Shot(d,"04 / No light",new Vector3(48,3.0f,36),new Vector3(70,2.5f,66),12,6,54);meet.cameras=new[]{a,b,c};
        Dolly(d,a,"BoardroomTableShot",new Vector3(73,3.5f,76.8f),0,6.4f,true);Dolly(d,b,"BoardroomNeverShot",new Vector3(88.4f,2.8f,77.9f),6.4f,5.6f,true);Dolly(d,c,"BoardroomDarkShot",new Vector3(48.8f,3.0f,37),12,6,true);Say(d,text,(7.2,3.8,"OFFICIAL: The operation never existed."));site.meetingScene=meet;Fill(meet,new Vector3(80,4.5f,77.4f),new Color(1,.82f,.56f),12,14);Fill(meet,new Vector3(90.6f,4.3f,77.6f),new Color(1,.84f,.60f),22,12);
        // 5 and 6: he is alive; the kitchen is locked.
        var desk=new Vector3(120.6f,0,75.5f);var alive=Scene("BoardroomAlive",BoardroomSite.Records,20,desk,8,out text,(Stand,0,20));alive.parts=new[]{14f};d=alive.director;a=Shot(d,"05 / The slip",new Vector3(114.8f,3.5f,70.8f),new Vector3(121,2.0f,77.4f),0,7.4f,46);b=Shot(d,"05 / Alive",new Vector3(123.4f,3.0f,79.6f),new Vector3(120.5f,2.5f,75.4f),7.4f,6.6f,38);c=Shot(d,"06 / The kitchen door",new Vector3(39.6f,3.4f,47.8f),new Vector3(24,1.9f,41.4f),14,6,52);alive.cameras=new[]{a,b,c};
        Dolly(d,a,"BoardroomSlipShot",new Vector3(115.6f,3.4f,71.4f),0,7.4f,true);Dolly(d,b,"BoardroomAliveShot",new Vector3(122.9f,2.95f,79),7.4f,6.6f,true);Dolly(d,c,"BoardroomKitchenShot",new Vector3(38.4f,3.3f,47.2f),14,6,true);Lay(alive,2,new Vector2(.18f,.62f),370,4,1.2,6.4);Lay(alive,3,new Vector2(.82f,.60f),400,-4,4.6,9.2);Say(d,text,(9.8,3.4,"AHMED: He’s alive."),(16.4,3.2,"GUARD: Lock the back. Check the rooms."));Fill(alive,new Vector3(119,4.6f,73.4f),new Color(1,.84f,.60f),9,11);Fill(alive,new Vector3(30,4.6f,43.4f),new Color(.80f,.88f,1),6,13);site.aliveScene=alive;alive.keepClear=new Bounds(new Vector3(33,0,44),new Vector3(30,20,24));
        {var man=Soldier(0,alive.actors.transform,new Vector3(27,0,42),270);float pace=Pace(man,Walk);Motion(d,man,(Walk,0,16.2),(Stand,16.2,3.8));var stop=new Vector3(21.9f,0,42);alive.actorStaging=alive.actorStaging.Append(Place(man,stop+Vector3.right*pace*2.2f,stop,14,16.2f,270,0)).ToArray();var other=Soldier(1,alive.actors.transform,new Vector3(31.4f,0,40),200);Motion(d,other,(Stand,0,20));var beam=Torch(other);Between(d,beam,16.6,3.4);alive.actorStaging=alive.actorStaging.Append(Still(other,new Vector3(31.4f,0,40),200,0)).ToArray();foreach(var q in new[]{man,other})Between(d,q.gameObject,14,6);}
        // 7. Under the street light.
        var end=Scene("BoardroomStreet","",10,StreetAt,200,out text,(Stand,0,10));d=end.director;a=Shot(d,"07 / Street light",new Vector3(164.6f,2.9f,-3.4f),new Vector3(160.6f,2.25f,5),0,10,46);end.cameras=new[]{a};Dolly(d,a,"BoardroomStreetShot",new Vector3(163.8f,2.8f,-2.2f),0,10,true);Lay(end,3,new Vector2(.20f,.56f),330,5,1.6,7.4);Fill(end,new Vector3(161.6f,5.4f,1),new Color(1,.80f,.50f),16,11);
        foreach(var s in new[]{hatch,meet,alive,end})s.guards=guards;flow.interludes=new[]{hatch,meet,alive};flow.closing=end;foreach(var s in flow.interludes.Append(end)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
    static string walkClip;static string Walk{get{if(walkClip!=null)return walkClip;var probe=Group("Walk probe",null);var who=Actor("ahmed",probe,Start,0);var told="";foreach(var q in new[]{"Assets/Model/Character/1toonteen/Model/Female Walk.fbx","Assets/SoldierAnimationPack/Animations/Characters/Soldier/Soldier@Walk_Heavy.fbx","Assets/Model/Animations/TTBWalk2.FBX",Creep}){var c=AssetDatabase.LoadAllAssetsAtPath(q).OfType<AnimationClip>().FirstOrDefault(k=>!k.name.StartsWith("__preview__"));if(c==null||!c.isHumanMotion){told+=q+" is no human motion\n";continue;}float v=0;try{v=Pace(who,q);}catch(InvalidOperationException){}told+=q+" pace "+v.ToString("F2")+"\n";if(v>.5f&&v<2.4f&&walkClip==null)walkClip=q;}Object.DestroyImmediate(probe.gameObject);File.WriteAllText(Evidence+"/walk.txt",told+walkClip);return walkClip??=Creep;}}
    static void EndLooks(Waypoint[] ws,Vector3[] line,float a=3.4f,float b=2.8f){foreach(var (k,to,from) in new[]{(0,line[0],line[1]),(line.Length-1,line[line.Length-1],line[line.Length-2])}){float y=Quaternion.LookRotation(to-from).eulerAngles.y;looks.Add(new GuardLookouts.Look{stop=ws[k],yaw=new[]{Mathf.Repeat(y+62,360),Mathf.Repeat(y-62,360)},hold=new[]{a,b}});}}
    static void Catalog()
    {
        // The mission is known to the campaign, but not released: that is decided by a person.
        var catalog=CampaignProgressionManager.Catalog;var so=new SerializedObject(catalog);var list=so.FindProperty("missions");int at=-1;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue==ScenePath)at=i;
        if(at<0){at=list.arraySize++;var e=list.GetArrayElementAtIndex(at);e.FindPropertyRelative("missionId").stringValue="LTA_019";e.FindPropertyRelative("displayName").stringValue="BOARDROOM BREACH";e.FindPropertyRelative("scenePath").stringValue=ScenePath;e.FindPropertyRelative("campaignOrder").intValue=19;e.FindPropertyRelative("thumbnail").objectReferenceValue=null;e.FindPropertyRelative("availableInRelease").boolValue=false;}
        list.GetArrayElementAtIndex(at).FindPropertyRelative("description").stringValue="An old government house at midnight. Seven people agree that it never happened. Listen, find what they want to burn, and leave another way.";so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
    }
    static string[] Three(string id,int n=3)=>Enumerable.Range(1,n).Select(i=>id+i).ToArray();
    static RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
    static Button Press(Transform parent,string words,float x,float y,float w,float h,Color color,float letters=25){var r=Fixed(Card(parent,words,Vector2.zero,Vector2.one,color),x,y,w,h);var i=r.GetComponent<Image>();i.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;Line(r,words,Vector2.zero,Vector2.one,letters,Color.white,TextAlignmentOptions.Center);return b;}
    static RectTransform Sheet(Canvas c,float w,float h){var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(w,h);panel.GetComponent<Image>().raycastTarget=true;return panel;}
    static void Pages(){var t=new Texture2D(300,256,TextureFormat.RGBA32,false);for(int y=0;y<256;y++)for(int x=0;x<300;x++){float u=(x+.5f)/300,v=(y+.5f)/256,e=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));var c=Aged(u,v,Color.white*(.94f+.06f*Mathf.PerlinNoise(u*34,v*30)),15);c*=Mathf.Lerp(.86f,1,Mathf.Clamp01(e*16));c.a=1;t.SetPixel(x,y,c);}paper=Store("Old paper",t);}
    static void BuildEye(Transform root,BoardroomSite site)
    {
        float Lid(float x,float k)=>k*(1-Mathf.Pow(Mathf.Abs(x-.5f)/.44f,2));float Edge(float d)=>Mathf.Clamp01(1-Mathf.Abs(d)*26);
        var open=Painted("Eye open",128,128,(x,y)=>{float d=y-.5f,l=Lid(x,.24f);if(l<-.01f)return 0;float r=new Vector2(x-.5f,d).magnitude;return Mathf.Max(Mathf.Max(Edge(d-l),Edge(d+l)),Mathf.Abs(d)<l?Mathf.Clamp01((.15f-r)*40)*(1-Mathf.Clamp01((.055f-r)*60)):0);});var shut=Painted("Eye shut",128,128,(x,y)=>{float d=y-.5f,l=Lid(x,.17f),a=l>-.01f?Edge(d+l):0;foreach(float q in new[]{.22f,.36f,.5f,.64f,.78f}){float ly=.5f-Lid(q,.17f);var from=new Vector2(q,ly);var to=from+new Vector2((q-.5f)*.32f,-.13f);var e=to-from;float k=Mathf.Clamp01(Vector2.Dot(new Vector2(x,y)-from,e)/e.sqrMagnitude);a=Mathf.Max(a,Mathf.Clamp01(1.4f-(new Vector2(x,y)-from-e*k).magnitude*36));}return a;});
        var c=Overlay("Light and dark / eye",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=58;var plate=Card(c.transform,"Plate",new Vector2(.018f,.60f),new Vector2(.074f,.70f),new Color(.03f,.055f,.08f,.62f));var fit=Picture(plate,"Eye",open,new Vector2(.06f,.06f),new Vector2(.94f,.94f));foreach(var g in c.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.eyeCanvas=c;site.eye=fit;site.eyeOpen=open;site.eyeShut=shut;c.gameObject.SetActive(false);
    }
}
