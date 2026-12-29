using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// The long jobs between the way in and the way out: what stands in the pit for them, and their stages.
public static partial class AlveoliReconstruction
{
    static readonly Vector3 MarkAt=new Vector3(78.4f,0,90.6f),NotchAt=new Vector3(112.4f,0,5.4f),ValveNorthAt=new Vector3(124.4f,0,85.4f),ValveEastAt=new Vector3(150,0,50.4f),PumpAt=new Vector3(134.7f,0,80),KeyAt=new Vector3(71.8f,0,38),FuseAt=new Vector3(17,0,54.2f),CraneAt=new Vector3(100.2f,0,38),OpenAt=new Vector3(25.4f,0,74);
    // Alarm boxes hang on lamp posts, in the order of a walk round the ledge.
    static readonly (string place,Vector2 post)[] Alarms={("west, by the floor ramp",new Vector2(32,28)),("south-east corner",new Vector2(122,5.4f)),("east, beyond the steps",new Vector2(150,62)),("north, between doors B and C",new Vector2(72,88))};
    static Vector3 AlarmAt(int i)=>new Vector3(Alarms[i].post.x,0,Alarms[i].post.y-1.7f);
    static readonly List<(string name,Vector3 at)> WorkPlaces=new List<(string,Vector3)>{("slip, mark",MarkAt),("slip, notches",NotchAt),("valve, north",ValveNorthAt),("valve, east",ValveEastAt),("pump",PumpAt),("truck",FuseAt),("crane key",KeyAt),("crane",CraneAt),("alarm 1",AlarmAt(0)),("alarm 2",AlarmAt(1)),("alarm 3",AlarmAt(2)),("alarm 4",AlarmAt(3)),("gate switch",OpenAt)};

