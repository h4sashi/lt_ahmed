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

// The forest at midnight. X runs east and Z north, exactly as in the brief.
public static partial class WhirlwindReconstruction
{
    // The newer pictures of 26 December show a green forest. Set this to true for the red and gold one of 24 December.
    static readonly bool Autumn=false;
    const float F=1.9f;
    const string Shared="Assets/CampaignRedesign/LarynxLabyrinth/";
    static readonly Vector3 Start=new Vector3(-9,0,27.6f),Car=new Vector3(173.4f,0,38),RecordsAt=new Vector3(42,0,63),PacksAt=new Vector3(74,0,24),PitAt=new Vector3(136,0,40),FireAt=new Vector3(139,0,38.6f),LogAt=new Vector3(106,0,75.4f);
    static readonly Vector3[] HideAt={new Vector3(44,0,48.6f),new Vector3(17,0,66),new Vector3(93,0,28),new Vector3(52.5f,0,21),new Vector3(128,0,19.4f),new Vector3(133,0,58.5f)};
    static readonly Vector3[] HideLook={new Vector3(38.6f,0,60),new Vector3(39,0,62.5f),new Vector3(77,0,23.6f),new Vector3(77,0,23.6f),new Vector3(131,0,36),new Vector3(133,0,36)};
    static readonly Vector3[] Leafy=L(30,41,26,58,55,49,58,31,66,43.5f,85,44,100,30,112,24,118,51,145,24,149,58,162,32);
    static readonly Vector3[] Road=L(47.5f,63,54,63.3f,62,64,68.9f,64.3f,75,64,80,62.8f,86,59.8f,92,56.4f,97.6f,50.4f,103,44.8f,108.6f,41,115,39,120.4f,40.2f,126,42.8f);
    static readonly int[] RoadStops={7,9,11};
    static readonly Vector3[][] Trails={
        L(-52,19,-34,21.4f,-16,26,-9,27.6f,0,31,9.4f,35.7f,15.7f,41.4f,19.5f,45.8f,31.5f,48.6f,44,48),L(19.5f,45.8f,14.4f,55.3f,15.4f,66),L(44,48,48,40.8f,49.9f,33,50.5f,19.2f,52,16,58,6.6f,71.4f,4.3f,82,6,91.3f,11,93.6f,22.4f,93.4f,28),
        L(50,34,58,40.8f,72,43.8f,87.2f,39.5f,93.4f,28),L(93.4f,28,96.3f,37,107.5f,26.8f,117,19.2f,128,18),L(128,18,144.8f,19,172,33.8f),L(107.5f,26.8f,109.7f,34.4f,114.4f,48,122,56.6f,132.8f,59.6f,146.7f,62.3f,158,56.6f,167,48.4f,171.8f,38.9f),L(112.4f,45,109,58,105.8f,74)};
    static readonly Vector3[][] Tracks={Road,L(31.5f,82.5f,30,92,25,118,20,160),L(31.5f,82.5f,33,72,40,64,47.5f,63),L(126,42.8f,140,45.6f,152,50,160,60,164,76,168,110,170,160),L(173,37.4f,181,33.4f,192,30.6f,205,32.4f,220,30,238,25,262,22,330,18)};
    // Where the cutscene cameras fly: no crowns here.
    static readonly Vector3[][] Rails={L(274,17,217,24,204,26),L(16,35,31,46,38,56),L(82,48,90,54),L(-24,24,-6,29),L(-9,20,-2,24),L(180,21,184,35),L(173,35,155,37),L(164,29,155,33)};
    // The way he faces when play begins.
    const float FirstSteps=78;
    static readonly (string,Vector3)[] Checks=HideAt.Select((h,i)=>("hide "+(i+1),h)).Concat(new[]{("log",LogAt),("car",Car),("north way",new Vector3(158,0,56.6f)),("south way",new Vector3(144.8f,0,19)),("follow",new Vector3(107.5f,0,26.8f))}).ToArray();

