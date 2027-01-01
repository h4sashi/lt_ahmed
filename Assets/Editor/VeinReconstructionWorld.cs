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

// The rail yard and the freight train. X runs along the tracks and Z north, as in the brief. The train never moves: the yard, the bush and the river slide past it.
public static partial class VeinReconstruction
{
    // The whole railway lies a little in the ground, so that nobody wades through the rails.
    const float Sink=.34f,Deck=1.86f,Dock=1.9f;
    static readonly Vector3 Start=new Vector3(-20,0,16),LaunchAt=new Vector3(15,0,45.6f),KeyAt=new Vector3(66.6f,0,18.6f),SignalAt=new Vector3(146,0,27.2f),SecondAt=new Vector3(84,0,97.6f),PointsAt=new Vector3(112,0,73),BoardAt=new Vector3(27.4f,0,58.6f),PadlockAt=new Vector3(64.4f,0,52.6f),ThirdAt=new Vector3(106.4f,0,52),AlarmAt=new Vector3(136.2f,0,50.2f),LedgerAt=new Vector3(150.2f,0,52.2f),BrakesAt=new Vector3(82,0,48),PinAt=new Vector3(28.6f,0,52),ExtraAt=new Vector3(153.6f,0,27.2f),TowerAt=new Vector3(62.3f,0,11.5f),WaterAt=new Vector3(70.4f,0,13.4f),SafeAt=new Vector3(145.4f,0,52.2f),Brakes2At=new Vector3(126,0,48),Brakes3At=new Vector3(38,0,56);
    static readonly Vector3[] WireAt={new Vector3(121.6f,0,31.6f),new Vector3(168,0,30.6f)},CratesAt={new Vector3(56,0,101.6f),new Vector3(70.6f,0,101.6f),new Vector3(100,0,93.6f)},BlocksAt={new Vector3(40,0,45.4f),new Vector3(84,0,45.4f),new Vector3(128,0,45.4f)},ChainsAt={new Vector3(23.6f,0,49),new Vector3(23.6f,0,55)};
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(20,0,20),new Vector3(0,0,2.8f),0),(new Vector3(98,0,104),new Vector3(0,0,-2.8f),0),(new Vector3(118,0,30),new Vector3(0,0,-2.8f),0),(new Vector3(54.6f,0,50.2f),new Vector3(0,0,2.6f),0),(new Vector3(98.6f,0,50.2f),new Vector3(0,0,2.6f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("launch",LaunchAt),("water tower",KeyAt),("signal box",SignalAt),("goods shed",SecondAt),("points",PointsAt),("climb on",BoardAt),("padlock key",PadlockAt),("third record",ThirdAt),("alarm wire",AlarmAt),("ledger",LedgerAt),("brakes",BrakesAt),("pin",PinAt),("extra record",ExtraAt),("wire 1",WireAt[0]),("wire 2",WireAt[1]),("water wheel",WaterAt),("crates 1",CratesAt[0]),("crates 2",CratesAt[1]),("crates 3",CratesAt[2]),("block 1",BlocksAt[0]),("block 2",BlocksAt[1]),("block 3",BlocksAt[2]),("safe",SafeAt),("brakes 2",Brakes2At),("brakes 3",Brakes3At),("chain 1",ChainsAt[0]),("chain 2",ChainsAt[1])};
    static bool OnTrain(float x,float z)=>x>4&&x<230&&z>46.9f&&z<57.1f;
    static float H(float x,float z)=>OnTrain(x,z)?Deck:Within(x,z,50,88,106,108)?Dock:Within(x,z,41,94,50,102)?Mathf.InverseLerp(41,50,x)*Dock:0;

    static Transform yard,train,rest,decks,bush,river;static readonly Transform[] wagons=new Transform[10];
    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();houses.Clear();parts.Clear();halos.Clear();lampHeads.Clear();square=null;font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/VeinRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);yard=Group("Yard",world);train=Group("Train",world);rest=Group("Wagons 2 to 10",train);decks=Group("Train floors and walls",train);walls=Group("Walls",yard);solid=Group("Props with collision",yard);dressing=Group("Dressing without collision",yard);veils=Group("Camera volumes",yard);
            foreach(var step in new Action[]{Pictures,Ground,Tracks,StandingWagons,GoodsShed,Buildings,Yardwork,Lamps,Bush,YardDecals,Hiding,Flatten,Train,WorkProps,Horizon,Rolling,Lighting,Bake,Populate,Loose,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/VeinRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    // The yard and the back of the train really move in the cutscenes, so nothing in them may be fixed.
    static void Loose(){foreach(var t in world.GetComponentsInChildren<Transform>(true))t.gameObject.isStatic=false;}
    static void Bases(){if(!All<MissionOccluders>().Any(c=>c.entries.Length>0))return;CampaignSeeThroughSetup.AddBases("VEIN VOYAGE");}

    static Texture2D earthPic,boards;
    static void Pictures()
    {
        Sphere();earthPic=Grain("Red earth grain",new Color(.36f,.180f,.110f),new Color(.56f,.310f,.200f),.45f,.62f,71);
        boards=Made("Old boards","1",512,false,(u,w)=>{int row=(int)(w*10);float shift=Rnd(row,3,51),joint=Mathf.Repeat(w*10,1)<.05f||Mathf.Repeat(u*2+shift,1)<.008f?.5f:1;float grain=Wave(u,Mathf.Repeat(w*3+shift,1),60,52)*.16f;var c=Color.white*(.66f+.16f*Rnd(row,(int)(u*2+shift),54)+grain)*joint;c.a=1;return c;});
        PlasterAndZinc();LightPictures();Painted("Soft glow",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),2.2f);});
    }

    // ---- Merging, so that a stretch of bush or bridge is a few meshes and not some hundred
    static GameObject Merge(string name,Transform parent,IEnumerable<GameObject> from,bool shadow)
    {
        var by=new Dictionary<Material,(List<Vector3> v,List<Vector3> n,List<Vector2> uv,List<int> t)>();foreach(var f in from.SelectMany(g=>g.GetComponentsInChildren<MeshFilter>())){var r=f.GetComponent<MeshRenderer>();if(r==null||!r.enabled||f.sharedMesh==null)continue;var m=f.sharedMesh;var vs=m.vertices;var ns=m.normals;var us=m.uv;var x=f.transform.localToWorldMatrix;bool flip=x.determinant<0;for(int s=0;s<m.subMeshCount;s++){var mat=r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)];if(mat==null)continue;if(!by.TryGetValue(mat,out var o))by[mat]=o=(new List<Vector3>(),new List<Vector3>(),new List<Vector2>(),new List<int>());var known=new Dictionary<int,int>();var tri=m.GetTriangles(s);for(int i=0;i<tri.Length;i++){int q=tri[flip?i-i%3+2-i%3:i];if(!known.TryGetValue(q,out int k)){known[q]=k=o.v.Count;o.v.Add(x.MultiplyPoint3x4(vs[q]));o.n.Add(ns.Length>0?x.MultiplyVector(ns[q]).normalized:Vector3.up);o.uv.Add(us.Length>0?us[q]:Vector2.zero);}o.t.Add(k);}}}
        var keys=by.Keys.ToArray();var all=new Mesh{name=name,indexFormat=by.Values.Sum(q=>q.v.Count)>65000?IndexFormat.UInt32:IndexFormat.UInt16};all.SetVertices(keys.SelectMany(q=>by[q].v).ToList());all.SetNormals(keys.SelectMany(q=>by[q].n).ToList());all.SetUVs(0,keys.SelectMany(q=>by[q].uv).ToList());all.subMeshCount=keys.Length;int at=0;for(int i=0;i<keys.Length;i++){all.SetTriangles(by[keys[i]].t.Select(q=>q+at).ToArray(),i);at+=by[keys[i]].v.Count;}all.RecalculateBounds();
        foreach(var g in from.ToArray())Object.DestroyImmediate(g);var made=MeshObject(name,parent,Keep(name,all),keys);made.isStatic=false;if(!shadow)made.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return made;
    }
    static Mesh Keep(string name,Mesh m){string path=Folder+"/"+Safe(name)+".mesh";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null){AssetDatabase.CreateAsset(m,path);return m;}old.Clear();EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);EditorUtility.SetDirty(old);return old;}

    // ---- The train kit. Each model is cut into the part a camera may look through and the floor that always stays.
    const string Kit="Assets/Model/Cold_State_Train_Kit/";
    static readonly Dictionary<string,Mesh> parts=new Dictionary<string,Mesh>();
    static Material Palette(string who="",Color? tint=null){var m=Material("Train palette"+who,tint??new Color(.92f,.92f,.95f));m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Kit+"Train_Palette.png"));m.SetFloat("_Smoothness",.28f);m.enableInstancing=true;EditorUtility.SetDirty(m);assets.Add(Kit+"Train_Palette.png");return m;}
    static Material Lit()=>Glow("Train glow",new Color(1,.86f,.58f),1.7f);
    static bool High(Vector3 c)=>c.y>2.3f&&Mathf.Abs(c.z)<3.75f&&Mathf.Abs(c.x)<8.9f;
    static GameObject Part(string file,string mesh,Transform parent,string cut="all",Material paint=null)
    {
        string key=file+" "+mesh+" "+cut;if(!parts.TryGetValue(key,out var made))
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Kit+file+".fbx"));Require(g!=null,"Train model "+file);assets.Add(Kit+file+".fbx");g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);var f=g.GetComponentsInChildren<MeshFilter>().FirstOrDefault(q=>q.name==mesh)??g.GetComponentsInChildren<MeshFilter>().First();var m=f.sharedMesh;var names=f.GetComponent<Renderer>().sharedMaterials.Select(q=>q!=null&&q.name.Contains("Glow")).ToArray();var v=m.vertices.Select(q=>f.transform.TransformPoint(q)).ToArray();var n=m.normals.Select(q=>f.transform.TransformDirection(q).normalized).ToArray();var uv=m.uv;
            var ov=new List<Vector3>();var on=new List<Vector3>();var ou=new List<Vector2>();var ot=new[]{new List<int>(),new List<int>()};for(int s=0;s<m.subMeshCount;s++){int slot=names[Mathf.Min(s,names.Length-1)]?1:0;var t=m.GetTriangles(s);var known=new Dictionary<int,int>();for(int i=0;i<t.Length;i+=3){var c=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;if(cut=="body"&&!High(c)||cut=="deck"&&High(c))continue;for(int k=0;k<3;k++){int q=t[i+k];if(!known.TryGetValue(q,out int w)){known[q]=w=ov.Count;ov.Add(v[q]);on.Add(n[q]);ou.Add(uv.Length>0?uv[q]:Vector2.zero);}ot[slot].Add(w);}}}
            Object.DestroyImmediate(g);made=new Mesh{name=key};made.SetVertices(ov);made.SetNormals(on);made.SetUVs(0,ou);made.subMeshCount=2;made.SetTriangles(ot[0],0);made.SetTriangles(ot[1],1);made.RecalculateBounds();made=Keep("Kit "+key,made);parts[key]=made;
        }
        var o=MeshObject(mesh+(cut=="all"?"":" / "+cut),parent,made,paint??Palette(),Lit());o.isStatic=false;return o;
    }
    static readonly Color BoxBlue=new Color(.16f,.27f,.40f),BoxRed=new Color(.44f,.155f,.125f),BoxPale=new Color(.62f,.60f,.53f),BoxOrange=new Color(.66f,.33f,.12f);
    static GameObject Freight(Transform wagon,Color c)
    {
        var g=Prop("SM_Prop_Container_01",wagon,Vector3.zero,0,1,false);var b=Bounds(g);if(b.size.z>b.size.x)g.transform.rotation=Quaternion.Euler(0,90,0);b=Bounds(g);g.transform.localScale=Vector3.one*(14.4f/b.size.x);b=Bounds(g);g.transform.position+=wagon.position+Vector3.up*(2.2f)-new Vector3(b.center.x,b.min.y,b.center.z);foreach(var r in g.GetComponentsInChildren<Renderer>()){var m=Material("Container "+ColorUtility.ToHtmlStringRGB(c),c);m.SetFloat("_Smoothness",.22f);r.sharedMaterials=r.sharedMaterials.Select(_=>m).ToArray();}return g;
    }
    enum Kind{Flat,Container,Boxcar,Tank,Office,Engine}
    static Transform Wagon(Kind kind,float x,float z,Transform parent,bool open,Color? color=null)
    {
        bool yardSide=parent==dressing;var w=Group("Wagon / "+kind+" "+x,parent);w.position=new Vector3(x,-Sink,z);string file=kind==Kind.Flat?"Train_Flat_Wagon":kind==Kind.Container?"Train_Container_Wagon":kind==Kind.Boxcar?"Train_Boxcar":kind==Kind.Tank?"Train_Tank_Wagon":kind==Kind.Office?"Train_Office_Carriage":"Train_Engine";var low=Material("Cut wagon",new Color(.30f,.22f,.19f));var space=Group("Camera volume / wagon "+x,yardSide?veils:w);space.position=w.position;
        GameObject Rim(float hx,float hz){float y=2.5f;return Low(space,low,(new Vector3(0,y,-hz),new Vector3(hx*2,.6f,.16f)),(new Vector3(0,y,hz),new Vector3(hx*2,.6f,.16f)),(new Vector3(-hx,y,-hz*.62f),new Vector3(.16f,.6f,hz*.76f)),(new Vector3(-hx,y,hz*.62f),new Vector3(.16f,.6f,hz*.76f)),(new Vector3(hx,y,-hz*.62f),new Vector3(.16f,.6f,hz*.76f)),(new Vector3(hx,y,hz*.62f),new Vector3(.16f,.6f,hz*.76f)));}
        Bounds All3(float hx,float hz,float y0,float y1)=>new Bounds(new Vector3(0,(y0+y1)/2,0),new Vector3(hx*2,y1-y0,hz*2));
        if(kind==Kind.Flat||kind==Kind.Engine){Part(file,file,w);if(kind==Kind.Engine)Hard("Engine",new Vector3(x,3,z),new Vector3(25,6,9.6f),0,decks);}
        else if(kind==Kind.Container){Part(file,file,w);var g=Freight(w,color??BoxBlue);var b=Bounds(g);Occlude(space,All3(b.extents.x,b.extents.z,2.3f,2.2f+b.size.y),g.GetComponentsInChildren<Renderer>(),Rim(b.extents.x,b.extents.z));if(!yardSide)Hard("Container",b.center,b.size,0,decks);}
        else
        {
            var paint=color!=null?Palette(" "+ColorUtility.ToHtmlStringRGB(color.Value),color):null;Part(file,file,w,"deck");var body=Part(file,file,w,"body",paint);
            if(kind==Kind.Tank){Occlude(space,All3(8.5f,2.6f,2.3f,8.2f),new[]{body.GetComponent<Renderer>()},Rim(8.4f,2.4f));if(!yardSide)Hard("Tank",new Vector3(x,4.6f,z),new Vector3(17,5.6f,5.1f),0,decks);}
            else
            {
                var roof=Part(file,file+"_Roof",w).GetComponent<Renderer>();var shell=new List<Renderer>{body.GetComponent<Renderer>()};
                if(kind==Kind.Boxcar)foreach(var d in new[]{"_L","_R"}){var door=Part(file,file+"_Door"+d,w,"all",paint);if(open)door.transform.localPosition=new Vector3(6.15f,0,0);shell.Add(door.GetComponent<Renderer>());}
                if(yardSide)Occlude(space,All3(8.3f,3.6f,2.3f,7.5f),shell.Append(roof),Rim(8,3.15f));
                else
                {
                    Occlude(space,All3(8.3f,3.6f,2.3f,7.5f),new[]{roof},null).outline=Group("Nothing to show",space).gameObject;var e=Occlude(space,All3(8.3f,3.7f,2.3f,7.0f),shell,Rim(8,3.15f));e.parts=new[]{new Bounds(new Vector3(0,4.6f,-3.2f),new Vector3(16.4f,4.6f,.8f)),new Bounds(new Vector3(0,4.6f,3.2f),new Vector3(16.4f,4.6f,.8f))};
                    foreach(int s in new[]{-1,1}){if(kind==Kind.Boxcar&&open)foreach(int k in new[]{-1,1})Hard("Wagon wall",new Vector3(x+k*5.5f,4.2f,z+s*3.12f),new Vector3(4.9f,4.7f,.2f),0,decks);else Hard("Wagon wall",new Vector3(x,4.2f,z+s*3.12f),new Vector3(16,4.7f,.2f),0,decks);foreach(int k in new[]{-1,1})Hard("Wagon end",new Vector3(x+s*7.9f,4.2f,z+k*2.1f),new Vector3(.2f,4.7f,2.2f),0,decks);}
                    if(kind==Kind.Boxcar&&open)foreach(int s in new[]{-1,1})Hard("Open door",new Vector3(x+6.15f,4.2f,z+s*3.44f),new Vector3(6,4.4f,.2f),0,decks);
                }
            }
        }
        if(yardSide)Hard("Standing wagon",new Vector3(x,(kind==Kind.Flat?1.6f:7)/2,z),new Vector3(kind==Kind.Flat?20.4f:20.4f,kind==Kind.Flat?1.6f:7,9.7f));return w;
    }

    // ---- Yard: ground, tracks, wagons
    static void Ground()
    {
        var earth=Wet("Red earth",earthPic,.04f);{var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();Quad(v,t,uv,-420,-300,640,560,0,24);Shape("Earth",dressing,v,t,earth,uv);}
        Hard("Ground / yard",new Vector3(92,-.5f,57),new Vector3(250,1,112));
        Hard("Ground / goods platform",new Vector3(78,Dock/2,98),new Vector3(56,Dock,20));var ramp=Hard("Ground / ramp",Vector3.zero,Vector3.one);float len=Mathf.Sqrt(81+Dock*Dock);ramp.SetPositionAndRotation(new Vector3(45.5f,Dock/2,98)-new Vector3(-Dock,9,0).normalized*.25f,Quaternion.FromToRotation(Vector3.right,new Vector3(9,Dock,0).normalized));ramp.GetComponent<BoxCollider>().size=new Vector3(len,.5f,8);
        Olive(dressing,new System.Random(8),-160,360,-90,230,46,(x,z)=>!Within(x,z,-26,30,212,86)&&!Within(x,z,36,84,110,112),"Olive ground in the yard");
    }
    // Patches of dry olive ground, soft shapes with straight edges like the rest of the world.
    static GameObject Olive(Transform parent,System.Random l,float x0,float x1,float z0,float z1,int n,Func<float,float,bool> free,string name){var v=new List<Vector3>();var t=new List<int>();for(int i=0,made=0;i<n*6&&made<n;i++){float x=U(l,x0,x1),z=U(l,z0,z1),r=U(l,7,17);if(!free(x,z))continue;made++;int c=v.Count;v.Add(new Vector3(x,.012f,z));for(int k=0;k<9;k++){float a=k*2*Mathf.PI/9,q=r*U(l,.65f,1.1f);v.Add(new Vector3(x+Mathf.Sin(a)*q*1.5f,.012f,z+Mathf.Cos(a)*q));}for(int k=0;k<9;k++)t.AddRange(new[]{c,c+1+k,c+1+(k+1)%9});}var g=Shape(name,parent,v,t,Material("Olive ground",new Color(.265f,.255f,.150f)));g.isStatic=false;return g;}
    static GameObject Rails(string name,Transform parent,float x0,int pieces,float z){var list=new List<GameObject>();var root=Group("Rails",null);for(int i=0;i<pieces;i++){var g=Part("Train_Track_8m","Train_Track_8m",root);g.transform.position=new Vector3(x0+i*8,-.21f,z);list.Add(g);}var m=Merge(name,parent,list,false);Object.DestroyImmediate(root.gameObject);return m;}
    static void Tracks()
    {
        // The kit's piece begins at its pivot; which way it runs is measured, not assumed.
        var probe=Part("Train_Track_8m","Train_Track_8m",dressing);trackFrom=probe.GetComponent<MeshFilter>().sharedMesh.bounds.min.x;Object.DestroyImmediate(probe);var one=Rails("Track 40",dressing,0,5,0);var mesh=one.GetComponent<MeshFilter>().sharedMesh;var ms=one.GetComponent<Renderer>().sharedMaterials;Object.DestroyImmediate(one);
        foreach(float z in new[]{38f,52,66,80})for(float x=-160;x<360;x+=40){var g=MeshObject("Track",dressing,mesh,ms);g.transform.position=new Vector3(x-trackFrom,0,z);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
    }
    static float trackFrom;
    static void StandingWagons()
    {
        foreach(var (k,x,z,c) in new (Kind,float,float,Color?)[]{(Kind.Container,16,80,BoxBlue),(Kind.Boxcar,84,80,null),(Kind.Boxcar,106,80,null),(Kind.Tank,191,80,null),(Kind.Container,8,66,BoxBlue),(Kind.Boxcar,60,66,null),(Kind.Container,82,66,BoxPale),(Kind.Tank,104,66,null),(Kind.Container,146,66,BoxBlue),(Kind.Tank,168,66,null),(Kind.Tank,48,38,null),(Kind.Tank,70,38,null),(Kind.Container,130,38,BoxPale),(Kind.Boxcar,152,38,null),(Kind.Flat,174,38,null)})Wagon(k,x,z,dressing,false,c);
        // Nobody squeezes through where two wagons are coupled.
        foreach(var (x,z) in new[]{(95f,80f),(71,66),(93,66),(157,66),(59,38),(141,38),(163,38)})Hard("Coupling",new Vector3(x,1,z),new Vector3(2.2f,2,5));
    }

    static void GoodsShed()
    {
        var con=Slabs();var post=Steel();var p=new Pile();p.Box(con,78,Dock/2,98,56,Dock-.01f,20);p.Box(Material("Platform edge",new Color(.62f,.47f,.16f)),78,Dock-.12f,87.96f,56,.24f,.12f);for(float x=52;x<106;x+=5.4f)p.Box(Material("Buffer",new Color(.12f,.11f,.10f)),x,Dock-.6f,87.9f,.5f,.8f,.24f);p.Make("Goods platform",dressing);
        {var v=new List<Vector3>{new Vector3(41,0,94),new Vector3(41,0,102),new Vector3(50,Dock,102),new Vector3(50,Dock,94),new Vector3(41,0,94),new Vector3(50,Dock,94),new Vector3(50,0,94),new Vector3(41,0,102),new Vector3(50,0,102),new Vector3(50,Dock,102)};var t=new List<int>{0,1,2,0,2,3,4,5,6,7,8,9};var uv=v.Select(q=>new Vector2(q.x,q.z)/6).ToList();var g=Shape("Goods ramp",dressing,v,t,con,uv);Hard("Ramp edge",new Vector3(46.5f,.7f,93.8f),new Vector3(8,1.4f,.3f));Hard("Ramp edge",new Vector3(46.5f,.7f,102.2f),new Vector3(8,1.4f,.3f));}
        // Back wall, end wall, posts, and one long zinc roof.
        var back=new Pile();var wood=Wet("Shed boards",boards,.05f,new Color(.60f,.36f,.22f));back.Box(wood,78,Dock+2.4f,107.7f,56,4.8f,.4f);back.Box(wood,105.8f,Dock+2.4f,98,.4f,4.8f,20);var bg=back.Make("Goods shed walls",dressing);Hard("Goods shed wall",new Vector3(78,4,107.7f),new Vector3(56,5,.5f));Hard("Goods shed wall",new Vector3(105.8f,4,98),new Vector3(.5f,5,20));{var s=Group("Camera volume / goods end wall",veils);s.position=new Vector3(105.8f,Dock,98);Occlude(s,new Bounds(Vector3.up*2.4f,new Vector3(.8f,4.8f,20)),new Renderer[0],null);}
        foreach(float x in new[]{58f,72,86,100}){Box("Shed post",dressing,new Vector3(x,Dock+2.6f,90),new Vector3(.35f,5.2f,.35f),post);Round("Shed post",x,90,.3f);}
        var roof=new Pile();var z0=Zinc();roof.Face(z0,new Vector3(48,Dock+5.0f,86),new Vector3(48,Dock+7.2f,109),new Vector3(108,Dock+7.2f,109),new Vector3(108,Dock+5.0f,86),6);roof.Face(z0,new Vector3(108,Dock+4.96f,86),new Vector3(108,Dock+7.16f,109),new Vector3(48,Dock+7.16f,109),new Vector3(48,Dock+4.96f,86),6);roof.Box(Bars(),78,Dock+4.9f,86.1f,60,.3f,.24f);var rg=roof.Make("Goods shed roof",dressing);var sign=Box("Goods sign",dressing,new Vector3(66,Dock+5.5f,85.9f),new Vector3(9,1.5f,.2f),Material("Name board",new Color(.80f,.60f,.13f)));var words=Words("GOODS",dressing,new Vector3(66,Dock+5.5f,85.77f),Quaternion.identity,new Vector2(8.6f,1.4f),11,new Color(.12f,.10f,.08f));
        {var s=Group("Camera volume / goods roof",veils);s.position=new Vector3(78,Dock+6.1f,97.5f);Occlude(s,new Bounds(Vector3.zero,new Vector3(60,2.6f,23.4f)),new Renderer[]{rg.GetComponent<Renderer>(),sign.GetComponent<Renderer>(),words.GetComponent<Renderer>()},Low(s,Material("Cut wagon",new Color(.30f,.22f,.19f)),(new Vector3(0,-5.9f,-9.8f),new Vector3(56,.3f,.2f))));}
        // Freight on the platform, and the desk with the second record.
        foreach(var (x,z,n) in new[]{(55.6f,104.4f,0),(62.6f,104.8f,1),(70.6f,104.6f,0),(91.4f,104.4f,1),(103,91.6f,0),(103,95.4f,1)})P(n==0?"SM_Prop_Crate_Stack_01":"SM_Prop_Pallet_Loaded_01",x,z,n*20,1.35f);
        Fit("SM_Prop_Desk_01",solid,new Vector3(84,Dock,99.6f),new Vector3(3,1.35f,1.5f),0);recordTwo=Box("Second record",dressing,new Vector3(83.7f,Dock+1.38f,99.4f),new Vector3(.9f,.05f,1.1f),Material("Paper",new Color(.86f,.82f,.72f)),false,8);Box("Desk lamp",dressing,new Vector3(85,Dock+1.62f,99.8f),new Vector3(.18f,.5f,.18f),Glow("Lamp warm",new Color(1,.80f,.46f),2.4f));
        foreach(float x in new[]{58f,72,86,100}){Box("Shed lamp",dressing,new Vector3(x,Dock+4.7f,92),new Vector3(1.2f,.14f,.3f),Glow("Lamp warm",new Color(1,.80f,.46f),2.4f));var g=PoolAt(dressing,new Vector3(x,0,94.6f),8.4f,6.4f,Additive("Light pool shed",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(1,.66f,.32f,.34f)));g.transform.position+=Vector3.up*Dock;}
    }
    static GameObject recordOne,recordTwo,recordThree,recordExtra,yardKey,padlockKey,padlock,ledgerBook,alarmLamp,brakeLamp,radioLamp,signalRed,signalGreen,tailLights,barrier;static Transform signalLever,pointsLever,hangingLamp;

    static void Buildings()
    {
        // The signal box: two floors and lit windows to the tracks.
        House("Signal box",142.7f,12.5f,157.6f,25.3f,new Color(.60f,.33f,.20f),new Color(.45f,.24f,.16f),true,6.4f,null,2);{var root=solid.Find("House / Signal box");var shell=new List<Renderer>();for(int i=0;i<4;i++)foreach(float z in new[]{12.36f,25.46f}){var g=Box("Lit window",dressing,new Vector3(145.2f+i*3.3f,4.8f,z),new Vector3(2.4f,1.5f,.1f),Glow("Window lit",new Color(1,.80f,.48f),1.5f));shell.Add(g.GetComponent<Renderer>());}var e=occluders.Last();e.shell=e.shell.Concat(shell).ToArray();foreach(var r in shell)r.gameObject.isStatic=false;}
        House("West shed",97.3f,10.6f,111,20.4f,new Color(.62f,.55f,.43f),new Color(.50f,.42f,.32f),false,4.8f,null,2);House("East shed",183,8.6f,197,18.3f,new Color(.58f,.52f,.44f),new Color(.44f,.28f,.20f),false,4.8f,"LOCO STORES",2);WaterTower();
        // The yellow name board.
        var y=Material("Name board",new Color(.80f,.60f,.13f));Box("Name board",dressing,new Vector3(6.5f,3.3f,32.6f),new Vector3(8.6f,2.4f,.24f),y);foreach(int s in new[]{-1,1}){Box("Board post",dressing,new Vector3(6.5f+s*4.5f,2.4f,32.6f),new Vector3(.36f,4.8f,.36f),Material("White post",new Color(.72f,.71f,.66f)));Round("Board post",6.5f+s*4.5f,32.6f,.3f);Words("VEIN",dressing,new Vector3(6.5f,3.3f,32.6f+s*.14f),Quaternion.Euler(0,s<0?0:180,0),new Vector2(8,2.2f),22,new Color(.12f,.10f,.08f));}Hard("Name board",new Vector3(6.5f,2.2f,32.6f),new Vector3(8.6f,4,.4f));
        // The gate the player comes through, and a low wall round the yard. The tracks leave through open gaps.
        var p=new Pile();var wall=Painted(new Color(.60f,.50f,.42f));var cap=Slabs();void Run(float x0,float z0,float x1,float z1){bool a=Mathf.Abs(x1-x0)>Mathf.Abs(z1-z0);float cx=(x0+x1)/2,cz=(z0+z1)/2,w=a?x1-x0:.5f,d=a?.5f:z1-z0;p.Box(wall,cx,1.3f,cz,w,2.6f,d);p.Box(cap,cx,2.66f,cz,a?w:.7f,.14f,a?.7f:d);Hard("Edge of the yard",new Vector3(cx,3,cz),new Vector3(w,6,d),0,walls);}
        Run(-26,3.4f,212,3.4f);Run(-26,111.4f,212,111.4f);Run(-26,3.4f,-26,12);Run(-26,20,-26,32);Run(-26,86,-26,111.4f);Run(212,3.4f,212,32);Run(212,86,212,111.4f);p.Make("Yard wall",dressing);foreach(float x in new[]{-26f,212})Hard("Edge of the yard / tracks",new Vector3(x,3,59),new Vector3(.5f,6,54),0,walls);Hard("Edge of the yard / gate",new Vector3(-25,3,16),new Vector3(.5f,6,8),0,walls);
        foreach(float z in new[]{12f,20})Box("Gate post",dressing,new Vector3(-26,2,z),new Vector3(.9f,4,.9f),cap);Box("Gate bar",dressing,new Vector3(-26,1.3f,16),new Vector3(.16f,.2f,7.4f),Material("Gate red",new Color(.58f,.16f,.10f)));
    }
    static void WaterTower()
    {
        var p=new Pile();var steel=Material("Tower steel",new Color(.25f,.22f,.20f));var tank=Wet("Tank green",zinc,.2f,new Color(.52f,.72f,.58f));foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){Beam(p.v,p.Of(steel),new Vector3(a*2.4f,0,b*2.4f),new Vector3(a*1.8f,7,b*1.8f),.4f);while(p.uv.Count<p.v.Count)p.uv.Add(Vector2.zero);p.Box(Slabs(),a*2.4f,.2f,b*2.4f,1,.4f,1);}
        foreach(int s in new[]{-1,1}){Beam(p.v,p.Of(steel),new Vector3(-2.3f,1,s*2.3f),new Vector3(1.9f,6,s*1.9f),.18f);Beam(p.v,p.Of(steel),new Vector3(s*2.3f,1,-2.3f),new Vector3(s*1.9f,6,1.9f),.18f);}while(p.uv.Count<p.v.Count)p.uv.Add(Vector2.zero);p.Box(steel,0,7.1f,0,5.4f,.3f,5.4f);const int n=12;for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;var A=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*2.4f;var B=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b))*2.4f;p.Face(tank,B+Vector3.up*7.2f,B+Vector3.up*11,A+Vector3.up*11,A+Vector3.up*7.2f,5);int k=p.v.Count;p.v.AddRange(new[]{A*1.05f+Vector3.up*11,Vector3.up*12,B*1.05f+Vector3.up*11});p.uv.AddRange(new[]{Vector2.zero,new Vector2(.2f,.5f),new Vector2(.4f,0)});p.Of(tank).AddRange(new[]{k+2,k+1,k});}
        p.Box(steel,3.3f,3.6f,0,.3f,7.2f,.3f);p.Box(steel,2.6f,7.1f,0,1.5f,.3f,.3f);var root=Group("Water tower",dressing);root.position=TowerAt;var g=p.Make("Water tower",root);g.transform.localPosition=Vector3.zero;Hard("Water tower",TowerAt+Vector3.up*3,new Vector3(5.6f,6,5.6f));houses.Add((TowerAt.x-3,TowerAt.z-3,TowerAt.x+3,TowerAt.z+3));var s0=Group("Camera volume / water tower",veils);s0.position=TowerAt;Occlude(s0,new Bounds(Vector3.up*6,new Vector3(6,12,6)),new[]{g.GetComponent<Renderer>()},null);
    }
    static GameObject Key(Vector3 at,Transform parent){var g=Group("Key",parent);g.position=at;var m=Glow("Key brass",new Color(1,.78f,.30f),1.2f);Box("Ring",g,Vector3.zero,new Vector3(.34f,.06f,.34f),m,false,45);Box("Stem",g,new Vector3(.36f,0,0),new Vector3(.46f,.06f,.10f),m);Box("Tooth",g,new Vector3(.52f,0,-.1f),new Vector3(.1f,.06f,.16f),m);foreach(var t in g.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;return g.gameObject;}
    static Transform Lever(string name,Vector3 at,Transform parent,float yaw){var root=Group(name,parent);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));Box("Foot",root,new Vector3(0,.3f,0),new Vector3(1.1f,.6f,.7f),Steel());var arm=Group("Arm",root);arm.localPosition=new Vector3(0,.55f,0);Box("Bar",arm,new Vector3(0,.75f,0),new Vector3(.14f,1.5f,.14f),Material("Lever grey",new Color(.48f,.48f,.47f)));Box("Grip",arm,new Vector3(0,1.5f,0),new Vector3(.2f,.4f,.2f),Material("Gate red",new Color(.58f,.16f,.10f)));arm.localRotation=Quaternion.Euler(0,0,28);return arm;}
    static GameObject Small(string name,Vector3 at,Vector3 size,Material m,Transform parent){var g=Box(name,parent,Vector3.zero,size,m);g.transform.position=at;g.isStatic=false;return g;}
    static void Yardwork()
    {
        // Table with the key, levers, the box with the extra record.
        Fit("SM_Prop_Desk_01",solid,new Vector3(66.6f,0,16.8f),new Vector3(3,1.3f,1.5f),0);yardKey=Key(new Vector3(66.4f,1.36f,16.6f),dressing);Box("Tin lamp",dressing,new Vector3(67.6f,1.55f,17),new Vector3(.18f,.5f,.18f),Glow("Lamp warm",new Color(1,.80f,.46f),2.4f));PoolAt(dressing,new Vector3(66.6f,0,17.6f),4,3.4f);
        signalLever=Lever("Signal lever",new Vector3(146,0,26.2f),dressing,0);pointsLever=Lever("Points lever",new Vector3(112,0,74.2f),dressing,90);Round("Points lever",112,74.2f,.4f);
        P("SM_Prop_Crate_Stack_01",155.4f,26.6f,0,1.1f);recordExtra=Small("Extra record",new Vector3(153.6f,1.02f,26.2f),new Vector3(.8f,.05f,1f),Material("Paper yellow",new Color(.88f,.80f,.55f)),dressing);Box("Record box",dressing,new Vector3(153.6f,.5f,26.2f),new Vector3(1.4f,1,1.1f),Wet("Shed boards",boards,.05f,new Color(.60f,.36f,.22f)));
        // Two signals beside the train's line. One lamp changes in the third task.
        foreach(var (x,z) in new[]{(236f,45.6f),(161f,45.4f)}){var s=Group("Signal "+x,dressing);s.position=new Vector3(x,-Sink,z);Part("Train_Signal","Train_Signal",s);if(x<200){Round("Signal",x,z,.35f);signalRed=Small("Signal red",new Vector3(x-.35f,8.1f,z-.5f),Vector3.one*.42f,Glow("Signal red",new Color(1,.10f,.06f),3),dressing);signalGreen=Small("Signal green",new Vector3(x-.35f,7.2f,z-.5f),Vector3.one*.42f,Glow("Signal green",new Color(.12f,1,.45f),3),dressing);}}
        var truck=P("Military/SM_Veh_Truck_01",129,20,-90,1.45f);var bus=P("SM_Veh_Van_01",203.6f,23,25,1.55f);foreach(var r in bus.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(q=>{string n=Folder+"/Yellow bus "+Safe(q!=null?q.name:"")+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(n);if(m==null){m=q!=null?new Material(q):new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,n);}m.color=new Color(1,.80f,.16f);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",new Color(1,.80f,.16f));EditorUtility.SetDirty(m);return m;}).ToArray();
        foreach(var (n,x,z,a,s) in new[]{("SM_Prop_Crate_Stack_01",38f,14f,12f,1.4f),("SM_Prop_Barrel_02",52,26,0,1.7f),("SM_Prop_Barrel_02",53.6f,27,0,1.7f),("SM_Prop_Pallet_Loaded_01",-8,28,20,1.3f),("SM_Prop_Pallet_Loaded_01",86,24,0,1.3f),("SM_Prop_Barrel_02",114.6f,20,0,1.7f),("SM_Prop_Crate_Stack_01",170,24,0,1.4f),("SM_Prop_Pallet_Loaded_01",176,29,8,1.3f),("SM_Prop_Crate_Stack_01",128,74,0,1.4f),("SM_Prop_Pallet_Loaded_01",140,73.4f,5,1.3f),("SM_Prop_Barrel_02",120,60,0,1.7f),("SM_Prop_Barrel_02",121.6f,60.6f,0,1.7f),("SM_Prop_Crate_Stack_01",156,59.6f,0,1.4f),("SM_Prop_Pallet_Loaded_01",30,88,0,1.3f),("SM_Prop_Crate_Stack_01",120,92,30,1.4f),("SM_Prop_Barrel_02",112,98,0,1.7f),("SM_Prop_Pallet_Loaded_01",150,92,10,1.3f),("SM_Prop_Crate_Stack_01",-14,70,0,1.4f),("SM_Prop_Barrel_02",0,92,0,1.7f)})P(n,x,z,a,s);
        // Old sleepers and spare rails, stacked.
        foreach(var (x,z,a) in new[]{(28f,10f,4f),(88,14,-6),(176,96,3)}){var p=new Pile();for(int y=0;y<3;y++)for(int i=0;i<4-y;i++)p.Box(Wet("Sleeper wood",boards,.04f,new Color(.36f,.27f,.21f)),0,.25f+y*.5f,(i-(3-y)/2f)*.8f,5,.44f,.66f);var root=Group("Sleepers",solid);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,a,0));p.Make("Sleepers",root).transform.localPosition=Vector3.zero;var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*.75f;c.size=new Vector3(5.2f,1.5f,3.4f);}
    }

    // ---- Light
    static readonly List<Transform> halos=new List<Transform>(),lampHeads=new List<Transform>();
    static void Lamps()
    {
        var head=Glow("Lamp head",new Color(1,.88f,.66f),2.6f);foreach(var (x,z) in new[]{(-11.4f,40.2f),(24.5f,26.5f),(48.2f,44.4f),(62.4f,73.4f),(80.3f,59),(113.8f,44.4f),(126.5f,26.5f),(146.3f,59),(180,44.4f),(189.7f,73.4f),(30,91),(-17,22)}){Box("Lamp pole",dressing,new Vector3(x,4.4f,z),new Vector3(.24f,8.8f,.24f),Steel());Box("Pole foot",dressing,new Vector3(x,.3f,z),new Vector3(.6f,.6f,.6f),Slabs());Round("Lamp pole",x,z,.25f);var h=Box("Lamp head",dressing,new Vector3(x,8.8f,z),new Vector3(1.5f,.28f,.7f),head);lampHeads.Add(h.transform);halos.Add(Sprite("Lamp halo",dressing,new Vector3(x,8.7f,z),7,Halo("Lamp halo",new Color(1,.74f,.40f,.34f))));PoolAt(dressing,new Vector3(x,0,z),9.5f,8.5f);}
        foreach(float x in new[]{147f,153})PoolAt(dressing,new Vector3(x,0,28),5,3.4f);
    }

    // ---- Palms and bush
    static readonly string[] Bushland={"Palmtree1","Palmtree1","SM_Env_Tree_Large_01","SM_Env_Tree_Large_02","Palmtree1","SM_Env_Tree_Bush_01","Military/SM_Generic_Tree_01","Military/SM_Generic_Tree_03","Military/SM_Generic_Tree_04","SM_Env_Tree_Round_01","SM_Env_Bush_Large_01"};
    static GameObject Plant(string name,Transform parent,float x,float z,float height,float ground=0)
    {
        var g=Prop(name,parent,new Vector3(x,0,z),dice.Next(360),1,false);foreach(var l in g.GetComponentsInChildren<LODGroup>()){var lods=l.GetLODs();for(int i=1;i<lods.Length;i++)foreach(var r in lods[i].renderers)if(r!=null&&!lods[0].renderers.Contains(r))r.enabled=false;Object.DestroyImmediate(l);}
        var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,ground-.08f-b.min.y,z-b.center.z);
        foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(q=>{bool wood=q!=null&&(q.name.ToLower().Contains("bark")||q.name.ToLower().Contains("trunk")||q.name.ToLower().Contains("wood"));string n="Bush "+(q==null?"plant":q.name)+(name.Contains("Generic_Tree_")?" green":"");var path=Folder+"/"+Safe(n)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=q==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(q);AssetDatabase.CreateAsset(m,path);}m.enableInstancing=true;var c=name.Contains("Generic_Tree_")?new Color(.55f,.92f,.50f):wood?new Color(.75f,.62f,.52f):new Color(.74f,.92f,.60f);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",(q!=null&&q.HasProperty("_BaseColor")?q.GetColor("_BaseColor"):Color.white)*c);EditorUtility.SetDirty(m);return m;}).ToArray();r.shadowCastingMode=ShadowCastingMode.Off;}
        return g;
    }
    static float Tall(string n)=>n.Contains("Palm")?R(9,13):n.Contains("Tree_Large")?R(9,14):n.Contains("Tree_Bush")?R(3.4f,5):n.Contains("Bush_Large")?R(2,3.4f):R(6,9.5f);
    static void Bush()
    {
        // Round the yard: thick outside, a few plants inside that never stand on a path.
        var stand=new List<Vector2>();var made=new List<GameObject>();var hold=Group("Growing",dressing);for(int k=0;k<4000&&stand.Count<170;k++){float x=R(-120,320),z=R(-46,190);if(x>-31&&x<217&&z>-2&&z<117||z>30&&z<88)continue;if(z<0&&x>-40&&x<230&&z>-13)continue;var p=new Vector2(x,z);if(stand.Any(q=>(q-p).sqrMagnitude<42))continue;stand.Add(p);var n=Bushland[k%Bushland.Length];made.Add(Plant(n,hold,x,z,Tall(n)));}
        foreach(var part in made.GroupBy(g=>Mathf.FloorToInt((g.transform.position.x+120)/110)+" "+(g.transform.position.z>60?"north":"south")).ToArray())Merge("Bush round the yard "+part.Key,dressing,part.ToList(),false);
        var grass=new List<GameObject>();for(int i=0,k=0;i<3000&&k<150;i++){float x=R(-24,210),z=R(5,110);if(houses.Any(h=>x>h.x0-.6f&&x<h.x1+.6f&&z>h.z0-.6f&&z<h.z1+.6f)||z>33&&z<85||Within(x,z,38,84,110,110))continue;k++;grass.Add(Plant("SM_Env_Grass_01",hold,x,z,R(.5f,1.2f)));}Merge("Grass in the yard",dressing,grass,false);Object.DestroyImmediate(hold.gameObject);
        foreach(var (x,z,h,n) in new[]{(4f,9f,10f,"Palmtree1"),(120,9,10,"Palmtree1"),(168,12,9,"SM_Env_Tree_Large_01"),(16,104,10,"Palmtree1"),(140,103,11,"SM_Env_Tree_Large_02"),(170,104,10,"Palmtree1"),(-12,98,9,"SM_Env_Tree_Round_01"),(196,98,9,"Military/SM_Generic_Tree_04")}){var g=Plant(n,dressing,x,z,h);var b=Bounds(g);var s=Group("Camera volume / tree",veils);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),g.GetComponentsInChildren<Renderer>(),null);Hard("Trunk",new Vector3(x,2,z),new Vector3(.9f,4,.9f));foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.On;}
    }

    // ---- Marks on the ground: dust, oil, gravel, boots and wheels
    static void YardDecals()
    {
        var luck=new System.Random(1717);float V(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Ground decals",dressing);bool Free(float x,float z,float r)=>x>-25+r&&x<211-r&&z>4+r&&z<110-r&&!houses.Any(h=>x>h.x0-r&&x<h.x1+r&&z>h.z0-r&&z<h.z1+r)&&!Within(x,z,40-r,86-r,107+r,110)&&!OnTrain(x,z);
        var heaps=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>[]{new Dictionary<string,(List<Vector3>,List<Vector2>,List<int>)>(),new Dictionary<string,(List<Vector3>,List<Vector2>,List<int>)>()};
        void Put(int which,float x,float z,float w,float d,float turn,int cell,int across,float lift){var heap=heaps[which];string key=Mathf.FloorToInt((x+60)/70)+" "+Mathf.FloorToInt((z+20)/70);if(!heap.TryGetValue(key,out var c))heap[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var q=Quaternion.Euler(0,turn,0);int k=c.v.Count;bool flip=luck.Next(2)==0;foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(x,lift,z)+q*new Vector3(a*w/2,0,b*d/2));c.uv.Add(new Vector2((cell%across+(flip?-a:a)*.49f+.5f)/across,(cell/across+b*.49f+.5f)/across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        bool Rail(float z,float r)=>new[]{38f,52,66,80}.Any(q=>Mathf.Abs(z-q)<3.6f+r);void Many(int n,int cell,float from,float to,float flat,float lift){for(int q=0,made=0;q<n*30&&made<n;q++){float x=V(-24,210),z=V(5,109),a=V(from,to);if(!Free(x,z,a*.45f)||Rail(z,a*.3f))continue;made++;Put(0,x,z,a,a*V(flat,flat+.25f),V(-22,22),cell,2,lift);}}
        Many(120,0,5,11,.5f,.030f);Many(150,3,4,9,.6f,.034f);Many(170,2,2.4f,5.4f,.7f,.040f);Many(60,1,1.6f,4,.7f,.044f);foreach(float z in new[]{38f,66,80})for(float x=-22;x<208;x+=V(9,15))Put(0,x,z+V(-1,1),V(3,5),V(2.4f,4),0,luck.Next(2)==0?1:3,2,.046f);
        foreach(var h in houses)for(int side=0;side<4;side++){bool ax=side<2;float len=ax?h.x1-h.x0:h.z1-h.z0;for(float s=1.5f;s<len;s+=V(3,5)){float x=ax?h.x0+s:side==2?h.x0-.9f:h.x1+.9f,z=!ax?h.z0+s:side==0?h.z0-.9f:h.z1+.9f;Put(0,x,z,ax?V(4,6):V(1.8f,2.8f),ax?V(1.8f,2.8f):V(4,6),V(-4,4),luck.Next(3)==0?2:3,2,.042f);}}
        for(int i=0;i<1500;i++){float x=V(-24,210),z=V(5,109);int k=luck.Next(12);float size=V(1.2f,2.8f);if(Free(x,z,size*.4f)&&!Rail(z,size*.2f))Put(1,x,z,size,size,V(0,360),(int)(k<3?Mark.Grass:k<5?Mark.Tuft:k<7?Mark.Pebbles:k<9?Mark.Cracks:k<10?Mark.Twigs:k<11?Mark.Litter:Mark.Leaves),4,.052f);}
        foreach(var post in Posts.Take(6))for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.2f){var p=Vector3.Lerp(a,b,d/n);if(Free(p.x,p.z,.9f))Put(1,p.x+V(-.5f,.5f),p.z+V(-.5f,.5f),1.8f,1.8f,Quaternion.LookRotation(b-a).eulerAngles.y,(int)Mark.Boots,4,.058f);}}
        for(int w=0;w<2;w++){var m=w==0?Flat("Dirt decals",DirtSheet(),Color.white,-54):Flat("Field decals",Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Field decals"),new Color(.82f,.70f,.60f),-50);foreach(var (key,c) in heaps[w].OrderBy(q=>q.Key)){var g=MeshObject("Ground marks "+w+" "+key,root,SaveMesh("VeinMarks"+w+" "+key,c.v,new[]{c.t},c.uv),m);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}}
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(params float[] q){var l=Smooth(L(q),3);foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*e*1.4f+Vector3.up*.060f;foreach(int w in new[]{-1,1}){v.Add(c+s*w*.3f);uv.Add(new Vector2(w<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}}
        Wheels(-24,16,10,17,40,23,80,28,118,24,129,20);Wheels(118,24,150,30,186,24,204,23);Wheels(-24,17.4f,0,22,30,24,60,24);Shape("Tyre marks",root,v,ix,Flat("Tyre marks",Taken("Assets/CampaignRedesign/ArcaneBreeze/Tyre tread.png","Tyre tread"),new Color(.10f,.05f,.04f,.55f),-46),uv);}
    }

    // ---- The train
    static void Crate(Transform root,Vector3 at,Vector3 size,string words,bool stops=true){var w=Wet("Crate boards",boards,.05f,new Color(.50f,.42f,.30f));var b=Small("Crate",at+Vector3.up*size.y/2,size,w,root);var lid=Small("Lid",at+Vector3.up*(size.y+.06f),new Vector3(size.x+.12f,.14f,size.z+.12f),Material("Crate lid",new Color(.22f,.19f,.15f)),root);if(words!=null){var t=Words(words,root,at+new Vector3(0,size.y*.5f,-size.z/2-.03f),Quaternion.identity,new Vector2(size.x,.8f),5.4f,new Color(.85f,.80f,.66f));var u=Words(words,root,at+new Vector3(0,size.y+.15f,0),Quaternion.Euler(90,0,0),new Vector2(size.x,.8f),5.4f,new Color(.85f,.80f,.66f));}if(stops)Hard("Crate",at+Vector3.up*size.y/2,size,0,decks);}
    static void Train()
    {
        var keepVeils=veils;var keepSolid=solid;var keepDress=dressing;
        for(int i=0;i<10;i++){float x=16+i*22+(i==9?2:0);var kind=new[]{Kind.Flat,Kind.Container,Kind.Boxcar,Kind.Tank,Kind.Boxcar,Kind.Container,Kind.Office,Kind.Flat,Kind.Boxcar,Kind.Engine}[i];wagons[i]=Wagon(kind,x,52,i==0?train:rest,i==2||i==8||i==4,i==5?BoxRed:i==1?BoxBlue:(Color?)null);if(i<9)Hard("Ground / wagon floor "+(i+1),new Vector3(x,Deck/2+.015f,52),new Vector3(20.06f,Deck+.03f,10.2f),0,decks);
            // Yellow plates between the wagons; the last one leads to the engine and is not walked.
            if(i<9){var g=Part("Train_Gangway","Train_Gangway",i==0?rest:wagons[i]);g.transform.position=new Vector3(x+11,-Sink,52);if(i<8)Hard("Ground / plate",new Vector3(x+11,Deck/2,52),new Vector3(2.1f,Deck,2.8f),0,decks);else Hard("Before the engine",new Vector3(x+11,2,52),new Vector3(2,4,9),0,decks);foreach(int s in new[]{-1,1})Hard("Between wagons",new Vector3(x+11,.6f,52+s*3.3f),new Vector3(1.8f,1.2f,3.6f),0,decks);}}
        LaunchWagon();
        // 3: the open boxcar.
        {var w=wagons[2];Crate(w,new Vector3(54.4f,Deck,54.2f),new Vector3(1.9f,1.5f,1.5f),"D-17");Crate(w,new Vector3(65.4f,Deck,54.2f),new Vector3(2.1f,1.6f,1.5f),"D-17");Crate(w,new Vector3(65.8f,Deck,49.8f),new Vector3(1.6f,1.4f,1.3f),null);padlockKey=Key(new Vector3(65.2f,Deck+1.76f,54.1f),w);}
        // 5: food, water and beds for five. The record lies under a padlock.
        {
            var w=wagons[4];var mat=Material("Mattress",new Color(.55f,.58f,.60f));var cover=Material("Blanket",new Color(.30f,.36f,.27f));for(int k=0;k<5;k++){float x=k<3?98.6f+k*2.6f:108.8f,z=k<3?54.2f:k==3?54.2f:49.9f;var size=k<3?new Vector3(2.3f,.34f,1.4f):new Vector3(2.4f,.34f,1.4f);Small("Bed "+(k+1),new Vector3(x,Deck+.3f,z),size,mat,w);Small("Blanket",new Vector3(x-.3f,Deck+.50f,z),new Vector3(size.x*.62f,.08f,size.z+.04f),cover,w);Hard("Bed",new Vector3(x,Deck+.4f,z),new Vector3(size.x,.8f,size.z),0,decks);}
            Crate(w,new Vector3(106.4f,Deck,54.1f),new Vector3(1.7f,1.3f,1.3f),"D-17");Crate(w,new Vector3(110.9f,Deck,54.2f),new Vector3(1.4f,1.9f,1.3f),"D-17");Crate(w,new Vector3(103.2f,Deck,49.8f),new Vector3(1.8f,1.2f,1.2f),"D-17");padlock=Small("Padlock",new Vector3(106.4f,Deck+1.1f,53.36f),new Vector3(.34f,.4f,.16f),Glow("Key brass",new Color(1,.78f,.30f),1.2f),w);recordThree=Small("Third record",new Vector3(106.3f,Deck+1.46f,53.9f),new Vector3(.8f,.05f,.9f),Material("Paper",new Color(.86f,.82f,.72f)),w);
            var lamp=Group("Hanging lamp",w);lamp.position=new Vector3(104,6.4f,52);Small("Cord",new Vector3(104,6.0f,52),new Vector3(.06f,.9f,.06f),Steel(),lamp);Small("Lamp",new Vector3(104,5.45f,52),new Vector3(.5f,.34f,.5f),Glow("Lamp warm",new Color(1,.80f,.46f),2.4f),lamp);hangingLamp=lamp;PoolLight(w,104,52,6.4f,2.9f,new Color(1,.70f,.38f,.42f));
        }
        foreach(var (x,z) in new[]{(97.6f,48.4f),(97.6f,55.6f)})Words("D-17",wagons[4],new Vector3(x+3,4.6f,z<52?48.68f:55.32f),Quaternion.Euler(0,z<52?0:180,0),new Vector2(5,1.8f),15,new Color(.90f,.84f,.68f));
        // 6: the red container and the wire of the office alarm.
        alarmLamp=Small("Alarm lamp",new Vector3(134.6f,Deck+1.95f,50.6f),new Vector3(.3f,.3f,.3f),Glow("Signal red",new Color(1,.10f,.06f),3),wagons[5]);Small("Alarm box",new Vector3(134.4f,Deck+1.3f,50.6f),new Vector3(.5f,1.2f,.9f),Steel(),wagons[5]);Hard("Alarm box",new Vector3(134.3f,Deck+1,50.6f),new Vector3(.6f,2,.9f),0,decks);
        // 4: the brake valve under the tank.
        brakeLamp=Small("Brake lamp",new Vector3(83.1f,Deck+1.0f,49.1f),new Vector3(.26f,.26f,.26f),Glow("Signal red",new Color(1,.10f,.06f),3),wagons[3]);Small("Brake valve",new Vector3(82.2f,Deck+.6f,49.15f),new Vector3(1.2f,.7f,.4f),Material("Gate red",new Color(.58f,.16f,.10f)),wagons[3]);
        Office();
        // 8: crates, and a barrier in front of them until the hunt.
        foreach(var (x,z,n) in new[]{(164f,55.2f,0),(175.4f,55,1),(170,48.8f,0),(177,49,1)}){var g=Prop(n==0?"SM_Prop_Crate_Stack_01":"SM_Prop_Pallet_Loaded_01",wagons[7],new Vector3(x,Deck,z),n*9,1.25f,false);var b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,Deck-b.min.y,z-b.center.z);b=Bounds(g);Hard("Freight",b.center,b.size,0,decks);}
        {var b=Group("Barrier",wagons[7]);b.position=new Vector3(159,Deck,52);var red=Material("Gate red",new Color(.58f,.16f,.10f));foreach(int s in new[]{-1,1})Small("Post",new Vector3(159,Deck+.8f,52+s*1.3f),new Vector3(.16f,1.6f,.16f),red,b);foreach(float y in new[]{.7f,1.3f})Small("Bar",new Vector3(159,Deck+y,52),new Vector3(.12f,.12f,2.6f),red,b);var stop=b.gameObject.AddComponent<NavMeshObstacle>();stop.shape=NavMeshObstacleShape.Box;stop.center=Vector3.up;stop.size=new Vector3(.8f,2.4f,3.4f);stop.carving=true;stop.enabled=false;b.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;barrier=b.gameObject;}
        // Red lights at the back of the second wagon: the last thing seen of the train.
        {var t=Group("Tail lights",wagons[1]);foreach(int s in new[]{-1,1}){Small("Tail light",new Vector3(27.0f,1.5f,52+s*3.6f),new Vector3(.2f,.5f,.5f),Glow("Signal red",new Color(1,.10f,.06f),3),t);halos.Add(Sprite("Tail halo",t,new Vector3(26.8f,1.5f,52+s*3.6f),4,Halo("Tail halo",new Color(1,.16f,.08f,.5f))));}tailLights=t.gameObject;}
        veils=keepVeils;solid=keepSolid;dressing=keepDress;
    }
    // What the long jobs are done on. Every spot has a small amber or red lamp that goes out when the work is finished.
    static readonly Dictionary<string,GameObject> jobLamps=new Dictionary<string,GameObject>();static Transform towerWheel;
    static void WorkProps()
    {
        jobLamps.Clear();var steel=Steel();var red=Material("Gate red",new Color(.58f,.16f,.10f));var amber=Glow("Job lamp amber",new Color(1,.66f,.16f),2.6f);var redLit=Glow("Signal red",new Color(1,.10f,.06f),3);
        for(int i=0;i<2;i++){var a=WireAt[i]+new Vector3(0,0,-1.1f);var g=Group("Cable post",dressing);g.position=a;Small("Post",a+Vector3.up*.7f,new Vector3(.2f,1.4f,.2f),steel,g);Small("Box",a+new Vector3(0,1.3f,.05f),new Vector3(.9f,.7f,.4f),Material("Lever grey",new Color(.48f,.48f,.47f)),g);jobLamps[VeinSite.WireBreak+(i+1)]=Small("Lamp",a+new Vector3(0,1.8f,0),Vector3.one*.28f,amber,g);Hard("Cable post",a+Vector3.up*.7f,new Vector3(.9f,1.4f,.4f),0,solid);}
        // A red wheel on the pipe of the water tower.
        {var a=WaterAt+new Vector3(-1.7f,0,0);var g=Group("Water pipe",dressing);g.position=a;Small("Pipe",a+Vector3.up*.9f,new Vector3(.4f,1.8f,.4f),steel,g);Small("Pipe",a+new Vector3(-2f,.3f,-.4f),new Vector3(4,.36f,.36f),steel,g);Hard("Water pipe",a+Vector3.up*.9f,new Vector3(.8f,1.8f,.8f),0,solid);var turn=Group("Turn",g);turn.SetPositionAndRotation(a+new Vector3(.45f,1.5f,0),Quaternion.Euler(0,90,0));towerWheel=Group("Wheel",turn);towerWheel.localPosition=Vector3.zero;for(int i=0;i<10;i++){float q=i*36*Mathf.Deg2Rad;var b=Small("Rim",Vector3.zero,new Vector3(.12f,.38f,.12f),red,towerWheel);b.transform.localPosition=new Vector3(Mathf.Cos(q)*.56f,Mathf.Sin(q)*.56f,0);b.transform.localRotation=Quaternion.Euler(0,0,i*36);}foreach(float q in new[]{0f,60,120}){var b=Small("Spoke",Vector3.zero,new Vector3(1.1f,.09f,.09f),red,towerWheel);b.transform.localPosition=Vector3.zero;b.transform.localRotation=Quaternion.Euler(0,0,q);}jobLamps[VeinSite.Water]=Small("Lamp",a+new Vector3(0,2.1f,0),Vector3.one*.28f,amber,g);}
        for(int i=0;i<3;i++){var c=CratesAt[i];jobLamps[VeinSite.Crates+(i+1)]=Small("Lamp",new Vector3(c.x+(i==2?1.9f:0),Dock+2.2f,c.z+(i==2?0:1.7f)),Vector3.one*.28f,amber,dressing);var b=BlocksAt[i];var block=Group("Wheel block",dressing);block.position=b;Small("Block",b+new Vector3(0,.3f,1.1f),new Vector3(1.1f,.6f,.7f),Material("Name board",new Color(.80f,.60f,.13f)),block);Small("Lamp",b+new Vector3(0,.78f,1.1f),Vector3.one*.28f,amber,block);jobLamps[VeinSite.Blocks+(i+1)]=block.gameObject;}
        jobLamps[VeinSite.Points]=Small("Points lamp",PointsAt+new Vector3(.7f,.9f,1.2f),Vector3.one*.28f,amber,dressing);
        {var w=wagons[6];Small("Safe",new Vector3(145.4f,Deck+1.85f,49.6f),new Vector3(1.5f,1.4f,1.0f),Material("Safe",new Color(.20f,.24f,.22f)),w);Small("Safe handle",new Vector3(145.4f,Deck+1.85f,50.16f),new Vector3(.5f,.1f,.12f),Material("Key",new Color(.75f,.66f,.40f)),w);jobLamps[VeinSite.Safe]=Small("Safe lamp",new Vector3(145.4f,Deck+2.7f,49.9f),Vector3.one*.22f,redLit,w);}
        foreach(var (id,at,s,wag) in new[]{(VeinSite.Brakes2,Brakes2At,1f,5),(VeinSite.Brakes3,Brakes3At,-1f,1)}){var g=Group("Brake valve",wagons[wag]);g.position=new Vector3(at.x,Deck,at.z+s*1.15f);Small("Valve",g.position+Vector3.up*.6f,new Vector3(1.2f,.7f,.3f),red,g);jobLamps[id]=Small("Lamp",g.position+Vector3.up*1.1f,Vector3.one*.26f,redLit,g);}
        for(int i=0;i<2;i++){var c=ChainsAt[i];var g=Group("Safety chain",wagons[0]);g.position=new Vector3(c.x+1.8f,Deck,c.z);for(int k=0;k<5;k++)Small("Link",g.position+new Vector3(k*.34f-.5f,.18f+.12f*Mathf.Abs(k-2),0),new Vector3(.3f,.14f,.14f),Material("Lever grey",new Color(.48f,.48f,.47f)),g);Small("Lamp",g.position+Vector3.up*.7f,Vector3.one*.24f,redLit,g);jobLamps[VeinSite.Chains+(i+1)]=g.gameObject;}
    }
    static void PoolLight(Transform root,float x,float z,float rx,float rz,Color c){var g=PoolAt(root,new Vector3(x,0,z),rx,rz,Additive("Light "+ColorUtility.ToHtmlStringRGBA(c),AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),c));g.transform.position=new Vector3(x,Deck+.09f,z);}
    static void LaunchWagon()
    {
        // Octane's launch: the same boat as in LARYNX LABYRINTH, on two blocks, half under a cover.
        var w=wagons[0];var boat=Prop("SM_Veh_Boat_01",w,Vector3.zero,0,1,false);boat.name="Octane’s launch";var b=Bounds(boat);if(b.size.z>b.size.x){boat.transform.rotation=Quaternion.Euler(0,90,0);b=Bounds(boat);}boat.transform.localScale*=12.6f/b.size.x;b=Bounds(boat);boat.transform.position+=new Vector3(12.4f-b.center.x,Deck+.55f-b.min.y,52-b.center.z);b=Bounds(boat);foreach(float x in new[]{9f,15})Small("Block",new Vector3(x,Deck+.4f,52),new Vector3(1.0f,.8f,4.2f),Wet("Sleeper wood",boards,.04f,new Color(.36f,.27f,.21f)),w);
        var p=new Pile();var canvas=Material("Boat cover",new Color(.29f,.33f,.24f),false,true);float left=b.min.x-.2f,right=b.center.x-.6f,top=b.min.y+Mathf.Min(b.size.y,3.4f),side=b.extents.z+.25f;var rows=6;for(int i=0;i<rows;i++){float x0=Mathf.Lerp(left,right,i/(float)rows)-12.4f,x1=Mathf.Lerp(left,right,(i+1f)/rows)-12.4f;float y0=top+.25f*Mathf.Sin(i*1.9f),y1=top+.25f*Mathf.Sin((i+1)*1.9f);foreach(int s in new[]{-1,1}){var a=new Vector3(x0,y0,0);var c=new Vector3(x1,y1,0);var d=new Vector3(x1,y1-1.5f,s*side*(1-.06f*i));var e=new Vector3(x0,y0-1.5f,s*side*(1-.06f*i));p.Face(canvas,a,c,d,e);p.Face(canvas,e,d,d+Vector3.down*.8f,e+Vector3.down*.8f);}}var g=p.Make("Boat cover",w);g.transform.position=new Vector3(12.4f,0,52);g.isStatic=false;
        Hard("Octane’s launch",new Vector3(b.center.x,Deck+1.6f,52),new Vector3(b.size.x,3.2f,b.size.z),0,decks);recordOne=Small("First record",new Vector3(15,Deck+.05f,47.5f),new Vector3(.9f,.05f,.7f),Material("Paper",new Color(.86f,.82f,.72f)),w);Words("D-17",w,new Vector3(16,1.45f,47.12f),Quaternion.identity,new Vector2(4,1.2f),9,new Color(.90f,.84f,.68f));
        File.WriteAllText(Evidence+"/boat.txt","boat "+b.min.ToString("F2")+" to "+b.max.ToString("F2")+"\n");
    }
    static void Office()
    {
        var w=wagons[6];var wood=Wet("Office wood",boards,.10f,new Color(.40f,.27f,.18f));Small("Desk",new Vector3(150.6f,Deck+1.15f,54.2f),new Vector3(3.8f,.16f,1.4f),wood,w);foreach(float x in new[]{149.0f,152.2f})Small("Desk leg",new Vector3(x,Deck+.55f,54.2f),new Vector3(.3f,1.1f,1.2f),wood,w);Hard("Desk",new Vector3(150.6f,Deck+.7f,54.3f),new Vector3(3.8f,1.4f,1.3f),0,decks);
        ledgerBook=Small("Route ledger",new Vector3(149.9f,Deck+1.27f,54),new Vector3(.9f,.12f,1.0f),Material("Ledger red",new Color(.45f,.13f,.10f)),w);var radio=Prop("SM_Prop_Radio_01",w,new Vector3(151.6f,Deck+1.23f,54.3f),180,1.7f,false);radio.name="Office radio";radioLamp=Small("Radio lamp",new Vector3(151.3f,Deck+1.75f,53.75f),new Vector3(.18f,.18f,.18f),Glow("Signal red",new Color(1,.10f,.06f),3),w);Small("Desk lamp",new Vector3(149.1f,Deck+1.5f,54.4f),new Vector3(.18f,.55f,.18f),Glow("Lamp warm",new Color(1,.80f,.46f),2.4f),w);
        var p=new Pile();var tones=new[]{Material("File red",new Color(.42f,.20f,.14f)),Material("File green",new Color(.25f,.32f,.24f)),Material("File tan",new Color(.58f,.44f,.26f))};var l=new System.Random(6);foreach(float x0 in new[]{-6.6f,-2.6f}){for(int y=0;y<4;y++){p.Box(wood,x0+1.6f,.3f+y*1.05f,2.45f,3.4f,.1f,.9f);if(y<3)for(float x=x0+.1f;x<x0+3.1f;x+=.34f)if(l.Next(6)>0)p.Box(tones[l.Next(3)],x+.1f,.35f+y*1.05f+.4f,2.45f,.26f,U(l,.62f,.82f),.7f);}foreach(float e in new[]{0f,3.3f})p.Box(wood,x0+e-.05f,1.8f,2.45f,.12f,3.6f,.9f);Hard("Shelf",new Vector3(148+x0+1.6f,Deck+1.8f,54.45f),new Vector3(3.5f,3.6f,1),0,decks);}
        p.Box(wood,-1.4f,.6f,-2.35f,3.2f,1.2f,.9f);p.Box(tones[2],-1.8f,1.35f,-2.35f,1.0f,.3f,.7f);Hard("Cabinet",new Vector3(146.6f,Deck+.6f,49.65f),new Vector3(3.2f,1.2f,.9f),0,decks);var g=p.Make("Office shelves",w);g.transform.position=new Vector3(148,Deck,52);g.isStatic=false;Words("VEIN",w,new Vector3(153.9f,Deck+3.7f,54.95f),Quaternion.identity,new Vector2(4,1.2f),11,new Color(.80f,.74f,.52f));PoolLight(w,150,52,6,2.9f,new Color(1,.82f,.52f,.42f));PoolLight(w,144,52,5,2.9f,new Color(1,.82f,.52f,.30f));
        // Light from the windows falls on both steps.
        foreach(float z in new[]{48.1f,55.9f})for(int i=0;i<5;i++)PoolLight(w,143+i*2.6f,z,1.3f,.9f,new Color(1,.80f,.48f,.34f));
    }

    // ---- Hills that never come nearer
    static void Horizon()
    {
        var far=Group("Horizon",world);var rock=new[]{Material("Granite",new Color(.215f,.215f,.225f)),Material("Granite pale",new Color(.285f,.28f,.285f))};
        foreach(var (x,z,rx,ry,rz,s) in new[]{(60f,310f,62f,64f,46f,1),(190,330,88,86,60,2),(330,300,74,70,54,3),(-80,330,70,46,52,4),(-210,260,60,54,48,5),(455,270,80,92,60,6),(255,390,120,60,60,7),(20,-260,80,40,50,8),(260,-280,90,56,60,9)})
        {
            var v=ball.ToList();var f=ballFaces.ToList();{var known=new Dictionary<(int,int),int>();int Mid(int a,int b){var k=(Mathf.Min(a,b),Mathf.Max(a,b));if(known.TryGetValue(k,out int m))return m;v.Add(((v[a]+v[b])/2).normalized);return known[k]=v.Count-1;}var o=new List<int>();for(int i=0;i<f.Count;i+=3){int a=f[i],b=f[i+1],c=f[i+2],d=Mid(a,b),e=Mid(b,c),h=Mid(c,a);o.AddRange(new[]{a,d,h,b,e,d,c,h,e,d,e,h});}f=o;}
            var l=new System.Random(s*31);var shaped=v.Select(q=>{float k=1+U(l,-.07f,.07f)+.10f*Mathf.Sin(q.x*4+s)+.08f*Mathf.Cos(q.z*5+s*2);var r=new Vector3(q.x*rx,(q.y>0?Mathf.Pow(q.y,.72f):q.y*.3f)*ry,q.z*rz)*k;return r;}).ToArray();var fv=new List<Vector3>();var ft=new[]{new List<int>(),new List<int>()};for(int i=0;i<f.Count;i+=3){var a=shaped[f[i]];var b=shaped[f[i+1]];var c=shaped[f[i+2]];if(a.y<-2&&b.y<-2&&c.y<-2)continue;int k=fv.Count;fv.AddRange(new[]{a,b,c});ft[l.Next(3)==0?1:0].AddRange(new[]{k,k+1,k+2});}
            var g=MeshObject("Granite hill "+s,far,SaveMesh("VeinHill "+s,fv,ft),rock);g.transform.position=new Vector3(x,-6,z);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    // ---- What slides past
    static RollingScenery Roll(string name,GameObject[] what,int count,float length,float first){var root=Group(name,world);var r=root.gameObject.AddComponent<RollingScenery>();r.length=length;r.first=first;var one=Group("Stretch 1",root);foreach(var g in what)g.transform.SetParent(one,true);var all=new List<Transform>{one};for(int i=1;i<count;i++){var c=Object.Instantiate(one.gameObject,root).transform;c.name="Stretch "+(i+1);all.Add(c);}r.tiles=all.ToArray();for(int i=0;i<count;i++)all[i].localPosition=new Vector3(first+i*length,0,0);return r;}
    static void Rolling()
    {
        const float Long=144;var hold=Group("Growing",null);var l=new System.Random(77);
        // Palm bush: nothing stands nearer than 12 units to the train.
        {
            var made=new List<GameObject>();var stand=new List<Vector2>();for(int k=0;k<3000&&stand.Count<62;k++){float x=R(0,Long),z=R(-34,150);if(z>31&&z<67)continue;var p=new Vector2(x,z);if(stand.Any(q=>{var d=q-p;d.x=Mathf.Min(Mathf.Abs(d.x),Long-Mathf.Abs(d.x));return d.sqrMagnitude<44;}))continue;stand.Add(p);var n=Bushland[k%Bushland.Length];made.Add(Plant(n,hold,x,z,Tall(n)));}
            for(int i=0;i<90;i++){float x=R(0,Long),z=R(10,96);if(z>45&&z<59)continue;made.Add(Plant("SM_Env_Grass_01",hold,x,z,R(.7f,1.7f)));}
            var trees=Merge("Moving bush",world,made,false);var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();Quad(v,t,uv,0,-290,Long,560,0,24);var ground=Shape("Moving earth",world,v,t,Wet("Red earth",earthPic,.04f),uv);var olive=Olive(world,l,16,Long-16,-60,200,16,(x,z)=>z<40||z>64,"Moving olive ground");var line=Rails("Moving track",world,-trackFrom,(int)Long/8,52);
            var dirt=new List<Vector3>();var dt=new List<int>();var du=new List<Vector2>();for(int i=0;i<40;i++){float x=U(l,4,Long-4),z=U(l,16,90),a=U(l,4,9);if(z>47&&z<57)continue;int k=dirt.Count;int cell=l.Next(2)==0?3:0;foreach(var (p,q) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){dirt.Add(new Vector3(x+p*a/2,.02f,z+q*a*.3f));du.Add(new Vector2((cell%2+p*.49f+.5f)/2,(cell/2+q*.49f+.5f)/2));}dt.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}var marks=Shape("Moving dust",world,dirt,dt,Flat("Dirt decals",DirtSheet(),Color.white,-54),du);
            bush=Roll("Palm bush going by",new[]{trees,ground,olive,line,marks},5,Long,-200).transform;
        }
        // The low bridge over the brown river. Banks and trees far to the north.
        {
            const float Tile=72;var root=Group("Bridge",null);var list=new List<GameObject>();for(int i=0;i<2;i++){var g=Part("Train_Bridge_36m","Train_Bridge_36m",root);g.transform.position=new Vector3(i*36-g.GetComponent<MeshFilter>().sharedMesh.bounds.min.x*0,-Sink,52);list.Add(g);}float from=list.Min(g=>Bounds(g).min.x);var bridge=Merge("Moving bridge",world,list,true);bridge.transform.position=new Vector3(-from,0,0);Object.DestroyImmediate(root.gameObject);var line=Rails("Moving bridge track",world,-trackFrom,9,52);
            var made=new List<GameObject>();for(int i=0;i<15;i++){var n=Bushland[i%7];made.Add(Plant(n,hold,R(1,Tile-1),R(196,230),Tall(n)*1.25f,-1.5f));}var trees=Merge("Moving far bank trees",world,made,false);
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();void Strip(float z0,float y0,float z1,float y1){int k=v.Count;foreach(var (x,z,y) in new[]{(0f,z0,y0),(0,z1,y1),(Tile,z1,y1),(Tile,z0,y0)}){v.Add(new Vector3(x,y,z));uv.Add(new Vector2(x,z)/24);}t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}Strip(168,-10,186,-3);Strip(186,-3,196,-1.5f);Strip(196,-1.5f,560,0);var bank=Shape("Moving far bank",world,v,t,Wet("Red earth",earthPic,.04f),uv);
            var rv=new List<Vector3>();var rt=new List<int>();for(int i=0;i<95;i++){float x=U(l,3,Tile-3),z=U(l,-70,160),a=U(l,1.4f,4.6f);Quad(rv,rt,null,x-a/2,z-.09f,x+a/2,z+U(l,.05f,.16f),-9.28f,1);}var ripples=Shape("Moving ripples",world,rv,rt,Material("River glint",new Color(.62f,.52f,.41f)));
            river=Roll("River going by",new[]{bridge,line,trees,bank,ripples},9,Tile,-190).transform;var water=Slab("River",-420,-360,640,176,-9.34f,40,Wet("Brown river",Mottled("River water",new Color(.70f,.68f,.66f),new Color(1,1,1),0,9),.40f,new Color(.52f,.385f,.27f)));water.transform.SetParent(river,true);water.isStatic=false;
        }
        Object.DestroyImmediate(hold.gameObject);bush.gameObject.SetActive(false);river.gameObject.SetActive(false);
    }

    // ---- Moonlight
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;var sun=Group("Moon",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(47,-34,0);sun.color=new Color(.84f,.90f,1);sun.intensity=1.5f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;{var u=sun.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;sun.shadowBias=.35f;sun.shadowNormalBias=.35f;}RenderSettings.sun=sun;
        var grey=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=grey;RenderSettings.fogDensity=.0031f;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.45f,.52f);RenderSettings.ambientEquatorColor=new Color(.33f,.33f,.36f);RenderSettings.ambientGroundColor=new Color(.20f,.16f,.14f);
        string path=Folder+"/Vein grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(.30f);c.contrast.Override(11);c.saturation.Override(4);c.colorFilter.Override(new Color(1,.99f,.98f));EditorUtility.SetDirty(c);}if(!profile.TryGet<UnityEngine.Rendering.Universal.Vignette>(out var edge)){edge=profile.Add<UnityEngine.Rendering.Universal.Vignette>();AssetDatabase.AddObjectToAsset(edge,profile);}edge.active=true;edge.intensity.Override(.28f);edge.smoothness.Override(.55f);edge.color.Override(Color.black);EditorUtility.SetDirty(edge);if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(-2);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=grey;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void Ways(int phase){if(yard==null){world=Named(World);yard=world.Find("Yard");train=world.Find("Train");bush=world.Find("Palm bush going by");river=world.Find("River going by");}yard.gameObject.SetActive(phase==0);bush.gameObject.SetActive(phase==1);river.gameObject.SetActive(phase==2);}
    static void CaptureLook()
    {
        yard=null;Ways(0);void Face(Vector3 eye){foreach(var g in world.GetComponentsInChildren<Transform>())if(g.name.EndsWith("halo"))g.rotation=Quaternion.LookRotation(g.position-eye);}
        var glow=All<VeinSite>().FirstOrDefault()?.glow;Face(new Vector3(230,40,8));Capture("after-reference-view",new Vector3(238,34,4),new Vector3(120,2,62),false,0,46);float thick=RenderSettings.fogDensity;RenderSettings.fogDensity=0;Capture("after-map",new Vector3(93,180,57),new Vector3(93,0,57),true,68);RenderSettings.fogDensity=thick;Face(new Vector3(-34,20,-2));Capture("look-west",new Vector3(-34,18,0),new Vector3(60,6,60),false,0,50);
        foreach(var (n,p,way) in new[]{("start",Start,0),("launch",LaunchAt,0),("tower",KeyAt,0),("signal",SignalAt,0),("south",new Vector3(60,0,45),0),("between",new Vector3(62,0,59.6f),0),("second",new Vector3(40,0,73),0),("goods",SecondAt,0),("points",PointsAt,0),("climb",BoardAt,0),("deck",new Vector3(23,0,50),1),("boxcar",PadlockAt,1),("tank",new Vector3(82,0,56),1),("d17",ThirdAt,1),("wire",AlarmAt,1),("ledger",LedgerAt,1),("office-north",new Vector3(148,0,56),1),("river",BrakesAt,2),("pin",PinAt,2),("river-office",LedgerAt,2)})
        {
            Ways(way);var at=new Vector3(p.x,H(p.x,p.z),p.z);var focus=at+Vector3.up*1.5f;var eye=focus+Behind;if(glow!=null)glow.transform.position=at+new Vector3(0,4.6f,-1.2f);Face(eye);var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,at+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,at+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
        Ways(0);
    }
}
