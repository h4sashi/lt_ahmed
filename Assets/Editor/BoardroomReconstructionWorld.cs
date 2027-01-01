using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// An old government secretariat at midnight: one floor round a courtyard, inside a wall. X runs east and Z north, as in the brief.
public static partial class BoardroomReconstruction
{
    static readonly Vector3 Start=new Vector3(-23,0,-6),LockAt=new Vector3(18,0,42),IndexAt=new Vector3(36,0,82.4f),PantryAt=new Vector3(54,0,79),HatchAt=new Vector3(59.4f,0,80.4f),DeskAt=new Vector3(120.6f,0,75.4f),CabinetAt=new Vector3(107.8f,0,74),AccountsAt=new Vector3(117,0,37.6f),BoltsAt=new Vector3(29.5f,0,22.2f),NotesAt=new Vector3(36.6f,0,30.4f),ExitAt=new Vector3(154,0,4),StreetAt=new Vector3(160.4f,0,4),BehindShelf=new Vector3(48.4f,0,86.4f);
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(43.6f,0,36),new Vector3(0,0,2.8f),0),(new Vector3(23,0,85.6f),new Vector3(0,0,-2.8f),0),(new Vector3(127.4f,0,22.6f),new Vector3(0,0,2.8f),0),(new Vector3(101.6f,0,31.6f),new Vector3(0,0,-2.8f),0),(new Vector3(-12,0,66),new Vector3(0,0,-2.8f),0)};
    // The kitchen door is still shut when the ground is measured, so the yard and the house are looked at separately.
    static readonly (string,Vector3)[] Yard={("start",Start),("kitchen door",LockAt),("front garden",new Vector3(75,0,11)),("behind the hedge",new Vector3(60,0,-14)),("east side",new Vector3(138,0,46)),("outside the side door",new Vector3(29.5f,0,16)),("way out",ExitAt)};
    static readonly (string,Vector3)[] Indoors={("kitchen",new Vector3(26,0,44)),("stores",new Vector3(33,0,57)),("file index",IndexAt),("pantry",PantryAt),("hatch",HatchAt),("behind the shelves",BehindShelf),("veranda",new Vector3(49,0,50)),("courtyard",new Vector3(60,0,52)),("secretary",new Vector3(112,0,50)),("director's desk",DeskAt),("iron cabinet",CabinetAt),("payment book",AccountsAt),("waiting room",new Vector3(96,0,27)),("lobby",new Vector3(78,0,27)),("meeting notes",NotesAt),("side door",BoltsAt)};
    static (string,Vector3)[] Checks=>Yard.Concat(Indoors).ToArray();
    static float H(float x,float z)=>0;
    const string Kitchen="kitchen",Stores="stores",Old="old files",Pantry="pantry",Board="boardroom",Boss="director",Sec="secretary",Acc="accounts",Wait_="waiting",Lobby="lobby",Typing="typing pool",Hall="veranda",Out="outside";
    static readonly string[] Stays={Board,Lobby,Hall,Boss};
    static readonly Dictionary<string,Transform> rooms=new Dictionary<string,Transform>();static readonly Dictionary<string,List<GameObject>> glows=new Dictionary<string,List<GameObject>>();
    static readonly Dictionary<string,(float x0,float z0,float x1,float z1)[]> Areas=new Dictionary<string,(float,float,float,float)[]>{
        {Kitchen,new[]{(20f,34f,46f,50f)}},{Stores,new[]{(20f,50f,46f,64f)}},{Old,new[]{(20f,64f,46f,88f)}},{Pantry,new[]{(46f,70f,62f,88f)}},{Board,new[]{(62f,70f,104f,88f)}},{Boss,new[]{(104f,60f,130f,88f)}},{Sec,new[]{(104f,46f,130f,60f)}},{Acc,new[]{(104f,20f,130f,46f)}},{Wait_,new[]{(88f,20f,104f,34f)}},{Lobby,new[]{(62f,20f,88f,34f)}},{Typing,new[]{(20f,20f,62f,34f)}},{Hall,new[]{(46f,34f,104f,40f),(46f,64f,104f,70f),(46f,40f,52f,64f),(98f,40f,104f,64f)}}};

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();rooms.Clear();glows.Clear();own.Clear();houses.Clear();square=null;jobLamps.Clear();shutDoors.Clear();fans.Clear();zones.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/BoardroomRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);veils=Group("Camera volumes",world);foreach(var r in Areas.Keys.Append(Out)){rooms[r]=Group("Room / "+r,dressing);glows[r]=new List<GameObject>();}
            foreach(var step in new Action[]{Pictures,Grounds,Floors,Walls,Veranda,Doors,WestRooms,PantryAndBoardroom,EastRooms,SouthRooms,Garden,Compound,Cars,Streets,Roofs,Growth,Marks,Zones,Hiding,Flatten,Paint,Lighting,Bake,Populate,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/BoardroomRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    static void Bases(){if(!All<MissionOccluders>().Any(c=>c.entries.Length>0))return;CampaignSeeThroughSetup.AddBases("BOARDROOM BREACH");}

    static Texture2D tile,wood,concretePic,cement,earthPic,grassPic,tarPic,soft;static readonly Dictionary<string,GameObject> jobLamps=new Dictionary<string,GameObject>();
    static void Pictures()
    {
        Sphere();PlasterAndZinc();LightPictures();soft=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png");Painted("Soft glow",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),2.2f);});
        tile=Made("Old tile","1",512,false,(u,w)=>{int i=(int)(u*4),j=(int)(w*4);float x=Mathf.Repeat(u*4,1),y=Mathf.Repeat(w*4,1),joint=Mathf.Min(Mathf.Min(x,1-x),Mathf.Min(y,1-y))<.014f?.66f:1;var c=Color.white*(.76f+.12f*Wave(u,w,9,42)+.07f*Rnd(i,j,43)+.05f*Wave(u,w,70,44))*joint;c.a=1;return c;});
        wood=Made("Dark boards","1",512,false,(u,w)=>{int row=(int)(w*8);float shift=Rnd(row,3,51),joint=Mathf.Repeat(w*8,1)<.03f||Mathf.Repeat(u*2+shift,1)<.006f?.55f:1;float grain=Wave(u,Mathf.Repeat(w*3+shift,1),60,52)*.12f;var c=Color.white*(.70f+.14f*Rnd(row,(int)(u*2+shift),54)+grain)*joint;c.a=1;return c;});
        // Red cement: polished by feet, with worn paths and a few long cracks.
        cement=Made("Red cement","1",512,false,(u,w)=>{float k=Wave(u,w,4,81)*.5f+Wave(u,w,13,82)*.3f+Wave(u,w,70,83)*.2f;var q=Cells(u,w,5,84);float crack=q.next-q.near<.012f&&Wave(u,w,4,85)>.55f?.72f:1;var c=Color.white*(.70f+.30f*k)*crack;c.a=1;return c;});
        concretePic=Mottled("Concrete texture",new Color(.60f,.60f,.60f),new Color(.86f,.86f,.85f),4,3);earthPic=Grain("Red earth",new Color(.40f,.285f,.20f),new Color(.56f,.42f,.30f),.35f,.35f,19);grassPic=Grain("Lawn",new Color(.17f,.25f,.11f),new Color(.30f,.37f,.17f),.05f,0,20);tarPic=Grain("Old tarmac",new Color(.20f,.20f,.205f),new Color(.30f,.30f,.30f),.5f,.8f,21);
    }
    static GameObject Small(string name,Vector3 at,Vector3 size,Material m,Transform parent,float yaw=0){var g=Box(name,parent,Vector3.zero,size,m);g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));g.isStatic=false;return g;}
    static Material Amber()=>Glow("Job lamp amber",new Color(1,.66f,.16f),2f);

    // ---- Ground
    static void Grounds()
    {
        var earth=Wet("Red earth",earthPic,.03f,new Color(1.45f,1.30f,1.15f));Slab("Earth",-260,-170,420,260,-.012f,15,earth).transform.SetParent(rooms[Out],true);
        foreach(var (x0,z0,x1,z1) in new[]{(-24f,-18f,60f,-4f),(22f,8f,48f,16f),(104f,-18f,152f,14f),(134f,18f,154f,100f)})Slab("Lawn",x0,z0,x1,z1,.008f,11,Wet("Lawn",grassPic,.02f,new Color(1.35f,1.45f,1.25f))).transform.SetParent(rooms[Out],true);
        var tar=Wet("Old tarmac",tarPic,.08f);foreach(var (x0,z0,x1,z1) in new[]{(50f,-2f,104f,8f),(66f,-40f,84f,-2f),(162f,-170f,173f,260f),(-260f,-51f,162f,-40f)})Slab("Tarmac",x0,z0,x1,z1,.012f,12,tar).transform.SetParent(rooms[Out],true);
        var con=Wet("Apron",concretePic,.06f,new Color(.55f,.53f,.49f));foreach(var (x0,z0,x1,z1) in new[]{(17f,17f,133f,20f),(17f,88f,133f,91f),(17f,20f,20f,88f),(130f,20f,133f,88f),(72f,8f,78f,17f),(156.6f,-60f,162f,120f)})Slab("Apron",x0,z0,x1,z1,.02f,9,con).transform.SetParent(rooms[Out],true);
        Slab("Courtyard",52,40,98,64,.004f,9,Wet("Courtyard",earthPic,.04f,new Color(1.6f,1.3f,1.1f))).transform.SetParent(rooms[Out],true);Hard("Ground / compound",new Vector3(70,-.5f,41),new Vector3(214,1,150));
    }
    static Material FloorOf(string r)=>r==Kitchen||r==Pantry?Wet("Kitchen tile",tile,.25f,new Color(.62f,.66f,.64f)):r==Stores||r==Old?Wet("Store floor",concretePic,.08f,new Color(.50f,.49f,.45f)):r==Typing||r==Acc||r==Sec?Wet("Office floor",wood,.14f,new Color(.50f,.36f,.27f)):Wet("Cement "+(r==Hall||r==Lobby||r==Wait_?"red":"deep red"),cement,.42f,r==Hall||r==Lobby||r==Wait_?new Color(.60f,.20f,.15f):new Color(.47f,.15f,.12f));
    static void Floors(){foreach(var a in Areas){var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();foreach(var r in a.Value)Quad(v,t,uv,r.x0,r.z0,r.x1,r.z1,.03f,7);Shape("Floor "+a.Key,rooms[a.Key],v,t,FloorOf(a.Key),uv);}}

    // ---- Walls: cream above, green below. a is the room to the south or west, b the one to the north or east.
    static readonly Color WallCream=new Color(.80f,.72f,.55f),WallGreen=new Color(.20f,.36f,.25f);
    static Material Core()=>Material("Wall core",new Color(.16f,.19f,.20f));static Material Frame()=>Material("Brown frame",new Color(.27f,.15f,.09f));static Material Slat()=>Material("Louvre",new Color(.10f,.125f,.15f));
    const float Tall=5.2f;static int wallCount;
    static void Wall(float x0,float z0,float x1,float z1,string a,string b,bool windows=false,float high=Tall,float low=0)
    {
        bool alongX=Mathf.Abs(x1-x0)>Mathf.Abs(z1-z0);float len=alongX?x1-x0:z1-z0;int n=Mathf.Max(1,Mathf.CeilToInt(len/13));float step=len/n,tall=high-low,mid=(high+low)/2;for(int i=0;i<n;i++)
        {
            float c0=(i+.5f)*step;var at=alongX?new Vector3(x0+c0,0,z0):new Vector3(x0,0,z0+c0);string name="Wall "+(++wallCount);void B(Pile p,Material m,float along,float y,float across,float l,float h,float d)=>p.Box(m,alongX?along:across,y,alongX?across:along,alongX?l:d,h,alongX?d:l);
            var root=Group("Wall / "+wallCount,dressing);root.position=at;var shell=new List<Renderer>();var p0=new Pile();B(p0,Core(),0,mid,0,step,tall,.5f);var g=p0.Make(name,root);g.transform.localPosition=Vector3.zero;shell.Add(g.GetComponent<Renderer>());int k=windows&&step>4?Mathf.Max(1,Mathf.FloorToInt(step/6)):0;
            foreach(var (room,s,other) in new[]{(a,-1,b),(b,1,a)})
            {
                var q=new Pile();if(high>1.5f&&low<1.5f)B(q,Painted(WallGreen),0,(low+1.5f)/2,s*.27f,step,1.5f-low,.04f);float from=Mathf.Max(low,1.5f);if(high>from)B(q,Painted(WallCream),0,(high+from)/2,s*.265f,step,high-from-.02f,.03f);if(low<.1f)B(q,Frame(),0,.10f,s*.30f,step,.20f,.03f);
                for(int j=0;j<k;j++){float u=((j+.5f)/k-.5f)*step;B(q,Frame(),u,3.05f,s*.30f,2.8f,2.1f,.07f);B(q,Slat(),u,3.05f,s*.33f,2.45f,1.75f,.06f);for(int e=0;e<5;e++)B(q,Frame(),u,2.35f+e*.35f,s*.37f,2.45f,.05f,.05f);for(int e=-2;e<=2;e++)B(q,Slat(),u+e*.48f,3.05f,s*.40f,.06f,1.75f,.05f);}
                var f=q.Make(name+" "+room,rooms[room]);f.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;f.transform.position=at;shell.Add(f.GetComponent<Renderer>());
                // Light behind the louvres, seen from outside and from the veranda. It goes out with the room.
                if(k>0&&(room==Out||room==Hall)&&other!=Out&&other!=Hall){var l=new Pile();var warm=Glow("Window light",new Color(1,.80f,.48f),1.15f);for(int j=0;j<k;j++){float u=((j+.5f)/k-.5f)*step;for(int e=0;e<4;e++)B(l,warm,u,2.52f+e*.35f,s*.375f,2.4f,.22f,.02f);}var w=l.Make(name+" light",rooms[room]);w.transform.position=at;w.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;glows[other].Add(w);shell.Add(w.GetComponent<Renderer>());}
            }
            Occlude(root,new Bounds(Vector3.up*mid,alongX?new Vector3(step,tall,.7f):new Vector3(.7f,tall,step)),shell,null);Hard("Wall "+wallCount,at+Vector3.up*3,alongX?new Vector3(step,6,.5f):new Vector3(.5f,6,step),0,walls);
        }
    }
    static void Gap(float x,float z,bool alongX,float wide=3.4f){foreach(int s in new[]{-1,1})Box("Door post",dressing,new Vector3(alongX?x+s*wide/2:x,2.2f,alongX?z:z+s*wide/2),alongX?new Vector3(.26f,4.4f,.66f):new Vector3(.66f,4.4f,.26f),Frame());Box("Door head",dressing,new Vector3(x,4.4f,z),alongX?new Vector3(wide+.26f,.22f,.66f):new Vector3(.66f,.22f,wide+.26f),Frame()).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
    static void Walls()
    {
        wallCount=0;
        // Outside.
        Wall(20,20,27.8f,20,Out,Typing);Wall(31.2f,20,62,20,Out,Typing,true);Gap(29.5f,20,true);Wall(62,20,73,20,Out,Lobby,true);Wall(77,20,88,20,Out,Lobby,true);Gap(75,20,true,4);Wall(88,20,104,20,Out,Wait_,true);Wall(104,20,130,20,Out,Acc,true);
        Wall(20,88,46,88,Old,Out,true);Wall(46,88,62,88,Pantry,Out,true);Wall(62,88,104,88,Board,Out,true);Wall(104,88,130,88,Boss,Out,true);
        Wall(20,20,20,34,Out,Typing,true);Wall(20,34,20,40.3f,Out,Kitchen,true);Wall(20,43.7f,20,50,Out,Kitchen,true);Gap(20,42,false);Wall(20,50,20,64,Out,Stores,true);Wall(20,64,20,88,Out,Old,true);
        Wall(130,20,130,46,Acc,Out,true);Wall(130,46,130,60,Sec,Out,true);Wall(130,60,130,88,Boss,Out,true);
        // Between the rooms.
        Wall(20,34,46,34,Typing,Kitchen);Wall(46,34,62,34,Typing,Hall,true);Wall(62,34,74.3f,34,Lobby,Hall,true);Wall(77.7f,34,88,34,Lobby,Hall,true);Gap(76,34,true);Wall(88,34,104,34,Wait_,Hall,true);
        Wall(62,20,62,29.3f,Typing,Lobby);Wall(62,32.7f,62,34,Typing,Lobby);Gap(62,31,false);Wall(88,20,88,25.3f,Lobby,Wait_);Wall(88,28.7f,88,34,Lobby,Wait_);Gap(88,27,false);
        Wall(104,20,104,25.3f,Wait_,Acc);Wall(104,28.7f,104,34,Wait_,Acc);Gap(104,27,false);Wall(104,34,104,46,Hall,Acc,true);Wall(104,46,104,49.9f,Hall,Sec);Wall(104,53.3f,104,60,Hall,Sec,true);Gap(104,51.6f,false);Wall(104,60,104,70,Hall,Boss,true);Wall(104,70,104,88,Board,Boss);
        Wall(104,46,122.6f,46,Acc,Sec);Wall(126,46,130,46,Acc,Sec);Gap(124.3f,46,true);Wall(104,60,112.5f,60,Sec,Boss);Wall(115.9f,60,130,60,Sec,Boss);Gap(114.2f,60,true);
        Wall(46,34,46,40.3f,Kitchen,Hall,true);Wall(46,43.7f,46,50,Kitchen,Hall,true);Gap(46,42,false);Wall(46,50,46,64,Stores,Hall,true);Wall(46,64,46,70,Old,Hall);Wall(46,70,46,80.3f,Old,Pantry);Wall(46,83.7f,46,88,Old,Pantry);Gap(46,82,false);
        Wall(20,50,24.3f,50,Kitchen,Stores);Wall(27.7f,50,46,50,Kitchen,Stores);Gap(26,50,true);Wall(20,64,38.3f,64,Stores,Old);Wall(41.7f,64,46,64,Stores,Old);Gap(40,64,true);
        Wall(46,70,52,70,Hall,Pantry);Wall(55.4f,70,62,70,Hall,Pantry,true);Gap(53.7f,70,true);Wall(62,70,81,70,Hall,Board,true);Wall(85,70,104,70,Hall,Board,true);Gap(83,70,true,4);
        // The hatch: a small opening with a wooden sill, between the pantry and the boardroom.
        Wall(62,70,62,79,Pantry,Board);Wall(62,81.8f,62,88,Pantry,Board);Wall(62,79,62,81.8f,Pantry,Board,false,2.0f);Wall(62,79,62,81.8f,Pantry,Board,false,Tall,3.5f);foreach(float y in new[]{2.0f,3.5f})Box("Hatch sill",dressing,new Vector3(62,y,80.4f),new Vector3(.95f,.14f,3.1f),Frame());foreach(float z in new[]{78.95f,81.85f})Box("Hatch post",dressing,new Vector3(62,2.75f,z),new Vector3(.8f,1.6f,.16f),Frame());
    }
    static void Veranda()
    {
        var spots=new List<Vector3>();for(float x=52;x<=98.1f;x+=46/6f){spots.Add(new Vector3(x,0,40));spots.Add(new Vector3(x,0,64));}foreach(float z in new[]{48f,56f}){spots.Add(new Vector3(52,0,z));spots.Add(new Vector3(98,0,z));}int i=0;
        foreach(var s in spots){var p=new Pile();p.Box(Painted(WallGreen),0,.75f,0,1.04f,1.5f,1.04f);p.Box(Painted(WallCream),0,3.1f,0,.96f,3.2f,.96f);p.Box(Painted(WallCream),0,4.85f,0,1.3f,.34f,1.3f);p.Box(Core(),0,5.03f,0,1,.04f,1);var root=Group("Column",dressing);root.position=s;var g=p.Make("Column "+(++i),rooms[Hall]);g.transform.position=s;Hard("Column",s+Vector3.up*2.5f,new Vector3(1,5,1));Occlude(root,new Bounds(Vector3.up*2.5f,new Vector3(1.3f,5,1.3f)),new[]{g.GetComponent<Renderer>()},null);}
        {var p=new Pile();var k=Painted(WallCream);p.Box(k,75,.10f,40,46,.16f,.5f);p.Box(k,75,.10f,64,46,.16f,.5f);p.Box(k,52,.10f,52,.5f,.16f,24);p.Box(k,98,.10f,52,.5f,.16f,24);p.Make("Kerb",rooms[Hall]);}
        foreach(var (x,z) in new[]{(56f,37f),(68f,37f),(82f,37f),(95f,37f),(56,67),(68,67),(82,67),(95,67),(49,46),(49,58),(101,46),(101,58)}){PoolLight(Hall,x,z,6.4f,4.4f,new Color(1,.66f,.34f,.36f));var b=Small("Bulb",new Vector3(x,4.9f,z),Vector3.one*.26f,Glow("Warm bulb",new Color(1,.84f,.56f),3),rooms[Hall]);glows[Hall].Add(b);}
        // The mango tree and its four benches.
        {var g=Plant("SM_Generic_Tree_01",rooms[Out],75,52,11.5f);var b=Bounds(g);var s=Group("Camera volume / mango tree",veils);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*(b.center.y+1.2f),b.size-Vector3.up*2.4f),g.GetComponentsInChildren<Renderer>(),null);Hard("Mango trunk",new Vector3(75,2,52),new Vector3(1.6f,4,1.6f));foreach(var (x,z,w,d) in new[]{(75f,57f,4f,1f),(75f,47f,4f,1f),(70f,52f,1f,4f),(80f,52f,1f,4f)}){Small("Bench",new Vector3(x,.42f,z),new Vector3(w,.34f,d),Painted(WallCream),rooms[Out]);Hard("Bench",new Vector3(x,.4f,z),new Vector3(w,.8f,d));}}
    }
    // ---- Doors. The shut ones stand only after the ground is measured, because some of them open later.
    static readonly List<GameObject> shutDoors=new List<GameObject>();static GameObject kitchenShut,kitchenOpen,yardSide,yardSideOpen,pantrySide,pantrySideOpen,sideShut,sideOpen;
    static GameObject Leaf(string name,float x,float z,bool alongX,bool shut,float wide=3.1f,bool two=false)
    {
        var g=Group(name,world);g.position=new Vector3(x,0,z);var paint=Wet("Door paint",wood,.10f,new Color(.36f,.24f,.16f));var turn=Quaternion.Euler(0,alongX?0:90,0);
        if(shut){for(int i=0;i<(two?2:1);i++){float w=two?wide/2-.03f:wide,o=two?(i==0?-1:1)*wide/4:0;var b=Small("Leaf",g.position+turn*new Vector3(o,2.15f,0),new Vector3(w,4.25f,.16f),paint,g);b.transform.rotation=turn;foreach(int s in new[]{-1,1})foreach(float y in new[]{1.15f,3.1f}){var q=Small("Panel",g.position+turn*new Vector3(o,y,s*.10f),new Vector3(w*.68f,1.4f,.04f),Frame(),g);q.transform.rotation=turn;}}var h=Hard(name,g.position+Vector3.up*3,alongX?new Vector3(wide+.3f,6,.5f):new Vector3(.5f,6,wide+.3f),0,g);var stop=h.gameObject.AddComponent<NavMeshObstacle>();stop.shape=NavMeshObstacleShape.Box;stop.center=Vector3.zero;stop.size=Vector3.one;var c=h.GetComponent<BoxCollider>();if(c!=null){stop.center=c.center;stop.size=c.size+new Vector3(alongX?0:.5f,0,alongX?.5f:0);}stop.carving=true;shutDoors.Add(g.gameObject);g.gameObject.SetActive(false);}
        else{var b=Small("Leaf, open",g.position+turn*new Vector3(-wide/2,2.15f,wide/2),new Vector3(.14f,4.25f,wide),paint,g);b.transform.rotation=turn;}foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.isStatic=false;return g.gameObject;
    }
    static void Doors()
    {
        kitchenShut=Leaf("Kitchen door, shut",20,42,false,true);kitchenOpen=Leaf("Kitchen door, open",20,42,false,false);yardSide=Leaf("Door to the veranda, shut",46,42,false,true);yardSideOpen=Leaf("Door to the veranda, open",46,42,false,false);pantrySide=Leaf("Pantry door, shut",53.7f,70,true,true);pantrySideOpen=Leaf("Pantry door, open",53.7f,70,true,false);sideShut=Leaf("Side door, shut",29.5f,20,true,true);sideOpen=Leaf("Side door, open",29.5f,20,true,false);
        Leaf("Front door",75,20,true,true,3.7f,true);Leaf("Boardroom doors",83,70,true,true,3.7f,true);Words("CONFERENCE",dressing,new Vector3(83,4.95f,69.66f),Quaternion.identity,new Vector2(6,.6f),2.8f,new Color(.95f,.86f,.62f));
        jobLamps[BoardroomSite.Lock]=Small("Lamp",new Vector3(19.5f,4.9f,42),Vector3.one*.28f,Amber(),dressing);jobLamps[BoardroomSite.Bolts]=Small("Lamp",new Vector3(29.5f,4.9f,20.5f),Vector3.one*.28f,Amber(),dressing);
    }
    static readonly Color Warm=new Color(1,.74f,.42f,.34f),PaleLight=new Color(.92f,.95f,.88f,.26f);
    static void Lights(string room,Color c,params float[] q){for(int i=0;i<q.Length;i+=4)PoolLight(room,q[i],q[i+1],q[i+2],q[i+3],c);}
    static void WestRooms()
    {
        // Kitchen.
        foreach(float x in new[]{23.5f,28.3f,33.1f})Set(Kitchen,"Kitchen_01",x,35.4f,4.6f,1.6f,1.7f,0);Veil(Fridge(Kitchen,44.4f,48.3f,-90));Set(Kitchen,"Table_01",37,46.6f,3.4f,1.4f,2.4f);foreach(int s in new[]{-1,1})Set(Kitchen,"Chair_02",37+s*2.4f,46.6f,1.3f,2,1.3f,s*-90,false);Boxes(Kitchen,22,48,2,1);Lights(Kitchen,PaleLight,27,42,7,6,39,42,7,6);
        // Stores.
        foreach(float x in new[]{23.6f,42.2f})Tall_(Stores,"Storage1_C1",x,51.6f,4,2.9f,1.5f);Files(Stores,28.6f,37,51.5f,3.6f,new Color(.40f,.36f,.27f),2,3);Boxes(Stores,22.6f,61.6f,3,2);Boxes(Stores,30,61.9f,3,3);Boxes(Stores,43.6f,58,2,4);Lights(Stores,PaleLight,33,57,10,5);
        // Old files.
        foreach(float z in new[]{80.4f,74,67.8f})Files(Old,21.4f,26.6f,z,3.7f,new Color(.40f,.36f,.27f),1,(int)z);foreach(float z in new[]{76f,70f})Files(Old,31.8f,37,z,3.7f,new Color(.36f,.33f,.26f),1,(int)z);Set(Old,"Desk3_C1",36,84.8f,3.6f,1.4f,2);Small("File index",new Vector3(35.6f,1.5f,84.4f),new Vector3(1.3f,.14f,.9f),Material("File red",new Color(.62f,.17f,.12f)),rooms[Old],8);Boxes(Old,43.8f,86,3,7);Boxes(Old,43.9f,67,2,8);Lights(Old,PaleLight,29,76,6,10,41,76,5,9);jobLamps[BoardroomSite.Index]=Small("Lamp",new Vector3(37.4f,1.8f,85.2f),Vector3.one*.28f,Amber(),dressing);
    }
    static GameObject Fridge(string room,float x,float z,float yaw)=>Set(room,"SM_Prop_Fridge_01",x,z,1.9f,3.5f,1.8f,yaw);
    static void PantryAndBoardroom()
    {
        Files(Pantry,46.5f,50.7f,84.7f,3.8f,new Color(.47f,.31f,.24f),1,5);Set(Pantry,"Kitchen_01",56.4f,86.9f,6,1.6f,1.6f,180);Set(Pantry,"Table_01",48.8f,74,2.6f,1.4f,3);Veil(Fridge(Pantry,47.4f,78,90));Set(Pantry,"SideTable1_C1",59,71.4f,3.4f,1,1.5f);
        foreach(var (x,y) in new[]{(48.3f,1.5f),(49,1.5f),(49.5f,1.5f)})Small("Cup",new Vector3(x,y,73.6f),new Vector3(.26f,.28f,.26f),Painted(WallCream),rooms[Pantry]);Lights(Pantry,PaleLight,54,78,6,7);PoolAt(rooms[Pantry],new Vector3(60,0,80.4f),2.4f,1.8f,Additive("Hatch light",soft,new Color(1,.74f,.40f,.42f)));
        // Boardroom: a long table and seven chairs, and one at the end.
        {var t=Set(Board,"ConferenceTable_01",82.5f,79,17,1.5f,4.4f);var top=Wet("Long table",wood,.35f,new Color(.44f,.25f,.16f));foreach(var r in t.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>top).ToArray();}
        foreach(var (at,yaw) in Seats)Set(Board,"WorkChair3_C1",at.x,at.z,1.8f,2.9f,1.8f,yaw,false);for(int i=0;i<8;i++){var s=Seats[i];var to=i==7?new Vector3(90,1.56f,79):new Vector3(s.at.x,1.56f,79+Mathf.Sign(s.at.z-79)*1.35f);Small("Sheet",to,new Vector3(1,.02f,.7f),Material("Paper",new Color(.90f,.87f,.78f)),rooms[Board],i*23%17-8);}
        foreach(var (x,z,n) in new[]{(64f,86f,1),(102,86,2),(64,72,2),(102,72,1)})Pot(Board,x,z,n,3);Tall_(Board,"Cabinet1_C1",102.8f,79,1.6f,3.2f,3.6f);Lights(Board,Warm,75,79,9,7,91,79,9,7);
    }
    static readonly (Vector3 at,float yaw)[] Seats={(new Vector3(76.7f,0,83),180),(new Vector3(81,0,83),180),(new Vector3(85.2f,0,83),180),(new Vector3(89.4f,0,83),180),(new Vector3(76.7f,0,75),0),(new Vector3(81,0,75),0),(new Vector3(85.2f,0,75),0),(new Vector3(93.6f,0,79),270)};
    static GameObject recordsProp,notesProp,bookProp;
    static void EastRooms()
    {
        // The director's office.
        Set(Boss,"CornerDesk1_C1",120.4f,79,4.4f,1.45f,3.6f,180);Set(Boss,"WorkChair3_C1",122,82.6f,1.8f,2.6f,1.8f,200,false);foreach(float z in new[]{80f,74f,68f})Tall_(Boss,"Cabinet1_C1",105.5f,z,1.6f,3.3f,3);foreach(float x in new[]{111f,115.4f})Tall_(Boss,"Storage1_C1",x,86.9f,3,2.7f,1.5f,180);Set(Boss,"Sofa2_C1",127.6f,66,5.4f,1.7f,2.4f,-90);Pot(Boss,106.4f,86.2f,1,3.2f);Pot(Boss,128,86,2,3);
        {var rug=Slab("Rug",113,69,124,76,.05f,9,Wet("Rug",cement,.02f,new Color(.30f,.12f,.11f)));rug.transform.SetParent(rooms[Boss],true);}Set(Boss,"DeskLamp_02",118.9f,80,.5f,.9f,.5f,0,false,1.45f);Lights(Boss,Warm,117,77,9,8,112,66,7,5);recordsProp=Small("Leadership records",new Vector3(120.4f,1.53f,77.9f),new Vector3(1.3f,.14f,1),Material("File red",new Color(.62f,.17f,.12f)),rooms[Boss],8);
        jobLamps[BoardroomSite.Cabinet]=Small("Lamp",new Vector3(106.5f,3.7f,74),Vector3.one*.28f,Amber(),dressing);jobLamps[BoardroomSite.Desk]=Small("Lamp",new Vector3(122,1.8f,78.2f),Vector3.one*.28f,Amber(),dressing);
        // The secretary.
        Set(Sec,"Desk2_C1",109.6f,56.6f,3.8f,1.4f,2);Set(Sec,"WorkChair2_C1",109.6f,58.4f,1.5f,2,1.5f,180,false);Set(Sec,"Pc2_C1",109.2f,56.8f,1.2f,.9f,.6f,0,false,1.42f);Set(Sec,"Sofa3_C1",121.4f,58.4f,5,1.7f,2.2f,180);Tall_(Sec,"Cabinet1_C1",128.8f,54,1.5f,3,3);Pot(Sec,106,47.8f,3,2.8f);Lights(Sec,Warm,111,53,7,6,122,53,7,6);
        // Accounts.
        foreach(float z in new[]{40f,25f})foreach(float x in new[]{109f,117f}){Set(Acc,"Desk1",x,z,4,1.4f,2.1f);Set(Acc,"WorkChair2_C2",x,z+2,1.5f,2,1.5f,180,false);Set(Acc,"LetterTray_01",x-1.3f,z,.6f,.35f,.8f,0,false,1.42f);}foreach(float z in new[]{40.4f,35.6f,30.8f})Tall_(Acc,"Cabinet1_C1",128.9f,z,1.5f,3,3.2f);Lights(Acc,Warm,113,37,8,7,113,25,8,5,124,37,5,8);bookProp=Small("Payment book",new Vector3(117.3f,1.5f,39.5f),new Vector3(1.2f,.14f,.9f),Material("File blue",new Color(.30f,.48f,.62f)),rooms[Acc],-8);jobLamps[BoardroomSite.Accounts]=Small("Lamp",new Vector3(118.7f,1.8f,40),Vector3.one*.28f,Amber(),dressing);
    }
    static void SouthRooms()
    {
        Set(Wait_,"Sofa1_C1",96,32.4f,5,1.7f,2.2f,180);Set(Wait_,"Sofa1_C1",96,21.8f,5,1.7f,2.2f,0);Pot(Wait_,90,32.4f,1,3);Pot(Wait_,102.4f,21.8f,2,3);Lights(Wait_,Warm,96,27,7,6);
        Set(Lobby,"Reception_01",66.4f,25.4f,4.2f,1.9f,6.4f);Pot(Lobby,71.6f,21.8f,2,3);Pot(Lobby,86,22,1,3.2f);Pot(Lobby,64,32.4f,1,2.8f);Lights(Lobby,Warm,75,27,10,7,84,28,5,6);Words("DEPARTMENT OF SUPPLIES",dressing,new Vector3(69,4.0f,33.66f),Quaternion.identity,new Vector2(10,.8f),3.4f,new Color(.95f,.86f,.62f));
        Set(Typing,"Desk2_C1",24,31.2f,4,1.4f,2);foreach(float x in new[]{34.4f,42.2f,50})for(int k=0;k<1;k++){Set(Typing,"Desk1",x,27.8f,4,1.4f,2.1f);Set(Typing,"WorkChair2_C3",x,25.8f,1.5f,2,1.5f,0,false);Typewriter(x+.4f,27.6f);}foreach(float x in new[]{38f,44f,50.4f})Set(Typing,"Storage2_C1",x,21.1f,2.8f,1.5f,1.2f);Lights(Typing,Warm,28,27,7,6,42,27,8,6,55,27,6,6);Pot(Typing,60.2f,22,3,2.8f);notesProp=Small("Meeting notes",new Vector3(35.7f,1.46f,28.5f),new Vector3(.8f,.04f,1),Material("Old paper",new Color(.88f,.80f,.55f)),rooms[Typing],10);
    }
    static void Typewriter(float x,float z){var p=new Pile();var m=Material("Typewriter",new Color(.13f,.17f,.16f));p.Box(m,0,.16f,0,.9f,.3f,.8f);p.Box(m,0,.42f,.22f,1.1f,.22f,.28f);p.Box(Material("Paper",new Color(.90f,.87f,.78f)),0,.68f,.26f,.6f,.44f,.03f);var g=p.Make("Typewriter "+x,rooms[Typing]);g.transform.position=new Vector3(x,1.42f,z);}

    // ---- The compound
    static readonly Vector3[] Posts7={new Vector3(13,0,57),new Vector3(44,0,14.4f),new Vector3(90,0,14.4f),new Vector3(122,0,14.4f),new Vector3(136,0,60),new Vector3(64,0,97),new Vector3(150,0,13)};
    static void LampPost(Vector3 at,Transform parent){var p=new Pile();var m=Material("Lamp post",new Color(.30f,.32f,.32f));p.Box(m,0,3.9f,0,.24f,7.8f,.24f);p.Box(m,.7f,7.7f,0,1.6f,.16f,.18f);p.Box(m,1.4f,7.55f,0,.9f,.2f,.5f);var g=p.Make("Lamp post",parent);g.transform.position=at;var b=Small("Lamp",at+new Vector3(1.4f,7.42f,0),new Vector3(.7f,.1f,.36f),Glow("Street lamp",new Color(1,.80f,.48f),3.2f),parent);Sprite("Glow",parent,at+new Vector3(1.4f,7.3f,0),5,Halo("Lamp halo",new Color(1,.72f,.36f,.5f))).rotation=Quaternion.Euler(50,0,0);PoolAt(parent,at+new Vector3(.8f,.02f,0),9,9,Additive("Lamp on the ground",soft,new Color(1,.70f,.36f,.50f)));Round("Lamp post",at.x,at.z,.3f);}
    static void Garden()
    {
        foreach(var p in Posts7)LampPost(p,dressing);var l=new System.Random(8);var leaf=new[]{Material("Hedge",new Color(.14f,.27f,.11f)),Material("Hedge light",new Color(.20f,.35f,.14f))};
        foreach(var (x0,x1,z) in new[]{(40f,65.6f,13f),(84f,127f,13f),(26f,61f,-9f),(90f,139.5f,-9f)}){var p=new Pile();p.Box(leaf[0],0,.95f,0,x1-x0,1.9f,1.1f);for(float x=x0+.4f;x<x1-.3f;x+=.62f)p.Box(leaf[l.Next(2)],x-(x0+x1)/2,U(l,.5f,1.8f),U(l,-.4f,.4f),U(l,.6f,1.1f),U(l,.4f,.7f),U(l,.6f,.95f),Quaternion.Euler(U(l,-20,20),U(l,0,90),U(l,-20,20)));var g=p.Make("Hedge "+x0+" "+z,rooms[Out]);g.transform.position=new Vector3((x0+x1)/2,0,z);Hard("Hedge",new Vector3((x0+x1)/2,1,z),new Vector3(x1-x0,2,1.2f));}
        foreach(var (x,z,n) in new[]{(12.5f,64f,"SM_Prop_Crate_Stack_01"),(15,51,"SM_Prop_Pallet_Loaded_01"),(10,32,"SM_Prop_Crate_Stack_01"),(-10,26,"SM_Prop_Crate_Stack_01"),(10,8,"SM_Prop_Pallet_Loaded_01"),(-4,70,"SM_Prop_Barrel_02"),(-2.6f,70.6f,"SM_Prop_Barrel_02")})P(n,x,z,x*7%30,1.25f);
        // The water tank on its legs.
        {var p=new Pile();var s=Steel();foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})p.Box(s,a*1.9f,1.7f,b*1.9f,.24f,3.4f,.24f);p.Box(s,0,3.4f,0,4.6f,.2f,4.6f);p.Box(Material("Tank blue",new Color(.18f,.38f,.55f)),0,5,0,4.2f,3,4.2f);var g=p.Make("Water tank",rooms[Out]);g.transform.position=new Vector3(6,0,82);Hard("Water tank",new Vector3(6,3,82),new Vector3(4.4f,6,4.4f));var v=Group("Camera volume / tank",veils);v.position=new Vector3(6,0,82);Occlude(v,new Bounds(Vector3.up*3.4f,new Vector3(4.6f,6.8f,4.6f)),new[]{g.GetComponent<Renderer>()},null);}
        House("Generator house",-20.6f,73.4f,-5.4f,86.6f,new Color(.66f,.66f,.62f),new Color(.36f,.42f,.40f),true,4.6f,"GENERATOR",0);House("Staff quarters",-22.6f,37.5f,-10.4f,56.5f,WallCream,WallGreen,false,4.6f,null,1);
    }
    static Transform sideGate;
    static void Compound()
    {
        var p=new Pile();var cream=Painted(WallCream);var green=Painted(WallGreen);var cap=Slabs();
        void Run(float x0,float z0,float x1,float z1){bool a=x1-x0>z1-z0;float cx=(x0+x1)/2,cz=(z0+z1)/2,len=a?x1-x0:z1-z0;p.Box(green,cx,.75f,cz,a?len:.56f,1.5f,a?.56f:len);p.Box(cream,cx,2.55f,cz,a?len:.5f,2.1f,a?.5f:len);p.Box(cap,cx,3.66f,cz,a?len:.74f,.14f,a?.74f:len);int n=Mathf.Max(1,Mathf.RoundToInt(len/7));for(int i=0;i<=n;i++){float q=i/(float)n;p.Box(cream,a?Mathf.Lerp(x0,x1,q):cx,1.95f,a?cz:Mathf.Lerp(z0,z1,q),.8f,3.9f,.8f);}Hard("Compound wall",new Vector3(cx,3,cz),new Vector3(a?len:.7f,6,a?.7f:len),0,walls);}
        Run(-26,-22,66,-22);Run(84,-22,156,-22);Run(-26,104,156,104);Run(-26,-22,-26,-8.4f);Run(-26,-3.6f,-26,104);Run(156,-22,156,2);Run(156,6,156,104);p.Make("Compound wall",rooms[Out]);Hard("Gap in the wall",new Vector3(-26.4f,3,-6),new Vector3(.8f,6,5.4f),0,walls);Hard("Main gate",new Vector3(75,3,-22),new Vector3(18.4f,6,.7f),0,walls);Hard("Side gate",new Vector3(156.4f,3,4),new Vector3(.8f,6,4.4f),0,walls);
        var l=new System.Random(5);{var q=new Pile();foreach(int s in new[]{-1,1})for(int i=0;i<9;i++)q.Box(Painted(WallCream),-26+U(l,-1.4f,1.4f),U(l,.1f,.35f),-6+s*U(l,1.4f,2.8f),U(l,.3f,.8f),U(l,.3f,.6f),U(l,.3f,.8f),Quaternion.Euler(U(l,0,50),U(l,0,90),0));q.Make("Broken blocks",rooms[Out]);}
        sideGate=Group("Side gate",world);sideGate.position=new Vector3(156,0,6);{var q=new Pile();var m=Material("Gate green",new Color(.16f,.30f,.22f));foreach(float y in new[]{.25f,1.8f,3.3f})q.Box(m,0,y,-1.9f,.16f,.16f,3.8f);for(int i=0;i<=8;i++)q.Box(m,0,1.75f,-i*.47f,.09f,3.2f,.09f);var g=q.Make("Side gate",sideGate);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;sideGate.rotation=Quaternion.Euler(0,-75,0);foreach(var t in sideGate.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;}
        {var q=new Pile();var m=Material("Gate green",new Color(.16f,.30f,.22f));foreach(int s in new[]{-1,1}){q.Box(cream,75+s*9.3f,2.3f,-22,1.5f,4.6f,1.5f);for(int i=0;i<12;i++)q.Box(m,75+s*9,1.75f,-22.6f-i*.7f,.1f,3.2f,.1f);foreach(float y in new[]{.3f,3.3f})q.Box(m,75+s*9,y,-26.6f,.16f,.16f,8.4f);}q.Make("Main gate",rooms[Out]);}
        PoolAt(dressing,new Vector3(153.6f,.03f,4),3.4f,3,Additive("Way out",soft,new Color(.45f,1,.60f,.30f)));
    }
    static readonly Vector3[] Slots={new Vector3(52,0,3),new Vector3(64,0,3),new Vector3(100,0,3)},Coming={new Vector3(71,0,-36),new Vector3(74.4f,0,-46),new Vector3(78.6f,0,-33)};static readonly List<Transform> arriving=new List<Transform>(),leaving=new List<Transform>();
    static GameObject Car(string prefab,Transform parent,Vector3 at,float yaw,Color? paint,float scale=1.45f)
    {
        var hold=Group("Car / "+prefab,parent);var g=Prop(prefab,hold,Vector3.zero,0,scale,false);var b=Bounds(g);g.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);if(b.size.x>b.size.z){g.transform.RotateAround(Vector3.zero,Vector3.up,90);}
        if(paint!=null)foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>{if(m==null)return m;string path=Folder+"/"+Safe("Car "+ColorUtility.ToHtmlStringRGB(paint.Value)+" "+m.name)+".mat";var c=AssetDatabase.LoadAssetAtPath<Material>(path);if(c==null){c=new Material(m);AssetDatabase.CreateAsset(c,path);}else c.CopyPropertiesFromMaterial(m);if(c.HasProperty("_BaseColor"))c.SetColor("_BaseColor",paint.Value);EditorUtility.SetDirty(c);return c;}).ToArray();
        hold.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));foreach(var t in hold.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;foreach(var l in hold.GetComponentsInChildren<LODGroup>())Object.DestroyImmediate(l);return hold.gameObject;
    }
    static void Cars()
    {
        arriving.Clear();leaving.Clear();var black=new Color(.16f,.17f,.19f);foreach(var s in Slots)arriving.Add(Car("SM_Veh_SUV_01",world,s,0,black).transform);foreach(var (x,n) in new[]{(58f,"SM_Veh_Car_Medium_01"),(88f,"SM_Veh_Car_01"),(94f,"SM_Veh_Car_Medium_01")})Car(n,rooms[Out],new Vector3(x,0,3),0,null);
        foreach(float x in new[]{52f,58f,64f,88f,94f,100f})Hard("Parked car",new Vector3(x,1,3),new Vector3(3.4f,2,7.4f));foreach(var (z,n) in new[]{(64f,"SM_Veh_Car_Medium_01"),(56f,"SM_Veh_Car_01"),(48f,"SM_Veh_Car_Medium_01"),(34f,"SM_Veh_Van_01")}){Car(n,rooms[Out],new Vector3(145.6f,0,z),90,null);Hard("Parked car",new Vector3(145.6f,1,z),new Vector3(7.4f,2,3.4f));}
        for(int i=0;i<3;i++){var g=Car("SM_Veh_SUV_01",world,new Vector3(169.6f,0,16+i*11),0,black);foreach(int s in new[]{-1,1})Small("Tail light",g.transform.position+new Vector3(s*1.1f,1.35f,-3.7f),new Vector3(.4f,.22f,.1f),Glow("Tail light",new Color(1,.08f,.05f),2.6f),g.transform);leaving.Add(g.transform);}
    }
    static void Streets()
    {
        // Across the road and behind the walls: houses without colliders, a few windows still lit.
        var paints=new[]{new Color(.70f,.62f,.48f),new Color(.60f,.42f,.32f),new Color(.56f,.60f,.56f),new Color(.66f,.64f,.56f)};int n=0;void One(float x,float z,int front){House("House "+(++n),x-5,z-4.4f,x+5,z+4.4f,paints[n%4],new Color(.30f,.32f,.28f),false,4.6f,null,front,true);if(n%3==0)Small("Late light",new Vector3(front==3?x-5.1f:x-2,3.05f,front==3?z-1.6f:z-4.5f),front==3?new Vector3(.1f,1.3f,1.5f):new Vector3(1.5f,1.3f,.1f),Glow("Window light",new Color(1,.80f,.48f),1.15f),dressing);}
        for(float z=-64;z<150;z+=15)One(186,z,3);for(float x=-60;x<150;x+=17)if(Mathf.Abs(x-75)>12)One(x,-62,2);for(float x=-50;x<180;x+=18)One(x,122,0);for(float z=-30;z<120;z+=17)One(-46,z,1);foreach(float z in new[]{8f,44f,80f,-30f})LampPost(new Vector3(160,0,z),dressing);
    }
    static GameObject roof,ceilings;static readonly List<Transform> fans=new List<Transform>();
    static void Roofs()
    {
        // Rust-red sheets round the courtyard; shown only when nobody is under them.
        {var p=new Pile();var red=Wet("Red roof",zinc,.14f,new Color(.95f,.48f,.40f));Vector3[] R(float x0,float z0,float x1,float z1,float y)=>new[]{new Vector3(x0,y,z0),new Vector3(x1,y,z0),new Vector3(x1,y,z1),new Vector3(x0,y,z1)};var o=R(18.6f,18.6f,131.4f,89.4f,5.3f);var m=R(35,29,115,77,9.2f);var i=R(52,40,98,64,5.1f);for(int k=0;k<4;k++){int q=(k+1)%4;p.Face(red,o[k],m[k],m[q],o[q]);p.Face(red,i[q],m[q],m[k],i[k]);}var eave=Painted(WallCream);p.Box(eave,75,5.2f,18.7f,112.8f,.3f,.3f);p.Box(eave,75,5.2f,89.3f,112.8f,.3f,.3f);p.Box(eave,18.7f,5.2f,54,.3f,.3f,70.8f);p.Box(eave,131.3f,5.2f,54,.3f,.3f,70.8f);
            // The porch.
            p.Box(eave,75,4.9f,15.6f,11,.4f,6);roof=p.Make("Roof",world);roof.isStatic=false;foreach(int s in new[]{-1,1}){Box("Porch post",dressing,new Vector3(75+s*4.8f,2.4f,13.4f),new Vector3(.6f,4.8f,.6f),Painted(WallCream));Round("Porch post",75+s*4.8f,13.4f,.4f);}roof.SetActive(false);}
        var root=Group("Ceilings / only in cutscenes",world);{var p=new Pile();var slab=Material("Ceiling",new Color(.60f,.54f,.42f));foreach(var a in Areas)foreach(var r in a.Value)p.Box(slab,(r.x0+r.x1)/2,Tall+.3f,(r.z0+r.z1)/2,r.x1-r.x0,.1f,r.z1-r.z0);p.Make("Ceilings",root);}
        foreach(var (x,z) in new[]{(75f,79f),(90f,79f),(117f,77f),(33f,42f),(54f,79f)}){var hub=Group("Fan",root);hub.position=new Vector3(x,Tall-.45f,z);var m=Material("Fan",new Color(.20f,.19f,.17f));Small("Rod",hub.position+Vector3.up*.3f,new Vector3(.1f,.6f,.1f),m,hub);Small("Hub",hub.position,new Vector3(.5f,.22f,.5f),m,hub);for(int i=0;i<3;i++){var b=Small("Blade",hub.position+Quaternion.Euler(0,i*120,0)*Vector3.forward*1.25f,new Vector3(.42f,.04f,2.1f),m,hub);b.transform.rotation=Quaternion.Euler(0,i*120,0);}fans.Add(hub);}
        foreach(var (room,x,z) in new[]{(Board,82.5f,79f),(Boss,117f,72f),(Kitchen,30f,44f),(Pantry,57f,79f),(Hall,49f,50f),(Hall,76f,67f)}){var b=Small("Ceiling bulb",new Vector3(x,Tall-.35f,z),Vector3.one*.34f,Glow("Warm bulb",new Color(1,.84f,.56f),3),root);glows[room].Add(b);}ceilings=root.gameObject;ceilings.SetActive(false);
    }
    static void Growth()
    {
        foreach(var (x,z,h) in new[]{(0f,96f,12f),(61f,96f,12f),(110f,97f,12f),(-20f,30f,11f),(15.5f,-15f,11f),(128f,-15f,11f),(150f,40f,11f),(151f,25f,10f),(178f,30f,12f),(178f,-8f,11f),(178f,66f,12f),(30f,-54f,12f),(112f,-55f,11f)}){var g=Plant("Palmtree1",rooms[Out],x,z,h);var b=Bounds(g);var s=Group("Camera volume / palm",veils);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),g.GetComponentsInChildren<Renderer>(),null);Hard("Trunk",new Vector3(x,2,z),new Vector3(.9f,4,.9f));}
        foreach(var (x,z) in new[]{(-17.6f,92f),(-15.5f,-13.6f),(10.5f,-12f),(48f,-14.6f),(106f,-15.6f),(148f,-14f),(146.5f,90f),(142f,79f)}){Plant("SM_Env_Tree_Bush_01",rooms[Out],x,z,3.4f);Round("Bush",x,z,1.1f);}
    }
    static void Marks()
    {
        var luck=new System.Random(1919);float V(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Ground decals",rooms[Out]);bool Free(float x,float z,float r)=>x>-25+r&&x<155-r&&z>-21+r&&z<103-r&&!(x>17-r&&x<133+r&&z>17-r&&z<91+r)&&!houses.Any(h=>x>h.x0-r&&x<h.x1+r&&z>h.z0-r&&z<h.z1+r);bool Court(float x,float z,float r)=>x>52.6f+r&&x<97.4f-r&&z>40.6f+r&&z<63.4f-r;
        var heaps=Enumerable.Range(0,3).Select(_=>new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>()).ToArray();
        void Put(int which,float x,float z,float w,float d,float turn,int cell,int across,float lift){var heap=heaps[which];string key=Mathf.FloorToInt((x+60)/80)+" "+Mathf.FloorToInt((z+20)/80);if(!heap.TryGetValue(key,out var c))heap[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var q=Quaternion.Euler(0,turn,0);int k=c.v.Count;bool flip=luck.Next(2)==0;foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(x,lift,z)+q*new Vector3(a*w/2,0,b*d/2));c.uv.Add(new Vector2((cell%across+(flip?-a:a)*.49f+.5f)/across,(cell/across+b*.49f+.5f)/across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        void Many(Func<float,float,float,bool> free,float x0,float x1,float z0,float z1,int n,int which,int cell,float from,float to,float flat,float lift){for(int q=0,made=0;q<n*20&&made<n;q++){float x=V(x0,x1),z=V(z0,z1),a=V(from,to);if(!free(x,z,a*.45f))continue;made++;Put(which,x,z,a,a*V(flat,flat+.25f),V(0,360),cell,2,lift);}}
        Many(Free,-25,155,-21,103,90,1,3,6,14,.6f,.030f);Many(Free,-25,155,-21,103,90,0,0,4,9,.5f,.034f);Many(Free,-25,155,-21,103,120,0,2,2,4.4f,.7f,.040f);Many(Free,50,104,-2,8,26,0,1,1.4f,3.2f,.7f,.044f);Many(Court,52,98,40,64,26,0,3,3,6,.6f,.030f);Many(Court,52,98,40,64,20,0,2,1.6f,3.4f,.7f,.036f);
        for(int i=0;i<1000;i++){bool court=i<150;float x=court?V(53,97):V(-25,155),z=court?V(41,63):V(-21,103);int k=luck.Next(10);float size=V(1.2f,2.6f);if(court?Court(x,z,size*.4f):Free(x,z,size*.4f))Put(2,x,z,size,size,V(0,360),(int)(k<4?Mark.Grass:k<6?Mark.Tuft:k<7?Mark.Pebbles:k<8?Mark.Leaves:k<9?Mark.Litter:Mark.Twigs),4,.052f);}
        foreach(int w0 in new[]{0,9,10})for(int i=1;i<Posts[w0].route.Length;i++){Vector3 a=Posts[w0].route[i-1],b=Posts[w0].route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.4f){var p=Vector3.Lerp(a,b,d/n);Put(2,p.x+V(-.5f,.5f),p.z+V(-.5f,.5f),1.8f,1.8f,Quaternion.LookRotation(b-a).eulerAngles.y,(int)Mark.Boots,4,.058f);}}
        var field=Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Field decals");for(int w=0;w<3;w++){var m=w==0?Flat("Dirt decals",DirtSheet(),new Color(1,.97f,.92f,.72f),-54):w==1?Flat("Damp decals",DirtSheet(),new Color(.62f,.66f,.70f,.42f),-56):Flat("Field decals",field,new Color(.92f,.84f,.70f,.9f),-50);foreach(var (key,c) in heaps[w].OrderBy(q=>q.Key)){var g=MeshObject("Ground marks "+w+" "+key,root,SaveMesh("BoardroomMarks"+w+" "+key,c.v,new[]{c.t},c.uv),m);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}}
    }
    // ---- Light and dark: one zone for each room, the lamp posts, and the front of the house.
    static readonly List<LightZone> zones=new List<LightZone>();static readonly Dictionary<string,LightZone[]> zoneOf=new Dictionary<string,LightZone[]>();
    static void Zones()
    {
        zoneOf.Clear();foreach(var a in Areas)zoneOf[a.Key]=a.Value.Select(r=>BoxZone(a.Key+" "+r.x0+" "+r.z0,new Vector3((r.x0+r.x1)/2,0,(r.z0+r.z1)/2),new Vector2(r.x1-r.x0,r.z1-r.z0),0)).ToArray();foreach(var z in zoneOf.Values)zones.AddRange(z);foreach(var p in Posts7)zones.Add(Zone("lamp post "+p.x,p+Vector3.right*.8f,9));zones.Add(BoxZone("front door",new Vector3(75,0,12),new Vector2(14,16),0));
    }
    // ---- Every room has materials of its own, so that the cut darkens exactly the rooms it should. Outside it is always night.
    static readonly Dictionary<(string,Material,bool),Material> own=new Dictionary<(string,Material,bool),Material>();
    static Material In(string room,Material m,bool dark)
    {
        if(own.TryGetValue((room,m,dark),out var known))return known;string path=Folder+"/"+Safe(m.name.Replace(" (Instance)","")+" @"+room+(dark?" dark":""))+".mat";var c=AssetDatabase.LoadAssetAtPath<Material>(path);if(c==null){c=new Material(m);AssetDatabase.CreateAsset(c,path);}else{c.shader=m.shader;c.CopyPropertiesFromMaterial(m);}
        if(dark){var night=room==Out?new Color(.60f,.64f,.74f):new Color(.44f,.49f,.60f);foreach(var p in new[]{"_BaseColor","_Color"})if(c.HasProperty(p)){var q=m.GetColor(p);c.SetColor(p,new Color(q.r*night.r,q.g*night.g,q.b*night.b,q.a));}if(c.HasProperty("_Smoothness"))c.SetFloat("_Smoothness",0);}
        EditorUtility.SetDirty(c);return own[(room,m,dark)]=c;
    }
    static bool Glows(Material m)=>m.shader.name.Contains("Unlit")||m.shader.name.StartsWith("Sprites")||m.HasProperty("_EmissionColor")&&m.IsKeywordEnabled("_EMISSION")&&m.GetColor("_EmissionColor").maxColorComponent>.5f;
    static readonly List<BoardroomSite.Room> looksOf=new List<BoardroomSite.Room>();
    static void Paint()
    {
        looksOf.Clear();foreach(var room in Areas.Keys)
        {
            var rs=rooms[room].GetComponentsInChildren<Renderer>(true).Where(r=>r.GetComponent<TMP_Text>()==null&&!glows[room].Any(g=>r.transform.IsChildOf(g.transform))).ToArray();var lit=new List<Material>();var dark=new List<Material>();
            foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(m=>{if(m==null||Glows(m))return m;var a=In(room,m,false);if(!lit.Contains(a)){lit.Add(a);dark.Add(In(room,m,true));}return a;}).ToArray();looksOf.Add(new BoardroomSite.Room{name=room,stays=Stays.Contains(room),zones=zoneOf[room],things=rs,lit=lit.ToArray(),dark=dark.ToArray(),glows=glows[room].ToArray()});
        }
        var inside=rooms.Where(r=>r.Key!=Out).Select(r=>r.Value).ToArray();foreach(var r in new[]{dressing,solid}.Concat(arriving).Concat(leaving).Append(roof.transform).Append(sideGate).SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).Where(r=>r.GetComponent<TMP_Text>()==null&&!inside.Any(t=>r.transform.IsChildOf(t))))r.sharedMaterials=r.sharedMaterials.Select(m=>m==null||Glows(m)||m.name=="Wall core"||m.name=="Brown frame"?m:In(Out,m,true)).ToArray();
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;var moon=Group("Moon",world).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.transform.rotation=Quaternion.Euler(58,-34,0);moon.color=new Color(.90f,.94f,1);moon.intensity=1.0f;moon.shadows=LightShadows.Soft;moon.shadowStrength=.60f;{var u=moon.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??moon.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;moon.shadowBias=.35f;moon.shadowNormalBias=.35f;}RenderSettings.sun=moon;
        // The colour set for all levels, thin enough for the lamps to come through.
        var grey=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=grey;RenderSettings.fogDensity=.0022f;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.46f,.49f,.55f);RenderSettings.ambientEquatorColor=new Color(.38f,.39f,.42f);RenderSettings.ambientGroundColor=new Color(.16f,.15f,.16f);
        string path=Folder+"/Boardroom grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(.22f);c.contrast.Override(10);c.saturation.Override(6);c.colorFilter.Override(new Color(1,.985f,.96f));EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(0);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.050f,.075f,.135f);cam.farClipPlane=900;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
        // A moon and stars, far outside the fog.
        var sky=Group("Night sky",world);var luck=new System.Random(12);{var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<260;i++){float a=U(luck,0,360),up=U(luck,6,60),s=U(luck,.5f,1.5f);var d=Quaternion.Euler(-up,a,0)*Vector3.forward;var at=new Vector3(75,0,40)+d*620;var q=Quaternion.LookRotation(d);int k=v.Count;foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})v.Add(at+q*new Vector3(x*s,y*s,0));t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}var m=Halo("Stars",new Color(.80f,.88f,1,.85f));m.mainTexture=Texture2D.whiteTexture;var g=MeshObject("Stars",sky,SaveMesh("BoardroomStars",v,new[]{t}),m);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        {var d=Quaternion.Euler(-26,48,0)*Vector3.forward;var s=Sprite("Moon disc",sky,new Vector3(75,0,40)+d*600,46,Halo("Moon disc",new Color(.86f,.92f,1,1),1));s.rotation=Quaternion.LookRotation(d);}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        if(world==null)world=Named(World);if(roof==null){var q=All<BoardroomSite>().FirstOrDefault();roof=q?.roof;}var site=All<BoardroomSite>().FirstOrDefault();var glow=site?.glow;float thick=RenderSettings.fogDensity;if(roof!=null)roof.SetActive(true);Capture("look-front",new Vector3(40,7,-20),new Vector3(78,2.4f,20),false,0,52);if(roof!=null)roof.SetActive(false);Capture("after-reference-view",new Vector3(65,105,-62),new Vector3(65,0,34),false,0,50);RenderSettings.fogDensity=0;Capture("after-map",new Vector3(65,300,41),new Vector3(65,0,41),true,66);RenderSettings.fogDensity=thick;
        foreach(var (n,p) in new[]{("start",Start),("backyard",new Vector3(-2,0,40)),("kitchen",new Vector3(26,0,43)),("stores",new Vector3(36,0,57)),("index",IndexAt),("hatch",HatchAt),("veranda",new Vector3(49,0,46)),("south-veranda",new Vector3(80,0,37)),("secretary",new Vector3(112,0,51)),("director",DeskAt),("accounts",AccountsAt),("waiting",new Vector3(96,0,27)),("lobby",new Vector3(78,0,27)),("notes",NotesAt),("garden",new Vector3(32,0,13)),("cars",new Vector3(75,0,9)),("hedge",new Vector3(50,0,-14)),("gate",ExitAt)})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;if(glow!=null)glow.transform.position=p+new Vector3(0,4.6f,-1.2f);var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
    static void PoolLight(string room,float x,float z,float rx,float rz,Color c){var g=PoolAt(rooms[room],new Vector3(x,0,z),rx,rz,Additive("Light "+ColorUtility.ToHtmlStringRGBA(c),soft,c));glows[room].Add(g);}
    static GameObject Set(string room,string model,float x,float z,float w,float h,float d,float yaw=0,bool stops=true,float y=0)
    {
        var probe=Prop(model,rooms[room],Vector3.zero,0,1,false);var b=Bounds(probe).size;Object.DestroyImmediate(probe);bool turned=(b.x<b.z)!=(w<d)&&Mathf.Abs(b.x-b.z)>.12f*Mathf.Max(b.x,b.z);var g=Fit(model,rooms[room],new Vector3(x,y,z),turned?new Vector3(d,h,w):new Vector3(w,h,d),yaw+(turned?90:0),false);
        if(stops){bool side=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad))>.7f;Hard(model+" at "+x.ToString("F0")+","+z.ToString("F0"),new Vector3(x,(h<1.75f?1.2f:h)/2,z),side?new Vector3(d,h<1.75f?1.2f:h,w):new Vector3(w,h<1.75f?1.2f:h,d));}
        foreach(var r in g.GetComponentsInChildren<Renderer>())if(h<.8f)r.shadowCastingMode=ShadowCastingMode.Off;foreach(var l in g.GetComponentsInChildren<LODGroup>())Object.DestroyImmediate(l);return g;
    }
    static void Tall_(string room,string model,float x,float z,float w,float h,float d,float yaw=0){var g=Set(room,model,x,z,w,h,d,yaw);Veil(g);}
    static void Files(string room,float x0,float x1,float z,float h,Color board,int parts,int seed)
    {
        var luck=new System.Random(seed);var wood=Wet("Shelf "+ColorUtility.ToHtmlStringRGB(board),concretePic,.08f,board);var paper=new[]{Material("Files pale",new Color(.78f,.72f,.58f)),Material("Files sand",new Color(.66f,.55f,.38f)),Material("Files grey",new Color(.52f,.56f,.60f))};float each=(x1-x0)/parts;const float deep=1.5f;
        for(int i=0;i<parts;i++)
        {
            float cx=x0+(i+.5f)*each,w=each-.12f;var p=new Pile();p.Box(wood,0,h-.06f,0,w,.12f,deep);p.Box(wood,0,.12f,0,w,.24f,deep);p.Box(wood,0,h/2,0,w,h,.08f);int rows=4,cols=4;float row=(h-.3f)/rows;for(int c=0;c<=cols;c++)p.Box(wood,(c/(float)cols-.5f)*(w-.08f),h/2,0,.09f,h,deep);for(int r=1;r<rows;r++)p.Box(wood,0,.24f+r*row,0,w,.08f,deep);
            for(int r=0;r<rows;r++)for(int c=0;c<cols;c++)foreach(int s in new[]{-1,1}){int kind=luck.Next(5);if(kind==0)continue;float cw=w/cols-.14f,fx=((c+.5f)/cols-.5f)*(w-.08f),y=.24f+r*row;float fh=row*U(luck,.45f,.8f),fw=cw*U(luck,.35f,.95f);p.Box(paper[luck.Next(3)],fx+U(luck,-.5f,.5f)*(cw-fw),y+.04f+fh/2,s*.40f,fw,fh,.58f);}
            for(int k=luck.Next(3);k>0;k--)p.Box(paper[luck.Next(3)],U(luck,-w*.35f,w*.35f),h+.16f,U(luck,-.3f,.3f),U(luck,.5f,.9f),.32f,.6f,Quaternion.Euler(0,U(luck,-30,30),0));
            var root=Group("Shelf",rooms[room]);root.position=new Vector3(cx,0,z);var g=p.Make("Shelf "+room+" "+cx.ToString("F0")+" "+z.ToString("F0"),root);g.transform.localPosition=Vector3.zero;Occlude(root,new Bounds(Vector3.up*h/2,new Vector3(w,h,deep)),new[]{g.GetComponent<Renderer>()},null);
        }
        Hard("Shelves",new Vector3((x0+x1)/2,h/2,z),new Vector3(x1-x0,h,deep));
    }
    static void Pot(string room,float x,float z,int n,float h=3.4f){var g=Set(room,"Plant_0"+n,x,z,2.1f,h,2.1f,n*70,false);Round("Plant",x,z,.7f);Hard("Plant pot",new Vector3(x,.6f,z),new Vector3(1.3f,1.2f,1.3f));}
    static void Boxes(string room,float x,float z,int n,int seed){var l=new System.Random(seed);for(int i=0;i<n;i++){float a=i*2.4f,r=i==0?0:.95f;bool up=i==n-1&&n>2;float s=U(l,.95f,1.3f);Set(room,"Box_0"+(1+l.Next(3)),x+Mathf.Cos(a)*r*(up?.2f:1),z+Mathf.Sin(a)*r*(up?.2f:1),s,s*.8f,s,l.Next(90),false,up?1:0);}Hard("Boxes",new Vector3(x,.6f,z),new Vector3(2.4f,1.2f,2.4f));}
    static GameObject Plant(string name,Transform parent,float x,float z,float height,float ground=0)
    {
        var g=Prop(name,parent,new Vector3(x,0,z),dice.Next(360),1,false);foreach(var l in g.GetComponentsInChildren<LODGroup>()){var lods=l.GetLODs();for(int i=1;i<lods.Length;i++)foreach(var r in lods[i].renderers)if(r!=null&&!lods[0].renderers.Contains(r))r.enabled=false;Object.DestroyImmediate(l);}
        var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,ground-.08f-b.min.y,z-b.center.z);
        foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(q=>{bool wood=q!=null&&(q.name.ToLower().Contains("bark")||q.name.ToLower().Contains("trunk")||q.name.ToLower().Contains("wood"));var path=Folder+"/"+Safe("Plant "+(q==null?"green":q.name))+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=q==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(q);AssetDatabase.CreateAsset(m,path);}m.enableInstancing=true;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",(q!=null&&q.HasProperty("_BaseColor")?q.GetColor("_BaseColor"):Color.white)*(wood?new Color(.80f,.66f,.55f):new Color(.84f,.92f,.62f)));EditorUtility.SetDirty(m);return m;}).ToArray();r.shadowCastingMode=ShadowCastingMode.Off;}return g;
    }
}
