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

// The valley. X runs east and Z north, exactly as in the brief; positions were corrected where real models or patrols needed room.
public static partial class VoiceReconstruction
{
    const float F=1.9f,High=4.4f,GroundY=0,CW=5.6f,CH=5.5f,CL=14.4f;
    const string Shared="Assets/CampaignRedesign/LarynxLabyrinth/";
    static readonly Vector3 Start=new Vector3(-5,0,68.4f),LookoutAt=new Vector3(35,0,67.4f),SeatAt=new Vector3(51.4f,0,11.2f),HiddenCarAt=new Vector3(87.2f,0,70.2f),TraysAt=new Vector3(72.6f,0,47.8f),MeetAt=new Vector3(91.6f,0,16.6f),NoteAt=new Vector3(76,0,72.6f),BarnAt=new Vector3(134.4f,0,31.2f),WinchAt=new Vector3(140.2f,0,71.2f),Car=new Vector3(151.6f,0,105);
    static readonly (Vector3 at,float yaw)[] ShelterAt={(new Vector3(95,0,10.6f),60),(new Vector3(110,0,17),90),(new Vector3(123,0,22.6f),40),(new Vector3(114.6f,0,58),160),(new Vector3(126.6f,0,39.6f),90),(new Vector3(145.4f,0,53),0),(new Vector3(146,0,76),20)};
    static readonly Rect HouseRect=new Rect(62,9,17,13),BarnRect=new Rect(130,27,14,11);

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
    const string BaseScene="Library/VoiceRecovery/user-base.unity",BuiltHash="Library/VoiceRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Voicebox scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform environment,legacy,walls;
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            legacy=Group(Legacy,null);environment=All<NavMeshSurface>().First().transform;PutOldLevelAway();
            world=Group(World,environment);world.position=Vector3.zero;walls=Group("Walls and gates",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            var log=new System.Text.StringBuilder();var watch=System.Diagnostics.Stopwatch.StartNew();foreach(var step in new Action[]{Ground,Stream,Rocks,Houses,Kitchen,EastSide,Gates,Shelters,Scatter,Decals,Hiding,Lighting,Bake,Populate,Save}){watch.Restart();step();log.AppendLine(step.Method.Name+" "+watch.Elapsed.TotalSeconds.ToString("F1"));}File.WriteAllText("Library/VoiceRecovery/build-times.txt",log.ToString());File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureFinal();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static readonly List<NPCController> crew=new List<NPCController>();
    static Transform missionRoot;
    // The old level stays in the file, switched off. The pilot's mission object, gate and guards are kept and rewired.
    static void PutOldLevelAway()
    {
        foreach(var t in environment.Cast<Transform>().ToArray())t.SetParent(legacy,true);environment.SetPositionAndRotation(Vector3.zero,Quaternion.identity);environment.localScale=Vector3.one;
        var post=Named("Enemy");crew.Clear();int Number(string n)=>int.TryParse(new string(n.Where(char.IsDigit).ToArray()),out int k)?k:0;var all=All<NPCController>();Require(all.Length==22,"Twenty-two guards already in the scene");
        crew.AddRange(all.OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>Number(g.name)).Take(11));post.gameObject.SetActive(true);foreach(var g in crew){g.gameObject.SetActive(true);g.transform.SetParent(post,true);}foreach(var t in post.Cast<Transform>().Where(t=>t.GetComponent<NPCController>()==null||!crew.Contains(t.GetComponent<NPCController>())).ToArray())t.SetParent(legacy,true);
        missionRoot=All<MissionFlowController>().Single().transform;foreach(var t in missionRoot.Cast<Transform>().ToArray())t.SetParent(legacy,true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Collectibles","MissionObjective","LevelManager","Sound_Instance","Bar System Manager","TextDamageManager_WORLDSPACE",missionRoot.name};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray())if(r!=legacy&&r!=environment&&!keep.Contains(r.name)&&!Enumerable.Range(1,6).Any(i=>r.name.EndsWith("BodyHide - 0"+i)))r.SetParent(legacy,true);
        int k=0;var kit=Named("Collectibles");kit.gameObject.SetActive(true);foreach(var c in kit.Cast<Transform>().ToArray()){var at=new[]{new Vector3(31.6f,1.9f,36.4f),new Vector3(116.6f,1.9f,36),new Vector3(158.6f,1.9f,67)};if(k<3){c.gameObject.SetActive(true);c.position=at[k++];}else c.SetParent(legacy,true);}
        legacy.gameObject.SetActive(false);
    }

    // ---- Ground
    static readonly (string name,float x0,float x1,float z0,float z1)[] Areas={("Goat path",-12,24,58,80),("Lookout",25,49,58,78),("Old houses",2,50,6,34),("Field kitchen",51,95,31,75),("Old meeting house",60,81,7,24),("Pump shed",83,96,8,31),("Garden rows",108,134,7,27),("Barn",129,145,26,39),("Winch post",117,149,63,83),("East road",107,166,41,50),("Road north",146,156,86,111)};
    static readonly Color GrassColour=new Color(.27f,.39f,.17f),DirtColour=new Color(.50f,.385f,.235f);
    const float Half=4.1f;static float Mid(float z)=>101.3f+.7f*Mathf.Sin(z*.08f)+(z<-8?-6*Mathf.Sin((z+8)*.035f):z>90?7*Mathf.Sin((z-90)*.04f):0);
    static void Ground()
    {
        // Collision only where people may walk; the picture carries on into the mist.
        void Walk(string n,float x0,float x1,float z0,float z1){var g=Group("Ground / "+n,solid).gameObject;g.transform.position=new Vector3((x0+x1)/2,-.5f,(z0+z1)/2);g.AddComponent<BoxCollider>().size=new Vector3(x1-x0,1,z1-z0);}
        for(float z=2;z<84;z+=4){float z1=Mathf.Min(84.4f,z+4);float w=Mathf.Min(Mid(z),Mid(z1))-Half-.25f,e=Mathf.Max(Mid(z),Mid(z1))+Half+.25f;Walk("west "+z,-14,w,z,z1);Walk("east "+z,e,166.2f,z,z1);}
        Walk("ford",95.5f,107.5f,11.9f,14.9f);Walk("bridge",95.5f,107.5f,41.2f,48);Walk("road north",146.4f,154.2f,84.4f,112);
        var grass=Material("Grass",GrassColour);var root=Group("Ground picture",dressing);
        for(int side=0;side<2;side++){var v=new List<Vector3>();var t=new List<int>();for(float z=-200;z<=360;z+=4){float bank=Mid(z)+(side==0?-Half:Half);int k=v.Count;float far=side==0?-420:560;v.Add(new Vector3(side==0?far:bank,0,z));v.Add(new Vector3(side==0?bank:far,0,z));if(z>-200)t.AddRange(new[]{k-2,k,k+1,k-2,k+1,k-1});}var g=MeshObject(side==0?"Grass west":"Grass east",root,SaveMesh("VoiceGrass"+side,v,new[]{t}),grass);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        // Soft patches of two other greens, then bare earth.
        var light=(v:new List<Vector3>(),t:new List<int>());var dark=(v:new List<Vector3>(),t:new List<int>());var dirt=(v:new List<Vector3>(),t:new List<int>());
        void Blob((List<Vector3> v,List<int> t) m,float x,float z,float rx,float rz,float y,float rough,float turn=0){int k=m.v.Count,n=22;var q=Quaternion.Euler(0,turn,0);m.v.Add(new Vector3(x,y,z));float phase=R(0,9);for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n,w=1+rough*(Mathf.Sin(a*3+phase)*.6f+R(-.5f,.5f));m.v.Add(new Vector3(x,y,z)+q*new Vector3(Mathf.Sin(a)*rx*w,0,Mathf.Cos(a)*rz*w));m.t.AddRange(new[]{k,k+1+j,k+1+(j+1)%n});}}
        for(int i=0;i<120;i++){float x=R(-120,280),z=R(-70,170);if(Mathf.Abs(x-101)<16)continue;Blob(i%2==0?light:dark,x,z,R(5,15),R(4,10),.006f+i*.0001f,.2f,R(0,180));}
        void Path(float width,params float[] p){for(int i=0;i+3<p.Length;i+=2){Vector3 a=new Vector3(p[i],0,p[i+1]),b=new Vector3(p[i+2],0,p[i+3]);var d=(b-a).normalized;var s=Vector3.Cross(Vector3.up,d);float length=Vector3.Distance(a,b);int n=Mathf.Max(1,Mathf.RoundToInt(length/3.5f)),k=dirt.v.Count;for(int j=0;j<=n;j++){var c=Vector3.Lerp(a,b,j/(float)n);float w=width/2;c.y=.024f;dirt.v.Add(c-s*(w+R(-.35f,.35f)));dirt.v.Add(c+s*(w+R(-.35f,.35f)));if(j>0){int q=k+j*2;dirt.t.AddRange(new[]{q-2,q,q+1,q-2,q+1,q-1});}}Blob(dirt,b.x,b.z,width/2,width/2,.0245f,.05f);}}
        Path(8.4f,-420,40,-60,45,-14,44,46,44,96,44.6f);Path(8.4f,106.6f,44.6f,150,44.8f,200,45,560,40);Path(5.4f,-120,84,-40,74,-14,69.4f,8,67,24,67.6f);Path(6.6f,150.4f,45,150.6f,62,150.2f,86,150.4f,114,147,150,150,360);Path(4.6f,84,17,90,14,96.6f,13.4f);Path(4.2f,106,13.4f,112,16.4f,119,20,127,24,128.4f,32);
        Blob(dirt,70,44.5f,25,12.5f,.026f,.09f);Blob(dirt,72,55,20,7,.0255f,.1f);Blob(dirt,86.6f,16.4f,9,6,.0262f,.1f);Blob(dirt,137,33,12.5f,10,.0258f,.09f);Blob(dirt,134,68.6f,13.5f,7,.0256f,.1f);Blob(dirt,55,12.4f,6,5,.0254f,.12f);Blob(dirt,151.4f,105,6.5f,7,.0252f,.1f);
        foreach(var (n,m,c) in new[]{("Light grass",light,new Color(.325f,.44f,.20f)),("Dark grass",dark,new Color(.23f,.345f,.15f)),("Dirt",dirt,DirtColour)}){var g=MeshObject(n,root,SaveMesh("Voice"+n.Replace(" ",""),m.v,new[]{m.t}),Material(n,c));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        // The lookout: two units high, a gentle ramp all the way round.
        {var v=new List<Vector3>();var t=new List<int>();int n=36;v.Add(new Vector3(0,2,0));var rings=new[]{(5.6f,2f),(7.2f,1.75f),(9.6f,.8f),(11.8f,.02f)};foreach(var (r,y) in rings)for(int j=0;j<n;j++){float a=j*2*Mathf.PI/n,w=1+.045f*Mathf.Sin(a*4+1)+.03f*Mathf.Sin(a*7);v.Add(new Vector3(Mathf.Sin(a)*r*w,y,Mathf.Cos(a)*r*w*.86f));}
        for(int j=0;j<n;j++){t.AddRange(new[]{0,1+j,1+(j+1)%n});for(int k=0;k<rings.Length-1;k++){int a=1+k*n+j,b=1+k*n+(j+1)%n,c=a+n,d=b+n;t.AddRange(new[]{a,c,d,a,d,b});}}
        // Flat shaded, like the rest of the art.
        var fv=new List<Vector3>();var ft=new List<int>();foreach(int i in t){ft.Add(fv.Count);fv.Add(v[i]);}var hill=MeshObject("Ground / lookout",solid,SaveMesh("VoiceLookout",fv,new[]{ft}),Material("Lookout earth",new Color(.44f,.36f,.24f)));hill.transform.position=new Vector3(37,0,68);hill.AddComponent<MeshCollider>().sharedMesh=hill.GetComponent<MeshFilter>().sharedMesh;}
    }
    static void Stream()
    {
        var root=Group("Stream",dressing);var bank=(v:new List<Vector3>(),t:new List<int>());var lip=(v:new List<Vector3>(),t:new List<int>());var water=(v:new List<Vector3>(),t:new List<int>());var shallow=(v:new List<Vector3>(),t:new List<int>());
        for(float z=-200;z<=360;z+=4){float m=Mid(z);int k=bank.v.Count;foreach(int s in new[]{-1,1}){bank.v.Add(new Vector3(m+s*Half,0,z));bank.v.Add(new Vector3(m+s*(Half-.5f),-1.3f,z));lip.v.Add(new Vector3(m+s*(Half+.7f+.25f*Mathf.Sin(z*.6f+s)),.03f,z));lip.v.Add(new Vector3(m+s*Half,.03f,z));shallow.v.Add(new Vector3(m+s*(Half-.3f),-.735f,z));shallow.v.Add(new Vector3(m+s*(Half-1.2f-.3f*Mathf.Sin(z*.45f+s*2)),-.735f,z));}int w=water.v.Count;water.v.Add(new Vector3(m-Half+.2f,-.75f,z));water.v.Add(new Vector3(m+Half-.2f,-.75f,z));
            if(z<=-200)continue;water.t.AddRange(new[]{w-2,w,w+1,w-2,w+1,w-1});foreach(var m2 in new[]{bank,lip,shallow}){m2.t.AddRange(new[]{k-4,k,k+1,k-4,k+1,k-3});m2.t.AddRange(new[]{k-2,k+3,k+2,k-2,k-1,k+3});}}
        MeshObject("Stream banks",root,SaveMesh("VoiceBank",bank.v,new[]{bank.t}),Material("Bank earth",new Color(.27f,.215f,.13f),false,true));MeshObject("Bank edge",root,SaveMesh("VoiceLip",lip.v,new[]{lip.t}),Material("Bank edge",new Color(.37f,.29f,.17f),false,true));
        var wet=Material("Stream water",new Color(.12f,.35f,.38f));wet.SetFloat("_Smoothness",.3f);MeshObject("Water",root,SaveMesh("VoiceWater",water.v,new[]{water.t}),wet);MeshObject("Shallows",root,SaveMesh("VoiceShallow",shallow.v,new[]{shallow.t}),Material("Stream shallows",new Color(.20f,.45f,.45f),false,true));
        foreach(var r in root.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
        // The ford: flat stones with their tops just above the bank.
        float x=Mid(13.4f)-Half+.6f;for(int i=0;i<5;i++){var s=Prop("Military/SM_Env_Rock_02",dressing,new Vector3(x+i*1.78f,0,13.4f+(i%2==0?-.35f:.4f)),i*67,1,false);s.transform.localScale=new Vector3(1.05f,1.35f,1.15f);s.transform.position+=Vector3.up*(.07f-Bounds(s).max.y);s.name="Ford stone";}
        // The bridge: two spans, deck level with the road.
        for(int i=0;i<2;i++){var g=Prop("SM_Env_Bridge_01",dressing,Vector3.zero,0,1,false);float deck=g.GetComponentsInChildren<MeshFilter>().SelectMany(f=>f.sharedMesh.vertices.Select(q=>f.transform.TransformPoint(q))).Where(q=>Mathf.Abs(q.x)<3).Max(q=>q.y);g.transform.rotation=Quaternion.Euler(0,90,0);g.transform.localScale=new Vector3(.82f,1,1.24f);var b=Bounds(g);g.transform.position+=new Vector3(101.3f+(i-.5f)*b.size.x-b.center.x,.035f-deck,44.6f-b.center.z);g.name="Bridge span";}
        foreach(float z in new[]{40.2f,49})Wall("Bridge rail",95,z,107.6f,z,2.2f,null);
    }
    // A straight wall: collision, picture, and a low outline for the camera. No material means collision only.
    static Transform Wall(string name,float x0,float z0,float x1,float z1,float height,Material m,float thick=.5f)
    {
        var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);var root=Group(name,walls);root.SetPositionAndRotation((a+b)/2,Mathf.Abs(x1-x0)>Mathf.Abs(z1-z0)?Quaternion.identity:Quaternion.Euler(0,90,0));float length=Vector3.Distance(a,b);var size=new Vector3(length,height,thick);var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*height/2;c.size=size;if(m==null)return root;
        var body=Box("Wall",root,Vector3.up*height/2,size,m);var cap=Box("Worn top",root,Vector3.up*(height+.05f),new Vector3(length+.06f,.14f,thick+.1f),Material("Wall top",m.color*.86f));if(height>2)Occlude(root,new Bounds(Vector3.up*height/2,new Vector3(length+1.5f,height,thick+.2f)),new[]{body.GetComponent<Renderer>(),cap.GetComponent<Renderer>()},Low(root,Material("Cut "+m.name,m.color*.8f),(Vector3.up*.35f,new Vector3(length,.7f,thick*.7f))));return root;
    }

    // ---- The two walls of rock
    static GameObject Boulder(string name,Vector3 at,float yaw,Vector3 scale,bool collide)
    {
        var g=Prop(name,collide?solid:dressing,at,yaw,1,false);g.transform.localScale=scale;var b=Bounds(g);g.transform.position+=new Vector3(at.x-b.center.x,at.y-b.min.y,at.z-b.center.z);g.name="Valley rock";if(name.StartsWith("Military"))foreach(var q in g.GetComponentsInChildren<Renderer>())q.sharedMaterials=q.sharedMaterials.Select(_=>Material("Valley rock",new Color(.47f,.455f,.43f))).ToArray();if(collide)foreach(var f in g.GetComponentsInChildren<MeshFilter>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;return g;
    }
    static void Rocks()
    {
        string[] big={"Military/SM_Env_Rock_06","Military/SM_Env_Rock_Flat_01","Military/SM_Env_Rock_05","Military/SM_Env_Rock_Flat_02"};int n=0;
        void Row(float x0,float x1,float z,float low,float high,float back){for(float x=x0;x<=x1;){string kind=big[n%4];float w=kind.EndsWith("Flat_02")?15.3f:kind.EndsWith("05")?6.7f:kind.EndsWith("06")?10.7f:9.4f,s=R(low,high)*(kind.EndsWith("05")?1.45f:1);Boulder(kind,new Vector3(Mathf.Min(x+w*s/2,x1),-.5f,z+R(-.6f,.6f)*back),dice.Next(4)*90+R(-14,14),new Vector3(s,s*R(1.35f,1.9f),s),false);x+=w*s*.72f;n++;}}
        // North side: three deep. Gaps for the stream and the road.
        Row(-30,92,92.4f,1.25f,1.55f,1);Row(-34,90,101,1.7f,2.2f,2);Row(110.6f,127,92.6f,1.25f,1.55f,1);Row(110,121,102,1.7f,2.2f,2);
        // Low rocks beside the road north: the camera looks over them.
        foreach(var (x,z,s) in new[]{(135.4f,91.6f,.62f),(141.4f,90.8f,.5f),(143.6f,96.6f,.45f),(136.6f,98.4f,.6f),(142.8f,103.6f,.42f),(136,106.4f,.6f),(143.2f,111,.5f)})Boulder("Military/SM_Env_Rock_06",new Vector3(x,-.4f,z),dice.Next(360),new Vector3(s,s*1.1f,s),false);Row(160.6f,186,92.6f,1.2f,1.5f,1);Row(163,190,104,1.7f,2.1f,2);
        // South side, lower, so the camera looks over it.
        Row(-20,93,-5.4f,.95f,1.2f,1);Row(110,172,-5.4f,.95f,1.2f,1);
        // East side, outside the fence.
        for(float z=2;z<38;z+=9)Boulder(big[n++%4],new Vector3(176.4f+R(-1,1),-.5f,z),R(0,360),new Vector3(1.3f,2,1.3f),false);for(float z=58;z<92;z+=9)Boulder(big[n++%4],new Vector3(176.4f+R(-1,1),-.5f,z),R(0,360),new Vector3(1.3f,2,1.3f),false);
        // Green hills behind.
        foreach(var (x,z,s,yaw) in new[]{(-60f,190f,6.2f,0f),(20,205,6.8f,90),(98,232,7.4f,40),(178,212,6.6f,200),(262,170,6.4f,120),(292,70,5.8f,30),(300,-40,6,75),(-130,120,5.6f,60),(228,120,4.2f,15),(-20,150,3.6f,140),(58,148,3.4f,10)})Boulder(x%4==0?"SM_Generic_Mountains_Grass_02":"SM_Generic_Mountains_Grass_01",new Vector3(x,-2,z),yaw,new Vector3(s,s*1.45f,s),false);
    }

    // ---- West: houses, seat, meeting house, pump shed
    static void Houses()
    {
        // Turned so that the lit fronts look at the camera, which stands in the west.
        P("Military/SM_Bld_Village_House_01",16,25,90,1.3f);P("Military/SM_Bld_Village_House_03",42.8f,22.6f,180,1.3f);P("Military/SM_Bld_Village_House_06",7.4f,12,180,1.3f);P("Military/SM_Bld_Village_House_02",25.6f,12.6f,90,1.3f);
        P("Well",35.6f,33.8f,0,1.05f);P("Military/SM_Prop_Cart_Wood_01",31,19.6f,24,1.35f);P("Military/SM_Prop_ClayJar_01",33.8f,28.8f,0,2.2f);P("Military/SM_Prop_Sack_Large_01",46.8f,30.2f,40,1.7f);
        // The watcher's seat, under a net with its open side to the meeting house.
        var net=P("Military/SM_Bld_CamoNet_Tent_02",54.2f,11.9f,12,1.75f,false);net.name="Watcher's net";Veil(net);var chair=P("Military/SM_Prop_Chair_Folding_01",52.9f,12.1f,90,1.9f,false);chair.name="Watcher's chair";var crate=P("Military/SM_Prop_Crate_Wood_01",52.7f,9.5f,8,1.9f,false);On("Military/SM_Prop_Stereo_01",crate,new Vector2(-.2f,0),70,1.8f).name="Watcher's radio";On("Military/SM_Item_Binoculars_01",crate,new Vector2(.45f,.1f),20,1.8f);
        // The old meeting house: roofless, with a broken west wall the watcher sees over.
        var plaster=Material("Plaster",new Color(.655f,.60f,.49f));var r=HouseRect;Wall("Meeting house south",r.xMin,r.yMin,r.xMax,r.yMin,High,plaster);Wall("Meeting house west, tall",r.xMin,18.4f,r.xMin,r.yMax,High,plaster);Wall("Meeting house west, broken",r.xMin,r.yMin,r.xMin,18.4f,1.15f,plaster);Wall("Meeting house north 1",r.xMin,r.yMax,66.2f,r.yMax,High,plaster);Wall("Meeting house north 2",70,r.yMax,73,r.yMax,High,plaster);Wall("Meeting house north 3",76.8f,r.yMax,r.xMax,r.yMax,High,plaster);Wall("Meeting house east 1",r.xMax,r.yMin,r.xMax,13,High,plaster);Wall("Meeting house east 2",r.xMax,17.4f,r.xMax,r.yMax,High,plaster);
        Box("Meeting house floor",dressing,new Vector3(r.center.x,.03f,r.center.y),new Vector3(r.width,.05f,r.height),Material("Old floor",new Color(.43f,.38f,.29f)));P("Military/SM_Prop_Table_01",70.4f,13.8f,90,1.9f);P("Military/SM_Prop_Chair_01",72.6f,14.6f,200,1.9f,false);P("Military/SM_Prop_Pot_Large_02",64.6f,19.8f,0,1.6f);P("Military/SM_Prop_Crate_Wood_01",76.8f,11.4f,20,1.8f);
        // The pump shed, open to the south.
        var shed=P("SM_Bld_WoodenShack_01",89.6f,26,180,1.62f);shed.name="Pump shed";P("Military/SM_Prop_Barrel_Stack_01",84.6f,12.4f,0,1.8f);P("Military/SM_Prop_WaterTank_01",84.2f,27.6f,0,1.35f);foreach(var (x,z,s) in new[]{(84.4f,32f,1.9f),(91.6f,33.4f,2),(95.2f,30.4f,1.8f)})Bush(x,z,s);
    }
    // Netting and tents hang over people: no collision, and the camera looks through.
    static void Veil(GameObject g){var b=Bounds(g);var root=Group("Camera volume / "+g.name,world);root.position=new Vector3(b.center.x,0,b.center.z);Occlude(root,new Bounds(Vector3.up*b.size.y/2,b.size),g.GetComponentsInChildren<Renderer>(),null);}
    static GameObject Bush(float x,float z,float s,bool collide=true){var g=P(Pick("SM_Env_Bush_01","SM_Env_Bush_03","SM_Env_Bush_01"),x,z,dice.Next(360),s,false);if(collide){var c=Group("Bush cover",solid);c.position=new Vector3(x,0,z);var b=c.gameObject.AddComponent<BoxCollider>();b.center=Vector3.up*1.4f;b.size=new Vector3(1.32f*s,2.8f,1.32f*s);g.transform.localScale=new Vector3(s,s*1.08f,s);}return g;}
    // A tent with open ends: two side walls of collision.
    static GameObject Tent(string name,float x,float z,float yaw,float scale,bool back=false)
    {
        var g=Prop(name,solid,new Vector3(x,0,z),0,scale,false);var size=Bounds(g).size;g.transform.rotation=Quaternion.Euler(0,yaw,0);var root=Group("Tent sides",solid);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));foreach(int s in new[]{-1,1}){var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(s*(size.x/2-.5f),2,0);c.size=new Vector3(1,4,size.z-.4f);}if(back){var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(0,2,size.z/2-.4f);c.size=new Vector3(size.x,4,.7f);}
        var cloth=Material("Cut tent",new Color(.46f,.38f,.27f));var parts=new List<(Vector3,Vector3)>{(new Vector3(-size.x/2+.4f,.35f,0),new Vector3(.4f,.7f,size.z)),(new Vector3(size.x/2-.4f,.35f,0),new Vector3(.4f,.7f,size.z))};if(back)parts.Add((new Vector3(0,.35f,size.z/2-.3f),new Vector3(size.x,.7f,.4f)));Occlude(root,new Bounds(Vector3.up*size.y/2,size),g.GetComponentsInChildren<Renderer>(),Low(root,cloth,parts.ToArray()));return g;
    }

    // ---- The field kitchen
    static GameObject trayTable;static Vector3 notePlace;static readonly List<Vector3> fires=new List<Vector3>();
    static void Kitchen()
    {
        Tent("Military/SM_Bld_Tent_Open_01",62.4f,59.6f,90,1.36f).name="Store tent";Tent("Military/SM_Bld_Tent_Cover_01",63.4f,37.6f,0,1.22f).name="Mess tent";var white=Tent("Military/SM_Bld_Tent_Refugee_01",78,72.4f,90,1.45f);white.name="Lowtide's tent";
        Container("green west","green",31.6f,54.4f,90);Container("blue","blue",61.6f,72.4f,90);
        var truck=P("Military/SM_Veh_Truck_01",76.6f,60.4f,90,1.7f);truck.name="Kitchen truck";
        P("Military/SM_Prop_WaterTank_05",48.6f,54.2f,0,1.6f);foreach(var (x,z) in new[]{(49.4f,40.2f),(49.6f,36.4f),(53,37.8f)})P("Military/SM_Prop_WaterTank_02",x,z,0,1.45f);
        // Two long tables: the trays on the first.
        trayTable=P("Military/SM_Prop_Table_03",73.4f,45.6f,0,1);trayTable.transform.localScale=new Vector3(2.7f,1.9f,1.9f);Refit(trayTable);P("Military/SM_Prop_Table_Outdoor_01",82.2f,45.6f,90,1.75f);
        float top=Bounds(trayTable).max.y;var tray=Material("Tray steel",new Color(.56f,.58f,.58f));var rice=Material("Meal bread",new Color(.78f,.52f,.24f));var greens=Material("Meal greens",new Color(.36f,.48f,.13f));var pale=Material("Meal rice",new Color(.86f,.78f,.56f));
        for(int i=0;i<6;i++){var t=Group(i==5?"Tray 6 / empty":"Tray "+(i+1),dressing);t.position=new Vector3(73.4f+(i-2.5f)*1.08f,top+.03f,45.6f);Box("Tray",t,Vector3.zero,new Vector3(.94f,.05f,1.2f),tray);foreach(int s in new[]{-1,1}){Box("Rim",t,new Vector3(s*.46f,.045f,0),new Vector3(.03f,.07f,1.2f),tray);Box("Rim",t,new Vector3(0,.045f,s*.59f),new Vector3(.94f,.07f,.03f),tray);}
            if(i<5){Box("Bread",t,new Vector3(-.2f,.1f,.3f),new Vector3(.4f,.15f,.42f),rice);Box("Greens",t,new Vector3(.24f,.09f,.3f),new Vector3(.34f,.13f,.42f),greens);Box("Rice",t,new Vector3(0,.08f,-.28f),new Vector3(.74f,.1f,.42f),pale);}}
        fires.Clear();foreach(var (x,z) in new[]{(74.6f,40.4f),(78.6f,40.8f),(82.6f,40.2f)}){P("Campfire",x,z,x*31,.95f);P("Military/SM_Prop_Pot_Large_01",x,z,0,1.15f,false).transform.position+=Vector3.up*.62f;fires.Add(new Vector3(x,.35f,z));}
        // Cartons north of the patrol line, sacks and crates round the edge.
        foreach(var (x,z,h) in new[]{(67.6f,53.4f,3),(69.8f,53.8f,2),(72.4f,53.2f,1),(74,54,2),(76.2f,53.2f,3),(78.4f,53.8f,1),(80.6f,53.4f,2),(54.6f,47.2f,2),(55.8f,46.4f,1),(56,32.6f,2)})Boxes(x,z,h,dice.Next(40));
        P("Military/SM_Prop_Barrel_Stack_01",92.4f,54,0,1.8f);P("Military/SM_Prop_Crate_Stack_01",93.2f,49.8f,0,1.55f);P("Military/SM_Prop_Barrel_Stack_01",88.4f,38,0,1.8f);P("Military/SM_Prop_Sack_Large_01",86,39.4f,0,1.8f);P("Military/SM_Prop_Sack_Large_01",85.4f,37.6f,70,1.8f);
        foreach(var (x,z) in new[]{(57.6f,52.5f),(86.8f,52.7f)})P("Military/SM_Prop_LightPole_01",x,z,180,.95f);
        // The hidden car.
        var car=P("Military/SM_Veh_SUV_01",88.8f,65.6f,74,1.55f);car.name="Hidden car";var net=P("Military/SM_Bld_CamoNet_Tent_03",88.8f,66,164,1.62f,false);net.name="Net over the hidden car";Veil(net);
        // The note on Lowtide's bed crate.
        P("Military/SM_Prop_Bed_Small_01",80.8f,73.6f,90,1.7f);var box=P("Military/SM_Prop_Crate_Wood_01",76.4f,74.6f,6,1.7f);var b=Bounds(box);notePlace=new Vector3(b.center.x,b.max.y+.02f,b.center.z);
    }
    static void Refit(GameObject g){var c=g.GetComponent<BoxCollider>();if(c==null)return;var f=g.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;c.center=f.center;c.size=f.size;var b=Bounds(g);g.transform.position+=Vector3.up*-b.min.y;}

    // ---- East of the stream
    static void EastSide()
    {
        // Three garden rows. Bushes, not trees, so the player is never lost behind them.
        foreach(var (z,x0,x1) in new[]{(9.2f,111.6f,132f),(17,113.4f,132.6f),(25.6f,113,125.4f)})for(float x=x0;x<=x1;x+=2.55f)Bush(x+R(-.2f,.2f),z+R(-.25f,.25f),R(1.75f,2));
        P("Military/SM_Prop_Pallet_01",110.4f,26.6f,20,1.6f,false);P("Military/SM_Prop_Crate_Wood_01",119.4f,9.4f,0,1.6f,false);P("Military/SM_Prop_Basket_01",136.4f,15.4f,0,1.6f);P("Military/SM_Prop_Basket_02",137.6f,16.8f,40,1.6f);
        // The barn: roofless, two doors.
        var mud=Material("Barn mud",new Color(.46f,.31f,.19f));var r=BarnRect;Wall("Barn south",r.xMin,r.yMin,r.xMax,r.yMin,High,mud);Wall("Barn east",r.xMax,r.yMin,r.xMax,r.yMax,High,mud);Wall("Barn west 1",r.xMin,r.yMin,r.xMin,30.4f,High,mud);Wall("Barn west 2",r.xMin,34.4f,r.xMin,r.yMax,High,mud);Wall("Barn north 1",r.xMin,r.yMax,137.6f,r.yMax,High,mud);Wall("Barn north 2",141.6f,r.yMax,r.xMax,r.yMax,High,mud);
        Box("Barn floor",dressing,new Vector3(r.center.x,.032f,r.center.y),new Vector3(r.width,.05f,r.height),Material("Barn floor",new Color(.34f,.285f,.19f)));var beams=Group("Barn beams",world);beams.position=new Vector3(r.center.x,0,r.center.y);foreach(float x in new[]{-4.4f,-.6f,3.4f})Box("Beam",beams,new Vector3(x,High+.12f,0),new Vector3(.34f,.34f,r.height+1.4f),Material("Beam wood",new Color(.27f,.17f,.10f)));Occlude(beams,new Bounds(Vector3.up*3,new Vector3(r.width+2,6,r.height+2)),beams.GetComponentsInChildren<Renderer>(),null);
        P("Campfire",141.4f,35,0,.6f,false);P("Military/SM_Prop_Crate_Stack_01",141.4f,29.8f,0,1.4f);P("Military/SM_Prop_Sack_Large_01",132,28.8f,20,1.6f);P("Military/SM_Prop_Sack_01",133.4f,28.6f,60,1.7f,false);
        Container("red","red",151.8f,27.6f,90);Container("yellow","yellow",151.8f,20.6f,90);P("Military/SM_Prop_WaterTank_02",146.6f,13.4f,0,1.4f);
        // Winch post.
        Container("green winch","green",124,77.6f,90);P("Military/SM_Bld_Plywood_Shed_Small_01",135.6f,77.2f,180,1.22f);P("Military/SM_Prop_Barrel_Stack_01",143,79.8f,0,1.8f);P("Military/SM_Prop_Crate_Stack_01",135,62.4f,0,1.5f);P("Military/SM_Prop_Crate_Stack_02",127.6f,72.2f,0,1.4f);P("Military/SM_Prop_Barrel_Stack_01",122.4f,62.6f,0,1.7f);P("Military/SM_Prop_LightPole_01",138.4f,74.2f,180,.95f);
        P("Military/SM_Prop_Crate_Stack_01",130.4f,53,0,1.5f);P("Military/SM_Prop_Crate_Stack_Cover_01",120.8f,38.2f,12,1.4f);P("Military/SM_Bld_GuardTower_01",163,56.2f,270,1.5f);
    }

    // ---- Fences, the east gate, the winch and the north gate
    static GameObject northBlock,roadBlock;static Transform[] northLeaves;static Transform winchCrank,closingTruck;static readonly Vector3 TruckTo=new Vector3(164.2f,0,44.2f),TruckFrom=new Vector3(196,0,45);
    static void Fence(float x0,float z0,float x1,float z1)
    {
        var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);float length=Vector3.Distance(a,b);int n=Mathf.Max(1,Mathf.RoundToInt(length/6));float yaw=Mathf.Abs(x1-x0)>.1f?0:90;
        for(int i=0;i<n;i++){var g=Fit("Military/SM_Prop_Fence_01",solid,Vector3.Lerp(a,b,(i+.5f)/n),new Vector3(length/n,4.6f,.35f),yaw);g.name="Valley fence";var bound=Bounds(g);var space=Group("Camera volume / fence",world);space.position=new Vector3(bound.center.x,0,bound.center.z);Occlude(space,new Bounds(Vector3.up*bound.size.y/2,bound.size),g.GetComponentsInChildren<Renderer>(),Low(space,Material("Cut fence",new Color(.30f,.32f,.32f)),(new Vector3(0,.25f,0),new Vector3(yaw==0?length/n:.16f,.5f,yaw==0?.16f:length/n))));}
    }
    static void Gates()
    {
        var steel=Material("Gate post",new Color(.19f,.21f,.24f));Fence(167,2,167,38);Fence(167,50,167,84.5f);Fence(136,85.6f,145.6f,85.6f);Fence(155,85.6f,167,85.6f);
        void Post(float x,float z)=>Box("Gate post",solid,new Vector3(x,2.9f,z),new Vector3(.7f,5.8f,.7f),steel,true);
        // East gate. Open and empty until the truck comes.
        Post(167,38.4f);Post(167,49.6f);foreach(var (z,yaw) in new[]{(38.6f,0f),(49.4f,0f)})Fit("Military/SM_Prop_Fence_Gate_01",dressing,new Vector3(169.9f,0,z),new Vector3(5.2f,4.4f,.3f),yaw,false).name="East gate leaf, open";
        roadBlock=Group("The road closes / truck, barriers and bar",walls).gameObject;closingTruck=Group("Closing truck",roadBlock.transform);closingTruck.position=TruckTo;var t=Prop("Military/SM_Veh_Truck_01",closingTruck,TruckTo,0,1.7f,false);t.transform.position+=new Vector3(TruckTo.x-Bounds(t).center.x,0,TruckTo.z-Bounds(t).center.z);foreach(var q in t.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;
        var stop=Group("Shut road",roadBlock.transform);stop.position=new Vector3(165,0,44);var c=stop.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*2;c.size=new Vector3(5.2f,4,12.4f);var o=stop.gameObject.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=c.center;o.size=c.size;o.carving=true;o.carveOnlyStationary=false;
        foreach(float z in new[]{39.8f,47.2f})for(int i=0;i<2;i++){var g=Prop("Military/SM_Prop_Barrier_01",roadBlock.transform,new Vector3(156.4f+.05f*i,0,z+i*3.7f-1.4f),i*6,1.7f,true);foreach(var q in g.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;var n=g.AddComponent<NavMeshObstacle>();n.carving=true;n.carveOnlyStationary=false;}
        var red=Material("Gate red",new Color(1,.16f,.10f),true);var bar=Box("Red bar",roadBlock.transform,new Vector3(167.2f,1.6f,44),new Vector3(.24f,.24f,10.6f),red);bar.isStatic=false;var lamp=Group("Road lamp",roadBlock.transform).gameObject.AddComponent<Light>();lamp.transform.position=new Vector3(161,4.6f,44);lamp.type=LightType.Point;lamp.color=new Color(1,.2f,.12f);lamp.intensity=16;lamp.range=13;lamp.shadows=LightShadows.None;roadBlock.SetActive(false);
        // North gate, worked by the winch.
        Post(146,85.6f);Post(154.6f,85.6f);var shut=Group("North gate shut",walls);shut.position=new Vector3(150.3f,0,85.6f);var k=shut.gameObject.AddComponent<BoxCollider>();k.center=Vector3.up*2.3f;k.size=new Vector3(8.2f,4.6f,.4f);var hole=shut.gameObject.AddComponent<NavMeshObstacle>();hole.shape=NavMeshObstacleShape.Box;hole.center=k.center;hole.size=new Vector3(8.8f,4.6f,1.6f);hole.carving=true;hole.carveOnlyStationary=false;northBlock=shut.gameObject;
        northLeaves=new Transform[2];for(int s=0;s<2;s++){var hinge=Group("North gate leaf "+s,walls);hinge.position=new Vector3(s==0?146.4f:154.2f,0,85.6f);var leaf=Fit("Military/SM_Prop_Fence_Gate_01",hinge,new Vector3(s==0?148.3f:152.3f,0,85.6f),new Vector3(3.8f,4.4f,.3f),0,false);foreach(var q in leaf.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;northLeaves[s]=hinge;}
        // The winch: frame, drum, crank, and the cable to the gate.
        var w=Group("Winch",solid);w.position=new Vector3(142,0,70.6f);w.rotation=Quaternion.Euler(0,14,0);var wood=Material("Beam wood",new Color(.27f,.17f,.10f));foreach(int s in new[]{-1,1}){Box("Frame",w,new Vector3(0,.95f,s*.95f),new Vector3(.3f,1.9f,.3f),wood);Box("Foot",w,new Vector3(0,.12f,s*.95f),new Vector3(1.7f,.24f,.34f),wood);}
        winchCrank=Group("Crank",w);winchCrank.localPosition=new Vector3(0,1.55f,0);var drum=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(drum.GetComponent<Collider>());drum.name="Drum";drum.transform.SetParent(winchCrank,false);drum.transform.localRotation=Quaternion.Euler(90,0,0);drum.transform.localScale=new Vector3(.8f,.78f,.8f);drum.GetComponent<Renderer>().sharedMaterial=Material("Winch rope",new Color(.40f,.33f,.22f));
        winchCrank.localRotation=Quaternion.identity;foreach(int s in new[]{-1,1}){Box("Crank arm",winchCrank,new Vector3(0,s*.3f,s*1.2f),new Vector3(.12f,.7f,.12f),steel);Box("Crank grip",winchCrank,new Vector3(0,s*.62f,s*1.45f),new Vector3(.14f,.14f,.55f),steel);}foreach(var q in winchCrank.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;var body=w.gameObject.AddComponent<BoxCollider>();body.center=Vector3.up;body.size=new Vector3(1.4f,2,2.6f);
        var from=new Vector3(142.2f,1.7f,71.6f);var to=new Vector3(146,4.9f,85.2f);var rope=Box("Winch cable",dressing,(from+to)/2,new Vector3(.08f,.08f,Vector3.Distance(from,to)),steel);rope.transform.rotation=Quaternion.LookRotation(to-from);
    }

    // ---- Shelters: a yellow frame on the ground and something to hide behind.
    static Transform shelterMarks;static Transform[] shelterPoints;
    static void Shelters()
    {
        shelterMarks=Group("Shelter marks / shown while leading Lowtide",world);shelterPoints=new Transform[ShelterAt.Length];var yellow=Material("Shelter yellow",new Color(1,.80f,.34f),true);
        for(int i=0;i<ShelterAt.Length;i++){var p=Group("Shelter "+(i+1),shelterMarks);p.SetPositionAndRotation(ShelterAt[i].at,Quaternion.Euler(0,ShelterAt[i].yaw,0));shelterPoints[i]=p;foreach(int s in new[]{-1,1}){foreach(var g in new[]{Box("Mark",p,new Vector3(s*1.15f,.05f,0),new Vector3(.16f,.03f,2.46f),yellow),Box("Mark",p,new Vector3(0,.05f,s*1.15f),new Vector3(2.46f,.03f,.16f),yellow)}){g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}}}
        // 1: bank west of the ford. 2: end of the garden rows. 3: under the third row. 4: north of the road. 5: beside the road, below the bridge route. 6 and 7: on the way north.
        Bush(92.4f,8.6f,1.9f);Bush(95,7.6f,1.8f);Bush(91.8f,11.2f,1.7f);
        P("Military/SM_Prop_Crate_Stack_01",111,20.4f,0,1.35f);
        Bush(127.6f,21.6f,1.9f);
        Bush(112.2f,56.6f,1.9f);Bush(114.8f,55.4f,2);Bush(117.2f,56.8f,1.9f);Bush(117.6f,59.4f,1.8f);
        Bush(124,41.8f,1.8f);Bush(126.6f,42,1.9f);Bush(129.2f,41.8f,1.8f);
        P("Military/SM_Prop_Crate_Stack_01",145.2f,50.2f,0,1.5f);P("Military/SM_Prop_Barrel_Stack_01",142.4f,51.4f,0,1.7f);
        P("Military/SM_Prop_Crate_Stack_01",143.8f,74,0,1.4f);Bush(146.2f,73.2f,1.7f);
        shelterMarks.gameObject.SetActive(false);
    }

    // ---- Everything else
    static GameObject P(string name,float x,float z,float yaw=0,float scale=F,bool collide=true)
    {
        var g=Prop(name,collide?solid:dressing,new Vector3(x,0,z),yaw,scale,collide);var b=Bounds(g);
        if(collide&&b.size.y>3.6f){var root=Group("Camera volume / "+name,world);root.position=new Vector3(b.center.x,0,b.center.z);var v=new Bounds(new Vector3(0,b.size.y/2,0),b.size);Occlude(root,v,g.GetComponentsInChildren<Renderer>(),Low(root,Material("Cut prop",new Color(.38f,.36f,.31f)),(new Vector3(0,.35f,0),new Vector3(b.size.x,.7f,b.size.z))));}
        return g;
    }
    static GameObject On(string name,GameObject under,Vector2 offset,float yaw=0,float scale=F){var b=Bounds(under);return Prop(name,dressing,new Vector3(b.center.x+offset.x,b.max.y+.005f,b.center.z+offset.y),yaw,scale,false);}
    static readonly System.Random dice=new System.Random(23);static float R(float a,float b)=>Mathf.Lerp(a,b,(float)dice.NextDouble());static T Pick<T>(params T[] a)=>a[dice.Next(a.Length)];
    static void Boxes(float x,float z,int high,float yaw=0){for(int i=0;i<high;i++)Prop("Box_02",i==0?solid:dressing,new Vector3(x+R(-.05f,.05f),i*.84f,z+R(-.05f,.05f)),yaw+R(-9,9),2.9f,i==0);}
    static readonly Dictionary<string,Color> paints=new Dictionary<string,Color>{{"blue",new Color(.17f,.30f,.45f)},{"green",new Color(.24f,.31f,.18f)},{"red",new Color(.47f,.17f,.14f)},{"yellow",new Color(.80f,.55f,.17f)}};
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
    static GameObject exitCar;
    static void Scatter()
    {
        exitCar=P("Military/SM_Veh_SUV_01",156.8f,106.4f,8,1.55f);exitCar.name="Ahmed's car";
        // Trees only at the edges, where nobody has to hide.
        foreach(var (n,x,z,s) in new[]{("Military/SM_Env_Tree_02",12f,80f,1.5f),("Military/SM_Env_Tree_Round_01",-6,80.6f,1.6f),("Military/SM_Env_Tree_01",24,81.4f,1.5f),("Military/SM_Env_Tree_03",56,82,1.4f),("Military/SM_Env_Tree_02",110.6f,79.6f,1.4f),("Military/SM_Env_Tree_Round_01",118,83,1.4f),("Military/SM_Env_Tree_01",163,79.6f,1.5f),("Military/SM_Env_Tree_Round_01",162.6f,8,1.5f),("Military/SM_Env_Tree_02",158,4.6f,1.5f),("Military/SM_Env_Tree_03",142,4.4f,1.4f),("Military/SM_Env_Tree_01",32,3.6f,1.4f),("Military/SM_Env_Tree_02",82,4.4f,1.4f),("Military/SM_Env_Tree_Round_01",-7,30,1.5f),("Military/SM_Env_Tree_02",-9,8,1.5f)}){var g=P(n,x,z,dice.Next(360),s,false);var c=Group("Tree trunk",solid);c.position=new Vector3(x,0,z);var b=c.gameObject.AddComponent<BoxCollider>();b.center=Vector3.up*2;b.size=new Vector3(.9f,4,.9f);Veil(g);}
        foreach(var (x,z,s) in new[]{(4f,60f,1.9f),(6.6f,58.8f,1.8f),(14.6f,57.4f,1.9f),(19.6f,54.2f,1.7f),(23.4f,37.4f,1.8f),(45.6f,33,1.8f),(48,30.2f,1.7f),(56.6f,24.8f,1.9f),(59,25.8f,1.8f),(48.2f,14.4f,1.8f),(48.4f,8.6f,1.7f),(83.4f,34,1.8f),(97.4f,57,1.7f),(95.6f,60.4f,1.6f),(109.4f,52,1.8f),(108.8f,37,1.8f),(111.4f,34.8f,1.8f),(148,60.8f,1.8f),(153.8f,58.2f,1.8f),(154.6f,72,1.8f),(139.6f,57.4f,1.9f),(137,56.6f,1.7f),(72.8f,79.6f,1.8f),(90.6f,77.6f,1.8f)})Bush(x,z,s);
        // Loose rocks and small green things inside the valley, none on a path.
        foreach(var (x,z,s) in new[]{(11.6f,40.2f,1.1f),(-4,56,1.3f),(20.4f,81,1.2f),(58.6f,4.6f,1),(86.4f,5.4f,1.1f),(114.6f,4.8f,1),(137.4f,21.6f,.9f),(160.4f,34.6f,1.1f),(110.4f,71.6f,1.1f),(158.6f,60.6f,1)}){var g=Boulder("Military/SM_Env_Rock_03",new Vector3(x,-.2f,z),dice.Next(360),Vector3.one*s*1.3f,true);}
        for(int i=0;i<230;i++){float x=R(-14,165),z=R(3,84);if(Mathf.Abs(x-101.3f)<5.6f||Mathf.Abs(z-44.6f)<6||x>146&&x<155&&z>44||HouseRect.Contains(new Vector2(x,z))||BarnRect.Contains(new Vector2(x,z))||new Vector2(x-70,z-46).magnitude<24)continue;P(Pick("Military/SM_Env_Grass_01","Military/SM_Env_Grass_02","Military/SM_Env_Grass_01","Military/SM_Env_Plant_01","Military/SM_Env_Fern_01","Military/SM_Env_Flowers_01"),x,z,dice.Next(360),R(.8f,1.3f),false).transform.position+=Vector3.up*(new Vector2((x-37)/11.8f,(z-68)/10.2f).magnitude<1?-9:0);}
        foreach(int s in new[]{-1,1})for(float z=4;z<84;z+=R(3.4f,6.4f)){if(Mathf.Abs(z-13.4f)<3.4f||Mathf.Abs(z-44.6f)<7)continue;P(Pick("Military/SM_Env_Fern_01","Military/SM_Env_Plant_Tall_01","Military/SM_Env_Plant_03","Military/SM_Env_Tree_Bush_01"),Mid(z)+s*(Half+1),z,dice.Next(360),R(.9f,1.3f),false);}
        // Far trees beyond the rocks.
        var spots=new List<Vector3>();for(int i=0;i<260;i++){var p=new Vector3(R(-90,270),-.1f,R(-95,170));if(p.x>-26&&p.x<190&&p.z>-14&&p.z<112||Mathf.Abs(p.x-101)<9||p.x>140&&p.x<160&&p.z>60||p.z>34&&p.z<56||p.x<-14&&p.z>62&&p.z<90||spots.Any(q=>Vector3.Distance(p,q)<13))continue;spots.Add(p);P(Pick("Military/SM_Env_Tree_Round_01","Military/SM_Env_Tree_02","Military/SM_Env_Tree_01","Military/SM_Env_Tree_03","Military/SM_Env_Bush_Large_03"),p.x,p.z,dice.Next(360),R(1.2f,1.8f),false);}
    }
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(20,0,38.4f),new Vector3(0,0,2.8f),90),(new Vector3(50.6f,0,62.2f),new Vector3(0,0,-2.8f),90),(new Vector3(70,0,26.2f),new Vector3(2.8f,0,0),0),(new Vector3(110,0,63.4f),new Vector3(0,0,-2.8f),90),(new Vector3(162,0,24),new Vector3(0,0,-2.8f),90),(new Vector3(135,0,81.6f),new Vector3(2.8f,0,0),0)};
    static void Hiding()
    {
        for(int i=0;i<6;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.Euler(0,HidingPlaces[i].yaw,0));crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }

    // ---- First light: a low warm sun, long shadows, mist between the rocks.
    static Light Lamp(string name,Vector3 at,Color color,float intensity,float range,bool spot=false,float angle=110)
    {
        var l=Group(name,world).gameObject.AddComponent<Light>();l.transform.position=at;l.type=spot?LightType.Spot:LightType.Point;if(spot){l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=angle;l.innerSpotAngle=angle*.35f;}l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Dawn sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(27,-38,0);sun.color=new Color(1,.91f,.77f);sun.intensity=2.35f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;RenderSettings.sun=sun;
        for(int i=0;i<fires.Count;i++){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonMilitary/Prefabs/FX/FX_Fire_Small_01.prefab"),dressing);g.transform.position=fires[i];g.transform.localScale=Vector3.one*.8f;foreach(var l in g.GetComponentsInChildren<Light>())l.enabled=false;}Lamp("Kitchen fire glow",new Vector3(78.6f,2.4f,40.4f),new Color(1,.58f,.26f),10,11);
        foreach(var l in world.GetComponentsInChildren<Light>(true).Where(l=>l!=sun))l.shadows=LightShadows.None;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.0033f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Voicebox dawn sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Voicebox dawn sky.mat");}
        sky.SetColor("_Zenith",new Color(.44f,.60f,.68f));sky.SetColor("_Shade",new Color(.60f,.68f,.70f));sky.SetColor("_Lit",new Color(.90f,.86f,.76f));sky.SetColor("_Glow",new Color(.95f,.86f,.68f));sky.SetFloat("_Cover",.34f);sky.SetFloat("_Scale",.12f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.74f,.82f,.86f);RenderSettings.ambientEquatorColor=new Color(.62f,.66f,.60f);RenderSettings.ambientGroundColor=new Color(.24f,.27f,.18f);
        string path=Folder+"/Voicebox grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Campaign grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(new Color(1,.985f,.95f));c.postExposure.Override(.16f);c.saturation.Override(-6);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(2);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.gameObject.layer=0;volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;
        foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=RenderSettings.fogColor;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }

    // ---- Navigation: the north gate and the closing road are baked open; each carves its own opening.
    static void Bake()
    {
        Physics.SyncTransforms();var surface=environment.GetComponent<NavMeshSurface>();surface.RemoveData();surface.enabled=true;foreach(var s in environment.GetComponents<NavMeshSurface>().Where(s=>s!=surface))s.enabled=false;northBlock.SetActive(false);roadBlock.SetActive(false);
        foreach(var t in solid.Cast<Transform>().Concat(walls.Cast<Transform>()).Where(t=>!t.name.StartsWith("Ground /"))){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.17f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Voicebox NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/VoiceNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var v=NavMesh.CalculateTriangulation().vertices;File.WriteAllText(Evidence+"/navigation.txt","vertices "+v.Length+" y "+v.Min(p=>p.y)+".."+v.Max(p=>p.y)+"\n");
        foreach(var (n,p) in ShelterAt.Select((p,i)=>("shelter "+(i+1),p.at)).Concat(new[]{("lookout",LookoutAt),("seat",SeatAt),("hidden car",HiddenCarAt),("trays",TraysAt),("meeting point",MeetAt),("note",NoteAt),("barn",BarnAt),("winch",WinchAt),("car",Car),("meeting house",new Vector3(68,0,18))})){string at;try{at=Floor(p).ToString("F2");}catch(Exception e){at="NONE "+e.Message;}File.AppendAllText(Evidence+"/navigation.txt",n+" "+p.ToString("F1")+" → "+at+"\n");}
        northBlock.SetActive(true);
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
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(80,68,-58),new Vector3(82,0,38),false,0,62);RenderSettings.fog=false;Capture("after-map",new Vector3(78,180,46),new Vector3(78,0,46),true,64);RenderSettings.fog=fog;CaptureLook();
    }
    static void CaptureLook()
    {
        foreach(var (n,p) in new[]{("start",Start),("lookout",LookoutAt+Vector3.up*2),("houses",new Vector3(31,0,32)),("seat",SeatAt),("meeting-house",new Vector3(68,0,17)),("kitchen",new Vector3(72,0,49)),("hidden-car",HiddenCarAt),("note",NoteAt),("meet",MeetAt),("ford",new Vector3(101,0,13.4f)),("bridge",new Vector3(101,0,44)),("garden",ShelterAt[1].at),("barn",BarnAt),("shelter-3",ShelterAt[2].at),("shelter-4",ShelterAt[3].at),("shelter-5",ShelterAt[4].at),("shelter-6",ShelterAt[5].at),("winch",WinchAt),("north-gate",new Vector3(150,0,82)),("car",Car)}){
            // Same angle as the tap-to-move camera, with the walls it would open taken away.
            var eye=p+new Vector3(-14,17,0);var hidden=new List<MissionOccluders.Entry>();foreach(var e in occluders.Count>0?occluders:All<MissionOccluders>().SelectMany(o=>o.entries).ToList()){if(e.space==null)continue;if(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f)){hidden.Add(e);foreach(var r in e.shell)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}}
            Capture("look-"+n,eye,p+Vector3.up*1.4f,false,0,56);foreach(var e in hidden){foreach(var r in e.shell)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}}
    }
}
