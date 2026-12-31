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

// The top floor: a lobby, an open office, a ring round a deep atrium with a bridge, and the rooms on the north and east side. X runs east and Z north, as in the brief.
public static partial class PanicReconstruction
{
    static readonly Vector3 Start=new Vector3(3,0,49),FileAt=new Vector3(64.6f,0,22.8f),PassAt=new Vector3(77.4f,0,76.4f),CustodyAt=new Vector3(112,0,60.5f),TablesAt=new Vector3(138,0,67),OrderAt=new Vector3(96,0,28),RosterAt=new Vector3(17,0,71.6f),ExitAt=new Vector3(153,0,18.5f),KeyAt=new Vector3(16.8f,0,16.8f),AlarmAt=new Vector3(115,0,19.5f),SendAt=new Vector3(77,0,81),MotorAt=new Vector3(147.6f,0,27.6f),MinutesAt=new Vector3(52.4f,0,75);
    const float Sight=11.5f;
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(24.6f,0,4),new Vector3(0,0,2.8f),0),(new Vector3(25.6f,0,64),new Vector3(0,0,2.8f),0),(new Vector3(75.6f,0,3.4f),new Vector3(0,0,2.8f),0),(new Vector3(147,0,43.4f),new Vector3(0,0,2.8f),0),(new Vector3(146.6f,0,32.6f),new Vector3(0,0,-2.8f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("lobby",new Vector3(22,0,52.6f)),("staff room",new Vector3(22,0,18)),("south desks",new Vector3(56,0,9.2f)),("office door",new Vector3(34,0,31)),("public record",FileAt),("bridge",new Vector3(66,0,47)),("north corridor",new Vector3(66,0,58)),("old files",new Vector3(17,0,66)),("meeting room",new Vector3(53,0,82)),("pass",PassAt),("east corridor",new Vector3(90,0,47)),("custody record",CustodyAt),("reading tables",TablesAt),("service corridor",new Vector3(126,0,38)),("print room",new Vector3(88,0,28)),("authorization",OrderAt),("old roster",RosterAt),("plant room",new Vector3(130,0,14)),("drawer key",KeyAt),("alarm cabinet",AlarmAt),("supervisor's computer",SendAt),("cradle motor",MotorAt),("meeting notes",MinutesAt),("cradle",ExitAt)};
    static float H(float x,float z)=>0;
    const string Lobby="lobby",Hall="hall",Office="office",Print="print",Boss="boss",Vault="vault",Staff="staff",Old="old files",Meet="meeting",Plant="plant",Out="outside";
    static readonly string[] Always={Staff,Old,Meet},Switched={Office,Vault,Boss,Print};
    static readonly Dictionary<string,Transform> rooms=new Dictionary<string,Transform>();static readonly Dictionary<string,List<GameObject>> glows=new Dictionary<string,List<GameObject>>();
    static readonly Dictionary<string,(float x0,float z0,float x1,float z1)[]> Areas=new Dictionary<string,(float,float,float,float)[]>{
        {Lobby,new[]{(0f,30f,28f,60f)}},{Hall,new[]{(28f,34f,94f,38f),(28f,56f,94f,60f),(28f,38f,46f,56f),(63f,38f,69f,56f),(86f,38f,94f,56f),(94f,34f,110f,40f),(110f,36f,150f,40f)}},{Office,new[]{(28f,0f,78f,34f)}},{Print,new[]{(78f,0f,110f,34f)}},{Boss,new[]{(60f,60f,92f,90f)}},{Vault,new[]{(94f,40f,150f,90f)}},{Staff,new[]{(0f,0f,28f,30f)}},{Old,new[]{(0f,60f,28f,90f)}},{Meet,new[]{(28f,60f,60f,90f)}},{Plant,new[]{(110f,0f,150f,36f)}}};
    static int Glass=>LayerMask.NameToLayer("Glass");

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        Require(Glass>0,"A layer for glass");RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();rooms.Clear();glows.Clear();own.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/PanicRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);foreach(var r in Areas.Keys.Append(Out)){rooms[r]=Group("Room / "+r,dressing);glows[r]=new List<GameObject>();}
            foreach(var step in new Action[]{Pictures,Floors,Walls,Atrium,Elevators,Doors,LobbyRoom,OfficeRoom,PrintRoom,BossRoom,VaultRoom,DarkRooms,PlantRoom,Corridors,Cradle,City,Rain,Ceilings,Switches,Decals,Hiding,Flatten,Paint,Lighting,Bake,Populate,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/PanicRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Performance Review Panic environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>g.name).ToArray();crew.AddRange(all.Take(Posts.Length));// The old level has fewer: the rest are copies of its own guards.
        for(int i=0;crew.Count<Posts.Length;i++){var more=Object.Instantiate(all[i%all.Length].gameObject,all[i%all.Length].transform.parent);more.name=all[i%all.Length].name+" / copy "+i;crew.Add(more.GetComponent<NPCController>());}Require(crew.Count==Posts.Length,Posts.Length+" guards, found "+crew.Count);
        foreach(var g in all.Except(crew))g.gameObject.SetActive(false);var home=crew[0].transform.parent;foreach(var g in crew)if(g.transform.parent!=home)g.transform.SetParent(home,true);var post=home;while(post!=null&&post.parent!=null)post=post.parent;
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||crew.Any(g=>g.transform==r)||keep.Contains(r.name)||Enumerable.Range(1,5).Any(i=>r.name.Contains("BodyHide - 0"+i))||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);foreach(var old in All<CustomScore>())old.gameObject.SetActive(false);
    }

    // ---- One mesh from many boxes, a list of triangles for each material
    sealed class Pile
    {
        public readonly List<Vector3> v=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly Dictionary<Material,List<int>> t=new Dictionary<Material,List<int>>();
        public List<int> Of(Material m){if(!t.TryGetValue(m,out var l))t[m]=l=new List<int>();return l;}
        public void Box(Material m,float x,float y,float z,float w,float h,float d,Quaternion? turn=null)
        {
            var c=new Vector3(x,y,z);var q=turn??Quaternion.identity;var l=Of(m);var s=new Vector3(w,h,d);foreach(var n in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){var a=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var b=Vector3.Cross(n,a);int k=v.Count;foreach(var (i,j) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){var p=Vector3.Scale(n+a*i+b*j,s*.5f);v.Add(c+q*p);uv.Add((Mathf.Abs(n.y)>.5f?new Vector2(c.x+p.x,c.z+p.z):new Vector2(Mathf.Abs(n.x)>.5f?c.z+p.z:c.x+p.x,c.y+p.y))/6);}l.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
        }
        // Seen from the side on which a, b, c, d run clockwise.
        public void Face(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 uv0,Vector2 size){var l=Of(m);int k=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{uv0,uv0+new Vector2(0,size.y),uv0+size,uv0+new Vector2(size.x,0)});l.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        public GameObject Make(string name,Transform parent,bool shadow=true){var ms=t.Keys.ToArray();var g=MeshObject(name,parent,SaveMesh("Panic "+name,v,ms.Select(m=>t[m]).ToArray(),uv),ms);if(!shadow)g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;}
    }
    static Texture2D carpet,tile,wood,concretePic,cityPic,soft;static float U(System.Random l,float a,float b)=>Mathf.Lerp(a,b,(float)l.NextDouble());
    static void Pictures()
    {
        // Carpet squares, large polished tiles, old boards, rough concrete, and one wall of windows for the whole city.
        carpet=Made("Carpet","3",512,false,(u,w)=>{int i=(int)(u*4),j=(int)(w*4);float turn=(i+j)%2==0?u:w,line=.9f+.1f*Mathf.Sin(turn*2*Mathf.PI*128),edge=Mathf.Min(Mathf.Repeat(u*4,1),Mathf.Repeat(w*4,1))<.012f?.8f:1;var c=Color.white*(.70f+.16f*Wave(u,w,7,31)+.10f*Rnd((int)(u*512),(int)(w*512),32)+.05f*Rnd(i,j,33))*line*edge;c.a=1;return c;});
        tile=Made("Polished tile","3",512,false,(u,w)=>{int i=(int)(u*2),j=(int)(w*2);float x=Mathf.Repeat(u*2,1),y=Mathf.Repeat(w*2,1),joint=Mathf.Min(Mathf.Min(x,1-x),Mathf.Min(y,1-y))<.006f?.62f:1,vein=Mathf.Clamp01(1-Mathf.Abs(Wave(u,w,6,41)-.5f)*26)*.10f;var c=Color.white*(.78f+.10f*Wave(u,w,9,42)+.05f*Rnd(i,j,43)+.04f*Wave(u,w,70,44)-vein)*joint;c.a=1;return c;});
        wood=Made("Dark boards","3",512,false,(u,w)=>{int row=(int)(w*8);float shift=Rnd(row,3,51),joint=Mathf.Repeat(w*8,1)<.03f||Mathf.Repeat(u*2+shift,1)<.006f?.55f:1;float grain=Wave(u,Mathf.Repeat(w*3+shift,1),60,52)*.12f+Mathf.Sin((w*90+Wave(u,w,5,53)*7)*2)*.05f;var c=Color.white*(.70f+.14f*Rnd(row,(int)(u*2+shift),54)+grain)*joint;c.a=1;return c;});
        concretePic=Mottled("Concrete texture",new Color(.60f,.60f,.60f),new Color(.86f,.86f,.85f),4,3);
        cityPic=Made("City windows","5",512,false,(u,w)=>{int i=(int)(u*16),j=(int)(w*16);float x=Mathf.Repeat(u*16,1),y=Mathf.Repeat(w*16,1);float luck=Rnd(i,j,61),row=Rnd(3,j,62);bool on=luck<(row>.82f?.62f:.24f)&&x>.18f&&x<.80f&&y>.24f&&y<.80f;Color c=new Color(.020f,.025f,.036f);if(on){float k=.55f+.45f*Rnd(i,j,63);c=(Rnd(i,j,64)<.58f?new Color(1,.74f,.42f):new Color(.72f,.86f,.95f))*k;}else if(x>.18f&&x<.80f&&y>.24f&&y<.80f)c=new Color(.035f,.045f,.062f);c.a=1;return c;});
        LightPictures();soft=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png");Painted("Soft glow",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),2.2f);});
    }

    // ---- Every room has materials of its own, so one switch can darken exactly one room
    static readonly Dictionary<(string,Material,bool),Material> own=new Dictionary<(string,Material,bool),Material>();
    static Material In(string room,Material m,bool dark)
    {
        if(own.TryGetValue((room,m,dark),out var known))return known;string path=Folder+"/"+Safe(m.name.Replace(" (Instance)","")+" @"+room+(dark?" dark":""))+".mat";var c=AssetDatabase.LoadAssetAtPath<Material>(path);if(c==null){c=new Material(m);AssetDatabase.CreateAsset(c,path);}else{c.shader=m.shader;c.CopyPropertiesFromMaterial(m);}
        if(dark){var night=Always.Contains(room)?new Color(.46f,.52f,.66f):new Color(.27f,.32f,.44f);foreach(var p in new[]{"_BaseColor","_Color"})if(c.HasProperty(p)){var q=m.GetColor(p);c.SetColor(p,new Color(q.r*night.r,q.g*night.g,q.b*night.b,q.a));}if(c.HasProperty("_Smoothness"))c.SetFloat("_Smoothness",0);if(c.HasProperty("_EmissionColor"))c.SetColor("_EmissionColor",m.GetColor("_EmissionColor")*.25f);}
        EditorUtility.SetDirty(c);return own[(room,m,dark)]=c;
    }
    static readonly Dictionary<string,(Renderer[] things,Material[] lit,Material[] dark)> looksOf=new Dictionary<string,(Renderer[],Material[],Material[])>();
    static void Paint()
    {
        looksOf.Clear();foreach(var room in Always.Concat(Switched))
        {
            bool night=Always.Contains(room);var rs=rooms[room].GetComponentsInChildren<Renderer>(true).Where(r=>r.GetComponent<TMP_Text>()==null&&!glows[room].Any(g=>r.transform.IsChildOf(g.transform))).ToArray();var lit=new List<Material>();var dark=new List<Material>();
            foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(m=>{if(m==null||m.shader.name.Contains("Unlit")||m.shader.name.StartsWith("Sprites"))return m;var a=In(room,m,night);if(!night&&!lit.Contains(a)){lit.Add(a);dark.Add(In(room,m,true));}return a;}).ToArray();looksOf[room]=(rs,lit.ToArray(),dark.ToArray());
        }
        foreach(var s in switches){var q=looksOf[s.room];s.things=q.things;s.lit=q.lit;s.dark=q.dark;s.glows=glows[s.room].ToArray();}
    }

    // ---- Floors
    static Material FloorOf(string room)=>room==Lobby?Wet("Lobby floor",tile,.35f,new Color(.47f,.43f,.36f)):room==Hall?Wet("Corridor floor",tile,.35f,new Color(.27f,.32f,.38f)):room==Office?Wet("Office carpet",carpet,.02f,new Color(.17f,.25f,.38f)):room==Print?Wet("Print room floor",concretePic,.10f,new Color(.38f,.41f,.43f)):room==Boss?Wet("Supervisor boards",wood,.22f,new Color(.47f,.30f,.21f)):room==Vault?Wet("Records floor",tile,.25f,new Color(.33f,.39f,.44f)):room==Staff?Wet("Staff floor",tile,.10f,new Color(.40f,.47f,.45f)):room==Old?Wet("Old files floor",wood,.05f,new Color(.44f,.43f,.36f)):room==Meet?Wet("Meeting carpet",carpet,.02f,new Color(.42f,.25f,.31f)):Wet("Plant floor",concretePic,.10f,new Color(.40f,.37f,.33f));
    static void Floors()
    {
        foreach(var a in Areas){var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();foreach(var r in a.Value)Quad(v,t,uv,r.x0,r.z0,r.x1,r.z1,.004f,a.Key==Hall||a.Key==Lobby||a.Key==Vault?8:a.Key==Boss||a.Key==Old?7:9);Shape("Floor "+a.Key,rooms[a.Key],v,t,FloorOf(a.Key),uv);}
        foreach(var (n,x0,z0,x1,z1) in new[]{("south",0f,0f,150f,38f),("north",0,56,150,90),("west",0,38,46,56),("bridge",63,38,69,56),("east",86,38,150,56),("cradle",150,12.8f,155,24.2f)})Hard("Ground / "+n,new Vector3((x0+x1)/2,-.5f,(z0+z1)/2),new Vector3(x1-x0,1,z1-z0));
    }

    // ---- Walls. a is the room to the south or west, b the one to the north or east.
    static Material WallOf(string room)=>Wet("Wall "+room,concretePic,.04f,room==Lobby?new Color(.66f,.60f,.49f):room==Boss?new Color(.50f,.36f,.27f):room==Meet?new Color(.50f,.36f,.41f):room==Plant?new Color(.50f,.45f,.38f):room==Old?new Color(.52f,.51f,.43f):room==Staff?new Color(.45f,.53f,.50f):new Color(.40f,.46f,.53f));
    static Material Core()=>Material("Wall core",new Color(.13f,.155f,.19f));static Material Frame()=>Material("Window frame",new Color(.07f,.085f,.105f));
    static Material Pane(){var m=Material("Glass pane",new Color(.42f,.62f,.74f,.13f),false,true);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_Smoothness",.2f);m.renderQueue=(int)RenderQueue.Transparent-5;return m;}
    static Material Strip()=>Glow("Corridor strip",new Color(.76f,.90f,1),1.7f);
    const float Tall=5.2f;static int wallCount;
    static void Wall(float x0,float z0,float x1,float z1,string a,string b,bool glass=false,bool window=false)
    {
        bool alongX=Mathf.Abs(x1-x0)>Mathf.Abs(z1-z0);float len=alongX?x1-x0:z1-z0;int n=Mathf.Max(1,Mathf.CeilToInt(len/13));float step=len/n;for(int i=0;i<n;i++)
        {
            float c0=(i+.5f)*step;var at=alongX?new Vector3(x0+c0,0,z0):new Vector3(x0,0,z0+c0);string name="Wall "+(++wallCount);void B(Pile p,Material m,float along,float y,float across,float l,float h,float d)=>p.Box(m,alongX?along:across,y,alongX?across:along,alongX?l:d,h,alongX?d:l);
            var root=Group((glass?"Glass / ":"Wall / ")+wallCount,dressing);root.position=at;var shell=new List<Renderer>();
            if(!glass)
            {
                var p=new Pile();B(p,Core(),0,Tall/2,0,step,Tall,.5f);var g=p.Make(name,root);g.transform.localPosition=Vector3.zero;shell.Add(g.GetComponent<Renderer>());foreach(var (room,s) in new[]{(a,-1),(b,1)}){if(room==null)continue;var q=new Pile();B(q,WallOf(room),0,Tall/2,s*.265f,step,Tall-.02f,.03f);B(q,Frame(),0,.16f,s*.29f,step,.32f,.04f);var f=q.Make(name+" "+room,rooms[room],false);f.transform.position=at;shell.Add(f.GetComponent<Renderer>());}
                Occlude(root,new Bounds(Vector3.up*Tall/2,alongX?new Vector3(step,Tall,.6f):new Vector3(.6f,Tall,step)),shell,null);
            }
            else
            {
                var p=new Pile();B(p,Frame(),0,.12f,0,step,.24f,.22f);B(p,Frame(),0,Tall-.1f,0,step,.2f,.2f);if(window)B(p,Frame(),0,.75f,0,step,.10f,.18f);int k=Mathf.Max(1,Mathf.RoundToInt(step/3.4f));for(int j=0;j<=k;j++)B(p,Frame(),(j/(float)k-.5f)*step,Tall/2,0,.12f,Tall,.16f);var g=p.Make(name,root,false);g.transform.localPosition=Vector3.zero;var q=new Pile();B(q,Pane(),0,Tall/2,0,step,Tall-.3f,.05f);var h=q.Make(name+" pane",root,false);h.transform.localPosition=Vector3.zero;
                if(a==Hall||b==Hall){var s=new Pile();B(s,Strip(),0,.06f,a==Hall?-.3f:.3f,step-.1f,.07f,.12f);var l=s.Make(name+" strip",root,false);l.transform.localPosition=Vector3.zero;}
            }
            var hard=Hard((glass?"Glass ":"Wall ")+wallCount,at+Vector3.up*3,alongX?new Vector3(step,6,.5f):new Vector3(.5f,6,step),0,walls);if(glass)hard.gameObject.layer=Glass;
        }
    }
    static void Gap(float x,float z,bool alongX,float wide){foreach(int s in new[]{-1,1})Box("Door post",dressing,new Vector3(alongX?x+s*wide/2:x,2.35f,alongX?z:z+s*wide/2),alongX?new Vector3(.26f,4.7f,.62f):new Vector3(.62f,4.7f,.26f),Frame());Box("Door head",dressing,new Vector3(x,4.7f,z),alongX?new Vector3(wide+.26f,.22f,.62f):new Vector3(.62f,.22f,wide+.26f),Frame()).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
    static void Walls()
    {
        wallCount=0;
        // The outside: windows everywhere except behind the elevators.
        Wall(0,0,28,0,null,Staff,true,true);Wall(28,0,78,0,null,Office,true,true);Wall(78,0,110,0,null,Print,true,true);Wall(110,0,150,0,null,Plant,true,true);Wall(0,90,28,90,Old,null,true,true);Wall(28,90,60,90,Meet,null,true,true);Wall(60,90,92,90,Boss,null,true,true);Wall(94,90,150,90,Vault,null,true,true);
        Wall(0,0,0,30,null,Staff,true,true);Wall(0,30,0,39,null,Lobby);Wall(0,43,0,47,null,Lobby);Wall(0,51,0,60,null,Lobby);Wall(0,60,0,90,null,Old,true,true);Wall(150,0,150,16.4f,Plant,null,true,true);Wall(150,20.6f,150,36,Plant,null,true,true);Wall(150,36,150,40,Hall,null);Wall(150,40,150,90,Vault,null,true,true);
        // Inside.
        Wall(0,60,20,60,Lobby,Old);Wall(24,60,28,60,Lobby,Old);Gap(22,60,true,4);Wall(0,30,20,30,Staff,Lobby);Wall(24,30,28,30,Staff,Lobby);Gap(22,30,true,4);
        Wall(28,34,28,44,Lobby,Hall,true);Wall(28,49,28,60,Lobby,Hall,true);Gap(28,46.5f,false,5);Wall(28,60,28,82,Old,Meet);Wall(28,86,28,90,Old,Meet);Gap(28,84,false,4);Wall(28,0,28,11.8f,Staff,Office);Wall(28,15.8f,28,34,Staff,Office);Gap(28,13.8f,false,4);
        Wall(28,60,42,60,Hall,Meet,true);Wall(46,60,60,60,Hall,Meet,true);Gap(44,60,true,4);Wall(60,60,78,60,Hall,Boss,true);Wall(82,60,92,60,Hall,Boss,true);Gap(80,60,true,4);Wall(92,60,94,60,Hall,null);
        Wall(60,60,60,65.8f,Meet,Boss);Wall(60,69.8f,60,90,Meet,Boss);Gap(60,67.8f,false,4);Wall(92,60,92,90,Boss,null);Wall(94,60,94,90,null,Vault);Box("Between the walls",dressing,new Vector3(93,Tall-.05f,75),new Vector3(1.6f,.1f,30),Core());
        Wall(94,40,94,48,Hall,Vault);Wall(94,52,94,60,Hall,Vault);Gap(94,50,false,4);Wall(94,40,138,40,Hall,Vault);Wall(142,40,150,40,Hall,Vault);Gap(140,40,true,4);
        Wall(28,34,32,34,Office,Hall,true);Wall(36,34,68,34,Office,Hall,true);Wall(72,34,78,34,Office,Hall,true);Gap(34,34,true,4);Gap(70,34,true,4);Wall(78,34,86,34,Print,Hall);Wall(90,34,110,34,Print,Hall);Gap(88,34,true,4);
        Wall(78,0,78,22.6f,Office,Print);Wall(78,26.6f,78,34,Office,Print);Gap(78,24.6f,false,4);Wall(110,0,110,8,Print,Plant);Wall(110,12,110,34,Print,Plant);Gap(110,10,false,4);Wall(110,34,110,36,Hall,Plant);Wall(110,36,150,36,Plant,Hall);
    }

    // ---- The deep hole, with the floors below
    static void Atrium()
    {
        var gold=Glow("Atrium edge",new Color(1,.80f,.46f),1.25f);var rail=Frame();foreach(var (x0,x1) in new[]{(46f,63f),(69f,86f)})
        {
            float z0=38,z1=56,cx=(x0+x1)/2,cz=47,w=x1-x0,d=z1-z0;var p=new Pile();var side=Material("Atrium wall",new Color(.045f,.055f,.075f));var warm=Glow("Atrium window warm",new Color(1,.76f,.46f),.85f);var cool=Glow("Atrium window cool",new Color(.70f,.86f,.96f),.75f);var luck=new System.Random((int)x0);
            foreach(var (sx,sz) in new[]{(-1,0),(1,0),(0,-1),(0,1)}){bool ax=sz!=0;float l=ax?w:d;p.Box(side,cx+sx*(w/2+.2f),-22.1f,cz+sz*(d/2+.2f),ax?l+.8f:.4f,44,ax?.4f:l+.8f);for(int f=0;f<7;f++){float y=-1-f*6;p.Box(f==0?rail:side,cx+sx*(w/2-.15f),y+.55f,cz+sz*(d/2-.15f),ax?l:.5f,.7f,ax?.5f:l);if(f>0){p.Box(gold,cx+sx*(w/2-.42f),y+.92f,cz+sz*(d/2-.42f),ax?l:.10f,.08f,ax?.10f:l);for(float q=-l/2+2;q<l/2-1;q+=2.6f)if(luck.Next(3)==0)p.Box(luck.Next(2)==0?warm:cool,cx+(ax?q:sx*(w/2-.02f)),y+3.2f,cz+(ax?sz*(d/2-.02f):q),ax?1.7f:.1f,1.4f,ax?.1f:1.7f);}}}
            p.Box(Material("Atrium bottom",new Color(.02f,.025f,.035f)),cx,-44,cz,w,.2f,d);p.Make("Atrium "+x0,dressing,false).transform.position=Vector3.zero;
            // A glass rail with a gold line on it. It is solid higher than anybody can climb, but nobody's eyes stop at it.
            var r=new Pile();var pane=new Pile();foreach(var (sx,sz) in new[]{(-1,0),(1,0),(0,-1),(0,1)}){bool ax=sz!=0;float l=ax?w:d;var at=new Vector3(cx+sx*w/2,0,cz+sz*d/2);r.Box(gold,at.x,1.62f,at.z,ax?l+.16f:.16f,.09f,ax?.16f:l+.16f);r.Box(rail,at.x,.08f,at.z,ax?l:.2f,.16f,ax?.2f:l);for(float q=-l/2;q<=l/2+.1f;q+=l/5)r.Box(rail,at.x+(ax?q:0),.8f,at.z+(ax?0:q),.1f,1.6f,.1f);pane.Box(Pane(),at.x,.85f,at.z,ax?l:.05f,1.4f,ax?.05f:l);var h=Hard("Atrium rail",at+Vector3.up*3,ax?new Vector3(l+.3f,6,.3f):new Vector3(.3f,6,l+.3f),0,walls);h.gameObject.layer=Glass;}
            r.Make("Rail "+x0,dressing,false);pane.Make("Rail glass "+x0,dressing,false);
        }
        var under=new Pile();under.Box(Core(),66,-.5f,47,6,.9f,18);under.Make("Bridge edge",dressing,false);
    }

    // ---- Two elevators; only the first ever opens
    static SlidingDoor lift;static readonly List<TMP_Text> floorNumbers=new List<TMP_Text>();static readonly List<GameObject> power=new List<GameObject>();static readonly List<Transform> fronts=new List<Transform>();
    static SlidingDoor Slider(string name,Vector3 at,float yaw,float wide,float high,Material m,Material line,bool stops)
    {
        var root=Group(name,world);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));var d=root.gameObject.AddComponent<SlidingDoor>();foreach(int s in new[]{-1,1}){var leaf=Group(s<0?"Left":"Right",root);leaf.localPosition=Vector3.zero;var b=Box("Panel",leaf,new Vector3(s*wide/4,high/2,0),new Vector3(wide/2-.03f,high,.16f),m);b.isStatic=false;var q=Box("Handle line",leaf,new Vector3(s*.16f,high/2,0),new Vector3(.06f,high*.7f,.20f),line);q.isStatic=false;if(s<0)d.left=leaf;else d.right=leaf;}
        d.slide=new Vector3(wide/2-.12f,0,0);root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;if(stops){var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*3;c.size=new Vector3(wide,6,.5f);d.block=c;var o=root.gameObject.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=Vector3.up;o.size=new Vector3(wide,2.4f,.6f);o.carving=true;o.carveOnlyStationary=false;o.enabled=false;d.carve=o;}return d;
    }
    static void Elevators()
    {
        floorNumbers.Clear();power.Clear();fronts.Clear();var gold=Wet("Elevator door",concretePic,.45f,new Color(.70f,.54f,.31f));var line=Material("Door seam",new Color(.20f,.15f,.09f));var inner=Wet("Elevator wall",concretePic,.30f,new Color(.74f,.74f,.71f));var amber=new Color(1,.72f,.36f);
        foreach(float z in new[]{49f,41f})
        {
            var p=new Pile();foreach(int s in new[]{-1,1}){p.Box(inner,-2.7f,2.6f,z+s*2.55f,5.0f,5.2f,.2f);p.Box(Frame(),-2.6f,1.5f,z+s*2.42f,4.6f,.12f,.08f);}p.Box(inner,-5.2f,2.6f,z,.2f,5.2f,5.2f);p.Box(Frame(),-5.05f,1.5f,z,.08f,.12f,4.6f);p.Box(Wet("Elevator floor",tile,.3f,new Color(.24f,.25f,.27f)),-2.6f,-.02f,z,5.2f,.06f,5.2f);p.Box(Core(),-2.7f,5.25f,z,5.4f,.12f,5.4f);p.Make("Elevator cab "+z,dressing,false);
            var panel=Glow("Elevator light",new Color(1,.97f,.90f),1.6f);var top=Box("Cab light",dressing,new Vector3(-2.6f,5.16f,z),new Vector3(2.8f,.05f,2.8f),panel);top.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;if(z==49)power.Add(top);
            // The doorway: posts, a head with the number, a plate with two buttons.
            foreach(int s in new[]{-1,1})Box("Elevator post",dressing,new Vector3(.12f,2.3f,z+s*2.12f),new Vector3(.62f,4.6f,.28f),gold);Box("Elevator head",dressing,new Vector3(.02f,4.85f,z),new Vector3(.60f,.72f,4.5f),Frame());
            var number=Words("44",dressing,new Vector3(.34f,4.85f,z),Quaternion.Euler(0,-90,0),new Vector2(2,.7f),5,new Color(1.6f,1.05f,.45f));power.Add(number.gameObject);if(z==49)floorNumbers.Add(number);
            Box("Button plate",dressing,new Vector3(.32f,1.9f,z-3),new Vector3(.08f,1.1f,.55f),Frame());foreach(float y in new[]{1.7f,2.1f})power.Add(Box("Button",dressing,new Vector3(.38f,y,z-3),new Vector3(.05f,.18f,.18f),Glow("Elevator button",amber,1.8f)));
            var hard=Hard("Elevator doorway",new Vector3(-.1f,3,z),new Vector3(.5f,6,4.2f),0,walls);var front=Group("Elevator front",world);front.position=new Vector3(1,0,z);fronts.Add(front);var door=Slider("Elevator doors "+z,new Vector3(-.12f,0,z),90,4,4.5f,gold,line,false);if(z==49)lift=door;
        }
        // Inside the first cab: a plate with the number that climbs.
        Box("Floor plate",dressing,new Vector3(-3.1f,2.75f,51.40f),new Vector3(1.7f,2.1f,.08f),Frame());var big=Words("38",dressing,new Vector3(-3.1f,3.35f,51.34f),Quaternion.identity,new Vector2(1.6f,.8f),7,new Color(1.7f,1.1f,.45f));floorNumbers.Add(big);power.Add(big.gameObject);
        for(int i=0;i<9;i++)Box("Floor button",dressing,new Vector3(-3.5f+i%3*.4f,2.65f-i/3*.34f,51.34f),new Vector3(.16f,.16f,.05f),i==4?Glow("Elevator button",amber,1.8f):Material("Button off",new Color(.03f,.035f,.045f)));
        PoolLight(Lobby,2.6f,49,3.4f,3.2f,new Color(1,.86f,.62f,.30f));
    }
    static SlidingDoor passDoor,insideDoor;static GameObject lockedLamp,openLamp;static Transform passSide,insideSide;
    static void Doors()
    {
        var steel=Wet("Records door",concretePic,.3f,new Color(.34f,.40f,.46f));passDoor=Slider("Door that needs the pass",new Vector3(94,0,50),90,4,4.6f,steel,Material("Red line",new Color(.42f,.08f,.06f)),true);insideDoor=Slider("Door that opens from inside",new Vector3(140,0,40),0,4,4.6f,steel,Material("Door seam",new Color(.20f,.15f,.09f)),true);
        passSide=Group("West door",world);passSide.position=new Vector3(94,0,50);insideSide=Group("South door",world);insideSide.position=new Vector3(140,0,40);
        Box("Pass reader",dressing,new Vector3(93.64f,1.9f,47.2f),new Vector3(.12f,.8f,.5f),Frame());lockedLamp=Lit("Red light",new Vector3(93.5f,3.9f,50),new Color(1,.12f,.08f),5);openLamp=Lit("Green light",new Vector3(93.5f,3.9f,50),new Color(.2f,1,.5f),4);openLamp.SetActive(false);
        Words("RESTRICTED RECORDS",dressing,new Vector3(93.70f,4.95f,50),Quaternion.Euler(0,90,0),new Vector2(6,.6f),2.6f,new Color(.95f,.60f,.52f));
    }
    static GameObject Lit(string name,Vector3 at,Color c,float halo){var g=Group(name,dressing);var b=Box("Lamp",g,at,new Vector3(.22f,.3f,.7f),Glow(name,c,2.4f));b.isStatic=false;c.a=.5f;Sprite("Glow",g,at+Vector3.left*.2f,halo,Halo(name+" halo",c)).rotation=Quaternion.Euler(55,0,0);var p=PoolAt(g,new Vector3(at.x-2,0,at.z),3,3,Additive(name+" on the floor",soft,new Color(c.r,c.g,c.b,.30f)));return g.gameObject;}
    static void PoolLight(string room,float x,float z,float rx,float rz,Color c){var g=PoolAt(rooms[room],new Vector3(x,0,z),rx,rz,Additive("Light "+ColorUtility.ToHtmlStringRGBA(c),soft,c));glows[room].Add(g);}
    // The white patches of the ceiling panels on a polished floor. The panels themselves are not there, because the camera looks in from above.
    static void Patch(string room,float x,float z,bool alongX=true,Color? c=null){var q=c??new Color(.90f,.96f,1,.85f);string n="Panel reflection "+ColorUtility.ToHtmlStringRGBA(q);var g=PoolAt(rooms[room],new Vector3(x,0,z),alongX?1.7f:.5f,alongX?.5f:1.7f,Additive(n,Painted("Panel reflection",64,64,(a,b)=>{float e=Mathf.Min(Mathf.Min(a,1-a),Mathf.Min(b,1-b));return Mathf.Pow(Mathf.Clamp01(e*5),1.4f);}),q));glows[room].Add(g);}

    // ---- Furniture. Low things stop feet but not eyes, exactly as they look.
    static GameObject Set(string room,string model,float x,float z,float w,float h,float d,float yaw=0,bool stops=true,float y=0)
    {
        var probe=Prop(model,rooms[room],Vector3.zero,0,1,false);var b=Bounds(probe).size;Object.DestroyImmediate(probe);bool turned=(b.x<b.z)!=(w<d)&&Mathf.Abs(b.x-b.z)>.12f*Mathf.Max(b.x,b.z);var g=Fit(model,rooms[room],new Vector3(x,y,z),turned?new Vector3(d,h,w):new Vector3(w,h,d),yaw+(turned?90:0),false);
        if(stops){bool side=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad))>.7f;Hard(model+" at "+x.ToString("F0")+","+z.ToString("F0"),new Vector3(x,(h<1.75f?1.2f:h)/2,z),side?new Vector3(d,h<1.75f?1.2f:h,w):new Vector3(w,h<1.75f?1.2f:h,d));}
        foreach(var r in g.GetComponentsInChildren<Renderer>())if(h<.8f)r.shadowCastingMode=ShadowCastingMode.Off;foreach(var l in g.GetComponentsInChildren<LODGroup>())Object.DestroyImmediate(l);return g;
    }
    static void Tall_(string room,string model,float x,float z,float w,float h,float d,float yaw=0){var g=Set(room,model,x,z,w,h,d,yaw);Veil(g);}
    // Shelves full of files: built from boards, because every one has to look filled from above.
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
    static readonly Color Warm=new Color(1,.86f,.62f,.24f),Cold=new Color(.62f,.80f,1,.20f),White=new Color(.90f,.96f,1,.32f);

    static void LobbyRoom()
    {
        Set(Lobby,"Sofa1_C1",7.9f,56.6f,5.2f,1.7f,2.3f,180);Set(Lobby,"Sofa1_C1",7.9f,33.6f,5.2f,1.7f,2.3f,0);foreach(var (x,z,n) in new[]{(2.4f,57.6f,1),(25.6f,57.6f,2),(2.4f,32.4f,2),(25.7f,32.4f,1)})Pot(Lobby,x,z,n);
        Set(Lobby,"SideTable1_C1",13,56.6f,1.8f,.9f,1.8f);Set(Lobby,"Reception_01",17,45,4.6f,1.9f,6.8f);Set(Lobby,"WorkChair1_C1",20.6f,45,1.5f,2.1f,1.5f,-90,false);Set(Lobby,"Pc1_C1",17.4f,44,1.2f,.9f,.6f,90,false,1.45f);
        foreach(var (x,z) in new[]{(9f,53f),(18f,53f),(9f,45f),(18f,37.6f),(9f,37f),(24,46)})Patch(Lobby,x,z,true,new Color(1,.90f,.70f,.85f));foreach(var (x,z) in new[]{(8f,51f),(20,52),(9,38),(20,38),(14,45)})PoolLight(Lobby,x,z,8,7,Warm);
        var name=Words("PERSONNEL RECORDS",dressing,new Vector3(14,3.7f,59.70f),Quaternion.identity,new Vector2(12,1),6,new Color(1.0f,.90f,.70f));
    }
    static void OfficeRoom()
    {
        var luck=new System.Random(6);int k=0;foreach(float z in new[]{28f,20.7f,13.4f,6f})foreach(float x in new[]{33.5f,39.5f,45.5f,51.5f})
        {
            Set(Office,"Desk1",x,z,4,1.4f,2.1f);Set(Office,"WorkChair2_C"+(1+luck.Next(3)),x+U(luck,-.4f,.4f),z-1.9f,1.5f,2,1.5f,180+U(luck,-40,40),false);Set(Office,k%3==0?"Laptop_01":"Pc2_C1",x+U(luck,-.4f,.4f),z+.25f,1.2f,.8f,.6f,180,false,1.42f);if(k%2==0)Set(Office,"LetterTray_01",x-1.4f,z,.6f,.35f,.8f,0,false,1.42f);if(k%3==1)Set(Office,"DeskOrganizer_01",x+1.5f,z-.2f,.4f,.4f,.4f,0,false,1.42f);
            if(k==1||k==7||k==8||k==14){var lamp=Set(Office,"DeskLamp_01",x+1.5f,z+.3f,.5f,.9f,.5f,0,false,1.42f);var bulb=Box("Desk lamp glow",rooms[Office],new Vector3(x+1.4f,2.2f,z+.2f),Vector3.one*.22f,Glow("Desk lamp",new Color(1,.86f,.62f),2.2f));glows[Office].Add(bulb);PoolLight(Office,x+1,z,2.4f,2,new Color(1,.76f,.46f,.5f));}k++;
        }
        int n=1;foreach(float z in new[]{25.9f,19.4f,13f,6.4f})Files(Office,57.8f,71.5f,z,3.8f,new Color(.47f,.31f,.24f),3,n++);
        foreach(var (x,z) in new[]{(37f,24.5f),(49,24.5f),(37,9.6f),(49,9.6f),(64,22.8f),(64,9.6f),(43,17),(75,16)})PoolLight(Office,x,z,8,6.4f,Cold);foreach(var (x,z) in new[]{(36.5f,24.4f),(48.5f,24.4f),(36.5f,9.8f),(48.5f,9.8f),(75,27),(75,12),(55,31.6f)})Patch(Office,x,z,true,new Color(.76f,.89f,1,.42f));
        Set(Office,"Bin_01",30.2f,8,.9f,1.1f,.9f);Set(Office,"Bin_01",55.6f,28.6f,.9f,1.1f,.9f);Pot(Office,76,31.8f,3,2.6f);Boxes(Office,30.6f,3,3,4);
        // The binder that matters lies half out of its shelf, under a little more light.
        Box("Rook’s file",rooms[Office],new Vector3(64.6f,1.75f,20.35f),new Vector3(.9f,.16f,1.2f),Material("File red",new Color(.62f,.17f,.12f)),false,12);PoolLight(Office,64.6f,22.4f,2.6f,1.9f,White);
    }
    static void PrintRoom()
    {
        foreach(float x in new[]{82f,96,101})Copier(Print,x,31.4f);foreach(float z in new[]{18.3f,11.7f})Files(Print,86,100.6f,z,3.8f,new Color(.17f,.20f,.24f),3,(int)z);
        Boxes(Print,107,31,3,1);Boxes(Print,107.4f,27,2,2);Boxes(Print,82,7,3,3);Boxes(Print,81,3,2,4);Boxes(Print,105.4f,6.6f,3,5);Boxes(Print,107,2.8f,2,6);Set(Print,"Bin_02",92.6f,31.6f,1.2f,1.3f,1.2f);Set(Print,"Doc_05",96.3f,29.9f,.8f,.05f,1,20,false,.02f);
        PoolLight(Print,90,24,9,7,White);PoolLight(Print,94,15,9,3,Cold);PoolLight(Print,104,16,5,10,Cold);PoolLight(Print,84,14,4,9,Cold);Patch(Print,89,24);Patch(Print,103,22);PoolLight(Print,96,28.6f,2.4f,1.8f,White);
        Box("Signed order",rooms[Print],new Vector3(96,1.98f,30.2f),new Vector3(.7f,.03f,.9f),Material("Paper",new Color(.90f,.87f,.78f)),false,6);
    }
    static void Copier(string room,float x,float z)
    {
        var p=new Pile();var white=Material("Copier white",new Color(.74f,.77f,.80f));var grey=Material("Copier grey",new Color(.22f,.25f,.29f));p.Box(white,0,.95f,0,1.9f,1.9f,1.6f);for(int i=0;i<3;i++)p.Box(grey,0,.35f+i*.36f,-.81f,1.7f,.04f,.03f);p.Box(grey,0,1.55f,-.55f,1.5f,.34f,.6f);p.Box(white,.1f,2.45f,.2f,1.7f,.5f,1.1f);p.Box(grey,.1f,2.72f,.2f,1.5f,.08f,1);p.Box(white,-.3f,1.9f,-1.0f,1.1f,.08f,.7f);p.Box(grey,.75f,2.55f,-.45f,.5f,.10f,.4f);var g=p.Make("Copier "+x,rooms[room]);g.transform.position=new Vector3(x,0,z);var s=Box("Copier screen",rooms[room],new Vector3(x+.75f,2.62f,z-.45f),new Vector3(.36f,.03f,.26f),Glow("Screen",new Color(.45f,.80f,1),1.3f));glows[room].Add(s);Hard("Copier",new Vector3(x,1.3f,z),new Vector3(2,2.6f,1.7f));
    }
    static void BossRoom()
    {
        Set(Boss,"CornerDesk1_C1",81,80,4.6f,1.45f,4.2f,180);Set(Boss,"WorkChair3_C1",82.6f,83.4f,1.7f,2.3f,1.7f,200,false);Set(Boss,"Sofa2_C1",68,64.6f,6.2f,1.7f,2.5f,0);Tall_(Boss,"Cabinet1_C1",61.4f,82,1.6f,3.2f,3.4f);Tall_(Boss,"Cabinet1_C1",61.4f,76,1.6f,3.2f,3.4f);Pot(Boss,63,87.2f,4,3.8f);
        var safe=new Pile();safe.Box(Material("Safe",new Color(.17f,.19f,.22f)),0,1,0,1.7f,2,1.6f);safe.Box(Material("Safe handle",new Color(.60f,.56f,.45f)),0,1.1f,-.84f,.5f,.10f,.08f);var sg=safe.Make("Safe",rooms[Boss]);sg.transform.position=new Vector3(90.2f,0,87);Hard("Safe",new Vector3(90.2f,1,87),new Vector3(1.7f,2,1.6f));
        Set(Boss,"Pc1_C2",80.4f,80.8f,1.5f,1,.6f,200,false,1.45f);Set(Boss,"DeskLamp_02",79.2f,81.2f,.5f,.9f,.5f,0,false,1.45f);Box("The pass",rooms[Boss],new Vector3(79.2f,1.50f,78.6f),new Vector3(.75f,.05f,.5f),Glow("Pass card",new Color(.35f,.90f,.62f),1.1f),false,24);
        foreach(var (x,z) in new[]{(67f,82f),(74,68),(86,70),(79,78)})PoolLight(Boss,x,z,7,6,new Color(1,.70f,.42f,.30f));Patch(Boss,68,82,true,new Color(1,.86f,.66f,.6f));Patch(Boss,74,68,true,new Color(1,.86f,.66f,.6f));PoolLight(Boss,78,77.4f,2.6f,2,new Color(1,.86f,.6f,.5f));
        var rug=Slab("Rug",64,70,75,79,.02f,9,Wet("Rug",carpet,.02f,new Color(.40f,.17f,.13f)));rug.transform.SetParent(rooms[Boss],true);
    }
    static void VaultRoom()
    {
        int n=20;foreach(float z in new[]{85.7f,78.8f,71.6f,64.8f,57.7f,50.7f})for(int c=0;c<4;c++){float x=new[]{102.5f,108.6f,114.5f,120.4f}[c];Files(Vault,x-2.7f,x+2.7f,z,3.9f,new Color(.23f,.28f,.34f),1,n++);}
        foreach(float z in new[]{70f,64f}){Set(Vault,"Desk2_C1",138,z,4.2f,1.45f,2.2f,z>67?180:0);Set(Vault,"Chair_01",138+(z>67?1:-1),z+(z>67?2.2f:-2.2f),1.4f,2,1.4f,z>67?180:0,false);}foreach(float x in new[]{130f,134.4f,138.8f})Tall_(Vault,"Storage1_C1",x,88.2f,2.6f,2.6f,1.5f,180);
        var safe=Object.Instantiate(rooms[Boss].Find("Safe").gameObject,rooms[Vault]);safe.name="Safe, second";safe.transform.position=new Vector3(147.6f,0,84.5f);Hard("Safe",new Vector3(147.6f,1,84.5f),new Vector3(1.7f,2,1.6f));
        foreach(var (x,z) in new[]{(98f,54f),(98,82),(105,75),(118,75),(105,61),(118,61),(128,50),(128,84),(142,82),(144,50),(110,45)})PoolLight(Vault,x,z,7.5f,6,Cold);foreach(var (x,z) in new[]{(105f,81f),(118,81),(105,68),(118,68),(105,54),(118,54),(138,84),(130,60),(144,56)})Patch(Vault,x,z,true,new Color(.80f,.91f,1,.55f));PoolLight(Vault,138,67,6,5.4f,White);
        Box("Custody record",rooms[Vault],new Vector3(112,1.95f,58.6f),new Vector3(.9f,.14f,1.1f),Material("File blue",new Color(.30f,.48f,.62f)),false,-14);PoolLight(Vault,112,60.4f,2.4f,1.7f,White);
    }
    static void DarkRooms()
    {
        // Staff room.
        foreach(float x in new[]{10f,13.9f}){var p=new Pile();p.Box(Material("Vending body",new Color(.10f,.12f,.16f)),0,2,0,3.2f,4,2.2f);var g=p.Make("Vending "+x,rooms[Staff]);g.transform.position=new Vector3(x,0,28.4f);Occlude(g.transform,new Bounds(Vector3.up*2,new Vector3(3.2f,4,2.2f)),new[]{g.GetComponent<Renderer>()},null);Box("Vending screen",rooms[Staff],new Vector3(x-.3f,2.5f,27.26f),new Vector3(2.0f,2.1f,.06f),Glow("Vending screen",new Color(.18f,.62f,.95f),1.25f));Hard("Vending",new Vector3(x,2,28.4f),new Vector3(3.2f,4,2.2f));}
        PoolAt(rooms[Staff],new Vector3(12,0,24.6f),5.4f,3.6f,Additive("Vending light",soft,new Color(.22f,.62f,1,.34f)));Set(Staff,"Sofa3_C1",3,14,2.4f,1.7f,5.4f,90);Set(Staff,"Table_01",14,14,3.6f,1.4f,3.6f);foreach(var (x,z,a) in new[]{(14f,17f,180f),(14,11,0),(11,14,90),(17,14,-90)})Set(Staff,"Chair_02",x,z,1.4f,2,1.4f,a,false);Set(Staff,"Bin_03",26,27.6f,1,1.3f,1);Pot(Staff,2.6f,2.8f,5,2.8f);Set(Staff,"Kitchen_01",13,1.6f,6,1.6f,1.7f,0);
        // Old files.
        foreach(float x in new[]{4f,8.7f,13.7f,18.5f})Files(Old,x-2.2f,x+2.2f,88,3.7f,new Color(.40f,.36f,.27f),1,(int)(x*3));Set(Old,"Desk3_C1",13,72,4,1.4f,2.2f);Set(Old,"Chair_01",13,69.8f,1.4f,2,1.4f,0,false);Box("Old roster",rooms[Old],new Vector3(14.6f,1.46f,72),new Vector3(.8f,.04f,1),Material("Old paper",new Color(.88f,.80f,.55f)),false,10);Boxes(Old,3,80,3,7);Boxes(Old,2.6f,66,2,8);Boxes(Old,24.6f,79,3,9);Boxes(Old,9,81.6f,2,10);
        PoolAt(rooms[Old],new Vector3(16.4f,0,71.4f),2.8f,2.2f,Additive("Roster light",soft,new Color(1,.86f,.56f,.22f)));
        // Meeting room.
        {var t=Set(Meet,"ConferenceTable_01",44,75,9.2f,1.45f,4.2f);var top=Wet("Meeting table",wood,.2f,new Color(.72f,.54f,.38f));foreach(var r in t.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>top).ToArray();}PoolAt(rooms[Meet],new Vector3(50,0,83),9,5,Additive("City light",soft,new Color(.60f,.74f,1,.16f)));PoolAt(rooms[Meet],new Vector3(38,0,84),7,4.4f,Additive("City light",soft,new Color(.60f,.74f,1,.16f)));foreach(float x in new[]{38f,42,46,50})foreach(int s in new[]{-1,1})Set(Meet,"WorkChair3_C2",x,75+s*3.5f,1.6f,2.2f,1.6f,s>0?180:0,false);foreach(int s in new[]{-1,1})Hard("Meeting chairs",new Vector3(44,.6f,75+s*3.3f),new Vector3(13.4f,1.2f,1.2f));
        Box("Dead screen",rooms[Meet],new Vector3(28.36f,2.7f,74),new Vector3(.12f,1.9f,4.4f),Material("Screen dark",new Color(.03f,.035f,.045f)));Pot(Meet,57.6f,87.4f,3,3);Pot(Meet,30.4f,62.4f,2,3);
    }
    static void PlantRoom()
    {
        foreach(float x in new[]{114f,118.6f,123.2f})Tall_(Plant,"Storage2_C1",x,34.6f,3,2.9f,1.6f,180);Set(Plant,"Desk3_C2",116,24,2.2f,1.4f,4,90);Set(Plant,"Chair_01",118.4f,24,1.4f,2,1.4f,-90,false);
        {var p=new Pile();p.Box(Material("Switch cabinet",new Color(.16f,.19f,.23f)),0,2,0,2.6f,4,5.4f);p.Box(Glow("Cabinet lamp",new Color(.35f,1,.55f),1.6f),1.33f,3,1.4f,.05f,.14f,.14f);p.Box(Glow("Cabinet lamp red",new Color(1,.25f,.18f),1.6f),1.33f,3,.9f,.05f,.14f,.14f);var g=p.Make("Switch cabinet",rooms[Plant]);g.transform.position=new Vector3(111.7f,0,19.5f);Hard("Switch cabinet",new Vector3(111.7f,2,19.5f),new Vector3(2.6f,4,5.4f));Occlude(g.transform,new Bounds(Vector3.up*2,new Vector3(2.6f,4,5.4f)),new[]{g.GetComponent<Renderer>()},null);}
        foreach(float x in new[]{118f,126,134}){var p=new Pile();var m=Material("Air machine",new Color(.34f,.41f,.47f));p.Box(m,0,1.45f,0,5.2f,2.9f,4);p.Box(Frame(),0,1.4f,2.02f,3.6f,1.6f,.05f);for(int i=0;i<6;i++)p.Box(m,0,.75f+i*.26f,2.06f,3.5f,.06f,.05f);p.Box(Steel(),0,3.1f,0,2.2f,.4f,2.2f);for(int i=0;i<4;i++)p.Box(Frame(),0,3.32f,0,.2f,.05f,1.9f,Quaternion.Euler(0,i*45,0));var g=p.Make("Air machine "+x,rooms[Plant]);g.transform.position=new Vector3(x,0,5);Hard("Air machine",new Vector3(x,1.6f,5),new Vector3(5.2f,3.2f,4));Occlude(g.transform,new Bounds(Vector3.up*1.7f,new Vector3(5.2f,3.4f,4)),new[]{g.GetComponent<Renderer>()},null);}
        {var p=new Pile();var pipe=Steel();foreach(float z in new[]{31.2f,31.9f})p.Box(pipe,137,.35f,z,8,.3f,.3f);p.Make("Pipes",rooms[Plant]);}Boxes(Plant,134.4f,28,3,11);Boxes(Plant,139,28.4f,2,12);Boxes(Plant,133.6f,24.4f,1,13);Set(Plant,"FireExtinguisher_01",148.8f,24,.6f,1.3f,.6f,0,false);
        foreach(var (x,z) in new[]{(122f,16f),(138,14)}){PoolLight(Plant,x,z,8,7,new Color(1,.70f,.36f,.42f));PoolLight(Plant,x,z,3,2.6f,new Color(1,.80f,.5f,.4f));}PoolLight(Plant,146,18.5f,5,5,new Color(1,.74f,.42f,.32f));PoolLight(Plant,122,28,7,5,new Color(1,.70f,.36f,.2f));
        Words("EXIT",dressing,new Vector3(149.62f,4.9f,18.5f),Quaternion.Euler(0,90,0),new Vector2(3,.6f),3.4f,new Color(.45f,1.5f,.75f));
    }
    static void Corridors()
    {
        foreach(var (x,z,n) in new[]{(30f,57.6f,1),(30,36.2f,2),(75.9f,36,1),(92.4f,36.2f,2)})Pot(Hall,x,z,n,3.3f);Set(Hall,"CleaningCart_01",147.4f,38,1.4f,2,2.4f,0,false);Hard("Cleaner’s cart",new Vector3(147.6f,.6f,38),new Vector3(1.6f,1.2f,2.6f));Set(Hall,"Caution_01",131,37,.9f,1.2f,.7f,20,false);
        foreach(float x in new[]{33f,44,56,68,80,91}){Patch(Hall,x,58.4f);Patch(Hall,x,36.2f);}foreach(float x in new[]{98f,108,118,128,138})Patch(Hall,x,38);foreach(float z in new[]{42f,48,54}){Patch(Hall,42,z,false);Patch(Hall,90,z,false);}Patch(Hall,66,43,false);Patch(Hall,66,51,false);
        foreach(var (x,z,a,b) in new[]{(37f,47f,8f,11f),(54,58,12,3.4f),(78,58,12,3.4f),(54,36,12,3),(74,36,10,3),(90,47,5,11),(66,47,4,9),(104,37,9,3.4f),(122,38,10,2.6f),(140,38,9,2.6f)})PoolLight(Hall,x,z,a,b,Cold);
        foreach(var (x,z) in new[]{(36.6f,57.4f),(36.6f,37)})Set(Hall,"SideTable2_C1",x,z,1.6f,.9f,1.6f);
    }

    // ---- The way out: the window cleaners' cradle
    static Transform cradle;
    static void Cradle()
    {
        cradle=Group("Window cleaners’ cradle",world);cradle.position=Vector3.zero;var yellow=Material("Cradle yellow",new Color(.80f,.62f,.08f));var plate=Wet("Cradle floor",concretePic,.2f,new Color(.42f,.48f,.55f));var p=new Pile();p.Box(plate,152.6f,-.06f,18.5f,4.4f,.16f,11);foreach(float y in new[]{.9f,1.7f}){p.Box(yellow,154.7f,y,18.5f,.12f,.12f,11);foreach(int s in new[]{-1,1})p.Box(yellow,152.6f,y,18.5f+s*5.45f,4.4f,.12f,.12f);foreach(int s in new[]{-1,1})p.Box(yellow,150.6f,y,18.5f+s*3.9f,.12f,.12f,3.1f);}for(int i=0;i<=5;i++)p.Box(yellow,154.7f,.85f,13.05f+i*2.18f,.14f,1.8f,.14f);foreach(int s in new[]{-1,1}){p.Box(yellow,152.6f,.35f,18.5f+s*5.45f,4.4f,.8f,.16f);p.Box(yellow,150.6f,.85f,18.5f+s*2.35f,.14f,1.8f,.14f);p.Box(yellow,152.6f,1.2f,18.5f+s*4.9f,1.0f,1.6f,.8f);p.Box(Frame(),152.6f,30,18.5f+s*5.2f,.08f,58,.08f);}var g=p.Make("Cradle",cradle);foreach(var t in cradle.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
        Hard("Cradle rail",new Vector3(155,2,18.5f),new Vector3(.4f,4,12),0,walls);foreach(int s in new[]{-1,1})Hard("Cradle end",new Vector3(152.7f,2,18.5f+s*5.6f),new Vector3(4.6f,4,.4f),0,walls);Box("Open window, sill",dressing,new Vector3(150,.03f,18.5f),new Vector3(.7f,.06f,4.2f),Frame());foreach(int s in new[]{-1,1})Box("Open window, post",dressing,new Vector3(150,2.6f,18.5f+s*2.1f),new Vector3(.3f,5.2f,.2f),Material("Post yellow",new Color(.80f,.62f,.08f)));
        PoolAt(world,new Vector3(152.6f,0,18.5f),4,5,Additive("Cradle light",soft,new Color(1,.80f,.42f,.24f)));
    }

    // ---- The city: flat blocks, one picture, no colliders and no shadows
    static void City()
    {
        var m=Material("City",Color.white,true);m.SetTexture("_BaseMap",cityPic);m.SetColor("_BaseColor",new Color(1.15f,1.1f,1.05f));var roof=Material("City roof",new Color(.028f,.035f,.05f),true);var p=new Pile();var luck=new System.Random(44);const float ground=-150,cell=54;
        void Tower(float x,float z,float w,float d,float top,bool own){float s=U(luck,.85f,1.25f);void F(Vector3 a,Vector3 b,float len){var o=new Vector2(luck.Next(16),luck.Next(16))/16f;p.Face(m,a+Vector3.up*ground,a+Vector3.up*top,b+Vector3.up*top,b+Vector3.up*ground,o,new Vector2(len,top-ground)/cell*s);}Vector3 q00=new Vector3(x-w/2,0,z-d/2),q10=new Vector3(x+w/2,0,z-d/2),q11=new Vector3(x+w/2,0,z+d/2),q01=new Vector3(x-w/2,0,z+d/2);F(q00,q10,w);F(q10,q11,d);F(q11,q01,w);F(q01,q00,d);if(!own){p.Box(roof,x,top-.4f,z,w,.9f,d);p.Box(roof,x+w*.15f,top+1.6f,z-d*.1f,w*.4f,3.4f,d*.35f);}}
        Tower(75,45,150.4f,90.4f,-.35f,true);
        for(int gx=-4;gx<=6;gx++)for(int gz=-4;gz<=6;gz++){float x=-20+gx*46+U(luck,-6,6),z=-8+gz*46+U(luck,-6,6),w=U(luck,24,34),d=U(luck,24,34);if(x+w/2>-28&&x-w/2<180&&z+d/2>-26&&z-d/2<116)continue;float away=Mathf.Max(Mathf.Max(-x,x-150),Mathf.Max(-z,z-90));Tower(x,z,w,d,U(luck,-58,-6)+Mathf.Clamp(away-34,0,80)*U(luck,.1f,.75f),false);}
        var g=p.Make("City",dressing,false);g.GetComponent<Renderer>().receiveShadows=false;
        // The streets, far below.
        var s0=new Pile();var street=Glow("Street light",new Color(1,.52f,.16f),.9f);var dark=Material("Far below",new Color(.012f,.015f,.024f),true);s0.Box(dark,75,ground-1,45,900,1,900);foreach(float x in new[]{-32f,164,-80,212})s0.Box(street,x,ground,45,3,.3f,700);foreach(float z in new[]{-32f,122,-80,170})s0.Box(street,75,ground,z,700,.3f,3);var h=s0.Make("Streets below",dressing,false);h.GetComponent<Renderer>().receiveShadows=false;
    }
    static void Rain()
    {
        var m=Water("Rain drop",Painted("Rain drop",8,64,(x,y)=>Mathf.Clamp01(1-Mathf.Abs(x-.5f)*2.4f)*Mathf.Sin(y*Mathf.PI)*.8f));
        foreach(var (n,x,z,w,d,rate) in new[]{("east",163f,45f,24f,96f,520f),("north",75,103,150,24,520),("south",75,-13,150,24,420),("west",-14,45,18,96,220)})
        {
            var p=Drops("Rain / "+n,world,m,1200,new Color(.66f,.78f,.92f,.34f),1);p.transform.position=new Vector3(x,16,z);p.transform.rotation=Quaternion.Euler(90,0,0);var main=p.main;main.startLifetime=1.15f;main.startSpeed=30;main.startSize=new ParticleSystem.MinMaxCurve(.035f,.06f);main.simulationSpace=ParticleSystemSimulationSpace.Local;main.prewarm=true;var e=p.emission;e.enabled=true;e.rateOverTime=rate;var s=p.shape;s.enabled=true;s.shapeType=ParticleSystemShapeType.Box;s.scale=new Vector3(w,d,.1f);var size=p.sizeOverLifetime;size.enabled=false;var r=p.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.045f;r.lengthScale=1;
        }
    }
    // Shown in cutscenes 2 to 6 only.
    static GameObject ceilings;
    static void Ceilings()
    {
        var root=Group("Ceilings / only in cutscenes",world);var p=new Pile();var slab=Material("Ceiling",new Color(.20f,.21f,.23f));var line=Material("Ceiling line",new Color(.13f,.14f,.16f));// The lobby is two floors high: a leap in front of the elevator needs the room.
        float Up(string room)=>room==Lobby?3.6f:0;foreach(var a in Areas)foreach(var r in a.Value)p.Box(slab,(r.x0+r.x1)/2,Tall+.32f+Up(a.Key),(r.z0+r.z1)/2,r.x1-r.x0,.1f,r.z1-r.z0);{var r=Areas[Lobby][0];var band=Material("Lobby upper wall",new Color(.30f,.28f,.24f));float y=Tall+1.95f,h=3.7f;foreach(float z in new[]{r.z0,r.z1})p.Box(band,(r.x0+r.x1)/2,y,z,r.x1-r.x0,h,.3f);foreach(float x in new[]{r.x0,r.x1})p.Box(band,x,y,(r.z0+r.z1)/2,.3f,h,r.z1-r.z0);}
        foreach(var (room,r) in new[]{Lobby,Office,Print,Vault}.Select(q=>(q,Areas[q][0]))){float up=Up(room);for(float x=r.x0+4;x<r.x1;x+=4)p.Box(line,x,Tall+.26f+up,(r.z0+r.z1)/2,.05f,.04f,r.z1-r.z0);for(float z=r.z0+4;z<r.z1;z+=4)p.Box(line,(r.x0+r.x1)/2,Tall+.26f+up,z,r.x1-r.x0,.04f,.05f);}
        var panel=Glow("Ceiling panel",new Color(.93f,.97f,1),1.5f);var warm=Glow("Ceiling panel warm",new Color(1,.95f,.84f),1.5f);foreach(var (room,m) in new[]{(Lobby,warm),(Office,panel),(Print,panel),(Vault,panel)}){var r=Areas[room][0];for(float x=r.x0+6;x<r.x1-2;x+=8)for(float z=r.z0+6;z<r.z1-2;z+=8)p.Box(m,x,Tall+.25f+Up(room),z,2.6f,.05f,1.1f);}
        p.Make("Ceilings",root,false);ceilings=root.gameObject;ceilings.SetActive(false);
    }

    // ---- Light switches
    static readonly List<RoomLightSwitch> switches=new List<RoomLightSwitch>();static readonly List<LightZone> zones=new List<LightZone>();
    static void Switches()
    {
        switches.Clear();zones.Clear();var on=Glow("Switch lamp",new Color(.35f,1,.62f),2);var off=Glow("Switch lamp off",new Color(1,.45f,.20f),1.1f);LightZone Zone1(string name,float x0,float z0,float x1,float z1){var z=BoxZone(name,new Vector3((x0+x1)/2,0,(z0+z1)/2),new Vector2(x1-x0,z1-z0),0);zones.Add(z);return z;}
        foreach(var r in Areas[Lobby].Concat(Areas[Hall]).Concat(Areas[Plant]))Zone1("always "+r.x0+" "+r.z0,r.x0,r.z0,r.x1,r.z1);
        foreach(var (room,x,z,wx,wz,yaw) in new[]{(Office,29.4f,31f,28.38f,31f,90f),(Vault,95.6f,46.6f,94.38f,46.6f,90),(Boss,90.4f,62.6f,91.62f,62.6f,-90),(Print,91.6f,32.4f,91.6f,33.62f,180)})
        {
            var a=Areas[room][0];var root=Group("Light switch / "+room,world);root.position=new Vector3(x,0,z);var s=root.gameObject.AddComponent<RoomLightSwitch>();s.room=room;s.about=14;s.looksFor=2.4f;s.at=root;s.zone=Zone1(room,a.x0,a.z0,a.x1,a.z1);var plate=Group("Plate",root);plate.SetPositionAndRotation(new Vector3(wx,2,wz),Quaternion.Euler(0,yaw,0));Box("Plate",plate,Vector3.zero,new Vector3(.95f,1.15f,.14f),Material("Switch plate",new Color(.72f,.76f,.79f)));var lamp=Box("Lamp",plate,new Vector3(0,.28f,.09f),new Vector3(.34f,.22f,.05f),on);Box("Rocker",plate,new Vector3(0,-.18f,.10f),new Vector3(.40f,.42f,.08f),Material("Switch rocker",new Color(.48f,.52f,.56f)));s.lamp=lamp.GetComponent<Renderer>();s.lampOn=on;s.lampOff=off;
            PoolAt(world,new Vector3(x,0,z),1.5f,1.5f,Additive("Switch light",soft,new Color(.35f,1,.62f,.26f)));switches.Add(s);
        }
    }
    static void Beam(List<Vector3> fv,List<int> ft,Vector3 a,Vector3 b,float w){var d=(b-a).normalized;var s=Vector3.Cross(Mathf.Abs(d.y)>.95f?Vector3.forward:Vector3.up,d).normalized*w/2;var u=Vector3.Cross(d,s).normalized*w/2;var q=new[]{a-s-u,a-s+u,a+s+u,a+s-u,b-s-u,b-s+u,b+s+u,b+s-u};foreach(var f in new[]{new[]{4,5,1,0},new[]{3,2,6,7},new[]{1,5,6,2},new[]{0,3,7,4}}){int k=fv.Count;foreach(int i in f)fv.Add(q[i]);ft.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
    static void Flatten()
    {
        int n=0;foreach(var r in environment.GetComponentsInChildren<Renderer>(true)){var b=r.bounds;if(b.size.y>.1f||b.max.y>.1f||b.max.y<.003f||b.min.y<-.001f)continue;var t=r.transform;var p=t.position;t.position=new Vector3(p.x,p.y*.33f,p.z);if(Mathf.Abs(t.up.y)>.99f){var k=t.localScale;t.localScale=new Vector3(k.x,k.y*.33f,k.z);}n++;}
        System.IO.File.WriteAllText(Evidence+"/flattened.txt",n+" flat pieces lowered\n");
    }
    static Material Halo(string name,Color c,int offset=0){string path=Folder+"/"+Safe(name)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(m,path);}m.shader=Shader.Find("Sprites/Default");m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Soft glow.png");m.color=c;m.renderQueue=3100+offset;EditorUtility.SetDirty(m);return m;}
    static Mesh square;
    static Transform Sprite(string name,Transform parent,Vector3 at,float size,Material m)
    {
        square??=SaveMesh("PanicSquare",new List<Vector3>{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)},new[]{new List<int>{0,1,2,0,2,3}},new List<Vector2>{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
        var hold=Group(name,parent);hold.position=at;var g=MeshObject("Soft light",hold,square,m);g.transform.localPosition=Vector3.zero;g.transform.localScale=Vector3.one*size;g.isStatic=hold.gameObject.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return hold;
    }
    static void Hiding()
    {
        for(int i=HidingPlaces.Length+1;i<=10;i++)foreach(var t in new[]{"BodyHide - "+i.ToString("00"),"Concealment for BodyHide - "+i.ToString("00")})Named(t).gameObject.SetActive(false);
        for(int i=0;i<HidingPlaces.Length;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var h=HidingPlaces[i];spot.SetPositionAndRotation(h.at,Quaternion.identity);crate.SetPositionAndRotation(h.at,Quaternion.Euler(0,h.step.z<0?180:0,0));crate.position+=Vector3.up*(-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=h.at;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=h.at+h.step;}
    }
    static void Bases(){if(!All<MissionOccluders>().Any(c=>c.entries.Length>0))return;CampaignSeeThroughSetup.AddBases("PERFORMANCE REVIEW PANIC");}

    // ---- Night. One soft light from the ceiling side; everything that glows is a shape, not a light.
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Light from the ceilings",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(66,-32,0);sun.color=new Color(.86f,.92f,1);sun.intensity=1.05f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;{var u=sun.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;sun.shadowBias=.35f;sun.shadowNormalBias=.35f;}RenderSettings.sun=sun;
        // The colour set for all levels, thin enough for the lights of the city to come through.
        var grey=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=grey;RenderSettings.fogDensity=.0016f;RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.34f,.39f,.47f);RenderSettings.ambientEquatorColor=new Color(.27f,.30f,.36f);RenderSettings.ambientGroundColor=new Color(.13f,.14f,.17f);
        string path=Folder+"/Panic grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(.30f);c.contrast.Override(12);c.saturation.Override(4);c.colorFilter.Override(new Color(.96f,.98f,1));EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(-4);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Night;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Color Night=new Color(.030f,.042f,.070f);
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        if(world==null)world=Named(World);var site=All<PanicSite>().FirstOrDefault();var glow=site?.glow;Capture("after-reference-view",new Vector3(75,92,-52),new Vector3(75,0,44),false,0,50);float thick=RenderSettings.fogDensity;RenderSettings.fogDensity=0;Capture("after-map",new Vector3(75,180,45),new Vector3(75,0,45),true,50);RenderSettings.fogDensity=thick;
        foreach(var (n,p) in new[]{("start",Start),("desk",new Vector3(20,0,40)),("staff",new Vector3(20,0,16)),("office",new Vector3(42,0,17)),("file",FileAt),("bridge",new Vector3(66,0,46)),("oldfiles",new Vector3(17,0,71)),("meeting",new Vector3(50,0,82)),("pass",PassAt),("door",new Vector3(90.6f,0,50)),("custody",CustodyAt),("tables",TablesAt),("service",new Vector3(128,0,38)),("print",OrderAt),("plant",new Vector3(130,0,16)),("cradle",new Vector3(150,0,18.5f))})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;if(glow!=null)glow.transform.position=p+new Vector3(0,4.6f,-1.2f);var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
