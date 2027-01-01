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

// The container yard on the lagoon, the jetty, and the streets beside it. X runs east and Z north, as in the brief.
public static partial class CrypticReconstruction
{
    static readonly Vector3 Start=new Vector3(-20.4f,0,16),RegisterAt=new Vector3(2.4f,0,88),CutAt=new Vector3(121.5f,0,91.4f),ChainAt=new Vector3(44,0,2.6f),WinchAt=new Vector3(58,0,4.6f),JettyAt=new Vector3(44,0,-50.4f),GateAt=new Vector3(149.4f,0,66),OutsideAt=new Vector3(156,0,65.6f),MessageAt=new Vector3(-5.6f,0,79.2f),ExitAt=new Vector3(257.4f,0,76.6f),BusAt=new Vector3(262.4f,0,81.4f);
    static readonly Vector3[] AlarmAt={new Vector3(31.5f,0,48.6f),new Vector3(81.6f,0,31),new Vector3(104.8f,0,48.6f)};
    // Where a seal is read, and where the container stands. The third is the real one.
    static readonly (Vector3 seal,Vector3 box,float yaw,string number,string shape,int notches)[] D17={(new Vector3(-8,0,49),new Vector3(-8,0,58),90,"6184","Triangle",2),(new Vector3(87,0,7),new Vector3(96,0,7),180,"6184","Circle",3),(new Vector3(57,0,92),new Vector3(48,0,92),0,"6184","Triangle",3),(new Vector3(134,0,27),new Vector3(134,0,36),90,"6148","Triangle",3),(new Vector3(99,0,92),new Vector3(108,0,92),180,"6184","Triangle",4)};
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(12,0,86.4f),new Vector3(0,0,2.6f),0),(new Vector3(72.6f,0,49.2f),new Vector3(0,0,-2.6f),0),(new Vector3(126,0,8),new Vector3(0,0,2.8f),0),(new Vector3(146,0,84),new Vector3(0,0,-2.8f),0),(new Vector3(172,0,76),new Vector3(0,0,-2.8f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("seal 1",D17[0].seal),("seal 2",D17[1].seal),("seal 3",D17[2].seal),("seal 4",D17[3].seal),("seal 5",D17[4].seal),("register",RegisterAt),("cutters",CutAt),("alarm 1",AlarmAt[0]),("alarm 2",AlarmAt[1]),("alarm 3",AlarmAt[2]),("winch",WinchAt),("jetty mouth",ChainAt),("end of the jetty",JettyAt),("small gate",GateAt),("message",MessageAt),("outside the gate",OutsideAt),("way out",ExitAt)};
    static bool InStreet(float x)=>x>152.4f;
    static float H(float x,float z)=>0;
    const float Sea=-2.3f;

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();houses.Clear();square=null;jobLamps.Clear();afloat.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/CrypticRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);veils=Group("Camera volumes",world);
            foreach(var step in new Action[]{Pictures,Ground,Quay,YardWall,Containers,SealedContainers,Office,Yardwork,Jetty,Street,Palms,Lagoon,Marks,Hiding,Flatten,Lighting,Bake,Populate,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/CrypticRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    static void Bases(){if(!All<MissionOccluders>().Any(c=>c.entries.Length>0))return;CampaignSeeThroughSetup.AddBases("CRYPTIC AIRFLOW");}

    static Texture2D boards,slab,sand,metal;
    static void Pictures()
    {
        Sphere();slab=Grain("Yard concrete",new Color(.47f,.47f,.46f),new Color(.62f,.62f,.60f),.25f,.75f,18);sand=Grain("Pale sand",new Color(.53f,.445f,.325f),new Color(.69f,.595f,.45f),.35f,.12f,19);
        boards=Made("Old boards","1",512,false,(u,w)=>{int row=(int)(w*10);float shift=Rnd(row,3,51),joint=Mathf.Repeat(w*10,1)<.05f||Mathf.Repeat(u*2+shift,1)<.008f?.5f:1;float grain=Wave(u,Mathf.Repeat(w*3+shift,1),60,52)*.16f;var c=Color.white*(.66f+.16f*Rnd(row,(int)(u*2+shift),54)+grain)*joint;c.a=1;return c;});
        // Paint on steel: sun-bleached, with dust below and rust where it was knocked.
        metal=Made("Container paint","1",512,false,(u,w)=>{float k=Wave(u,w,4,31)*.5f+Wave(u,w,15,32)*.3f+Wave(u,w,60,33)*.2f;var c=Color.white*(.84f+.24f*k);float rust=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.70f,.80f,Wave(u,w,9,34)*.55f+Wave(u,w,38,35)*.45f));c=Color.Lerp(c,new Color(.47f,.30f,.20f),rust*.75f);c.a=1;return c;});
        PlasterAndZinc();LightPictures();Painted("Soft glow",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),2.2f);});
    }
    static GameObject Small(string name,Vector3 at,Vector3 size,Material m,Transform parent){var g=Box(name,parent,Vector3.zero,size,m);g.transform.position=at;g.isStatic=false;return g;}
    // Many copies become one mesh.
    static GameObject Merge(string name,Transform parent,IEnumerable<GameObject> from,bool shadow)
    {
        var by=new Dictionary<Material,(List<Vector3> v,List<Vector3> n,List<Vector2> uv,List<int> t)>();foreach(var f in from.SelectMany(g=>g.GetComponentsInChildren<MeshFilter>())){var r=f.GetComponent<MeshRenderer>();if(r==null||!r.enabled||f.sharedMesh==null)continue;var m=f.sharedMesh;var vs=m.vertices;var ns=m.normals;var us=m.uv;var x=f.transform.localToWorldMatrix;bool flip=x.determinant<0;for(int s=0;s<m.subMeshCount;s++){var mat=r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)];if(mat==null)continue;if(!by.TryGetValue(mat,out var o))by[mat]=o=(new List<Vector3>(),new List<Vector3>(),new List<Vector2>(),new List<int>());var known=new Dictionary<int,int>();var tri=m.GetTriangles(s);for(int i=0;i<tri.Length;i++){int q=tri[flip?i-i%3+2-i%3:i];if(!known.TryGetValue(q,out int k)){known[q]=k=o.v.Count;o.v.Add(x.MultiplyPoint3x4(vs[q]));o.n.Add(ns.Length>0?x.MultiplyVector(ns[q]).normalized:Vector3.up);o.uv.Add(us.Length>0?us[q]:Vector2.zero);}o.t.Add(k);}}}
        var keys=by.Keys.ToArray();var all=new Mesh{name=name,indexFormat=by.Values.Sum(q=>q.v.Count)>65000?IndexFormat.UInt32:IndexFormat.UInt16};all.SetVertices(keys.SelectMany(q=>by[q].v).ToList());all.SetNormals(keys.SelectMany(q=>by[q].n).ToList());all.SetUVs(0,keys.SelectMany(q=>by[q].uv).ToList());all.subMeshCount=keys.Length;int at=0;for(int i=0;i<keys.Length;i++){all.SetTriangles(by[keys[i]].t.Select(q=>q+at).ToArray(),i);at+=by[keys[i]].v.Count;}all.RecalculateBounds();
        foreach(var g in from.ToArray())Object.DestroyImmediate(g);string path=Folder+"/"+Safe(name)+".mesh";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null){AssetDatabase.CreateAsset(all,path);old=all;}else{old.Clear();EditorUtility.CopySerialized(all,old);Object.DestroyImmediate(all);EditorUtility.SetDirty(old);}var made=MeshObject(name,parent,old,keys);if(!shadow)made.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return made;
    }

    // ---- Ground
    static readonly (float x,float z)[] Coast={(152.9f,38),(172,22),(196,26),(236,38.5f),(276,41),(430,46),(640,60)};
    static float CoastAt(float x){for(int i=1;i<Coast.Length;i++)if(x<=Coast[i].x)return Mathf.Lerp(Coast[i-1].z,Coast[i].z,Mathf.InverseLerp(Coast[i-1].x,Coast[i].x,x));return Coast[Coast.Length-1].z;}
    static void Ground()
    {
        var con=Wet("Yard concrete",slab,.06f);var earth=Wet("Pale sand",sand,.03f);Slab("Yard floor",-22,0,152.4f,102,0,14,con);
        // Sand: north of the wall, and east of it down to the water. It runs on under the water, darker where it is wet.
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();void Patch(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=v.Count;foreach(var q in new[]{a,b,c,d}){v.Add(q);uv.Add(new Vector2(q.x,q.z)/16);}t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        Quad(v,t,uv,-420,102,152.9f,560,-.01f,16);Patch(new Vector3(-420,-5,84),new Vector3(-420,-.01f,102),new Vector3(-22,-.01f,102),new Vector3(-22,-5,84));
        for(int i=1;i<Coast.Length;i++){var (x0,z0)=Coast[i-1];var (x1,z1)=Coast[i];Patch(new Vector3(x0,0,z0),new Vector3(x0,0,560),new Vector3(x1,0,560),new Vector3(x1,0,z1));Patch(new Vector3(x0,-5,z0-22),new Vector3(x0,0,z0),new Vector3(x1,0,z1),new Vector3(x1,-5,z1-22));}Shape("Sand",dressing,v,t,earth,uv);
        Hard("Ground / yard",new Vector3(65.2f,-.5f,51),new Vector3(175.4f,1,103));Hard("Ground / jetty",new Vector3(44,-.5f,-25),new Vector3(5.4f,1,51));Hard("Ground / end of the jetty",new Vector3(44,-.5f,-52),new Vector3(13,1,6.4f));Hard("Ground / street",new Vector3(212,-.5f,70),new Vector3(119.4f,1,100));
    }
    static void Quay()
    {
        var p=new Pile();var con=Slabs();var dark=Material("Wet wall",new Color(.20f,.22f,.20f));var yellow=Material("Bollard",new Color(.78f,.60f,.16f));
        void Edge(float x0,float z0,float x1,float z1){bool a=x1-x0>z1-z0;float cx=(x0+x1)/2,cz=(z0+z1)/2;p.Box(con,cx,-.7f,cz,a?x1-x0:1.1f,1.56f,a?1.1f:z1-z0);p.Box(dark,cx,-3,cz,a?x1-x0:1,3.2f,a?1:z1-z0);}
        Edge(-22.6f,0,-22,13.6f);Edge(-22.6f,18.4f,-22,102);Edge(-23,-.5f,41.3f,0);Edge(46.7f,-.5f,153,0);Edge(152.4f,-.5f,153,41);
        for(float x=-16;x<150;x+=16)if(Mathf.Abs(x-44)>5){p.Box(yellow,x,.42f,.9f,.6f,.7f,.6f);p.Box(yellow,x,.8f,.9f,.9f,.2f,.9f);Round("Bollard",x,.9f,.4f);}for(float z=26;z<80;z+=16){p.Box(yellow,-21,.42f,z,.6f,.7f,.6f);p.Box(yellow,-21,.8f,z,.9f,.2f,.9f);Round("Bollard",-21,z,.4f);}
        // Old tyres along the quay.
        var tyre=Material("Tyre",new Color(.10f,.10f,.10f));for(float x=-12;x<150;x+=12)if(Mathf.Abs(x-44)>6)p.Box(tyre,x,-.9f,-1.1f,1.3f,1.3f,.3f);for(float z=22;z<98;z+=12)p.Box(tyre,-23.1f,-.9f,z,.3f,1.3f,1.3f);
        // The landing steps in the west.
        for(int i=0;i<6;i++)p.Box(con,-22.9f-i*.75f,-.25f-i*.5f-1,16,.78f,.5f+2,4.6f);p.Make("Quay",dressing);
        foreach(var (c,s) in new[]{(new Vector3(-22.4f,3,51),new Vector3(.8f,7,104)),(new Vector3(9.2f,3,-.5f),new Vector3(64.2f,7,1)),(new Vector3(99.8f,3,-.5f),new Vector3(106.2f,7,1)),(new Vector3(152.8f,3,20),new Vector3(.8f,7,42)),(new Vector3(41,3,-24.6f),new Vector3(.6f,7,49)),(new Vector3(47,3,-24.6f),new Vector3(.6f,7,49)),(new Vector3(39.4f,3,-49.2f),new Vector3(3.6f,7,.6f)),(new Vector3(48.6f,3,-49.2f),new Vector3(3.6f,7,.6f)),(new Vector3(37.6f,3,-52.3f),new Vector3(.6f,7,7)),(new Vector3(50.4f,3,-52.3f),new Vector3(.6f,7,7)),(new Vector3(44,3,-55.2f),new Vector3(13,7,.6f))})Hard("Edge of the quay",c,s,0,walls);
    }
    static Transform mainGate,smallGate;
    static readonly Color WallCream=new Color(.80f,.72f,.56f),WallGreen=new Color(.28f,.42f,.30f),GateBlue=new Color(.18f,.33f,.48f);
    static void YardWall()
    {
        var p=new Pile();var cream=Painted(WallCream);var green=Painted(WallGreen);var cap=Slabs();
        void Run(float x0,float z0,float x1,float z1){bool a=x1-x0>z1-z0;float cx=(x0+x1)/2,cz=(z0+z1)/2,len=a?x1-x0:z1-z0;p.Box(green,cx,.75f,cz,a?len:.56f,1.5f,a?.56f:len);p.Box(cream,cx,2.55f,cz,a?len:.5f,2.1f,a?.5f:len);p.Box(cap,cx,3.66f,cz,a?len:.74f,.14f,a?.74f:len);int n=Mathf.Max(1,Mathf.RoundToInt(len/7));for(int i=0;i<=n;i++){float q=i/(float)n;p.Box(cream,a?Mathf.Lerp(x0,x1,q):cx,1.95f,a?cz:Mathf.Lerp(z0,z1,q),.9f,3.9f,.9f);}Hard("Yard wall",new Vector3(cx,3,cz),new Vector3(a?len:.7f,6,a?.7f:len),0,walls);}
        Run(-22.4f,102.4f,21.6f,102.4f);Run(30.4f,102.4f,152.4f,102.4f);Run(152.4f,41,152.4f,64.2f);Run(152.4f,67.8f,152.4f,102.4f);p.Make("Yard wall",dressing);
        GameObject Bars(string name,float w,Transform hold){var q=new Pile();var blue=Material("Gate blue",GateBlue);q.Box(blue,w/2,.25f,0,w,.18f,.16f);q.Box(blue,w/2,3.3f,0,w,.18f,.16f);q.Box(blue,w/2,1.7f,0,w,.14f,.14f);int n=Mathf.RoundToInt(w/.42f);for(int i=0;i<=n;i++)q.Box(blue,w*i/n,1.75f,0,.09f,3.2f,.09f);var g=q.Make(name,hold);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;return g;}
        mainGate=Group("Main gate",world);mainGate.position=new Vector3(21.8f,0,102.9f);Bars("Main gate",8.5f,mainGate);smallGate=Group("Small gate",world);smallGate.SetPositionAndRotation(new Vector3(152.4f,0,67.6f),Quaternion.Euler(0,90,0));Bars("Small gate",3.2f,smallGate);
        foreach(var t in new[]{mainGate,smallGate})foreach(var q in t.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;Hard("Main gate",new Vector3(26,3,102.6f),new Vector3(9,6,.8f),0,walls);
    }

    // ---- Containers: one drawn steel box for all of them, in six colours
    const float Long=14.3f,Wide=5.8f,BoxTop=5.9f;
    static Mesh closedBox;static Material steelBars;
    static Material Paint(Color c,string name){var m=Wet("Container "+name,metal,.16f,c);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;}
    static Material Colour(char c)=>c switch{'R'=>Paint(new Color(.60f,.205f,.16f),"red"),'B'=>Paint(new Color(.17f,.345f,.50f),"blue"),'G'=>Paint(new Color(.30f,.355f,.21f),"green"),'O'=>Paint(new Color(.84f,.56f,.20f),"orange"),_=>Paint(new Color(.72f,.73f,.71f),"grey")};
    static void Steelwork(Pile p,Material paint,Material bars,bool open)
    {
        // Ribbed sheet, seen from outside; the frame stands a little proud of it.
        void Sheet(Quaternion q,float off,float len){const float step=.95f;int n=Mathf.RoundToInt((len-.5f)/step);float s=(len-.5f)/n;for(int i=0;i<n;i++){float x=-len/2+.25f+i*s;var line=new[]{(x,off),(x+s*.37f,off),(x+s*.5f,off-.17f),(x+s*.87f,off-.17f),(x+s,off)};for(int k=1;k<line.Length;k++){var (a,da)=line[k-1];var (b,db)=line[k];p.Face(paint,q*new Vector3(a,.3f,-da),q*new Vector3(a,BoxTop-.3f,-da),q*new Vector3(b,BoxTop-.3f,-db),q*new Vector3(b,.3f,-db));}}}
        Sheet(Quaternion.identity,Wide/2-.05f,Long);Sheet(Quaternion.Euler(0,180,0),Wide/2-.05f,Long);Sheet(Quaternion.Euler(0,90,0),Long/2-.05f,Wide);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){p.Box(paint,a*(Long/2-.14f),BoxTop/2,b*(Wide/2-.14f),.3f,BoxTop,.3f);}
        foreach(int b in new[]{-1,1})foreach(float y in new[]{.17f,BoxTop-.17f})p.Box(paint,0,y,b*(Wide/2-.12f),Long,.34f,.26f);foreach(int a in new[]{-1,1})foreach(float y in new[]{.17f,BoxTop-.17f})p.Box(paint,a*(Long/2-.12f),y,0,.26f,.34f,Wide);
        p.Box(paint,0,BoxTop-.14f,0,Long-.3f,.12f,Wide-.3f);for(float x=-Long/2+.9f;x<Long/2-.6f;x+=.95f)p.Box(paint,x,BoxTop-.06f,0,.46f,.08f,Wide-.6f);
        if(!open){foreach(int s in new[]{-1,1})Leaf(p,paint,bars,new Vector3(Long/2-.08f,0,s*1.36f),s);return;}
        // The one that can be looked into.
        var inner=Wet("Container inside",metal,.05f,new Color(.55f,.53f,.49f));float X=Long/2-.25f,Z=Wide/2-.3f,T=BoxTop-.3f;p.Box(Wet("Container floor",boards,.05f,new Color(.56f,.45f,.34f)),0,.12f,0,Long-.3f,.1f,Wide-.4f);p.Face(inner,new Vector3(-X,.17f,Z),new Vector3(-X,T,Z),new Vector3(X,T,Z),new Vector3(X,.17f,Z));p.Face(inner,new Vector3(X,.17f,-Z),new Vector3(X,T,-Z),new Vector3(-X,T,-Z),new Vector3(-X,.17f,-Z));p.Face(inner,new Vector3(-X,.17f,-Z),new Vector3(-X,T,-Z),new Vector3(-X,T,Z),new Vector3(-X,.17f,Z));p.Face(inner,new Vector3(-X,T,-Z),new Vector3(X,T,-Z),new Vector3(X,T,Z),new Vector3(-X,T,Z));
    }
    static void Leaf(Pile p,Material paint,Material bars,Vector3 at,int side){p.Box(paint,at.x,BoxTop/2,at.z,.14f,BoxTop-.7f,2.68f);foreach(float y in new[]{1.3f,2.95f,4.6f})p.Box(paint,at.x+.09f,y,at.z,.06f,1.3f,2.2f);foreach(float z in new[]{-.62f,.62f}){p.Box(bars,at.x+.2f,BoxTop/2,at.z+z,.11f,BoxTop-.5f,.11f);p.Box(bars,at.x+.24f,2.3f,at.z+z+.24f,.09f,.1f,.56f);}}
    static GameObject Crate40(string name,Vector3 at,float yaw,Material paint){var g=MeshObject(name,solid,closedBox,paint,steelBars);g.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));return g;}
    static void Containers()
    {
        steelBars=Material("Lock bars",new Color(.60f,.61f,.60f));{var p=new Pile();var paint=Colour('W');Steelwork(p,paint,steelBars,false);var g=p.Make("Steel container",dressing);closedBox=g.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(g);}
        float[] X={21,42,64.7f,94,115.5f};var rows=new (float z,string[] piles)[]{(79.6f,new[]{"BR","GO","R","WGO","BR"}),(73,new[]{"G","RW","OB","R","WB"}),(61.5f,new[]{"RO","BW","R","GG","OWG"}),(54.7f,new[]{"W","RGW","WB","G","BO"}),(38,new[]{"W","B","OB","B","GB"}),(23.5f,new[]{"BW","B","WB","RGW","R"}),(16.7f,new[]{"R","WG","R","BR","O"})};
        int count=0;foreach(var (z,piles) in rows)for(int i=0;i<5;i++){string pile=piles[i];for(int k=0;k<pile.Length;k++){float shift=k==0?0:((count*37)%7-3)*.05f;var g=Crate40("Container",new Vector3(X[i]+shift,k*(BoxTop+.04f),z),count%3==0?180:0,Colour(pile[k]));Object.DestroyImmediate(g.GetComponent<Collider>());var s=Group("Camera volume / container",veils);s.position=g.transform.position;Occlude(s,new Bounds(Vector3.up*BoxTop/2,new Vector3(Long,BoxTop,Wide)),new[]{g.GetComponent<Renderer>()},null);count++;}
            Hard("Stack",new Vector3(X[i],pile.Length*BoxTop/2,z),new Vector3(Long,pile.Length*BoxTop,Wide));}
        File.WriteAllText(Evidence+"/containers.txt",count+" containers in "+rows.Length*5+" stacks, and five marked D-17; one mesh, "+closedBox.vertexCount+" vertices\n");
    }
    static readonly Transform[] seals=new Transform[5];static readonly List<Transform> leaves=new List<Transform>();static GameObject cachePapers;
    static void SealedContainers()
    {
        leaves.Clear();var pale=Paint(new Color(.80f,.81f,.79f),"pale");var plate=Material("D-17 plate",new Color(.86f,.83f,.75f));var ink=new Color(.55f,.16f,.11f);
        for(int i=0;i<5;i++)
        {
            var (seal,at,yaw,number,shape,notches)=D17[i];var q=Quaternion.Euler(0,yaw,0);var root=Group("D-17 container "+(i+1),solid);root.SetPositionAndRotation(at,q);var shell=new List<Renderer>();
            if(i!=2){var g=MeshObject("Container",root,closedBox,pale,steelBars);shell.Add(g.GetComponent<Renderer>());}
            else
            {
                var p=new Pile();Steelwork(p,pale,steelBars,true);var g=p.Make("Real container",root);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;shell.Add(g.GetComponent<Renderer>());
                foreach(int s in new[]{1,-1}){var hinge=Group("Door "+(s>0?"north":"south"),root);hinge.localPosition=new Vector3(Long/2-.08f,0,s*(Wide/2-.16f));var l=new Pile();Leaf(l,pale,steelBars,new Vector3(0,0,-s*1.34f),s);var d=l.Make("Container door "+(s>0?"north":"south"),hinge);d.transform.localPosition=Vector3.zero;d.transform.localRotation=Quaternion.identity;shell.Add(d.GetComponent<Renderer>());leaves.Add(hinge);}
                // The cache: a table, a steel box and the papers.
                var wood=Wet("Crate boards",boards,.05f,new Color(.58f,.44f,.30f));foreach(int e in new[]{-1,1}){Small("Table leg",at+new Vector3(-4.2f,.65f,e*1.3f),new Vector3(1.1f,1.2f,.14f),wood,root);}Small("Table top",at+new Vector3(-4.2f,1.3f,0),new Vector3(1.5f,.12f,3.4f),wood,root);Small("Steel box",at+new Vector3(-4.4f,1.66f,-.5f),new Vector3(.9f,.6f,1.3f),Material("Box green",new Color(.24f,.30f,.25f)),root);
                cachePapers=Small("Cache papers",at+new Vector3(-4.0f,1.39f,.8f),new Vector3(.8f,.06f,.6f),Material("Paper",new Color(.86f,.82f,.72f)),root);
            }
            // The mark on both sides and on the roof, so that it is found from every lane and from above.
            foreach(int s in new[]{-1,1}){var b=Small("Plate",root.TransformPoint(new Vector3(0,3.2f,s*(Wide/2+.02f))),new Vector3(4.6f,1.9f,.06f),plate,root);b.transform.localRotation=Quaternion.identity;var w=Words("D-17",root,root.TransformPoint(new Vector3(0,3.2f,s*(Wide/2+.07f))),q*Quaternion.Euler(0,s<0?0:180,0),new Vector2(4.4f,1.8f),15,ink);shell.Add(b.GetComponent<Renderer>());shell.Add(w.GetComponent<Renderer>());}
            {float turn=yaw==90?0:0;var b=Small("Roof plate",at+new Vector3(0,BoxTop+.03f,0),yaw==90?new Vector3(3.6f,.06f,2.2f):new Vector3(4.6f,.06f,2),plate,root);b.transform.rotation=Quaternion.identity;var w=Words("D-17",root,at+new Vector3(0,BoxTop+.08f,0),Quaternion.Euler(90,turn,0),new Vector2(4.4f,1.8f),yaw==90?12:15,ink);shell.Add(b.GetComponent<Renderer>());shell.Add(w.GetComponent<Renderer>());}
            // The lead seal on its wire, beside the lock bars.
            var disc=Group("Lead seal "+(i+1),root);disc.SetPositionAndRotation(at+q*new Vector3(Long/2+.32f,2.3f,-.05f),q*Quaternion.Euler(0,-90,0));seals[i]=disc;Small("Wire",disc.position+Vector3.up*.55f,new Vector3(.05f,.6f,.05f),Steel(),disc);
            var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*BoxTop/2;c.size=new Vector3(Long,BoxTop,Wide);var veil=Group("Camera volume / D-17",veils);veil.SetPositionAndRotation(at,q);Occlude(veil,new Bounds(Vector3.up*BoxTop/2,new Vector3(Long,BoxTop,Wide)),shell,null);
            foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
        }
    }
    static readonly Dictionary<string,GameObject> jobLamps=new Dictionary<string,GameObject>();
    static GameObject messagePaper,cuttersProp,sirenLamp,register;
    static void Office()
    {
        House("Yard office",-18.4f,82.6f,.5f,95,new Color(.72f,.70f,.62f),new Color(.40f,.47f,.45f),false,5.2f,null,1);
        // The awning in front of it, and the table with the message.
        var p=new Pile();var z=Zinc();p.Face(z,new Vector3(-10.8f,3.5f,76),new Vector3(-10.8f,4.3f,82.4f),new Vector3(-1,4.3f,82.4f),new Vector3(-1,3.5f,76),6);p.Face(z,new Vector3(-1,3.46f,76),new Vector3(-1,4.26f,82.4f),new Vector3(-10.8f,4.26f,82.4f),new Vector3(-10.8f,3.46f,76),6);var roof=p.Make("Awning",dressing);foreach(float x in new[]{-10.4f,-1.4f}){Box("Awning post",dressing,new Vector3(x,1.75f,76.4f),new Vector3(.24f,3.5f,.24f),Steel());Round("Awning post",x,76.4f,.2f);}
        {var s=Group("Camera volume / awning",veils);s.position=new Vector3(-5.9f,0,79.2f);Occlude(s,new Bounds(Vector3.up*3.9f,new Vector3(9.8f,1.2f,6.4f)),new[]{roof.GetComponent<Renderer>()},null);}
        Fit("SM_Prop_Desk_01",solid,new Vector3(-5.6f,0,80.9f),new Vector3(3,1.35f,1.4f),0);messagePaper=Small("Message to the yard",new Vector3(-5.8f,1.40f,80.7f),new Vector3(.7f,.05f,.9f),Material("Paper yellow",new Color(.88f,.80f,.55f)),dressing);P("SM_Prop_Chair_02",-2.6f,80.6f,200,1.5f,false);
        // The yard register hangs on the east wall of the office.
        Small("Register board",new Vector3(.66f,2.3f,88),new Vector3(.14f,1.7f,2.4f),Wet("Crate boards",boards,.05f,new Color(.58f,.44f,.30f)),dressing);register=Small("Register",new Vector3(.78f,2.3f,88),new Vector3(.06f,1.3f,1.7f),Material("Paper",new Color(.86f,.82f,.72f)),dressing);jobLamps[CrypticSite.Register]=Small("Lamp",new Vector3(.8f,3.4f,88),Vector3.one*.28f,Amber(),dressing);
    }
    static Material Amber()=>Glow("Job lamp amber",new Color(1,.66f,.16f),2f);static Material RedLamp()=>Glow("Job lamp red",new Color(1,.12f,.07f),2.4f);
    static Transform winch;static GameObject chain,chainBlock,signalLight;
    static void Yardwork()
    {
        P("Military/SM_Veh_Truck_01",-13.6f,74.6f,0,1.45f);P("Military/SM_Veh_Truck_01",120.4f,97.6f,90,1.45f);
        // The tool box behind the truck in the north-east.
        Small("Tool box",new Vector3(121.5f,.5f,93.2f),new Vector3(1.8f,1,.9f),Material("Tool box",new Color(.60f,.20f,.14f)),dressing);Hard("Tool box",new Vector3(121.5f,.5f,93.2f),new Vector3(1.8f,1,.9f));cuttersProp=Small("Seal cutters",new Vector3(121.5f,1.08f,93.1f),new Vector3(1.1f,.10f,.16f),Material("Bollard",new Color(.78f,.60f,.16f)),dressing);
        // Three wires of the seal alarm, in grey boxes on posts.
        for(int i=0;i<3;i++){bool side=i==1;var a=AlarmAt[i]+(side?new Vector3(1.3f,0,0):new Vector3(0,0,1.3f));var g=Group("Seal alarm "+(i+1),dressing);g.position=a;Small("Post",a+Vector3.up*.9f,new Vector3(.2f,1.8f,.2f),Steel(),g);Small("Box",a+Vector3.up*1.7f,side?new Vector3(.4f,1,.9f):new Vector3(.9f,1,.4f),Material("Work box",new Color(.46f,.49f,.48f)),g);jobLamps[CrypticSite.Alarm+(i+1)]=Small("Lamp",a+Vector3.up*2.4f,Vector3.one*.3f,RedLamp(),g);Round("Seal alarm",a.x,a.z,.35f);}
        jobLamps[CrypticSite.Cache]=null;
        // The winch that holds the chain across the jetty.
        {var g=Group("Winch",dressing);var a=new Vector3(58,0,2.8f);g.position=a;var steel=Steel();foreach(int s in new[]{-1,1})Small("Cheek",a+new Vector3(s*.8f,.7f,0),new Vector3(.2f,1.4f,1),steel,g);winch=Group("Drum",g);winch.SetPositionAndRotation(a+Vector3.up*.9f,Quaternion.Euler(0,90,0));for(int i=0;i<4;i++){var b=Small("Drum",winch.position,new Vector3(.5f,.5f,1.4f),Material("Tower steel",new Color(.34f,.30f,.27f)),winch);b.transform.localRotation=Quaternion.Euler(0,0,i*22.5f);}var h=Small("Handle",winch.position,new Vector3(.12f,1.1f,.12f),Material("Gate red",new Color(.58f,.16f,.10f)),winch);h.transform.localPosition=new Vector3(0,.5f,1);h.transform.localRotation=Quaternion.identity;jobLamps[CrypticSite.Chain]=Small("Lamp",a+new Vector3(0,1.9f,0),Vector3.one*.3f,Amber(),g);Hard("Winch",a+Vector3.up*.7f,new Vector3(2.2f,1.4f,1.2f));}
        {chain=Group("Chain across the jetty",world).gameObject;foreach(int s in new[]{-1,1})Small("Chain post",new Vector3(44+s*2.9f,.7f,.5f),new Vector3(.4f,1.5f,.4f),Material("Bollard",new Color(.78f,.60f,.16f)),dressing);for(int i=0;i<13;i++){float q=(i-6)/6f;Small("Link",new Vector3(44+q*2.7f,.75f+.45f*q*q,.5f),new Vector3(.34f,.14f,.14f),Material("Chain",new Color(.20f,.20f,.21f)),chain.transform);}
            var b=Group("Chain stops the way",world);b.position=new Vector3(44,0,.4f);var stop=b.gameObject.AddComponent<NavMeshObstacle>();stop.shape=NavMeshObstacleShape.Box;stop.center=Vector3.up;stop.size=new Vector3(6,2.4f,.8f);stop.carving=true;stop.enabled=false;chainBlock=b.gameObject;}
        // Freight, drums and pallets.
        foreach(var (n,x,z,a,s) in new[]{("SM_Prop_Pallet_Loaded_01",30f,97f,10f,1.3f),("SM_Prop_Pallet_Loaded_01",70,97,0,1.3f),("SM_Prop_Crate_Stack_01",84,97.4f,0,1.4f),("SM_Prop_Pallet_Loaded_01",140,92,15,1.3f),("SM_Prop_Crate_Stack_01",-14,30,0,1.4f),("SM_Prop_Pallet_Loaded_01",0,30,8,1.3f),("SM_Prop_Barrel_02",33,69.2f,0,1.7f),("SM_Prop_Barrel_02",34.6f,69,0,1.7f),("SM_Prop_Crate_Stack_01",147,40,0,1.4f),("SM_Prop_Pallet_Loaded_01",117,5,20,1.3f),("SM_Prop_Barrel_02",24,5,0,1.7f),("SM_Prop_Barrel_02",25.6f,5.6f,0,1.7f),("SM_Prop_Crate_Stack_01",62.6f,6.4f,0,1.3f),("SM_Prop_Pallet_Loaded_01",98.6f,31.4f,0,1.2f),("SM_Prop_Crate_Stack_01",147,14,0,1.4f),("SM_Prop_Pallet_Loaded_01",-16,64,0,1.3f),("SM_Prop_Barrel_02",130,58,0,1.7f),("SM_Prop_Barrel_02",131.6f,58.6f,0,1.7f),("SM_Prop_Crate_Stack_01",136,74,0,1.4f),("SM_Prop_Barrel_02",16,31.8f,0,1.7f)})P(n,x,z,a,s);
        foreach(var (x,z) in new[]{(8.4f,71.3f),(74.6f,70.6f),(8.4f,29.7f),(75,29.4f),(147.5f,74.5f),(139,20)}){Box("Lamp post",dressing,new Vector3(x,4.5f,z),new Vector3(.24f,9,.24f),Steel());Box("Lamp arm",dressing,new Vector3(x-.9f,8.9f,z),new Vector3(2,.16f,.2f),Steel());Box("Lamp head",dressing,new Vector3(x-1.8f,8.8f,z),new Vector3(.9f,.2f,.5f),Material("Lamp off",new Color(.66f,.65f,.60f)));Round("Lamp post",x,z,.25f);}
    }
    static void Canoe(string name,Vector3 at,float yaw,Transform parent,float s=1)
    {
        var v=new List<Vector3>();var t=new List<int>();const int n=12;for(int i=0;i<=n;i++){float q=i/(float)n*2-1,w=.92f*Mathf.Pow(1-Mathf.Pow(Mathf.Abs(q),2.4f),.7f)+.03f,up=.55f*Mathf.Pow(Mathf.Abs(q),3);v.AddRange(new[]{new Vector3(q*4.6f,.75f+up,-w),new Vector3(q*4.5f,.08f+up*.7f,-w*.55f),new Vector3(q*4.5f,.08f+up*.7f,w*.55f),new Vector3(q*4.6f,.75f+up,w)});if(i>0)for(int k=0;k<3;k++){int a=(i-1)*4+k,b=i*4+k;t.AddRange(new[]{a,a+1,b+1,a,b+1,b});}}
        // Every face gets its own corners, so the planks look cut and not melted.
        var fv=t.Select(i=>v[i]).ToList();var ft=Enumerable.Range(0,fv.Count).ToList();var root=Group(name,parent);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));root.localScale=Vector3.one*s;var hull=MeshObject("Hull",root,SaveMesh("CrypticCanoe",fv,new[]{ft}),Wood());hull.isStatic=root.gameObject.isStatic=false;foreach(float x in new[]{-2f,1.6f}){var b=Small("Seat",Vector3.zero,new Vector3(.4f,.1f,1.5f),Wood(),root);b.transform.localPosition=new Vector3(x,.62f,0);b.transform.localRotation=Quaternion.identity;}
    }
    static Material Wood()=>Material("Canoe wood",new Color(.29f,.19f,.125f),false,true);
    static readonly List<Transform> afloat=new List<Transform>();
    static void Jetty()
    {
        var l=new System.Random(44);var p=new Pile();var plank=Wet("Jetty planks",boards,.05f,new Color(.66f,.52f,.39f));var post=Material("Jetty post",new Color(.20f,.155f,.12f));
        for(float z=-.6f;z>-49.4f;z-=1.14f)p.Box(plank,44+U(l,-.12f,.12f),-.08f,z,5.3f+U(l,-.25f,.25f),.16f,1.04f,Quaternion.Euler(0,U(l,-1.4f,1.4f),0));for(float x=38.1f;x<50.4f;x+=1.14f)p.Box(plank,x,-.08f,-52.2f+U(l,-.1f,.1f),1.04f,.16f,6+U(l,-.3f,.3f),Quaternion.Euler(0,U(l,-1.2f,1.2f),0));foreach(float x in new[]{42f,46})p.Box(post,x,-.36f,-25,.3f,.36f,50);
        for(float z=-5;z>-49;z-=7.4f)foreach(int s in new[]{-1,1})p.Box(post,44+s*2.9f,-1.2f,z,.42f,4.6f+U(l,-.3f,.4f),.42f);foreach(var (x,z) in new[]{(37.8f,-49.4f),(50.2f,-49.4f),(37.8f,-55),(50.2f,-55),(44,-55.1f)})p.Box(post,x,-1,z,.5f,5.2f,.5f);p.Make("Jetty",dressing);
        // The signal lamp at the end of it. Nobody answers.
        Small("Signal post",new Vector3(47.4f,1.5f,-53.6f),new Vector3(.2f,3.2f,.2f),post,dressing);Small("Signal case",new Vector3(47.4f,3.2f,-53.6f),new Vector3(.6f,.7f,.6f),Steel(),dressing);signalLight=Small("Signal light",new Vector3(47.4f,3.2f,-53.95f),new Vector3(.42f,.42f,.14f),Glow("Signal on",new Color(1,.86f,.52f),3.6f),dressing);jobLamps[CrypticSite.Jetty]=Small("Lamp",new Vector3(47.4f,3.8f,-53.6f),Vector3.one*.24f,Amber(),dressing);Round("Signal post",47.4f,-53.6f,.25f);
        Canoe("Canoe at the steps",new Vector3(-31.4f,Sea-.1f,16),0,world);foreach(var (x,z,a) in new[]{(20f,-88f,20f),(78,-96,-30),(104,-62,60),(8,-130,10),(150,-112,80),(-46,60,40),(-60,-20,110)}){Canoe("Canoe on the lagoon",new Vector3(x,Sea-.1f,z),a,world,1.2f);afloat.Add(world.GetChild(world.childCount-1));}
    }

    // ---- The streets
    static GameObject parkedBus;static readonly Material[] none=new Material[0];
    static GameObject Bus(string name,Transform parent,Vector3 at,float yaw)
    {
        var bus=Prop("SM_Veh_Van_01",parent,Vector3.zero,yaw,1.55f,false);bus.name=name;var b=Bounds(bus);bus.transform.position+=new Vector3(at.x-b.center.x,at.y-b.min.y,at.z-b.center.z);foreach(var r in bus.GetComponentsInChildren<Renderer>()){r.gameObject.isStatic=false;r.sharedMaterials=r.sharedMaterials.Select(q=>{string n=Folder+"/Yellow bus "+Safe(q!=null?q.name:"")+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(n);if(m==null){m=q!=null?new Material(q):new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,n);}if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",new Color(1,.80f,.16f));EditorUtility.SetDirty(m);return m;}).ToArray();}
        foreach(var t in bus.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;return bus;
    }
    static void Street()
    {
        var road=Wet("Street tarmac",Mottled("Tarmac",new Color(.33f,.32f,.31f),new Color(.45f,.435f,.41f),0,5),.05f);Slab("Main street",258.5f,37,266.4f,320,.012f,10,road);
        // Trodden lanes through the sand.
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();void Lane(float w,params float[] q){var l=Smooth(L(q),3);float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);float k=w*(1+.10f*Mathf.Sin(i*1.3f));foreach(int e in new[]{-1,1}){v.Add(l[i]+s*e*k+Vector3.up*.016f);uv.Add(new Vector2(e*w,far)/14);}if(i>0){int c=v.Count-4;t.AddRange(new[]{c,c+2,c+3,c,c+3,c+1});}}}
        Lane(3.6f,153,66,190,69.6f,224,73,258.5f,76.6f);Lane(2.3f,177,69,181,88.6f,206,90.6f,231,91.4f,238,75);Shape("Lanes",dressing,v,t,Wet("Trodden sand",sand,.03f,new Color(.84f,.78f,.70f)),uv);
        var cream=new Color(.78f,.70f,.55f);var clay=new Color(.66f,.43f,.31f);var grey=new Color(.66f,.66f,.62f);var green=new Color(.50f,.58f,.48f);var paints=new[]{cream,clay,grey,green,cream,new Color(.55f,.62f,.66f)};var bands=new[]{new Color(.50f,.38f,.28f),new Color(.44f,.27f,.20f),new Color(.36f,.42f,.40f),new Color(.33f,.42f,.33f),new Color(.28f,.42f,.30f),new Color(.30f,.37f,.44f)};
        int n=0;void One(float x,float z,bool outside,int front){float w=8.2f+(n*13%5)*.25f,d=7.4f+(n*7%4)*.25f;House("House "+(n+1),x-w/2,z-d/2,x+w/2,z+d/2,paints[n%6],bands[n%6],false,4.5f,null,front,outside);n++;}
        foreach(var (x,z) in new[]{(202f,82f),(171.4f,87.6f),(198.4f,61.6f),(221,61.8f),(234.4f,62),(252,60.4f),(182,57),(243.7f,95.4f)})One(x,z,false,z>75?0:2);
        foreach(var (x,z) in new[]{(170f,102.6f),(188.7f,103),(206,103.4f),(224.3f,107.4f),(237,104.6f),(252,110),(273.6f,101.8f),(273.4f,87),(274,70),(274.6f,54),(179.4f,113.6f),(202.5f,113),(216,119),(240,120),(176,126),(196,128),(272,118),(284,110),(286,76),(228,131),(252,128),(290,94),(288,60),(302,84),(206,142),(182,144),(266,140)})One(x,z,true,z>75?0:2);
        parkedBus=Bus("Yellow bus",world,BusAt,0);Hard("Yellow bus",BusAt+Vector3.up*1.6f,new Vector3(3.4f,3.2f,8.4f));
        // Where the street ends for the player.
        void Stop(float x0,float z0,float x1,float z1){var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);var w=Hard("End of the street",(a+b)/2+Vector3.up*3,new Vector3(Vector3.Distance(a,b)+.5f,7,.6f),Quaternion.LookRotation(Vector3.Cross(b-a,Vector3.up)).eulerAngles.y,walls);}Stop(153,41,172,25);Stop(172,25,196,29);Stop(196,29,236,41.4f);Stop(236,41.4f,269,43.6f);Stop(269,43.6f,269,97.4f);Stop(153,97.4f,269,97.4f);
        foreach(var (q,x,z,a,s) in new[]{("SM_Prop_Barrel_02",207.6f,79f,0f,1.7f),("SM_Prop_Crate_Stack_01",226,79.6f,0,1.2f),("SM_Prop_Pallet_Loaded_01",188,76.6f,12,1.2f),("SM_Prop_Barrel_02",241,70,0,1.7f),("SM_Prop_Crate_Stack_01",209.6f,64,0,1.2f),("SM_Prop_Barrel_02",193,90,0,1.7f),("SM_Prop_Pallet_Loaded_01",222,86.4f,0,1.2f)})P(q,x,z,a,s);
        // Washing between two houses, and two canoes drawn up on the sand.
        {var p=new Pile();var l=new System.Random(6);var cloth=new[]{new Color(.70f,.28f,.20f),new Color(.24f,.40f,.50f),new Color(.78f,.72f,.60f),new Color(.74f,.56f,.20f)};Box("Line post",dressing,new Vector3(209,1.7f,85.6f),new Vector3(.14f,3.4f,.14f),Steel());Box("Line post",dressing,new Vector3(218.4f,1.7f,85.6f),new Vector3(.14f,3.4f,.14f),Steel());p.Box(Steel(),213.7f,3.2f,85.6f,9.4f,.05f,.05f);for(int i=0;i<6;i++)p.Box(Material("Cloth "+i%4,cloth[i%4]),210.2f+i*1.45f,2.5f,85.6f,1.1f,1.3f+U(l,-.2f,.2f),.05f);p.Make("Washing",dressing);}Canoe("Canoe on the sand",new Vector3(186,.02f,34),40,dressing);Canoe("Canoe on the sand",new Vector3(222,.02f,42.6f),75,dressing);
    }
    static readonly string[] Shore={"Palmtree1","Palmtree1","SM_Env_Tree_Large_01","Palmtree1","SM_Env_Tree_Large_02","SM_Env_Tree_Bush_01","SM_Env_Bush_Large_01","Palmtree1"};
    static GameObject Plant(string name,Transform parent,float x,float z,float height,float ground=0)
    {
        var g=Prop(name,parent,new Vector3(x,0,z),dice.Next(360),1,false);foreach(var l in g.GetComponentsInChildren<LODGroup>()){var lods=l.GetLODs();for(int i=1;i<lods.Length;i++)foreach(var r in lods[i].renderers)if(r!=null&&!lods[0].renderers.Contains(r))r.enabled=false;Object.DestroyImmediate(l);}
        var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,ground-.08f-b.min.y,z-b.center.z);
        foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(q=>{bool wood=q!=null&&(q.name.ToLower().Contains("bark")||q.name.ToLower().Contains("trunk")||q.name.ToLower().Contains("wood"));var path=Folder+"/"+Safe("Plant "+(q==null?"green":q.name))+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=q==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(q);AssetDatabase.CreateAsset(m,path);}m.enableInstancing=true;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",(q!=null&&q.HasProperty("_BaseColor")?q.GetColor("_BaseColor"):Color.white)*(wood?new Color(.80f,.66f,.55f):new Color(.84f,.92f,.62f)));EditorUtility.SetDirty(m);return m;}).ToArray();r.shadowCastingMode=ShadowCastingMode.Off;}return g;
    }
    static float Tall(string n)=>n.Contains("Palm")?R(9,13):n.Contains("Tree_Large")?R(9,13):n.Contains("Tree_Bush")?R(3.4f,5):R(1.6f,2.8f);
    static void Palms()
    {
        foreach(var (x,z,h) in new[]{(158.6f,93f,11f),(166.4f,80.6f,10),(159.6f,76.6f,12),(161.6f,57,11),(187,64.6f,10),(212,57,11),(171,45,12),(194,76.4f,9),(246.4f,68,9),(229,84.6f,10),(215,36,10),(247,48,11)}){var g=Plant(h>11?"SM_Env_Tree_Large_01":"Palmtree1",dressing,x,z,h);var b=Bounds(g);var s=Group("Camera volume / palm",veils);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),g.GetComponentsInChildren<Renderer>(),null);Hard("Trunk",new Vector3(x,2,z),new Vector3(.9f,4,.9f));foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.On;}
        var hold=Group("Growing",dressing);var made=new List<GameObject>();var stand=new List<Vector2>();for(int k=0;k<5000&&stand.Count<120;k++){float x=R(-190,420),z=R(108,250);if(x>-30&&x<160&&z<114||x>256&&x<269||x>160&&x<310&&z<150&&houseSpots.Any(h=>(h-new Vector2(x,z)).sqrMagnitude<60))continue;var p=new Vector2(x,z);if(stand.Any(q=>(q-p).sqrMagnitude<64))continue;stand.Add(p);var n=Shore[k%Shore.Length];made.Add(Plant(n,hold,x,z,Tall(n)));}
        for(int i=0,k=0;i<900&&k<40;i++){float x=R(282,430),z=R(50,108);var p=new Vector2(x,z);if(houseSpots.Any(h=>(h-p).sqrMagnitude<60)||stand.Any(q=>(q-p).sqrMagnitude<64))continue;k++;stand.Add(p);var n=Shore[i%Shore.Length];made.Add(Plant(n,hold,x,z,Tall(n)));}
        foreach(var part in made.GroupBy(g=>Mathf.FloorToInt((g.transform.position.x+190)/150)).ToArray())Merge("Palms on the shore "+part.Key,dressing,part.ToList(),false);Object.DestroyImmediate(hold.gameObject);
    }
    static IEnumerable<Vector2> houseSpots=>dressing.Cast<Transform>().Concat(solid.Cast<Transform>()).Where(t=>t.name.StartsWith("House")).Select(t=>new Vector2(t.position.x,t.position.z));

    // ---- What stands in the water: scenery only, without shadows
    static Renderer water;
    static void Lagoon()
    {
        var pic=Made("Lagoon","2",512,false,(u,w)=>{float k=Wave(u,w,7,91)*.4f+Wave(u,w,19,92)*.35f+Wave(u,w,53,93)*.25f;float line=Mathf.Clamp01(1-Mathf.Abs(Wave(u,Mathf.Repeat(w*3,1),9,94)-.5f)*26)*.10f;var c=Color.Lerp(new Color(.265f,.335f,.315f),new Color(.345f,.415f,.385f),k)+Color.white*line;c.a=1;return c;});
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();Quad(v,t,uv,-700,-700,900,110,Sea,34);var g=Shape("Lagoon",world,v,t,Wet("Lagoon",pic,.62f),uv);g.isStatic=false;water=g.GetComponent<Renderer>();
        // The stilt village.
        {
            var p=new Pile();var l=new System.Random(77);var post=Material("Stilt",new Color(.24f,.19f,.15f));var deck=Wet("Jetty planks",boards,.05f,new Color(.66f,.52f,.39f));var wallsM=new[]{Painted(new Color(.70f,.56f,.42f)),Painted(new Color(.62f,.60f,.54f)),Painted(new Color(.58f,.42f,.32f))};var roofs=new[]{Wet("Village roof pale",zinc,.1f,new Color(1.25f,1.25f,1.22f)),Wet("Village roof red",zinc,.1f,new Color(1.35f,.80f,.62f)),Wet("Village roof tan",zinc,.1f,new Color(1.35f,1.05f,.80f))};
            for(int r=0;r<5;r++)for(int c=0;c<7;c++){if(l.Next(6)==0)continue;float x=196+c*17+U(l,-3,3)+(r%2)*6,z=6-r*17+U(l,-3,3),w=U(l,7,9.6f),d=U(l,6.4f,8.4f),f=.9f;int q=l.Next(3);foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})p.Box(post,x+a*(w/2-.3f),Sea+.6f,z+b*(d/2-.3f),.3f,5,.3f);p.Box(deck,x,f-.1f,z,w+2.4f,.2f,d+2.4f);p.Box(wallsM[l.Next(3)],x,f+1.5f,z,w,3,d);p.Box(Dark(),x+w*.2f,f+1.1f,z-d/2-.03f,1.3f,2.2f,.06f);float e=f+2.9f,top=e+1.5f,W=w/2+.8f,D=d/2+.8f;p.Face(roofs[q],new Vector3(x-W,e,z-D),new Vector3(x-W,top,z),new Vector3(x+W,top,z),new Vector3(x+W,e,z-D));p.Face(roofs[q],new Vector3(x+W,e,z+D),new Vector3(x+W,top,z),new Vector3(x-W,top,z),new Vector3(x-W,e,z+D));foreach(int s in new[]{-1,1}){int k=p.v.Count;p.v.AddRange(new[]{new Vector3(x+s*w/2,e,z-s*d/2),new Vector3(x+s*w/2,top-.2f,z),new Vector3(x+s*w/2,e,z+s*d/2)});p.uv.AddRange(new[]{Vector2.zero,Vector2.one,Vector2.right});p.Of(wallsM[q]).AddRange(new[]{k,k+1,k+2});}}
            p.Make("Stilt village",dressing).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        // The long road bridge in the south.
        {
            var p=new Pile();var con=Wet("Bridge concrete",Mottled("Concrete texture",new Color(.52f,.50f,.47f),new Color(.66f,.64f,.60f),4,3),.05f);for(float x=-620;x<860;x+=40){p.Box(con,x+20,BridgeY-.8f,BridgeZ,40,1.6f,12);foreach(int s in new[]{-1,1}){p.Box(con,x+20,BridgeY+.55f,BridgeZ+s*5.7f,39.6f,1.1f,.4f);p.Box(con,x+20,BridgeY+1.16f,BridgeZ+s*5.7f,40,.14f,.6f);}p.Box(con,x,BridgeY-2.4f,BridgeZ,3,1.8f,13);foreach(int s in new[]{-1,1})p.Box(con,x,(BridgeY+Sea)/2-3,BridgeZ+s*4,2.4f,BridgeY-Sea+6,2.4f);}p.Box(Material("Bridge road",new Color(.40f,.385f,.36f)),120,BridgeY+.01f,BridgeZ,1480,.04f,10.4f);var g2=p.Make("Long bridge",dressing);g2.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        sunDisc=Sprite("Sun in the haze",world,new Vector3(560,210,-760),260,Halo("Sun in the haze",new Color(1,.90f,.72f,.85f)));
    }
    const float BridgeY=12,BridgeZ=-235;static Transform sunDisc;

    // ---- Stains, dust, grass, boots and wheels
    static void Marks()
    {
        var luck=new System.Random(1818);float V(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Ground decals",dressing);
        bool Yard(float x,float z,float r)=>x>-21+r&&x<151-r&&z>1.5f+r&&z<101-r&&!houses.Any(h=>x>h.x0-r&&x<h.x1+r&&z>h.z0-r&&z<h.z1+r);bool Town(float x,float z,float r)=>x>154+r&&x<300&&z>CoastAt(x)+3+r&&z<118&&!houses.Any(h=>x>h.x0-r&&x<h.x1+r&&z>h.z0-r&&z<h.z1+r);
        var heaps=Enumerable.Range(0,3).Select(_=>new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>()).ToArray();
        void Put(int which,float x,float z,float w,float d,float turn,int cell,int across,float lift){var heap=heaps[which];string key=Mathf.FloorToInt((x+60)/80)+" "+Mathf.FloorToInt((z+20)/80);if(!heap.TryGetValue(key,out var c))heap[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var q=Quaternion.Euler(0,turn,0);int k=c.v.Count;bool flip=luck.Next(2)==0;foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(x,lift,z)+q*new Vector3(a*w/2,0,b*d/2));c.uv.Add(new Vector2((cell%across+(flip?-a:a)*.49f+.5f)/across,(cell/across+b*.49f+.5f)/across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        void Many(Func<float,float,float,bool> free,float x0,float x1,float z0,float z1,int n,int which,int cell,float from,float to,float flat,float lift){for(int q=0,made=0;q<n*20&&made<n;q++){float x=V(x0,x1),z=V(z0,z1),a=V(from,to);if(!free(x,z,a*.45f))continue;made++;Put(which,x,z,a,a*V(flat,flat+.25f),V(0,360),cell,2,lift);}}
        // Yard: broad oil and damp, sand blown in, gravel. Street: ripples of sand and darker soil.
        Many(Yard,-21,151,2,101,70,1,3,7,17,.6f,.030f);Many(Yard,-21,151,2,101,60,0,0,5,12,.5f,.034f);Many(Yard,-21,151,2,101,110,0,1,1.4f,4.4f,.7f,.040f);Many(Yard,-21,151,2,101,80,0,2,2.2f,4.6f,.7f,.044f);Many(Town,154,300,24,118,90,0,0,5,11,.5f,.030f);Many(Town,154,300,24,118,60,0,2,2.2f,5,.7f,.036f);Many(Town,154,300,24,118,40,0,3,3,7,.6f,.032f);
        foreach(var s in new[]{79.6f,73,61.5f,54.7f,38,23.5f,16.7f})foreach(float cx in new[]{21f,42,64.7f,94,115.5f})for(int i=0;i<3;i++)Put(0,cx+V(-6.5f,6.5f),s-Wide/2-V(.2f,.8f),V(3,5),V(1.4f,2.4f),V(-5,5),luck.Next(2)==0?1:3,2,.042f);
        for(int i=0;i<900;i++){bool town=i>420;float x=town?V(154,268):V(-21,151),z=town?V(30,100):V(2,101);int k=luck.Next(10);float size=V(1.2f,2.6f);if(town?Town(x,z,size*.4f):Yard(x,z,size*.4f))Put(2,x,z,size,size,V(0,360),town?(int)(k<4?Mark.Grass:k<6?Mark.Tuft:k<8?Mark.Pebbles:k<9?Mark.Litter:Mark.Twigs):(int)(k<5?Mark.Cracks:k<7?Mark.Litter:k<9?Mark.Pebbles:Mark.Tuft),4,.052f);}
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.4f){var p=Vector3.Lerp(a,b,d/n);Put(2,p.x+V(-.5f,.5f),p.z+V(-.5f,.5f),1.8f,1.8f,Quaternion.LookRotation(b-a).eulerAngles.y,(int)Mark.Boots,4,.058f);}}
        var field=Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Field decals");for(int w=0;w<3;w++){var m=w==0?Flat("Dirt decals",DirtSheet(),new Color(1,.97f,.92f,.72f),-54):w==1?Flat("Damp decals",DirtSheet(),new Color(.62f,.66f,.70f,.42f),-56):Flat("Field decals",field,new Color(.92f,.84f,.70f,.9f),-50);foreach(var (key,c) in heaps[w].OrderBy(q=>q.Key)){var g=MeshObject("Ground marks "+w+" "+key,root,SaveMesh("CrypticMarks"+w+" "+key,c.v,new[]{c.t},c.uv),m);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}}
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(params float[] q){var l=Smooth(L(q),3);foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*e*1.4f+Vector3.up*.060f;foreach(int w in new[]{-1,1}){v.Add(c+s*w*.3f);uv.Add(new Vector2(w<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}}
        Wheels(26,112,26,98,22,88,4,80,-8,72,-13.6f,68);Wheels(26,112,27,92,40,87.4f,74,87.6f,112,86.6f,128,97.6f,126,97.6f);Wheels(79.4f,88,79.4f,60,79.4f,30,79.4f,10);Wheels(80,31,104,31,126,31,128,48,110,47.6f);Wheels(4,67,40,67.2f,76,67);Shape("Tyre marks",root,v,ix,Flat("Tyre marks",Taken("Assets/CampaignRedesign/ArcaneBreeze/Tyre tread.png","Tyre tread"),new Color(.12f,.11f,.10f,.42f),-46),uv);}
    }

    // ---- First light: one low sun from the south-east, in the haze
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;var sun=Group("Morning sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(33,-42,0);sun.color=new Color(1,.865f,.68f);sun.intensity=1.75f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.66f;{var u=sun.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;sun.shadowBias=.35f;sun.shadowNormalBias=.35f;}RenderSettings.sun=sun;
        // Harmattan: pale sand, as the brief asks for this one level.
        var haze=new Color(.735f,.685f,.615f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=haze;RenderSettings.fogDensity=.0030f;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.56f,.545f,.53f);RenderSettings.ambientEquatorColor=new Color(.46f,.42f,.375f);RenderSettings.ambientGroundColor=new Color(.30f,.26f,.21f);
        string path=Folder+"/Cryptic grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(.06f);c.contrast.Override(8);c.saturation.Override(-4);c.colorFilter.Override(new Color(1,.985f,.96f));EditorUtility.SetDirty(c);}if(!profile.TryGet<UnityEngine.Rendering.Universal.Vignette>(out var edge)){edge=profile.Add<UnityEngine.Rendering.Universal.Vignette>();AssetDatabase.AddObjectToAsset(edge,profile);}edge.active=true;edge.intensity.Override(.20f);edge.smoothness.Override(.55f);edge.color.Override(Color.black);EditorUtility.SetDirty(edge);if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(6);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=haze;cam.farClipPlane=1400;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        void Face(Vector3 eye){foreach(var g in world.GetComponentsInChildren<Transform>())if(g.name=="Sun in the haze")g.rotation=Quaternion.LookRotation(g.position-eye);}if(world==null)world=Named(World);
        Face(Vector3.zero);Capture("after-reference-view",new Vector3(150,62,150),new Vector3(70,0,40),false,0,50);float thick=RenderSettings.fogDensity;RenderSettings.fogDensity=0;Capture("after-map",new Vector3(125,300,26),new Vector3(125,0,26),true,86);RenderSettings.fogDensity=thick;Capture("look-lagoon",new Vector3(40,5,-44),new Vector3(70,4,-120),false,0,55);Capture("look-street",new Vector3(160,7,60),new Vector3(230,1,76),false,0,55);Capture("look-gate",new Vector3(163,3.6f,60),new Vector3(150,2,68),false,0,52);
        foreach(var (n,p) in new[]{("start",Start),("seal-1",D17[0].seal),("seal-2",D17[1].seal),("seal-3",D17[2].seal),("seal-4",D17[3].seal),("register",RegisterAt),("message",MessageAt),("cutters",CutAt),("alarm",AlarmAt[1]),("lane",new Vector3(44,0,67)),("between",new Vector3(54,0,31)),("winch",WinchAt),("jetty",JettyAt),("small-gate",GateAt),("outside",OutsideAt),("street",new Vector3(206,0,71)),("side-lane",new Vector3(204,0,90.6f)),("bus",ExitAt)})
        {
            var at=p;var focus=at+Vector3.up*1.5f;var eye=focus+Behind;var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,at+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,at+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
