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

// The relay station on the mesa. X runs east and Z north. Most places are given as a bearing (clockwise from north) and a distance from the tower.
public static partial class VocalReconstruction
{
    const float F=1.9f,High=4.4f,FenceHigh=4.6f,CW=5.6f,CH=5.5f,CL=14.4f,InnerR=22,OuterR=46,RimR=56.5f;
    const string Shared="Assets/CampaignRedesign/LarynxLabyrinth/";
    static readonly Vector3 Tower=new Vector3(80,0,48),Start=new Vector3(4,0,46.4f),EnterAt=new Vector3(38,0,47.6f),GapAt=At(205,45),RelayGateAt=At(72,24.4f),SwitchAt=At(328.6f,31.4f),ConsoleAt=new Vector3(82.7f,0,38.7f),RecorderAt=new Vector3(76.2f,0,34.6f),ServiceAt=At(234,InnerR),CableAt=new Vector3(97.2f,0,25.2f),SetAt=new Vector3(86.6f,0,17.8f),LightsAt=new Vector3(54,0,53.6f),NorthGateAt=At(354,OuterR),Car=new Vector3(75.4f,0,111);
    static readonly Rect RoomRect=new Rect(73.5f,32.4f,13,9);
    static Vector3 At(float bearing,float r)=>new Vector3(80+r*Mathf.Sin(bearing*Mathf.Deg2Rad),0,48+r*Mathf.Cos(bearing*Mathf.Deg2Rad));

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
        if(command=="build")Build();else if(command=="capture"){Open();CaptureFinal();}else if(command=="look"){Open();CaptureLook();}else RunMission(command);
    }
    static partial void RunMission(string command);
    static partial void Populate();
    const string BaseScene="Library/VocalRecovery/user-base.unity",BuiltHash="Library/VocalRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Vocal Cord scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform environment,legacy,walls;
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            legacy=Group(Legacy,null);environment=All<NavMeshSurface>().First(s=>s.name=="Environment").transform;PutOldLevelAway();
            world=Group(World,environment);world.position=Vector3.zero;walls=Group("Walls and gates",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            var log=new System.Text.StringBuilder();var watch=System.Diagnostics.Stopwatch.StartNew();foreach(var step in new Action[]{Mesa,Paths,Fences,Relay,Yards,Backup,Cables,Scatter,Hiding,Lighting,Bake,Populate,Save}){watch.Restart();step();log.AppendLine(step.Method.Name+" "+watch.Elapsed.TotalSeconds.ToString("F1"));}File.WriteAllText("Library/VocalRecovery/build-times.txt",log.ToString());File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureFinal();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static readonly List<NPCController> crew=new List<NPCController>();
    static Transform missionRoot;
    // The old level stays in the file, switched off. The player, the cameras, the menus and ten of its guards are kept.
    static void PutOldLevelAway()
    {
        foreach(var t in environment.Cast<Transform>().ToArray())t.SetParent(legacy,true);environment.SetPositionAndRotation(Vector3.zero,Quaternion.identity);environment.localScale=Vector3.one;
        var post=Named("Enemy");crew.Clear();int Number(string n)=>int.TryParse(new string(n.Where(char.IsDigit).ToArray()),out int k)?k:0;var all=All<NPCController>();Require(all.Length==24,"Twenty-four guards already in the scene, found "+all.Length);
        crew.AddRange(all.OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>Number(g.name)).Take(10));post.gameObject.SetActive(true);foreach(var g in crew){g.gameObject.SetActive(true);g.transform.SetParent(post,true);}foreach(var t in post.Cast<Transform>().Where(t=>t.GetComponent<NPCController>()==null||!crew.Contains(t.GetComponent<NPCController>())).ToArray())t.SetParent(legacy,true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Collectibles","LevelManager","Sound_Instance","Bar System Manager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray())if(r!=legacy&&r!=environment&&!keep.Contains(r.name)&&!Enumerable.Range(1,6).Any(i=>r.name.EndsWith("BodyHide - 0"+i)))r.SetParent(legacy,true);
        int k=0;var kit=Named("Collectibles");kit.gameObject.SetActive(true);foreach(var c in kit.Cast<Transform>().ToArray()){var at=new[]{At(283,24.6f),At(28,33.5f),At(141,24.2f)};if(k<3){c.gameObject.SetActive(true);c.position=at[k++]+Vector3.up*1.9f;}else c.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
    }

    // ---- The mesa: a round table of red rock with two necks, west and north. The canyon lies far below.
    static readonly Color Earth=new Color(.51f,.325f,.245f),Dust=new Color(.70f,.585f,.44f);
    static Material Red(string n,Color c)=>Material(n,c);
    // A block of rock from its top outline, clockwise seen from above. Flat shaded, three tones on the cliff.
    static void Rock(string name,IList<Vector2> top,float height,float depth,float spread,bool cap=true)
    {
        var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};int n=top.Count;var mid=Vector2.zero;foreach(var p in top)mid+=p/n;
        void Face(int tone,Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);t[tone].AddRange(new[]{k,k+1,k+2});}
        if(cap)for(int i=0;i<n;i++){var a=top[i];var b=top[(i+1)%n];Face(0,new Vector3(mid.x,height,mid.y),new Vector3(a.x,height,a.y),new Vector3(b.x,height,b.y));}
        var ring=top.Select(p=>new Vector3(p.x,height,p.y)).ToArray();foreach(var (down,push) in new[]{(.16f,.12f),(.42f,.30f),(1f,1f)}){var next=new Vector3[n];for(int i=0;i<n;i++){var side=top[(i+1)%n]-top[(i+n-1)%n];var o=new Vector2(-side.y,side.x).normalized;next[i]=new Vector3(top[i].x+o.x*(spread*push+R(-1.2f,1.2f)),height-depth*down+(down<1?R(-1.6f,1.6f):0),top[i].y+o.y*(spread*push+R(-1.2f,1.2f)));}
            for(int i=0;i<n;i++){int j=(i+1)%n,tone=1+dice.Next(3);Face(tone,ring[i],next[i],next[j]);Face(dice.Next(3)==0?1+dice.Next(3):tone,ring[i],next[j],ring[j]);}ring=next;}
        var g=MeshObject(name,Named("Rock picture"),SaveMesh("Vocal"+name.Replace(" ",""),v,t),Red("Mesa earth",Earth),Red("Cliff 1",new Color(.44f,.265f,.20f)),Red("Cliff 2",new Color(.385f,.225f,.175f)),Red("Cliff 3",new Color(.49f,.30f,.225f)));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Mesa()
    {
        var root=Group("Rock picture",dressing);var disc=new List<Vector2>();for(int i=0;i<44;i++){float b=i*360f/44,r=60.5f+3.2f*Mathf.Sin(b*.052f+1)+1.8f*Mathf.Sin(b*.12f)+R(-1.2f,1.2f);var p=At(b,r);disc.Add(new Vector2(p.x,p.z));}
        Rock("Mesa",disc,0,46,17);
        var west=new List<Vector2>();for(float x=-330;x<=30;x+=12)west.Add(new Vector2(x,57+2.2f*Mathf.Sin(x*.06f)+R(-1,1)));for(float x=30;x>=-330;x-=12)west.Add(new Vector2(x,40.4f+1.8f*Mathf.Sin(x*.05f+2)+R(-1,1)));Rock("West neck",west,-.005f,46,17);
        var north=new List<Vector2>();for(float z=98;z<=430;z+=12)north.Add(new Vector2(66.4f+1.6f*Mathf.Sin(z*.07f)+R(-1,1)+(z-98)*.02f,z));north.Reverse();for(float z=98;z<=430;z+=12)north.Add(new Vector2(84.8f+1.6f*Mathf.Sin(z*.06f)+R(-1,1)+(z-98)*.02f,z));north.Reverse();north.Reverse();Rock("North neck",Clockwise(north),-.005f,46,17);
        // Other mesas in the haze, and the canyon floor.
        int k=0;foreach(var (x,z,r,h) in new[]{(196f,96f,34f,-13f),(214,8,40,-19),(168,-58,30,-21),(92,-86,36,-16),(20,-62,32,-15),(-34,-20,24,-20),(-20,120,30,-11),(28,160,34,-7),(132,162,38,-9),(230,170,52,-4),(290,60,56,2),(270,-70,58,-6),(150,-150,60,-8),(20,-160,56,-4),(-100,-110,56,-2),(-120,150,50,3),(-30,250,60,8),(170,280,66,10),(330,190,60,12)}){var o=new List<Vector2>();int m=11+k%4;float turn=R(0,60);for(int i=0;i<m;i++){float a=(i*360f/m+turn+R(-9,9))*Mathf.Deg2Rad,q=r*R(.78f,1.12f);o.Add(new Vector2(x+Mathf.Sin(a)*q,z+Mathf.Cos(a)*q*.86f));}{float top=Vector2.Distance(new Vector2(x,z),new Vector2(80,48))<175?h-12:h;Rock("Far mesa "+k++,o,top,46+top,r*.32f);};}
        var bed=Box("Canyon floor",root,new Vector3(80,-46.5f,48),new Vector3(1500,1,1500),Red("Canyon floor",new Color(.36f,.25f,.21f)));bed.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        // Collision only where people may walk: inside the fence, the west road, the rim path south-west, and the road north.
        void Walk(string n,List<Vector3> v,List<int> t){var g=Group("Ground / "+n,solid).gameObject;g.AddComponent<MeshCollider>().sharedMesh=SaveMesh("VocalWalk"+n.Replace(" ",""),v,new[]{t});}
        {var v=new List<Vector3>{Tower};var t=new List<int>();for(int i=0;i<72;i++){v.Add(At(i*5,OuterR+.8f));t.AddRange(new[]{0,1+i,1+(i+1)%72});}Walk("station",v,t);}
        {var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<=17;i++){float b=192+i*5;v.Add(At(b,OuterR-.6f));v.Add(At(b,RimR+.6f));int q=v.Count-2;if(i>0)t.AddRange(new[]{q-2,q-1,q+1,q-2,q+1,q});}Walk("rim path",v,t);}
        void Slab(string n,float x0,float x1,float z0,float z1){var g=Group("Ground / "+n,solid).gameObject;g.transform.position=new Vector3((x0+x1)/2,-.5f,(z0+z1)/2);g.AddComponent<BoxCollider>().size=new Vector3(x1-x0,1,z1-z0);}
        Slab("west road",-18,33,43.2f,52.8f);Slab("north road",70.8f,79.8f,92.4f,124);
        // Low invisible edges, so nobody walks off the rock.
        void Edge(Vector3 a,Vector3 b){var g=Group("Edge of the rock",walls);g.SetPositionAndRotation((a+b)/2,Quaternion.LookRotation(b-a));var c=g.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*1.2f;c.size=new Vector3(.4f,2.4f,Vector3.Distance(a,b)+.3f);}
        for(int b=194;b<262;b+=4)Edge(At(b,RimR),At(b+4,RimR));Edge(At(194,OuterR),At(194,RimR+.3f));Edge(At(262,RimR),new Vector3(23.6f,0,43.4f));Edge(new Vector3(-17,0,43.4f),new Vector3(23.6f,0,43.4f));Edge(new Vector3(-17,0,52.6f),new Vector3(34.4f,0,52.6f));Edge(new Vector3(-17,0,43.4f),new Vector3(-17,0,52.6f));foreach(float x in new[]{71f,79.6f})Edge(new Vector3(x,0,93),new Vector3(x,0,123.6f));Edge(new Vector3(71,0,123.4f),new Vector3(79.6f,0,123.4f));
    }
    static List<Vector2> Clockwise(List<Vector2> p){float a=0;for(int i=0;i<p.Count;i++){var q=p[(i+1)%p.Count];a+=p[i].x*q.y-q.x*p[i].y;}if(a>0)p.Reverse();return p;}
    static void Paths()
    {
        var root=Group("Ground picture",dressing);var dirt=(v:new List<Vector3>(),t:new List<int>());var dark=(v:new List<Vector3>(),t:new List<int>());var slab=(v:new List<Vector3>(),t:new List<int>());
        void Blob((List<Vector3> v,List<int> t) m,Vector3 at,float rx,float rz,float y,float rough,float turn=0,int n=22){int k=m.v.Count;var q=Quaternion.Euler(0,turn,0);at.y=y;m.v.Add(at);float phase=R(0,9);for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n,w=1+rough*(Mathf.Sin(a*3+phase)*.6f+R(-.5f,.5f));m.v.Add(at+q*new Vector3(Mathf.Sin(a)*rx*w,0,Mathf.Cos(a)*rz*w));m.t.AddRange(new[]{k,k+1+j,k+1+(j+1)%n});}}
        float lift=.02f;void Path(params (Vector3 at,float width)[] p){lift+=.0012f;int k=dirt.v.Count;for(int i=0;i<p.Length;i++){var d=(p[Mathf.Min(i+1,p.Length-1)].at-p[Mathf.Max(i-1,0)].at).normalized;var s=Vector3.Cross(Vector3.up,d);float w=p[i].width/2;var c=p[i].at;c.y=lift;dirt.v.Add(c-s*(w+R(-.3f,.3f)));dirt.v.Add(c+s*(w+R(-.3f,.3f)));if(i>0){int q=k+i*2;dirt.t.AddRange(new[]{q-2,q,q+1,q-2,q+1,q-1});}}foreach(var e in new[]{p[0],p[p.Length-1]})Blob(dirt,e.at,e.width/2,e.width/2,lift+.0005f,.06f);}
        (Vector3,float)[] Arc(float b0,float r0,float b1,float r1,float w0,float w1){int n=Mathf.CeilToInt(Mathf.Abs(b1-b0)/5);return Enumerable.Range(0,n+1).Select(i=>{float f=i/(float)n;return (At(Mathf.Lerp(b0,b1,f),Mathf.Lerp(r0,r1,f)),Mathf.Lerp(w0,w1,f));}).ToArray();}
        for(int i=0;i<34;i++)Blob(dark,At(R(0,360),R(6,54)),R(3,8),R(2.5f,6),.006f+i*.0002f,.2f,R(0,180));
        Path(Enumerable.Range(0,34).Select(i=>(new Vector3(-330+i*11.05f,0,47.6f+.5f*Mathf.Sin(i*.6f)),8.2f)).ToArray());
        Path(new[]{(new Vector3(33,0,47.8f),8.4f),(new Vector3(42,0,48),7.6f),(new Vector3(49,0,49.6f),6.6f)}.Concat(Arc(277,30,432,25.4f,6.4f,6)).ToArray());
        Path(Arc(72,25.4f,200,28,5.8f,5).ToArray());Path(Arc(199,28,270,27.6f,4.4f,5).ToArray());Path(Arc(76,24,40,14,5,4).ToArray());Path(new[]{(At(84,17),5f),(new Vector3(93,0,42),4.6f),(new Vector3(89,0,37.4f),4)});
        Path(new[]{(At(3,26),6f),(new Vector3(78.4f,0,80),6.4f),(new Vector3(75.8f,0,92),7.4f),(new Vector3(75.4f,0,108),7.4f),(new Vector3(76.4f,0,150),7.6f),(new Vector3(79,0,260),7.6f),(new Vector3(82,0,430),7.6f)});
        Path(new[]{(GapAt,6.4f),(At(203,38),6f),(At(196,33),6),(At(176,33),6.4f),(At(160,36),5)});Path(Arc(196,52,262,53,4,4.6f).ToArray());Blob(dirt,At(221,55),9,4,.0205f,.12f,40);Blob(dirt,At(172,37),13,5,.0203f,.1f,0);Blob(dirt,At(84,40),6,9,.0201f,.12f,0);Blob(dirt,new Vector3(75.4f,0,111),5,8,.0208f,.1f,0);
        Blob(slab,Tower,11,11,.041f,0,0,40);
        foreach(var (n,m,c) in new[]{("Dark earth",dark,new Color(.45f,.28f,.21f)),("Dirt",dirt,Dust),("Concrete",slab,new Color(.42f,.40f,.40f))}){var g=MeshObject(n,root,SaveMesh("Vocal"+n.Replace(" ",""),m.v,new[]{m.t}),Material(n,c));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
    }

    // ---- Fences and gates
    static GameObject fenceLit,fenceDark,relayBlock,serviceBlock,northBlock;static Transform relayLeaf,serviceLeaf;static Transform[] northLeaves;static readonly List<Vector3> caps=new List<Vector3>();
    static Material Steel=>Material("Fence steel",new Color(.215f,.215f,.245f));static Material Mesh_=>Material("Fence mesh",new Color(.125f,.115f,.13f));
    // A gate leaf or a length of fence: frame, dark mesh and three bracing wires. X from 0 to length.
    static Mesh Panel(string name,float length,float height,float post)
    {
        var v=new List<Vector3>();var a=new List<int>();var b=new List<int>();void S(Vector3 c,Vector3 s)=>Cube(v,a,c,s);S(new Vector3(0,post/2,0),new Vector3(.3f,post,.3f));S(new Vector3(length/2,height-.08f,0),new Vector3(length,.16f,.18f));S(new Vector3(length/2,.16f,0),new Vector3(length,.16f,.18f));S(new Vector3(length/2,height*.52f,0),new Vector3(length,.09f,.13f));for(int i=1;i<3;i++)S(new Vector3(length/2,height+.14f+i*.2f,0),new Vector3(length,.04f,.04f));
        Cube(v,b,new Vector3(length/2,height/2,0),new Vector3(length,height-.2f,.07f));return SaveMesh(name,v,new[]{a,b});
    }
    static void Ring(string name,float r,float b0,float b1,float piece,float post,bool lamps)
    {
        int n=Mathf.Max(1,Mathf.RoundToInt((b1-b0)*Mathf.Deg2Rad*r/piece));float step=(b1-b0)/n,length=2*r*Mathf.Sin(step*Mathf.Deg2Rad/2);var mesh=Panel("Vocal fence "+name,length,FenceHigh,post);
        for(int i=0;i<n;i++){float b=b0+step*(i+.5f);var root=Group("Fence / "+name,walls);root.SetPositionAndRotation(At(b,r*Mathf.Cos(step*Mathf.Deg2Rad/2)),Quaternion.Euler(0,b,0));var g=MeshObject("Fence",root,mesh,Steel,Mesh_);g.transform.localPosition=Vector3.left*length/2;
            var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*FenceHigh/2;c.size=new Vector3(length+.2f,FenceHigh,.5f);Occlude(root,new Bounds(Vector3.up*FenceHigh/2,new Vector3(length+.6f,FenceHigh+.6f,.7f)),new[]{g.GetComponent<Renderer>()},Low(root,Material("Cut fence",new Color(.24f,.235f,.26f)),(Vector3.up*.3f,new Vector3(length,.6f,.2f))));if(lamps)caps.Add(At(b0+step*i,r)+Vector3.up*post);}
        var end=Box("Fence end post",walls,At(b1,r)+Vector3.up*post/2,new Vector3(.34f,post,.34f),Steel,true,b1);if(lamps)caps.Add(At(b1,r)+Vector3.up*post);
    }
    static GameObject Shut(string name,Vector3 at,float bearing,float width)
    {
        var g=Group(name,walls);g.SetPositionAndRotation(at,Quaternion.Euler(0,bearing,0));var c=g.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*FenceHigh/2;c.size=new Vector3(width,FenceHigh,.5f);var o=g.gameObject.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=c.center;o.size=new Vector3(width+.4f,FenceHigh,1.5f);o.carving=true;o.carveOnlyStationary=false;return g.gameObject;
    }
    static Transform Leaf(string name,float r,float bearing,float width,bool flip,Vector3 at)
    {
        // Hinged at its own left or right end; it lies along the fence when shut.
        var frame=Group(name+" frame",walls);frame.SetPositionAndRotation(at,Quaternion.Euler(0,bearing,0));var hinge=Group(name,frame);hinge.localPosition=new Vector3(flip?width/2:-width/2,0,0);var g=MeshObject("Leaf",hinge,Panel("Vocal leaf "+name,width-.15f,FenceHigh-.3f,FenceHigh-.1f),Steel,Mesh_);if(flip)g.transform.localRotation=Quaternion.Euler(0,180,0);g.isStatic=false;hinge.gameObject.isStatic=false;float mid=flip?-width/2:width/2;Occlude(hinge,new Bounds(new Vector3(mid,FenceHigh/2,0),new Vector3(width+.4f,FenceHigh+.6f,.7f)),new[]{g.GetComponent<Renderer>()},Low(hinge,Material("Cut fence",new Color(.24f,.235f,.26f)),(new Vector3(mid,.3f,0),new Vector3(width-.2f,.6f,.2f))));return hinge;
    }
    static void Fences()
    {
        caps.Clear();Ring("outer west",OuterR,209.8f,264.4f,6,5.4f,false);Ring("outer north west",OuterR,275.8f,349,6,5.4f,false);Ring("outer east",OuterR,359,560.4f,6,5.4f,false);
        Ring("relay east",InnerR,80,229.6f,5.4f,5.9f,true);Ring("relay west",InnerR,238.4f,424,5.4f,5.9f,true);
        foreach(var b in new[]{349f,359f,264.4f,275.8f})Box("Gate post",walls,At(b,OuterR)+Vector3.up*3.3f,new Vector3(.6f,6.6f,.6f),Material("Gate post",new Color(.15f,.15f,.18f)),true,b);
        // Red lamps on the relay fence: one mesh for on, one for off.
        var v=new List<Vector3>();var t=new List<int>();foreach(var c in caps)Cube(v,t,c+Vector3.up*.22f,new Vector3(.46f,.5f,.46f));var lamps=SaveMesh("VocalFenceLamps",v,new[]{t});var glow=Material("Fence lamp on",new Color(1,.24f,.14f),true,false);glow.SetColor("_BaseColor",new Color(2.6f,.42f,.24f));fenceLit=MeshObject("Relay fence lamps, on",world,lamps,glow);fenceDark=MeshObject("Relay fence lamps, off",world,lamps,Material("Fence lamp off",new Color(.24f,.09f,.08f)));foreach(var g in new[]{fenceLit,fenceDark}){g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}fenceDark.SetActive(false);
        float relayWide=2*InnerR*Mathf.Sin(8*Mathf.Deg2Rad),doorWide=2*InnerR*Mathf.Sin(4.4f*Mathf.Deg2Rad),northWide=2*OuterR*Mathf.Sin(5*Mathf.Deg2Rad);
        relayBlock=Shut("Relay gate shut",At(72,InnerR),72,relayWide);relayLeaf=Leaf("Relay gate leaf",InnerR,72,relayWide,false,At(72,InnerR));serviceBlock=Shut("Service door shut",ServiceAt,234,doorWide);serviceLeaf=Leaf("Service door leaf",InnerR,234,doorWide,false,ServiceAt);
        northBlock=Shut("North gate shut",NorthGateAt,354,northWide);var frame=Quaternion.Euler(0,354,0);northLeaves=new[]{Leaf("North gate leaf west",OuterR,354,northWide/2,false,NorthGateAt+frame*Vector3.left*northWide/4),Leaf("North gate leaf east",OuterR,354,northWide/2,true,NorthGateAt+frame*Vector3.right*northWide/4)};
    }

    // A straight wall: collision, picture, and a low outline for the camera. No material means collision only.
    static Transform Wall(string name,float x0,float z0,float x1,float z1,float height,Material m,float thick=.5f)
    {
        var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);var root=Group(name,walls);root.SetPositionAndRotation((a+b)/2,Mathf.Abs(x1-x0)>Mathf.Abs(z1-z0)?Quaternion.identity:Quaternion.Euler(0,90,0));float length=Vector3.Distance(a,b);var size=new Vector3(length,height,thick);var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*height/2;c.size=size;if(m==null)return root;
        var body=Box("Wall",root,Vector3.up*height/2,size,m);var cap=Box("Worn top",root,Vector3.up*(height+.05f),new Vector3(length+.06f,.14f,thick+.1f),Material("Wall top",m.color*.86f));if(height>2)Occlude(root,new Bounds(Vector3.up*height/2,new Vector3(length+1.5f,height,thick+.2f)),new[]{body.GetComponent<Renderer>(),cap.GetComponent<Renderer>()},Low(root,Material("Cut "+m.name,m.color*.8f),(Vector3.up*.35f,new Vector3(length,.7f,thick*.7f))));return root;
    }

    // ---- The relay yard: tower, relay room, vehicles
    static GameObject[] towerLit,towerDark;static GameObject screensLit,screensDark,towerLights;static Transform[] waves;
    static void Relay()
    {
        var stone=Material("Tower base",new Color(.50f,.47f,.47f));Box("Tower base",solid,new Vector3(80,.55f,48),new Vector3(6.5f,1.1f,6.5f),stone,true);var mast=Prop("SM_Prop_RadioTower_01",dressing,new Vector3(80,1.1f,48),45,2.15f,false);mast.name="Relay tower";foreach(var q in mast.GetComponentsInChildren<Renderer>())q.sharedMaterials=q.sharedMaterials.Select(_=>Material("Tower steel",new Color(.72f,.70f,.72f))).ToArray();var mb=Bounds(mast);mast.transform.position+=new Vector3(80-mb.center.x,0,48-mb.center.z);mb=Bounds(mast);
        towerBounds=mb;var see=Group("Camera volume / tower",world);see.position=new Vector3(80,0,48);Occlude(see,new Bounds(Vector3.up*(mb.max.y/2+.6f),new Vector3(3.4f,mb.max.y-1.2f,3.4f)),mast.GetComponentsInChildren<Renderer>(),null);
        towerLights=Group("Tower lights, on",world).gameObject;var off=Group("Tower lights, off",world);var red=Material("Tower lamp on",new Color(1,.24f,.16f),true);red.SetColor("_BaseColor",new Color(3.2f,.5f,.3f));var dead=Material("Fence lamp off",new Color(.24f,.09f,.08f));
        foreach(var (y,s) in new[]{(mb.max.y+.3f,.95f),(mb.max.y*.68f,.8f)})foreach(var (g,m) in new[]{(towerLights.transform,red),(off,dead)}){var b=Box("Tower lamp",g,new Vector3(80,y,48),Vector3.one*s,m);b.isStatic=false;b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        var glow=Lamp("Tower glow",new Vector3(80,9,48),new Color(1,.25f,.16f),95,26);glow.transform.SetParent(towerLights.transform,true);towerLit=new[]{towerLights};towerDark=new[]{off.gameObject};off.gameObject.SetActive(false);
        // The relay room: roofless, a door to the tower and a door to the east.
        var grey=Material("Relay wall",new Color(.44f,.45f,.485f));var r=RoomRect;Wall("Relay room south",r.xMin,r.yMin,r.xMax,r.yMin,High,grey);Wall("Relay room west",r.xMin,r.yMin,r.xMin,r.yMax,High,grey);Wall("Relay room north 1",r.xMin,r.yMax,75.9f,r.yMax,High,grey);Wall("Relay room north 2",79.1f,r.yMax,r.xMax,r.yMax,High,grey);Wall("Relay room east 1",r.xMax,r.yMin,r.xMax,35.4f,High,grey);Wall("Relay room east 2",r.xMax,38.8f,r.xMax,r.yMax,High,grey);
        Box("Relay room floor",dressing,new Vector3(r.center.x,.05f,r.center.y),new Vector3(r.width,.06f,r.height),Material("Relay floor",new Color(.30f,.315f,.345f)));
        // The console, on the north wall.
        var shell=Material("Console",new Color(.20f,.25f,.30f));var top=Material("Console top",new Color(.29f,.35f,.40f));var desk=Box("Console desk",solid,new Vector3(82.8f,.75f,40.5f),new Vector3(6.4f,1.5f,1.3f),shell,true);Box("Console top",dressing,new Vector3(82.8f,1.55f,40.4f),new Vector3(6.6f,.12f,1.5f),top);Box("Console back",dressing,new Vector3(82.8f,2.95f,41),new Vector3(6.6f,2.8f,.3f),shell);
        screensLit=Group("Console screens, on air",world).gameObject;screensDark=Group("Console screens, dark",world).gameObject;var black=Material("Screen dark",new Color(.03f,.05f,.06f),true);var teal=Material("Screen on",new Color(.02f,.16f,.18f),true);var line=Material("Screen line",new Color(.30f,.95f,.88f),true);line.SetColor("_BaseColor",new Color(.45f,1.7f,1.5f));var amber=Material("Screen amber",new Color(1,.55f,.14f),true);amber.SetColor("_BaseColor",new Color(1.9f,.85f,.2f));var bars=new List<Transform>();
        for(int i=0;i<3;i++){float x=80.75f+i*2.05f;foreach(var (g,m) in new[]{(screensLit,teal),(screensDark,black)}){var s=Box("Screen",g.transform,new Vector3(x,3.35f,40.83f),new Vector3(1.85f,1.25f,.06f),m);s.isStatic=false;s.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}for(int j=0;j<9;j++){var w=Box("Wave",screensLit.transform,new Vector3(x-.72f+j*.18f,3.35f,40.78f),new Vector3(.1f,.6f,.03f),i==1?amber:line);w.isStatic=false;w.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;bars.Add(w.transform);}}waves=bars.ToArray();
        for(int i=0;i<14;i++)Box("Button",screensLit.transform,new Vector3(80.1f+i*.42f,2.3f,40.8f),new Vector3(.2f,.2f,.08f),i%4==0?amber:i%3==0?Material("Button red",new Color(1,.25f,.2f),true):line);for(int i=0;i<16;i++)Box("Key",dressing,new Vector3(80+i*.37f,1.66f,40.1f+(i%2)*.28f),new Vector3(.24f,.1f,.18f),i%5==0?Material("Fence lamp off",new Color(.24f,.09f,.08f)):Material("Key",new Color(.62f,.64f,.65f)));
        var tealGlow=Lamp("Console glow",new Vector3(82.8f,3.6f,38.4f),new Color(.42f,.95f,.92f),16,9);tealGlow.transform.SetParent(screensLit.transform,true);screensDark.SetActive(false);
        // The recorder has its own desk, for the full log.
        var table=P("Military/SM_Prop_Table_01",74.8f,34.4f,90,1.9f);table.name="Recorder desk";var rec=On("Military/SM_Prop_Electronics_Amp_01",table,new Vector2(.1f,-.55f),90,1.9f);rec.name="Recorder";On("Military/SM_Prop_Stereo_01",table,new Vector2(.05f,.75f),90,1.9f);foreach(int s in new[]{-1,1})Reel(new Vector3(75.2f,Bounds(rec).max.y+.08f,33.85f+s*.36f));P("Military/SM_Prop_Electronics_Shelf_Preset_01",84.6f,33.4f,0,1.7f,false);
        // Round the tower.
        P("SM_Prop_Drone_Control_Room_01",68.6f,53.4f,25,1.35f).name="Relay cabin";P("Military/SM_Prop_Satelite_Dish_02",87.4f,60.6f,200,1.02f).name="Dish north";P("Military/SM_Prop_Satelite_Dish_02",95,42.4f,120,1.02f).name="Dish east";
        P("Military/SM_Prop_Crate_Stack_01",76.4f,65.8f,30,1.6f);P("Military/SM_Prop_Barrel_Stack_01",92.2f,57.4f,0,1.6f);P("SM_Prop_WireSpool_01",64.4f,43.4f,0,1.9f);P("Military/SM_Prop_Satellite_Dish_01",83,28,180,1.6f,false);P("Military/SM_Prop_Satellite_Dish_02",87.6f,28.6f,160,1.6f,false);P("Military/SM_Prop_Satellite_Dish_03",67.6f,44.4f,220,1.8f,false);
    }
    static Bounds towerBounds;
    static void Reel(Vector3 at){var c=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(c.GetComponent<Collider>());c.name="Reel";c.transform.SetParent(dressing,false);c.transform.position=at;c.transform.localScale=new Vector3(.56f,.05f,.56f);c.GetComponent<Renderer>().sharedMaterial=Material("Key",new Color(.62f,.64f,.65f));}

    // ---- The outer yard: barracks, generators, containers, truck, tower
    static GameObject barracksLights,switchBox;
    static void Yards()
    {
        P("Military/SM_Bld_Barracks_01",43.3f,60.5f,32,1.37f).name="Barracks north west";P("Military/SM_Bld_Barracks_01",52.5f,22,153,1.37f).name="Barracks south west";
        foreach(var b in new[]{316.6f,328.6f,341f}){var p=At(b,38.4f);var g=P("Military/SM_Prop_Generator_Large_01",p.x,p.z,b,2);g.name="Generator "+(b<320?1:b<335?2:3);}
        // The fence switch, on the front of the middle generator.
        switchBox=Prop("Military/SM_Prop_PowerBox_01",solid,At(328.6f,33.3f),328.6f+180,1.7f);switchBox.name="Fence switch";
        Container("blue","blue",93.6f,84.2f,106);Container("green and red","green",106,77,129,"red");Container("yellow","yellow",95.5f,74.1f,124);Container("white","white",115,66.1f,153);Container("blue east","blue",121.2f,42.4f,11);Container("yellow east","yellow",115.6f,27.7f,27);Container("red east","red",109.4f,37,13);
        P("Military/SM_Veh_Truck_01",49.4f,41,175,1.75f).name="Parked truck";P("Military/SM_Bld_GuardTower_01",37,38.6f,0,1.45f).name="Guard tower";
        // The barracks lights, fed by the blue cable.
        barracksLights=Group("Barracks lights",world).gameObject;var bulb=Material("Warm bulb",new Color(1,.80f,.46f),true);bulb.SetColor("_BaseColor",new Color(2.1f,1.6f,.85f));foreach(var p in new[]{new Vector3(50.3f,4.5f,61.6f),new Vector3(45.5f,4.5f,53.9f)}){var b=Box("Bulb",barracksLights.transform,p,new Vector3(.5f,.3f,.5f),bulb);b.isStatic=false;Lamp("Barracks lamp",p-Vector3.up*.4f,new Color(1,.70f,.36f),16,11).transform.SetParent(barracksLights.transform,true);}
        foreach(var (b,r) in new[]{(279f,31f),(334.8f,37f),(357,34.4f),(62f,33.6f),(86f,39.6f),(141f,29.4f),(184f,41.6f),(237f,30.6f)}){var p=At(b,r);P("Military/SM_Prop_LightPole_01",p.x,p.z,b+90,.95f);}
        P("Military/SM_Prop_Crate_Stack_01",43.4f,41,20,1.5f);P("Military/SM_Prop_Barrel_Stack_01",58,70,40,1.7f);P("Military/SM_Prop_Barrel_Stack_01",74.2f,86.8f,0,1.7f);P("Military/SM_Prop_Crate_Stack_01",84.4f,86.2f,10,1.6f);P("Military/SM_Prop_Crate_Stack_01",111.4f,54.8f,80,1.5f);P("Military/SM_Prop_Barrel_Stack_01",121.4f,56.4f,0,1.7f);P("Military/SM_Prop_Barrel_Stack_01",66.6f,28.1f,0,1.5f);P("Military/SM_Prop_Crate_Stack_01",100.4f,31.4f,30,1.5f);
    }
    // ---- The backup: a radar truck, a radio cabin and the cable between them
    static GameObject backupLights,cablePlugged,cableLoose;static GameObject setBox;
    static void Backup()
    {
        P("Military/SM_Veh_Radar_Tank_01",103.3f,18.8f,58,2).name="Backup radar truck";var cabin=P("SM_Prop_Drone_Control_Room_02",88.1f,11.6f,76,1.55f);cabin.name="Backup cabin";P("Military/SM_Prop_Generator_Large_01",95.6f,8.6f,60,1.5f).name="Backup generator";
        P("Military/SM_Prop_Satelite_Dish_02",71.4f,18.6f,160,1.1f).name="Dish field 1";P("Military/SM_Prop_Satelite_Dish_02",75.4f,5.9f,170,1.1f).name="Dish field 2";
        // The radio set stands on a table outside the cabin, under its own lamp.
        var table=P("Military/SM_Prop_Table_01",86.8f,15.9f,0,1.8f);table.name="Backup set table";setBox=On("Military/SM_Prop_Electronics_Amp_01",table,new Vector2(-.3f,0),0,2);setBox.name="Backup set";On("Military/SM_Prop_Stereo_01",table,new Vector2(.75f,0),0,1.8f);
        // Red only while the backup is on air.
        backupLights=Group("Backup lights, on",world).gameObject;var red=Material("Tower lamp on",new Color(1,.24f,.16f),true);red.SetColor("_BaseColor",new Color(3.2f,.5f,.3f));foreach(var (p,s) in new[]{(new Vector3(103.3f,11.4f,18.8f),.9f),(new Vector3(88.1f,6.7f,11.6f),.6f),(new Vector3(86.4f,2.75f,16.5f),.22f)}){var b=Box("Backup lamp",backupLights.transform,p,Vector3.one*s,red);b.isStatic=false;b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}Lamp("Backup glow",new Vector3(98,8,21),new Color(1,.25f,.16f),55,18).transform.SetParent(backupLights.transform,true);backupLights.SetActive(false);
    }
    static void Cable(string name,Transform parent,Material m,float thick,params Vector3[] p)
    {
        // Rounded by cutting every corner twice, then a low three-sided cover so it reads from above.
        var q=p.ToList();for(int k=0;k<2;k++){var next=new List<Vector3>{q[0]};for(int i=0;i+1<q.Count;i++){next.Add(Vector3.Lerp(q[i],q[i+1],.25f));next.Add(Vector3.Lerp(q[i],q[i+1],.75f));}next.Add(q[q.Count-1]);q=next;}
        var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<q.Count;i++){var d=(q[Mathf.Min(i+1,q.Count-1)]-q[Mathf.Max(0,i-1)]).normalized;var s=Vector3.Cross(Vector3.up,d).normalized*thick;int k=v.Count;v.Add(q[i]-s+Vector3.up*.045f);v.Add(q[i]-s*.5f+Vector3.up*(.05f+thick));v.Add(q[i]+s*.5f+Vector3.up*(.05f+thick));v.Add(q[i]+s+Vector3.up*.045f);if(i>0)for(int j=0;j<3;j++)t.AddRange(new[]{k-4+j,k+j,k+j+1,k-4+j,k+j+1,k-3+j});}
        var g=MeshObject(name,parent,SaveMesh("Vocal cable "+name,v,new[]{t}),m);g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Cables()
    {
        var yellow=Material("Cable yellow",new Color(1,.70f,.10f));var blue=Material("Cable blue",new Color(.12f,.36f,.86f));var orange=Material("Cable orange",new Color(1,.38f,.07f));
        var box=At(60.4f,23.6f);var kit=Prop("Military/SM_Prop_PowerBox_05",solid,box,60.4f+180,1.9f);kit.name="Cable box at the relay gate";
        IEnumerable<Vector3> Arc(float b0,float b1,float r){int n=Mathf.CeilToInt(Mathf.Abs(b1-b0)/6);return Enumerable.Range(0,n+1).Select(i=>At(Mathf.Lerp(b0,b1,i/(float)n),r+.22f*Mathf.Sin(i*1.7f)));}
        Cable("F yellow",dressing,yellow,.21f,new[]{box}.Concat(Arc(56,-24,24.7f)).Concat(new[]{At(-28,27.4f),At(-31.2f,30.4f),At(328.6f,33.1f)}).ToArray());
        Cable("B blue",dressing,blue,.13f,new[]{box+new Vector3(-.3f,0,.2f)}.Concat(Arc(55,-66,23.7f)).Concat(new[]{At(-73,26),At(-78,28.6f),new Vector3(51.6f,0,55.4f),new Vector3(49.8f,0,56)}).ToArray());
        var lights=Prop("Military/SM_Prop_PowerBox_05",solid,new Vector3(52,0,55.2f),122,1.6f);lights.name="Barracks lights box";
        // Letters at both ends, lying on the ground and turned to the camera.
        void Mark(string s,Vector3 at,Color c)=>Words(s,dressing,at+Vector3.up*.07f,Quaternion.Euler(90,90,0),new Vector2(3,3),17,c).name="Cable letter "+s;
        Mark("F",At(53,26.6f),new Color(1,.78f,.2f));Mark("B",At(66,26.6f),new Color(.36f,.62f,1));Mark("F",At(332.6f,30.6f),new Color(1,.78f,.2f));Mark("B",new Vector3(54.8f,0,56.6f),new Color(.36f,.62f,1));
        // Backup cable, in two states, through a plug box between truck and cabin.
        Prop("Military/SM_Prop_PowerBox_05",solid,new Vector3(96.4f,0,23.4f),20,1.5f).name="Backup plug";cablePlugged=Group("Backup cable, plugged in",world).gameObject;cableLoose=Group("Backup cable, pulled out",world).gameObject;var plug=new Vector3(96.6f,0,23.3f);
        Cable("Backup plugged",cablePlugged.transform,orange,.24f,new Vector3(100.6f,0,20.6f),new Vector3(99.6f,0,22.6f),new Vector3(98.4f,0,23.8f),plug);Cable("Backup loose",cableLoose.transform,orange,.24f,new Vector3(100.6f,0,20.6f),new Vector3(100.4f,0,23),new Vector3(101.4f,0,25),new Vector3(100.2f,0,26.6f));Cable("Backup to cabin",dressing,orange,.24f,new Vector3(96.2f,0,23.2f),new Vector3(94.4f,0,21),new Vector3(94.8f,0,17),new Vector3(92.6f,0,14.2f));cableLoose.SetActive(false);
    }

    // ---- Everything else
    static GameObject exitCar;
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
    static readonly Dictionary<string,Color> paints=new Dictionary<string,Color>{{"blue",new Color(.16f,.30f,.47f)},{"green",new Color(.24f,.31f,.20f)},{"red",new Color(.62f,.19f,.15f)},{"yellow",new Color(.90f,.60f,.16f)},{"white",new Color(.74f,.76f,.77f)}};
    static Material[] Paint(string paint)=>new[]{Material("Container "+paint,paints[paint]),AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat")};
    static GameObject Outline(Transform root,Bounds b,Material wall,Material floor)
    {
        const float h=.8f,t=.18f;var parts=new List<(Vector3,Vector3)>();foreach(int s in new[]{-1,1}){parts.Add((new Vector3(b.center.x+s*(b.extents.x-t/2),h/2,b.center.z),new Vector3(t,h,b.size.z)));if(floor==null)parts.Add((new Vector3(b.center.x,h/2,b.center.z+s*(b.extents.z-t/2)),new Vector3(b.size.x,h,t)));}
        var low=Low(root,wall,parts.ToArray());if(floor==null){var f=Box("Fill",low.transform,new Vector3(b.center.x,h*.45f,b.center.z),new Vector3(b.size.x-.3f,h*.86f,b.size.z-.3f),SharedMaterial("Outline fill"));f.isStatic=false;f.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}return low;
    }
    static Transform Container(string label,string paint,float x,float z,float yaw,string upper=null)
    {
        var root=Group("Container "+label,solid);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));int high=upper==null?1:2;var shell=new List<Renderer>();
        for(int i=0;i<high;i++){var g=MeshObject("Closed container",root,SharedMesh("LarynxContainerClosed"),Paint(i==0?paint:upper));g.transform.localPosition=Vector3.up*i*CH;shell.Add(g.GetComponent<Renderer>());}
        var volume=new Bounds(Vector3.up*CH*high/2,new Vector3(CW,CH*high,CL));var c=root.gameObject.AddComponent<BoxCollider>();c.center=volume.center;c.size=volume.size;Occlude(root,volume,shell,Outline(root,volume,Paint(paint)[0],null));return root;
    }
    static GameObject Boulder(Vector3 at,float s,bool collide)
    {
        var g=Prop(Pick("Military/SM_Env_Rock_03","Military/SM_Env_Rock_05","Military/SM_Env_Rock_06"),collide?solid:dressing,at,dice.Next(360),1,false);var b=Bounds(g);float k=s/Mathf.Max(b.size.x,b.size.z);g.transform.localScale=new Vector3(k,k*R(.9f,1.2f),k);b=Bounds(g);g.transform.position+=new Vector3(at.x-b.center.x,at.y-.12f*s-b.min.y,at.z-b.center.z);g.name="Pale rock";foreach(var q in g.GetComponentsInChildren<Renderer>())q.sharedMaterials=q.sharedMaterials.Select(_=>Material("Pale rock",new Color(.56f,.50f,.50f))).ToArray();if(collide)foreach(var f in g.GetComponentsInChildren<MeshFilter>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;return g;
    }
    static void Scatter()
    {
        exitCar=P("Military/SM_Veh_Light_Armored_Car_01",73.2f,116.6f,0,1.7f);exitCar.name="Ahmed's car";
        // Rocks: cover at the start, the closed ends of the rim, and a ring along the edge.
        Boulder(new Vector3(7.6f,0,44.6f),3.2f,true);foreach(var (b,r,s) in new[]{(192.6f,48.6f,4f),(191.6f,52.6f,4.4f),(192.4f,56,3.6f)})Boulder(At(b,r),s,true);
        foreach(var (b,r,s) in new[]{(6f,56f,5.2f),(24,57,3.6f),(47,58.4f,6),(58,57.6f,4.6f),(70,58,4.4f),(98,58.6f,4.2f),(122,58.4f,5.4f),(139,58.6f,5.2f),(148,57.4f,4),(163,59.6f,3.2f),(178,58,3),(190,59.4f,4.6f),(338,53.6f,3.4f),(316,54.4f,2.6f),(302,56.6f,3.4f),(287,53,4.6f)})Boulder(At(b,r),s,false);
        foreach(var (b,r,s) in new[]{(228f,56.8f,1.4f),(243,57,1.2f),(213,56.8f,1.5f)})Boulder(At(b,r),s,false);
        foreach(var (x,z) in new[]{(-6f,50.8f),(20f,51)}){var g=P("Military/SM_Prop_Powerpole_01",x,z,90,1,false);}P("Military/SM_Prop_Crate_Stack_01",16.4f,51.4f,0,1.5f);
        // Nets over stores.
        foreach(var (x,z,yaw) in new[]{(70.4f,63.4f,40f),(61.8f,48.6f,90),(107.6f,64.8f,20),(79.8f,3.8f,0)}){P("Military/SM_Prop_Crate_Wood_01",x,z,yaw,1.7f);}
        foreach(var (x,z) in new[]{(121.6f,17f),(83.6f,95.4f),(134f,68f),(104,-6f),(62,99),(40,86)})P("Military/SM_Generic_TreeDead_01",x,z,dice.Next(360),R(.9f,1.3f),false);
        // Gravel and dry plants.
        for(int i=0;i<150;i++){float b=R(0,360),r=R(8,58);var p=At(b,r);if(RoomRect.Contains(new Vector2(p.x,p.z))||r>9&&r<11.6f||r<11)continue;if(i%5==0)P("Military/SM_Env_Grass_02",p.x,p.z,dice.Next(360),R(.5f,.9f),false);else for(int j=0;j<3;j++){var s=Box("Gravel",dressing,p+new Vector3(R(-.7f,.7f),.05f,R(-.7f,.7f)),new Vector3(R(.12f,.34f),R(.1f,.22f),R(.12f,.3f)),Material("Pale rock",new Color(.56f,.50f,.50f)),false,R(0,90));s.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}}
    }
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(71.6f,0,91),new Vector3(1.6f,0,-2.2f),90),(new Vector3(46.4f,0,53.4f),new Vector3(1.6f,0,-2.2f),30),(new Vector3(68,0,5.2f),new Vector3(-1,0,2.7f),0),(new Vector3(112.6f,0,59.4f),new Vector3(-2.8f,0,0),0),(new Vector3(62.4f,0,56),new Vector3(2.6f,0,-1),0),(new Vector3(121.8f,0,51.8f),new Vector3(-2.7f,0,.2f),0)};
    static void Hiding()
    {
        for(int i=0;i<6;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.Euler(0,HidingPlaces[i].yaw,0));crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }

    // ---- The end of the day: low orange sun, dust in the air, a storm coming.
    static Light Lamp(string name,Vector3 at,Color color,float intensity,float range,bool spot=false,float angle=110)
    {
        var l=Group(name,world).gameObject.AddComponent<Light>();l.transform.position=at;l.type=spot?LightType.Spot:LightType.Point;if(spot){l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=angle;l.innerSpotAngle=angle*.35f;}l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Low sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(31,38,0);sun.color=new Color(1,.79f,.62f);sun.intensity=2.2f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.66f;RenderSettings.sun=sun;
        foreach(var l in world.GetComponentsInChildren<Light>(true).Where(l=>l!=sun))l.shadows=LightShadows.None;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.005f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Vocal storm sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Vocal storm sky.mat");}
        sky.SetColor("_Zenith",new Color(.24f,.215f,.25f));sky.SetColor("_Shade",new Color(.32f,.265f,.285f));sky.SetColor("_Lit",new Color(.62f,.43f,.37f));sky.SetColor("_Glow",new Color(.95f,.52f,.32f));sky.SetFloat("_Cover",.62f);sky.SetFloat("_Scale",.12f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.56f,.52f,.60f);RenderSettings.ambientEquatorColor=new Color(.50f,.42f,.42f);RenderSettings.ambientGroundColor=new Color(.28f,.19f,.16f);
        string path=Folder+"/Vocal grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Campaign grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(new Color(1,.965f,.94f));c.postExposure.Override(.12f);c.saturation.Override(-4);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(0);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.gameObject.layer=0;volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;
        foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=RenderSettings.fogColor;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }

    // ---- Navigation: the gates are baked open; each carves its own opening while shut.
    static void Bake()
    {
        Physics.SyncTransforms();var surface=environment.GetComponent<NavMeshSurface>();surface.RemoveData();surface.enabled=true;foreach(var s in environment.GetComponents<NavMeshSurface>().Where(s=>s!=surface))s.enabled=false;var shut=new[]{northBlock,relayBlock,serviceBlock};foreach(var g in shut)g.SetActive(false);
        foreach(var t in solid.Cast<Transform>().Concat(walls.Cast<Transform>()).Where(t=>!t.name.StartsWith("Ground /"))){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.17f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Vocal Cord NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/VocalNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var v=NavMesh.CalculateTriangulation().vertices;File.WriteAllText(Evidence+"/navigation.txt","vertices "+v.Length+" y "+v.Min(p=>p.y)+".."+v.Max(p=>p.y)+"\n");
        foreach(var (n,p) in new[]{("enter",EnterAt),("gap",GapAt),("rim",At(230,51)),("relay gate",RelayGateAt),("switch",SwitchAt),("console",ConsoleAt),("recorder",RecorderAt),("service door",ServiceAt),("backup cable",CableAt),("backup set",SetAt),("barracks lights",LightsAt),("car",Car)}.Concat(HidingPlaces.Select((h,i)=>("body "+(i+1),h.at+h.step)))){string at;try{at=Floor(p).ToString("F2");}catch(Exception e){at="NONE "+e.Message;}File.AppendAllText(Evidence+"/navigation.txt",n+" "+p.ToString("F1")+" → "+at+"\n");}
        foreach(var g in shut)g.SetActive(true);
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
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(77,73,-44),new Vector3(79.4f,0,41),false,0,54);RenderSettings.fog=false;Capture("after-map",new Vector3(75,180,48),new Vector3(75,0,48),true,61);RenderSettings.fog=fog;CaptureLook();
    }
    static void CaptureLook()
    {
        foreach(var (n,p) in new[]{("start",Start),("west-gate",EnterAt),("rim",At(232,51)),("gap",GapAt),("barracks",new Vector3(55,0,56)),("switch",SwitchAt),("north-track",At(8,27)),("relay-gate",RelayGateAt),("relay-yard",new Vector3(90,0,48)),("service-door",At(234,25)),("console",ConsoleAt),("recorder",RecorderAt),("east-lane",At(92,36.6f)),("cable",CableAt),("set",SetAt),("south",At(200,34)),("north-gate",new Vector3(76,0,88)),("car",Car)}){
            // Same angle as the tap-to-move camera, with the walls it would open taken away.
            var eye=p+new Vector3(-14,17,0);var hidden=new List<MissionOccluders.Entry>();foreach(var e in occluders.Count>0?occluders:All<MissionOccluders>().SelectMany(o=>o.entries).ToList()){if(e.space==null)continue;if(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f)){hidden.Add(e);foreach(var r in e.shell)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}}
            Capture("look-"+n,eye,p+Vector3.up*1.4f,false,0,56);foreach(var e in hidden){foreach(var r in e.shell)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}}
    }
}
