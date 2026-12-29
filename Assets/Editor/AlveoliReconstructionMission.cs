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

// Guards in two shifts, objectives, seals and evidence, and the seven cutscenes.
public static partial class AlveoliReconstruction
{
    static readonly (string area,Vector3[] route,float pause)[] Posts={
        ("A1 ledge, west",L(30,49,31,63,30,27),8),("A2 ledge, north-west",L(40,77,63,77),8),("A3 ledge, north",L(74,84,97,84,69,84),8),("A4 ledge, north-east",L(127,77.8f,109,77.8f),8),("A5 ledge, east",L(133,41,133.6f,49,133.6f,23),8),("A6 ledge, south",L(66,10.5f,104,10.5f,53,10.5f),8),("A7 floor, west",L(54,55,54,61,54,46.6f),8),("A8 doors 3 to 5",L(92,57,103,57,76,57),8),("A9 steps to tunnel",L(118,42,119,50,121,36),8),
        ("A10 foreman",L(106,80,62,79,31.6f,60,31.4f,45,34.4f,36,63.4f,36,68,49,90,50.6f,110,53,132,53,129,68,124,77),4),("A11 floor, south",L(72,25.4f,100,25.4f),8),("A12 ledge, south-east",L(110,12.5f,131,11.5f),8),
        ("B1 foot of the main ramp",L(31,44),999),("B2 ledge, north",L(58,78,80,78,46,78),8),("B3 ledge, north-east",L(110,80,110,84,111,74),8),("B4 top of the east steps",L(136,62,136,54),8),("B5 ledge, south",L(100,9,116,10,70,10),8),("B6 foot of the floor ramp",L(63,42,64,49,63,30.6f),8),("B7 doors 1 to 4",L(78,64,89,64,56,64),8),("B8 east steps to tunnel",L(108,50,113,46,120,37),8),("B9 ledge, west",L(28,60,28,33),8),("B10 ledge, south-west",L(41,13.4f,64,12),8),("B11 floor, middle",L(72,55,92,54),8)};
    static Waypoint[] awayPoint;
    static NPCController[] Patrols()
    {
        var group=Group("Patrol routes / one per guard",world);looks.Clear();missing.Clear();
        for(int i=0;i<23;i++)
        {
            var g=crew[i];g.gameObject.SetActive(true);g.enabled=true;g.name="Insurgent "+Posts[i].area.Split(' ')[0];g.transform.localScale*=1.8f/Mathf.Max(.01f,g.transform.lossyScale.y);var line=Posts[i].route;bool stands=line.Length==1;var ws=Route("Patrol / "+Posts[i].area,line,group,stands?999:Posts[i].pause);g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();a.enabled=true;
            // The second shift waits down the road, two by two, until the horn.
            var from=i<12?ws[0].transform.position:Floor(new Vector3(-11-2.5f*((i-12)/2),0,46.6f+2.8f*((i-12)%2)));g.transform.position=from+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=i>11?Quaternion.Euler(0,90,0):Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));var f=g.GetComponent<FieldOfView>();f.enabled=true;f.obstacleMask|=1;f.sightHeight=1.6f;
            if(stands){looks.Add(new GuardLookouts.Look{stop=ws[0],yaw=new[]{100f,20f,190f},hold=new[]{8f,8f,8f}});continue;}
            for(int k=0;k<ws.Length;k++){var d=ws[(k+1)%ws.Length].transform.position-ws[k].transform.position;float y=Quaternion.LookRotation(new Vector3(d.x,0,d.z)).eulerAngles.y;looks.Add(new GuardLookouts.Look{stop=ws[k],yaw=new[]{y+150,y+40},hold=new[]{4f,3f}});}
        }
        awayPoint=Route("Down the road / the first shift goes home",Enumerable.Range(0,12).Select(i=>new Vector3(-27+2.2f*(i/2),0,i%2==0?46.6f:49.4f)).ToArray(),group,99);Require(missing.Count==0,"No ground at: "+string.Join("; ",missing));return crew.ToArray();
    }
    static partial void PopulateMission(){var guards=Patrols();foreach(var g in guards)Require(g.gameObject.activeInHierarchy,g.name+" is switched off with "+g.transform.parent?.name);BuildMission(All<PlayerScript>().Single(),guards);}

    // ---- Lead seals, drawn once and used on the doors, on the slip and in the close-up
    static readonly Color Lead0=new Color(.50f,.53f,.55f),Lead1=new Color(.34f,.37f,.40f),Mark1=new Color(.90f,.92f,.92f),PaperC=new Color(.92f,.89f,.82f),InkC=new Color(.15f,.14f,.14f),RedInk=new Color(.70f,.18f,.13f);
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
    static RectTransform Card(Transform parent,string name,Vector2 min,Vector2 max,Color color,float turn=0){var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;r.localRotation=Quaternion.Euler(0,0,turn);var i=g.GetComponent<Image>();i.color=color;i.raycastTarget=false;return r;}
    static TMP_Text Line(Transform parent,string text,Vector2 min,Vector2 max,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Left){var g=new GameObject("Text / "+text.Split('\n')[0],typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(parent,false);var l=g.GetComponent<TMP_Text>();l.font=font;l.fontSize=size;l.text=text;l.color=color;l.alignment=align;l.raycastTarget=false;l.fontStyle=FontStyles.Bold;l.enableWordWrapping=false;l.rectTransform.anchorMin=min;l.rectTransform.anchorMax=max;l.rectTransform.offsetMin=l.rectTransform.offsetMax=Vector2.zero;return l;}
    static RawImage SealImage(Transform parent,Texture picture,Vector2 centre,float size,string number,float letters,out TMP_Text label){var g=new GameObject("Seal",typeof(RectTransform),typeof(RawImage));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=centre;r.sizeDelta=Vector2.one*size;var i=g.GetComponent<RawImage>();i.texture=picture;i.raycastTarget=false;label=Line(g.transform,number,new Vector2(0,.17f),new Vector2(1,.42f),letters,Mark1,TextAlignmentOptions.Center);return i;}
    static AlveoliPit.LeadSeal[] SealProps()
    {
        return Enumerable.Range(0,6).Select(i=>
        {
            var picture=SealPicture(Marks[i].shape,Marks[i].notches);var s=seals[i];foreach(var t in s.GetComponentsInChildren<Transform>().Where(t=>t!=s&&t.name!="Wire").ToArray())if(t!=null)Object.DestroyImmediate(t.gameObject);
            var m=Material("Seal face "+Marks[i].shape+" "+Marks[i].notches,Color.white,true);m.SetTexture("_BaseMap",picture);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.5f);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;EditorUtility.SetDirty(m);
            var face=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(face.GetComponent<Collider>());face.name="Lead";face.transform.SetParent(s,false);face.transform.localPosition=new Vector3(0,0,-.05f);face.transform.localScale=Vector3.one*1.15f;face.GetComponent<Renderer>().sharedMaterial=m;Words(Marks[i].number,face.transform,s.position+new Vector3(0,-.24f,-.08f),Quaternion.identity,new Vector2(1,.4f),2.4f,Mark1).transform.localScale=Vector3.one/1.15f;
            return new AlveoliPit.LeadSeal{stageId=i==3?AlveoliPit.Seal:AlveoliPit.Wrong+(i+1),at=s,number=Marks[i].number,picture=picture,lead=face};
        }).ToArray();
    }
    static void BuildMission(PlayerScript player,NPCController[] guards)
    {
        var catalog=CampaignProgressionManager.Catalog;catalog.ForScene(ScenePath).description="Piece together a torn seal slip in an old quarry, reach the right sealed door, recover a box of papers, and get out while the guards change over.";EditorUtility.SetDirty(catalog);
        var manager=All<GameManager>().Single();var original=All<MissionObjective>().First(o=>o.objectiveText!=null);var oldArrow=All<ArrowTrigger>().FirstOrDefault(a=>a.lineRendererPrefab!=null);var line=oldArrow!=null?oldArrow.lineRendererPrefab:null;
        foreach(var t in All<CameraTrigger>())t.enabled=false;foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var q in All<DialogueManager>()){q.enabled=false;q.dialogueOnEnd=new UnityEvent();q.gameObject.SetActive(false);}
        foreach(var s in All<ScoreSystem>()){s.enabled=false;s.eventTaskHandler=new UnityEvent();s.textScore=null;}
        foreach(var o in All<MissionObjective>()){o.onStart=new UnityEvent();o.onComplete=new UnityEvent();o.gameObject.SetActive(false);}
        foreach(var a in All<ArrowTrigger>()){a.onTrigger=new UnityEvent();a.enabled=false;}
        foreach(var q in All<PlayableDirector>()){q.playOnAwake=false;q.enabled=false;}
        var root=missionRoot;var flow=root.gameObject.AddComponent<MissionFlowController>();flow.manager=manager;flow.player=player;manager.authoredMission=flow;manager.missionDisplayName="ALVEOLI ABYSS";
        var zoom=All<Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        foreach(var ui in new[]{zoom.gameObject,original.objectiveText.gameObject,manager.topContainer,manager.minimapCanvas,player.GetComponent<PlayerHealth>().abilityUI})if(ui!=null)for(var t=ui.transform;t!=null;t=t.parent){t.gameObject.SetActive(true);var c=t.GetComponent<Canvas>();if(c!=null)c.enabled=true;}
        for(var t=player.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);
        player.enabled=true;player.startingCameraHeading=0;foreach(var b in player.GetComponents<MonoBehaviour>())if(b!=null)b.enabled=!(b is StealthAbility s&&s.stealthButton==null||b is RampageAbility r&&r.rampageButton==null);var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;player.transform.position=Floor(Start)+Vector3.up*agent.baseOffset*Mathf.Abs(player.transform.lossyScale.y);player.transform.rotation=Quaternion.Euler(0,10,0);
        var health=player.GetComponent<PlayerHealth>();health.enabled=true;var bar=health.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);
        if(bar!=null){bar.gameObject.SetActive(true);bar.GetComponent<Canvas>().enabled=true;foreach(var sub in bar.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)){var so=new SerializedObject(sub);so.FindProperty("_quantity").objectReferenceValue=health.healthBhv;so.ApplyModifiedPropertiesWithoutUndo();sub.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);}bar.transform.position=player.transform.position+Vector3.up*3.45f;((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true).transform).anchoredPosition3D=Vector3.zero;}
        Transform Point(string name,Vector3 at){var t=Group(name,root);t.position=Floor(at);return t;}
        MissionObjective Objective(string name,string text){var o=Group(name,root).gameObject.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=original.objectiveText;o.presentation=original.presentation;o.timer=12;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
        MissionStage Stage(string id,bool required,Transform at,string label,float radius,MissionObjective words,params string[] after)=>new MissionStage{objectiveId=id,required=required,condition=label==null?MissionCondition.Reach:MissionCondition.Interact,destination=at,radius=radius,actionLabel=label??"",presentation=words,prerequisites=after};
        var down=Point("Foot of the metal steps",new Vector3(47,0,14.2f));var book=Point("Delivery book",BookAt);var slip=Point("Seal slip",SlipAt);var file=Point("Extra file",FileAt);var lever2=Point("Tunnel switch",SwitchAt);var box=Point("The box",BoxAt);var outside=Point("Outside door 4",new Vector3(DoorX[3],0,66.6f));var back=Point("The metal steps",new Vector3(47,0,-5));var ramp=Point("Top of the floor ramp",new Vector3(34,0,36));var stairs=Point("Top of the east steps",new Vector3(134.6f,0,53));var mouth=Point("Rail tunnel mouth",new Vector3(127.4f,0,35.3f));
        var lids=DoorX.Select((x,i)=>Point("Seal on door "+(i+1),new Vector3(x+1.6f,0,68))).ToArray();var over=Group("Tunnel / the pit decides",root);over.position=mouth.position+Vector3.up*7;var listen=Group("Recording / after the papers",root);listen.position=box.position+Vector3.up*7;
        var wrong=new[]{0,1,2,4,5};
        var spots=new Dictionary<string,Transform>();var work=WorkStages((name,at)=>Point(name,at),(name,text)=>Objective(name,text),root,spots);
        flow.stages=new[]{
            Stage(AlveoliPit.Enter,true,down,null,4,Objective("01 / Into the pit","01 / Go down into the pit\nTake the metal steps to the ledge.")),
            Stage(AlveoliPit.Book,true,book,"READ BOOK",3,Objective("02 / Delivery book","02 / Search the facility\nRead the delivery book in the office, north-west."),AlveoliPit.Enter),
            Stage(AlveoliPit.Slip,true,slip,"TAKE SLIP",3,Objective("02 / Seal slip","02 / Search the facility\nA piece of the seal slip lies in the hut on the east side."),AlveoliPit.Enter)}.Concat(work.TakeWhile(s=>!s.objectiveId.StartsWith(PitWork.Alarm))).Concat(new[]{
            Stage(AlveoliPit.Seal,true,lids[3],"BREAK SEAL",2.8f,Objective("07 / Match the seal","07 / Match the seal\nStand at a seal to look closer. All three marks must agree with the slip."),PitWork.Crane),
            Stage(AlveoliPit.Box,true,box,"TAKE BOX",3,Objective("07 / The box","07 / Recover the box\nThe door is open. Go in."),AlveoliPit.Seal),
            Stage(AlveoliPit.Recording,true,listen,null,.01f,Objective("07 / The papers","07 / Look through the box\nRead the papers. There is a recording too."),AlveoliPit.Box),
            Stage(AlveoliPit.Outside,true,outside,null,3.2f,Objective("07 / Leave the store","07 / Leave the store"),AlveoliPit.Recording),
            Stage(AlveoliPit.Back,true,back,null,3,Objective("08 / Go back","08 / Go back the way you came"),AlveoliPit.Outside),
            Stage(AlveoliPit.Shift,true,ramp,null,4,Objective("08 / Shift change","08 / Shift change: get off the floor\nBy the west ramp or the east steps."),AlveoliPit.Back)}).Concat(work.SkipWhile(s=>!s.objectiveId.StartsWith(PitWork.Alarm))).Concat(new[]{
            Stage(AlveoliPit.File,false,file,"READ FILE",2.8f,Objective("Optional / extra file","Optional: look in the pump house."),AlveoliPit.Enter),
            Stage(AlveoliPit.Switch,false,lever2,"OPEN TUNNEL",2.4f,Objective("Optional / tunnel switch","Optional: the red switch opens the rail tunnel."),AlveoliPit.Enter),
            Stage(AlveoliPit.Tunnel,false,over,null,.01f,Objective("Mastery / the tunnel","You left by the rail tunnel."),AlveoliPit.Outside)})
            .Concat(wrong.Select(i=>Stage(AlveoliPit.Wrong+(i+1),false,lids[i],"BREAK SEAL",2.8f,Objective("Seal / door "+(i+1),"This seal does not match."),PitWork.Crane))).ToArray();
        flow.stages.First(s=>s.objectiveId==AlveoliPit.Shift).alternativeDestinations=new[]{stairs,mouth};
        var shut=root.gameObject.AddComponent<MissionComplication>();shut.afterStageId=AlveoliPit.Outside;shut.supersededStageId=AlveoliPit.Back;shut.replacementStageId=AlveoliPit.Shift;shut.disableObjects=new[]{boxProp};flow.complications=new[]{shut};
        // One marker, which the pit moves to the nearer open way out.
        Transform Spot(string name,Vector3 at){var t=Group(name,root);at.y=H(at.x,at.z);t.position=at+Vector3.up*.8f;return t;}var gateExit=Spot("Way out / main gate",new Vector3(-9,0,48));var tunnelExit=Spot("Way out / rail tunnel",new Vector3(134,0,35.3f));
        var gate=Group("Extraction / the nearer way out",root);gate.position=gateExit.position;var trigger=gate.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(5,3,7);var rb=gate.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;var exit=gate.gameObject.AddComponent<MissionExtractionGate>();exit.flow=flow;exit.pulseBeacon=true;flow.extraction=exit;
        var guidance=gate.gameObject.AddComponent<ArrowTrigger>();guidance.player=player.gameObject;guidance.lineRendererPrefab=line;guidance.onTrigger=new UnityEvent();guidance.enabled=false;
        var beacon=Group("EXTRACT / blinking ground marker",gate);beacon.localPosition=Vector3.down*.7f;var vs=new List<Vector3>();var ts=new List<int>();
        for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=vs.Count;foreach(var (angle,r) in new[]{(a,2.4f),(a,2.65f),(b,2.4f),(b,2.65f)})vs.Add(new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r));ts.AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});}
        MeshObject("Extraction ring",beacon,SaveMesh("AlveoliExtractionRing",vs,new[]{ts}),Material("Extraction green",new Color(.2f,1,.55f),true)).isStatic=false;Words("EXTRACT",beacon,gate.position+Vector3.up*2,Quaternion.Euler(40,0,0),new Vector2(5,1),6,new Color(.55f,1,.7f));exit.beacon=beacon.gameObject;exit.markerRenderers=beacon.GetComponentsInChildren<Renderer>();
        flow.extractionBriefing=Objective("11 / Get out","11 / Get out of the quarry\nBy the main gate, or by the rail tunnel if it is open.");manager.requiredObjectives=flow.stages.Where(s=>s.required&&s.objectiveId!=AlveoliPit.Back).Select(s=>s.presentation).ToArray();
        var cine=root.gameObject.AddComponent<MissionCinematicController>();cine.manager=manager;cine.player=player;cine.guards=guards;cine.allowOpeningPatrols=true;manager.missionCinematic=cine;
        var lookouts=root.gameObject.AddComponent<GuardLookouts>();lookouts.flow=flow;lookouts.guards=guards;lookouts.looks=looks.ToArray();
        var pit=root.gameObject.AddComponent<AlveoliPit>();pit.flow=flow;pit.lookouts=lookouts;pit.firstShift=guards.Take(12).ToArray();pit.secondShift=guards.Skip(12).ToArray();pit.away=awayPoint;pit.storeLeaves=storeLeaves.ToArray();pit.storeShut=storeBlock;pit.bars=tunnelBars;pit.tunnelShut=tunnelBlock;pit.redLamp=tunnelRed;pit.greenLamp=tunnelGreen;pit.lever=lever;pit.tunnelMouth=mouth;pit.gateExit=gateExit;pit.tunnelExit=tunnelExit;pit.hook=hook;pit.rain=rain;storm.pit=pit;pit.seals=SealProps();pit.store=new Bounds(new Vector3(88,FloorY+2,76),new Vector3(10,8,9));
        pit.messages=Overlay("Pit messages",root,out var said,null);pit.messageLabel=said;pit.messages.sortingOrder=65;var mp=(RectTransform)said.transform.parent;mp.anchorMin=new Vector2(.28f,.69f);mp.anchorMax=new Vector2(.72f,.80f);said.fontSize=24;foreach(var g in pit.messages.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;pit.messages.gameObject.SetActive(false);
        BuildWork(root,flow,pit,guards[9],spots);BuildSlip(root,pit);BuildOpening(root,cine);BuildInterludes(root,flow,pit,guards);
        var save=root.gameObject.AddComponent<MissionCheckpoint>();save.flow=flow;save.saveAfterObjectiveId=PitWork.Crane;save.laterSaves=new[]{new MissionCheckpoint.LaterSave{objectiveId=AlveoliPit.Recording,sequence=flow.interludes[1]},new MissionCheckpoint.LaterSave{objectiveId=AlveoliPit.Shift}};save.guards=guards;save.hidingSpots=Enumerable.Range(1,8).Select(i=>Named("BodyHide - 0"+i).GetComponent<BodyHidingSpot>()).ToArray();
        var intel=root.gameObject.AddComponent<EnvironmentalIntel>();intel.flow=flow;intel.holdDuringCutscenes=true;intel.cardSeconds=10;intel.canvas=Overlay("Evidence card",root,out var label,null);intel.label=label;intel.canvas.sortingOrder=70;const string Gold="<color=#FFD98A>";
        intel.cues=new[]{
            new EnvironmentalIntel.Cue{objectiveId=AlveoliPit.Book,text="DELIVERY BOOK\n"+Gold+"“FIELD UNIT 4, PERSONAL EFFECTS.\nSTORED BELOW, DOORS 1 TO 6.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=AlveoliPit.Slip,text="SEAL SLIP, TORN / FIELD UNIT 4\n"+Gold+"The number: 6184.</color>\nWhat you have of the slip stays on screen."},
            new EnvironmentalIntel.Cue{objectiveId=PitWork.Mark,text="SEAL SLIP, TORN / FIELD UNIT 4\n"+Gold+"The mark in the middle: a triangle.</color>\nWhat you have of the slip stays on screen."},
            new EnvironmentalIntel.Cue{objectiveId=PitWork.Notches,text="SEAL SLIP, TORN / FIELD UNIT 4\n"+Gold+"The edge: three notches.</color>\nWhat you have of the slip stays on screen."},
            new EnvironmentalIntel.Cue{objectiveId=AlveoliPit.Box,text="UNIT SEAL: genuine. Six names are blacked out.\nOFFICIAL REPORT: "+Gold+"“FIELD UNIT 4. ALL SIX LOST IN ACTION. 3 OCT.”</color>\nMEAL RECEIPT, LARYNX: "+Gold+"“SIX MEALS. 9 OCT. DAY 11 OF 19.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=AlveoliPit.Recording,text="REC 0398, 21:04: "+Gold+"“Hold all six. Nobody moves until I say so.”</color> The order that was sent said the opposite.\nSEAL REFERENCE: "+Gold+"“AUTHENTIC SEAL. REFERENCE: KENJI.”</color>\nARCHIVE INDEX, locked: "+Gold+"“OPEN AT RECORDS STATION KEYBOARD.”</color>"},
            new EnvironmentalIntel.Cue{objectiveId=AlveoliPit.File,text="EFFECTS RECEIVED\n"+Gold+"“FIELD UNIT 4, EFFECTS RECEIVED 1 OCT.”</color>\nTwo days before they were declared dead."}};
        var panel=(RectTransform)label.transform.parent;panel.anchorMin=new Vector2(.24f,.015f);panel.anchorMax=new Vector2(.70f,.215f);label.fontSize=22;foreach(var g in intel.canvas.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;intel.canvas.gameObject.SetActive(false);
        root.gameObject.AddComponent<MissionInteractionPrompt>().flow=flow;var hidden=root.gameObject.AddComponent<MissionOccluders>();hidden.flow=flow;hidden.player=player.transform;hidden.entries=occluders.ToArray();
        var mastery=root.gameObject.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cine;mastery.guards=guards;mastery.optionalIntelId=AlveoliPit.File;mastery.routeId=AlveoliPit.Tunnel;mastery.timeTargetSeconds=1080;mastery.optionalIntelLabel="Extra file";mastery.routeLabel="Rail tunnel";mastery.timeTargetLabel="Under 18:00";mastery.wrongChoiceIds=wrong.Select(i=>AlveoliPit.Wrong+(i+1)).ToArray();mastery.cleanChoiceLabel="Right door first time";
        mastery.narrativeHandoff="The archive index is locked. It opens at the records station: KEYBOARD.";mastery.completionObjective="The seal is genuine, but the dates disagree.\nThe index opens at records station KEYBOARD.";manager.missionMastery=mastery;
        foreach(var (n,at,size) in new[]{("Gap in the fence",new Vector3(47,0,-7),new Vector2(10,8)),("Office",new Vector3(24,0,76.5f),new Vector2(14,12)),("Seal hut",new Vector3(139.8f,0,42.6f),new Vector2(12,12)),("Pump house",new Vector3(134.7f,0,80.8f),new Vector2(12,12)),("Doors 1 to 6",new Vector3(82,0,69),new Vector2(62,8)),("Shaft",new Vector3(86,0,38),new Vector2(20,20)),("Main ramp",new Vector3(16,0,48),new Vector2(24,10)),("Floor ramp",new Vector3(48,0,36),new Vector2(24,8)),("East steps",new Vector3(123,0,53),new Vector2(18,6)),("Rail tunnel",new Vector3(131,0,35.3f),new Vector2(12,8)),("Main gate",new Vector3(-4,0,48),new Vector2(12,12)),("Crane key",KeyAt,new Vector2(5,5)),("Crane",CraneAt,new Vector2(5,5)),("North valve",ValveNorthAt,new Vector2(6,6)),("East valve",ValveEastAt,new Vector2(6,6))}){var area=Group(n,root).gameObject.AddComponent<TacticalMapArea>();area.transform.position=at;area.title=n;area.size=size;}
        var cues=Group("Area cues / active objectives and extraction",root);var glow=CampaignReadabilityAuthoring.CueMaterial();foreach(var q in spots)if(q.Key!=PitWork.Foreman)CampaignReadabilityAuthoring.AddCue(cues,flow,q.Value,new[]{q.Key},false,true,glow);
        foreach(var (anchor,ids,required) in new[]{(down,new[]{AlveoliPit.Enter},true),(book,new[]{AlveoliPit.Book},true),(slip,new[]{AlveoliPit.Slip},true),(box,new[]{AlveoliPit.Box},true),(ramp,new[]{AlveoliPit.Shift},true),(stairs,new[]{AlveoliPit.Shift},true),(file,new[]{AlveoliPit.File},false),(lever2,new[]{AlveoliPit.Switch},false)})CampaignReadabilityAuthoring.AddCue(cues,flow,anchor,ids,false,required,glow);
        // All six seals look alike to the player: the marks on them are the only help.
        for(int i=0;i<6;i++)CampaignReadabilityAuthoring.AddCue(cues,flow,lids[i],new[]{i==3?AlveoliPit.Seal:AlveoliPit.Wrong+(i+1)},false,true,glow);CampaignReadabilityAuthoring.AddCue(cues,flow,gate,Array.Empty<string>(),true,true,glow);
        flow.ValidatePlan();ConfigureGameplayCamera();
        foreach(var o in All<PlayerCameraOrbit>()){var so=new SerializedObject(o);foreach(var (n,v) in new[]{("distance",18.5f),("initialPitch",55f),("initialFieldOfView",58f)})so.FindProperty(n).floatValue=v;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var t in dressing.GetComponentsInChildren<Transform>(true))foreach(var c in t.GetComponents<Collider>())if(c.gameObject.layer!=2)c.enabled=false;
    }
    // The slip in the corner, and beside it the seal the player is standing at: the same size, so they can be compared.
    static void BuildSlip(Transform root,AlveoliPit pit)
    {
        var c=Overlay("Seal slip and close-up",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=60;var slip=Card(c.transform,"Slip",new Vector2(.015f,.43f),new Vector2(.145f,.735f),PaperC);Line(slip,"SEAL SLIP",new Vector2(0,.88f),new Vector2(1,.99f),23,InkC,TextAlignmentOptions.Center);pit.slipPicture=SealImage(slip,SealPicture("Triangle",3),new Vector2(.5f,.60f),172,"6184",36,out var figure);pit.slipNumber=figure;pit.slipPictures=new Texture[]{SealPicture("None",0),SealPicture("Triangle",0),SealPicture("None",3),SealPicture("Triangle",3)};pit.slipText=Line(slip,"6184\nTriangle\n3 notches",new Vector2(0,.02f),new Vector2(1,.29f),21,InkC,TextAlignmentOptions.Center);
        var near=Card(c.transform,"Seal close up",new Vector2(.155f,.43f),new Vector2(.285f,.735f),new Color(.12f,.15f,.15f,.95f));pit.closeTitle=Line(near,"SEAL ON THIS DOOR",new Vector2(0,.88f),new Vector2(1,.99f),19,new Color(1,.80f,.30f),TextAlignmentOptions.Center);pit.closePicture=SealImage(near,SealPicture("Triangle",3),new Vector2(.5f,.60f),172,"",36,out var number);pit.closeNumber=number;Line(near,"Number\nMark\nNotches",new Vector2(0,.02f),new Vector2(1,.29f),21,new Color(.80f,.86f,.86f),TextAlignmentOptions.Center);pit.closeUp=near;pit.slipCanvas=c;c.gameObject.SetActive(false);
    }

    // ---- Cutscenes
    static void BuildOpening(Transform root,MissionCinematicController cine)
    {
        var d=root.gameObject.AddComponent<PlayableDirector>();d.playableAsset=Timeline("AlveoliOpening",26);d.playOnAwake=false;d.extrapolationMode=DirectorWrapMode.None;cine.opening=d;cine.overlay=Overlay("Opening / subtitles and skip",root,out var words,cine.Skip);cine.subtitle=words;
        var actors=Group("Selected operative",root);cine.stagedActors=actors.gameObject;var from=new Vector3(35.6f,0,-11);float yaw=Quaternion.LookRotation(Start-from).eulerAngles.y;var hero=Actor("ahmed",actors,Start,yaw);hero.name="Ahmed";cine.playerActor=hero;Motion(d,hero,(Creep,0,24.4),(Idle,24.4,1.6));cine.actorStaging=new[]{Place(hero,from,Start,18,24.4f,yaw,.05f)};
        var wide=Shot(d,"01 / The pit",new Vector3(33,15,-15),new Vector3(86,-9,46),0,10,54);var doors=Shot(d,"02 / The doors",new Vector3(66,FloorY+4.4f,57.6f),new Vector3(99,FloorY+2.4f,71),10,8,50);var walk=Shot(d,"03 / The way down",new Vector3(38,5.4f,-19.6f),new Vector3(50.4f,-1.4f,4),18,8,52);cine.shots=new[]{wide,doors,walk};cine.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();cine.handoverSeconds=2.2f;cine.handoverAroundPlayer=true;
        Dolly(d,wide,"AlveoliWideShot",new Vector3(42,14,-14),0,10,true);Dolly(d,doors,"AlveoliDoorsShot",new Vector3(74,FloorY+3.8f,59),10,8,true);Dolly(d,walk,"AlveoliWalkShot",new Vector3(41.6f,4.6f,-17),18,8);
        cine.overlay.gameObject.SetActive(false);Finish(cine.shots);actors.gameObject.SetActive(false);EditorUtility.SetDirty(d.playableAsset);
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
    // Ground covered per second by a walk: how fast the planted foot travels back under the body, read from the pose.
    static float Stride(Animator a,AnimationClip walk)
    {
        var graph=PlayableGraph.Create("Stride");graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,walk);play.SetApplyFootIK(true);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pose",a).SetSourcePlayable(play);
        var speeds=new List<float>();var last=new Vector3[2];int was=-1;const int n=90;float dt=walk.length/n;for(int i=0;i<=n;i++){play.SetTime(i*dt);graph.Evaluate();var f=new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}.Select(b=>a.transform.InverseTransformPoint(a.GetBoneTransform(b).position)*a.transform.lossyScale.y).ToArray();int low=f[0].y<f[1].y?0:1;if(was==low)speeds.Add((last[low].z-f[low].z)/dt);was=low;last=f;}
        graph.Destroy();a.Rebind();speeds.Sort();return speeds[speeds.Count/2];
    }
    // The walk plays at the speed the man really covers the ground, so his feet do not slide.
    static void InStep(PlayableDirector d,Animator a,float speed)
    {
        Motion(d,a,(March,0,10));var clip=((TimelineAsset)d.playableAsset).GetOutputTracks().Last(t=>t is AnimationTrack&&t.name.StartsWith(a.name)).GetClips().Single();var walk=((AnimationPlayableAsset)clip.asset).clip;float natural=Stride(a,walk);Require(natural>.2f,"The walk covers ground: "+natural);clip.timeScale=Mathf.Clamp(speed/natural,.45f,1.8f);File.AppendAllText(Evidence+"/march.txt",a.name+" natural "+natural.ToString("F2")+" wanted "+speed.ToString("F2")+" rate "+clip.timeScale.ToString("F2")+"\n");
    }
    // A vehicle or prop along a straight line, on the timeline.
    static void Slide(PlayableDirector d,Transform what,string name,Vector3 to,double start,double length)
    {
        var rail=Group("Rail / "+what.name,what.parent);var from=what.position;what.SetParent(rail,true);var animator=rail.gameObject.AddComponent<Animator>();animator.applyRootMotion=false;string path=Folder+"/"+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.ClearCurves();for(int i=0;i<3;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(what.name,typeof(Transform),"m_LocalPosition."+"xyz"[i]),AnimationCurve.Linear(0,from[i],(float)length,to[i]));EditorUtility.SetDirty(clip);
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,"Move / "+what.name);d.SetGenericBinding(track,animator);var c=track.CreateClip(clip);c.start=start;c.duration=length;((AnimationPlayableAsset)c.asset).removeStartOffset=false;
    }
    static Texture2D Scan()
    {
        string path=Folder+"/Scan lines.png";var t=new Texture2D(4,8,TextureFormat.RGBA32,false);for(int y=0;y<8;y++)for(int x=0;x<4;x++)t.SetPixel(x,y,new Color(.02f,.10f,.12f,y%4<2?.34f:.10f));t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Repeat;i.filterMode=FilterMode.Point;i.mipmapEnabled=false;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void Papers(MissionClosingSequence s,double start,double length)
    {
        // Six black bars and no names; six plates and a date six days later.
        var both=Insert(s,"Two papers",new Vector2(.51f,.225f),new Vector2(.97f,.80f),null,start,length);both.GetComponent<Image>().color=Color.clear;var a=Card(both,"Official report",new Vector2(.02f,.04f),new Vector2(.49f,.98f),PaperC,2.5f);Line(a,"OFFICIAL REPORT",new Vector2(.08f,.88f),new Vector2(.95f,.97f),25,InkC);Card(a,"Rule",new Vector2(.08f,.865f),new Vector2(.92f,.869f),InkC);Line(a,"FIELD UNIT 4",new Vector2(.08f,.76f),new Vector2(.95f,.85f),28,InkC);var bars=new[]{.72f,.56f,.80f,.62f,.74f,.58f};for(int i=0;i<6;i++){float y=.70f-i*.066f;Line(a,(i+1)+".",new Vector2(.08f,y),new Vector2(.18f,y+.05f),18,InkC);Card(a,"Blacked out",new Vector2(.19f,y+.008f),new Vector2(.19f+bars[i]*.72f,y+.044f),new Color(.07f,.07f,.08f));}Line(a,"ALL SIX LOST IN ACTION",new Vector2(.08f,.25f),new Vector2(.95f,.33f),21,InkC);Line(a,"3 OCT",new Vector2(.08f,.05f),new Vector2(.6f,.22f),52,RedInk);SealImage(a,SealPicture("Triangle",3),new Vector2(.80f,.14f),98,"6184",18,out _);
        var b=Card(both,"Meal receipt",new Vector2(.51f,.02f),new Vector2(.98f,.96f),PaperC,-3);Line(b,"LARYNX",new Vector2(.08f,.88f),new Vector2(.95f,.97f),25,InkC);Line(b,"MEAL RECEIPT",new Vector2(.08f,.81f),new Vector2(.95f,.88f),19,InkC);Card(b,"Rule",new Vector2(.08f,.80f),new Vector2(.92f,.804f),InkC);Line(b,"SIX MEALS",new Vector2(.08f,.65f),new Vector2(.95f,.78f),42,InkC);for(int i=0;i<6;i++)Line(b,"O",new Vector2(.08f+i*.14f,.53f),new Vector2(.2f+i*.14f,.64f),36,InkC,TextAlignmentOptions.Center);Line(b,"DAY 11 OF 19",new Vector2(.08f,.40f),new Vector2(.95f,.50f),28,InkC);Line(b,"9 OCT",new Vector2(.08f,.05f),new Vector2(.6f,.22f),52,RedInk);Card(b,"Signature line",new Vector2(.62f,.08f),new Vector2(.93f,.084f),InkC);foreach(var (x,t) in new[]{(.66f,40f),(.72f,-50f),(.78f,45f),(.85f,-25f)})Card(b,"Ink",new Vector2(x,.125f),new Vector2(x+.075f,.131f),new Color(.14f,.22f,.42f),t);
    }
    static void BuildInterludes(Transform root,MissionFlowController flow,AlveoliPit pit,NPCController[] guards)
    {
        var group=Group("Mission cutscenes",root);var guides=guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).ToArray();
        MissionClosingSequence Scene(string name,string objective,double duration,Vector3 at,float yaw,string pose,out TMP_Text words)
        {
            at.y=H(at.x,at.z);var go=Group(name,group);var s=go.gameObject.AddComponent<MissionClosingSequence>();s.flow=flow;s.playAfterObjectiveId=objective;s.requiresAllObjectives=objective=="";s.showGameplayPlayer=false;s.allowPatrols=true;s.guards=guards;s.hideDuringSequence=guides;s.actors=Group("Staged participants",go).gameObject;
            s.director=go.gameObject.AddComponent<PlayableDirector>();s.director.playOnAwake=false;s.director.extrapolationMode=DirectorWrapMode.None;s.director.playableAsset=Timeline(name,duration);s.overlay=Overlay(name+" / subtitles and skip",go,out words,s.Skip);s.overlay.gameObject.SetActive(false);s.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
            var hero=Actor("ahmed",s.actors.transform,at,yaw);hero.name="Ahmed";s.playerActor=hero;Motion(s.director,hero,(pose,0,duration));s.actorStaging=new[]{Still(hero,at,yaw,at.y+.06f)};return s;
        }
        void Fill(MissionClosingSequence s,Vector3 at,Color color,float power,float range){var l=Lamp("Fill light / only in this scene",at,color,power,range);l.transform.SetParent(s.actors.transform,true);}
        float f=FloorY;var stand=new Vector3(88.7f,0,75.4f);
        var dates=Scene("AlveoliDates",AlveoliPit.Box,16,stand,12,Stand,out var text);var a=Shot(dates.director,"04a / At the table",new Vector3(84.4f,f+3.5f,73),new Vector3(89.4f,f+1.9f,77.4f),0,6,50);var b=Shot(dates.director,"04b / Two dates",new Vector3(92.2f,f+3.2f,73.4f),new Vector3(91.4f,f+1.7f,78),6,10,50);dates.cameras=new[]{a,b};Dolly(dates.director,a,"AlveoliTableShot",new Vector3(85,f+3.2f,73.7f),0,6,true);Dolly(dates.director,b,"AlveoliPapersShot",new Vector3(91.8f,f+3,73.9f),6,10,true);Fill(dates,new Vector3(86.4f,f+3.8f,74),new Color(1,.86f,.66f),16,9);Papers(dates,6.6,9.4);Say(dates.director,text,(9.6,5,"AHMED: The seal matches, but the dates don't."));
        var tape=Scene("AlveoliRecording",AlveoliPit.Recording,12,stand,12,Stand,out text);a=Shot(tape.director,"05a / The small screen",new Vector3(85.4f,f+3.4f,73.4f),new Vector3(89.4f,f+2.1f,77),0,2.6,42);Fill(tape,new Vector3(89.6f,f+2.4f,78),new Color(.45f,.85f,1),9,5);
        // Another place and another day: a plain room, far away from the pit and seen only in this scene.
        var set=Group("Recorded room",tape.actors.transform);set.position=new Vector3(600,-60,600);var wall=Material("Recorded wall",new Color(.17f,.23f,.26f));Box("Back wall",set,new Vector3(0,4,3.4f),new Vector3(18,10,.3f),wall);Box("Floor",set,new Vector3(0,-.1f,0),new Vector3(18,.2f,12),wall);Box("Locker",set,new Vector3(-3.1f,2.3f,2.8f),new Vector3(2.2f,4.6f,.8f),Material("Recorded locker",new Color(.10f,.14f,.17f)));
        var switchActor=Actor("switch",set,set.position,184);switchActor.name="Switch / recording";Motion(tape.director,switchActor,(Talk,0,12));b=Shot(tape.director,"05b / The recording",set.position+new Vector3(.5f,2.9f,-6.6f),set.position+new Vector3(.2f,2.3f,0),2.6,9.4,38);tape.cameras=new[]{a,b};Fill(tape,set.position+new Vector3(2.6f,4.6f,-3.4f),new Color(.72f,.94f,1),46,14);tape.actorStaging=tape.actorStaging.Append(Still(switchActor,set.position,184,set.position.y+.02f)).ToArray();
        var screen=Insert(tape,"Old screen",new Vector2(0,.2f),new Vector2(1,.94f),null,2.6,9.4);screen.GetComponent<Image>().color=Color.clear;screen.SetAsFirstSibling();var lines=new GameObject("Scan lines",typeof(RectTransform),typeof(RawImage));lines.transform.SetParent(screen,false);var lr=(RectTransform)lines.transform;lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=lr.offsetMax=Vector2.zero;var li=lines.GetComponent<RawImage>();li.texture=Scan();li.uvRect=new Rect(0,0,200,84);li.raycastTarget=false;
        var dark=Card(screen,"Sound only",Vector2.zero,Vector2.one,new Color(.015f,.03f,.035f,1));Line(dark,"SOUND ONLY",new Vector2(0,.42f),new Vector2(1,.58f),40,new Color(.45f,.80f,.78f),TextAlignmentOptions.Center);dark.gameObject.SetActive(false);pit.soundOnly=dark.gameObject;pit.recordedFigure=switchActor.gameObject;
        var bezel=new Color(.03f,.04f,.045f);Card(screen,"Bezel",new Vector2(0,0),new Vector2(.10f,1),bezel);Card(screen,"Bezel",new Vector2(.90f,0),new Vector2(1,1),bezel);Card(screen,"Bezel",new Vector2(0,.955f),new Vector2(1,1),bezel);Card(screen,"Bezel",new Vector2(0,0),new Vector2(1,.045f),bezel);var teal=new Color(.55f,.95f,.88f);Line(screen,"REC 0398",new Vector2(.125f,.84f),new Vector2(.4f,.94f),32,teal);Line(screen,"21:04",new Vector2(.6f,.84f),new Vector2(.72f,.94f),32,teal,TextAlignmentOptions.Right);
        Say(tape.director,text,(4.6,6,"SWITCH (RECORDING): Hold all six. Nobody moves until I say so."));
        var horn=Scene("AlveoliHorn",AlveoliPit.Outside,8,new Vector3(DoorX[3],0,66.6f),180,Idle,out text);a=Shot(horn.director,"06 / New guards on the ramp",new Vector3(33.4f,LedgeY+2.7f,40.6f),new Vector3(16,LedgeY+2.4f,49.8f),0,8,50);horn.cameras=new[]{a};Dolly(horn.director,a,"AlveoliRampShot",new Vector3(32,LedgeY+3.1f,39.6f),0,8,true);var staged=horn.actorStaging.ToList();
        foreach(var (n,x0,z,x1) in new[]{(0,8.6f,46.4f,20.4f),(1,6.4f,49.8f,17.8f),(2,12.2f,49.2f,23.8f),(3,4.8f,47.4f,13.4f)})
        {
            Vector3 On2(float x)=>new Vector3(x,H(x,48),z);var p0=On2(x0);var p1=On2(x1);var s=Soldier(n,horn.actors.transform,p0,90);InStep(horn.director,s,Vector3.Distance(p0,p1)/8);var way=Place(s,p0,p1,0,8,90,0);way.start=p0+Vector3.up*.03f;way.end=p1+Vector3.up*.03f;way.groundFeet=false;staged.Add(way);
        }
        {var p=new Vector3(29.6f,LedgeY,45.4f);var s=Soldier(4,horn.actors.transform,p,265);s.name="Guard at the foot of the ramp";Motion(horn.director,s,(Stand,0,8));staged.Add(Still(s,p,265,LedgeY+.06f));}horn.keepClear=new Bounds(new Vector3(14,-3,48),new Vector3(44,14,14));horn.actorStaging=staged.ToArray();Say(horn.director,text,(2,5,"GUARD (RADIO): Shift change. New posts."));
        MissionClosingSequence End(string name,Vector3 at,float yaw,Vector3 c0,Vector3 c1,Vector3 to,Vector3 face,Vector3 faceAt)
        {
            var end=Scene(name,"",10,at,yaw,Stand,out var says);var wide=Shot(end.director,"07a / Looking back",c0,to,0,4.6,50);var close=Shot(end.director,"07b / The index",face,faceAt,4.6,5.4,44);end.cameras=new[]{wide,close};Dolly(end.director,wide,name+"Shot",c1,0,4.6,true);end.keepClear=new Bounds(new Vector3(at.x,0,at.z),new Vector3(26,60,26));
            var card=Insert(end,"Archive index",new Vector2(.54f,.25f),new Vector2(.95f,.80f),null,4.9,5.1);card.GetComponent<Image>().color=new Color(.03f,.11f,.13f,.98f);card.localRotation=Quaternion.Euler(0,0,-2);Card(card,"Bar",new Vector2(0,.86f),Vector2.one,new Color(.09f,.27f,.28f));Line(card,"ARCHIVE INDEX",new Vector2(.05f,.86f),new Vector2(.6f,1),28,new Color(.72f,1,.96f));Line(card,"LOCKED",new Vector2(.6f,.86f),new Vector2(.95f,1),26,new Color(1,.72f,.25f),TextAlignmentOptions.Right);
            Line(card,"793C F422 0C91 7B85 3860 8865\n99B2 AC75 7F82 9099 6DD9 DE57\n9812 1E8F A462 D6E8 5BDA 6A31\n7873 A59E 01B2 9A0A 9A4D 296E\n948C 5A0B 1E5B B93E 6D63 1115",new Vector2(.05f,.32f),new Vector2(.95f,.84f),30,new Color(.35f,.62f,.60f));Line(card,"OPEN AT RECORDS STATION",new Vector2(.05f,.18f),new Vector2(.95f,.29f),24,new Color(.72f,1,.96f));Line(card,"KEYBOARD",new Vector2(.05f,.03f),new Vector2(.95f,.18f),38,new Color(1,.72f,.25f));
            Say(end.director,says,(5.6,4,"AHMED: It's locked. I need a terminal."));return end;
        }
        var gateEnd=End("AlveoliEndGate",new Vector3(-6,0,48),92,new Vector3(-15,3.9f,43.4f),new Vector3(-14,3.6f,44),new Vector3(6,-.6f,49.4f),new Vector3(-1.4f,2.9f,45.2f),new Vector3(-5.5f,2,50f));
        var tunnelEnd=End("AlveoliEndTunnel",new Vector3(124.6f,0,37),292,new Vector3(128,f+4.4f,31.4f),new Vector3(127.4f,f+4,32),new Vector3(110,f+1.6f,47),new Vector3(120.6f,f+2.9f,34.6f),new Vector3(125.7f,f+1.9f,36.1f));
        flow.interludes=new[]{dates,tape,horn};flow.closing=gateEnd;pit.gateClosing=gateEnd;pit.tunnelClosing=tunnelEnd;pit.hornScene=horn;pit.recordingScene=tape;pit.papersScene=dates;foreach(var s in flow.interludes.Append(gateEnd).Append(tunnelEnd)){Finish(s.cameras);s.actors.SetActive(false);EditorUtility.SetDirty(s.director.playableAsset);}
    }
    // The character is swapped in memory only, never in the saved selection, and put back when the test ends.
    static PlayableCharacterCatalog.Entry[] roster;
    static void Cast(string id){var c=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);if(id==null){if(roster!=null)c.characters=roster;roster=null;return;}roster??=c.characters;c.characters=roster.Where(q=>q.id==id).ToArray();Require(c.characters.Length==1,"Character "+id);}
}
