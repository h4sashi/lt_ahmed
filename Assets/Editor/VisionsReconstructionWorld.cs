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

// The fuel plant: one flat yard behind a fence, as on the layout map. X runs east and Z north, as in the brief.
public static partial class VisionsReconstruction
{
    static readonly Vector3 Start=new Vector3(5,0,8),DutyAt=new Vector3(156,0,91),OrderAt=new Vector3(161,0,33.4f),BoardAt=new Vector3(112,0,31),PatchAt=new Vector3(46.6f,0,67.4f),GateAt=new Vector3(203,0,57);
    static readonly Vector3[] SwitchAt=L(32,33,84.4f,56,133.6f,16,183.4f,72.6f);
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(48,0,12),new Vector3(0,0,-2.8f),0),(new Vector3(93.5f,0,72.6f),new Vector3(0,0,-2.8f),0),(new Vector3(142,0,10),new Vector3(0,0,-2.8f),0),(new Vector3(177.4f,0,88),new Vector3(2.8f,0,0),0),(new Vector3(186,0,26),new Vector3(0,0,-2.8f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("duty sheet",DutyAt),("burned order",OrderAt),("board",BoardAt),("torn patch",PatchAt),("east gate",GateAt),("switch 1",SwitchAt[0]),("switch 2",SwitchAt[1]),("switch 3",SwitchAt[2]),("switch 4",SwitchAt[3]),("office",new Vector3(95,0,34)),("south door",new Vector3(101.5f,0,24)),("north door",new Vector3(112,0,51.4f)),("east door",new Vector3(126.4f,0,38)),("under the pipes",new Vector3(98,0,62)),("before the hangar",new Vector3(158,0,72)),("south fence",new Vector3(150,0,5)),("water tank",new Vector3(192,0,34))};
    static float H(float x,float z)=>0;
    static bool Within(float x,float z,float x0,float z0,float x1,float z1)=>x>=x0&&x<=x1&&z>=z0&&z<=z1;

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();lamps.Clear();leaks.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/VisionsRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            foreach(var step in new Action[]{Ground,Fences,Tanks,Pipes,ControlBuilding,Hangar,BurnYard,Lamps,Props,Work,Leaks,Trees,Decals,Hiding,Lighting,Storm,Bake,Populate,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/VisionsRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    // Scripts that no longer exist, wherever they hang: named first, then taken off this scene's copies.
    static void Missing()
    {
        var told=new System.Text.StringBuilder();int found=0;foreach(var t in All<Transform>()){int n=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);if(n==0)continue;found+=n;told.AppendLine(n+" "+Hierarchy(t));GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);}File.WriteAllText(Evidence+"/missing-components.txt",found+" missing scripts taken off\n"+told);
    }
    static Transform rain;
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Visions and Vapour environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>g.name).ToArray();crew.AddRange(all.Take(11));Require(crew.Count==11,"Eleven guards, found "+crew.Count);
        var post=crew[0].transform.parent;while(post!=null&&post.parent!=null)post=post.parent;foreach(var g in all.Except(crew))g.gameObject.SetActive(false);var home=crew[0].transform.parent;foreach(var g in crew)if(g.transform.parent!=home)g.transform.SetParent(home,true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||keep.Contains(r.name)||Enumerable.Range(1,5).Any(i=>r.name.Contains("BodyHide - 0"+i))||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
    }

    // ---- Small pieces of this site
    static Material Steel()=>Material("Dark steel",new Color(.23f,.26f,.30f));
    static Material Rust()=>Material("Rusty steel",new Color(.42f,.25f,.16f));
    static Material Concrete()=>Material("Pale concrete",new Color(.47f,.50f,.50f));
    static GameObject Shape(string name,Transform parent,List<Vector3> v,List<int> t,Material m,List<Vector2> uv=null,bool shadows=false){var g=MeshObject(name,parent,SaveMesh("Visions "+name,v,new[]{t},uv),m);if(!shadows)g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;}
    static Transform Hard(string name,Vector3 centre,Vector3 size,float yaw=0,Transform parent=null){var g=Group(name,parent??solid);g.SetPositionAndRotation(centre,Quaternion.Euler(0,yaw,0));g.gameObject.AddComponent<BoxCollider>().size=size;return g;}
    static Transform Round(string name,float x,float z,float r){var g=Group(name,solid);g.position=new Vector3(x,0,z);var c=g.gameObject.AddComponent<CapsuleCollider>();c.radius=r;c.height=60;return g;}
    static void Quad(List<Vector3> v,List<int> t,List<Vector2> uv,float x0,float z0,float x1,float z1,float y,float tile){int k=v.Count;foreach(var (x,z) in new[]{(x0,z0),(x0,z1),(x1,z1),(x1,z0)}){v.Add(new Vector3(x,y,z));uv?.Add(new Vector2(x,z)/tile);}t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
    static GameObject Slab(string name,float x0,float z0,float x1,float z1,float y,float tile,Material m){var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();Quad(v,t,uv,x0,z0,x1,z1,y,tile);return Shape(name,dressing,v,t,m,uv);}
    // Something round hides a round piece of the picture, not the corners of its box.
    static void RoundVeil(string name,float x,float z,float r,float high,IEnumerable<Renderer> rs){var s=Group("Camera volume / "+name,world);s.position=new Vector3(x,0,z);var e=Occlude(s,new Bounds(Vector3.up*high/2,new Vector3(r*2,high,r*2)),rs,null);e.parts=new[]{(.96f,.36f),(.72f,.72f),(.36f,.96f)}.Select(p=>new Bounds(Vector3.up*high/2,new Vector3(p.Item1*r*2,high,p.Item2*r*2))).ToArray();}
    static GameObject Centred(string prefab,float x,float z,float yaw,float scale){var g=Prop(prefab,dressing,Vector3.zero,yaw,scale,false);var b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,-b.min.y,z-b.center.z);return g;}

    // ---- Ground
    static Texture2D Mottled(string name,Color a,Color b,float joints,int seed)
    {
        const int n=512;string path=Folder+"/"+Safe(name)+".png";var t=new Texture2D(n,n,TextureFormat.RGB24,false);float N(float x,float y,int f){float u=x*f,w=y*f;int i=(int)u,j=(int)w;float s=u-i,q=w-j;s=s*s*(3-2*s);q=q*q*(3-2*q);float R0(int p,int r){p=(p%f+f)%f;r=(r%f+f)%f;return Mathf.Repeat(Mathf.Sin((p*127.1f+r*311.7f+seed*17.3f+f*3.1f))*43758.55f,1);}return Mathf.Lerp(Mathf.Lerp(R0(i,j),R0(i+1,j),s),Mathf.Lerp(R0(i,j+1),R0(i+1,j+1),s),q);}
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float u=x/(float)n,w=y/(float)n;float k=N(u,w,5)*.45f+N(u,w,11)*.3f+N(u,w,29)*.15f+N(u,w,90)*.1f;k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.72f,k));var c=Color.Lerp(a,b,k);if(joints>0){float g=Mathf.Min(Mathf.Repeat(u*joints,1),Mathf.Repeat(w*joints,1));if(g<.018f)c*=.62f;}t.SetPixel(x,y,c);}
        t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i2=(TextureImporter)AssetImporter.GetAtPath(path);i2.wrapMode=TextureWrapMode.Repeat;i2.anisoLevel=4;i2.mipmapEnabled=true;i2.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Wet(string name,Texture2D t,float shine,Color? tint=null){var m=Material(name,tint??Color.white);m.SetTexture("_BaseMap",t);m.SetFloat("_Smoothness",shine);EditorUtility.SetDirty(m);return m;}
    static void Ground()
    {
        var yard=Wet("Wet concrete",Mottled("Concrete texture",new Color(.17f,.19f,.215f),new Color(.31f,.335f,.36f),4,3),.52f);var earth=Wet("Red earth",Mottled("Earth texture",new Color(.20f,.115f,.085f),new Color(.31f,.18f,.125f),0,7),.22f);var tar=Wet("Wet asphalt",Mottled("Asphalt texture",new Color(.105f,.115f,.13f),new Color(.165f,.18f,.20f),0,5),.60f);
        {var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();foreach(var (a,b,c,d) in new[]{(-240f,-190f,-1f,320f),(207f,-190f,460f,320f),(-1,-190,207,0),(-1,113.6f,207,320)})Quad(v,t,uv,a,b,c,d,-.02f,46);Shape("Red earth",dressing,v,t,earth,uv);}
        Slab("Yard",-1,0,207,113.6f,0,44,yard);Slab("Road",-130,17.4f,126,26.6f,.012f,32,tar);Slab("Road to the east",206,52.4f,330,61.6f,.012f,32,tar);
        // Raised pads, only a hand high, under the tanks and in the burn yard.
        var pad=Wet("Pad concrete",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Concrete texture.png"),.50f,new Color(1.24f,1.22f,1.18f));foreach(var (n,a,b,c,d) in new[]{("Pad / small tanks",22.6f,35.4f,75.4f,60.6f),("Pad / big tanks",22.6f,70.4f,96,106.6f),("Pad / hangar",141,68.8f,180,108),("Pad / burn yard",142.4f,12.4f,181,43.4f),("Pad / control building",84.6f,25,126,51)})Slab(n,a,b,c,d,.02f,44,pad);
        {var v=new List<Vector3>();var t=new List<int>();foreach(float z in new[]{18.1f,25.9f})Quad(v,t,null,-130,z-.09f,126,z+.09f,.026f,1);foreach(float z in new[]{53.1f,60.9f})Quad(v,t,null,207,z-.09f,330,z+.09f,.026f,1);Shape("White lines",dressing,v,t,Material("Road white",new Color(.62f,.66f,.68f)));v=new List<Vector3>();t=new List<int>();for(float x=-128;x<122;x+=7)Quad(v,t,null,x,21.9f,x+3.4f,22.1f,.026f,1);for(float x=208;x<328;x+=7)Quad(v,t,null,x,56.9f,x+3.4f,57.1f,.026f,1);for(float x=26;x<74;x+=6)Quad(v,t,null,x,61.4f,x+.2f,64.4f,.028f,1);Shape("Yellow lines",dressing,v,t,Material("Road yellow",new Color(.62f,.45f,.15f)));}
        Hard("Ground / yard",new Vector3(104,-.5f,57),new Vector3(218,1,118));
    }

    // ---- Fence: posts, rails, wire and a mesh one can see through
    static readonly List<(Vector3 a,Vector3 b)> fence=new List<(Vector3,Vector3)>();
    static void Fences()
    {
        fence.Clear();var link=Folder+"/Chain link.png";{const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);for(int y=0;y<n;y++)for(int x=0;x<n;x++){float u=Mathf.Repeat((x+y)/32f,1),w=Mathf.Repeat((x-y)/32f+4,1);bool on=Mathf.Min(u,1-u)<.11f||Mathf.Min(w,1-w)<.11f;t.SetPixel(x,y,new Color(.6f,.66f,.72f,on?1:0));}t.Apply();File.WriteAllBytes(link,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(link);var i=(TextureImporter)AssetImporter.GetAtPath(link);i.wrapMode=TextureWrapMode.Repeat;i.alphaIsTransparency=true;i.mipMapsPreserveCoverage=true;i.alphaTestReferenceValue=.4f;i.SaveAndReimport();}
        var m=Material("Fence mesh",new Color(.30f,.35f,.41f),false,true);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(link));m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.4f);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;EditorUtility.SetDirty(m);
        var v=new List<Vector3>();var tr=new List<int>();var uv=new List<Vector2>();var fv=new List<Vector3>();var ft=new List<int>();
        void Beam(Vector3 a,Vector3 b,float w){var d=(b-a).normalized;var s=Vector3.Cross(Vector3.up,d).normalized*w/2;var u=Vector3.up*w/2;var q=new[]{a-s-u,a-s+u,a+s+u,a+s-u,b-s-u,b-s+u,b+s+u,b+s-u};foreach(var f in new[]{new[]{4,5,1,0},new[]{3,2,6,7},new[]{1,5,6,2}}){int k=fv.Count;foreach(int i in f)fv.Add(q[i]);ft.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
        void Run(float x0,float z0,float x1,float z1)
        {
            var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);fence.Add((a,b));float len=(b-a).magnitude;int n=Mathf.Max(1,Mathf.RoundToInt(len/4));int k=v.Count;foreach(var (p,h,u) in new[]{(a,.12f,0f),(a,3.7f,0),(b,3.7f,len),(b,.12f,len)}){v.Add(p+Vector3.up*h);uv.Add(new Vector2(u,h)/1.3f);}tr.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});foreach(float y in new[]{.14f,3.7f})Beam(a+Vector3.up*y,b+Vector3.up*y,.13f);foreach(float y in new[]{4.1f,4.45f})Beam(a+Vector3.up*y,b+Vector3.up*y,.045f);for(int i=0;i<=n;i++)Cube(fv,ft,Vector3.Lerp(a,b,i/(float)n)+Vector3.up*2.25f,new Vector3(.2f,4.5f,.2f));
            var c=Hard("Fence",(a+b)/2+Vector3.up*3,new Vector3(.5f,6,len+.4f),Quaternion.LookRotation(b-a).eulerAngles.y,walls);
        }
        Run(-1,0,206,0);Run(-1,113,206,113);Run(-1,0,-1,5.6f);Run(-1,10.4f,-1,16.6f);Run(-1,27.4f,-1,113);Run(206,0,206,51.6f);Run(206,62.4f,206,113);
        MeshObject("Fence panels",dressing,SaveMesh("VisionsFencePanels",v,new[]{tr},uv),m).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;MeshObject("Fence frame",dressing,SaveMesh("VisionsFenceFrame",fv,new[]{ft}),Material("Fence steel",new Color(.25f,.29f,.34f),false,true));
        // The gap he came through, the shut road gate in the west and the open one in the east.
        var bent=Fit("SM_Prop_Fence_Damaged_01",dressing,new Vector3(-1.4f,0,8),new Vector3(4.8f,3.4f,1.9f),90,false);foreach(var r in bent.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Fence steel",new Color(.25f,.29f,.34f),false,true)).ToArray();Hard("Edge of the site / gap",new Vector3(-1.6f,3,8),new Vector3(.5f,6,5),0,walls);
        void Leaf(float x,float z0,float z1,float turn){var h=Group("Gate leaf",dressing);h.position=new Vector3(x,0,z0);h.rotation=Quaternion.LookRotation(new Vector3(0,0,z1-z0));h.rotation*=Quaternion.Euler(0,turn,0);float w=Mathf.Abs(z1-z0);foreach(float y in new[]{.3f,2f,3.8f})Box("Rail",h,new Vector3(0,y,w/2),new Vector3(.16f,.16f,w),Steel());for(int i=0;i<=6;i++)Box("Bar",h,new Vector3(0,2.05f,w*i/6),new Vector3(.12f,3.6f,.12f),Steel());}
        Leaf(-1,16.8f,21.9f,0);Leaf(-1,27.2f,22.1f,0);Hard("Road gate",new Vector3(-1,3,22),new Vector3(.6f,6,11),0,walls);Leaf(206,51.8f,56.6f,68);Leaf(206,62.2f,57.4f,-68);Hard("Edge of the site / east",new Vector3(211.4f,3,57),new Vector3(.5f,6,14),0,walls);foreach(float z in new[]{52f,62f})Hard("Edge of the site / east",new Vector3(209,3,z),new Vector3(5,6,.5f),0,walls);
        foreach(var (x,z) in new[]{(-1f,16.4f),(-1f,27.6f),(206f,51.4f),(206f,62.6f)})Box("Gate post",dressing,new Vector3(x,2.4f,z),new Vector3(.7f,4.8f,.7f),Concrete());
        foreach(var (x,z) in new[]{(8f,28.6f),(14f,28.6f),(8f,15.6f),(14f,15.6f)})P("SM_Prop_Barrier_01",x,z,0,1.6f);
    }

    static void Tanks()
    {
        foreach(var (n,x,z,s) in new[]{("SM_Bld_GasTower_02",34f,48f,1.4f),("SM_Bld_GasTower_02",62.6f,48f,1.4f),("SM_Bld_GasTower_01",42f,88.8f,1f),("SM_Bld_GasTower_01",80.8f,88.8f,1f)}){var g=Centred(n,x,z,n.EndsWith("2")?180:20,s);var b=Bounds(g);float r=Mathf.Max(b.size.x,b.size.z)/2;Round("Tank",x,z,r-.2f);RoundVeil("tank",x,z,r,b.size.y,g.GetComponentsInChildren<Renderer>());}
        foreach(float x in new[]{109f,121.3f,133.4f}){var g=Centred("SM_Prop_Pipeline_Tank_01",x,92.7f,0,1.22f);var b=Bounds(g);Round("Column",x,92.7f,b.size.z/2);RoundVeil("column",x,92.7f,b.size.z/2,b.size.y,g.GetComponentsInChildren<Renderer>());}
        foreach(var (n,x,z) in new[]{("SM_Prop_Pipeline_SmokeStack_01",105f,107.4f),("SM_Prop_Pipeline_SmokeStack_02",125f,107.6f)}){var g=Centred(n,x,z,0,1);Round("Stack",x,z,3.1f);var b=Bounds(g);RoundVeil("stack",x,z,b.size.x/2,b.size.y,g.GetComponentsInChildren<Renderer>());Box("Stack light",dressing,new Vector3(x,b.max.y+.3f,z),new Vector3(1.1f,.6f,1.1f),Glow("Lamp red",new Color(1,.20f,.14f),2.6f));}
        // Two striped masts with a red light on top.
        foreach(var (x,z) in new[]{(12f,105f),(194f,96.8f)}){var root=Group("Mast",dressing);for(int i=0;i<12;i++){var c=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(c.GetComponent<Collider>());c.transform.SetParent(root,false);c.transform.position=new Vector3(x,1.6f+i*3.2f,z);c.transform.localScale=new Vector3(.62f,1.6f,.62f);c.GetComponent<Renderer>().sharedMaterial=i%2==0?Material("Mast red",new Color(.52f,.13f,.10f)):Material("Mast white",new Color(.62f,.64f,.64f));c.isStatic=true;}Box("Mast foot",root,new Vector3(x,.6f,z),new Vector3(1.8f,1.2f,1.8f),Concrete());Box("Mast light",root,new Vector3(x,38.8f,z),new Vector3(.7f,.6f,.7f),Glow("Lamp red",new Color(1,.20f,.14f),2.6f));Hard("Mast",new Vector3(x,2,z),new Vector3(1.8f,4,1.8f));}
        // The ladder on the big tank, with a torn patch caught on it.
        var ladder=Group("Ladder",dressing);foreach(float x in new[]{46.1f,47.1f})Box("Rail",ladder,new Vector3(x,5,71.9f),new Vector3(.12f,10,.12f),Steel());for(int i=0;i<18;i++)Box("Rung",ladder,new Vector3(46.6f,.5f+i*.55f,71.9f),new Vector3(1,.08f,.08f),Steel());
    }

    const float PipeY=6.1f;
    static void Pipe(Transform root,Vector3 from,Vector3 to,float scale=1){var d=to-from;float len=d.magnitude;int n=Mathf.Max(1,Mathf.RoundToInt(len/10));for(int i=0;i<n;i++){var g=Prop("SM_Prop_Pipeline_Pipe_Large_0"+(i%4==3?2:1),root,Vector3.zero,0,1,false);var b=Bounds(g);g.transform.localScale=new Vector3(scale,scale,len/n/b.size.z);b=Bounds(g);var c=Vector3.Lerp(from,to,(i+.5f)/n);var off=g.transform.position-b.center;var turn=Quaternion.LookRotation(d);g.transform.SetPositionAndRotation(c+turn*off,turn);}}
    static void Frame(Transform root,Vector3 at,Vector3 across,float half){foreach(int s in new[]{-1,1}){var p=at+across*s*half;Box("Pipe post",root,new Vector3(p.x,PipeY/2-.2f,p.z),new Vector3(.42f,PipeY-.4f,.42f),Rust());Hard("Pipe post",new Vector3(p.x,3,p.z),new Vector3(.5f,6,.5f));}Box("Pipe beam",root,at+Vector3.up*(PipeY-.25f),new Vector3(Mathf.Abs(across.x)*(half*2+1)+.42f,.42f,Mathf.Abs(across.z)*(half*2+1)+.42f),Rust());}
    static void PipeVeil(Transform root,string name){var b=Bounds(root.gameObject);var s=Group("Camera volume / "+name,world);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),root.GetComponentsInChildren<Renderer>(),null);}
    static void Pipes()
    {
        var frames=Group("Pipe frames",dressing);for(int i=0;i<9;i++){var part=Group("Pipe run "+(i+1),dressing);foreach(float z in new[]{64.6f,66.8f,69f})Pipe(part,new Vector3(18+i*20,PipeY+.95f,z),new Vector3(38+i*20,PipeY+.95f,z));PipeVeil(part,"pipe run");Frame(frames,new Vector3(22+i*20,0,66.8f),Vector3.forward,1.7f);}
        for(int i=0;i<2;i++){var part=Group("Pipe run south "+(i+1),dressing);foreach(float x in new[]{134.4f,136.6f})Pipe(part,new Vector3(x,PipeY+.95f,18+i*22.3f),new Vector3(x,PipeY+.95f,40.3f+i*22.3f));PipeVeil(part,"pipe run south");}foreach(float z in new[]{19.6f,32.2f,46.4f,58.6f})Frame(frames,new Vector3(135.5f,0,z),Vector3.right,1.5f);
        {var part=Group("Pipe run to the columns",dressing);foreach(float x in new[]{96f,98.2f})Pipe(part,new Vector3(x,PipeY+.95f,70),new Vector3(x,PipeY+.95f,86));PipeVeil(part,"pipe run north");Frame(frames,new Vector3(97.1f,0,75.4f),Vector3.right,1.5f);Frame(frames,new Vector3(97.1f,0,84.6f),Vector3.right,1.5f);}
        {var part=Group("Pipe between the columns",dressing);Pipe(part,new Vector3(100,3,96.4f),new Vector3(142,3,96.4f),.8f);foreach(float x in new[]{101f,115,127.4f,141})Box("Pipe foot",part,new Vector3(x,1.1f,96.4f),new Vector3(.5f,2.2f,1.2f),Rust());}Hard("Pipe between the columns",new Vector3(121,2,96.4f),new Vector3(42,4,1.6f));
    }

    // ---- Control building: two rooms, three doors, a roof that goes away
    const float X0=86,X1=124,Z0=26.4f,Z1=49,Wall=5.2f,Divide=104.5f;
    static void ControlBuilding()
    {
        var root=Group("Control building",world);var outer=Material("Control wall",new Color(.44f,.49f,.48f));var shell=new List<Renderer>();var low=new List<(Vector3,Vector3)>();
        // Openings along a wall: a door reaches the ground, a window leaves a sill below eye height.
        void Side(bool alongX,float at,float from,float to,params (float a,float b,float sill)[] gaps)
        {
            void Piece(float a,float b,float y0,float y1){if(b-a<.02f)return;var c=alongX?new Vector3((a+b)/2,(y0+y1)/2,at):new Vector3(at,(y0+y1)/2,(a+b)/2);var s=alongX?new Vector3(b-a,y1-y0,.5f):new Vector3(.5f,y1-y0,b-a);var q=Box("Wall",root,c,s,outer);shell.Add(q.GetComponent<Renderer>());if(y0<4)Hard("Building wall",c,s);if(y0<.01f)low.Add((new Vector3(c.x,.5f,c.z),new Vector3(s.x,1,s.z)));}
            float x=from;foreach(var (a,b,sill) in gaps.OrderBy(g=>g.a)){Piece(x,a,0,Wall);if(sill>0){Piece(a,b,0,sill);var g=Box("Glass",root,alongX?new Vector3((a+b)/2,(sill+3.8f)/2,at):new Vector3(at,(sill+3.8f)/2,(a+b)/2),alongX?new Vector3(b-a,3.8f-sill,.06f):new Vector3(.06f,3.8f-sill,b-a),Glow("Lit window",new Color(.62f,.70f,.66f),.5f));shell.Add(g.GetComponent<Renderer>());}Piece(a,b,3.8f,Wall);x=b;}Piece(x,to,0,Wall);
        }
        Side(true,Z0,X0,X1,(89,96,1.3f),(99.7f,103.3f,0),(106.4f,109.8f,1.3f),(114.2f,118.6f,1.3f));Side(true,Z1,X0,X1,(90,100,2.7f),(110.2f,113.8f,0),(117,121.4f,2.7f));Side(false,X0,Z0,Z1);Side(false,X1,Z0,Z1,(36.2f,39.8f,0),(42.6f,46,1.3f));Side(false,Divide,Z0,Z1,(34.2f,37.8f,0));
        var roof=Box("Roof",root,new Vector3((X0+X1)/2,Wall+.2f,(Z0+Z1)/2),new Vector3(X1-X0+1.4f,.4f,Z1-Z0+1.4f),Material("Flat roof",new Color(.24f,.27f,.29f)));shell.Add(roof.GetComponent<Renderer>());foreach(var (x,z) in new[]{(92f,42f),(116f,33f)}){var u=Box("Roof unit",root,new Vector3(x,Wall+1,z),new Vector3(3,1.3f,2.2f),Steel());shell.Add(u.GetComponent<Renderer>());}
        foreach(var (x,z) in new[]{(95.2f,37.6f),(114.2f,37.6f)}){var l=Box("Ceiling lamp",root,new Vector3(x,Wall-.25f,z),new Vector3(4.6f,.18f,.7f),Glow("Ceiling lamp",new Color(.86f,1,.94f),2.2f));shell.Add(l.GetComponent<Renderer>());lamps.Add(new VisionsSite.SiteLamp{bulb=Spot("Ceiling lamp",new Vector3(x,4.4f,z)),color=new Color(.80f,1,.94f),power=34});}
        Slab("Building floor",X0,Z0,X1,Z1,.034f,44,Wet("Tiled floor",Mottled("Floor texture",new Color(.27f,.32f,.31f),new Color(.36f,.42f,.40f),16,9),.45f));
        var space=Group("Camera volume / control building",world);space.position=new Vector3((X0+X1)/2,0,(Z0+Z1)/2);Occlude(space,new Bounds(Vector3.up*(Wall/2+.4f),new Vector3(X1-X0+.6f,Wall+.8f,Z1-Z0+.6f)),shell,Low(space,outer,low.Select(p=>(p.Item1-space.position,p.Item2)).ToArray()));
        // Furniture.
        void Table(float x,float z,float w,float yaw){Fit("SM_Prop_Desk_01",solid,new Vector3(x,.04f,z),new Vector3(w,1.4f,1.7f),yaw);}Table(95,37.4f,4.6f,0);Table(107,47.4f,3.8f,180);Table(116.4f,47.4f,3.8f,180);Table(121,47.4f,3.4f,180);
        foreach(var (x,z) in new[]{(107f,47.7f),(116.4f,47.7f),(121f,47.7f),(94,37.6f)}){Box("Screen",dressing,new Vector3(x,2,z),new Vector3(1.4f,.95f,.12f),Material("Screen case",new Color(.09f,.10f,.11f)));if(z>40)Box("Screen light",dressing,new Vector3(x,2,z-.08f),new Vector3(1.2f,.75f,.03f),Glow("Screen light",new Color(.42f,.85f,.90f),1.3f));}
        P("SM_Prop_Locker_01",87.3f,31,90,1.7f);P("SM_Prop_Locker_01",87.3f,32.6f,90,1.7f);Fit("SM_Prop_Shelf_05",solid,new Vector3(92,.04f,48),new Vector3(4,3.4f,1.1f));P("SM_Prop_Radio_01",96.2f,37.4f,200,1.4f,false).transform.position+=Vector3.up*1.42f;P("SM_Prop_Crate_Stack_01",121.6f,29.4f,8,1.25f);P("SM_Prop_CardboardBox_01",88,46.6f,14,1.7f);P("SM_Prop_CardboardBox_01",102.6f,46.8f,-8,1.6f);P("SM_Prop_CardboardBox_01",122,34,20,1.6f);
        // The board stands on its own legs, so it is still there when the wall behind it goes away.
        var board=Group("Incident board",world);board.position=new Vector3(112,0,27.5f);Box("Board",board,new Vector3(0,2.5f,0),new Vector3(4.2f,2.3f,.14f),Material("Board cork",new Color(.36f,.27f,.18f)));foreach(var (c,s) in new[]{(new Vector3(0,3.7f,0),new Vector3(4.5f,.16f,.24f)),(new Vector3(0,1.3f,0),new Vector3(4.5f,.16f,.24f)),(new Vector3(-2.2f,1.9f,0),new Vector3(.16f,3.8f,.24f)),(new Vector3(2.2f,1.9f,0),new Vector3(.16f,3.8f,.24f))})Box("Board frame",board,c,s,Steel());Hard("Incident board",new Vector3(112,2,27.5f),new Vector3(4.5f,4,.5f));boardProp=board;
    }
    static Transform boardProp;
    static Transform Spot(string name,Vector3 at){var t=Group("Light place / "+name,world);t.position=at;return t;}

    // ---- Sleeping quarters
    static void Hangar()
    {
        var g=Centred("SM_Bld_Hangar_Open_01",158,88,0,1);var b=Bounds(g);var rs=g.GetComponentsInChildren<Renderer>();var space=Group("Camera volume / hangar",world);space.position=new Vector3(158,0,88);var back=new List<Vector3>();var bt=new List<int>();
        // The far end is shut with sheet metal.
        {const int n=16;for(int i=0;i<n;i++){float a=Mathf.PI*i/n,c=Mathf.PI*(i+1)/n;int k=back.Count;Vector3 A(float w)=>new Vector3(158-Mathf.Cos(w)*(b.size.x/2-.6f),Mathf.Sin(w)*(b.size.y-.5f),b.max.z-1);back.AddRange(new[]{new Vector3(158,0,b.max.z-1),A(a),A(c)});bt.AddRange(new[]{k,k+1,k+2,k,k+2,k+1});}}var end=Shape("Hangar end",dressing,back,bt,Material("Hangar end",new Color(.27f,.32f,.31f),false,true),null,true);
        Occlude(space,new Bounds(Vector3.up*b.size.y/2,new Vector3(b.size.x,b.size.y,b.size.z)),rs.Append(end.GetComponent<Renderer>()),null);foreach(float x in new[]{b.min.x+.8f,b.max.x-.8f})Hard("Hangar side",new Vector3(x,3,88),new Vector3(1.8f,6,b.size.z));Hard("Hangar end",new Vector3(158,3,b.max.z-1),new Vector3(b.size.x,6,.8f));
        Slab("Hangar floor",b.min.x+1,b.min.z,b.max.x-1,b.max.z-1,.034f,44,Wet("Hangar floor",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Concrete texture.png"),.55f,new Color(1.35f,1.38f,1.32f)));
        var cloth=Material("Blanket",new Color(.33f,.40f,.24f));foreach(var (x,yaw) in new[]{(149.4f,90f),(166.6f,270f)})foreach(float z in new[]{83f,89.4f,95.8f}){var bed=P("SM_Prop_Bed_Military_01",x,z,yaw,2);P("SM_Prop_Locker_01",x<158?147:169,z+2.6f,yaw,1.7f);}
        Fit("SM_Prop_Desk_01",solid,new Vector3(156,.04f,93.7f),new Vector3(3,1.4f,1.5f),0);Note("Duty sheet",new Vector3(155.8f,1.5f,93.5f),new Vector2(.9f,1.2f),-8,"FIELD UNIT 4",1.1f,new Color(.88f,.85f,.76f));
        // The work light that is always on.
        var stand=Group("Work light",dressing);stand.position=new Vector3(151.4f,0,100.4f);Box("Stand",stand,new Vector3(0,1.6f,0),new Vector3(.14f,3.2f,.14f),Steel());foreach(int s in new[]{-1,1})Box("Head",stand,new Vector3(s*.55f,3.3f,-.1f),new Vector3(.9f,.6f,.3f),Glow("Work light",new Color(1,.97f,.90f),3));Hard("Work light",new Vector3(151.4f,1.6f,100.4f),new Vector3(1.2f,3.2f,.8f));
        lamps.Add(new VisionsSite.SiteLamp{bulb=Spot("Work light",new Vector3(153,4.6f,95.4f)),zone=Zone("hangar work light",new Vector3(154,0,92),9.4f),color=new Color(.92f,.98f,1),power=46});
    }
    static void Note(string name,Vector3 at,Vector2 size,float yaw,string words,float letters,Color paper){Box(name,dressing,at,new Vector3(size.x,.03f,size.y),Material("Paper "+ColorUtility.ToHtmlStringRGB(paper),paper),false,yaw);if(words!=null)Words(words,dressing,at+Vector3.up*.03f,Quaternion.Euler(90,yaw,0),size*.94f,letters,new Color(.15f,.12f,.1f));}

    // ---- Burn yard
    static GameObject truck;static readonly (float x,float z,bool burns)[] Barrels={(159.4f,30.4f,true),(156.6f,27.6f,false),(163.6f,26.6f,true),(158.4f,24.2f,false),(164.8f,30,false),(161.6f,23.6f,false)};
    static Texture2D flames;
    static void Burning(Vector3 at,float size)
    {
        var fx=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve("FX_Fire_Small_01")),world);fx.transform.position=at;fx.transform.localScale=Vector3.one*size;foreach(var l in fx.GetComponentsInChildren<Light>())l.enabled=false;fx.name="Fire in the barrel";
    }
    static void BurnYard()
    {
        truck=P("SM_Veh_Truck_01",173.5f,34.5f,241,1.6f);
        {var f=Quaternion.Euler(0,241,0);foreach(int s in new[]{-1,1}){var p=new Vector3(173.5f,1.9f,34.5f)+f*new Vector3(s*1.75f,0,5.62f);var h=Box("Headlight",dressing,p,new Vector3(.55f,.45f,.12f),Glow("Headlight",new Color(1,.96f,.82f),3.4f));h.transform.rotation=f;}lamps.Add(new VisionsSite.SiteLamp{bulb=Spot("Headlights",new Vector3(166.4f,2.6f,30.6f)),zone=BoxZone("truck headlights",new Vector3(162.6f,0,28.5f),new Vector2(9,17),241),color=new Color(1,.93f,.76f),power=30});}
        P("SM_Veh_Truck_01_Destroyed",153,38.6f,118,1.6f);foreach(var (x,z,burns) in Barrels){P(burns?"SM_Prop_Barrel_01":"SM_Prop_Rusted_Barrel_01",x,z,x*31,burns?2.1f:2.3f);if(burns)Burning(new Vector3(x,1.75f,z),.8f);}
        lamps.Add(new VisionsSite.SiteLamp{bulb=Spot("Burning barrels",new Vector3(160.6f,3.2f,28.4f)),zone=Zone("burning barrels",new Vector3(161,0,28),7.6f),color=new Color(1,.52f,.22f),power=40});
        P("SM_Bld_WaterTank_01",188,34,0,1.6f);foreach(var (x,z,a) in new[]{(147.3f,20.5f,8f),(151.5f,16.4f,-6f),(177.7f,20.5f,14f),(168,17.4f,0)})P("SM_Prop_Crate_Stack_01",x,z,a,1.55f);
        // Papers all over the yard, thickest round the fire.
        var luck=new System.Random(4);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<230;i++){float a=U(0,6.283f),r=Mathf.Pow((float)luck.NextDouble(),.7f)*22;float x=161+Mathf.Cos(a)*r,z=27+Mathf.Sin(a)*r*.8f;if(x>180||z<4)continue;var f=Quaternion.Euler(0,U(0,360),0);int k=v.Count;foreach(var (p,q) in new[]{(-.24f,-.32f),(-.24f,.32f),(.24f,.32f),(.24f,-.32f)})v.Add(new Vector3(x,.06f+U(0,.02f),z)+f*new Vector3(p,U(0,.05f),q));t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}Shape("Papers",dressing,v,t,Material("Loose paper",new Color(.74f,.74f,.70f)));
    }

    // ---- Lamps, their pools of light and the switches
    static readonly List<VisionsSite.SiteLamp> lamps=new List<VisionsSite.SiteLamp>();static readonly Color Amber=new Color(1,.70f,.34f);static Material poolLight,beam;
    static LightZone Zone(string name,Vector3 at,float r){var g=Group("Light zone / "+name,world);g.position=at;g.gameObject.layer=2;var c=g.gameObject.AddComponent<SphereCollider>();c.radius=r;c.isTrigger=true;return g.gameObject.AddComponent<LightZone>();}
    static LightZone BoxZone(string name,Vector3 at,Vector2 size,float yaw){var g=Group("Light zone / "+name,world);g.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));g.gameObject.layer=2;var c=g.gameObject.AddComponent<BoxCollider>();c.size=new Vector3(size.x,2,size.y);c.isTrigger=true;return g.gameObject.AddComponent<LightZone>();}
    static Material Additive(string name,Texture2D t,Color c){var m=Material(name,c,true,true);m.SetTexture("_BaseMap",t);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_Blend",2);m.SetFloat("_DstBlend",(float)BlendMode.One);m.SetFloat("_QueueOffset",-30);m.renderQueue=(int)RenderQueue.Transparent-30;EditorUtility.SetDirty(m);return m;}
    static Mesh coneMesh,cardMesh;
    static void LightPictures()
    {
        poolLight=Additive("Light pool",Painted("Light pool",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),.9f)*Mathf.Clamp01((1-r)*5);}),new Color(1,.70f,.34f,.42f));beam=Additive("Light beam",Painted("Light beam",8,64,(x,y)=>Mathf.Pow(y,1.6f)*Mathf.Clamp01((1-y)*12+.4f)),new Color(1,.78f,.46f,.16f));
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();for(int i=0;i<=20;i++){float a=i*Mathf.PI/10;v.Add(new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)));uv.Add(new Vector2(.5f,0));v.Add(new Vector3(Mathf.Sin(a)*.07f,1,Mathf.Cos(a)*.07f));uv.Add(new Vector2(.5f,1));if(i>0){int k=i*2;t.AddRange(new[]{k-2,k-1,k+1,k-2,k+1,k});}}coneMesh=SaveMesh("VisionsLightCone",v,new[]{t},uv);cardMesh=SaveMesh("VisionsCard",new List<Vector3>{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)},new[]{new List<int>{0,1,2,0,2,3}},new List<Vector2>{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
    }
    static GameObject PoolAt(Transform root,Vector3 at,float rx,float rz,Material m=null,float yaw=0){var g=MeshObject("Light pool",root,cardMesh,m??poolLight);g.transform.SetPositionAndRotation(new Vector3(at.x,.075f,at.z),Quaternion.Euler(0,yaw,0));g.transform.localScale=new Vector3(rx,1,rz);g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;}
    static void LampPost(string stage,float x,float z,float lean,float high=8.2f,bool pole=true)
    {
        var root=Group("Lamp / "+(stage==""?"always on":stage),dressing);if(pole){Box("Pole",root,new Vector3(x,high/2,z),new Vector3(.2f,high,.2f),Steel());Hard("Lamp post",new Vector3(x,2,z),new Vector3(.5f,4,.5f));}float hz=z-1.1f;Box("Arm",root,new Vector3(x,high,z-.5f),new Vector3(.14f,.14f,1.3f),Steel());var head=new Vector3(x+lean,high-.1f,hz);
        var bright=Box("Lamp head",root,head,new Vector3(1.1f,.26f,.62f),Glow("Lamp head",new Color(1,.87f,.62f),3));var dark=Box("Lamp head, out",root,head,new Vector3(1.1f,.26f,.62f),Material("Lamp out",new Color(.20f,.22f,.24f)));dark.SetActive(false);const float r=8.4f;var pool=PoolAt(root,head,r,r);var cone=MeshObject("Light beam",root,coneMesh,beam);cone.transform.position=new Vector3(head.x,.1f,head.z);cone.transform.localScale=new Vector3(r*.72f,head.y-.2f,r*.72f);cone.isStatic=false;cone.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;foreach(var q in new[]{bright,dark})q.isStatic=false;
        var lamp=new VisionsSite.SiteLamp{stageId=stage,zone=Zone(stage==""?"lamp":stage,new Vector3(head.x,0,head.z),7.6f),bulb=Spot("lamp",head+Vector3.down*2),color=Amber,power=46,shine=new[]{bright,pool,cone},dark=dark};
        if(stage!=""){var at=SwitchAt[stage[stage.Length-1]-'1'];var box=Group("Switch / "+stage,dressing);box.position=at+new Vector3(0,0,1.1f);Box("Post",box,new Vector3(0,.9f,.1f),new Vector3(.16f,1.8f,.16f),Steel());Box("Switch box",box,new Vector3(0,1.75f,0),new Vector3(.75f,1,.3f),Material("Switch box",new Color(.70f,.52f,.12f)));var h=Group("Handle",box);h.localPosition=new Vector3(0,1.75f,-.2f);Box("Lever",h,new Vector3(0,.28f,0),new Vector3(.12f,.56f,.12f),Material("Handle",new Color(.90f,.90f,.86f))).isStatic=false;h.localRotation=Quaternion.Euler(-35,0,0);Hard("Switch post",box.position+Vector3.up,new Vector3(.7f,2,.4f));lamp.handle=h;}
        lamps.Add(lamp);
    }
    static void Lamps()
    {
        LightPictures();foreach(var (s,x,z) in new[]{(VisionsSite.Lamp+"1",30.4f,29.7f),("",66.6f,17f),("",21.4f,62.4f),("",60.6f,72.4f),(VisionsSite.Lamp+"2",82.6f,58.7f),("",129.5f,43.4f),("",141.6f,70.6f),(VisionsSite.Lamp+"3",131,17.4f),(VisionsSite.Lamp+"4",181.7f,73.8f),("",195.8f,51.4f)})LampPost(s,x,z,0);LampPost("",108,72.6f,0,5.6f,false);
        var ember=Additive("Fire light",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(1,.60f,.24f,.38f));var white=Additive("White light",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(.80f,.95f,.98f,.30f));PoolAt(dressing,new Vector3(161,0,28),9.4f,8.6f,ember);PoolAt(dressing,new Vector3(161.6f,0,28),5.6f,12,white,241);PoolAt(dressing,new Vector3(154,0,92),11,10.4f,white);PoolAt(dressing,new Vector3(95.2f,0,37.6f),9,10,white);PoolAt(dressing,new Vector3(114.2f,0,37.6f),9,10,white);
        // Light through the doors and windows of the control building.
        foreach(var (x,z,a,b) in new[]{(101.5f,23.6f,3f,4f),(92.5f,23.8f,4.4f,3.4f),(112,51.8f,3,4),(126.8f,38,4,3)})PoolAt(dressing,new Vector3(x,0,z),a,b,white);
        // The building itself is always lit.
        lamps.First(l=>l.bulb.name.EndsWith("Ceiling lamp")).zone=BoxZone("control building",new Vector3((X0+X1)/2,0,(Z0+Z1)/2),new Vector2(X1-X0+1,Z1-Z0+1),0);
    }
    // Headlights from the truck, drawn as two flat beams lying in the rain.
    static void Container(string label,float x,float z,float yaw,Color paint)
    {
        const float w=8,h=6.2f,l=20.6f;var root=Group("Container "+label,solid);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));var mesh=SharedMesh("LarynxContainerClosed");var g=MeshObject("Closed container",root,mesh,Enumerable.Range(0,mesh.subMeshCount).Select(i=>i==0?Material("Container "+ColorUtility.ToHtmlStringRGB(paint),paint,false,true):AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat")).ToArray());var b=mesh.bounds;g.transform.localScale=new Vector3(w/b.size.x,h/b.size.y,l/b.size.z);g.transform.localPosition=new Vector3(0,-b.min.y*h/b.size.y,0);
        var volume=new Bounds(Vector3.up*h/2,new Vector3(w,h,l));var c=root.gameObject.AddComponent<BoxCollider>();c.center=volume.center;c.size=volume.size;Occlude(root,volume,new[]{g.GetComponent<Renderer>()},null);
    }
    static void Props()
    {
        var pale=new Color(.47f,.54f,.58f);Container("road",60.7f,32,90,pale);Container("north",119,76.5f,90,pale);Container("tilted",149.5f,51,8,new Color(.50f,.57f,.60f));
        foreach(var (x,z,a) in new[]{(18f,36f,10f),(51,38,-8),(74.4f,34.3f,6),(79,56,0),(103,59,12),(70.8f,74.4f,-6),(54.6f,72.6f,0),(24,71.4f,14),(102.4f,79,0),(139,77.6f,8),(118.4f,56.4f,-10),(129.5f,57.4f,0),(143,59,20),(129.2f,29,6),(182,80.7f,-12),(186,46,8)})P("SM_Prop_Crate_Stack_01",x,z,a,1.5f);
        P("SM_Bld_GuardTower_01",13,44.4f,180,1.15f);foreach(var (x,z) in new[]{(76f,57f),(26.4f,61.4f),(128,75),(185,70),(47.6f,34),(191.4f,45),(146.6f,66.4f+4),(172,14)})P("SM_Prop_Barrel_02",x,z,x*17,1.9f);foreach(var (x,z,a) in new[]{(100f,79.4f,0f),(187.6f,62.6f+3,20)})P("SM_Prop_Pallet_Loaded_01",x,z,a,1.6f);P("SM_Prop_Generator_Large_01",127.8f,68.6f+4,90,1.3f);
    }

    // ---- Steam
    static readonly List<SteamLeak> leaks=new List<SteamLeak>();
    static void Leaks()
    {
        var puff=Water("Steam",Painted("Steam puff",64,64,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),1.5f)*.75f;}));int n=0;
        foreach(float x in new[]{98f,134f,150f})
        {
            var root=Group("Steam leak "+(++n),world);root.position=new Vector3(x,0,62);Box("Broken joint",dressing,new Vector3(x,PipeY+.6f,63.7f),new Vector3(1.6f,.7f,.5f),Rust());var leak=root.gameObject.AddComponent<SteamLeak>();leak.offset=(n-1)*5.7f;
            var block=Group("Sight / steam "+n,root);block.localPosition=Vector3.up*1.9f;block.gameObject.AddComponent<BoxCollider>().size=new Vector3(7,3.8f,2.6f);block.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;leak.block=block.gameObject;block.gameObject.SetActive(false);
            var p=Drops("Steam",root,puff,90,new Color(.70f,.78f,.84f,.55f),.35f);p.transform.localPosition=new Vector3(0,5.4f,1.2f);var m=p.main;m.startLifetime=new ParticleSystem.MinMaxCurve(2,2.8f);m.startSize=new ParticleSystem.MinMaxCurve(2.8f,4.4f);m.startSpeed=0;m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);var e=p.emission;e.enabled=true;e.rateOverTime=1;e.rateOverTimeMultiplier=0;var s=p.shape;s.enabled=true;s.shapeType=ParticleSystemShapeType.Box;s.scale=new Vector3(2.4f,.3f,.8f);var v=p.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.World;v.x=new ParticleSystem.MinMaxCurve(-1.5f,1.5f);v.y=new ParticleSystem.MinMaxCurve(-2.4f,-1.5f);v.z=new ParticleSystem.MinMaxCurve(-.9f,.1f);leak.steam=p;leak.sound=root.gameObject.AddComponent<AudioSource>();leak.sound.playOnAwake=false;leak.sound.volume=0;leak.sound.spatialBlend=1;leak.sound.minDistance=6;leak.sound.maxDistance=34;leak.sound.rolloffMode=AudioRolloffMode.Linear;leaks.Add(leak);
        }
        // Smoke and steam from the stacks and tanks are only a look.
        foreach(var (x,y,z,size) in new[]{(105f,50.4f,107.4f,5f),(125,50.4f,107.6f,5),(68,8,68,2.2f),(170,8,67,2)})
        {
            var p=Drops("Drifting steam",world,puff,40,new Color(.55f,.62f,.70f,.34f),.4f);p.transform.position=new Vector3(x,y,z);var m=p.main;m.prewarm=true;m.startLifetime=5.5f;m.startSize=new ParticleSystem.MinMaxCurve(size,size*1.8f);m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);var e=p.emission;e.enabled=true;e.rateOverTime=5;var s=p.shape;s.enabled=true;s.shapeType=ParticleSystemShapeType.Sphere;s.radius=size*.2f;var v=p.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.World;v.x=new ParticleSystem.MinMaxCurve(.6f,1.6f);v.y=new ParticleSystem.MinMaxCurve(1.4f,2.2f);v.z=new ParticleSystem.MinMaxCurve(0,.4f);
        }
    }

    // ---- Dark palms and thick bush on red earth. No pines.
    static void Plant(string name,Vector3 at,float height,bool near,bool close=false)
    {
        var g=Prop(name,dressing,at,dice.Next(360),1,false);var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(0,-.12f-b.min.y,0);foreach(var c in g.GetComponentsInChildren<Component>())if(c is LODGroup l)Object.DestroyImmediate(l);
        // Near the fence a crown can hang between the camera and the player.
        if(close&&height>6){b=Bounds(g);var s=Group("Camera volume / palm",world);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),g.GetComponentsInChildren<Renderer>(),null);}
        foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(q=>{string n="Night "+(q==null?"plant":q.name);var path=Folder+"/"+Safe(n)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=q==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(q);AssetDatabase.CreateAsset(m,path);}m.enableInstancing=true;return m;}).ToArray();if(!near)r.shadowCastingMode=ShadowCastingMode.Off;}
    }
    static void Trees()
    {
        bool Clear(float x,float z)=>Within(x,z,-140,12,0,32)||Within(x,z,205,46,340,68)||Within(x,z,-26,-30,30,14);float Off(float x,float z)=>Mathf.Max(Mathf.Max(-1-x,x-206),Mathf.Max(-z,z-113));var stand=new List<Vector2>();
        for(int i=0;i<5200&&stand.Count<270;i++){float x=R(-75,285),z=R(-58,190),d=Off(x,z);bool south=z<0&&x>-20&&x<226;if(d<(south?17:5)||Clear(x,z)||south&&i%3>0)continue;var p=new Vector2(x,z);float room=d<30?7.6f:10.5f;if(stand.Any(q=>(q-p).sqrMagnitude<room*room))continue;stand.Add(p);Plant(Pick("Palm3_straight","Palm3_leaning","Palm3_straight","TropicalPalmPC"),new Vector3(x,0,z),R(9.5f,15)*(south?.8f:1),d<16,d<15);}
        var low=new List<Vector2>();for(int i=0;i<6000&&low.Count<240;i++){float x=R(-50,255),z=R(-34,160),d=Off(x,z);bool south=z<0&&x>-20&&x<226;if(d<(south?7:2.6f)||d>42||Clear(x,z))continue;var p=new Vector2(x,z);if(low.Any(q=>(q-p).sqrMagnitude<20))continue;low.Add(p);Plant(Pick("SM_Env_Bush_Large_01","SM_Env_Bush_Large_03","SM_Env_Tree_Bush_01","SM_Env_Fern_01"),new Vector3(x,0,z),R(1.6f,3.4f)*(south?.7f:1),false);}
        int tris=dressing.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null).Sum(f=>f.sharedMesh.triangles.Length/3);File.WriteAllText(Evidence+"/plants.txt",stand.Count+" palms, "+low.Count+" bushes, "+tris+" triangles of dressing in all\n"+string.Join("\n",new[]{"Palm3_straight","Palm3_leaning","TropicalPalmPC","SM_Env_Bush_Large_01","SM_Env_Fern_01"}.Select(n=>n+" "+AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(n)).GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh==null?0:f.sharedMesh.triangles.Length/3))));
    }
    static void Hiding()
    {
        for(int i=0;i<HidingPlaces.Length;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var h=HidingPlaces[i];spot.SetPositionAndRotation(h.at,Quaternion.identity);crate.SetPositionAndRotation(h.at,Quaternion.identity);crate.position+=Vector3.up*(-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=h.at;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=h.at+h.step;}
    }
    static void Bases()=>CampaignSeeThroughSetup.AddBases("VISIONS & VAPOUR");
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var moon=Group("Moon behind the rain",world).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.transform.rotation=Quaternion.Euler(50,-32,0);moon.color=new Color(.52f,.68f,.92f);moon.intensity=.62f;moon.shadows=LightShadows.Soft;moon.shadowStrength=.72f;{var u=moon.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??moon.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;moon.shadowBias=.35f;moon.shadowNormalBias=.35f;}RenderSettings.sun=moon;
        // The fog colour is the one set for all levels.
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogStartDistance=70;RenderSettings.fogEndDistance=420;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Night sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Night sky.mat");}sky.SetColor("_Zenith",new Color(.075f,.105f,.15f));sky.SetColor("_Shade",new Color(.095f,.125f,.17f));sky.SetColor("_Lit",new Color(.17f,.22f,.28f));sky.SetColor("_Glow",new Color(.18f,.235f,.30f));sky.SetFloat("_Cover",.72f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.205f,.265f,.35f);RenderSettings.ambientEquatorColor=new Color(.155f,.19f,.235f);RenderSettings.ambientGroundColor=new Color(.075f,.08f,.09f);
        string path=Folder+"/Visions grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(.82f);c.contrast.Override(15);c.saturation.Override(-4);c.colorFilter.Override(new Color(.95f,.98f,1));EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(-6);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        // The two moving lamps are placed by the running game; here they are put where the picture is taken.
        var plant=All<VisionsSite>().FirstOrDefault();void Light(Vector3 at){if(plant==null)return;var on=plant.lamps.Where(l=>l.bulb!=null).OrderBy(l=>Flat(l.bulb.position,at)).Take(plant.near.Length).ToArray();for(int i=0;i<plant.near.Length;i++){plant.near[i].transform.position=on[i].bulb.position;plant.near[i].color=on[i].color;plant.near[i].intensity=on[i].power*Mathf.Clamp01((plant.lampReach-Flat(on[i].bulb.position,at))/6);}plant.glow.transform.position=at+new Vector3(0,4.4f,-1.2f);}
        Light(new Vector3(120,0,40));Capture("after-reference-view",new Vector3(104,58,-32),new Vector3(104,0,46),false,0,58);Capture("after-map",new Vector3(103,180,57),new Vector3(103,0,57),true,62);
        foreach(var (n,p) in new[]{("start",Start),("lamp1",new Vector3(33,0,24)),("lamp2",new Vector3(66,0,14)),("pipes",new Vector3(84,0,60)),("steam",new Vector3(98,0,60)),("patch",PatchAt),("hangar",new Vector3(156,0,74)),("beds",DutyAt),("yard",OrderAt),("yardsouth",new Vector3(158,0,17)),("board",BoardAt),("office",new Vector3(95,0,33)),("northdoor",new Vector3(112,0,53)),("southdoor",new Vector3(101.5f,0,23)),("eastdoor",new Vector3(127,0,38)),("southfence",new Vector3(150,0,5)),("watertank",new Vector3(188,0,40)),("gate",GateAt),("behindtank",new Vector3(36,0,62))})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;Light(p);var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
