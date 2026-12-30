using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// What has to be done on the way to each clue and before the gate opens: its places, its props and its stages.
public static partial class VisionsReconstruction
{
    sealed class Task { public string id,place,text,doing,group="",said="";public Vector3 at;public float seconds,reach=2.6f;public float[] loud=Array.Empty<float>();public string[] after=Array.Empty<string>(); }
    static string[] Six(string id,int n)=>Enumerable.Range(1,n).Select(i=>id+i).ToArray();
    static readonly Vector3[] BedAt=L(152.6f,83,152.6f,89.4f,152.6f,95.8f,163.4f,83,163.4f,89.4f,163.4f,95.8f),PageAt=L(149,12.6f,175,12,146.6f,33.4f,181,45,86,12,104,86),PowerAt=L(17,59.6f,133,78.6f,48.4f,41.4f);
    static readonly Vector3 CanAt=new Vector3(112,0,84),FillAt=new Vector3(188,0,40),DouseAt=new Vector3(161,0,32.6f),KeyAt=new Vector3(95,0,35),TruckAt=new Vector3(168.6f,0,37.4f),MastAt=new Vector3(194,0,93.6f),LockAt=new Vector3(197.6f,0,61.6f);
    static readonly Task[] Tasks=MakeTasks();
    static Task[] MakeTasks()
    {
        const string Beds="Beds",Yard="Burn yard",Building="Control building",Way="Before you leave";var after=new[]{SiteWork.Listen};var t=new List<Task>();
        t.Add(new Task{id=SiteWork.Listen,place="Road",text="stay near the guard, out of sight, and listen.",doing="Listening",at=new Vector3(40,0,25),seconds=110,reach=15,said="Three places: the beds, the burn yard, the control building."});
        for(int i=0;i<6;i++)t.Add(new Task{id=SiteWork.Bed+(i+1),place=Beds,text="search the six beds.",doing="Searching the bed",group="beds",at=BedAt[i],seconds=12,after=after,said="A small key, under the last mattress. It fits the desk."});
        t.Add(new Task{id=SiteWork.Can,place=Yard,text="a barrel burns papers. Fetch the can, north container.",doing="Taking the can",at=CanAt,seconds=4,after=after});
        t.Add(new Task{id=SiteWork.Fill,place=Yard,text="fill the can at the water tank. It is loud.",doing="Filling the can",at=FillAt,seconds=24,loud=new[]{.45f},after=new[]{SiteWork.Can}});
        t.Add(new Task{id=SiteWork.Douse,place=Yard,text="put out the barrel by the truck.",doing="Putting the fire out",at=DouseAt,seconds=12,after=new[]{SiteWork.Fill},said="Half of an order is left at the bottom."});
        for(int i=0;i<6;i++)t.Add(new Task{id=SiteWork.Page+(i+1),place=Yard,text="gather the pages the wind took.",doing="Reading a page",group="pages",at=PageAt[i],seconds=8,after=after});
        for(int i=0;i<3;i++)t.Add(new Task{id=SiteWork.Box+(i+1),place=Building,text="switch on the power, "+new[]{"west end of pipes.","north container.","between small tanks."}[i],doing="Switching on the power",group="power",said="The power is on. The key to the shutter is in the office.",at=PowerAt[i],seconds=16,loud=i==1?new[]{.7f}:Array.Empty<float>(),after=after});
        t.Add(new Task{id=SiteWork.Key,place=Building,text="find the shutter key in the office desk.",doing="Searching the desk",at=KeyAt,seconds=15,after=Six(SiteWork.Box,3),said="The shutter is up. The board is in the next room."});
        t.Add(new Task{id=SiteWork.Truck,place=Way,text="cut the cable of the truck in the yard.",doing="Cutting the cable",at=TruckAt,seconds=22,loud=new[]{.8f},after=new[]{VisionsSite.Out}});
        t.Add(new Task{id=SiteWork.Mast,place=Way,text="silence the radio at the striped mast.",doing="Silencing the radio",at=MastAt,seconds=22,after=new[]{VisionsSite.Out}});
        t.Add(new Task{id=SiteWork.Gate,place="East gate",text="open the lock. It is loud.",doing="Opening the lock",at=LockAt,seconds=26,loud=new[]{.35f},after=new[]{SiteWork.Truck,SiteWork.Mast},said="The gate is open. Go."});return t.ToArray();
    }
    static readonly Dictionary<string,GameObject> taken=new Dictionary<string,GameObject>();static Transform waterWheel,listenRing;
    static void Work()
    {
        taken.Clear();var grey=Material("Work box",new Color(.40f,.43f,.42f));var red=Material("Can red",new Color(.62f,.16f,.11f));
        Transform Loose(string name,string id){var g=Group(name,world);if(id!=null)taken[id]=g.gameObject;return g;}
        void Panel(string name,string id,Vector3 stand,string words){var at=stand+new Vector3(0,0,1.7f);var root=Group(name,dressing);root.position=at;Box("Post",root,new Vector3(0,.9f,.12f),new Vector3(.18f,1.8f,.18f),Steel());Box("Case",root,new Vector3(0,1.8f,0),new Vector3(1.1f,1.35f,.4f),grey);Words(words,root,at+new Vector3(0,1.75f,-.23f),Quaternion.identity,new Vector2(1,.8f),1.6f,new Color(.95f,.90f,.74f));var l=Loose(name+" / lamp",id);l.position=at;Box("Lamp",l,new Vector3(0,2.62f,0),new Vector3(.34f,.28f,.3f),Glow("Panel lamp",new Color(1,.20f,.12f),2.2f));Hard(name,at+Vector3.up,new Vector3(1.1f,2,.5f));}
        Panel("Power box west",SiteWork.Box+"1",PowerAt[0],"POWER");Panel("Power box north",SiteWork.Box+"2",PowerAt[1],"POWER");Panel("Power box south",SiteWork.Box+"3",PowerAt[2],"POWER");Panel("Radio at the mast",SiteWork.Mast,MastAt,"RADIO");Panel("Lock of the east gate",SiteWork.Gate,LockAt,"GATE");
        {var c=Loose("Water can",SiteWork.Can);c.position=CanAt+new Vector3(.9f,0,.8f);Box("Can",c,new Vector3(0,.5f,0),new Vector3(.75f,.95f,.4f),red);Box("Handle",c,new Vector3(0,1.1f,0),new Vector3(.5f,.1f,.12f),red);Box("Spout",c,new Vector3(.3f,1.1f,0),new Vector3(.14f,.22f,.14f),Steel());}
        for(int i=0;i<PageAt.Length;i++){var g=Loose("Loose pages "+(i+1),SiteWork.Page+(i+1));g.position=PageAt[i];for(int k=0;k<5;k++)Box("Page",g,new Vector3(-.6f+k*.3f,.08f+k*.012f,(k*7%5-2)*.22f),new Vector3(.52f,.02f,.7f),Material("Page wanted",new Color(.93f,.90f,.78f)),false,k*37);}
        // The wheel on the pipe of the water tank.
        {var p=FillAt+new Vector3(0,0,-1.9f);var root=Group("Water tap",dressing);Box("Pipe",root,p+new Vector3(0,.95f,-.2f),new Vector3(.4f,1.9f,.4f),Steel());waterWheel=Group("Wheel",world);waterWheel.position=p+new Vector3(0,1.75f,.15f);foreach(float a in new[]{0f,60,120}){var b=Box("Spoke",waterWheel,Vector3.zero,new Vector3(1.2f,.13f,.12f),red);b.transform.localPosition=Vector3.zero;b.transform.localRotation=Quaternion.Euler(0,0,a);}Hard("Water tap",p+Vector3.up,new Vector3(.9f,2,.6f));}
        // Steel over the board until the key is found.
        {var s=Loose("Shutter over the board",SiteWork.Key);s.position=new Vector3(112,0,27.78f);for(int i=0;i<5;i++)Box("Slat",s,new Vector3(0,1.62f+i*.45f,0),new Vector3(4.3f,.41f,.09f),i%2==0?Steel():grey);}
        {var fires=All<Transform>().Where(t=>t.name=="Fire in the barrel").OrderBy(t=>Flat(t.position,new Vector3(159.4f,0,30.4f))).ToArray();taken[SiteWork.Douse]=fires[0].gameObject;}
        {var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+.62f)*Mathf.PI/20;int k=v.Count;foreach(var (w,r) in new[]{(a,1.5f),(a,1.85f),(b,1.5f),(b,1.85f)})v.Add(new Vector3(Mathf.Sin(w)*r,0,Mathf.Cos(w)*r));t.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}listenRing=Group("Ring / the guard to listen to",world);var g=MeshObject("Ring",listenRing,SaveMesh("VisionsListenRing",v,new[]{t}),Glow("Listen ring",new Color(1,.70f,.16f),1.5f));g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        foreach(var r in taken.Values.Select(g=>g.transform).Append(waterWheel).Append(listenRing))foreach(var x in r.GetComponentsInChildren<Transform>(true))x.gameObject.isStatic=false;
    }
    static readonly Dictionary<string,Transform> workPoints=new Dictionary<string,Transform>();
    // A job is finished by SiteWork, never by standing on a point: the point hangs a little above the ground and nobody touches it.
    static MissionStage[] WorkStages(Transform root,Func<string,string,MissionObjective> words)
    {
        workPoints.Clear();return Tasks.Select(t=>{var p=workPoints[t.id]=Group("Work / "+t.id,root);p.position=Floor(t.at)+Vector3.up*.4f;return new MissionStage{objectiveId=t.id,required=true,condition=MissionCondition.Reach,destination=p,radius=.001f,actionLabel="",presentation=words("Work / "+t.id,(t.after.Contains(VisionsSite.Out)||t.id==SiteWork.Gate?"03 / Get out by the east gate":"01 / Find out what happened here (0 of 3)")+"\n"+t.place+": "+t.text),prerequisites=t.after};}).ToArray();
    }
    static void BuildWork(Transform root,VisionsSite site,NPCController talker,Transform duty,Transform order,Transform photo)
    {
        var w=root.gameObject.AddComponent<SiteWork>();w.site=site;w.ring=listenRing;site.work=w;
        w.jobs=Tasks.Select(t=>new SiteWork.Job{stageId=t.id,place=t.place,text=t.text,doing=t.doing,group=t.group,at=workPoints[t.id],seconds=t.seconds,reach=t.reach,loud=t.loud,after=t.said,off=taken.TryGetValue(t.id,out var g)?new[]{g}:Array.Empty<GameObject>()})
            .Concat(new[]{(VisionsSite.Duty,"Beds","open the desk and read the duty sheet.",duty),(VisionsSite.Order,"Burn yard","take what is left of the order from the barrel.",order),(VisionsSite.Photo,"Control building","look at the board.",photo)}.Select(c=>new SiteWork.Job{stageId=c.Item1,place=c.Item2,text=c.Item3,at=c.Item4,seconds=0})).ToArray();
        var listen=w.Find(SiteWork.Listen);listen.man=talker;listen.lines=new[]{"GUARD (RADIO): Road is quiet. How long do we stay out here?","RADIO: Until everything is gone. Beds, papers, the board. All of it.","GUARD (RADIO): The beds in the hangar are still made. Six of them.","RADIO: Then search them again. Somebody hides things under a mattress.","GUARD (RADIO): And the yard?","RADIO: Still burning. Pick up what the wind took.","GUARD (RADIO): The board in the control building?","RADIO: Behind the shutter, and the power is off. Nobody gets at it."};
        var tap=w.Find(SiteWork.Fill);tap.moving=waterWheel;tap.spin=120;
        w.panel=Overlay("Work in progress",root,out var label,null);w.panel.sortingOrder=61;var box=(RectTransform)label.transform.parent;box.anchorMin=new Vector2(.30f,.235f);box.anchorMax=new Vector2(.64f,.30f);w.words=label;label.fontSize=22;
        var track=Card(box,"Progress",new Vector2(0,0),new Vector2(1,.12f),new Color(1,1,1,.14f));w.fill=Card(track,"Fill",Vector2.zero,new Vector2(.002f,1),new Color(1,.76f,.25f));foreach(var g in w.panel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;w.panel.gameObject.SetActive(false);
    }
}