    static readonly Transform[] wheels=new Transform[2];static readonly GameObject[] alarmLamps=new GameObject[4];static Transform flood,doorBar,foremanRing,gateBarrier;
    static void WorkProps()
    {
        var steel=Steel();var red=Material("Valve red",new Color(.62f,.14f,.10f));var grey=Material("Work box",new Color(.40f,.43f,.42f));
        void Table(Vector3 at,float w){float y=H(at.x,at.z);var root=Group("Work table",dressing);var wood=Material("Trestle",new Color(.36f,.24f,.15f));Box("Table",root,new Vector3(at.x,y+1.35f,at.z),new Vector3(w,.14f,1.1f),wood);foreach(int s in new[]{-1,1})Box("Table leg",root,new Vector3(at.x+s*(w/2-.2f),y+.65f,at.z),new Vector3(.14f,1.3f,.9f),wood);var c=Group("Work table",solid);c.position=new Vector3(at.x,y+.7f,at.z);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,1.4f,1.1f);Box("Table lamp",root,new Vector3(at.x+w/2-.35f,y+1.62f,at.z+.2f),new Vector3(.3f,.4f,.3f),Glow("Door lamp",new Color(1,.93f,.74f),2.2f));}
        Table(MarkAt+new Vector3(0,0,1.8f),2.2f);Note("Torn slip, mark",new Vector3(MarkAt.x-.2f,LedgeY+1.45f,MarkAt.z+1.7f),new Vector2(.7f,.7f),6,"/\\",3,new Color(.93f,.88f,.74f));
        Table(NotchAt+new Vector3(0,0,1.8f),2.6f);Note("Torn slip, notches",new Vector3(NotchAt.x-.2f,LedgeY+1.45f,NotchAt.z+1.7f),new Vector2(.8f,.6f),-8,"III",2.4f,new Color(.93f,.88f,.74f));
        // Two wheels on standing pipes, each with its plate.
        int n=0;foreach(var at in new[]{ValveNorthAt,ValveEastAt}){float y=H(at.x,at.z);var p=new Vector3(at.x,y,at.z+1.6f);var root=Group("Valve",dressing);Box("Pipe",root,p+Vector3.up*.9f,new Vector3(.45f,1.8f,.45f),steel);Box("Pipe",root,p+new Vector3(1.6f,.3f,.2f),new Vector3(3.2f,.4f,.4f),steel);var c=Group("Valve",solid);c.position=p+Vector3.up;c.gameObject.AddComponent<BoxCollider>().size=new Vector3(.9f,2,.8f);
            var wheel=Group("Valve wheel",world);wheel.position=p+new Vector3(0,1.7f,-.45f);for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var b=Box("Rim",wheel,new Vector3(Mathf.Cos(a)*.62f,Mathf.Sin(a)*.62f,0),new Vector3(.12f,.36f,.12f),red);b.transform.localPosition=new Vector3(Mathf.Cos(a)*.62f,Mathf.Sin(a)*.62f,0);b.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);b.isStatic=false;}foreach(float a in new[]{0f,60,120}){var b=Box("Spoke",wheel,Vector3.zero,new Vector3(1.2f,.1f,.1f),red);b.transform.localPosition=Vector3.zero;b.transform.localRotation=Quaternion.Euler(0,0,a);b.isStatic=false;}wheels[n++]=wheel;}
        // Boxes on posts: the crane key, the crane's levers, four alarms and the switch for the gates.
        Transform Panel(string name,Vector3 at,Color lamp,string words){var root=Group(name,world);root.position=at;Box("Case",root,Vector3.zero,new Vector3(1,1.3f,.4f),grey).transform.localPosition=Vector3.zero;var l=Box("Lamp",root,Vector3.zero,new Vector3(.32f,.32f,.2f),Glow("Panel lamp "+ColorUtility.ToHtmlStringRGB(lamp),lamp,1.8f));l.transform.localPosition=new Vector3(0,.95f,0);l.isStatic=false;Words(words,root,at+new Vector3(0,.1f,-.22f),Quaternion.identity,new Vector2(.95f,.8f),1.5f,new Color(.95f,.90f,.74f));return root;}
        var amber=new Color(1,.70f,.16f);Panel("Crane key box",new Vector3(73.5f,FloorY+1.8f,37.4f),amber,"CRANE\nKEY");Panel("Crane levers",new Vector3(98.6f,FloorY+1.8f,37.4f),amber,"CRANE");
        for(int i=0;i<4;i++){var q=Alarms[i].post;var box=Panel("Alarm box "+(i+1),new Vector3(q.x,H(q.x,q.y)+1.9f,q.y-.34f),new Color(1,.16f,.10f),"ALARM\n"+(i+1));alarmLamps[i]=box.Find("Lamp").gameObject;}
        Panel("Gate switch",new Vector3(27.4f,LedgeY+1.9f,76),amber,"GATES");
        // Water stands in front of the doors; its near edge is uneven, as water is.
        var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<=26;i++){float x=50+i*2.5f;float z=61.6f+Mathf.Sin(x*.7f)*.8f+Mathf.Sin(x*.31f)*1.1f+(i<3||i>23?2.4f:0);v.Add(new Vector3(x,0,z));v.Add(new Vector3(x,0,70.4f));if(i>0){int k=v.Count-4;t.AddRange(new[]{k,k+1,k+3,k,k+3,k+2});}}
        flood=Group("Water in front of the doors",world);flood.position=new Vector3(0,FloorY+.12f,0);var sheet=MeshObject("Water",flood,SaveMesh("AlveoliFlood",v,new[]{t}),Material("Flood",new Color(.12f,.19f,.24f)));sheet.transform.localPosition=Vector3.zero;sheet.isStatic=false;var m=sheet.GetComponent<Renderer>();m.sharedMaterial.SetFloat("_Smoothness",.9f);m.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;EditorUtility.SetDirty(m.sharedMaterial);
        // One steel bar lies across all six doors and covers the seals.
        doorBar=Group("Bar across the doors",world);doorBar.position=new Vector3(83.4f,FloorY+2.35f,69.05f);var beam=Box("Bar",doorBar,Vector3.zero,new Vector3(61,1.15f,.3f),Yellow());beam.transform.localPosition=Vector3.zero;beam.isStatic=false;for(int i=0;i<15;i++){var s=Box("Stripe",doorBar,Vector3.zero,new Vector3(1.1f,1.16f,.32f),Material("Bar stripe",new Color(.11f,.11f,.12f)));s.transform.localPosition=new Vector3(-28+i*4,0,0);s.isStatic=false;}
        // A ring that goes with the foreman.
        {var rv=new List<Vector3>();var rt=new List<int>();for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+.62f)*Mathf.PI/20;int k=rv.Count;foreach(var (w,r) in new[]{(a,1.5f),(a,1.85f),(b,1.5f),(b,1.85f)})rv.Add(new Vector3(Mathf.Sin(w)*r,0,Mathf.Cos(w)*r));rt.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}foremanRing=Group("Ring / the foreman",world);var g=MeshObject("Ring",foremanRing,SaveMesh("AlveoliForemanRing",rv,new[]{rt}),Glow("Foreman ring",amber,1.5f));g.transform.localPosition=Vector3.zero;g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        // The barrier turns about its post.
        {var arm=Named("Barrier, raised");gateBarrier=Group("Barrier hinge",world);gateBarrier.position=new Vector3(-3,2.2f,52.6f);arm.SetParent(gateBarrier,false);arm.localPosition=new Vector3(0,0,-4.4f);arm.localRotation=Quaternion.identity;arm.localScale=new Vector3(.24f,.24f,8.8f);arm.gameObject.isStatic=false;gateBarrier.localRotation=Quaternion.Euler(66,0,0);}
        foreach(var t2 in new[]{flood,doorBar,foremanRing,gateBarrier,wheels[0],wheels[1]})foreach(var x in t2.GetComponentsInChildren<Transform>(true))x.gameObject.isStatic=false;
    }
    static MissionStage[] WorkStages(Func<string,Vector3,Transform> point,Func<string,string,MissionObjective> words,Transform root,Dictionary<string,Transform> spots)
    {
        MissionStage Tap(string id,Vector3 at,string label,string name,string text,params string[] after){var p=spots[id]=point(name,at);return new MissionStage{objectiveId=id,required=true,condition=MissionCondition.Interact,destination=p,radius=2.8f,actionLabel=label,presentation=words(name,text),prerequisites=after};}
        // A job is finished by PitWork, never by standing on a point: the point hangs out of reach above it.
        MissionStage Job(string id,Vector3 at,string name,string text,params string[] after){var p=spots[id]=point(name,at);var far=Group(name+" / PitWork decides",root);far.position=p.position+Vector3.up*7;return new MissionStage{objectiveId=id,required=true,condition=MissionCondition.Reach,destination=far,radius=.01f,presentation=words(name,text),prerequisites=after};}
        var search=new[]{AlveoliPit.Book,AlveoliPit.Slip,PitWork.Mark,PitWork.Notches};var alarms=Enumerable.Range(1,4).Select(i=>PitWork.Alarm+i).ToArray();
        return new[]{
            Tap(PitWork.Mark,MarkAt,"TAKE PIECE","02 / Torn slip, mark","02 / Search the facility\nA piece of the slip lies by door C, on the north side.",AlveoliPit.Enter),
            Tap(PitWork.Notches,NotchAt,"TAKE PIECE","02 / Torn slip, notches","02 / Search the facility\nA piece of the slip lies on a work table, south-east.",AlveoliPit.Enter),
            Job(PitWork.Foreman,new Vector3(31.4f,0,60),"03 / The foreman","03 / Listen to the foreman\nHe walks round the whole pit. Stay close, out of sight.",search),
            Job(PitWork.ValveNorth,ValveNorthAt,"04 / Valve, north","04 / Open the valves\nA red wheel, north-east on the ledge.",PitWork.Foreman),
            Job(PitWork.ValveEast,ValveEastAt,"04 / Valve, east","04 / Open the valves\nA red wheel, east on the ledge.",PitWork.Foreman),
            Job(PitWork.Pump,PumpAt,"05 / The pump","05 / Pump the water away\nKeep the pump going in the pump house. It is loud.",PitWork.ValveNorth,PitWork.ValveEast),
            Job(PitWork.Fuse,FuseAt,"06 / A fuse for the crane","06 / Find a fuse for the crane\nSearch the army truck on the west side, by the main ramp.",PitWork.Pump),
            Tap(PitWork.Key,KeyAt,"TAKE KEY","06 / Crane key","06 / Take the crane key\nThe box on the west leg of the crane, down on the floor.",PitWork.Fuse),
            Job(PitWork.Crane,CraneAt,"06 / The crane","06 / Let the bar down\nWork the levers on the east leg of the crane. It is loud.",PitWork.Key)}
            .Concat(alarms.Select((id,i)=>Job(id,AlarmAt(i),"09 / Alarm "+(i+1),"09 / The gates are locked: cut the alarms\nNext box: "+Alarms[i].place+".",AlveoliPit.Shift)))
            .Append(Job(PitWork.Gate,OpenAt,"10 / Open the gates","10 / Open the gates\nThe switch is in the office, north-west. It will be heard.",alarms)).ToArray();
    }
    static void BuildWork(Transform root,MissionFlowController flow,AlveoliPit pit,NPCController foreman,Dictionary<string,Transform> spots)
    {
        var w=root.gameObject.AddComponent<PitWork>();w.pit=pit;w.water=flood;w.waterDrop=.3f;w.bar=doorBar;w.barLift=-3.1f;w.ring=foremanRing;w.barrier=gateBarrier;w.searchers=new[]{0,1,2,3,5};
        PitWork.Job Job(string id,string doing,float seconds,float reach,params float[] loud)=>new PitWork.Job{stageId=id,doing=doing,seconds=seconds,reach=reach,loud=loud,at=spots[id]};
        var listen=Job(PitWork.Foreman,"Listening",130,17);listen.man=foreman;listen.lines=new[]{"FOREMAN (RADIO): Water is up at the doors again.","FOREMAN (RADIO): Both valves first, north and east. Then the pump.","FOREMAN (RADIO): Nobody opens a door while the bar is across.","FOREMAN (RADIO): The crane has blown its fuse. There is a spare in the truck.","FOREMAN (RADIO): Crane key is in the box on the west leg. Same as always."};
        var north=Job(PitWork.ValveNorth,"Turning the valve",10,2.8f);north.moving=wheels[0];north.spin=140;var east=Job(PitWork.ValveEast,"Turning the valve",10,2.8f,.5f);east.moving=wheels[1];east.spin=140;
        w.jobs=new[]{listen,north,east,Job(PitWork.Pump,"Pumping",50,3.4f,.05f,.55f),Job(PitWork.Fuse,"Searching the truck",12,3.2f),Job(PitWork.Crane,"Letting the bar down",36,2.8f,.1f,.6f)}.Concat(Enumerable.Range(0,4).Select(i=>{var j=Job(PitWork.Alarm+(i+1),"Cutting alarm "+(i+1),10,2.8f,.6f);j.off=alarmLamps[i];return j;})).Append(Job(PitWork.Gate,"Opening the gates",20,2.8f,.3f)).ToArray();
        w.counts=new[]{new PitWork.Count{title="02 / Search the facility",ids=new[]{AlveoliPit.Book,AlveoliPit.Slip,PitWork.Mark,PitWork.Notches}},new PitWork.Count{title="04 / Open the valves",ids=new[]{PitWork.ValveNorth,PitWork.ValveEast}},new PitWork.Count{title="09 / The gates are locked: cut the alarms",ids=Enumerable.Range(1,4).Select(i=>PitWork.Alarm+i).ToArray()}};
        w.panel=Overlay("Work in progress",root,out var label,null);w.panel.sortingOrder=64;var box=(RectTransform)label.transform.parent;box.anchorMin=new Vector2(.30f,.235f);box.anchorMax=new Vector2(.64f,.30f);w.words=label;label.fontSize=22;
        var track=Card(box,"Progress",new Vector2(0,0),new Vector2(1,.12f),new Color(1,1,1,.14f));w.fill=Card(track,"Fill",Vector2.zero,new Vector2(.002f,1),new Color(1,.76f,.25f));foreach(var g in w.panel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;w.panel.gameObject.SetActive(false);
    }
}