    // ---- Small building blocks
    static Material Material(string name,Color color,bool unlit=false,bool twoSided=false,float glow=0)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.08f);if(twoSided)m.SetFloat("_Cull",0);if(glow>0){m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;m.SetColor("_EmissionColor",color*glow);}EditorUtility.SetDirty(m);return m;
    }
    static Material SharedMaterial(string name){var m=AssetDatabase.LoadAssetAtPath<Material>(Shared+name+".mat");Require(m!=null,"Shared material "+name);return m;}
    static Mesh SharedMesh(string name){var m=AssetDatabase.LoadAssetAtPath<Mesh>(Shared+name+".asset");Require(m!=null,"Shared mesh "+name);return m;}
    static Mesh SaveMesh(string name,List<Vector3> vs,List<int>[] ts,List<Vector2> uv=null)
    {
        var path=Folder+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool create=saved==null;if(create)saved=new Mesh{name=name};
        saved.Clear();saved.indexFormat=vs.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;saved.SetVertices(vs);if(uv!=null)saved.SetUVs(0,uv);saved.subMeshCount=ts.Length;for(int i=0;i<ts.Length;i++)saved.SetTriangles(ts[i],i);saved.RecalculateNormals();saved.RecalculateBounds();saved.UploadMeshData(false);
        if(create)AssetDatabase.CreateAsset(saved,path);else EditorUtility.SetDirty(saved);return saved;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,params Material[] materials){var go=Group(name,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;go.isStatic=true;return go;}
    static GameObject Box(string name,Transform parent,Vector3 center,Vector3 size,Material material,bool collide=false,float yaw=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.GetComponent<Renderer>().sharedMaterial=material;if(!collide)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
    }
    // Faces outwards, so slabs are lit from above.
    static void Cube(List<Vector3> v,List<int> t,Vector3 c,Vector3 s)
    {
        foreach(var n in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){var a=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var b=Vector3.Cross(n,a);int k=v.Count;foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})v.Add(c+Vector3.Scale(n+a*x+b*y,s*.5f));t.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
    }
    static TextMeshPro Words(string text,Transform parent,Vector3 position,Quaternion rotation,Vector2 size,float fontSize,Color color)
    {
        var go=Group("Text / "+text.Split('\n')[0],parent);var t=go.gameObject.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=fontSize;t.alignment=TextAlignmentOptions.Center;t.color=color;t.fontStyle=FontStyles.Bold;t.rectTransform.sizeDelta=size;t.enableWordWrapping=false;t.transform.SetPositionAndRotation(position,rotation);return t;
    }
    static readonly List<MissionOccluders.Entry> occluders=new List<MissionOccluders.Entry>();
    static MissionOccluders.Entry Occlude(Transform space,Bounds volume,IEnumerable<Renderer> shell,GameObject outline)
    {
        var rs=shell.Where(r=>r!=null).ToArray();foreach(var r in rs)r.gameObject.isStatic=false;var e=new MissionOccluders.Entry{space=space,volume=volume,shell=rs,outline=outline};occluders.Add(e);return e;
    }
    static GameObject Low(Transform root,Material m,params (Vector3 c,Vector3 s)[] parts)
    {
        var low=Group("Low outline while the camera looks through",root);foreach(var (c,s) in parts){var b=Box("Edge",low,c,s,m);b.isStatic=false;b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}low.gameObject.SetActive(false);return low.gameObject;
    }



    // ---- Commands
    static partial void Run(string command)
    {
        if(command=="build")Build();else if(command=="clip"){Open();ClipReport();}else if(command=="capture"){Open();CaptureFinal();}else if(command=="look"){Open();CaptureLook();}else RunMission(command);
    }
    static partial void RunMission(string command);
    static partial void Populate();
    const string BaseScene="Library/WhirlwindRecovery/user-base.unity",BuiltHash="Library/WhirlwindRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Silent Whirlwind scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform environment,legacy,walls;
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            legacy=Group(Legacy,null);var old=All<NavMeshSurface>();environment=Group("Whirlwind environment",null);PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();
            world=Group(World,environment);walls=Group("Walls and gates",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            var log=new System.Text.StringBuilder();var watch=System.Diagnostics.Stopwatch.StartNew();foreach(var step in new Action[]{Ground,Camps,Hides,Trees,Undergrowth,Decals,Textures,Hiding,Lighting,Bake,Populate,Save}){watch.Restart();step();log.AppendLine(step.Method.Name+" "+watch.Elapsed.TotalSeconds.ToString("F1"));}File.WriteAllText("Library/WhirlwindRecovery/build-times.txt",log.ToString());File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureFinal();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static readonly List<NPCController> crew=new List<NPCController>();
    static Transform missionRoot;
    // The town stays in the file, switched off. The player, the cameras, the menus and twelve of its guards are kept.
    static void PutOldLevelAway()
    {
        var post=Named("Enemy");crew.Clear();int Number(string n)=>int.TryParse(new string(n.Where(char.IsDigit).ToArray()),out int k)?k:0;var all=All<NPCController>().Where(g=>g.GetComponent<FieldOfView>()!=null).ToArray();Require(all.Length>=12,"Twelve guards already in the scene, found "+all.Length);
        crew.AddRange(all.OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>Number(g.name)).Take(12));post.SetParent(null,true);post.gameObject.SetActive(true);foreach(var g in crew){g.gameObject.SetActive(true);g.transform.SetParent(post,true);}foreach(var t in post.Cast<Transform>().Where(t=>t.GetComponent<NPCController>()==null||!crew.Contains(t.GetComponent<NPCController>())).ToArray())t.SetParent(legacy,true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","LevelManager","Sound_Instance","Bar System Manager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray())if(r!=legacy&&r!=environment&&!keep.Contains(r.name)&&!Enumerable.Range(1,5).Any(i=>r.name.EndsWith("BodyHide - 0"+i))&&r.GetComponentInChildren<PlayerScript>(true)==null)r.SetParent(legacy,true);
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
    }

    // ---- The forest floor
    static float ToLine(Vector3 p,Vector3[] line){float best=1e9f;for(int i=1;i<line.Length;i++){var a=line[i-1];var d=line[i]-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);best=Mathf.Min(best,Vector3.Distance(p,a+d*t));}return best;}
    static bool InCamp(Vector3 p,float more){foreach(var (c,rx,rz) in new[]{(new Vector3(42,0,65),20f,12.5f),(PacksAt,17f,12f),(PitAt,20f,13.5f),(new Vector3(106,0,77),6f,5f),(Car,6f,6f)}){float x=(p.x-c.x)/(rx+more),z=(p.z-c.z)/(rz+more);if(x*x+z*z<1)return true;}return false;}
    static bool Clear(Vector3 p,float trail,float camp)=>!InCamp(p,camp)&&Trails.All(l=>ToLine(p,l)>trail)&&Tracks.All(l=>ToLine(p,l)>trail+1.6f)&&HideAt.Select((h,i)=>ToLine(p,new[]{h,HideLook[i]})).All(d=>d>trail);
    static void Ground()
    {
        var floor=Group("Ground / forest",solid).gameObject;floor.transform.position=new Vector3(83,-.5f,44);floor.AddComponent<BoxCollider>().size=new Vector3(206,1,100);
        foreach(var (c,s) in new[]{(new Vector3(83,2,-5.6f),new Vector3(206,4,1)),(new Vector3(83,2,93),new Vector3(206,4,1)),(new Vector3(-18,2,44),new Vector3(1,4,100)),(new Vector3(183,2,44),new Vector3(1,4,100))}){var g=Group("Edge of the forest",walls);g.position=c;g.gameObject.AddComponent<BoxCollider>().size=s;}
        var root=Group("Ground picture",dressing);Box("Forest floor",root,new Vector3(83,-.06f,44),new Vector3(700,.1f,560),Material("Forest floor",new Color(.27f,.225f,.225f)));
        var sets=new Dictionary<string,(List<Vector3> v,List<int> t)>();foreach(var n in new[]{"Moss","Earth","Path","Track","Rut","Clearing"})sets[n]=(new List<Vector3>(),new List<int>());
        void Blob(string set,float x,float z,float rx,float rz,float y,float rough,float turn=0){var m=sets[set];int k=m.v.Count,n=18;var q=Quaternion.Euler(0,turn,0);m.v.Add(new Vector3(x,y,z));float phase=R(0,9);for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n,w=1+rough*(Mathf.Sin(a*3+phase)*.6f+R(-.5f,.5f));m.v.Add(new Vector3(x,y,z)+q*new Vector3(Mathf.Sin(a)*rx*w,0,Mathf.Cos(a)*rz*w));m.t.AddRange(new[]{k,k+1+j,k+1+(j+1)%n});}}
        float lift=.03f;void Ribbon(string set,Vector3[] p,float width,float y,float shift=0,float rough=.3f){var m=sets[set];int k=m.v.Count;var pts=Smooth(p,2);for(int i=0;i<pts.Count;i++){var d=(pts[Mathf.Min(i+1,pts.Count-1)]-pts[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,d);var c=pts[i]+s*shift;c.y=y;m.v.Add(c-s*(width/2+R(-rough,rough)));m.v.Add(c+s*(width/2+R(-rough,rough)));if(i>0){int q=k+i*2;m.t.AddRange(new[]{q-2,q,q+1,q-2,q+1,q-1});}}}
        for(int i=0;i<230;i++)Blob(i%2==0?"Moss":"Earth",R(-120,290),R(-90,180),R(4,11),R(3,8),.004f+i*.00008f,.2f,R(0,180));
        Blob("Clearing",42,64.6f,21,13,.0262f,.08f);Blob("Clearing",74,24,18.5f,12.6f,.0264f,.08f);Blob("Clearing",136,40,21,14.5f,.0266f,.08f);Blob("Clearing",106,77,6,5,.0262f,.1f);Blob("Clearing",Car.x,Car.z,6,7,.0264f,.1f);
        foreach(var t in Tracks){lift+=.002f;Ribbon("Track",t,7,lift);}foreach(var t in Tracks)foreach(int s in new[]{-1,1})Ribbon("Rut",t,1.1f,.052f,s*1.7f,.12f);foreach(var t in Trails){lift+=.0012f;Ribbon("Path",t,4.4f,lift+.012f);}
        foreach(var (n,c) in new[]{("Moss",new Color(.16f,.30f,.20f)),("Earth",new Color(.30f,.235f,.235f)),("Clearing",new Color(.43f,.39f,.24f)),("Track",new Color(.47f,.25f,.19f)),("Rut",new Color(.34f,.18f,.145f)),("Path",new Color(.52f,.37f,.31f))}){var g=MeshObject(n,root,SaveMesh("Whirlwind"+n,sets[n].v,new[]{sets[n].t},sets[n].v.Select(p=>new Vector2(p.x,p.z)/9).ToList()),Material(n,c));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        // Dry leaves: loose ones everywhere, and the loud drifts.
        var lv=new List<Vector3>();var lt=new[]{new List<int>(),new List<int>(),new List<int>()};void Leaf(Vector3 p,float s){int k=lv.Count;var q=Quaternion.Euler(R(-24,24),R(0,360),R(-24,24));foreach(var c in new[]{new Vector3(0,0,1),new Vector3(.55f,0,0),new Vector3(0,0,-1),new Vector3(-.55f,0,0)})lv.Add(p+q*c*s);int m=dice.Next(3);lt[m].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        for(int i=0;i<1500;i++)Leaf(new Vector3(R(-16,182),R(.08f,.13f),R(-4,92)),R(.16f,.3f));var drift=(v:new List<Vector3>(),t:new List<int>());foreach(var d in Leafy){int k=drift.v.Count;drift.v.Add(d+Vector3.up*.34f);for(int ring=0;ring<2;ring++)for(int j=0;j<14;j++){float a=j*Mathf.PI/7,r=(ring==0?1.7f:3.1f)*R(.88f,1.1f);drift.v.Add(d+new Vector3(Mathf.Sin(a)*r,ring==0?.22f:.05f,Mathf.Cos(a)*r));}for(int j=0;j<14;j++){int a=k+1+j,b=k+1+(j+1)%14;drift.t.AddRange(new[]{k,a,b,a,a+14,b+14,a,b+14,b});}for(int i=0;i<150;i++){float a=R(0,6.283f),r=3.3f*Mathf.Sqrt(R(0,1));Leaf(d+new Vector3(Mathf.Sin(a)*r,.1f+.3f*(1-r/3.4f)+R(0,.06f),Mathf.Cos(a)*r),R(.2f,.36f));}}
        MeshObject("Leaf drifts",root,SaveMesh("WhirlwindDrifts",drift.v,new[]{drift.t}),Material("Drift",Autumn?new Color(.62f,.28f,.10f):new Color(.44f,.29f,.17f)));
        MeshObject("Dry leaves",root,SaveMesh("WhirlwindLeaves",lv,lt),LeafMaterials).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static Material[] LeafMaterials=>new[]{Material("Leaf 1",Autumn?new Color(.95f,.55f,.14f):new Color(.80f,.66f,.38f),false,true),Material("Leaf 2",Autumn?new Color(.80f,.25f,.12f):new Color(.58f,.42f,.26f),false,true),Material("Leaf 3",Autumn?new Color(.95f,.74f,.25f):new Color(.42f,.28f,.20f),false,true)};
    static List<Vector3> Smooth(Vector3[] p,int times){var q=p.ToList();for(int k=0;k<times;k++){var next=new List<Vector3>{q[0]};for(int i=0;i+1<q.Count;i++){next.Add(Vector3.Lerp(q[i],q[i+1],.25f));next.Add(Vector3.Lerp(q[i],q[i+1],.75f));}next.Add(q[q.Count-1]);q=next;}return q;}

    // ---- Three clearings
    static Transform truck,packDetail,officerFocus;static Transform[] boxes,beds;static Vector3[] boxFrom,boxTo,bedTo;static GameObject headlights,fireSet,exitCar;
    static Material BoxCard=>Material("File box",new Color(.70f,.53f,.33f));
    static Transform FileBox(string name,Vector3 at,bool label){var g=Group(name,world);g.position=at;foreach(var (c,s,m) in new[]{(new Vector3(0,.55f,0),new Vector3(1.5f,1.1f,1.2f),BoxCard),(new Vector3(0,1.14f,0),new Vector3(1.6f,.2f,1.3f),Material("File box lid",new Color(.80f,.63f,.41f)))})Box("Part",g,c,s,m).isStatic=false;
        if(label)foreach(var (o,yaw) in new[]{(new Vector3(0,.58f,-.63f),0f),(new Vector3(-.78f,.58f,0),90f)}){var plate=Box("Label",g,o,yaw==0?new Vector3(1.3f,.7f,.03f):new Vector3(.03f,.7f,1.05f),Material("Label",new Color(.93f,.91f,.82f)));plate.isStatic=false;Words("D-17",g,at+o*1.04f+(yaw==0?Vector3.back:Vector3.left)*.03f,Quaternion.Euler(0,yaw,0),new Vector2(1.4f,.6f),5.6f,new Color(.55f,.08f,.06f));}g.localScale=Vector3.one*.82f;return g;}
    static void Camps()
    {
        // 1 / Records camp: two long tents, the file boxes and the truck.
        Tent("Records tent",new Vector3(34.6f,0,73.4f),17,9,6.2f);Tent("Stores tent",new Vector3(50.4f,0,73.8f),13,8,5.2f);
        P("Military/SM_Prop_Table_01",36.6f,66.6f,90,1.9f);foreach(var (x,z,y) in new[]{(59.4f,69f,24f),(27.8f,57.4f,8f),(56.4f,59.4f,96f)})P("Military/SM_Prop_Crate_Stack_01",x,z,y,1.5f);foreach(var (x,z) in new[]{(31.6f,67.4f),(33f,67.2f),(44.6f,68f)})FileBox("Spare box",new Vector3(x,0,z),false).rotation=Quaternion.Euler(0,R(-20,20),0);
        truck=Group("The truck",world);truck.position=Road[0];var body=Prop("Military/SM_Veh_Truck_01",truck,Road[0],0,1.7f,false);var tb=Bounds(body);body.transform.position+=new Vector3(Road[0].x-tb.center.x,0,Road[0].z-tb.center.z);tb=Bounds(body);var tray=Prop("Military/SM_Veh_Truck_01_Tray",truck,Vector3.zero,0,1.7f,false);tray.transform.position=body.transform.position;File.WriteAllText(Evidence+"/truck.txt",tb.ToString()+"\n"+string.Join("\n",truck.GetComponentsInChildren<Renderer>().Select(r=>r.name+" "+r.bounds)));
        foreach(var q in truck.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;var tc=truck.gameObject.AddComponent<BoxCollider>();tc.center=Vector3.up*2;tc.size=new Vector3(tb.size.x*.9f,4,tb.size.z);var block=truck.gameObject.AddComponent<NavMeshObstacle>();block.shape=NavMeshObstacleShape.Box;block.center=Vector3.up*2;block.size=new Vector3(tb.size.x*.95f,4,tb.size.z*.9f);block.carving=true;block.carveOnlyStationary=true;block.carvingTimeToStationary=.4f;var trb=truck.gameObject.AddComponent<Rigidbody>();trb.isKinematic=true;
        headlights=Group("Headlights",truck).gameObject;foreach(int s in new[]{-1,1}){var h=Box("Headlight",headlights.transform,new Vector3(s*1.25f,1.75f,tb.size.z/2-.1f),new Vector3(.42f,.36f,.2f),Glow("Headlight",new Color(1,.86f,.55f),3));h.isStatic=false;}var cone=Lamp("Headlight cone",Vector3.zero,new Color(1,.82f,.55f),260,26,true,62);cone.transform.SetParent(headlights.transform,false);cone.transform.localPosition=new Vector3(0,2.2f,tb.size.z/2+.2f);cone.transform.localRotation=Quaternion.Euler(12,0,0);
        boxFrom=L(37,59,38.8f,58.6f,38.6f,59.8f,36.4f,60.8f,38.4f,57.8f,36,57.2f);boxes=boxFrom.Select((p,i)=>FileBox("File box "+(i+1),p,i==5)).ToArray();boxTo=Enumerable.Range(0,6).Select(i=>new Vector3((i%3-1)*1.35f,BedHigh,-tb.size.z/2+(i<3?4.4f:2.95f))).ToArray();truck.rotation=Quaternion.LookRotation(Road[1]-Road[0]);
        // 2 / Six field packs on a white sheet, a parked truck and a stores tent.
        Box("Sheet",dressing,new Vector3(74.6f,.045f,23.4f),new Vector3(18.4f,.05f,3.2f),Material("Sheet",new Color(.72f,.70f,.62f)));for(int i=0;i<6;i++){float x=67+i*3f;Pack(new Vector3(x,.07f,23.4f),i==5);}
        Tent("Packs tent",new Vector3(85,0,34.4f),7,7,5,90);P("Military/SM_Veh_Truck_01",71.6f,32.4f,82,1.7f).name="Parked truck";P("Military/SM_Prop_Table_01",65.4f,28.6f,20,1.9f);foreach(var (x,z,y) in new[]{(62f,17.6f,30f),(85.4f,16.4f,75f),(63.4f,31f,10f)})P("Military/SM_Prop_Crate_Stack_01",x,z,y,1.4f);
        // 3 / The burn pit.
        var ring=Group("Ring of stones",solid);ring.position=FireAt;ring.gameObject.AddComponent<BoxCollider>().size=new Vector3(6,3,6);for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Stone(FireAt+new Vector3(Mathf.Sin(a)*2.9f,0,Mathf.Cos(a)*2.9f),R(1.3f,1.8f),false,new Color(.52f,.44f,.38f));}
        fireSet=Group("Fire",world).gameObject;for(int i=0;i<6;i++){float a=i*60+R(-9,9);var log=Box("Burning log",dressing,FireAt+Quaternion.Euler(0,a,0)*new Vector3(0,.5f,.8f),new Vector3(.38f,.38f,2.4f),Material("Charred",new Color(.12f,.08f,.07f)),false,a);log.transform.localRotation=Quaternion.Euler(24,a,0);}Box("Embers",dressing,FireAt+Vector3.up*.16f,new Vector3(3.6f,.2f,3.6f),Glow("Embers",new Color(1,.27f,.06f),2.2f),false,20);
        var fx=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonMilitary/Prefabs/FX/FX_Fire_Small_01.prefab");Require(fx!=null,"Fire effect");foreach(var (o,s) in new[]{(new Vector3(0,.3f,0),2.6f),(new Vector3(.9f,.3f,-.7f),1.9f),(new Vector3(-.9f,.3f,.6f),1.9f)}){var g=(GameObject)PrefabUtility.InstantiatePrefab(fx,fireSet.transform);g.transform.position=FireAt+o;g.transform.localScale=Vector3.one*s;foreach(var l in g.GetComponentsInChildren<Light>())l.enabled=false;}
        bedTo=new[]{FireAt+new Vector3(.2f,.7f,-.4f)}.Concat(Enumerable.Range(0,5).Select(i=>new Vector3(129.4f+i*2.5f,.03f,33.4f+(i%2)*.5f))).ToArray();beds=bedTo.Select((p,i)=>FoldedBed(p,i)).ToArray();foreach(var (x,z,y) in new[]{(122.6f,49f,15f),(150,33.4f,40f),(143.4f,30f,8f),(148.8f,45.4f,80f)})P("Military/SM_Prop_Crate_Stack_01",x,z,y,1.4f);
        // The look-out in the north, with the logbook.
        var net=P("Military/SM_Bld_CamoNet_Tent_02",106,79.4f,0,1.6f,false);net.name="Look-out net";Veil(net);var desk=P("Military/SM_Prop_Table_01",106,78,0,1.8f);desk.name="Look-out table";var top=Bounds(desk).max.y;Box("Logbook",dressing,new Vector3(105.8f,top+.07f,77.9f),new Vector3(.9f,.12f,.65f),Material("Logbook",new Color(.55f,.13f,.10f)),false,12);On("Military/SM_Item_Binoculars_01",desk,new Vector2(.9f,.1f),20,1.8f);
        // The road gate, open, and the fallen tree dragged to the roadside.
        foreach(var p in new[]{new Vector3(99.4f,0,42.6f),new Vector3(106.4f,0,49.4f)})Box("Gate post",solid,p+Vector3.up*1.4f,new Vector3(.5f,2.8f,.5f),Material("Gate post",new Color(.55f,.18f,.12f)),true);var bar=Box("Gate bar, raised",dressing,new Vector3(106.4f,4.6f,49.4f),new Vector3(.28f,6.6f,.28f),Material("Gate bar",new Color(.80f,.78f,.72f)));bar.transform.rotation=Quaternion.Euler(0,0,-16);
        LogAcross(new Vector3(94.8f,0,62.4f),9,-34,1.5f);Stone(new Vector3(99.6f,0,58.8f),3,true,Rocky);
        exitCar=P("Military/SM_Veh_SUV_01",Car.x+3.4f,Car.z,8,1.55f);exitCar.name="Ahmed's car";
    }
    const float BedHigh=2.05f;
    static readonly Color Rocky=new Color(.36f,.41f,.44f);
    static Material Glow(string name,Color c,float k){var m=Material(name,c,true);m.SetColor("_BaseColor",c*k);return m;}
    // A long canvas tent: arched, on a low wooden sill, with a warm light under the ridge.
    static void Tent(string name,Vector3 at,float length,float depth,float high,float yaw=0)
    {
        var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>()};int ribs=Mathf.RoundToInt(length/2.4f),arc=8;Vector3 Pt(int i,int j){float a=Mathf.PI*j/arc;float sag=i%2==0?1:.965f;return new Vector3(-length/2+length*i/ribs,.4f+Mathf.Pow(Mathf.Max(0,Mathf.Sin(a)),.72f)*(high-.4f)*sag,-Mathf.Cos(a)*depth/2*sag);}
        void Tri(int s,Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);t[s].AddRange(new[]{k,k+1,k+2});}for(int i=0;i<ribs;i++)for(int j=0;j<arc;j++){Tri(0,Pt(i,j),Pt(i,j+1),Pt(i+1,j+1));Tri(0,Pt(i,j),Pt(i+1,j+1),Pt(i+1,j));}foreach(int e in new[]{0,ribs})for(int j=0;j<arc;j++){var mid=new Vector3(Pt(e,0).x,.4f,0);if(e==0)Tri(1,mid,Pt(e,j+1),Pt(e,j));else Tri(1,mid,Pt(e,j),Pt(e,j+1));}
        var root=Group(name,solid);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));var g=MeshObject("Canvas",root,SaveMesh("Whirlwind "+name,v,t,FaceUv(v,t,5)),Material("Canvas",new Color(.50f,.48f,.41f),false,true),Material("Canvas end",new Color(.40f,.38f,.33f),false,true));var sill=Box("Sill",root,new Vector3(0,.2f,0),new Vector3(length+.4f,.4f,depth+.3f),Material("Sill",new Color(.36f,.27f,.20f)));
        var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*high/2;c.size=new Vector3(length,high,depth);Occlude(root,new Bounds(Vector3.up*high/2,new Vector3(length,high,depth)),new[]{g.GetComponent<Renderer>()},Low(root,Material("Cut canvas",new Color(.42f,.40f,.34f)),(Vector3.up*.5f,new Vector3(length,.5f,depth))));
    }
    static void Pack(Vector3 at,bool empty)
    {
        var g=Group(empty?"Sixth pack, empty":"Field pack",dressing);g.position=at;var cloth=Material("Pack cloth",new Color(.33f,.38f,.22f));var dark=Material("Pack straps",new Color(.20f,.19f,.14f));
        if(!empty){Box("Body",g,new Vector3(0,.75f,0),new Vector3(1.35f,1.5f,.9f),cloth);Box("Flap",g,new Vector3(0,1.5f,-.04f),new Vector3(1.45f,.24f,1.05f),Material("Pack flap",new Color(.40f,.45f,.27f)));Box("Pocket",g,new Vector3(0,.55f,-.55f),new Vector3(.95f,.75f,.28f),cloth);Box("Roll",g,new Vector3(0,1.78f,0),new Vector3(1.6f,.36f,.4f),Material("Pack roll",new Color(.56f,.50f,.36f)));foreach(int s in new[]{-1,1})Box("Strap",g,new Vector3(s*.38f,.8f,-.7f),new Vector3(.12f,1.4f,.05f),dark);}
        else{var flat=Box("Fallen body",g,new Vector3(0,.2f,0),new Vector3(1.45f,.36f,1.5f),cloth);flat.transform.localRotation=Quaternion.Euler(0,14,4);var flap=Box("Open flap",g,new Vector3(.2f,.22f,-1.05f),new Vector3(1.3f,.08f,.8f),Material("Pack flap",new Color(.40f,.45f,.27f)));flap.transform.localRotation=Quaternion.Euler(8,14,0);Box("Dark inside",g,new Vector3(.1f,.35f,-.5f),new Vector3(1,.12f,.5f),dark,false,14);packDetail=Group("Look here",g);packDetail.localPosition=Vector3.up*.4f;}
    }
    static Transform FoldedBed(Vector3 at,int i)
    {
        var g=Group("Folded bed "+(i+1),world);g.position=at;var steel=Material("Bed frame",new Color(.62f,.64f,.64f));var cloth=Material("Bed cloth",i==0?new Color(.20f,.14f,.10f):new Color(.46f,.50f,.38f));foreach(int s in new[]{-1,1})Box("Leaf",g,new Vector3(0,.95f,s*.2f),new Vector3(1.9f,1.5f,.22f),cloth);foreach(int s in new[]{-1,1})foreach(int d in new[]{-1,1}){Box("Post",g,new Vector3(s*1.02f,.95f,d*.22f),new Vector3(.12f,1.9f,.12f),steel);}foreach(float y in new[]{.14f,1.84f})foreach(int d in new[]{-1,1})Box("Rail",g,new Vector3(0,y,d*.22f),new Vector3(2.1f,.12f,.12f),steel);
        g.rotation=i==0?Quaternion.Euler(28,40,18):Quaternion.Euler(0,(i%3-1)*7,0);foreach(var q in g.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;g.localScale=Vector3.one*.8f;return g;
    }
    static Transform LogAcross(Vector3 at,float length,float yaw,float thick,bool collide=true)
    {
        var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>()};int n=7;Vector3 P0(int j,float x){float a=j*2*Mathf.PI/n;return new Vector3(x,thick/2+Mathf.Cos(a)*thick/2,Mathf.Sin(a)*thick/2);}void Tri(int s,Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);t[s].AddRange(new[]{k,k+1,k+2});}
        for(int j=0;j<n;j++){Vector3 a=P0(j,-length/2),b=P0(j+1,-length/2),c=P0(j,length/2),d=P0(j+1,length/2);Tri(0,a,c,d);Tri(0,a,d,b);Tri(1,new Vector3(-length/2,thick/2,0),a,b);Tri(1,new Vector3(length/2,thick/2,0),d,c);}
        var root=Group("Fallen log",solid);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));MeshObject("Log",root,SaveMesh("WhirlwindLog"+length+"x"+thick,v,t,FaceUv(v,t,3)),Material("Bark",new Color(.30f,.20f,.16f),false,true),Material("Cut wood",new Color(.62f,.47f,.31f),false,true));if(collide){var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*thick/2;c.size=new Vector3(length,thick,thick);}return root;
    }
    static GameObject Stone(Vector3 at,float s,bool collide,Color color)
    {
        var g=Prop(Pick("Military/SM_Env_Rock_03","Military/SM_Env_Rock_05","Military/SM_Env_Rock_06"),collide?solid:dressing,at,dice.Next(360),1,false);var b=Bounds(g);float k=s/Mathf.Max(b.size.x,b.size.z);g.transform.localScale=new Vector3(k,k*R(.8f,1.1f),k);b=Bounds(g);g.transform.position+=new Vector3(at.x-b.center.x,at.y-.1f*s-b.min.y,at.z-b.center.z);foreach(var q in g.GetComponentsInChildren<Renderer>())q.sharedMaterials=q.sharedMaterials.Select(_=>Material("Stone "+ColorUtility.ToHtmlStringRGB(color),color)).ToArray();if(collide){var box=g.AddComponent<BoxCollider>();b=Bounds(g);box.center=g.transform.InverseTransformPoint(b.center);box.size=Vector3.one*s*.72f/k;}return g;
    }

    // ---- Six hides: a log with bushes on it, high enough to hide a crouching man, low enough to look over.
    static readonly List<Renderer>[] covers=new List<Renderer>[6];
    static void Hides()
    {
        for(int i=0;i<6;i++){covers[i]=new List<Renderer>();var d=(HideLook[i]-HideAt[i]).normalized;float yaw=Quaternion.LookRotation(d).eulerAngles.y;var at=HideAt[i]+d*2.3f;var log=LogAcross(at,5.6f,yaw,1.5f);covers[i].AddRange(log.GetComponentsInChildren<Renderer>());
            var side=Vector3.Cross(Vector3.up,d);var block=Group("Hide cover",solid);block.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));var c=block.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*1.05f;c.size=new Vector3(5.4f,2.1f,1);
            for(int k=-2;k<=2;k++){var b=P("SM_Env_Bush_0"+(k%2==0?1:3),at.x+side.x*k*1.25f+d.x*.5f,at.z+side.z*k*1.25f+d.z*.5f,dice.Next(360),1,false);var s=Bounds(b);b.transform.localScale*=2.1f/Mathf.Max(.2f,s.size.y);covers[i].AddRange(b.GetComponentsInChildren<Renderer>());}}
    }

    // ---- Trees: bare trunks, faceted crowns. Beside the footpaths the crowns start above the game camera.
    static readonly Color[] Crowns=Autumn?new[]{new Color(.72f,.22f,.13f),new Color(.86f,.45f,.13f),new Color(.88f,.66f,.20f),new Color(.36f,.42f,.20f)}:new[]{new Color(.17f,.36f,.13f),new Color(.24f,.44f,.15f),new Color(.12f,.30f,.17f),new Color(.31f,.47f,.17f)};
    static Vector3[] ball;static int[] ballFaces;
    static void Sphere()
    {
        float g=(1+Mathf.Sqrt(5))/2;var v=new List<Vector3>();foreach(var (x,y,z) in new[]{(-1f,g,0f),(1,g,0),(-1,-g,0),(1,-g,0),(0,-1,g),(0,1,g),(0,-1,-g),(0,1,-g),(g,0,-1),(g,0,1),(-g,0,-1),(-g,0,1)})v.Add(new Vector3(x,y,z).normalized);var f=new[]{0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        var o=new List<int>();var known=new Dictionary<(int,int),int>();int Mid(int a,int b){var k=(Mathf.Min(a,b),Mathf.Max(a,b));if(known.TryGetValue(k,out int m))return m;v.Add(((v[a]+v[b])/2).normalized);return known[k]=v.Count-1;}for(int i=0;i<60;i+=3){int a=f[i],b=f[i+1],c=f[i+2],d=Mid(a,b),e=Mid(b,c),h=Mid(c,a);o.AddRange(new[]{a,d,h,b,e,d,c,h,e,d,e,h});}ball=v.ToArray();ballFaces=o.ToArray();
    }
    sealed class Wood{public List<Vector3> v=new List<Vector3>();public List<int>[] t={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};}
    static void Crown(Wood m,Vector3 at,float r,int tone){var turn=Quaternion.Euler(0,R(0,360),0);var p=ball.Select(q=>at+turn*Vector3.Scale(q*R(.80f,1.12f),new Vector3(r,r*.78f,r))).ToArray();for(int i=0;i<ballFaces.Length;i+=3){int k=m.v.Count;for(int j=0;j<3;j++)m.v.Add(p[ballFaces[i+j]]);m.t[tone].AddRange(new[]{k,k+1,k+2});}}
    static void Trunk(Wood m,Vector3 a,Vector3 b,float ra,float rb,int tone){const int n=5;var d=(b-a).normalized;var x=Vector3.Cross(d,Vector3.forward).normalized;var z=Vector3.Cross(x,d);float turn=R(0,1);Vector3 Q(Vector3 c,float r,int j){float w=(j+turn)*2*Mathf.PI/n;return c+(x*Mathf.Cos(w)+z*Mathf.Sin(w))*r;}for(int j=0;j<n;j++){Vector3 p=Q(a,ra,j),q=Q(a,ra,j+1),s=Q(b,rb,j),u=Q(b,rb,j+1);foreach(var (c0,c1,c2) in new[]{(p,s,u),(p,u,q)}){int k=m.v.Count;m.v.Add(c0);m.v.Add(c1);m.v.Add(c2);var face=Vector3.Cross(c1-c0,c2-c0);bool ok=Vector3.Dot(face,(c0+c1+c2)/3-(a+b)/2-d*Vector3.Dot((c0+c1+c2)/3-(a+b)/2,d))>0;m.t[tone].AddRange(ok?new[]{k,k+1,k+2}:new[]{k,k+2,k+1});}}}
    // Returns the top of the crown. Fan palms are part of the green forest only.
    static void Tree(Wood wood,Wood leaf,Vector3 p,float high,float size)
    {
        var lean=new Vector3(R(-.10f,.10f),1,R(-.10f,.10f))*high;int bark=4+dice.Next(2);var knee=p+lean*.45f+new Vector3(R(-.4f,.4f),0,R(-.4f,.4f));Trunk(wood,p-Vector3.up*.2f,knee,.44f*R(.8f,1.2f),.31f,bark);Trunk(wood,knee,p+lean,.31f,.18f,bark);int tone=dice.Next(4);
        if(!Autumn&&dice.Next(5)==0){for(int i=0;i<9;i++){float a=i*40+R(-9,9);var q=Quaternion.Euler(0,a,0);var top=p+lean;Vector3 m1=top+q*new Vector3(0,.9f,size*.55f),m2=top+q*new Vector3(0,-.5f,size*1.15f),s=q*Vector3.right*.75f;foreach(var tri in new[]{(top,m1-s,m1+s),(m1-s,m2,m1+s)}){foreach(bool back in new[]{false,true}){int k=leaf.v.Count;leaf.v.Add(tri.Item1);leaf.v.Add(back?tri.Item3:tri.Item2);leaf.v.Add(back?tri.Item2:tri.Item3);leaf.t[tone].AddRange(new[]{k,k+1,k+2});}}}return;}
        Crown(leaf,p+lean+Vector3.up*size*.25f,size,tone);if(dice.Next(2)==0)Crown(leaf,p+lean+new Vector3(R(-1,1)*size*.6f,-size*.15f,R(-1,1)*size*.6f),size*.62f,tone);
    }
    static Material[] Woods=>Crowns.Select((c,i)=>Material((Autumn?"Autumn crown ":"Green crown ")+(i+1),c)).Concat(new[]{Material("Trunk 1",new Color(.47f,.34f,.29f)),Material("Trunk 2",new Color(.37f,.28f,.27f))}).ToArray();
    static GameObject Plant(string name,Transform parent,Wood m){var used=Enumerable.Range(0,6).Where(i=>m.t[i].Count>0).ToArray();var all=Woods;return MeshObject(name,parent,SaveMesh(name,m.v,used.Select(i=>m.t[i]).ToArray(),FaceUv(m.v,m.t,4)),used.Select(i=>all[i]).ToArray());}
    static readonly List<Vector3> treeFeet=new List<Vector3>();
    static void Trees()
    {
        treeFeet.Clear();Sphere();var root=Group("Trees",dressing);var stand=new List<Vector3>();var ways=Trails.Concat(Tracks.Take(1)).SelectMany(l=>Smooth(l,2)).Concat(new[]{RecordsAt,PacksAt,PitAt,LogAt,Car,new Vector3(33,0,58),new Vector3(125,0,34),new Vector3(65,0,20)}).ToArray();
        // Would its crown come between the camera, which stands 14 west and 17 up, and somebody walking here?
        bool Beside(Vector3 p)=>ways.Any(w=>w.x-p.x>-5&&w.x-p.x<24&&Mathf.Abs(w.z-p.z)<9+(w.x-p.x)*.35f);
        var chunks=new Dictionary<(int,int),(Wood a,Wood b)>();int near=0,far=0;for(int i=0;i<9000&&stand.Count<620;i++){var p=new Vector3(R(-75,250),0,R(-62,150));bool inside=p.x>-17&&p.x<182&&p.z>-5&&p.z<92;if(!Clear(p,2.7f,1.6f)||Leafy.Any(d=>Vector3.Distance(d,p)<3.6f)||HidingPlaces.Any(h=>Vector3.Distance(h.at,p)<4))continue;if(Rails.Any(l=>ToLine(p,l)<8))continue;if(ways.Any(w=>w.x-p.x>7&&w.x-p.x<21&&Mathf.Abs(w.z-p.z)<2.3f))continue;float gap=inside?7.4f:6.2f;if(stand.Any(q=>(q-p).sqrMagnitude<gap*gap))continue;if(ToLine(p,L(127.4f,22,120.6f,38.4f))<2)continue;stand.Add(p);treeFeet.Add(p);
            bool tall=Beside(p);var key=(Mathf.FloorToInt(p.x/46),Mathf.FloorToInt(p.z/46));if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new Wood(),new Wood());Tree(c.a,c.b,p,tall?R(23,27):R(9,14.5f),tall?R(3.6f,4.6f):R(3.2f,5));if(inside){near++;var t=Group("Tree trunk",solid);t.position=p;var b=t.gameObject.AddComponent<BoxCollider>();b.center=Vector3.up*3;b.size=new Vector3(.95f,6,.95f);}else far++;}
        foreach(var c in chunks){string n=(c.Key.Item1+3)+"-"+(c.Key.Item2+3);Plant("Whirlwind trunks "+n,root,c.Value.a);Plant("Whirlwind crowns "+n,root,c.Value.b);}File.WriteAllText(Evidence+"/trees.txt","inside "+near+" outside "+far+" chunks "+chunks.Count);
    }
    static void Undergrowth()
    {
        for(int i=0;i<62;i++){float a=i/62f;bool top=i%2==0;var p=new Vector3(Mathf.Lerp(-20,186,a)+R(-2,2),0,top?R(90,95):R(-8,-4));if(Tracks.Any(t=>ToLine(p,t)<5))continue;Stone(p,R(3,6),false,Rocky);}for(int i=0;i<16;i++){var p=new Vector3(i%2==0?R(-21,-18):R(183,187),0,i*6.2f-4);if(Tracks.Any(t=>ToLine(p,t)<5)||Trails.Any(t=>ToLine(p,t)<4))continue;Stone(p,R(3,5.5f),false,Rocky);}
        int n=0;for(int i=0;i<900&&n<170;i++){var p=new Vector3(R(-24,190),0,R(-9,96));if(!Clear(p,2.6f,.4f)||HidingPlaces.Any(h=>Vector3.Distance(h.at,p)<3))continue;n++;int k=n%8;if(k<3){var g=P("Military/SM_Env_Fern_0"+(1+n%2),p.x,p.z,dice.Next(360),R(1.4f,2.2f),false);}else if(k<5)P("Military/SM_Env_Plant_01",p.x,p.z,dice.Next(360),R(1.2f,1.9f),false);else if(k==5)Stone(p,R(1.2f,2.4f),false,Rocky);else if(k==6)P("SM_Env_Bush_0"+Pick(1,3),p.x,p.z,dice.Next(360),R(1.1f,1.7f),false);else P("Military/SM_Generic_TreeStump_01",p.x,p.z,dice.Next(360),R(1.2f,1.7f),false);}
        foreach(var (x,z,y) in new[]{(24f,62f,70f),(70f,14.2f,12f),(150.6f,38f,80f)})LogAcross(new Vector3(x,0,z),5,y,1.1f);
        // Nothing grows where he walks away from the car.
        foreach(var g in dressing.Cast<Transform>().ToArray())if(new[]{"Fern","Plant","Bush","Stump"}.Any(g.name.Contains)&&ToLine(Bounds(g.gameObject).center,L(173,34.4f,161,37.6f))<2.4f)Object.DestroyImmediate(g.gameObject);
    }
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(28,0,51.8f),new Vector3(0,0,-2.8f),0),(new Vector3(63,0,38.2f),new Vector3(0,0,2.8f),0),(new Vector3(84,0,10.4f),new Vector3(0,0,-2.8f),0),(new Vector3(121,0,24),new Vector3(0,0,-2.8f),0),(new Vector3(148,0,51.8f),new Vector3(0,0,2.8f),0)};
    static void Hiding()
    {
        for(int i=0;i<5;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.Euler(0,HidingPlaces[i].yaw,0));crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }

    // ---- Moonlight everywhere; warm light only where people are.
    static GameObject P(string name,float x,float z,float yaw=0,float scale=F,bool collide=true)
    {
        // Centred on its own bounds, because several of these models have a pivot at one end.
        var g=Prop(name,collide?solid:dressing,Vector3.zero,0,scale,collide);var b=Bounds(g);var turn=Quaternion.Euler(0,yaw,0);var o=g.transform.position-new Vector3(b.center.x,0,b.center.z);g.transform.SetPositionAndRotation(new Vector3(x,0,z)+turn*o,turn*g.transform.rotation);
        if(name.Contains("Satelite_Dish")){var c=g.GetComponent<BoxCollider>();c.size=new Vector3(c.size.x*.5f,c.size.y,c.size.z);b.size=new Vector3(b.size.x*.5f,b.size.y,b.size.z);}if(collide&&b.size.y>3.4f){bool thin=name.Contains("LightPole");var root=Group("Camera volume / "+name,world);root.SetPositionAndRotation(new Vector3(x,0,z),turn);if(!thin)Occlude(root,new Bounds(new Vector3(0,b.size.y/2,0),b.size),g.GetComponentsInChildren<Renderer>(),Low(root,Material("Cut prop",new Color(.36f,.31f,.29f)),(new Vector3(0,.35f,0),new Vector3(b.size.x,.7f,b.size.z))));}
        if(name.Contains("LightPole")){var c=g.GetComponent<BoxCollider>();c.size=new Vector3(.6f,c.size.y,.6f);c.center=g.transform.InverseTransformPoint(new Vector3(x,c.size.y/2,z));}
        return g;
    }
    static GameObject On(string name,GameObject under,Vector2 offset,float yaw=0,float scale=F){var b=Bounds(under);return Prop(name,dressing,new Vector3(b.center.x+offset.x,b.max.y+.005f,b.center.z+offset.y),yaw,scale,false);}
    static void Veil(GameObject g){var b=Bounds(g);var root=Group("Camera volume / "+g.name,world);root.position=new Vector3(b.center.x,0,b.center.z);Occlude(root,new Bounds(Vector3.up*b.size.y/2,b.size),g.GetComponentsInChildren<Renderer>(),null);}
    static readonly System.Random dice=new System.Random(41);static float R(float a,float b)=>Mathf.Lerp(a,b,(float)dice.NextDouble());static T Pick<T>(params T[] a)=>a[dice.Next(a.Length)];
    static Light Lamp(string name,Vector3 at,Color color,float intensity,float range,bool spot=false,float angle=110)
    {
        var l=Group(name,world).gameObject.AddComponent<Light>();l.transform.position=at;l.type=spot?LightType.Spot:LightType.Point;if(spot){l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=angle;l.innerSpotAngle=angle*.35f;}l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;
    }
    static void Bulb(Vector3 at,float power,float range){Box("Lamp pole",dressing,new Vector3(at.x,at.y/2,at.z),new Vector3(.16f,at.y,.16f),Material("Lamp pole",new Color(.25f,.20f,.18f)));Box("Lamp",dressing,at,new Vector3(.5f,.35f,.5f),Glow("Lamp",new Color(1,.80f,.46f),3));Lamp("Camp lamp",at-Vector3.up*.5f,new Color(1,.66f,.32f),power,range);}
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var moon=Group("Moonlight",world).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.transform.rotation=Quaternion.Euler(52,-34,0);moon.color=new Color(.62f,.74f,1);moon.intensity=1.9f;moon.shadows=LightShadows.Soft;moon.shadowStrength=.6f;RenderSettings.sun=moon;
        Bulb(new Vector3(38,6.2f,67.4f),150,22);Bulb(new Vector3(53.6f,5.8f,68),90,18);Bulb(new Vector3(78,5.4f,29.6f),120,20);Lamp("Fire glow",FireAt+Vector3.up*3.2f,new Color(1,.45f,.16f),190,25).transform.SetParent(fireSet.transform,true);foreach(var l in world.GetComponentsInChildren<Light>(true).Where(l=>l!=moon))l.shadows=LightShadows.None;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.0085f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Night sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Night sky.mat");}sky.SetColor("_Zenith",new Color(.02f,.035f,.09f));sky.SetColor("_Shade",new Color(.04f,.06f,.13f));sky.SetColor("_Lit",new Color(.10f,.14f,.25f));sky.SetColor("_Glow",new Color(.12f,.17f,.30f));sky.SetFloat("_Cover",.3f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.34f,.42f,.62f);RenderSettings.ambientEquatorColor=new Color(.26f,.30f,.44f);RenderSettings.ambientGroundColor=new Color(.15f,.15f,.20f);
        string path=Folder+"/Whirlwind grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Campaign grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(Color.white);c.postExposure.Override(.35f);c.saturation.Override(6);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(0);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.gameObject.layer=0;volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;
        foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=RenderSettings.fogColor;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }

    static void Bake()
    {
        Physics.SyncTransforms();var surface=environment.GetComponent<NavMeshSurface>();surface.RemoveData();surface.enabled=true;foreach(var s in environment.GetComponents<NavMeshSurface>().Where(s=>s!=surface))s.enabled=false;
        foreach(var t in solid.Cast<Transform>().Concat(walls.Cast<Transform>()).Where(t=>!t.name.StartsWith("Ground /"))){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.17f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Silent Whirlwind NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/VocalNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var v=NavMesh.CalculateTriangulation().vertices;File.WriteAllText(Evidence+"/navigation.txt","vertices "+v.Length+" y "+v.Min(p=>p.y)+".."+v.Max(p=>p.y)+"\n");
        foreach(var (n,p) in Checks.Concat(HidingPlaces.Select((h,i)=>("body "+(i+1),h.at+h.step)))){string at;try{at=Floor(p).ToString("F2");}catch(Exception e){at="NONE "+e.Message;}File.AppendAllText(Evidence+"/navigation.txt",n+" "+p.ToString("F1")+" → "+at+"\n");}
    }
    static Vector3 Floor(Vector3 p)
    {
        Require(NavMesh.SamplePosition(Start,out var start,2.5f,NavMesh.AllAreas),"The start must stand on open ground");var path=new NavMeshPath();
        foreach(float r in new[]{0f,.6f,1.2f,2f})for(int i=0;i<(r==0?1:12);i++)foreach(float y in new[]{0f,1,2}){var c=new Vector3(p.x+Mathf.Cos(i*Mathf.PI/6)*r,y,p.z+Mathf.Sin(i*Mathf.PI/6)*r);if(NavMesh.SamplePosition(c,out var hit,.8f,NavMesh.AllAreas)&&(Application.isPlaying||NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete))return hit.position;}
        throw new InvalidOperationException("Missing connected ground at "+p);
    }


    // ---- Pictures
    static void CaptureFinal()
    {
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(40,62,-52),new Vector3(80,0,40),false,0,54);RenderSettings.fog=false;Capture("after-map",new Vector3(83,180,44),new Vector3(83,0,44),true,56);RenderSettings.fog=fog;CaptureLook();
    }
    static void CaptureLook()
    {
        foreach(var (n,p) in new[]{("start",Start),("records",HideAt[0]),("records-west",HideAt[1]),("packs",HideAt[2]),("packs-west",HideAt[3]),("follow",new Vector3(107.5f,0,26.8f)),("road-gate",new Vector3(103,0,40)),("pit",HideAt[4]),("pit-north",HideAt[5]),("camp",new Vector3(42,0,60)),("beds",new Vector3(134,0,36)),("logbook",LogAt),("car",Car)}){
            var eye=p+new Vector3(-14,17,0);var hidden=new List<MissionOccluders.Entry>();foreach(var e in occluders.Count>0?occluders:All<MissionOccluders>().SelectMany(o=>o.entries).ToList()){if(e.space==null)continue;if(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f)){hidden.Add(e);foreach(var r in e.shell)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}}
            Capture("look-"+n,eye,p+Vector3.up*1.4f,false,0,56);foreach(var e in hidden){foreach(var r in e.shell)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}}
        for(int i=0;i<6;i++){foreach(var r in covers[i]??new List<Renderer>())if(r!=null)r.enabled=false;var eye=HideAt[i]+Vector3.up*2.7f;Capture("lens-"+(i+1),eye,HideLook[i]+Vector3.up*1.2f,false,0,27);foreach(var r in covers[i]??new List<Renderer>())if(r!=null)r.enabled=true;}
    }
}
