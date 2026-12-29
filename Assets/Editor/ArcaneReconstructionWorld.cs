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

// The old storage site on two rises of red earth. X runs east and Z north, as in the brief.
public static partial class ArcaneReconstruction
{
    static readonly Vector3 Start=new Vector3(-6,0,38.4f),Table=new Vector3(38,0,12.4f),StoresAt=new Vector3(75.5f,0,12.6f),BoardAt=new Vector3(83.4f,0,66.4f),ClothAt=new Vector3(58,0,82.7f),CanAt=new Vector3(45.8f,0,81.9f),CrossAt=new Vector3(24.9f,0,79.4f),HideoutAt=new Vector3(15.5f,0,79.4f),TagAt=new Vector3(12.1f,0,78.5f),HeliAt=new Vector3(60,0,53.6f),Exit=new Vector3(172,0,40);
    const float PlainY=-7;
    // Doors of the nine open containers, in the order in which the searchers reach them.
    static readonly Vector3[] Doors={new Vector3(74,0,62),new Vector3(53,0,62),new Vector3(32,0,62),new Vector3(71,0,43),new Vector3(49,0,43),new Vector3(27,0,43),new Vector3(74,0,21),new Vector3(52,0,21),new Vector3(30,0,21)};
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(10,0,20),new Vector3(2.8f,0,0),0),(new Vector3(57,0,25),new Vector3(2.8f,0,0),0),(new Vector3(67.6f,0,66),new Vector3(0,0,-2.8f),0),(new Vector3(36,0,45),new Vector3(0,0,-2.8f),0),(new Vector3(117.6f,0,69.6f),new Vector3(0,0,2.8f),0),(new Vector3(119.4f,0,12.6f),new Vector3(0,0,-2.8f),0),(new Vector3(152.4f,0,13),new Vector3(0,0,-2.8f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("shed table",Table),("stores",StoresAt),("board",new Vector3(83.4f,0,64)),("cloth",ClothAt),("can",CanAt),("cross",CrossAt),("hideout",new Vector3(19,0,79.4f)),("tag",TagAt),("load list",new Vector3(60,0,50)),("bridge west",new Vector3(88,0,40)),("bridge east",new Vector3(107,0,40)),("pipe west",new Vector3(85.4f,0,77.3f)),("pipe east",new Vector3(109,0,77.3f)),("south path",new Vector3(136,0,8)),("north path",new Vector3(136,0,77.4f)),("gate",new Vector3(163,0,40)),("exit",Exit)};
    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();crosses.Clear();flutters.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            foreach(var step in new Action[]{Ground,Fences,Containers,West,Hideout,East,Plain,Decals,Hiding,Lighting,Bake,Populate,()=>CampaignSeeThroughSetup.AddBases("ARCANE BREEZE"),Save})step();File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Arcane environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.name).ToArray();crew.AddRange(all.Where(g=>!g.name.Contains("Hostage")).Take(13));Require(crew.Count==13,"Thirteen guards, found "+crew.Count);
        var post=crew[0].transform.parent;while(post!=null&&post.parent!=null)post=post.parent;foreach(var g in all.Except(crew))g.gameObject.SetActive(false);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||keep.Contains(r.name)||r.name.Contains("BodyHide - 0")||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
    }

    // ---- Two rises of red earth, the channel between them, and the plain below
    static readonly Color Red=new Color(.58f,.37f,.25f);
    static void Ground()
    {
        var root=Group("Ground picture",dressing);foreach(var (name,x0,x1) in new[]{("west",-16f,90f),("east",104f,186f)}){var g=Group("Ground / "+name,solid);g.position=new Vector3((x0+x1)/2,-.5f,45.5f);g.gameObject.AddComponent<BoxCollider>().size=new Vector3(x1-x0,1,104);}
        // Tops with a ragged rim, and earth sides in four bands.
        var top=new List<Vector3>();var tt=new List<int>();var side=new List<Vector3>();var bands=new[]{new List<int>(),new List<int>()};
        foreach(var (x0,x1) in new[]{(-70f,90f),(104f,250f)})
        {
            var ring=new List<Vector3>();void Edge(Vector3 a,Vector3 b){int n=Mathf.CeilToInt(Vector3.Distance(a,b)/5);for(int i=0;i<n;i++)ring.Add(Vector3.Lerp(a,b,i/(float)n)+new Vector3(R(-.5f,.5f),0,R(-.5f,.5f)));}
            float s=-7.6f,n0=98.6f;Edge(new Vector3(x0,0,s),new Vector3(x0,0,n0));Edge(new Vector3(x0,0,n0),new Vector3(x1-5,0,n0));Edge(new Vector3(x1-5,0,n0),new Vector3(x1,0,n0-5));Edge(new Vector3(x1,0,n0-5),new Vector3(x1,0,s+5));Edge(new Vector3(x1,0,s+5),new Vector3(x1-5,0,s));Edge(new Vector3(x1-5,0,s),new Vector3(x0,0,s));
            var mid=new Vector3((x0+x1)/2,0,45);int c=top.Count;top.Add(mid);top.AddRange(ring);for(int i=0;i<ring.Count;i++)tt.AddRange(new[]{c,c+1+i,c+1+(i+1)%ring.Count});
            var rows=new[]{(0f,0f),(-1.5f,.7f),(-3.2f,1.1f),(-5,2.1f),(-7.1f,4.4f)};var grid=rows.Select((r,j)=>ring.Select(p=>{var o=p-mid;o.x=Mathf.Sign(p.x-mid.x)*(Mathf.Abs(p.x-(p.x<mid.x?x0:x1))<6?1:0);o.z=Mathf.Abs(p.z-s)<6?-1:Mathf.Abs(p.z-n0)<6?1:0;o.y=0;return p+o.normalized*(r.Item2+(j>0?R(-.4f,.4f):0))+Vector3.up*(r.Item1+(j>0&&j<4?R(-.25f,.25f):0));}).ToArray()).ToArray();
            for(int j=0;j<4;j++)for(int i=0;i<ring.Count;i++){int k=(i+1)%ring.Count,q=side.Count;side.AddRange(new[]{grid[j][i],grid[j][k],grid[j+1][k],grid[j][i],grid[j+1][k],grid[j+1][i]});bands[j%2].AddRange(new[]{q,q+2,q+1,q+3,q+5,q+4});}
        }
        MeshObject("Red earth",root,SaveMesh("ArcaneTop",top,new[]{tt}),Material("Red earth",Red)).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;MeshObject("Earth sides",root,SaveMesh("ArcaneSide",side,bands),Material("Earth side light",new Color(.55f,.33f,.23f),false,true),Material("Earth side dark",new Color(.44f,.25f,.17f),false,true));
        var sets=new Dictionary<string,(List<Vector3> v,List<int> t)>();foreach(var n in new[]{"Earth dark","Earth light","Swept","Green patch","Sand","Sand dark","Track"})sets[n]=(new List<Vector3>(),new List<int>());
        void Blob(string set,float x,float z,float rx,float rz,float y,float rough){var m=sets[set];int k=m.v.Count,n=14;m.v.Add(new Vector3(x,y,z));float ph=R(0,9);for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n,w=1+rough*(Mathf.Sin(a*3+ph)*.6f+R(-.5f,.5f));m.v.Add(new Vector3(x+Mathf.Sin(a)*rx*w,y,z+Mathf.Cos(a)*rz*w));m.t.AddRange(new[]{k,k+1+j,k+1+(j+1)%n});}}
        void Strip(string set,float x0,float x1,float z,float w,float y){var m=sets[set];int k=m.v.Count;int n=Mathf.CeilToInt((x1-x0)/4);for(int i=0;i<=n;i++){float x=Mathf.Lerp(x0,x1,i/(float)n);m.v.Add(new Vector3(x,y,z-w/2+R(-.35f,.35f)));m.v.Add(new Vector3(x,y,z+w/2+R(-.35f,.35f)));if(i>0){int q=k+i*2;m.t.AddRange(new[]{q-2,q-1,q+1,q-2,q+1,q});}}}
        for(int i=0;i<46;i++){float x=R(4,82),z=R(4,88);Blob(i%2==0?"Earth dark":"Earth light",x,z,R(3,8),R(2.4f,6),.01f+i*.0004f,.22f);}Strip("Track",-70,90,39.6f,8.5f,.034f);foreach(float o in new[]{-1.9f,1.9f})Strip("Earth dark",-70,88,39.6f+o,.9f,.04f);foreach(float z in new[]{18f,60.4f,80.6f})Strip("Earth light",4,86,z,5,.036f);
        foreach(var (x,z,rx,rz) in new[]{(135f,40f,34f,46f),(120,70,14,20)})Blob("Swept",Mathf.Max(x,138),z,Mathf.Min(rx,30),rz,.012f,.04f);foreach(var (x,z,rx,rz) in new[]{(126f,72f,10f,6f),(150,70,9,6),(118,30,5,9),(136,24,4,12),(155,26,7,9),(128,11.6f,16,3),(154,60,6,5)})Blob("Green patch",x,z,rx,rz,.03f+x*.00002f,.2f);
        // The plain, seven units lower.
        var plain=MeshObject("Plain",root,SaveMesh("ArcanePlain",new List<Vector3>{new Vector3(-900,PlainY,-500),new Vector3(-900,PlainY,1100),new Vector3(1000,PlainY,1100),new Vector3(1000,PlainY,-500)},new[]{new List<int>{0,1,2,0,2,3}}),Material("Sand base",new Color(.73f,.57f,.40f)));plain.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        for(int i=0;i<120;i++){float x=R(-200,360),z=i%4==0?R(-90,-20):R(112,330);Blob(i%2==0?"Sand":"Sand dark",x,z,R(8,30),R(5,18),PlainY+.03f+i*.0006f,.25f);}for(int i=0;i<16;i++)Blob("Sand dark",97+R(-3,3),R(-10,100),R(2,4),R(4,9),PlainY+.12f+i*.001f,.2f);
        foreach(var (n,c) in new[]{("Earth dark",new Color(.50f,.31f,.21f)),("Earth light",new Color(.66f,.45f,.30f)),("Swept",new Color(.61f,.41f,.28f)),("Green patch",new Color(.46f,.48f,.23f)),("Sand",new Color(.78f,.63f,.45f)),("Sand dark",new Color(.68f,.52f,.36f)),("Track",new Color(.63f,.42f,.28f))})MeshObject(n,root,SaveMesh("Arcane"+n,sets[n].v,new[]{sets[n].t}),Material(n,c)).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        // Concrete road in the working half, and the bridge.
        var concrete=Material("Concrete",new Color(.66f,.63f,.57f));var edge=Material("Concrete edge",new Color(.52f,.50f,.46f));Box("Road",dressing,new Vector3(177,.03f,40),new Vector3(142,.06f,9),concrete);for(int i=0;i<10;i++)Box("Road joint",dressing,new Vector3(112+i*6.4f,.065f,40),new Vector3(.14f,.01f,9),edge);
        Box("Ground / bridge deck",solid,new Vector3(97,-.35f,40),new Vector3(21,.8f,9.4f),concrete,true);foreach(int q in new[]{-1,1}){Box("Bridge rail",solid,new Vector3(97,.75f,40+q*4.5f),new Vector3(20,1.4f,.4f),edge,true);foreach(float x in new[]{92.4f,101.6f})Box("Bridge pillar",dressing,new Vector3(x,-4,40+q*3),new Vector3(1.2f,6.8f,1.4f),edge);}
        // The old pipe: a drum with a flat walking line on top.
        var pipe=LogAcross(new Vector3(97,-2.2f,77.3f),24,0,2.3f,false);pipe.name="Old pipe";foreach(var r in pipe.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Rust pipe",new Color(.52f,.30f,.18f))).ToArray();var line=Box("Ground / pipe walk",solid,new Vector3(97,-.06f,77.3f),new Vector3(23,.2f,2.4f),Material("Pipe walk",new Color(.60f,.36f,.22f)),true);foreach(float x in Enumerable.Range(0,6).Select(i=>87.6f+i*3.8f))Box("Pipe collar",dressing,new Vector3(x,-1,77.3f),new Vector3(.5f,2.14f,2.7f),Material("Pipe collar",new Color(.40f,.24f,.16f)));
        Grass();
    }
    static bool Lane(float x,float z)=>Mathf.Abs(z-18)<3||Mathf.Abs(z-40)<4||Mathf.Abs(z-60.4f)<3||Mathf.Abs(z-80.6f)<3;
    static void Grass()
    {
        var v=new List<Vector3>();var t=new List<int>();var g=new List<int>();void Tuft(Vector3 at,float s,List<int> to){for(int i=0;i<7;i++){float a=i*.9f+R(0,.5f);var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var c=Vector3.Cross(Vector3.up,d);int k=v.Count;v.AddRange(new[]{at-c*.09f*s,at+d*R(.35f,.7f)*s+Vector3.up*R(.7f,1.25f)*s,at+c*.09f*s});to.AddRange(new[]{k,k+1,k+2});}}
        for(int i=0;i<230;i++){float x=R(1,87),z=R(0,92);if(Lane(x,z)&&i%5!=0||Mathf.Abs(x-38)<7&&z<15||Mathf.Abs(x-76)<7.4f&&z<16||z>76&&x>7&&x<24)continue;Tuft(new Vector3(x,0,z),R(.8f,1.4f),t);}for(int i=0;i<60;i++)Tuft(new Vector3(R(-60,-3),0,R(-4,95)),R(.8f,1.5f),t);for(int i=0;i<380;i++)Tuft(new Vector3(R(-140,300),PlainY,i%5==0?R(-70,-16):R(106,260)),R(1,2.4f),t);for(int i=0;i<70;i++){float x=R(108,162),z=Pick(R(2,5),R(84,91));Tuft(new Vector3(x,0,z),R(.6f,1),g);}
        MeshObject("Grass",dressing,SaveMesh("ArcaneGrass",v,new[]{t,g}),Material("Dry grass",new Color(.80f,.62f,.27f),false,true),Material("Green grass",new Color(.45f,.52f,.22f),false,true)).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Fences()
    {
        var panels=new List<Vector3>();var pt=new List<int>();var frame=new List<Vector3>();var ft=new List<int>();var hold=Group("Fence colliders",walls);
        void Run(Vector3 a,Vector3 b){var d=b-a;int n=Mathf.Max(1,Mathf.RoundToInt(d.magnitude/8));bool x=Mathf.Abs(d.x)>Mathf.Abs(d.z);for(int i=0;i<=n;i++){var p=Vector3.Lerp(a,b,i/(float)n);Cube(frame,ft,p+Vector3.up*2.5f,new Vector3(.24f,5,.24f));if(i==n)break;var c=Vector3.Lerp(a,b,(i+.5f)/n);float l=d.magnitude/n;Vector3 S(float len,float h,float w)=>x?new Vector3(len,h,w):new Vector3(w,h,len);Cube(panels,pt,c+Vector3.up*1.8f,S(l-.3f,3.1f,.06f));foreach(float y in new[]{.2f,3.45f})Cube(frame,ft,c+Vector3.up*y,S(l,.18f,.18f));foreach(float y in new[]{4.1f,4.7f})Cube(frame,ft,c+Vector3.up*y,S(l,.05f,.05f));}
            var w=Group("Fence",hold);w.position=(a+b)/2+Vector3.up*2.5f;w.gameObject.AddComponent<BoxCollider>().size=x?new Vector3(d.magnitude,5,.5f):new Vector3(.5f,5,d.magnitude);}
        Vector3 V(float x,float z)=>new Vector3(x,0,z);Run(V(1,-3),V(1,32));Run(V(1,45),V(1,93.5f));Run(V(1,93.5f),V(88,93.5f));Run(V(1,-3),V(88,-3));Run(V(106,-3),V(165.5f,-3));Run(V(106,93.5f),V(165.5f,93.5f));Run(V(165.5f,-3),V(165.5f,34));Run(V(165.5f,46),V(165.5f,93.5f));
        MeshObject("Fence panels",dressing,SaveMesh("ArcaneFencePanels",panels,new[]{pt}),Material("Fence mesh",new Color(.24f,.23f,.22f)));MeshObject("Fence frame",dressing,SaveMesh("ArcaneFenceFrame",frame,new[]{ft}),Material("Fence steel",new Color(.42f,.43f,.44f)));
        foreach(float z in new[]{32.6f,44.4f})Box("Old gate post",solid,new Vector3(1,2.7f,z),new Vector3(1,5.4f,1),Material("Gate post",new Color(.42f,.33f,.26f)),true);foreach(float z in new[]{34.6f,45.4f})Box("East gate post",solid,new Vector3(165.5f,2.7f,z),new Vector3(.9f,5.4f,.9f),Material("Fence steel",new Color(.42f,.43f,.44f)),true);
        // The drop into the channel: walls that stop walking, not sight.
        foreach(var (x,z0,z1) in new[]{(89.4f,-6f,35f),(89.4f,45,76),(89.4f,78.6f,97),(104.6f,-6,35),(104.6f,45,76),(104.6f,78.6f,97)}){var w=Group("Channel edge",hold);w.gameObject.layer=2;w.position=new Vector3(x,1.5f,(z0+z1)/2);w.gameObject.AddComponent<BoxCollider>().size=new Vector3(.4f,3,z1-z0);}
        foreach(var (x0,x1,z) in new[]{(-16f,1f,30f),(-16,1,47),(165.5f,186,33.6f),(165.5f,186,46.4f)}){var w=Group("Road edge",hold);w.gameObject.layer=2;w.position=new Vector3((x0+x1)/2,1.5f,z);w.gameObject.AddComponent<BoxCollider>().size=new Vector3(x1-x0,3,.4f);}{var w=Group("Road end",hold);w.gameObject.layer=2;w.position=new Vector3(-13,1.5f,38.5f);w.gameObject.AddComponent<BoxCollider>().size=new Vector3(.4f,3,17);}
    }

    // ---- Containers: the models made for LARYNX, in copies of its colours
    const float CW=5.6f,CH=5.5f,CL=14.4f;
    static readonly Dictionary<string,Color> paints=new Dictionary<string,Color>{["pale"]=new Color(.68f,.66f,.58f),["rust"]=new Color(.58f,.22f,.16f),["green"]=new Color(.31f,.37f,.22f),["blue"]=new Color(.20f,.31f,.42f),["yellow"]=new Color(.86f,.59f,.20f)};
    static Material[] Paint(string p,bool open)=>new[]{Material("Container "+p+(open?" open":""),paints[p],false,open),AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat")};
    static GameObject Footprint(Transform root,Bounds b,Material wall,bool open)
    {
        var low=Group("Low outline while the camera looks through",root);foreach(int s in new[]{-1,1}){Box("Edge",low,Vector3.zero,Vector3.one,wall).transform.localPosition=new Vector3(s*(b.extents.x-.1f),.4f,0);low.GetChild(low.childCount-1).localScale=new Vector3(1,1,1);}
        Object.DestroyImmediate(low.gameObject);low=Group("Low outline while the camera looks through",root);var v=new List<Vector3>();var t=new List<int>();foreach(int s in new[]{-1,1})Cube(v,t,new Vector3(s*(b.extents.x-.1f),.4f,0),new Vector3(.2f,.8f,b.size.z));Cube(v,t,new Vector3(0,.4f,b.extents.z-.1f),new Vector3(b.size.x,.8f,.2f));if(!open){Cube(v,t,new Vector3(0,.4f,-b.extents.z+.1f),new Vector3(b.size.x,.8f,.2f));Cube(v,t,new Vector3(0,.3f,0),new Vector3(b.size.x-.4f,.5f,b.size.z-.4f));}
        var g=MeshObject("Outline",low,SaveMesh("ArcaneOutline "+(open?"open ":"closed ")+b.size.x.ToString("F0")+"x"+b.size.z.ToString("F0"),v,new[]{t}),wall);g.isStatic=false;g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;low.gameObject.SetActive(false);return low.gameObject;
    }
    static Transform Closed(float x,float z,float yaw,string paint,int high=1,string upper=null)
    {
        var root=Group("Closed container",solid);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));var rs=new List<Renderer>();for(int i=0;i<high;i++){var g=MeshObject("Container",root,SharedMesh("LarynxContainerClosed"),Paint(i==0?paint:upper??paint,false));g.transform.localPosition=Vector3.up*i*CH;g.transform.localRotation=Quaternion.identity;rs.Add(g.GetComponent<Renderer>());}
        var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*high*CH/2;c.size=new Vector3(CW,high*CH,CL);var volume=new Bounds(c.center,c.size);Occlude(root,volume,rs,Footprint(root,volume,Paint(paint,false)[0],false));return root;
    }
    static Transform OpenOne(string name,Vector3 at,float yaw,string paint)
    {
        var root=Group(name,solid);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));var shell=Group("Shell",root);var mats=Paint(paint,true);MeshObject("Open shell",shell,SharedMesh("LarynxContainerShell"),mats).transform.localPosition=Vector3.zero;
        for(int i=0;i<4;i++){var mesh=SharedMesh("LarynxContainerDoor"+i);float side=i%2==0?-1:1,end=i<2?-1:1;var hinge=Group("Door hinge",shell);hinge.localPosition=new Vector3(side*(CW/2-.12f),0,end*(CL/2-.16f));var leaf=MeshObject(i<2?"Door leaf":"Closed end",hinge,mesh,mats);leaf.transform.localPosition=Vector3.zero;if(i<2)hinge.localRotation=Quaternion.Euler(0,(i%2==0?1:-1)*(108+i*8),0);}
        foreach(var q in shell.GetComponentsInChildren<Transform>().Where(q=>q.parent==shell&&q.name=="Open shell"))q.localRotation=Quaternion.identity;foreach(var q in shell.GetComponentsInChildren<MeshFilter>())q.transform.localRotation=Quaternion.identity;
        void Wall(Vector3 c,Vector3 s){var b=root.gameObject.AddComponent<BoxCollider>();b.center=c;b.size=s;}foreach(int s in new[]{-1,1})Wall(new Vector3(s*(CW/2-.12f),CH/2,0),new Vector3(.24f,CH,CL));Wall(new Vector3(0,CH-.12f,0),new Vector3(CW,.24f,CL));Wall(new Vector3(0,CH/2,CL/2-.12f),new Vector3(CW,CH,.24f));
        var f=Box("Floor boards",root,Vector3.zero,new Vector3(CW-.5f,.05f,CL-.3f),Material("Boards",new Color(.36f,.27f,.20f)));f.transform.localPosition=new Vector3(0,.05f,0);f.transform.localRotation=Quaternion.identity;
        var volume=new Bounds(Vector3.up*CH/2,new Vector3(CW,CH,CL));Occlude(root,volume,shell.GetComponentsInChildren<Renderer>().Where(r=>r.name!="Door leaf"),Footprint(root,volume,mats[0],true));return root;
    }
    static readonly List<GameObject> crosses=new List<GameObject>();static readonly List<Transform> flutters=new List<Transform>();
    // Orange with a thin pale edge. The one at the hideout was drawn by another hand.
    static GameObject Chalk(Vector3 at,float size,bool uneven)
    {
        var root=Group("Orange cross",world);root.position=at;var v=new List<Vector3>();var o=new List<int>();var pale=new List<int>();void Bar(Vector2 a,Vector2 b,float w,float y,List<int> t){var d=(b-a).normalized;var s=new Vector2(-d.y,d.x)*w/2;int k=v.Count;foreach(var q in new[]{a-s,b-s,b+s,a+s})v.Add(new Vector3(q.x,y,q.y));t.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
        float h=size/2;var lines=uneven?new[]{(new Vector2(-h,-h*.8f),new Vector2(h*.2f,h*.1f)),(new Vector2(h*.15f,h*.02f),new Vector2(h*.8f,h)),(new Vector2(-h*.75f,h*.9f),new Vector2(h*.95f,-h*.7f))}:new[]{(new Vector2(-h,-h),new Vector2(h,h)),(new Vector2(-h,h),new Vector2(h,-h))};foreach(var (a,b) in lines){var e=(b-a).normalized*.09f;Bar(a-e,b+e,uneven?.44f:.56f,.075f,pale);Bar(a,b,uneven?.26f:.38f,.085f,o);}
        var g=MeshObject("Chalk",root,SaveMesh("ArcaneCross "+(uneven?"uneven":"even"),v,new[]{o,pale}),Material("Chalk orange",new Color(.96f,.36f,.05f),true),Material("Chalk edge",new Color(.98f,.90f,.76f),true));g.transform.localPosition=Vector3.zero;g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return root.gameObject;
    }
    static void Containers()
    {
        var colors=new[]{"rust","pale","pale","pale","pale","pale","pale","pale","rust"};for(int i=0;i<9;i++){var d=Doors[i];OpenOne("Open container "+(i+1),new Vector3(d.x,0,d.z+CL/2+.3f),0,colors[i]);var x=Chalk(new Vector3(d.x,0,d.z-1.9f),2.9f,false);x.name="Cross / container "+(i+1);x.SetActive(false);crosses.Add(x);}
        Closed(62.6f,69.4f,0,"pale",2,"pale");Closed(42.4f,69.4f,0,"pale",2,"rust");Closed(22,69.2f,0,"rust");Closed(41,28.6f,0,"pale");Closed(85,28,0,"rust");
        // The working side: bright, closed, in line.
        Closed(115,22,0,"green",1);Closed(159,20,0,"yellow");Closed(124,87.6f,90,"green");Closed(148,87.6f,90,"blue");
    }

    // ---- The deserted half
    static Transform Shelter(string name,Vector3 at,float w,float d,float h,Color wall,bool shelves)
    {
        var root=Group(name,solid);root.position=at;var m=Material(name+" wall",wall);var roof=Material("Zinc roof",new Color(.47f,.38f,.33f));var rs=new List<Renderer>();
        GameObject W(string n,Vector3 c,Vector3 s,Material q,bool hit=true){var g=Box(n,root,c,s,q);if(hit){var b=root.gameObject.AddComponent<BoxCollider>();b.center=c;b.size=s;}rs.Add(g.GetComponent<Renderer>());return g;}
        W("Back wall",new Vector3(0,h/2,-d/2),new Vector3(w,h,.3f),m);foreach(int s in new[]{-1,1})W("Side wall",new Vector3(s*w/2,h/2,0),new Vector3(.3f,h,d),m);W("Roof",new Vector3(0,h+.1f,.3f),new Vector3(w+1,.2f,d+1.4f),roof,false).transform.localRotation=Quaternion.Euler(-4,0,0);for(int i=0;i<=(int)w;i+=1)W("Roof rib",new Vector3(-w/2+i,h+.24f,.3f),new Vector3(.12f,.1f,d+1.3f),roof,false).transform.localRotation=Quaternion.Euler(-4,0,0);
        var volume=new Bounds(Vector3.up*(h/2+.3f),new Vector3(w+1,h+.8f,d+1.4f));var low=Group("Low outline",root);foreach(var (c,s) in new[]{(new Vector3(0,.4f,-d/2),new Vector3(w,.8f,.3f)),(new Vector3(-w/2,.4f,0),new Vector3(.3f,.8f,d)),(new Vector3(w/2,.4f,0),new Vector3(.3f,.8f,d))})Box("Edge",low,c,s,m).isStatic=false;low.gameObject.SetActive(false);Occlude(root,volume,rs,low.gameObject);
        Box("Floor slab",dressing,at+Vector3.up*.05f,new Vector3(w,.06f,d),Material("Old slab",new Color(.55f,.44f,.36f)));return root;
    }
    static void Paper(string name,Vector3 at,Vector2 size,float yaw,string words,float letters,Color paper){Box(name,dressing,at,new Vector3(size.x,.03f,size.y),Material("Paper "+ColorUtility.ToHtmlStringRGB(paper),paper),false,yaw);if(words!=null)Words(words,dressing,at+Vector3.up*.03f,Quaternion.Euler(90,yaw,0),size*.94f,letters,new Color(.15f,.12f,.1f));}
    static void Tree(Vector3 at,string kind,float height,Color leaf,bool near)
    {
        var g=Prop("Military/"+kind,near?solid:dressing,at,dice.Next(360),1,false);var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=Vector3.up*(at.y-.1f-b.min.y);
        foreach(var r in g.GetComponentsInChildren<Renderer>()){var source=r.sharedMaterial;string n="Tree "+kind+" "+ColorUtility.ToHtmlStringRGB(leaf);var path=Folder+"/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(source);AssetDatabase.CreateAsset(m,path);}m.color=leaf;m.enableInstancing=true;EditorUtility.SetDirty(m);r.sharedMaterials=r.sharedMaterials.Select(_=>m).ToArray();if(!near)r.shadowCastingMode=ShadowCastingMode.Off;}
        if(!near)return;var trunk=Group("Tree trunk",solid);trunk.position=at+Vector3.up*2;trunk.gameObject.AddComponent<BoxCollider>().size=new Vector3(1,4,1);if(!kind.Contains("Dead")){b=Bounds(g);b.min=new Vector3(b.min.x,b.max.y*.4f,b.min.z);Occlude(Group("Camera volume / tree",world),b,g.GetComponentsInChildren<Renderer>(),null);}
    }
    static readonly Color Dry=new Color(.62f,.60f,.36f),Shade=new Color(.46f,.60f,.32f),Bark=new Color(.62f,.46f,.34f);
    static Mesh blob;static GameObject Lump(Transform parent,Vector3 at,Vector3 size,Material m){if(blob==null){Sphere();var v=new List<Vector3>();var t=new List<int>();var wild=ball.Select(q=>q*R(.88f,1.1f)).ToArray();for(int i=0;i<ballFaces.Length;i++){v.Add(wild[ballFaces[i]]);t.Add(i);}blob=SaveMesh("ArcaneLump",v,new[]{t});}var g=MeshObject("Lump",parent,blob,m);g.transform.position=at;g.transform.localScale=size;g.transform.rotation=Quaternion.Euler(0,R(0,360),0);return g;}
    static void Baobab(Vector3 at,float s,bool near)
    {
        var root=Group("Baobab",near?solid:dressing);var v=new List<Vector3>();var t=new List<int>();void Limb(Vector3 a,Vector3 b,float r0,float r1){var d=(b-a).normalized;var x=Vector3.Cross(d,Mathf.Abs(d.y)>.9f?Vector3.right:Vector3.up).normalized;var y=Vector3.Cross(d,x);for(int i=0;i<8;i++){float p=i*Mathf.PI/4,q=(i+1)*Mathf.PI/4;Vector3 P(float c)=>x*Mathf.Cos(c)+y*Mathf.Sin(c);int k=v.Count;v.AddRange(new[]{a+P(p)*r0,a+P(q)*r0,b+P(q)*r1,a+P(p)*r0,b+P(q)*r1,b+P(p)*r1});t.AddRange(new[]{k,k+1,k+2,k+3,k+4,k+5});}}
        Limb(at-Vector3.up*.3f,at+Vector3.up*1.2f*s,2.3f*s,1.75f*s);Limb(at+Vector3.up*1.2f*s,at+Vector3.up*6*s,1.75f*s,1.35f*s);Limb(at+Vector3.up*6*s,at+Vector3.up*7.4f*s,1.35f*s,.7f*s);var leaf=Material("Baobab leaves",new Color(.45f,.52f,.23f));var rs=new List<Renderer>();
        for(int i=0;i<9;i++){float a=i*40+R(-12,12);var d=Quaternion.Euler(0,a,0)*Vector3.forward;var from=at+Vector3.up*(6.2f+R(0,.8f))*s+d*.8f*s;var mid=from+d*R(1.6f,2.4f)*s+Vector3.up*R(.9f,1.5f)*s;var end=mid+d*R(.8f,1.6f)*s+Vector3.up*R(.9f,1.8f)*s;Limb(from,mid,.42f*s,.28f*s);Limb(mid,end,.28f*s,.12f*s);rs.Add(Lump(root,end+Vector3.up*.3f*s,new Vector3(1.35f,.62f,1.35f)*s,leaf).GetComponent<Renderer>());}
        var body=MeshObject("Trunk",root,SaveMesh("ArcaneBaobab "+at.x.ToString("F0")+" "+at.z.ToString("F0"),v,new[]{t}),Material("Baobab bark",new Color(.60f,.45f,.33f),false,true));rs.Add(body.GetComponent<Renderer>());if(!near){foreach(var r in rs)r.shadowCastingMode=ShadowCastingMode.Off;return;}
        var c=root.gameObject.AddComponent<BoxCollider>();c.center=at+Vector3.up*3;c.size=new Vector3(3.6f,6,3.6f)*s;Occlude(Group("Camera volume / baobab",world),new Bounds(at+Vector3.up*5*s,new Vector3(6,9,6)*s),rs,null);
    }
    // Rotors reach far beyond the body: only the body stops anyone.
    static void Craft(string n,float x,float z,float yaw,float s,Vector3 body){var g=P(n,x,z,yaw,s,false);var b=Bounds(g);var c=Group("Aircraft body",solid);c.SetPositionAndRotation(new Vector3(b.center.x,body.y/2,b.center.z),Quaternion.Euler(0,yaw,0));c.gameObject.AddComponent<BoxCollider>().size=body;Veil(g);}
    static void West()
    {
        // Equipment shed: a dead radio and the photograph.
        Shelter("Equipment shed",new Vector3(38,0,9.6f),12,7.6f,4.6f,new Color(.50f,.36f,.27f),false);var desk=Fit("SM_Prop_Desk_01",solid,new Vector3(38,.08f,9.6f),new Vector3(3.6f,1.4f,1.5f));float top=Bounds(desk).max.y;Prop("SM_Prop_Radio_01",dressing,new Vector3(37,top,9.6f),200,1.8f,false);Paper("Photograph",new Vector3(38.8f,top+.02f,9.8f),new Vector2(1,.74f),8,null,0,new Color(.82f,.74f,.60f));Box("Photograph / picture",dressing,new Vector3(38.8f,top+.04f,9.83f),new Vector3(.84f,.02f,.5f),Material("Photo sky",new Color(.50f,.41f,.32f)),false,8);P("SM_Prop_Crate_Stack_01",42,8.6f,8,1.7f);
        // Stores: empty shelves, dust, and one clean square.
        Shelter("Stores",new Vector3(76,0,10),12.6f,8,4.6f,new Color(.47f,.38f,.31f),true);foreach(float x in new[]{72.4f,79.6f}){for(int k=0;k<3;k++)Box("Shelf board",dressing,new Vector3(x,.7f+k*1.1f,7),new Vector3(4.4f,.1f,1.1f),Material("Shelf",new Color(.42f,.31f,.23f)));foreach(int s in new[]{-1,1})Box("Shelf post",dressing,new Vector3(x+s*2.1f,1.7f,7),new Vector3(.14f,3.4f,1),Material("Shelf",new Color(.42f,.31f,.23f)));var c=Group("Shelf",solid);c.position=new Vector3(x,1.7f,7);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(4.4f,3.4f,1.1f);}
        Box("Thick dust",dressing,new Vector3(76,.1f,10.4f),new Vector3(6,.02f,3.2f),Material("Dust",new Color(.76f,.62f,.48f)));Box("Clean square",dressing,new Vector3(75.5f,.115f,10.4f),new Vector3(1.1f,.02f,1.1f),Material("Clean slab",new Color(.40f,.31f,.26f)));
        // Duty board, read from the south.
        foreach(int s in new[]{-1,1})Box("Board leg",solid,BoardAt+new Vector3(s*1.9f,1.7f,.2f),new Vector3(.22f,3.4f,.22f),Material("Shelf",new Color(.42f,.31f,.23f)),true);Box("Duty board",solid,BoardAt+new Vector3(0,2.7f,.1f),new Vector3(4.4f,2.3f,.18f),Material("Board",new Color(.86f,.80f,.66f)),true);Words("SEARCH ORDER\n<color=#D8480A>ORANGE CROSS</color> = SEARCHED\nDO NOT OPEN AGAIN",dressing,BoardAt+new Vector3(0,2.7f,-.03f),Quaternion.identity,new Vector2(4,2),3.6f,new Color(.13f,.11f,.09f));
        // Burnt-out helicopter with the load list, and wrecks.
        void Wreck(string n,float x,float z,float yaw,float s){var g=P(n,x,z,yaw,s);foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.On;Veil(g);}
        Craft("SM_Veh_Helicopter_Attack_01_Destroyed",61,55,28,1.35f,new Vector3(3.6f,3.4f,9));Paper("Load list",new Vector3(58.4f,.12f,51.4f),new Vector2(.9f,1.2f),-12,null,0,new Color(.93f,.88f,.76f));Wreck("SM_Veh_Van_Destroyed_01",38.6f,52.4f,22,1.7f);Wreck("SM_Veh_Van_Destroyed_02",13,29.6f,64,1.7f);Wreck("SM_Veh_Car_Medium_Destroyed_01",19.6f,52,15,1.7f);Wreck("SM_Veh_Truck_01_Destroyed",60,9.4f,82,1.6f);Wreck("SM_Veh_Truck_01_Destroyed",15,48.8f,96,1.6f);Wreck("SM_Bld_Tent_Destroyed_01",22,6.6f,4,1.4f);Wreck("SM_Bld_GuardTower_Destroyed_01",64,29,30,1.3f);
        foreach(var (n,x,z,yaw) in new[]{("SM_Prop_Barrel_Stack_01",45.6f,48.6f,0f),("SM_Prop_Barrel_Stack_01",62.4f,24.6f,0),("SM_Prop_Crate_Stack_01",14.6f,60,12),("SM_Prop_Barrel_Stack_01",80.4f,51,0),("SM_Prop_Crate_Stack_01",80,72.4f,30),("SM_Prop_Barrel_Stack_01",9,10,0),("SM_Prop_Crate_Stack_01",50,8,-10)})P(n,x,z,yaw,1.8f);
        foreach(var (x,z,k) in new[]{(33.4f,14.6f,1),(32.2f,13.4f,2),(43.6f,87.6f,1),(48.8f,87,3),(50,88.4f,2),(33,16,3)})P("SM_Prop_ClayJar_0"+k,x,z,dice.Next(360),1.15f);
        // The trail: cloth, water can, cross.
        var blue=Material("Blue sign",new Color(.15f,.40f,.56f),true,true);Tree(new Vector3(59,0,86.4f),"SM_Generic_TreeDead_01",9,Bark,true);
        for(int i=0;i<2;i++){var flag=Group("Blue cloth",world);flag.position=new Vector3(59,3.3f-i*.9f,85.4f);flag.rotation=Quaternion.Euler(0,200+i*14,0);var v=new List<Vector3>();var t=new List<int>();for(int k=0;k<=6;k++){float z=k*.55f*(1-i*.2f);foreach(float y in new[]{0f,.8f})v.Add(new Vector3(Mathf.Sin(k*1.1f)*.28f,y+Mathf.Sin(k*.8f)*.12f,z));if(k>0){int q=k*2;t.AddRange(new[]{q-2,q-1,q+1,q-2,q+1,q});}}var g=MeshObject("Strip",flag,SaveMesh("ArcaneCloth"+i,v,new[]{t}),blue);g.isStatic=false;g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;flutters.Add(flag);}
        var tank=P("SM_Prop_WaterTank_01",46,87.4f,0,1.5f);Veil(tank);var can=Group("Blue water can",solid);can.position=new Vector3(45.6f,0,84);can.gameObject.AddComponent<BoxCollider>().size=new Vector3(.9f,2.6f,.6f);foreach(var (c,s) in new[]{(new Vector3(0,.65f,0),new Vector3(.95f,1.2f,.55f)),(new Vector3(-.1f,1.4f,0),new Vector3(.5f,.12f,.16f)),(new Vector3(.32f,1.36f,0),new Vector3(.2f,.3f,.2f))})Box("Can",can,c,s,blue);
        var wet=Hexes(new Vector3(45.8f,.055f,83.2f),1.9f,Material("Wet earth",new Color(.36f,.18f,.11f)));for(int i=0;i<18;i++)Box("Footprint",dressing,new Vector3(44-i*1.02f,.066f,81.7f-i*.11f+(i%2)*.55f),new Vector3(.52f,.02f,.24f),Material("Wet earth",new Color(.36f,.18f,.11f)),false,R(-9,9));
        Chalk(CrossAt+Vector3.up*.004f,2.8f,true).name="Cross / drawn by another hand";
        Baobab(new Vector3(8,0,67),1.05f,true);foreach(var (x,z,h) in new[]{(6f,55f,8f),(20.6f,33.4f,8f),(45.6f,34.6f,7f),(62.4f,40+7.4f,8f),(83.6f,54,9f),(47,14,7),(30.6f,88.6f,8),(70,87.4f,8),(86,12.6f,8),(4.6f,24,7),(78.6f,87,7)})Tree(new Vector3(x,0,z),"SM_Generic_TreeDead_01",h,Bark,true);
    }
    static GameObject Hexes(Vector3 at,float r,Material m){var v=new List<Vector3>{at};var t=new List<int>();for(int i=0;i<10;i++){float a=i*Mathf.PI/5;v.Add(at+new Vector3(Mathf.Sin(a)*r*R(.8f,1.2f),0,Mathf.Cos(a)*r*R(.7f,1)));t.AddRange(new[]{0,1+i,1+(i+1)%10});}return MeshObject("Patch",dressing,SaveMesh("ArcanePatch "+at.x.ToString("F0"),v,new[]{t}),m);}
    static GameObject tagProp;static Transform humAt;
    static void Hideout()
    {
        OpenOne("The hideout",HideoutAt,270,"pale");humAt=Group("Hole in the roof",world);humAt.position=new Vector3(14,5,79.4f);
        // Light through the hole, on the floor and in the air; the roof itself fades for the camera.
        Box("Hole / sky",dressing,new Vector3(14,5.56f,79.4f),new Vector3(1.5f,.05f,1.5f),Material("Open sky",new Color(.95f,.85f,.66f),true));Lamp("Daylight through the roof",new Vector3(13.6f,4.6f,79.4f),new Color(1,.88f,.66f),9,9);
        Fit("SM_Prop_Bed_SleepingBag_01",dressing,new Vector3(10.6f,.2f,80.6f),new Vector3(1.5f,.34f,3.3f),90,false);var blue=Material("Blue sign",new Color(.15f,.40f,.56f),true,true);Box("Blue blanket",dressing,new Vector3(12,.5f,80.7f),new Vector3(1.3f,.12f,1.6f),blue,false,8);
        var box=Box("Box beside the bed",solid,new Vector3(10.6f,.5f,78.2f),new Vector3(1.6f,.86f,1),Material("Old box",new Color(.55f,.40f,.27f)),true);tagProp=Box("Operation tag",world,new Vector3(10.7f,.97f,78.3f),new Vector3(.5f,.05f,.26f),Material("Tag metal",new Color(.82f,.80f,.72f)),false,20);tagProp.isStatic=false;
        Lump(dressing,new Vector3(13.6f,.42f,81.2f),new Vector3(.24f,.34f,.24f),Material("Canteen",new Color(.30f,.36f,.22f)));var tray=Material("Meal tray",new Color(.46f,.50f,.53f));Box("Meal tray",dressing,new Vector3(14.6f,.26f,78),new Vector3(1.2f,.06f,.8f),tray,false,12);foreach(int s in new[]{-1,1})Box("Tray rim",dressing,new Vector3(14.6f,.31f,78+s*.38f),new Vector3(1.2f,.1f,.06f),tray,false,12);Words("6",dressing,new Vector3(14.6f,.305f,78),Quaternion.Euler(90,12,0),new Vector2(.8f,.7f),5,new Color(.18f,.18f,.18f));
        // The same grille as on LARYNX, lying on the floor.
        var vent=Group("Vent cover from LARYNX",dressing);vent.position=new Vector3(16.8f,.32f,80.4f);vent.rotation=Quaternion.Euler(8,24,0);var grille=Material("Vent grille",new Color(.3f,.32f,.33f));var dark=Material("Vent frame",new Color(.12f,.12f,.11f));Vector3 At(Vector3 l)=>l;foreach(int s in new[]{-1,1}){Box("Bent frame",vent,At(new Vector3(s*.7f,0,0)),new Vector3(.12f,.12f,1.5f),dark).transform.rotation=vent.rotation;Box("Bent frame",vent,At(new Vector3(0,0,s*.7f)),new Vector3(1.5f,.12f,.12f),dark).transform.rotation=vent.rotation;}for(int i=0;i<6;i++)Box("Grille bar",vent,At(new Vector3(-.5f+i*.2f,0,0)),new Vector3(.09f,.05f,1.3f),grille).transform.rotation=vent.rotation;
    }

    // ---- The occupied half
    static void East()
    {
        void Big(string n,Vector3 at,Vector3 size,float yaw){var g=Fit(n,solid,at,size,yaw);Veil(g);}
        Big("SM_Bld_Barracks_01",new Vector3(128,0,24.6f),new Vector3(11,7,16.6f),0);Big("SM_Bld_Barracks_01",new Vector3(145,0,24.6f),new Vector3(11,7,16.6f),0);Big("SM_Bld_Tent_01",new Vector3(118.6f,0,58),new Vector3(8,5,13),8);Big("SM_Bld_Tent_01",new Vector3(156.6f,0,62),new Vector3(8,5,13),-14);
        Prop("SM_Env_Helipad_01",dressing,new Vector3(137.4f,.02f,63.6f),0,1,false).transform.localScale=new Vector3(1.25f,.4f,1.25f);Craft("SM_Veh_Helicopter_Transport_01",137.4f,63.6f,120,1.15f,new Vector3(4.6f,4.6f,13));
        foreach(var (n,x,z,yaw,s) in new[]{("SM_Veh_Truck_01",134f,49.4f,92f,1.6f),("SM_Veh_SUV_01",148.4f,49.6f,88f,1.55f),("SM_Prop_Generator_Large_01",124.6f,49.6f,0f,1.5f),("SM_Prop_Crate_Stack_02",150.4f,68.4f,0,1.6f),("SM_Prop_Crate_Stack_01",127.4f,66.6f,20,1.7f),("SM_Prop_Crate_Stack_01",108.6f,28.4f,0,1.7f),("SM_Prop_Barrel_Stack_01",136.6f,30.4f,0,1.7f),("SM_Prop_Crate_Stack_01",152.4f,31.4f,10,1.7f)}){var g=P(n,x,z,yaw,s);if(n.Contains("Veh_"))Veil(g);}
        var booth=Shelter("Guard post",new Vector3(111,0,48.6f),4,3.4f,3.8f,new Color(.44f,.47f,.38f),false);var tower=P("SM_Bld_GuardTower_01",161,88,200,1.4f);Veil(tower);
        foreach(var (x,z) in new[]{(114f,34.2f),(131f,34.2f),(150,34.2f),(121,45.8f),(142,45.8f),(159,45.8f)}){Box("Lamp post",dressing,new Vector3(x,3,z),new Vector3(.18f,6,.18f),Material("Fence steel",new Color(.42f,.43f,.44f)));Box("Lamp head",dressing,new Vector3(x,6,z),new Vector3(1.2f,.22f,.5f),Glow("Lamp head",new Color(1,.93f,.75f),1.3f));}
        foreach(var (x,z,h,k) in new[]{(109f,64f,9f,"SM_Env_Tree_Round_01"),(110,87,9,"SM_Generic_Tree_01"),(134.6f,89,8,"SM_Generic_Tree_04"),(160.6f,74,9,"SM_Env_Tree_Round_01"),(109,14,8,"SM_Generic_Tree_01"),(136.6f,2.4f,7,"SM_Generic_Tree_04"),(161.6f,52,8,"SM_Generic_Tree_01"),(162,5,8,"SM_Env_Tree_Round_01"),(118.6f,2,7,"SM_Generic_Tree_01"),(153,2.2f,7,"SM_Generic_Tree_04")})Tree(new Vector3(x,0,z),k,h,Shade,true);
        for(int i=0;i<16;i++){var p=new Vector3(R(108,163),0,Pick(R(-1,1.6f),R(90.6f,92.4f)));Lump(dressing,p+Vector3.up*.6f,new Vector3(1.6f,.95f,1.2f)*R(.8f,1.2f),Material("Hedge",new Color(.38f,.48f,.22f)));}
    }

    // ---- Outside the fence: only to look at
    static void Plain()
    {
        var clay=new[]{new Color(.80f,.45f,.27f),new Color(.86f,.63f,.36f),new Color(.74f,.39f,.24f)};int n=0;foreach(var (x,z) in new[]{(4f,118f),(20,115.6f),(36,120),(55,116),(71,120.6f),(84,117),(12,132),(29,134.6f),(46,133),(63,136),(79,134.6f),(38,146),(56,146)})
        {string k=n%5==3?"SM_Bld_Shack_01":n%2==0?"SM_Bld_Village_House_01":"SM_Bld_Village_House_03";var g=Prop(k,dressing,new Vector3(x,PlainY,z),Pick(0,90,180,270)+R(-8,8),n%5==3?1.3f:1.05f,false);var c=clay[n++%3];foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Mud "+ColorUtility.ToHtmlStringRGB(c),c)).ToArray();r.shadowCastingMode=ShadowCastingMode.Off;}}
        var stand=new List<Vector3>();for(int i=0;i<900&&stand.Count<120;i++){var p=new Vector3(R(-160,330),PlainY,i%5==0?R(-80,-22):R(112,280));if(p.x>-6&&p.x<96&&p.z>106&&p.z<154||stand.Any(q=>(q-p).sqrMagnitude<110))continue;stand.Add(p);int k=i%6;Tree(p,k<3?"SM_Env_Tree_Round_01":k==3?"SM_Generic_Tree_01":k==4?"SM_Generic_Tree_04":"SM_Generic_TreeDead_01",R(8,13),k==5?Bark:Dry,false);}
        foreach(var (x,z) in new[]{(97f,122f),(190f,126f),(-34f,60f),(214f,66f),(-30f,112f),(140f,160f)})Baobab(new Vector3(x,x<-20&&z<98||x>200?0:PlainY,z),R(1.3f,1.8f),false);
        var rock=Material("Granite",new Color(.66f,.55f,.45f));foreach(var (x,z,s) in new[]{(-30f,430f,new Vector3(95,72,60)),(150f,470f,new Vector3(110,58,60)),(330f,420f,new Vector3(90,50,50)),(-230f,400f,new Vector3(80,44,50))})Lump(dressing,new Vector3(x,PlainY-4,z),s,rock).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Hiding()
    {
        for(int i=0;i<7;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.identity);crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Dry season sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(47,-48,0);sun.color=new Color(1,.88f,.70f);sun.intensity=1.7f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;RenderSettings.sun=sun;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogStartDistance=170;RenderSettings.fogEndDistance=1500;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Harmattan pale sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky")){shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"/HarmattanSky.shader")};AssetDatabase.CreateAsset(sky,Folder+"/Harmattan pale sky.mat");}sky.SetColor("_Zenith",new Color(.67f,.63f,.56f));sky.SetColor("_Shade",new Color(.76f,.68f,.57f));sky.SetColor("_Lit",new Color(.86f,.77f,.64f));sky.SetColor("_Glow",new Color(.90f,.78f,.62f));sky.SetFloat("_Cover",.12f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.60f,.55f,.48f);RenderSettings.ambientEquatorColor=new Color(.50f,.42f,.34f);RenderSettings.ambientGroundColor=new Color(.36f,.24f,.17f);
        string path=Folder+"/Arcane grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(Color.white);c.postExposure.Override(.05f);c.saturation.Override(-14);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(4);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
        // The breeze: scraps of paper and dust, one pooled system.
        var p=Group("Breeze",world).gameObject.AddComponent<ParticleSystem>();p.transform.position=new Vector3(36,3.4f,45);var m=p.main;m.loop=true;m.prewarm=true;m.maxParticles=420;m.startLifetime=new ParticleSystem.MinMaxCurve(4,7);m.startSpeed=0;m.startSize=new ParticleSystem.MinMaxCurve(.10f,.40f);m.startRotation3D=true;m.startRotationX=m.startRotationY=m.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);m.simulationSpace=ParticleSystemSimulationSpace.World;m.startColor=new ParticleSystem.MinMaxGradient(new Color(.93f,.87f,.74f),new Color(.70f,.42f,.24f));var e=p.emission;e.rateOverTime=74;var s=p.shape;s.shapeType=ParticleSystemShapeType.Box;s.scale=new Vector3(130,6,96);var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.x=new ParticleSystem.MinMaxCurve(4,7);vel.y=new ParticleSystem.MinMaxCurve(-.4f,.5f);vel.z=new ParticleSystem.MinMaxCurve(-1.4f,.6f);var ro=p.rotationOverLifetime;ro.enabled=true;ro.separateAxes=true;ro.x=ro.y=ro.z=new ParticleSystem.MinMaxCurve(1,5);
        var q=p.GetComponent<ParticleSystemRenderer>();q.renderMode=ParticleSystemRenderMode.Mesh;q.mesh=SaveMesh("ArcaneScrap",new List<Vector3>{new Vector3(-.4f,0,-.6f),new Vector3(-.4f,0,.6f),new Vector3(.4f,0,.6f),new Vector3(.4f,0,-.6f)},new[]{new List<int>{0,1,2,0,2,3,2,1,0,3,2,0}});q.sharedMaterial=Material("Scrap",new Color(.90f,.82f,.68f),false,true);q.shadowCastingMode=ShadowCastingMode.Off;
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(90,70,-62),new Vector3(84,0,44),false,0,50);RenderSettings.fog=false;Capture("after-map",new Vector3(84,180,46),new Vector3(84,0,46),true,54);RenderSettings.fog=fog;Capture("after-gate-view",new Vector3(-14,4.2f,34),new Vector3(20,2,42),false,0,50);Capture("after-village-view",new Vector3(55,6.4f,86),new Vector3(50,1,122),false,0,52);
        foreach(var (n,p) in new[]{("start",Start),("shed",Table),("stores",StoresAt),("board",new Vector3(83.4f,0,63.4f)),("cloth",ClothAt),("can",CanAt),("hideout",new Vector3(16,0,79.4f)),("road",new Vector3(49,0,40)),("bridge",new Vector3(97,0,40)),("pipe",new Vector3(97,0,77.3f)),("east",new Vector3(136,0,40)),("north",new Vector3(138,0,77))})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
