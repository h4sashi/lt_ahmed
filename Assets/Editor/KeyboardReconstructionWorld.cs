using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The crash site. X runs east and Z north, exactly as in the brief.
public static partial class KeyboardReconstruction
{
    static readonly Vector3 Start=new Vector3(2,0,24),Generator=new Vector3(158,0,30.4f),GeneratorUse=new Vector3(154.6f,0,30),EngineAt=new Vector3(71,0,34),TerminalAt=new Vector3(108.7f,0,54.2f),TerminalUse=new Vector3(108.5f,0,56.4f),DataUse=new Vector3(131.6f,0,77.6f),Exit=new Vector3(206,0,80),Foot=new Vector3(80,0,56.6f);
    const float Deck=1.35f;
    static float RiverX(float z)=>103.5f-(Mathf.Clamp(z,-40,102)-57)*.24f;
    // Where people can walk: along these lines, and inside the clearings.
    static readonly Vector3[][] Trails={
        L(2,24,10,26.5f,24,29,33,31.6f,37,38,38,46,48,49.5f,60,51,72,54,81,56.6f),L(80,56,80,48,84,40,90,34,96,31),L(72,37,80,40),L(80,56,78,64,77,74,80,82,86,84),L(79,83,68,85),
        L(121,31,128,31,134,27.6f,140,24.8f,150,25.6f,155,29),L(154,31,150,35,146,38.6f,145,46,142,53),L(128,37.6f,146,38),L(134,38,135,50,130,56),L(125,57,134,54,148,53,154,58,163,63,170,71,173,79.6f,190,80.4f,209,80),
        L(106,82,112,77,118,73.4f,126,76,140,79,155,77,172,78),L(126,58,123,66,119,73),L(152,53,153,44,150,36),L(153,44,161,41.6f),L(176,80,184,80.6f,189,75)};
    static readonly (Vector3 c,float rx,float rz)[] Clearings={(new Vector3(141,0,36),19,11.5f),(new Vector3(71,0,35),12.5f,8),(new Vector3(70,0,85),12,7),(new Vector3(127,0,77.6f),14,7),(new Vector3(178,0,74),13,9),(new Vector3(28,0,30),9,6.5f),(new Vector3(3,0,24),6,5),(new Vector3(153,0,52),9,8),(new Vector3(206,0,80),6,6),(new Vector3(82,0,53),6,8),(new Vector3(90,0,42),5,5),(new Vector3(128,0,55),6,7)};
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(24,0,36),new Vector3(0,0,-2.8f),0),(new Vector3(90,0,43),new Vector3(-2.8f,0,-1),0),(new Vector3(136,0,23.6f),new Vector3(0,0,2.8f),0),(new Vector3(116,0,71),new Vector3(0,0,2.8f),0),(new Vector3(164,0,41.6f),new Vector3(-2.8f,0,0),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("ramp",Foot),("generator",GeneratorUse),("terminal",TerminalUse),("data",DataUse),("exit",Exit),("south stones west",new Vector3(97,0,31)),("south stones east",new Vector3(121,0,31)),("north stones west",new Vector3(86,0,84)),("north stones east",new Vector3(107,0,82)),("hide 1",new Vector3(110,0,60.6f)),("hide 2",new Vector3(96,0,53.4f)),("hide 3",new Vector3(97,0,60.6f)),("east door",new Vector3(125,0,57))};
    static bool OnTrail(Vector3 p,float more)=>Trails.Any(l=>ToLine(p,l)<3.4f+more)||Clearings.Any(q=>{float x=(p.x-q.c.x)/(q.rx+more),z=(p.z-q.c.z)/(q.rz+more);return x*x+z*z<1;})||HidingPlaces.Any(h=>Vector3.Distance(h.at,p)<3.4f+more);
    static bool Wet(Vector3 p,float more=0)=>Mathf.Abs(p.x-RiverX(p.z))<8.5f+more;

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static void Build()
    {
        Require(File.Exists("Assets/Scenes/KEYBOARD KAMIKAZE 1 (Campus).unity"),"The campus copy must exist first");RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            var log=new System.Text.StringBuilder();var watch=System.Diagnostics.Stopwatch.StartNew();foreach(var step in new Action[]{Ground,Water,Plane,Wreckage,Camp,Glades,Cliffs,Jungle,Hiding,Decals,Lighting,Bake,Populate,()=>CampaignSeeThroughSetup.AddBases("KEYBOARD KAMIKAZE 1"),Save}){watch.Restart();step();log.AppendLine(step.Method.Name+" "+watch.Elapsed.TotalSeconds.ToString("F1"));}File.WriteAllText("Library/KeyboardRecovery/build-times.txt",log.ToString());File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    // The campus lives on in its own scene, so only the player, the guards, the menus and the hiding spots stay here.
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Keyboard environment",null);var post=Named("Enemy");crew.Clear();crew.AddRange(All<NPCController>().Where(g=>g.gameObject.activeInHierarchy).OrderBy(g=>g.name));Require(crew.Count==7,"Seven guards in the scene, found "+crew.Count);
        for(int i=0;i<4;i++){var g=(GameObject)Object.Instantiate(crew[i].gameObject,post);g.name="Insurgent extra "+(i+1);crew.Add(g.GetComponent<NPCController>());}
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","MissionObjective","Campus currency service"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||keep.Contains(r.name)||r.name.Contains("BodyHide - 0")||r.GetComponentInChildren<PlayerScript>(true)!=null)continue;if(r.name.StartsWith("KEYBOARD |"))Object.DestroyImmediate(r.gameObject);else r.SetParent(legacy,true);}
        foreach(var m in All<OfficeMissionFlow>())Object.DestroyImmediate(m);missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
    }

    // ---- Ground
    static void Slab(string name,Transform parent,Func<Vector3,bool> on,float cell,float y,Material m,bool walk,Rect area)
    {
        var v=new List<Vector3>();var t=new List<int>();int nx=Mathf.CeilToInt(area.width/cell),nz=Mathf.CeilToInt(area.height/cell);var id=new Dictionary<int,int>();int P(int i,int j){int k=i*10000+j;if(id.TryGetValue(k,out int q))return q;v.Add(new Vector3(area.xMin+i*cell,y,area.yMin+j*cell));return id[k]=v.Count-1;}
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){var c=new Vector3(area.xMin+(i+.5f)*cell,0,area.yMin+(j+.5f)*cell);if(!on(c))continue;int a=P(i,j),b=P(i,j+1),d=P(i+1,j+1),e=P(i+1,j);t.AddRange(new[]{a,b,d,a,d,e});}
        var mesh=SaveMesh("Keyboard "+name,v,new[]{t});if(walk){var g=Group("Ground / "+name,parent);g.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;}else MeshObject(name,parent,mesh,m);
    }
    static void Ground()
    {
        Slab("walk",solid,p=>OnTrail(p,0)&&!Wet(p,.4f),.5f,0,null,true,new Rect(-6,10,222,86));
        var catcher=Group("Catches thrown stones and bodies",dressing);catcher.gameObject.layer=2;catcher.position=new Vector3(100,-.56f,50);catcher.gameObject.AddComponent<BoxCollider>().size=new Vector3(400,1,200);
        var root=Group("Ground picture",dressing);var v=new List<Vector3>();var t=new List<int>();
        // Two banks with a ragged edge, and their earth sides.
        var bv=new List<Vector3>();var bt=new List<int>();foreach(int s in new[]{-1,1}){Vector3 last=Vector3.zero;for(int k=0;k<=70;k++){float z=-90+k*2.8f;float edge=RiverX(z)+s*(8.5f+R(0,.5f));var e=new Vector3(edge,0,z);if(k>0){int n=v.Count;v.AddRange(new[]{last,e,new Vector3(103+s*330,0,z),new Vector3(103+s*330,0,z-2.8f)});t.AddRange(s<0?new[]{n,n+3,n+2,n,n+2,n+1}:new[]{n,n+1,n+2,n,n+2,n+3});int b=bv.Count;bv.AddRange(new[]{last,e,e+new Vector3(-s*.9f,-2.2f,0),last+new Vector3(-s*.9f,-2.2f,0)});bt.AddRange(s<0?new[]{b,b+1,b+2,b,b+2,b+3}:new[]{b,b+2,b+1,b,b+3,b+2});}last=e;}}
        MeshObject("Jungle floor",root,SaveMesh("KeyboardFloor",v,new[]{t}),Material("Grass",new Color(.27f,.42f,.16f))).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;MeshObject("River bank",root,SaveMesh("KeyboardBank",bv,new[]{bt}),Material("Bank",new Color(.36f,.24f,.16f),false,true));
        var sets=new Dictionary<string,(List<Vector3> v,List<int> t)>();foreach(var n in new[]{"Leafy","Light grass","Earth","Path","Scar","Dark scar"})sets[n]=(new List<Vector3>(),new List<int>());
        void Blob(string set,float x,float z,float rx,float rz,float y,float rough){var m=sets[set];int k=m.v.Count,n=16;m.v.Add(new Vector3(x,y,z));float phase=R(0,9);for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n,w=1+rough*(Mathf.Sin(a*3+phase)*.6f+R(-.5f,.5f));var p=new Vector3(x+Mathf.Sin(a)*rx*w,y,z+Mathf.Cos(a)*rz*w);float side=Mathf.Sign(x-RiverX(z)),d=(p.x-RiverX(p.z))*side;if(d<8.6f)p.x=RiverX(p.z)+side*8.6f;m.v.Add(p);m.t.AddRange(new[]{k,k+1+j,k+1+(j+1)%n});}}
        void Ribbon(string set,Vector3[] p,float width,float y,float rough){var m=sets[set];int k=m.v.Count;var pts=Smooth(p,2);for(int i=0;i<pts.Count;i++){var d=(pts[Mathf.Min(i+1,pts.Count-1)]-pts[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,d);var c=pts[i];c.y=y;m.v.Add(c-s*(width/2+R(-rough,rough)));m.v.Add(c+s*(width/2+R(-rough,rough)));if(i>0){int q=k+i*2;m.t.AddRange(new[]{q-2,q,q+1,q-2,q+1,q-1});}}}
        for(int i=0;i<200;i++){float x=R(-60,250),z=R(-10,100);if(Wet(new Vector3(x,0,z),3))continue;Blob(i%2==0?"Leafy":"Light grass",x,z,R(4,10),R(3,7),.006f+i*.0001f,.2f);}
        Ribbon("Scar",L(-70,61,0,62,40,61.5f,70,60,93,58.6f),11,.034f,.7f);Ribbon("Scar",L(114,56,135,54,156,52,168,50),11,.034f,.7f);foreach(float o in new[]{-2.6f,2.2f}){Ribbon("Dark scar",L(-70,61+o,0,62+o,40,61.5f+o,70,60+o,93,58.6f+o),1.6f,.04f,.4f);Ribbon("Dark scar",L(114,56+o,135,54+o,156,52+o),1.6f,.04f,.4f);}
        float y0=.044f;foreach(var c in Clearings){Blob("Earth",c.c.x,c.c.z,c.rx*1.02f,c.rz*1.02f,y0,.1f);y0+=.0006f;}foreach(var l in Trails){Ribbon("Path",l,4.6f,y0+.006f,.35f);y0+=.0006f;}Ribbon("Path",L(200,80,230,80,300,82),6,y0+.007f,.3f);
        for(int i=0;i<26;i++){var c=Clearings[i%Clearings.Length];float a=R(0,6.28f);Blob("Light grass",c.c.x+Mathf.Sin(a)*c.rx*.95f,c.c.z+Mathf.Cos(a)*c.rz*.95f,R(1.6f,3.4f),R(1.2f,2.6f),.062f+i*.0002f,.25f);}
        foreach(var (n,c) in new[]{("Leafy",new Color(.21f,.36f,.14f)),("Light grass",new Color(.36f,.50f,.18f)),("Earth",new Color(.66f,.46f,.27f)),("Path",new Color(.71f,.50f,.30f)),("Scar",new Color(.42f,.27f,.17f)),("Dark scar",new Color(.33f,.20f,.13f))})MeshObject(n,root,SaveMesh("Keyboard"+n,sets[n].v,new[]{sets[n].t}),Material(n,c)).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        // Loose papers: only looks.
        var pv=new List<Vector3>();var pt=new List<int>();foreach(var (c,rx,rz,count) in new[]{(new Vector3(140,0,40),20f,15f,230),(new Vector3(118,0,46),12f,20f,60),(new Vector3(90,0,58),10f,12f,60),(new Vector3(126,0,72),14f,9f,40),(new Vector3(158,0,54),9f,8f,35)})for(int i=0;i<count;i++){var p=c+new Vector3(R(-rx,rx),Wet(c)?.0f:.08f+R(0,.03f),R(-rz,rz));if(Wet(p,.6f))p.y=-.92f;var q=Quaternion.Euler(R(-7,7),R(0,360),R(-7,7));int k=pv.Count;foreach(var o in new[]{new Vector3(-.21f,0,-.29f),new Vector3(-.21f,0,.29f),new Vector3(.21f,0,.29f),new Vector3(.21f,0,-.29f)})pv.Add(p+q*o*1.15f);pt.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        MeshObject("Loose papers",root,SaveMesh("KeyboardPapers",pv,new[]{pt}),Material("Paper",new Color(.95f,.94f,.88f),false,true)).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static Transform riverFlow,fallFlow;
    static void Water()
    {
        var root=Group("River",dressing);var v=new List<Vector3>();var t=new List<int>();for(int k=0;k<=40;k++){float z=-90+k*4.8f;v.Add(new Vector3(RiverX(z)-10.2f,-1.05f,z));v.Add(new Vector3(RiverX(z)+10.2f,-1.05f,z));if(k>0){int q=k*2;t.AddRange(new[]{q-2,q,q+1,q-2,q+1,q-1});}}MeshObject("Water",root,SaveMesh("KeyboardWater",v,new[]{t}),Material("Water",new Color(.10f,.42f,.42f)));
        riverFlow=Group("Streaks",root);var sv=new List<Vector3>();var st=new List<int>();var band=new List<(float z,float x,float l,float w)>();for(int i=0;i<16;i++)band.Add((R(0,24),R(-7.4f,7.4f),R(2,5),R(.07f,.17f)));for(int r=-4;r<5;r++)foreach(var b in band){float z=b.z+r*24;if(z>94||z<-90)continue;float x=103.5f-(z-57)*.24f+b.x;int k=sv.Count;foreach(var (dz,s) in new[]{(0f,-1),(b.l,-1),(b.l,1),(0f,1)})sv.Add(new Vector3(x-dz*.24f+s*b.w,-1.02f,z+dz));st.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        var streak=MeshObject("Streaks",riverFlow,SaveMesh("KeyboardStreaks",sv,new[]{st}),Material("Streak",new Color(.62f,.86f,.84f),true));streak.isStatic=false;streak.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        // Waterfall, from the cliff top into the river.
        float fx=RiverX(100);Box("Waterfall",root,new Vector3(fx,12,101.6f),new Vector3(15,27,.6f),Material("Waterfall",new Color(.34f,.62f,.70f)));fallFlow=Group("Falling strips",root);for(int i=0;i<11;i++)for(int k=0;k<5;k++){var b=Box("Strip",fallFlow,new Vector3(fx-7+i*1.4f+R(-.3f,.3f),k*6+R(0,1.4f),101.2f),new Vector3(R(.16f,.5f),R(2.6f,4.6f),.12f),Material("Strip",new Color(.72f,.90f,.94f),true));b.isStatic=false;b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        Sphere();for(int i=0;i<16;i++)Ball(root,new Vector3(fx+R(-7.5f,7.5f),-.9f,R(98.6f,101)),R(.8f,1.7f),Material("Foam",new Color(.90f,.96f,.97f)));
        // Two rows of stepping stones, flat and touching.
        foreach(var (a,b) in new[]{(new Vector3(98.6f,0,31),new Vector3(120.4f,0,31)),(new Vector3(86,0,84),new Vector3(107.6f,0,81.6f))}){var ground=Group("Ground / stones",solid);ground.SetPositionAndRotation((a+b)/2+Vector3.down*.05f,Quaternion.LookRotation(b-a));ground.gameObject.AddComponent<BoxCollider>().size=new Vector3(2.7f,.1f,Vector3.Distance(a,b));int n=9;for(int i=0;i<n;i++){var p=Vector3.Lerp(a,b,(i+.5f)/n);var hex=Hex(root,p+Vector3.up*.02f,1.56f+R(0,.12f),2.3f,Material("Stepping stone",new Color(.50f,.49f,.44f)));hex.transform.rotation=Quaternion.Euler(0,R(0,60),0);}}
    }
    static Mesh ballMesh;static GameObject Ball(Transform parent,Vector3 at,float r,Material m){if(ballMesh==null){var v=new List<Vector3>();var t=new List<int>();var wild=ball.Select(q=>q*R(.86f,1.12f)).ToArray();for(int i=0;i<ballFaces.Length;i++){v.Add(wild[ballFaces[i]]);t.Add(i);}ballMesh=SaveMesh("KeyboardBall",v,new[]{t});}var g=MeshObject("Ball",parent,ballMesh,m);g.transform.position=at;g.transform.localScale=Vector3.one*r;g.transform.rotation=Quaternion.Euler(R(0,360),R(0,360),0);return g;}
    static GameObject Hex(Transform parent,Vector3 top,float r,float deep,Material m){var v=new List<Vector3>();var t=new List<int>();void Tri(Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.AddRange(new[]{a,b,c});t.AddRange(new[]{k,k+1,k+2});}for(int j=0;j<6;j++){float a=j*Mathf.PI/3,b=(j+1)*Mathf.PI/3;Vector3 p=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)),q=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));Tri(Vector3.zero,p,q);var d=Vector3.down;Tri(p,p*1.1f+d,q*1.1f+d);Tri(p,q*1.1f+d,q);}var g=MeshObject("Stone",parent,SaveMesh("KeyboardHex",v,new[]{t}),m);g.transform.position=top;g.transform.localScale=new Vector3(r,deep,r);return g;}

    // ---- The plane
    static Material Hull{get{string path=Folder+"/Hull.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonMilitary/Materials/Vehicles/PolygonMilitary_Mat_Air_Vehicles_01.mat"));AssetDatabase.CreateAsset(m,path);}m.color=Color.white;return m;}}
    static readonly List<GameObject> planeLit=new List<GameObject>(),planeDark=new List<GameObject>(),campLit=new List<GameObject>(),campDark=new List<GameObject>(),lampLit=new List<GameObject>(),lampDark=new List<GameObject>();static TMP_Text terminalText;
    static void Plane()
    {
        foreach(var l in new[]{planeLit,planeDark,campLit,campDark,lampLit,lampDark})l.Clear();
        var root=Group("The plane",world);var g=Prop("SM_Veh_TransportPlane_Destroyed_Fuselage_01",root,Vector3.zero,0,1.71f,false);g.transform.rotation=Quaternion.Euler(0,90,0)*Quaternion.Euler(-7,0,0);var b=Bounds(g);g.transform.position+=new Vector3(103-b.center.x,-5.55f-b.min.y,55.85f-b.center.z);
        // One model, cut into roof, low walls and two wings, so that each can fade by itself.
        var f=g.GetComponentsInChildren<MeshFilter>().OrderByDescending(q=>q.sharedMesh.vertexCount).First();var m=f.transform.localToWorldMatrix;var src=f.sharedMesh;var vs=src.vertices.Select(p=>m.MultiplyPoint3x4(p)).ToArray();var uv=src.uv;var parts=Enumerable.Range(0,4).Select(_=>(v:new List<Vector3>(),u:new List<Vector2>(),t:new List<int>())).ToArray();
        for(int s=0;s<src.subMeshCount;s++){var tri=src.GetTriangles(s);for(int i=0;i<tri.Length;i+=3){var c=(vs[tri[i]]+vs[tri[i+1]]+vs[tri[i+2]])/3;int k=c.z<50.8f?2:c.z>63.2f?3:c.y>Deck+1.7f?1:0;for(int j=0;j<3;j++){parts[k].v.Add(vs[tri[i+j]]);parts[k].u.Add(uv.Length>0?uv[tri[i+j]]:Vector2.zero);parts[k].t.Add(parts[k].v.Count-1);}}}
        Object.DestroyImmediate(g);var names=new[]{"Low walls","Roof","South wing","North wing"};var made=parts.Select((p,i)=>MeshObject(names[i],root,SaveMesh("KeyboardPlane"+i,p.v,new[]{p.t},p.u),Hull)).ToArray();
        for(int i=1;i<4;i++){var q=Bounds(made[i]);var space=Group("Camera volume / "+names[i],root);var volume=new Bounds(q.center,q.size);if(i==1){volume.SetMinMax(new Vector3(83,Deck+1,51.6f),new Vector3(124,q.max.y,62.4f));}else{float low=Mathf.Max(3.4f,q.min.y);volume.SetMinMax(new Vector3(q.min.x,low,q.min.z),q.max);}Occlude(space,volume,new[]{made[i].GetComponent<Renderer>()},null);}
        File.WriteAllText(Evidence+"/plane.txt",string.Join("\n",made.Select(q=>q.name+" "+Bounds(q))));
        // The deck and its two ramps. The brief's floor is level.
        var deck=Material("Deck",new Color(.45f,.43f,.39f));var tread=Material("Deck line",new Color(.35f,.33f,.30f));var d=Box("Ground / deck",solid,new Vector3(103,Deck-.15f,57),new Vector3(35,.3f,8.6f),deck,true);foreach(float x in Enumerable.Range(0,11).Select(i=>87f+i*3.2f))Box("Tread",dressing,new Vector3(x,Deck+.012f,57),new Vector3(.12f,.02f,8.4f),tread);
        foreach(var (x0,x1) in new[]{(80.4f,85.6f),(125.8f,120.4f)}){var low=new Vector3(x0,0,57);var high=new Vector3(x1,Deck,57);var ramp=Box("Ground / ramp",solid,Vector3.zero,new Vector3(6.4f,.24f,Vector3.Distance(low,high)+.3f),deck,true);ramp.transform.position=(low+high)/2;ramp.transform.rotation=Quaternion.LookRotation(high-low);ramp.transform.position-=ramp.transform.up*.12f;for(int i=1;i<6;i++){var bar=Box("Ramp bar",dressing,Vector3.zero,new Vector3(6,.06f,.16f),tread);bar.transform.position=Vector3.Lerp(low,high,i/6f)+Vector3.up*.03f;bar.transform.rotation=ramp.transform.rotation;}}
        foreach(int s in new[]{-1,1}){var wall=Group("Plane wall",solid);wall.position=new Vector3(103.5f,4,57+s*4.75f);wall.gameObject.AddComponent<BoxCollider>().size=new Vector3(35,8,.7f);}
        // Boxes to hide behind, as listed in the brief.
        Stack(new Vector3(110,Deck,58.7f),4.2f,.9f);Stack(new Vector3(112.8f,Deck,60),.9f,3);Stack(new Vector3(96,Deck,55),4,.8f);Stack(new Vector3(97,Deck,58.9f),4,.8f);
        // The terminal.
        var desk=Fit("SM_Prop_Desk_01",solid,new Vector3(108.7f,Deck,53.7f),new Vector3(3.6f,1.5f,1.4f));var top=Bounds(desk).max.y;Box("Monitor foot",dressing,new Vector3(108.7f,top+.12f,53.5f),new Vector3(.7f,.24f,.4f),Material("Monitor",new Color(.12f,.13f,.15f)));Box("Monitor",dressing,new Vector3(108.7f,top+.95f,53.4f),new Vector3(2.2f,1.45f,.16f),Material("Monitor",new Color(.12f,.13f,.15f)));
        Pair(planeLit,planeDark,dressing,new Vector3(108.7f,top+.95f,53.5f),new Vector3(2,1.25f,.06f),0);terminalText=Words("",root,new Vector3(108.7f,top+.95f,53.56f),Quaternion.Euler(0,180,0),new Vector2(2,1.2f),3.4f,new Color(.03f,.16f,.20f));
        foreach(float x in new[]{91f,101,115}){var strip=Box("Cabin lamp",world,new Vector3(x,6.6f,61),new Vector3(2.6f,.16f,.2f),Glow("Lamp",new Color(1,.86f,.56f),2.4f));planeLit.Add(strip);strip.isStatic=false;}planeLit.Add(Lamp("Plane light",new Vector3(106,6,57),new Color(1,.88f,.7f),38,16).gameObject);
    }
    static Material ScreenOn=>Glow("Screen on",new Color(.42f,.86f,.93f),1.7f);
    static void Pair(List<GameObject> on,List<GameObject> off,Transform parent,Vector3 at,Vector3 size,float yaw){var a=Box("Screen, on",parent,at,size,ScreenOn,false,yaw);var b=Box("Screen, off",parent,at,size,Material("Screen off",new Color(.05f,.07f,.09f)),false,yaw);a.isStatic=b.isStatic=false;on.Add(a);off.Add(b);}
    static void Stack(Vector3 at,float w,float d)
    {
        var root=Group("Stack of record boxes",solid);root.position=at;var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*1.1f;c.size=new Vector3(w,2.2f,d);var card=new[]{Material("Card 1",new Color(.74f,.53f,.32f)),Material("Card 2",new Color(.66f,.46f,.27f)),Material("Card 3",new Color(.80f,.60f,.38f))};bool wide=w>=d;float l=Mathf.Max(w,d);int n=Mathf.RoundToInt(l/1.05f);
        for(int i=0;i<n;i++)for(int k=0;k<2;k++){float o=-l/2+(i+.5f)*l/n;Box("Record box",root,new Vector3(wide?o:0,.53f+k*1.08f,wide?0:o),new Vector3(wide?l/n*.94f:d>w?w:1,1.04f,wide?d:l/n*.94f),card[dice.Next(3)],false,R(-4,4));}
    }

    static ParticleSystem Fire(Vector3 at,float size)
    {
        foreach(int i in Enumerable.Range(0,3)){var log=Box("Charred wood",dressing,at+Quaternion.Euler(0,i*60,0)*new Vector3(0,.2f,.2f),new Vector3(.3f,.3f,2)*size,Material("Charred",new Color(.12f,.08f,.07f)),false,i*60);log.isStatic=true;}
        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonMilitary/Prefabs/FX/FX_Fire_Small_01.prefab"),world);g.transform.position=at+Vector3.up*.3f;g.transform.localScale=Vector3.one*size*1.7f;foreach(var l in g.GetComponentsInChildren<Light>())l.enabled=false;var c=Group("Fire, solid",solid);c.position=at+Vector3.up;c.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.8f,2,1.8f)*size;return null;
    }
    static void Wreckage()
    {
        GameObject Piece(string n,Vector3 at,float yaw,Vector3 tilt){var g=Prop(n,solid,Vector3.zero,0,1.71f,false);g.transform.rotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(tilt);foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Hull).ToArray();var b=Bounds(g);g.transform.position+=new Vector3(at.x-b.center.x,at.y-b.min.y,at.z-b.center.z);foreach(var q in g.GetComponentsInChildren<MeshFilter>())q.gameObject.AddComponent<MeshCollider>().sharedMesh=q.sharedMesh;var volume=Bounds(g);var space=Group("Camera volume / "+n,world);Occlude(space,volume,g.GetComponentsInChildren<Renderer>(),null);return g;}
        Piece("SM_Veh_TransportPlane_Destroyed_Tail_01",new Vector3(35,-.5f,64),75,Vector3.zero);Piece("SM_Veh_TransportPlane_Destroyed_Cockpit_01",new Vector3(163.5f,-.9f,50.4f),100,Vector3.zero);Fire(new Vector3(25,0,57),1.1f);Fire(new Vector3(150.6f,0,58.6f),1);
        // The engine: a drum with an orange band, still burning.
        var e=LogAcross(EngineAt,6.4f,22,3);e.name="Torn-off engine";var skin=e.GetComponentInChildren<MeshRenderer>();skin.sharedMaterials=new[]{Material("Engine",new Color(.42f,.42f,.42f)),Material("Engine inside",new Color(.10f,.09f,.09f))};Box("Orange band",e,new Vector3(-2.4f,1.5f,0),new Vector3(.9f,3.05f,3.05f),Material("Orange",new Color(.80f,.28f,.10f)));Fire(EngineAt+new Vector3(1.6f,1.2f,3),1.5f);
        var smoke=Group("Smoke",world).gameObject.AddComponent<ParticleSystem>();smoke.transform.position=EngineAt+new Vector3(.6f,4,1.4f);var m=smoke.main;m.loop=true;m.prewarm=true;m.maxParticles=40;m.startLifetime=6.5f;m.startSpeed=0;m.startSize=new ParticleSystem.MinMaxCurve(1.2f,1.9f);m.startRotation3D=true;m.startRotationX=m.startRotationY=m.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);m.startColor=new ParticleSystem.MinMaxGradient(new Color(.27f,.26f,.27f),new Color(.42f,.41f,.42f));m.simulationSpace=ParticleSystemSimulationSpace.World;var em=smoke.emission;em.rateOverTime=4.2f;var sh=smoke.shape;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=.7f;var vel=smoke.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.x=new ParticleSystem.MinMaxCurve(-1.4f,-.7f);vel.y=new ParticleSystem.MinMaxCurve(2.6f,3.6f);vel.z=new ParticleSystem.MinMaxCurve(.1f,.8f);var grow=smoke.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(.65f,2),new Keyframe(1,.05f)));var pr=smoke.GetComponent<ParticleSystemRenderer>();pr.renderMode=ParticleSystemRenderMode.Mesh;pr.mesh=ballMesh;pr.sharedMaterial=Material("Smoke",new Color(.34f,.33f,.34f));pr.shadowCastingMode=ShadowCastingMode.Off;
        // Snapped trees beside the scar, and metal pieces.
        foreach(var (x,z,yaw,l) in new[]{(8f,69.6f,12f,8f),(52f,69f,-14f,7f),(63f,66.4f,30f,5f),(132f,62.4f,-8f,7f),(146,60.6f,18,5),(166,42.4f,70,6),(98,20,8,6),(188,68.5f,-20,6)})LogAcross(new Vector3(x,0,z),l,yaw,1.1f);
        for(int i=0;i<16;i++){var c=new[]{new Vector3(48,0,61),new Vector3(74,0,58),new Vector3(136,0,57),new Vector3(66,0,30)}[i%4]+new Vector3(R(-9,9),0,R(-5,5));if(!Wet(c,1))P("SM_Prop_Vehicle_Debris_0"+Pick(1,3),c.x,c.z,dice.Next(360),R(1.4f,2),false);}
    }
    static void Net(string prefab,float x,float z,float yaw,float scale){var g=P(prefab,x,z,yaw,scale,false);var b=Bounds(g);foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Net cloth",new Color(.37f,.34f,.19f),true,true)).ToArray();Veil(g);foreach(var s in new[]{new Vector3(b.min.x+.4f,0,b.min.z+.4f),new Vector3(b.max.x-.4f,0,b.min.z+.4f),new Vector3(b.min.x+.4f,0,b.max.z-.4f),new Vector3(b.max.x-.4f,0,b.max.z-.4f)}){var post=Group("Net post",solid);post.position=s+Vector3.up;post.gameObject.AddComponent<BoxCollider>().size=new Vector3(.4f,2,.4f);}}
    static void Desk(Vector3 at,float yaw,List<GameObject> on,List<GameObject> off)
    {
        var d=Fit("SM_Prop_Desk_01",solid,at,new Vector3(3.5f,1.45f,1.5f),yaw);foreach(var r in d.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Desk",new Color(.27f,.26f,.24f))).ToArray();float top=1.45f;var q=Quaternion.Euler(0,yaw,0);foreach(var (o,s) in new[]{(new Vector3(0,top+.12f,.2f),new Vector3(.6f,.24f,.36f)),(new Vector3(0,top+.8f,.3f),new Vector3(1.7f,1.1f,.13f))})Box("Monitor",dressing,at+q*o,s,Material("Monitor",new Color(.12f,.13f,.15f)),false,yaw);Pair(on,off,dressing,at+q*new Vector3(0,top+.8f,.21f),new Vector3(1.54f,.94f,.05f),yaw);Box("Keyboard",dressing,at+q*new Vector3(0,top+.04f,-.32f),new Vector3(1,.06f,.34f),Material("Monitor",new Color(.12f,.13f,.15f)),false,yaw);var c=at+q*new Vector3(.2f,0,-1.7f);P("WorkChair1_C1",c.x,c.z,yaw+R(-30,30),2,false);
    }
    static void Camp()
    {
        // Five desks in two rows; G6 walks the aisle between them.
        foreach(var (x,z,yaw) in new[]{(133.4f,41.6f,0f),(140f,41.8f,-6f),(146.6f,42.4f,8f),(137.4f,33.4f,180f),(144.4f,33.2f,172f)})Desk(new Vector3(x,0,z),yaw,campLit,campDark);
        Net("SM_Bld_CamoNet_Tent_04",131,44.6f,14,1.7f);Net("SM_Bld_CamoNet_Tent_02",158.6f,41,80,1.6f);
        foreach(var (n,x,z,yaw,s) in new[]{("SM_Prop_Crate_Stack_01",124.8f,36.4f,10f,2f),("SM_Prop_Crate_Stack_01",131.4f,30.6f,-14f,2f),("SM_Prop_Crate_Stack_02",127f,42.6f,20f,1.7f),("SM_Prop_Barrel_Stack_01",128.6f,49.6f,0f,2f),("SM_Prop_Barrel_Stack_01",151.6f,46.8f,30f,2f),("SM_Prop_Barrel_Stack_01",159.6f,36.4f,0f,1.9f),("SM_Prop_Crate_Stack_01",153.4f,41,70f,1.8f),("SM_Prop_Crate_Stack_01",149,30.8f,4f,2f)})P(n,x,z,yaw,s);
        // The crates to wait behind while the three guards pass: (152, 30).
        P("SM_Prop_Crate_Stack_01",152,32.4f,0,2);
        foreach(var (x,z) in new[]{(136.6f,46.6f),(143f,46.9f),(148.6f,37.2f)})Stack(new Vector3(x,0,z),2,.9f);
        var gen=P("SM_Prop_Generator_Large_01",Generator.x,Generator.z,0,1.7f);gen.name="Generator";
        foreach(var at in new[]{new Vector3(130,5,40.6f),new Vector3(150,5,41),new Vector3(141,5,37.6f)}){Box("Lamp pole",dressing,new Vector3(at.x,at.y/2,at.z),new Vector3(.16f,at.y,.16f),Material("Lamp pole",new Color(.25f,.20f,.18f)));var a=Box("Lamp, on",world,at,new Vector3(.9f,.4f,.6f),Glow("Lamp",new Color(1,.86f,.56f),2.4f));var b=Box("Lamp, off",world,at,new Vector3(.9f,.4f,.6f),Material("Lamp off",new Color(.22f,.21f,.19f)));a.isStatic=b.isStatic=false;lampLit.Add(a);lampDark.Add(b);}lampLit.Add(Lamp("Camp light west",new Vector3(131,4.6f,39),new Color(1,.84f,.6f),26,17).gameObject);lampLit.Add(Lamp("Camp light east",new Vector3(149.6f,4.6f,39.4f),new Color(1,.84f,.6f),26,17).gameObject);
        Cable("Orange cable",L(120.6f,58.6f,126.4f,59.8f,130,55,132.6f,50,135.8f,45,136,37.6f,142,37,149,38.6f,153.6f,35.6f,157,32.4f),.13f,Material("Cable orange",new Color(.92f,.42f,.10f)));
    }
    static void Cable(string name,Vector3[] way,float r,Material m){var p=Smooth(way,2);var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<p.Count;i++){var d=(p[Mathf.Min(i+1,p.Count-1)]-p[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,d);float y=p[i].x<125.8f?Mathf.Clamp01((125.8f-p[i].x)/5.4f)*Deck:0;foreach(var o in new[]{-s*r*1.4f,Vector3.up*r*1.6f,s*r*1.4f})v.Add(p[i]+o+Vector3.up*(y+.07f));if(i>0){int k=(i-1)*3;t.AddRange(new[]{k,k+3,k+4,k,k+4,k+1,k+1,k+4,k+5,k+1,k+5,k+2});}}MeshObject(name,dressing,SaveMesh("Keyboard "+name,v,new[]{t}),m);}
    static void Glades()
    {
        Desk(new Vector3(133,0,80),0,campLit,campDark);Net("SM_Bld_CamoNet_Tent_01",142,83.4f,10,1.7f);foreach(var (n,x,z,yaw) in new[]{("SM_Prop_Crate_Stack_01",120.4f,80.6f,20f),("SM_Prop_Barrel_Stack_01",128.4f,83f,0f),("SM_Prop_Crate_Stack_01",136.6f,73.4f,50f),("SM_Prop_Barrel_Stack_01",62,79.4f,0),("SM_Prop_Crate_Stack_01",73.6f,81.6f,25),("SM_Prop_Crate_Stack_01",62.6f,37,0),("SM_Prop_Barrel_Stack_01",79.6f,31.4f,0),("SM_Prop_Crate_Stack_01",30.4f,34.8f,15),("SM_Prop_Barrel_Stack_01",22.6f,24.8f,0),("SM_Prop_Crate_Stack_01",186.6f,70.6f,30),("SM_Prop_Crate_Stack_01",168.8f,75.8f,0),("SM_Prop_Barrel_Stack_01",181.4f,77.4f,0)})P(n,x,z,yaw,1.9f);
        Net("SM_Bld_CamoNet_Tent_02",67,90,0,1.7f);Net("SM_Bld_CamoNet_Tent_01",20,33.6f,20,1.6f);var truck=P("SM_Veh_Truck_01",176,69.4f,28,1.7f);truck.name="Parked truck";
    }
    static void Cliffs()
    {
        var root=Group("Cliffs",dressing);var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>(),new List<int>()};void Tri(int s,Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.AddRange(new[]{a,b,c});t[s].AddRange(new[]{k,k+1,k+2});}float fx=RiverX(100);
        var rows=new[]{(0f,0f),(9f,2.2f),(11f,6f),(20f,8.4f),(23f,14f),(27f,40f)};int n=76;var grid=new Vector3[n+1,rows.Length];for(int i=0;i<=n;i++){float x=-70+i*4.4f;float open=Mathf.Clamp01(1-Mathf.Abs(x-fx)/12);for(int j=0;j<rows.Length;j++)grid[i,j]=new Vector3(x+R(-1,1),rows[j].Item1+(j>0?R(-1.2f,1.2f):0),102+rows[j].Item2+R(-1.3f,1.3f)*(1-open)+(j==0?-.6f:0));}
        for(int i=0;i<n;i++)for(int j=0;j<rows.Length-1;j++){int s=j==1||j==4?2:dice.Next(3)==0?1:0;Tri(s,grid[i,j],grid[i,j+1],grid[i+1,j+1]);Tri(j==1||j==4?2:dice.Next(3)==0?1:0,grid[i,j],grid[i+1,j+1],grid[i+1,j]);}
        MeshObject("Cliff",root,SaveMesh("KeyboardCliff",v,t),Material("Cliff light",new Color(.63f,.46f,.29f),false,true),Material("Cliff dark",new Color(.50f,.35f,.22f),false,true),Material("Cliff grass",new Color(.33f,.47f,.18f),false,true));
        for(int i=0;i<60;i++){float x=R(-66,256);if(Mathf.Abs(x-fx)<9)continue;bool high=i%3==0;Ball(root,new Vector3(x,high?21.6f:10.2f,high?R(111,114):R(105,107.4f)),R(1.1f,2.1f),Material("Bush 1",new Color(.25f,.43f,.15f)));}
    }
    static void Jungle()
    {
        var root=Group("Palms",dressing);var bushes=Group("Bushes",dressing);var sources=new[]{"Tropical Islands/Palm3_straight","Tropical Islands/Palm3_leaning","Tropical Islands/TropicalPalmPC"};string small="Tropical Islands/Palm3_Small";var way=Trails.Concat(new[]{L(82,53.6f,124,53.6f),L(82,60.4f,124,60.4f),L(97,31,121,31),L(86,84,107,82)}).SelectMany(l=>Smooth(l,1)).Concat(Clearings.SelectMany(c=>new[]{c.c,c.c+Vector3.right*c.rx*.6f,c.c+Vector3.left*c.rx*.6f,c.c+Vector3.back*c.rz*.6f,c.c+Vector3.forward*c.rz*.6f})).ToArray();
        var stand=new List<Vector3>();int near=0,far=0;var info="";foreach(var n in sources.Append(small)){var g=AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(n));info+=n+" "+g.GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh!=null?f.sharedMesh.vertexCount:0)+" lod "+(g.GetComponentInChildren<LODGroup>(true)!=null)+"\n";foreach(var m in g.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct())if(!m.enableInstancing)info+="  not instanced "+m.name+"\n";}
        for(int i=0;i<9000&&stand.Count<430;i++){var p=new Vector3(R(-46,236),0,R(-34,100));if(OnTrail(p,1.6f)||Wet(p,1.6f)||Mathf.Abs(p.z-60)<7.4f&&p.x<96||Mathf.Abs(p.z-54)<7&&p.x>112&&p.x<174||p.x>80&&p.x<127&&p.z>50&&p.z<64)continue;if(Trails.Any(l=>ToLine(p,l)<5)||Shots.Any(l=>ToLine(p,l)<6))continue;// The camera hangs 10.6 units south of the player: no crown may stand in that strip.
            if(way.Any(w=>w.z-p.z>0&&w.z-p.z<20&&Mathf.Abs(w.x-p.x)<7.5f))continue;bool edge=OnTrail(p,9);float gap=edge?4.6f:6.4f;if(stand.Any(q=>(q-p).sqrMagnitude<gap*gap))continue;stand.Add(p);
            // South of a path a tall crown would stand between the camera and the player: there, only small ones.
            bool low=way.Any(w=>w.z-p.z>0&&w.z-p.z<20&&Mathf.Abs(w.x-p.x)<8);var g=Prop(low?small:sources[dice.Next(3)],root,p,dice.Next(360),low?R(1.05f,1.35f):R(.92f,1.25f),false);if(!edge){far++;foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;continue;}near++;if(low)continue;var b=Bounds(g);var space=Group("Camera volume / palm",world);b.min=new Vector3(b.min.x,b.max.y*.42f,b.min.z);Occlude(space,new Bounds(b.center,Vector3.Scale(b.size,new Vector3(.8f,1,.8f))),g.GetComponentsInChildren<Renderer>(),null);}
        // Bushes and ferns close the edge of every path.
        int k=0;for(int i=0;i<6000&&k<330;i++){var p=new Vector3(R(-8,214),0,R(8,98));if(OnTrail(p,.5f)||!OnTrail(p,4)||Wet(p,1)||p.x>80&&p.x<127&&p.z>50&&p.z<64||Mathf.Abs(p.z-60)<5&&p.x<96)continue;k++;int c=k%6;if(c<3){float s=R(.8f,1.5f);var g=Ball(bushes,p+Vector3.up*s*.45f,s,Material("Bush "+(1+c%2),c%2==0?new Color(.25f,.43f,.15f):new Color(.36f,.54f,.18f)));g.transform.localScale=new Vector3(s*1.25f,s*.85f,s*1.25f);}else if(c==3)P("Military/SM_Env_Fern_01",p.x,p.z,dice.Next(360),R(1.1f,1.7f),false);else if(c==4)P("Military/SM_Env_Plant_03",p.x,p.z,dice.Next(360),R(1.4f,2.2f),false);else Stone(p,R(1,2.2f),false,new Color(.46f,.40f,.33f));}
        foreach(var g in dressing.GetComponentsInChildren<Transform>(true).Where(q=>q.name.Contains("SM_Env_Fern")||q.name.Contains("SM_Env_Plant")))foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Fern",new Color(.30f,.48f,.17f),false,true)).ToArray();
        File.WriteAllText(Evidence+"/palms.txt",info+"near "+near+" far "+far+" bushes "+k+" occluders "+occluders.Count);
    }
    // Where the cutscene cameras fly: nothing tall here.
    static readonly Vector3[][] Shots={L(-34,24,0,24),L(-4,12,14,16),L(52,8,92,18),L(4,22,24,27),L(196,72,212,78),L(148,46,156,44),L(138,14,143,22),L(134,20,148,22)};
    static void Hiding()
    {
        for(int i=0;i<5;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.identity);crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Late sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(38,48,0);sun.color=new Color(1,.86f,.64f);sun.intensity=1.75f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;RenderSettings.sun=sun;
        Lamp("Fire glow",EngineAt+new Vector3(1.6f,3.4f,3),new Color(1,.55f,.25f),42,14);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.01f;RenderSettings.fogColor=new Color(.6603774f,.6603774f,.6603774f);/* set by hand in the editor */RenderSettings.fogStartDistance=110;RenderSettings.fogEndDistance=620;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Evening sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Evening sky.mat");}sky.SetColor("_Zenith",new Color(.52f,.60f,.66f));sky.SetColor("_Shade",new Color(.72f,.64f,.55f));sky.SetColor("_Lit",new Color(.96f,.86f,.70f));sky.SetColor("_Glow",new Color(.92f,.80f,.62f));sky.SetFloat("_Cover",.35f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.62f,.60f,.54f);RenderSettings.ambientEquatorColor=new Color(.50f,.46f,.38f);RenderSettings.ambientGroundColor=new Color(.30f,.27f,.20f);
        string path=Folder+"/Keyboard grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(Color.white);c.postExposure.Override(.1f);c.saturation.Override(8);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(8);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=Quaternion.Euler(55,0,0)*Vector3.back*18.5f;
    static void CaptureLook()
    {
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(103,52,-6),new Vector3(103,0,62),false,0,54);RenderSettings.fog=false;Capture("after-map",new Vector3(103,180,55),new Vector3(103,0,55),true,58);RenderSettings.fog=fog;
        foreach(var (n,p) in new[]{("start",Start),("tail",new Vector3(46,0,49)),("ramp",Foot),("plane",new Vector3(106,Deck,57)),("stones",new Vector3(108,0,31)),("camp",new Vector3(141,0,37.6f)),("generator",GeneratorUse),("north-stones",new Vector3(97,0,83)),("glade",DataUse),("cockpit",new Vector3(152,0,53)),("truck",new Vector3(173,0,79))})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)r.enabled=false;}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone)foreach(var r in e.shell)r.enabled=true;
        }
    }
    static partial void PopulateMission();
    static void Populate()=>PopulateMission();
}
