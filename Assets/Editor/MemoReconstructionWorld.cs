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

// The correspondence office. X runs east and Z north from the south-west corner of the building, exactly as in the brief.
public static partial class MemoReconstruction
{
    const float K=3,F=1.9f,High=9,GroundY=0;
    static readonly Vector3 Start=new Vector3(-8.5f,0,9.5f),Index=new Vector3(8,0,67.2f),Seal=new Vector3(63.6f,0,58),RecordsDoor=new Vector3(64.6f,0,63.75f),SouthDoor=new Vector3(108.75f,0,40.6f),Letter=new Vector3(104,0,65.9f),Copier=new Vector3(118.5f,0,33.6f),Exit=new Vector3(186,0,14),StoreExit=new Vector3(124.4f,0,3.75f);

    // ---- Small building blocks
    static Material Material(string name,Color color,bool unlit=false,bool twoSided=false,float glow=0)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.08f);if(twoSided)m.SetFloat("_Cull",0);if(glow>0){m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;m.SetColor("_EmissionColor",color*glow);}EditorUtility.SetDirty(m);return m;
    }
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
    static void Cube(List<Vector3> v,List<int> t,Vector3 c,Vector3 s)
    {
        foreach(var n in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){var a=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var b=Vector3.Cross(n,a);int k=v.Count;foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})v.Add(c+Vector3.Scale(n+a*x+b*y,s*.5f));t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
    }
    static TextMeshPro Words(string text,Transform parent,Vector3 position,Quaternion rotation,Vector2 size,float fontSize,Color color)
    {
        var go=Group("Text / "+text.Split('\n')[0],parent);var t=go.gameObject.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=fontSize;t.alignment=TextAlignmentOptions.Center;t.color=color;t.fontStyle=FontStyles.Bold;t.rectTransform.sizeDelta=size;t.enableWordWrapping=false;t.transform.SetPositionAndRotation(position,rotation);return t;
    }
    static readonly List<MissionOccluders.Entry> occluders=new List<MissionOccluders.Entry>();
    static void Occlude(Transform space,Bounds volume,IEnumerable<Renderer> shell,GameObject outline)
    {
        var rs=shell.Where(r=>r!=null).ToArray();foreach(var r in rs)r.gameObject.isStatic=false;occluders.Add(new MissionOccluders.Entry{space=space,volume=volume,shell=rs,outline=outline});
    }
    static GameObject Low(Transform root,params (Vector3 c,Vector3 s)[] parts)
    {
        var low=Group("Low outline while the camera looks through",root);var m=Material("Cut wall",new Color(.62f,.64f,.7f));foreach(var (c,s) in parts){var b=Box("Edge",low,c,s,m);b.isStatic=false;b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}low.gameObject.SetActive(false);return low.gameObject;
    }

    // ---- Commands
    static partial void Run(string command)
    {
        if(command=="build")Build();else if(command=="capture"){Open();CaptureFinal();}else if(command=="look"){Open();CaptureLook();}else if(command=="roof")AddRoof();else RunMission(command);
    }
    static partial void RunMission(string command);
    // Adds the roof to the scene as it stands, keeping later hand edits such as each guard's takedown setting.
    static void AddRoof(){for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)Require(!UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty,"The open scene has unsaved changes; not touching it.");Open();Roof();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    const string BaseScene="Library/MemoRecovery/user-base.unity",BuiltHash="Library/MemoRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Memo scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform environment,legacy,walls;
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();doors.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            legacy=Group(Legacy,null);environment=All<NavMeshSurface>().Single().transform;PutOldOfficeAway();
            world=Group(World,environment);world.position=Vector3.zero;walls=Group("Walls and doors",world);solid=Group("Furniture and props with collision",world);dressing=Group("Dressing without collision",world);
            Ground();Floors();Shell();Furnish();Records();Yard();Street();Hiding();Lighting();Bake();
            var guards=Patrols();BuildMission(All<PlayerScript>().Single(),guards);Roof();
            foreach(var d in doors){d.blocker.SetActive(d.shut);d.leaf.localRotation=Quaternion.Euler(0,d.shut?0:OpenYaw,0);}
            Save();File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureFinal();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static readonly List<NPCController> crew=new List<NPCController>();
    // The old rooms stay in the file, switched off, so nothing of the original level is lost.
    static void PutOldOfficeAway()
    {
        foreach(var t in environment.Cast<Transform>().ToArray())t.SetParent(legacy,true);environment.SetPositionAndRotation(Vector3.zero,Quaternion.identity);environment.localScale=Vector3.one;
        var post=Named("Enemy");crew.Clear();var all=All<NPCController>().ToArray();crew.AddRange(all.Take(12));foreach(var g in crew)g.transform.SetParent(post,true);foreach(var t in post.Cast<Transform>().Where(t=>t.GetComponent<NPCController>()==null||!crew.Contains(t.GetComponent<NPCController>())).ToArray())t.SetParent(legacy,true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Collectibles","MissionObjective","Waypoint Manager"};
        foreach(var r in SceneManagerRoots())if(r!=legacy&&r!=environment&&!keep.Contains(r.name)&&!Enumerable.Range(1,5).Any(i=>r.name.EndsWith("BodyHide - 0"+i)))r.SetParent(legacy,true);
        int k=0;foreach(var c in Named("Collectibles").Cast<Transform>().ToArray()){var at=new[]{new Vector3(3,1.9f,20),new Vector3(100.4f,1.9f,2.4f),new Vector3(133,1.9f,9)};if(k<3){c.gameObject.SetActive(true);c.position=at[k++];}else c.SetParent(legacy,true);}
        legacy.gameObject.SetActive(false);
    }
    static IEnumerable<Transform> SceneManagerRoots()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray();

    // ---- Ground
    static readonly (float x0,float x1,float z0,float z1,int floor,string name)[] Rooms={(0,22.5f,7.5f,22.5f,2,"Break room"),(22.5f,60,0,22.5f,1,"Lobby"),(0,60,22.5f,60,7,"Administrative floor"),(0,22.5f,60,75,8,"Director's office"),(22.5f,60,60,75,9,"Meeting room"),(60,67.5f,7.5f,82.5f,3,"Glass corridor"),(67.5f,127.5f,37.5f,82.5f,4,"Records room"),(67.5f,97.5f,0,37.5f,5,"Mail hall"),(97.5f,127.5f,0,15,2,"Storeroom"),(97.5f,127.5f,15,37.5f,9,"Copy room")};
    static bool Inside(float x,float z)=>Rooms.Any(r=>x>r.x0&&x<r.x1&&z>r.z0&&z<r.z1);
    const float West=-18,North=90,Kerb=-14,YardEast=175.5f,FarEast=202.5f;
    static void Ground()
    {
        // Collision only where people may walk; the picture carries on into the fog.
        void Walk(string n,float x0,float x1,float z0,float z1){var g=Group("Ground / "+n,solid).gameObject;g.transform.position=new Vector3((x0+x1)/2,-.5f,(z0+z1)/2);g.AddComponent<BoxCollider>().size=new Vector3(x1-x0,1,z1-z0);}
        Walk("office and street front",West,129,Kerb,North);Walk("burn yard",129,FarEast-3,0,North);
        var tones=new[]{.33f,.36f,.385f,.415f}.Select((v,i)=>Material("Paving "+i,new Color(v*.94f,v*.98f,v*1.06f))).ToArray();var gap=Material("Paving joint",new Color(.115f,.125f,.14f));var random=new System.Random(5);var root=Group("Paving",dressing);int n=0;
        for(float cx=-22.5f;cx<FarEast;cx+=15)for(float cz=-15;cz<105;cz+=15){
            var v=new List<Vector3>();var t=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<2;i++)for(int j=0;j<2;j++){float x=cx+i*7.5f+3.75f,z=cz+j*7.5f+3.75f;if(Inside(x,z)||z<Kerb||x>FarEast||x>YardEast+3&&(z>30||z<0))continue;Cube(v,t[random.Next(4)],new Vector3(x,-.14f,z),new Vector3(7.4f,.2f,7.4f));Cube(v,t[4],new Vector3(x,-.2f,z),new Vector3(7.5f,.2f,7.5f));}
            if(v.Count>0)MeshObject("Paving slab "+n,root,SaveMesh("MemoPaving"+n++,v,t),tones.Concat(new[]{gap}).ToArray());}
        var land=Box("Ground beyond the paving",dressing,new Vector3(90,-.8f,40),new Vector3(900,.8f,700),Material("Night ground",new Color(.13f,.165f,.15f)));land.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Floors()
    {
        var root=Group("Floors",dressing);
        foreach(var r in Rooms)for(float x=r.x0+3.75f;x<r.x1;x+=7.5f)for(float z=r.z0+3.75f;z<r.z1;z+=7.5f)Prop("Floor"+r.floor+"_01",root,new Vector3(x,-.6f,z),0,K,false).name=r.name+" floor";
    }

    // ---- Roof. Seen only during the opening: the cinematic controller switches it on, then off when the cutscene ends or is skipped.
    const string RoofName="Roof / opening cutscene only";
    static void Roof()
    {
        world=Named(World);var cine=All<MissionCinematicController>().Single();Require(cine.openingScenery==null||cine.openingScenery.name==RoofName,"Opening scenery slot is free");
        if(cine.openingScenery!=null)Object.DestroyImmediate(cine.openingScenery);var root=Group(RoofName,world);
        foreach(var r in Rooms)for(float x=r.x0+3.75f;x<r.x1;x+=7.5f)for(float z=r.z0+3.75f;z<r.z1;z+=7.5f)Prop("Ceiling1_01",root,new Vector3(x,High+.03f,z),0,K,false).name=r.name+" ceiling";
        // A slab with an overhanging edge closes the top from outside.
        var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>()};const float Out=.9f,Base=High+.34f,Tall=1.1f;
        for(float x=3.75f;x<127.5f;x+=7.5f)for(float z=3.75f;z<82.5f;z+=7.5f){
            if(!Inside(x,z))continue;Cube(v,t[0],new Vector3(x,Base+.2f,z),new Vector3(7.5f,.4f,7.5f));
            foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}){
                if(Inside(x+d.x*7.5f,z+d.z*7.5f))continue;var side=new Vector3(Mathf.Abs(d.z),0,Mathf.Abs(d.x));float lo=3.75f,hi=3.75f;
                // The runs along X fill the outer corners; pieces only ever meet, never overlap.
                if(side.x>0){if(!Inside(x-7.5f,z)&&!Inside(x-7.5f,z+d.z*7.5f))lo+=Out;if(!Inside(x+7.5f,z)&&!Inside(x+7.5f,z+d.z*7.5f))hi+=Out;}
                Cube(v,t[1],new Vector3(x,High-.12f+Tall/2,z)+d*(3.75f+Out/2)+side*((hi-lo)/2),new Vector3(Out,Tall,Out)+side*(lo+hi-Out));}
        }
        // Cube() winds its faces inwards; the roof has to be seen from outside.
        foreach(var faces in t)for(int i=0;i<faces.Count;i+=3)(faces[i],faces[i+1])=(faces[i+1],faces[i]);
        MeshObject("Roof slab and edge",root,SaveMesh("MemoRoof",v,t),Material("Roof slab",new Color(.2f,.22f,.26f)),Material("Roof edge",new Color(.3f,.33f,.39f))).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        foreach(var c in root.GetComponentsInChildren<Transform>(true))c.gameObject.isStatic=false;
        root.gameObject.SetActive(false);cine.openingScenery=root.gameObject;cine.keepOpeningSceneryEnabled=false;
    }

    // ---- Walls. One camera volume for each 7.5-unit module.
    sealed class Door{public string id;public Transform leaf,root;public GameObject blocker;public bool shut;}
    static readonly List<Door> doors=new List<Door>();
    static Transform Wall(string kind,float x,float z,bool alongX)
    {
        var root=Group("Wall "+kind+" "+x+","+z,walls);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,alongX?0:90,0));bool glass=kind=="glass",door=kind.StartsWith("door"),street=kind.StartsWith("doorstreet");
        GameObject Part(string name,float back=0){var g=Prop(name,root,Vector3.zero,0,K,false);g.transform.localPosition=new Vector3(0,g.transform.position.y,back);g.transform.localRotation=Quaternion.identity;return g;}
        var wall=Part(glass?"GlassPartition_02":door?"Wall1_02":kind=="win"?"Wall1_03":kind=="wide"?"Wall1_04":"Wall1_01");
        if(kind=="win"||kind=="wide")Part(kind=="win"?"Window2_01":"Window2_02");
        void Solid(float cx,float width){var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(cx,High/2,0);c.size=new Vector3(width,High,.5f);}
        if(glass)foreach(var pane in root.GetComponentsInChildren<Renderer>())pane.sharedMaterials=pane.sharedMaterials.Select(m=>m!=null&&m.name=="LowPolyOffice_WINDOWS"?Glass(m):m).ToArray();
        var volume=new Bounds(new Vector3(0,(glass?8.4f:High)/2,0),new Vector3(16,glass?8.4f:High,.6f));
        if(!door){Solid(0,7.5f);Occlude(root,volume,root.GetComponentsInChildren<Renderer>(),Low(root,(new Vector3(0,.4f,0),new Vector3(7.5f,.8f,.34f))));return root;}
        foreach(int s in new[]{-1,1})Solid(s*2.65f,2.2f);
        var frame=Part(street?"StreetDoorFrame_02":"DoorFrame_02");frame.name="Door frame";var leaf=frame.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Door1_"));
        var handle=frame.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("DoorHandle"));if(!handle.IsChildOf(leaf))handle.SetParent(leaf,true);
        Occlude(root,volume,root.GetComponentsInChildren<Renderer>(),Low(root,(new Vector3(-2.65f,.4f,0),new Vector3(2.2f,.8f,.34f)),(new Vector3(2.65f,.4f,0),new Vector3(2.2f,.8f,.34f))));
        var blocker=Group("Shut door",root);blocker.localPosition=new Vector3(0,3.4f,0);blocker.gameObject.AddComponent<BoxCollider>().size=new Vector3(3.2f,6.8f,.4f);var carve=blocker.gameObject.AddComponent<NavMeshObstacle>();carve.shape=NavMeshObstacleShape.Box;carve.size=new Vector3(3.4f,6.8f,1.2f);carve.carving=true;carve.carveOnlyStationary=false;blocker.gameObject.SetActive(false);
        doors.Add(new Door{id=x+","+z,root=root,leaf=leaf,blocker=blocker.gameObject,shut=kind.EndsWith("shut")});return root;
    }
    static Material Glass(Material source){var path=Folder+"/Office glass.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(source);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(source);m.color=new Color(.13f,.38f,.85f,.55f);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",m.color);EditorUtility.SetDirty(m);return m;}
    static Door DoorAt(float x,float z)=>doors.Single(d=>Vector2.Distance(new Vector2(d.root.position.x,d.root.position.z),new Vector2(x,z))<.1f);
    static void Shell()
    {
        void Row(bool alongX,float line,float first,string kinds){int i=0;foreach(var c in kinds){float at=first+3.75f+7.5f*i++;string kind=c=='.'?null:c=='s'?"solid":c=='w'?"win":c=='W'?"wide":c=='g'?"glass":c=='d'?"door":c=='x'?"door shut":c=='D'?"doorstreet":"doorstreet shut";if(kind!=null)Wall(kind,alongX?at:line,alongX?line:at,alongX);}}
        // s solid, w window, W wide window, g glass, d door, x shut door, D street door, X shut street door.
        Row(true,0,22.5f,"wWDWw");Row(true,7.5f,0,"sWs");Row(true,22.5f,0,"sdsggdgg");Row(true,60,0,"sdsggdgg");Row(true,75,0,"sswwWsWs");
        Row(false,0,7.5f,"DwwWwWwsw");Row(false,22.5f,0,"sss");Row(false,22.5f,60,"ss");Row(false,60,0,"wdsggdggdgw");
        Row(true,7.5f,60,"s");Row(true,82.5f,60,"wsWsWsWsW");Row(false,67.5f,0,"wsxsssswxss");
        Row(true,0,67.5f,"wXWsWsws");Row(false,97.5f,0,"sdsss");Row(true,15,97.5f,"ssds");Row(true,37.5f,67.5f,"sssssdss");Row(false,127.5f,0,"XwsWswsdsws");
        var ends=new Dictionary<(int,int),HashSet<bool>>();foreach(Transform w in walls){bool ax=Mathf.Abs(w.right.x)>.5f;foreach(int s in new[]{-1,1}){var p=w.position+w.right*3.75f*s;var k=(Mathf.RoundToInt(p.x*4),Mathf.RoundToInt(p.z*4));if(!ends.TryGetValue(k,out var h))ends[k]=h=new HashSet<bool>();h.Add(ax);}}
        var paint=Material("Wall post",new Color(.80f,.81f,.84f));foreach(var e in ends.Where(e=>e.Value.Count==2)){var root=Group("Corner post",walls);root.position=new Vector3(e.Key.Item1/4f,0,e.Key.Item2/4f);var post=Box("Post",root,new Vector3(0,High/2+.01f,0),new Vector3(.56f,High+.02f,.56f),paint,true);Occlude(root,new Bounds(new Vector3(0,High/2,0),new Vector3(9,High,9)),new[]{post.GetComponent<Renderer>()},Low(root,(new Vector3(0,.4f,0),new Vector3(.5f,.8f,.5f))));}
        // Wooden boards over the names of the rooms the player has to recognise.
        Sign("CORRESPONDENCE OFFICE",41.25f,0,180,11,8);Sign("MAIL HALL",78.75f,0,180,6.4f,8);Sign("RECORDS",67.5f,63.75f,270,4.6f,7.6f);Sign("MAIL HALL",67.5f,18.75f,270,4.6f,7.6f);Sign("RECORDS",108.75f,37.5f,180,4.6f,7.6f);Sign("DIRECTOR",11.25f,60,180,4.6f,7.6f);
        // Red over the sealed door. The complication switches it on.
        sealedLight=Group("Records door sealed",walls).gameObject;sealedLight.transform.position=new Vector3(67.5f,0,63.75f);Box("Sealed lamp",sealedLight.transform,new Vector3(-.42f,6.95f,0),new Vector3(.22f,.32f,3.1f),Material("Sealed red",new Color(1,.12f,.08f),true));
        Box("Sealed bar",sealedLight.transform,new Vector3(-.32f,3.2f,0),new Vector3(.16f,.42f,3),Material("Sealed bar",new Color(.72f,.1f,.08f)));var red=Group("Sealed glow",sealedLight.transform).gameObject.AddComponent<Light>();red.transform.localPosition=new Vector3(-2.4f,5.6f,0);red.type=LightType.Point;red.color=new Color(1,.13f,.09f);red.range=15;red.intensity=13;red.shadows=LightShadows.None;sealedLight.SetActive(false);
        waitLight=Box("Records door lamp",walls,new Vector3(67.08f,6.95f,63.75f),new Vector3(.22f,.26f,2.4f),Material("Door waiting",new Color(1,.7f,.3f),true));
    }
    static GameObject sealedLight,waitLight;
    static void Sign(string text,float x,float z,float yaw,float width,float height)
    {
        // Belongs to the wall behind it, so it disappears with that wall.
        var wall=walls.Cast<Transform>().First(t=>t.name.StartsWith("Wall")&&Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(x,z))<.1f);var n=Quaternion.Euler(0,yaw,0)*Vector3.forward;var s=Group("Sign / "+text,wall);s.SetPositionAndRotation(new Vector3(x,height,z)+n*.36f,Quaternion.Euler(0,yaw+180,0));
        var board=Box("Board",s,Vector3.zero,new Vector3(width,1.05f,.14f),Material("Sign board",new Color(.07f,.1f,.14f)));var words=Words(text,s,s.position+n*.09f,Quaternion.Euler(0,yaw+180,0),new Vector2(width,1),6.4f,new Color(.93f,.95f,.97f));
        var e=occluders.Single(o=>o.space==wall);foreach(var r in new[]{board.GetComponent<Renderer>(),words.GetComponent<Renderer>()})r.gameObject.isStatic=false;e.shell=e.shell.Concat(new[]{board.GetComponent<Renderer>(),words.GetComponent<Renderer>()}).ToArray();
    }

    // ---- Furniture
    static GameObject P(string name,float x,float z,float yaw=0,float scale=F,bool collide=true)
    {
        var g=Prop(name,collide?solid:dressing,new Vector3(x,0,z),yaw,scale,collide);var b=Bounds(g);
        if(collide&&b.size.y>3.6f){var root=Group("Camera volume / "+name,world);root.position=new Vector3(b.center.x,0,b.center.z);var v=new Bounds(new Vector3(0,b.size.y/2,0),new Vector3(b.size.x,b.size.y,b.size.z));Occlude(root,v,g.GetComponentsInChildren<Renderer>(),Low(root,(new Vector3(0,.35f,0),new Vector3(b.size.x,.7f,b.size.z))));}
        return g;
    }
    static GameObject On(string name,GameObject under,Vector2 offset,float yaw=0,float scale=F){var b=Bounds(under);return Prop(name,dressing,new Vector3(b.center.x+offset.x,b.max.y+.005f,b.center.z+offset.y),yaw,scale,false);}
    static readonly System.Random dice=new System.Random(17);static float R(float a,float b)=>Mathf.Lerp(a,b,(float)dice.NextDouble());static T Pick<T>(params T[] a)=>a[dice.Next(a.Length)];
    static void Bank(float x0,int cells,float spine)
    {
        const float cell=4.3f;float width=cells*cell;var centre=x0+width/2;
        GameObject Screen(Vector3 at,float length,float yaw)=>Fit("Partition1_01",solid,at,new Vector3(length,2.9f,.2f),yaw);
        for(int i=0;i<cells;i++)Screen(new Vector3(x0+(i+.5f)*cell,0,spine),cell,0);for(int i=0;i<=cells;i++)foreach(int s in new[]{-1,1})Screen(new Vector3(x0+i*cell,0,spine+s*1.6f),3.1f,90);
        for(int i=0;i<cells;i++)foreach(int s in new[]{-1,1}){float x=x0+(i+.5f)*cell;var desk=Fit("Desk3_C1",solid,new Vector3(x,0,spine+s*.95f),new Vector3(3.3f,1.5f,1.6f),s>0?0:180);
            On("TV_02",desk,new Vector2(R(-.5f,.3f),-s*.3f),s>0?0:180,1.35f);On("PC_Keyboard_01",desk,new Vector2(R(-.2f,.1f),s*.35f),s>0?0:180,1.6f);if(dice.Next(3)>0)On(Pick("LetterTray_01","Doc_09","Phone_01"),desk,new Vector2(1.1f,0),dice.Next(4)*90,1.7f);
            P(Pick("WorkChair1_C1","WorkChair2_C1","WorkChair2_C2"),x+R(-.4f,.4f),spine+s*3,(s>0?180:0)+R(-35,35),1.75f);}
    }
    static void Boxes(float x,float z,int high,float yaw=0){for(int i=0;i<high;i++){var g=Prop("Box_02",i==0?solid:dressing,new Vector3(x+R(-.05f,.05f),i*.84f,z+R(-.05f,.05f)),yaw+R(-9,9),2.9f,i==0);}}
    static void Furnish()
    {
        // Break room
        P("Refrigerator_01L",3.4f,21.4f,180);P("Refrigerator_01R",4.7f,21.4f,180);P("VendingMachine_01",6.7f,21,180);foreach(var (n,x) in new[]{("Kitchen_05L",15.4f),("Kitchen_01",16.6f),("Kitchen_02L",17.8f),("Kitchen_01",19)})P(n,x,22,180,2);
        foreach(var (x,z) in new[]{(17.6f,17),(17.6f,12)}){P("Table_03",x,z,0,2);foreach(var (cx,cz,y) in new[]{(x-1.7f,z,90f),(x+1.7f,z,270f),(x,z+2.2f,180f),(x,z-2.2f,0f)})P("Chair_01",cx,cz,y,1.8f);}
        // Lobby
        P("Reception_01",41.2f,14.6f,180,2.4f);P("WorkChair3_C1",41.2f,15.6f,180);foreach(var (n,x,z,y) in new[]{("Sofa2_C1",24.4f,16,90f),("Sofa2_C1",24.4f,5,90f),("Armchair1_C1",28.8f,18,200f),("Armchair1_C1",28.8f,2.6f,340f),("SideTable3_C1",28.6f,11.6f,90f),("Sofa2_C1",58.2f,15.6f,270f)})P(n,x,z,y);
        foreach(var (x,z) in new[]{(24.6f,21),(31.5f,21),(51.4f,21),(58.4f,2)})P("Plant_07",x,z,dice.Next(360),1.7f);foreach(var x in new[]{35.4f,47})Fit("Partition2_01",solid,new Vector3(x,0,9),new Vector3(4.4f,1.5f,.7f));
        // Administrative floor
        foreach(float spine in new[]{51.2f,29.8f}){Bank(4,4,spine);Bank(26.2f,4,spine);Bank(47.6f,2,spine);}
        for(int i=0;i<5;i++)P(i%2==0?"Storage3_C1":"Storage3_C1",8+i*3.06f,41,i<5?0:180);for(int i=0;i<3;i++)P("Storage3_C3",32+i*3.06f,41,0);P("Table_01",26.2f,41,90);P("Chart_01",42,41.4f,20);P("Xerox_01",49.2f,41.2f,0);P("Xerox_01",50.9f,41.2f,0);P("Plant_07",56.6f,38.4f,40,1.7f);P("Plant_07",58,57.6f,10,1.7f);P("Plant_07",2,24.6f,80,1.7f);
        foreach(var (n,z) in new[]{("Cabinet1_C1",37.2f),("BookCase1_C3",44.8f)})P(n,1,z,90);P("Cabinet1_C1",2.6f,58.8f,180);P("Storage1_C1",18.4f,58.9f,180);P("WaterCooler_01",20.8f,59,180);P("Sofa2_C2",31.2f,58.7f,180);P("Cabinet1_C1",50,58.7f,180);
        foreach(var (x,z,h) in new[]{(57.6f,46.4f,2),(58.6f,34.6f,2),(57.8f,26.6f,3)})Boxes(x,z,h);
        // Director
        indexDesk=P("Desk1",8,70.4f,0,2.2f);P("WorkChair3_C1",8,72.6f,180);P("Armchair2_C1",13.4f,68.6f,250);P("SideTable1_C1",16.6f,68.6f);P("Armchair2_C1",20.4f,67.2f,270);for(int i=0;i<5;i++)P("BookCase1_C2",3.4f+i*1.45f,74.3f,180);P("Sofa2_C2",17.8f,73.6f,180);P("Safe_01",1.4f,65.8f,90,2.2f);P("Plant_07",20.8f,61.8f,0,1.6f);On("DeskLamp_01",indexDesk,new Vector2(-1.1f,.3f),0,2.1f);
        // Meeting
        var table=Fit("ConferenceTable_01",solid,new Vector3(39,0,67.6f),new Vector3(15,1.55f,3.6f));for(int i=0;i<4;i++)foreach(int s in new[]{-1,1})P("WorkChair1_C1",33.6f+i*3.6f,67.6f+s*2.9f,s>0?180:0,1.75f);for(int i=0;i<4;i++)On(Pick("Doc_09","Laptop_01"),table,new Vector2(-5+i*3.4f,R(-.8f,.8f)),dice.Next(360),1.8f);P("Chart_02",50.6f,72,215);P("Sofa2_C2",56,73.6f,180);P("Plant_07",24.6f,73,0,1.7f);
        // Corridor
        P("Plant_07",63.6f,80.6f,0,1.9f);P("WaterCooler_01",61,76.6f,90);foreach(var (x,z) in new[]{(61,47.6f),(66.6f,49.4f),(61,29.6f)})Fit("Partition2_01",solid,new Vector3(x,0,z),new Vector3(3.6f,1.5f,.7f),90);
        // Mail hall: four sorting benches with the lane the brief leaves between the lower pair.
        foreach(float z in new[]{29.4f,25.4f,12.8f,7.6f})for(int i=0;i<4;i++){var bench=Fit("Desk3_C1",solid,new Vector3(75.4f+i*4,0,z),new Vector3(4,1.5f,1.5f));if(dice.Next(3)>0)On(Pick("LetterTray_01","Box_01","Doc_09","Box_03"),bench,new Vector2(R(-1,1),0),R(-20,20),Pick(1.8f,2.1f));}
        for(int i=0;i<8;i++){var s=P("Shelf2_C3",71.6f+i*2.95f,36.7f,180,2);Stock(s,2,100+i,false);}foreach(var (x,z,h) in new[]{(81,18.6f,3),(82.4f,19,2),(83.6f,18.4f,3),(81.6f,20,1),(95.8f,29,3),(95.6f,30.6f,2),(69.2f,24.6f,2),(69.2f,2.4f,3),(70.6f,2.4f,1),(95.8f,22.6f,2),(94.6f,3,2),(69.2f,30,2)})Boxes(x,z,h,dice.Next(30));P("Bin_01",93.6f,35,0,2.2f);
        // Storeroom
        foreach(var x in new[]{101.4f,105,121}){var s=P("Shelf3_C1",x,10.6f,180,2.4f);Stock(s,2.4f,200+(int)x,false);}foreach(var x in new[]{104,108.6f,112.6f}){var s=P("Shelf3_C3",x,1.1f,0,2.4f);Stock(s,2.4f,300+(int)x,false);}foreach(var (x,z,h) in new[]{(125.6f,13.2f,3),(123.8f,13.4f,2),(99.2f,13,2),(119.6f,1.6f,2)})Boxes(x,z,h);
        // Copy room
        Bank(102.6f,2,25.2f);P("Plant_07",99.8f,35.6f,0,1.7f);backupCopier=P("Xerox_01",118.5f,36.2f,180,2.2f);P("Xerox_01",115.9f,36.2f,180,2.2f);P("Xerox_01",121.1f,36.2f,180,2.2f);P("Desk2_C2",126,28,270);P("WorkChair2_C3",123.8f,28,90);P("Desk2_C2",126,22.4f,270);Boxes(125.8f,33,3);Boxes(121.6f,16.4f,2);Boxes(123.2f,16.5f,2);
        // Loose paper wherever the clearing has already passed.
        Papers("Admin papers",40,new Rect(44,34,14,24));Papers("Mail papers",45,new Rect(84,13,11,16));Papers("Copy papers",30,new Rect(111,17,12,17));Papers("Corridor papers",22,new Rect(61,46,5.5f,30));Papers("Store papers",10,new Rect(108,3,12,5));
    }
    static GameObject indexDesk,backupCopier;
    static readonly List<GameObject> spill=new List<GameObject>();
    static GameObject Papers(string name,int count,Rect area,float lift=.03f)
    {
        var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>()};
        for(int i=0;i<count;i++){var c=new Vector3(R(area.xMin,area.xMax),lift+i*.0006f,R(area.yMin,area.yMax));var q=Quaternion.Euler(0,R(0,360),0);float w=.3f,h=.42f;int k=v.Count;foreach(var (x,z) in new[]{(-w,-h),(-w,h),(w,h),(w,-h)})v.Add(c+q*new Vector3(x,R(0,.05f),z));t[dice.Next(4)==0?1:0].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        var g=MeshObject(name,dressing,SaveMesh("Memo"+name.Replace(" ",""),v,t),Material("Loose paper",new Color(.86f,.85f,.8f)),Material("Loose card",new Color(.73f,.6f,.42f)));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;
    }
    // Files and boxes standing in an open shelf, as one mesh.
    static GameObject Stock(GameObject shelf,float scale,int seed,bool deep)
    {
        var random=new System.Random(seed);float N(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());var b=Bounds(shelf);bool along=b.size.x>b.size.z;float width=along?b.size.x:b.size.z,depth=along?b.size.z:b.size.x;bool grid=shelf.name.StartsWith("Shelf2");int rows=grid?4:4,cols=grid?4:3;float cw=(width-.1f*scale)/cols,ch=(b.size.y-.06f*scale)/rows;
        var v=new List<Vector3>();var t=Enumerable.Range(0,3).Select(_=>new List<int>()).ToArray();
        for(int r=0;r<rows;r++)for(int c=0;c<cols;c++){if(random.NextDouble()<.16)continue;float x=-width/2+.05f*scale+(c+.5f)*cw,y=.05f*scale+r*ch;if(random.Next(3)>0){float h=ch*N(.62f,.8f);Cube(v,t[random.Next(2)],new Vector3(x,y+h/2,0),new Vector3(cw*.76f,h,depth*.82f));}
            else for(int i=0;i<4;i++){float h=ch*N(.6f,.82f);Cube(v,t[random.Next(3)],new Vector3(x+(i-1.5f)*cw*.19f,y+h/2,0),new Vector3(cw*.16f,h,depth*.74f));}}
        var g=MeshObject("Files on "+shelf.name,shelf.transform.parent==solid?dressing:shelf.transform.parent,SaveMesh("MemoFiles"+seed,v,t),Material("File box",new Color(.70f,.55f,.38f)),Material("File white",new Color(.82f,.82f,.79f)),Material("File dark",new Color(.2f,.23f,.28f)));g.transform.SetPositionAndRotation(new Vector3(b.center.x,b.min.y,b.center.z),Quaternion.Euler(0,along?0:90,0));return g;
    }
    // ---- Records room: rows A to D, three bays each.
    static readonly float[] RowZ={44.2f,51.4f,61.4f,68.6f},BayX={77.1f,90.7f,104.3f};
    static readonly GameObject[,] files=new GameObject[4,3];static readonly GameObject[] mess=new GameObject[3];static Vector3 letterPlace;
    static void Records()
    {
        var plate=Material("Row plate",new Color(.9f,.88f,.8f));
        for(int r=0;r<4;r++)for(int b=0;b<3;b++){
            var root=Group("Row "+"ABCD"[r]+" bay "+(b+1),solid);root.position=new Vector3(BayX[b],0,RowZ[r]);var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(0,2.2f,0);c.size=new Vector3(8.9f,4.4f,1.2f);
            foreach(int s in new[]{-1,1}){var shelf=Prop("Shelf2_C2",root,root.position+new Vector3(s*2.22f,0,0),0,K,false);var full=Stock(shelf,K,10+((r*3+b)*2+(s+1)/2)%5,true);full.transform.SetParent(root,true);if(files[r,b]==null)files[r,b]=Group("Files",root).gameObject;full.transform.SetParent(files[r,b].transform,true);full.isStatic=false;}
            var top=Box("Label board",root,new Vector3(0,4.52f,0),new Vector3(2.6f,.16f,1),plate);var label=Words("ABCD"[r]+""+(b+1),root,root.position+new Vector3(0,4.62f,0),Quaternion.Euler(90,90,0),new Vector2(1,2.4f),9,new Color(.12f,.1f,.09f));
            var side=Box("Row plate",root,new Vector3(0,3.75f,-.66f),new Vector3(2.4f,.9f,.08f),plate);var words=Words("ROW "+"ABCD"[r]+" / "+(b+1),root,root.position+new Vector3(0,3.75f,-.72f),Quaternion.identity,new Vector2(2.4f,.9f),4.4f,new Color(.12f,.1f,.09f));
            var volume=new Bounds(new Vector3(0,2.2f,0),new Vector3(9.4f,4.4f,1.3f));Occlude(root,volume,root.GetComponentsInChildren<Renderer>().Where(x=>x.gameObject!=top&&x.gameObject!=label.gameObject),Low(root,(new Vector3(0,.4f,0),new Vector3(8.9f,.8f,1.2f))));top.isStatic=false;}
        letterPlace=new Vector3(104,1.62f,68.05f);
        for(int i=0;i<3;i++){mess[i]=Papers("Row "+"ABC"[i]+" papers",55,new Rect(72,RowZ[i]+(i==2?-3.4f:.9f),38,2.5f),.05f);mess[i].SetActive(false);}
        Papers("Records papers",110,new Rect(108,45,17,28));
        for(int i=0;i<6;i++){var s=P("Shelf3_C3",70.4f+i*3.1f,81.6f,180,2.4f);Stock(s,2.4f,400+i,false);}P("Xerox_01",96,81,180);for(int i=0;i<4;i++){var d=Fit("Desk3_C1",solid,new Vector3(112.8f+i*3.6f,0,75.4f),new Vector3(3.6f,1.5f,1.7f));On(Pick("Box_01","LetterTray_01","Doc_09"),d,new Vector2(R(-1,1),0),R(-20,20),2);}P("WorkChair1_C1",117,77.8f,180);P("Cabinet1_C1",125.6f,80.8f,180);P("Shelf3_C3",126.4f,49,270,2.4f);
        foreach(var (x,z,h) in new[]{(118.6f,70.6f,3),(120.4f,71,2),(118.8f,64.6f,2),(121.4f,66,3),(124.8f,62.8f,3),(125.8f,64.2f,2),(120.6f,47.8f,3),(122,48.6f,1),(125.6f,51.4f,3),(117.4f,43.4f,2),(114.8f,45.2f,1)})Boxes(x,z,h,dice.Next(40));
    }

    // ---- Burn yard
    static readonly Vector3[] Barrels={new Vector3(140,0,58),new Vector3(144.6f,0,62),new Vector3(143.6f,0,54.4f),new Vector3(137.4f,0,65.4f)};static readonly List<Light> fires=new List<Light>();
    static GameObject yardGate;
    static void Yard()
    {
        fires.Clear();
        void Fence(float x0,float z0,float x1,float z1){var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);float length=Vector3.Distance(a,b);int n=Mathf.Max(1,Mathf.RoundToInt(length/7.5f));float yaw=Mathf.Abs(x1-x0)>.1f?0:90;for(int i=0;i<n;i++)Fit("Military/SM_Prop_Fence_01",solid,Vector3.Lerp(a,b,(i+.5f)/n),new Vector3(length/n,4.6f,.5f),yaw).name="Yard fence";}
        Fence(127.5f,82.5f,127.5f,90);Fence(127.5f,90,YardEast,90);Fence(YardEast,22,YardEast,90);Fence(YardEast,0,YardEast,8);Fence(127.5f,0,YardEast,0);
        foreach(float z in new[]{8f,22f})Box("Gate post",solid,new Vector3(YardEast,2.5f,z),new Vector3(.7f,5,.7f),Material("Gate post",new Color(.24f,.27f,.32f)),true);
        yardGate=Group("Yard gate",walls).gameObject;yardGate.transform.position=new Vector3(YardEast,0,15);var c=yardGate.AddComponent<BoxCollider>();c.center=new Vector3(0,2.3f,0);c.size=new Vector3(.4f,4.6f,13.4f);var o=yardGate.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=c.center;o.size=new Vector3(1.4f,4.6f,14);o.carving=true;o.carveOnlyStationary=false;
        gateLeaves=new Transform[2];for(int s=0;s<2;s++){var hinge=Group("Gate leaf "+s,walls);hinge.position=new Vector3(YardEast,0,s==0?8.3f:21.7f);var leaf=Fit("Military/SM_Prop_Fence_01",hinge,new Vector3(YardEast,0,s==0?11.6f:18.4f),new Vector3(6.6f,4.4f,.3f),90,false);foreach(var t in leaf.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;gateLeaves[s]=hinge;}
        ContainerAt("green",168.5f,68,0);ContainerAt("blue",168.5f,52,0);ContainerAt("red",148,36.5f,90);
        P("Military/SM_Veh_Truck_01",151.6f,76,0,1.6f);P("Military/SM_Veh_Truck_01",160.2f,74,0,1.6f);
        P("SM_Prop_Pallet_Loaded_01",134.6f,34.6f,20,1.9f);P("SM_Prop_PalletStack_01",134.8f,39.6f,12,1.9f);P("Military/SM_Prop_Barrel_Stack_01",159.4f,46.4f,0,1.9f);P("SM_Prop_Pallet_Loaded_02",146,14,0,1.9f);foreach(var (x,z,y) in new[]{(135.6f,24,10f),(140.8f,24.2f,-8f),(157,26.4f,5f),(157.2f,20.4f,95f)})P("Military/SM_Prop_Crate_Stack_01",x,z,y,1.75f);P("Military/SM_Prop_Crate_Stack_Cover_01",161,55.6f,0,1.8f);P("Military/SM_Prop_Crate_Stack_Cover_01",158,4.4f,8,1.8f);
        foreach(var b in Barrels){var barrel=P("Military/SM_Prop_Barrel_03",b.x,b.z,0,2.1f);foreach(var x in barrel.GetComponentsInChildren<Renderer>())x.sharedMaterials=x.sharedMaterials.Select(_=>Material("Barrel steel",new Color(.44f,.47f,.5f))).ToArray();var top=Bounds(barrel).max.y;var fire=Prop2("Military/FX_Fire_Small_01",new Vector3(b.x,top-.35f,b.z),1.5f);fire.name="Barrel fire";var l=Group("Fire light",world).gameObject.AddComponent<Light>();l.transform.position=new Vector3(b.x,top+2.2f,b.z);l.type=LightType.Point;l.color=new Color(1,.5f,.17f);l.range=19;l.intensity=34;l.shadows=LightShadows.None;fires.Add(l);}
        var smoke=Prop2("Military/FX_Smoke_Medium_01",new Vector3(141.6f,3.2f,60),1.1f);smoke.name="Burn yard smoke";
        foreach(var (x,z,h) in new[]{(133,60,2),(134.2f,61,1),(139.6f,53,2),(141,52,1),(146.6f,51.4f,1),(148,53,2),(141.2f,64.8f,2),(133.4f,66,3),(147,57,2),(136.6f,49.6f,1),(157,61.6f,2),(145.4f,66.2f,1)})Boxes(x,z,h,dice.Next(60));
        Papers("Yard papers",110,new Rect(130,49,20,20));P("SM_Env_Bush_Large_01",129.8f,86.4f,0,.5f);P("SM_Env_Bush_Large_01",138,87.4f,80,.42f);
        exitCar=P("Military/SM_Veh_SUV_01",190.4f,14.6f,12,1.55f);
        // Beyond the gate only the car's lay-by is open ground.
        foreach(var (x,z,yaw,l) in new[]{(188.5f,0f,0f,26f),(188.5f,29.4f,0f,26f)})for(int i=0;i<4;i++)Fit("SM_Prop_Barrier_01",solid,new Vector3(x-9.75f+i*6.5f,0,z),new Vector3(6.3f,2.2f,1.3f),yaw);for(int i=0;i<4;i++)Fit("SM_Prop_Barrier_01",solid,new Vector3(199.6f,0,3.4f+i*7.2f),new Vector3(7,2.2f,1.3f),90);
    }
    static Transform[] gateLeaves;static GameObject exitCar;
    static GameObject Prop2(string name,Vector3 at,float scale){var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(name)),dressing);go.transform.position=at;go.transform.localScale=Vector3.one*scale;foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;return go;}
    static void ContainerAt(string paint,float x,float z,float yaw)
    {
        var from=paint=="blue"?"blue":paint;var root=Group("Container "+paint,solid);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));const string shared="Assets/CampaignRedesign/LarynxLabyrinth/";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(shared+"LarynxContainerClosed.asset");var m=AssetDatabase.LoadAssetAtPath<Material>(shared+"Container "+from+".mat");Require(mesh!=null&&m!=null,"Shared container "+paint);
        var near=MeshObject("Closed container",root,mesh,m,AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat"));var b=mesh.bounds;var c=root.gameObject.AddComponent<BoxCollider>();c.center=b.center;c.size=b.size;
        Occlude(root,b,new[]{near.GetComponent<Renderer>()},Low(root,(new Vector3(0,.4f,0),new Vector3(b.size.x,.8f,b.size.z))));
    }
    // ---- Street front
    static readonly List<Vector3> lamps=new List<Vector3>();
    static void Street()
    {
        var root=Group("Street",dressing);Box("Kerb",root,new Vector3(80,-.08f,Kerb-.2f),new Vector3(400,.34f,.6f),Material("Kerb",new Color(.36f,.38f,.42f)));Box("Road",root,new Vector3(80,-.32f,-31),new Vector3(560,.2f,34),Material("Road",new Color(.105f,.115f,.135f)));var line=Material("Road line",new Color(.78f,.66f,.28f));for(float x=-150;x<320;x+=13)Box("Road line",root,new Vector3(x,-.2f,-32),new Vector3(6,.03f,.5f),line);
        // The street is closed east of the mail hall, so nobody can walk round to the yard gate.
        for(int i=0;i<2;i++)Fit("SM_Prop_Barrier_01",solid,new Vector3(127.8f,0,-3.6f-i*7),new Vector3(7,2.4f,1.4f),90);
        void Car(string n,float x,float z,float yaw,float s){var g=P(n,x,z,yaw,s,false);g.transform.position+=Vector3.down*.22f;}
        Car("Military/SM_Veh_Car_Medium_01",4,-18.4f,90,1.5f);Car("Military/SM_Veh_Car_Small_01",20,-18.4f,90,1.5f);Car("Military/SM_Veh_SUV_01",65,-18.6f,270,1.5f);Car("Military/SM_Veh_Car_Small_01",117,-18.4f,90,1.5f);Car("Military/SM_Veh_Car_Medium_01",150,-18.4f,90,1.5f);
        lamps.Clear();foreach(var x in new[]{-6f,52,110,160}){P("SM_Prop_Street_Light_01",x,Kerb+1.2f,180,1.5f,false);lamps.Add(new Vector3(x,0,Kerb+3));}
        foreach(var (x,z) in new[]{(-13f,68f),(-13,46),(-13,25),(-13,-8),(14,-9),(63.4f,-9),(98,-9),(150,-9)}){P("Desert/Palmtree1_low",x,z,dice.Next(360),Pick(1.1f,1.25f),false);if(z>-13&&x<128){var t=Group("Palm trunk",solid);t.position=new Vector3(x,1.5f,z);t.gameObject.AddComponent<BoxCollider>().size=new Vector3(.8f,3,.8f);}}
        foreach(var (x,z) in new[]{(2.4f,4),(6,2.6f),(10,4.4f),(14.6f,3),(18.6f,4.4f),(62,4),(65,2.4f),(-4,79),(20,80),(44,79.6f),(88,87),(108,87),(-14,58),(-14,36),(-5,28)})P(Pick("SM_Env_Bush_Large_01","SM_Env_Bush_Large_02"),x,z,dice.Next(360),R(.28f,.42f),true);
        // Skyline so the street does not end in nothing.
        var far=Material("Distant block",new Color(.12f,.145f,.18f));foreach(var (x,z,w,h) in new[]{(-20f,-72f,40f,22f),(34,-78,48,30),(88,-74,36,18),(140,-80,52,34),(196,-72,38,24),(-70,-50,40,26),(250,-40,50,30),(-90,40,40,20),(20,150,60,24),(100,160,70,30),(180,150,50,20),(260,90,50,26)})Box("Distant building",root,new Vector3(x,h/2-1,z),new Vector3(w,h,24),far);
    }
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(3.2f,0,62.6f),new Vector3(2.6f,0,0),0),(new Vector3(57.6f,0,20.4f),new Vector3(-2.6f,0,0),0),(new Vector3(70,0,34.4f),new Vector3(0,0,-2.6f),90),(new Vector3(123.6f,0,42),new Vector3(-2.6f,0,0),0),(new Vector3(163.5f,0,46),new Vector3(-2.8f,0,0),0)};
    static void Hiding()
    {
        for(int i=0;i<5;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.Euler(0,HidingPlaces[i].yaw,0));crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }

    // ---- Light
    static Light Lamp(string name,Vector3 at,Color color,float intensity,float range,bool spot=false,float angle=110)
    {
        var l=Group(name,world).gameObject.AddComponent<Light>();l.transform.position=at;l.type=spot?LightType.Spot:LightType.Point;if(spot){l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=angle;l.innerSpotAngle=angle*.35f;}l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;
    }
    static readonly Color Amber=new Color(1,.7f,.38f),Paper=new Color(1,.86f,.68f),Cool=new Color(.66f,.8f,1),Tube=new Color(.86f,.94f,1);
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Cool moonlight",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(52,38,0);sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;
        void Room(string n,Color c,float i,float r,params (float x,float z)[] at){foreach(var (x,z) in at)Lamp("Room lamp / "+n,new Vector3(x,7.2f,z),c,i,r);}
        Room("break room",Paper,34,17,(11.25f,15));Room("lobby",Tube,40,20,(31,11),(51,11));Room("admin",Cool,60,24,(12,30.5f),(12,51),(35,30.5f),(35,51),(53,41));Room("director",Amber,46,17,(11,68));Room("meeting",Paper,26,18,(33,67),(50,67));Room("corridor",Tube,8,16,(63.75f,12.5f),(63.75f,24),(63.75f,36),(63.75f,48),(63.75f,60),(63.75f,74));
        Room("records",Paper,60,22,(77,78),(100,78),(119,72),(84,56.4f),(104,56.4f),(84,41),(116,45));Room("mail hall",Tube,42,20,(82,27),(82,9));Room("copy room",Cool,40,18,(107,31),(119,24));Room("storeroom",Paper,34,17,(106,6),(119,6));
        foreach(var p in lamps)Lamp("Street lamp",p+Vector3.up*10.5f,Paper,240,26,true);
        Lamp("Side door lamp",new Vector3(-3.4f,7.2f,11.25f),Amber,24,16);Lamp("Street door lamp",new Vector3(41.25f,7.6f,-3.8f),Paper,26,16);Lamp("Yard flood",new Vector3(152,11.5f,20),Paper,230,26,true);Lamp("Yard flood",new Vector3(156,11.5f,64),Paper,200,26,true);Lamp("Yard flood",new Vector3(133,11.5f,30),Paper,190,24,true);Lamp("Exit lamp",new Vector3(185,10.5f,14),Amber,150,24,true);Lamp("North wall lamp",new Vector3(30,10,80),Cool,70,24,true);Lamp("North wall lamp",new Vector3(98,10,86),Cool,70,24,true);
        Look();
    }
    static void Look()
    {
        const string shared="Assets/CampaignRedesign/LarynxLabyrinth/";
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.008f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Memo cloud sky.mat");var source=AssetDatabase.LoadAssetAtPath<Material>(shared+"Larynx cloud sky.mat");Require(source!=null,"Campaign cloud sky");if(sky==null){sky=new Material(source);AssetDatabase.CreateAsset(sky,Folder+"/Memo cloud sky.mat");}else sky.CopyPropertiesFromMaterial(source);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        var sun=RenderSettings.sun;sun.color=new Color(.61f,.71f,.89f);sun.intensity=1.3f;sun.shadowStrength=.75f;var data=sun.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();if(data==null)data=sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();sun.cookie=AssetDatabase.LoadAssetAtPath<Texture2D>(shared+"Larynx cloud shadow.png");data.lightCookieSize=new Vector2(130,130);if(sun.GetComponent<CloudShadowDrift>()==null)sun.gameObject.AddComponent<CloudShadowDrift>();
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.40f,.45f,.54f);RenderSettings.ambientEquatorColor=new Color(.28f,.315f,.38f);RenderSettings.ambientGroundColor=new Color(.065f,.08f,.105f);
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(shared+"Larynx grade.asset");Require(profile!=null,"Campaign grade");string path=Folder+"/Memo grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(shared+"Larynx grade.asset",path);profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        var t=world.Find("Cinematic grade")??Group("Cinematic grade",world);t.gameObject.layer=0;var volume=t.GetComponent<Volume>();if(volume==null)volume=t.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;
        foreach(var c in All<Camera>().Where(c=>c.CompareTag("MainCamera"))){c.clearFlags=CameraClearFlags.Skybox;c.backgroundColor=RenderSettings.fogColor;c.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing=true;}
    }

    // ---- Navigation: doors are baked open; a shut door carves its own opening.
    static void Bake()
    {
        Physics.SyncTransforms();var surface=environment.GetComponent<NavMeshSurface>();surface.RemoveData();surface.enabled=true;yardGate.SetActive(false);
        foreach(var t in solid.Cast<Transform>().Concat(walls.Cast<Transform>()).Where(t=>!t.name.StartsWith("Ground /"))){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.17f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Memo NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/MemoNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var v=NavMesh.CalculateTriangulation().vertices;File.WriteAllText(Evidence+"/navigation.txt","vertices "+v.Length+" y "+v.Min(p=>p.y)+".."+v.Max(p=>p.y)+"\n");
    }
    static Vector3 Floor(Vector3 p)
    {
        p.y=GroundY;Require(NavMesh.SamplePosition(Start,out var start,2.5f,NavMesh.AllAreas),"The start must stand on open ground");var path=new NavMeshPath();
        foreach(float r in new[]{0f,.6f,1.2f,2f})for(int i=0;i<(r==0?1:12);i++){var c=p+new Vector3(Mathf.Cos(i*Mathf.PI/6)*r,0,Mathf.Sin(i*Mathf.PI/6)*r);if(NavMesh.SamplePosition(c,out var hit,.8f,NavMesh.AllAreas)&&(Application.isPlaying||NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete))return hit.position;}
        throw new InvalidOperationException("Missing connected ground at "+p);
    }

    // ---- Pictures
    static void CaptureFinal()
    {
        bool fog=RenderSettings.fog;RenderSettings.fog=false;Capture("after-reference-view",new Vector3(96,122,-86),new Vector3(86,0,34),false,0,50);Capture("after-map",new Vector3(80,180,34),new Vector3(80,0,34),true,69);RenderSettings.fog=fog;CaptureLook();
    }
    static void CaptureLook()
    {
        foreach(var (n,p,yaw) in new[]{("start",Start,0f),("admin",new Vector3(24,0,41),0),("director",Index,0),("corridor",new Vector3(63.7f,0,54),0),("mail",new Vector3(80,0,16),0),("store",new Vector3(112,0,6),0),("copy",new Vector3(117,0,29),0),("records",new Vector3(104,0,56.4f),0),("yard",new Vector3(133,0,57),0),("gate",new Vector3(170,0,14),0)}){
            // Same angle as the tap-to-move camera, with the walls it would open taken away.
            var eye=p+new Vector3(-14,17,0);var hidden=new List<MissionOccluders.Entry>();foreach(var e in occluders.Count>0?occluders:All<MissionOccluders>().SelectMany(o=>o.entries).ToList()){if(e.space==null)continue;Vector3 a=e.space.InverseTransformPoint(eye);bool hit=false;foreach(float h in new[]{.8f,2.6f}){var b=e.space.InverseTransformPoint(p+Vector3.up*h);if(e.volume.Contains(b)||e.volume.IntersectRay(new Ray(a,b-a),out float d)&&d<(b-a).magnitude)hit=true;}if(hit){hidden.Add(e);foreach(var r in e.shell)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}}
            Capture("look-"+n,eye,p+Vector3.up*1.4f,false,0,56);foreach(var e in hidden){foreach(var r in e.shell)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}}
    }
}
