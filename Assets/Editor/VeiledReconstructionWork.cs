using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// What can be done on the airfield: the two signs, the shelves, and what it takes to get through the wire. Its places and its stages.
public static partial class VeiledReconstruction
{
    sealed class Task { public string id,text,doing,group="",until="",said="";public Vector3[] at=Array.Empty<Vector3>();public float seconds,reach=2.6f;public bool required,dark,behind;public float[] loud=Array.Empty<float>();public string[] after=Array.Empty<string>(),lines=Array.Empty<string>(); }
    static string[] Six(string id,int n)=>Enumerable.Range(1,n).Select(i=>id+i).ToArray();
    // Made on first use: the places it reads stand in another file, and C# does not promise which file is set up first.
    static Task[] tasks;static Task[] Tasks=>tasks??=MakeTasks();
    static Task[] MakeTasks()
    {
        const string Until=VeiledSite.Door;var t=new List<Task>();
        // Before the door nothing here is needed: whoever knows the number may go straight to it.
        // The doors themselves: the officer's keys, and the alarm every container is wired to.
        t.Add(new Task{id=VeiledSite.LockKey,text="Take the officer's keys from behind, near the tower.",doing="Taking the keys",until=Until,required=true,behind=true,seconds=3.5f,reach=3.4f,said="The keys to all containers. The doors are still wired to the alarm."});
        for(int i=0;i<3;i++)t.Add(new Task{id=VeiledSite.Alarm+(i+1),text="Switch off the alarm boxes: tower, barracks, warehouse.",doing="Switching off the alarm",group="alarms",until=Until,at=new[]{AlarmAt[i]},seconds=14,said="The alarm is off. The doors can be opened."});
        t.Add(new Task{id=VeiledSite.Overhear,text="Stay near the guard by the west gate, out of sight, and listen.",doing="Listening",until=Until,seconds=75,reach=15,said="Two signs: the loading list in the west, the power board in the east.",lines=new[]{"GUARD (RADIO): West gate, all quiet. What is in those boxes?","RADIO: Cargo. And papers, in one of them. Paper hates this dust.","GUARD (RADIO): Which one?","RADIO: Read the loading list by the trucks. The key hangs at the barracks.","GUARD (RADIO): And why is the cooling off?","RADIO: Dust in the generator, and no fuel. The power board stays shut until it runs."}});
        t.Add(new Task{id=VeiledSite.CaseKey,text="The loading list is behind a cover. Its key is at the barracks.",doing="Finding the key",until=Until,at=new[]{KeyBoxAt},seconds=14,said="The key to the loading list. The list is at the west end of the lane."});
        t.Add(new Task{id=VeiledSite.List,text="Read the loading list at the west end of the lane.",doing="Reading the list",until=Until,at=new[]{ListAt},seconds=3,after=new[]{VeiledSite.CaseKey}});
        t.Add(new Task{id=VeiledSite.Filter,text="The power board has no power. Clean the generator, south-east.",doing="Clearing the dust",until=Until,at=new[]{GeneratorAt},seconds=28,said="The filter is clear. It needs fuel as well."});
        t.Add(new Task{id=VeiledSite.Fuel,text="Take a can of fuel from behind the north row, east side.",doing="Taking the can",until=Until,at=new[]{FuelAt},seconds=5,said="Carry it to the generator, south-east."});
        t.Add(new Task{id=VeiledSite.Pour,text="Carry the fuel to the generator, south-east.",doing="Filling the tank",until=Until,at=new[]{GeneratorAt},seconds=12,after=new[]{VeiledSite.Fuel},said="The tank is full."});
        t.Add(new Task{id=VeiledSite.Generator,text="Start the generator. It is loud.",doing="Starting the generator",until=Until,at=new[]{GeneratorAt},seconds=22,loud=new[]{.5f},after=new[]{VeiledSite.Filter,VeiledSite.Pour},said="It runs. The power board opens, at the east end of the lane."});
        t.Add(new Task{id=VeiledSite.Board,text="Read the power board at the east end of the lane.",doing="Reading the board",until=Until,at=new[]{BoardAt},seconds=3,after=new[]{VeiledSite.Generator}});
        for(int i=0;i<6;i++)t.Add(new Task{id=VeiledSite.Shelf+(i+1),text="Search the shelves for LARYNX.",doing="Searching the shelf",group="shelves",required=true,at=new[]{ShelfAt[i]},reach=1.7f,seconds=18,after=new[]{VeiledSite.Door},said="The LARYNX folder. Open it on the desk."});
        t.Add(new Task{id=VeiledSite.Radio,text="Take a field radio: in the bush, or behind the north row.",doing="Tuning the radio",required=true,at=RadioAt,seconds=12,after=new[]{VeiledSite.Lose},said="It is set to the search team. Listen from a dark place."});
        t.Add(new Task{id=VeiledSite.Talk,text="Listen to the search team from the dark. Keep moving if you like.",doing="Listening",required=true,dark=true,seconds=105,after=new[]{VeiledSite.Radio},said="The wire in the north-west has no guard. First: a cutter, the runway lights, and their radio.",lines=new[]{"SEARCH TEAM: The container is open. The LARYNX folder is gone.","RADIO: Keep the light on the lane. Nobody leaves by the gate.","SEARCH TEAM: What are we looking for?","RADIO: One officer, with one folder. Bring the folder.","SEARCH TEAM: And the officer?","RADIO: The folder first.","SEARCH TEAM: The wire north-west of the runway has no guard.","RADIO: It is whole. The cutters are in the vehicles. Leave it.","RADIO: The runway lights stay on. We see everybody who crosses."}});
        for(int i=0;i<6;i++)t.Add(new Task{id=VeiledSite.Key+(i+1),text="Search the vehicles for a wire cutter.",doing="Searching the vehicle",group="cars",at=new[]{CarAt[i]},seconds=18,after=new[]{VeiledSite.Talk},said="A wire cutter, under the seat."});
        for(int i=0;i<2;i++)t.Add(new Task{id=VeiledSite.Fuse+(i+1),text="Put out the runway lights: one box on each side of the runway.",doing="Pulling the fuses",group="runway",at=new[]{FuseAt[i]},seconds=14,after=new[]{VeiledSite.Talk},said="The runway is dark. They see you only from close by."});
        t.Add(new Task{id=VeiledSite.Jam,text="Jam their radio at the mast, north-east of the runway. It is loud.",doing="Jamming the radio. Stay by the mast",required=true,at=new[]{MastAt},reach=5.5f,seconds=40,loud=new[]{.3f},after=new[]{VeiledSite.Talk},said="Their radio is dead. Nobody can call the gate.",lines=new[]{"SEARCH TEAM: Tower, do you hear us?","RADIO: Say that again. There is noise on the line.","SEARCH TEAM: Tower? Tower?","RADIO: ..."}});
        t.Add(new Task{id=VeiledSite.Wire,text="Cut the wire north-west of the runway. It is loud.",doing="Cutting the wire",required=true,at=new[]{WireAt},seconds=40,loud=new[]{.4f},after=new[]{VeiledSite.Keys,VeiledSite.Dark,VeiledSite.Jam},said="The way is open. Into the trees."});return t.ToArray();
    }
    static bool Late(string id)=>id==VeiledSite.Keys||id==VeiledSite.Dark||Tasks.Any(t=>t.id==id&&t.until=="");
    static readonly Dictionary<string,Transform[]> workPoints=new Dictionary<string,Transform[]>();
    // A job is finished by AirfieldWork, never by standing on a point: the point hangs a little above the ground and nobody touches it.
    static MissionStage[] WorkStages(Transform root,Func<string,string,MissionObjective> words)
    {
        workPoints.Clear();MissionStage One(string id,bool required,Transform at,string text,string[] after)=>new MissionStage{objectiveId=id,required=required,condition=MissionCondition.Reach,destination=at,radius=.001f,actionLabel="",presentation=words("Work / "+id,(after.Contains(VeiledSite.Door)?"02 / Read the record":Late(id)?"04 / Reach the trees north of the runway":"01 / Find the container with the records")+"\n"+text),prerequisites=after};
        var made=Tasks.Select(t=>{var q=t.at.Select((p,i)=>{var g=Group("Work / "+t.id+(i>0?" "+(i+1):""),root);g.position=Floor(p)+Vector3.up*.4f;return g;}).ToArray();workPoints[t.id]=q;Transform to=q.FirstOrDefault();if(to==null){to=Group("Work / "+t.id,root);to.position=new Vector3(33,400,41);}var s=One(t.id,t.required,to,t.text,t.after);if(q.Length>1)s.alternativeDestinations=q.Skip(1).ToArray();return s;}).ToList();
        void Whole(string id,string text,params string[] after){var all=Group("Work / "+id,root);all.position=new Vector3(100,400,60);made.Add(One(id,true,all,text,after));}
        Whole(VeiledSite.Keys,"Search the vehicles for a wire cutter.",VeiledSite.Talk);Whole(VeiledSite.Alarms,"Switch off the three alarm boxes.");Whole(VeiledSite.Dark,"Put out the runway lights.",VeiledSite.Talk);return made.ToArray();
    }
    static void BuildWork(Transform root,VeiledSite site,NPCController talker,NPCController officer)
    {
        var w=root.gameObject.AddComponent<AirfieldWork>();w.site=site;site.work=w;
        w.jobs=Tasks.Select(t=>new AirfieldWork.Job{stageId=t.id,text=t.text,doing=t.doing,group=t.group,until=t.until,at=workPoints[t.id],seconds=t.seconds,reach=t.reach,inTheDark=t.dark,loud=t.loud,lines=t.lines,after=t.said,behind=t.behind,off=taken.TryGetValue(t.id,out var g)?new[]{g}:Array.Empty<GameObject>(),on=given.TryGetValue(t.id,out var h)?new[]{h}:Array.Empty<GameObject>()}).ToArray();w.Find(VeiledSite.Overhear).man=talker;{var k=w.Find(VeiledSite.LockKey);k.man=officer;k.who="Officer with the keys";k.ask="Come close from behind.";}
        for(int i=0;i<2;i++){var k=w.Find(VeiledSite.Fuse+(i+1));k.dark=new[]{runway[i].zone};k.off=k.off.Append(runway[i].lit).ToArray();k.on=new[]{runway[i].dark};}
        w.loads=new[]{new AirfieldWork.Load{thing=carriedCan,from=VeiledSite.Fuel,to=VeiledSite.Pour,drop=.78f}};
        w.goals=new[]{new AirfieldWork.Goal{group="cars",stageId=VeiledSite.Keys,need=4},new AirfieldWork.Goal{group="alarms",stageId=VeiledSite.Alarms,need=3},new AirfieldWork.Goal{group="runway",stageId=VeiledSite.Dark,need=2}};
        foreach(var g in taken.Values.Concat(given.Values))foreach(var x in g.GetComponentsInChildren<Transform>(true))x.gameObject.isStatic=false;
        {var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+.62f)*Mathf.PI/20;int k=v.Count;foreach(var (q,r) in new[]{(a,1.5f),(a,1.85f),(b,1.5f),(b,1.85f)})v.Add(new Vector3(Mathf.Sin(q)*r,0,Mathf.Cos(q)*r));t.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}var ring=Group("Ring / the guard to listen to",world);var g=MeshObject("Ring",ring,SaveMesh("VeiledListenRing",v,new[]{t}),Glow("Listen ring",new Color(1,.70f,.16f),1.5f));g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;w.ring=ring;}
        w.panel=Overlay("Work in progress",root,out var label,null);w.panel.sortingOrder=61;var box=(RectTransform)label.transform.parent;box.anchorMin=new Vector2(.30f,.235f);box.anchorMax=new Vector2(.64f,.30f);w.words=label;label.fontSize=22;
        var track=Card(box,"Progress",new Vector2(0,0),new Vector2(1,.12f),new Color(1,1,1,.14f));w.fill=Card(track,"Fill",Vector2.zero,new Vector2(.002f,1),new Color(1,.76f,.25f));foreach(var g in w.panel.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;w.panel.gameObject.SetActive(false);
    }

    // ---- The three pages. They are laid out with ordinary UI, because the name on them is the name of whoever is being played.
    static readonly List<TMP_Text> named=new List<TMP_Text>();static Texture2D paper;
    static void Pages(){var t=new Texture2D(300,355,TextureFormat.RGBA32,false);for(int y=0;y<355;y++)for(int x=0;x<300;x++){float u=(x+.5f)/300,v=(y+.5f)/355,e=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v)*1.18f);var c=Aged(u,v,Color.white*(.94f+.06f*Mathf.PerlinNoise(u*34,v*40)),14);c*=Mathf.Lerp(.84f,1,Mathf.Clamp01(e*16));c.a=1;t.SetPixel(x,y,c);}paper=Store("Old paper",t);}
    static TMP_Text Name(TMP_Text l){if(l.text.Contains("{"))named.Add(l);return l;}
    static void PageCard(Transform parent,int page,float scale)
    {
        var size=new Vector2(600,710);var r=Card(parent,"Paper "+page,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(0,0,0,.40f));r.sizeDelta=size;r.localScale=Vector3.one*scale;r.GetComponent<Image>().enabled=false;var shade=Card(r,"Shadow",Vector2.zero,Vector2.one,new Color(0,0,0,.42f));shade.anchoredPosition=new Vector2(10,-12);var back=Picture(r,"Sheet",paper,Vector2.zero,Vector2.one);back.color=page==3?new Color(.80f,.79f,.76f):PaperC;
        void Row(string small,string big,float y,Color ink,float letters=46){Line(r,small,new Vector2(.07f,y),new Vector2(.95f,y+.045f),25,SoftInk);var l=Name(Line(r,big,new Vector2(.07f,y-.088f),new Vector2(.96f,y+.004f),letters,ink));l.enableAutoSizing=true;l.fontSizeMax=letters;l.fontSizeMin=24;}
        void Stamp(string words,Color c,Vector2 at,float turn){var box=Card(r,"Stamp",at,at,new Color(0,0,0,0),turn);box.sizeDelta=new Vector2(250,66);foreach(var (a,b) in new[]{(new Vector2(0,0),new Vector2(1,0)),(new Vector2(1,0),new Vector2(1,1)),(new Vector2(1,1),new Vector2(0,1)),(new Vector2(0,1),new Vector2(0,0))})Stroke(box,box.sizeDelta,a,b,5,c);Line(box,words,Vector2.zero,Vector2.one,36,c,TextAlignmentOptions.Center);}
        void Head(string left,string right){Line(r,left,new Vector2(.07f,.90f),new Vector2(.95f,.97f),page==3?31:42,page==3?RedInk:InkC);Line(r,right,new Vector2(.5f,.90f),new Vector2(.94f,.97f),23,SoftInk,TextAlignmentOptions.Right);Card(r,"Rule",new Vector2(.07f,.885f),new Vector2(.94f,.889f),SoftInk);}
        if(page==1){Head("ORDER","Page 1 of 3");Row("SENT","21:04",.815f,InkC,58);Row("SITE","LARYNX",.665f,InkC);Row("ORDER","HOLD ALL SIX",.515f,new Color(.10f,.24f,.42f),58);Row("FROM","{FROM}",.365f,InkC);Stamp("ORIGINAL",new Color(.13f,.30f,.56f,.9f),new Vector2(.70f,.12f),-9);}
        else if(page==2){Head("ORDER","Page 2 of 3");Row("SENT","21:10",.815f,InkC,58);Row("SITE","LARYNX",.665f,InkC);Row("ORDER","MOVE FIVE",.515f,RedInk,58);Row("APPROVED BY","{NAME}",.365f,InkC,58);Stamp("APPROVED",new Color(.66f,.15f,.10f,.9f),new Vector2(.70f,.12f),7);}
        else{Head("INTERNAL","Page 3 of 3");Line(r,"Not for this officer.",new Vector2(.07f,.825f),new Vector2(.95f,.875f),24,RedInk);Row("OFFICER","{NAME}",.755f,InkC,52);Row("STEP 1","Collect every record.",.615f,InkC,38);Row("STEP 2","Destroy the records.",.495f,InkC,38);Row("STEP 3","Takes the blame. Alone.",.375f,RedInk,40);Row("SIGNED","THE COMMANDER",.205f,InkC,46);}
    }
    static RectTransform Fixed(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;}
    static Button Press(Transform parent,string words,float x,float y,float w,float h,Color color,float letters=25){var r=Fixed(Card(parent,words,Vector2.zero,Vector2.one,color),x,y,w,h);var i=r.GetComponent<Image>();i.raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;Line(r,words,Vector2.zero,Vector2.one,letters,Color.white,TextAlignmentOptions.Center);return b;}
    static RectTransform Sheet(Canvas c,float w,float h){var panel=Card(c.transform,"Panel",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color(.045f,.07f,.095f,1));panel.sizeDelta=new Vector2(w,h);panel.GetComponent<Image>().raycastTarget=true;return panel;}
    static void BuildBook(Transform root,VeiledSite site)
    {
        var c=Overlay("Mission history",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=72;var p=Sheet(c,980,700);Fixed(Line(p,"MISSION HISTORY",Vector2.zero,Vector2.one,38,Color.white).rectTransform,-160,300,560,52);Fixed(Line(p,"One record is not sealed.",Vector2.zero,Vector2.one,24,new Color(.72f,.80f,.86f)).rectTransform,-160,258,560,36);
        site.bookRecord=Press(p,"LARYNX LABYRINTH     OPEN",0,186,880,76,new Color(.66f,.42f,.10f),32);var list=Line(p,"",Vector2.zero,Vector2.one,25,new Color(.62f,.68f,.72f),TextAlignmentOptions.Top);list.richText=true;list.lineSpacing=18;Fixed(list.rectTransform,0,-110,880,460);site.bookList=list;site.bookClose=Press(p,"CLOSE",400,300,140,58,new Color(.17f,.22f,.26f));site.book=c;c.gameObject.SetActive(false);
    }
    // Both signs, the three pages and every word of the refusal can be read again at any time.
    static void BuildLog(Transform root,VeiledSite site)
    {
        var c=Overlay("Papers",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=73;var tab=Press(c.transform,"PAPERS",0,0,116,54,new Color(.03f,.055f,.08f,.82f),21);var tr=(RectTransform)tab.transform;tr.anchorMin=new Vector2(.018f,.53f);tr.anchorMax=new Vector2(.090f,.59f);tr.offsetMin=tr.offsetMax=Vector2.zero;site.logOpen=tab;
        var p=Sheet(c,1480,850);Fixed(Line(p,"PAPERS",Vector2.zero,Vector2.one,34,Color.white).rectTransform,-480,386,460,48);site.logClose=Press(p,"CLOSE",650,384,140,56,new Color(.17f,.22f,.26f));var papers=new List<VeiledSite.Paper>();RectTransform Slot(string id,string name,float x,float y,float w,float h){var r=Fixed(Card(p,name,Vector2.zero,Vector2.one,new Color(0,0,0,0)),x,y,w,h);papers.Add(new VeiledSite.Paper{stageId=id,page=r.gameObject});return r;}
        void Sign(string id,string name,float y,Color plate,params (string,float)[] words){var r=Slot(id,name,-545,y,330,250);r.GetComponent<Image>().color=plate;float at=.76f;foreach(var (t,size) in words){Line(r,t,new Vector2(.03f,at),new Vector2(.97f,at+.2f),size,InkC,TextAlignmentOptions.Center);at-=.225f;}}
        Sign(VeiledSite.List,"Loading list",222,new Color(.87f,.83f,.73f),("LOADING LIST: RECORDS",23),("NORTH ROW",40),("EVEN NUMBER",40),("Keep cool and dry.",22));Sign(VeiledSite.Board,"Power board",-54,new Color(.86f,.66f,.16f),("COOLED UNITS",26),("13   16",46),("17   24",46));
        for(int i=1;i<=3;i++)PageCard(Slot(VeiledSite.Read,"Page "+i,-172+(i-1)*362,128,340,402),i,402/710f);var talk=Slot(VeiledSite.Read,"What was said",190,-250,1060,290);talk.GetComponent<Image>().color=new Color(.09f,.13f,.165f,1);
        var said=Line(talk,"COMMANDER (RADIO): Destroy that file.\nAHMED: Why is my name on it?\nCOMMANDER (RADIO): I can still protect you. Do as I say.\nAHMED: Every page. No copies. You already knew what I'd find.\n<color=#8A97A0>The Commander does not answer. The radio is switched off.</color>",new Vector2(.03f,.04f),new Vector2(.97f,.96f),27,new Color(.92f,.93f,.90f));said.richText=true;said.lineSpacing=14;named.Add(said);
        site.log=c;site.logPanel=p.gameObject;site.papers=papers.ToArray();p.gameObject.SetActive(false);c.gameObject.SetActive(false);
    }
}
