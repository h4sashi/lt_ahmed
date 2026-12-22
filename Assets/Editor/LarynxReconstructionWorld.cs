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

public static partial class LarynxReconstruction
{
    // Attached map: 1920 x 1080 pixels, 7 pixels per unit, north up.
    static Vector3 M(float px,float py,float y=0)=>new Vector3((px-806)/7f,y,-76-(py-183)/7f);
    const float Grow=1.22f,GroundY=-.2f,ContainerWidth=5.6f,ContainerHeight=5.5f,ContainerLength=14.4f;
    static readonly Vector3 Size=new Vector3(2.28f,2.11f,2.33f),Anchor=new Vector3(-16,0,-52),WestShift=new Vector3(0,0,-6.93f),SouthShift=new Vector3(12.2f,0,-20.6f),PlaneShift=new Vector3(13.9f,0,-17);
    static readonly Vector3 Insertion=new Vector3(-41,0,-90.4f),Ashore=new Vector3(-3.5f,0,-90),Register=new Vector3(-2.6f,0,-69.6f),Ledger=new Vector3(30,0,-66.6f),D11=new Vector3(70.4f,0,-83.8f),D71=new Vector3(70.4f,0,-99.4f),D17=new Vector3(70.4f,0,-115),Unit=new Vector3(98,0,-130),UnitDoor=new Vector3(98,0,-124.6f),Order=new Vector3(69.8f,0,-74.4f),SouthPier=new Vector3(45,0,-158.5f),Exit=new Vector3(51.5f,0,-197),WestShore=new Vector3(-7,0,-135.6f);
    static Vector3 Enlarge(Vector3 p)=>new Vector3(Anchor.x+(p.x-Anchor.x)*Grow,p.y,Anchor.z+(p.z-Anchor.z)*Grow);
    static Material Material(string name,Color color,bool unlit=false,bool twoSided=false,float glow=0)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.08f);if(twoSided)m.SetFloat("_Cull",0);if(glow>0){m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;m.SetColor("_EmissionColor",color*glow);}EditorUtility.SetDirty(m);return m;
    }
    // A scene-owned copy of an existing material: the shared original is never edited.
    static Material Shade(string name,Material source,Color color,bool replace=false)
    {
        if(source==null||AssetDatabase.GetAssetPath(source).StartsWith(Folder))return source;var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(source);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(source);
        m.color=replace?color:source.color*color;EditorUtility.SetDirty(m);return m;
    }
    static Mesh SaveMesh(string name,List<Vector3> vs,List<int>[] ts,List<Vector2> uv=null)
    {
        var path=Folder+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool create=saved==null;if(create)saved=new Mesh{name=name};
        saved.Clear();saved.indexFormat=IndexFormat.UInt32;saved.SetVertices(vs);if(uv!=null)saved.SetUVs(0,uv);saved.subMeshCount=ts.Length;for(int i=0;i<ts.Length;i++)saved.SetTriangles(ts[i],i);saved.RecalculateNormals();saved.RecalculateBounds();saved.UploadMeshData(false);
        if(create)AssetDatabase.CreateAsset(saved,path);else EditorUtility.SetDirty(saved);return saved;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,params Material[] materials)
    {
        var go=Group(name,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;go.isStatic=true;return go;
    }
    static GameObject Box(string name,Transform parent,Vector3 center,Vector3 size,Material material,bool collide=false,float yaw=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.GetComponent<Renderer>().sharedMaterial=material;if(!collide)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
    }
    static void Beam(string name,Transform parent,Vector3 a,Vector3 b,float width,Material material){var go=Box(name,parent,(a+b)/2,new Vector3(width,width,Vector3.Distance(a,b)),material);go.transform.rotation=Quaternion.LookRotation(b-a);}


    // ---- Existing container model, split so its red atlas panels can take each colour.
    static Mesh closedMesh,shellMesh;static readonly Mesh[] doorMeshes=new Mesh[4];static readonly Vector3[] doorHinges=new Vector3[4];
    static void BuildContainerMeshes()
    {
        var prefab=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve("SM_Prop_Container_01")));
        try{
            prefab.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);prefab.transform.localScale=Vector3.one;
            var atlas=new Texture2D(2,2);Require(atlas.LoadImage(File.ReadAllBytes("Assets/PolygonBattleRoyale/Textures/PolygonBattleRoyale_Texture_01_A.png")),"Container atlas");
            var parts=prefab.GetComponentsInChildren<MeshFilter>(true);var body=parts.Single(f=>f.name.EndsWith("_LOD0"));var b=body.GetComponent<MeshFilter>().sharedMesh.bounds;
            var origin=new Vector3(b.center.x,b.min.y,b.center.z);
            Mesh Split(string name,Vector3 pivot,params MeshFilter[] sources)
            {
                var vs=new List<Vector3>();var uv=new List<Vector2>();var paint=new List<int>();var metal=new List<int>();
                foreach(var f in sources){var m=f.sharedMesh;int n=vs.Count;var u=m.uv;vs.AddRange(m.vertices.Select(v=>Vector3.Scale(f.transform.localToWorldMatrix.MultiplyPoint3x4(v)-origin,Size)-pivot));uv.AddRange(u);var t=m.triangles;
                    for(int i=0;i<t.Length;i+=3){var c=(u[t[i]]+u[t[i+1]]+u[t[i+2]])/3;var p=atlas.GetPixelBilinear(c.x,c.y);var target=p.r>p.g*1.4f&&p.r>p.b*1.4f?paint:metal;target.Add(n+t[i]);target.Add(n+t[i+1]);target.Add(n+t[i+2]);}}
                Require(name.Contains("Door")||paint.Count>0,"Paint panels found: "+name);return SaveMesh(name,vs,new[]{paint,metal},uv);
            }
            var doors=parts.Where(f=>f.name.StartsWith("SM_Prop_Container_Door")).ToArray();Require(doors.Length==4,"Four container doors");
            closedMesh=Split("LarynxContainerClosed",Vector3.zero,new[]{body}.Concat(doors).ToArray());shellMesh=Split("LarynxContainerShell",Vector3.zero,body);
            // Order: south-west, south-east, north-west, north-east. Each hinges at its outer edge.
            var ordered=doors.OrderBy(f=>f.sharedMesh.bounds.center.z>b.center.z?1:0).ThenBy(f=>f.sharedMesh.bounds.center.x).ToArray();
            for(int i=0;i<4;i++){var d=ordered[i].sharedMesh.bounds;var hinge=Vector3.Scale(new Vector3(i%2==0?d.min.x:d.max.x,b.min.y,d.center.z)-origin,Size);doorHinges[i]=hinge;doorMeshes[i]=Split("LarynxContainerDoor"+i,hinge,ordered[i]);}
            Object.DestroyImmediate(atlas);
        }finally{Object.DestroyImmediate(prefab);}
    }
    static TextMeshPro Words(string text,Transform parent,Vector3 position,Quaternion rotation,Vector2 size,float fontSize,Color color)
    {
        var go=Group("Text / "+text.Split('\n')[0],parent);var t=go.gameObject.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=fontSize;t.alignment=TextAlignmentOptions.Center;t.color=color;t.rectTransform.sizeDelta=size;t.enableWordWrapping=false;t.transform.SetPositionAndRotation(position,rotation);return t;
    }

    static readonly Dictionary<string,Color> paints=new Dictionary<string,Color>{{"blue",new Color(.24f,.35f,.5f)},{"green",new Color(.25f,.36f,.28f)},{"red",new Color(.56f,.25f,.24f)},{"yellow",new Color(.86f,.67f,.28f)},{"plain",new Color(.4f,.43f,.36f)}};
    static Material[] ContainerMaterials(string paint,bool open=false)=>new[]{Material("Container "+paint+(open?" open":""),paints[paint],false,open),AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat")};
    static readonly List<MissionOccluders.Entry> occluders=new List<MissionOccluders.Entry>();
    static GameObject Outline(Transform root,Bounds b,Material wall,Material floor)
    {
        var low=Group("Low outline while the camera looks through",root);const float h=.8f,t=.18f;
        foreach(int s in new[]{-1,1}){Box("Edge",low,new Vector3(b.center.x+s*(b.extents.x-t/2),b.min.y+h/2,b.center.z),new Vector3(t,h,b.size.z),wall);if(floor!=null)continue;Box("Edge",low,new Vector3(b.center.x,b.min.y+h/2,b.center.z+s*(b.extents.z-t/2)),new Vector3(b.size.x,h,t),wall);}
        if(floor!=null)Box("Floor",low,new Vector3(b.center.x,b.min.y+.03f,b.center.z),new Vector3(b.size.x-.3f,.05f,b.size.z),floor);
        else Box("Fill",low,new Vector3(b.center.x,b.min.y+h*.45f,b.center.z),new Vector3(b.size.x-.3f,h*.86f,b.size.z-.3f),Material("Outline fill",new Color(.13f,.14f,.14f)));
        foreach(var x in low.GetComponentsInChildren<Transform>(true)){x.gameObject.isStatic=false;var r=x.GetComponent<Renderer>();if(r!=null)r.shadowCastingMode=ShadowCastingMode.Off;}low.gameObject.SetActive(false);return low.gameObject;
    }
    static void Occlude(Transform root,Bounds volume,Renderer[] shell,GameObject outline)
    {
        foreach(var r in shell)r.gameObject.isStatic=false;occluders.Add(new MissionOccluders.Entry{space=root,volume=volume,shell=shell,outline=outline});
    }
    static Transform Container(string label,string paint,float x,float z,int high=1,string upper=null)
    {
        var root=Group("Container "+label,solid);root.SetPositionAndRotation(new Vector3(x,GroundAt(x,z),z),Quaternion.Euler(0,90,0));
        var shell=new List<Renderer>();
        for(int i=0;i<high;i++){var near=MeshObject("Closed container",root,closedMesh,ContainerMaterials(i==0?paint:upper));near.transform.localPosition=Vector3.up*i*ContainerHeight;shell.Add(near.GetComponent<Renderer>());}
        var volume=new Bounds(Vector3.up*ContainerHeight*high/2,new Vector3(ContainerWidth,ContainerHeight*high,ContainerLength));var c=root.gameObject.AddComponent<BoxCollider>();c.center=volume.center;c.size=volume.size;
        Occlude(root,volume,shell.ToArray(),Outline(root,volume,ContainerMaterials(paint)[0],null));return root;
    }
    static Transform OpenContainer(string label,string paint,Vector3 at,float yaw,bool tunnel,bool lined)
    {
        var root=Group("Open container "+label,solid);root.SetPositionAndRotation(new Vector3(at.x,GroundAt(at.x,at.z),at.z),Quaternion.Euler(0,yaw,0));var materials=ContainerMaterials(paint,true);var shell=Group("Shell",root);
        MeshObject("Open shell",shell,shellMesh,materials);
        for(int i=0;i<4;i++){
            if(!tunnel&&i>1){MeshObject("Closed rear door",shell,doorMeshes[i],materials).transform.localPosition=doorHinges[i];continue;}
            var hinge=Group("Door hinge "+i,shell);hinge.localPosition=doorHinges[i];var leaf=MeshObject("Door leaf",hinge,doorMeshes[i],materials);hinge.localRotation=Quaternion.Euler(0,(i%2==0?1:-1)*(i<2?1:-1)*(tunnel?112+i*5:104+i*9),0);
            var lb=doorMeshes[i].bounds;var lc=leaf.AddComponent<BoxCollider>();lc.center=lb.center;lc.size=lb.size;
        }
        void Wall(Vector3 c,Vector3 s){var b=root.gameObject.AddComponent<BoxCollider>();b.center=c;b.size=s;}
        foreach(int side in new[]{-1,1})Wall(new Vector3(side*(ContainerWidth/2-.12f),ContainerHeight/2,0),new Vector3(.24f,ContainerHeight,ContainerLength));Wall(new Vector3(0,ContainerHeight-.12f,0),new Vector3(ContainerWidth,.24f,ContainerLength));
        if(!tunnel)Wall(new Vector3(0,ContainerHeight/2,ContainerLength/2-.12f),new Vector3(ContainerWidth,ContainerHeight,.24f));
        var floor=Material("Container floor",new Color(.33f,.29f,.24f));Box("Floor boards",root,new Vector3(0,.04f,0),new Vector3(ContainerWidth-.5f,.05f,ContainerLength-.3f),floor);
        if(lined){var pale=Material("Interior lining",new Color(.74f,.69f,.6f));var inner=Group("Interior lining",shell);foreach(int side in new[]{-1,1})Box("Side lining",inner,new Vector3(side*(ContainerWidth/2-.34f),ContainerHeight/2,0),new Vector3(.06f,ContainerHeight-.5f,ContainerLength-.7f),pale);
            Box("Ceiling lining",inner,new Vector3(0,ContainerHeight-.42f,0),new Vector3(ContainerWidth-.6f,.06f,ContainerLength-.7f),pale);Box("End lining",inner,new Vector3(0,ContainerHeight/2,ContainerLength/2-.78f),new Vector3(ContainerWidth-.6f,ContainerHeight-.5f,.06f),Material("End lining",new Color(.56f,.6f,.5f)));}
        var volume=new Bounds(Vector3.up*ContainerHeight/2,new Vector3(ContainerWidth,ContainerHeight,ContainerLength));
        Occlude(root,volume,shell.GetComponentsInChildren<Renderer>().Where(r=>r.name!="Door leaf").ToArray(),Outline(root,volume,materials[0],floor));return root;
    }
    static void Marking(Transform root,string label)
    {
        var plate=Material("Marking plate",new Color(.9f,.91f,.88f));var ink=new Color(.07f,.08f,.09f);
        void Plate(Vector3 local,float yaw,Vector2 size){Box("Marking plate / "+label,root.Find("Shell"),local,new Vector3(size.x,size.y,.06f),plate,false,yaw).isStatic=false;Words(label,root.Find("Shell"),root.TransformPoint(local+Quaternion.Euler(0,yaw,0)*Vector3.back*.05f),root.rotation*Quaternion.Euler(0,yaw,0),size,size.y*8.2f,ink).fontStyle=FontStyles.Bold;}
        // South and north sides, and over the doors: readable from every lane.
        Plate(new Vector3(ContainerWidth/2+.1f,3.3f,0),270,new Vector2(3.6f,1.35f));Plate(new Vector3(-ContainerWidth/2-.1f,3.3f,0),90,new Vector2(3.6f,1.35f));Plate(new Vector3(0,ContainerHeight+.55f,-ContainerLength/2),0,new Vector2(3.2f,1.15f));
        // One on the roof edge for the high gameplay camera.
        Words(label,root.Find("Shell"),root.TransformPoint(new Vector3(0,ContainerHeight+.06f,-3.5f)),root.rotation*Quaternion.Euler(90,0,0),new Vector2(5,2.4f),17,new Color(.95f,.95f,.92f)).fontStyle=FontStyles.Bold;
    }

    static partial void Run(string command)
    {
        if(command=="build")Build();else if(command=="look")ApplyLook();else if(command=="capture"){Open();CaptureFinal();}else if(command=="capture-scenes"){Open();CaptureCutscenes();}else if(command=="validate")Validate();else if(command.EndsWith("playtest"))Begin(command);else throw new ArgumentException(command);
    }
    const string BaseScene="Library/LarynxRecovery/user-1939.unity",BuiltHash="Library/LarynxRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Larynx scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform environment,legacy;
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            environment=All<Transform>().Single(t=>t.name=="Environment"&&t.parent==null);legacy=Group(Legacy,null);
            EnlargeIsland();Physics.SyncTransforms();
            world=Group(World,environment);world.position=Vector3.zero;solid=Group("Set pieces with collision",world);dressing=Group("Dressing without collision",world);
            BuildContainerMeshes();Containers();HoldingUnit();RegisterTent();RadioPost();Stores();Shore();Lighting();BlockBuildings();Hiding();ClearOverlaps();Bake();
            var active=Patrols(All<NPCController>().OrderBy(g=>g.name).ToArray());BuildMission(All<PlayerScript>().Single(),active);
            Save();File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureFinal();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static void PutAway(Transform t){t.SetParent(legacy,true);}
    static void EnlargeIsland()
    {
        foreach(var root in new[]{environment,environment.Find("Outdoor"),Named("Ground Objects"),Named("FireFX")})foreach(var t in root.Cast<Transform>().ToArray()){
            if(t.name=="Outdoor")continue;var p=t.position;
            if(t.name=="Jettty")t.position+=WestShift;else if(t.name=="Jettty (1)")t.position+=SouthShift;
            else if(t.name.StartsWith("SM_Prop_Spotlight_01")&&p.x<-10.5f||t.name=="SM_Bld_Window_Bars_01")t.position+=WestShift;
            else if(t.name.StartsWith("SM_Prop_Spotlight_01")&&p.x>30)t.position+=SouthShift;
            else if(t.name=="SM_Veh_Plane_Destroyed_01"||t.name=="FX_Smoke_01 (8)"||t.name=="FX_Smoke_01 (2)")t.position+=PlaneShift;
            else{t.position=Enlarge(p);if(t.name.StartsWith("SM_Env_Grass_Square")){var s=t.localScale;t.localScale=new Vector3(s.x*Grow,s.y,s.z*Grow);}}
        }
        // The seven old containers, the pallets in the ledger lane and the bare truck frame give way to the new yard.
        foreach(var t in All<Transform>().Where(t=>t.name=="SM_Prop_Container_01"||t.name=="SM_Veh_Truck_01_Canopy_Structure_Destroyed"||new[]{"SM_Prop_Pallet_Loaded_01 (2)","SM_Prop_Pallet_Loaded_01 (3)","SM_Prop_Pallet_Loaded_01 (4)","SM_Prop_Pallet_Loaded_01 (5)","FX_Smoke_01 (9)","FX_Smoke_01 (10)","FX_Smoke_01 (11)","FX_Smoke_01 (12)","SM_Generic_TreeDead_01 (4)","SM_Generic_TreeDead_01 (5)"}.Contains(t.name)).ToArray())PutAway(t);
        Named("SM_Bld_Ruins_03").position=new Vector3(103,-.1f,-98.9f);Named("SM_Veh_Car_Small_Destroyed_01").position=new Vector3(105.5f,-.1f,-112.5f);Named("SM_Prop_PalletStack_01 (1)").position=new Vector3(8.6f,-.4f,-138.4f);Named("SM_Prop_PalletStack_01").position=new Vector3(1.6f,-.2f,-104.3f);
        foreach(var name in new[]{"Rain FX","Hostage","CameraTriggerParent","CustomScore","Choppers","Lights","WaypointParent"})PutAway(Named(name));
        var boats=Named("Exfil");boats.Find("SM_Veh_Boat_01").position+=WestShift;boats.Find("SM_Veh_Boat_01 (1)").position+=SouthShift;
    }
    static readonly RaycastHit[] hits=new RaycastHit[32];
    static float GroundAt(float x,float z)
    {
        float best=-99;int n=Physics.RaycastNonAlloc(new Vector3(x,30,z),Vector3.down,hits,60,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(hits[i].collider.name.StartsWith("SM_Env_Grass_Square")||hits[i].collider.name.StartsWith("SM_Env_Bridge"))best=Mathf.Max(best,hits[i].point.y);
        return best<-50?GroundY:best;
    }
    static Vector3 On(Vector3 p,float lift=0)=>new Vector3(p.x,GroundAt(p.x,p.z)+lift,p.z);
    static Transform cargo,unit;
    static void Containers()
    {
        // Three lanes, 10 units wide: A z -84, B z -99, C z -115.
        Container("A1 blue","blue",18,-76);Container("A3 blue under red","blue",54,-76,2,"red");
        Container("B1 green","green",18,-91.6f);OpenContainer("walk-through 1","yellow",new Vector3(36,0,-91.6f),0,true,false);Container("B3 green","green",54,-91.6f);
        Container("C1 red","red",18,-107.2f);Container("C3 red","red",54,-107.2f);
        Container("S1 green","green",18,-122.8f);Container("S2 red","red",36,-122.8f);OpenContainer("walk-through 2","yellow",new Vector3(54,0,-122.8f),0,true,false);
        var d11=OpenContainer("D-11","blue",new Vector3(80,0,-83.8f),90,false,true);Marking(d11,"D-11");var d71=OpenContainer("D-71","green",new Vector3(80,0,-99.4f),90,false,true);Marking(d71,"D-71");cargo=OpenContainer("D-17","red",new Vector3(80,0,-115),90,false,true);Marking(cargo,"D-17");
        Transform In(Transform c,string prefab,Vector3 local,float scale,float yaw=0){var go=Prop(prefab,c,c.TransformPoint(local),c.eulerAngles.y+yaw,scale,false);foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.isStatic=true;return go.transform;}
        for(int i=0;i<3;i++){In(d11,"SM_Prop_Crate_Stack_01",new Vector3(-1.3f+(i%2)*2.6f,.07f,-2.5f+i*2.7f),1.25f,i*7);In(d71,"SM_Prop_Barrel_Stack_01",new Vector3(1.3f-(i%2)*2.6f,.07f,-2.6f+i*2.6f),1.35f,i*11);}
        // D-17: opened sacks of flour, with grain and dried stores behind them.
        In(cargo,"SM_Prop_Sack_Large_01",new Vector3(-1.45f,.07f,-1.6f),1.5f,12).name="Food / flour 1";In(cargo,"SM_Prop_Sack_Large_01",new Vector3(.1f,.07f,-1.1f),1.5f,70).name="Food / flour 2";In(cargo,"SM_Prop_Sack_Large_01",new Vector3(1.55f,.07f,-1.8f),1.5f,140).name="Food / flour 3";
        In(cargo,"SM_Prop_Sack_Large_02",new Vector3(-1.5f,.07f,.6f),1.45f,30);In(cargo,"SM_Prop_Sack_Large_02",new Vector3(.2f,.07f,.9f),1.45f,95);In(cargo,"SM_Prop_Sack_Large_02",new Vector3(1.6f,.07f,.4f),1.45f,160);
        for(int i=0;i<3;i++)In(cargo,"SM_Prop_Sack_03",new Vector3(-1.4f+i*1.4f,.07f,-3.6f-(i%2)*.7f),1.5f,i*50);
        // Trolley tracks: from D-17, round behind the wreck side, to the unmarked container.
        var mark=Material("Trolley track",new Color(.31f,.24f,.19f));var line=new[]{new Vector3(71.8f,0,-116.2f),new Vector3(72.6f,0,-120.2f),new Vector3(76,0,-122.2f),new Vector3(84,0,-122),new Vector3(91,0,-120.6f),new Vector3(97.4f,0,-120.2f),new Vector3(98,0,-123)};
        var points=new List<Vector3>();for(int i=0;i<line.Length-1;i++)for(int k=0;k<8;k++)points.Add(Vector3.Lerp(line[i],line[i+1],k/8f));
        var vs=new List<Vector3>();var ts=new List<int>();for(int side=-1;side<=1;side+=2)for(int i=0;i<points.Count-1;i++){Vector3 a=points[i],b=points[i+1],r=Vector3.Cross(Vector3.up,(b-a).normalized);int k=vs.Count;foreach(var (p,o) in new[]{(a,-.11f),(a,.11f),(b,.11f),(b,-.11f)}){var q=On(p+r*(side*.55f+o),.05f);vs.Add(q);}ts.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
        MeshObject("Trolley wheel marks",dressing,SaveMesh("LarynxTrolleyTracks",vs,new[]{ts}),mark).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        Prop("SM_Prop_Cart_Tray_01",solid,On(new Vector3(92.4f,0,-117.4f)),70,1.7f).name="Food trolley";
    }
    static void Stroke(Transform parent,Vector2 a,Vector2 b,float width,Material m,float face){var d=b-a;var go=Box("Scratch",parent,new Vector3((a.x+b.x)/2,(a.y+b.y)/2,face),new Vector3(d.magnitude,width,.02f),m);go.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);go.isStatic=false;}
    static Transform wallMarks,vent;
    static void HoldingUnit()
    {
        unit=OpenContainer("unmarked / holding unit","plain",Unit,180,false,true);unit.name="Holding unit / unmarked container";
        void Bunk(float x,float z,float yaw){Fit("SM_Prop_BunkBed_01",unit,unit.TransformPoint(new Vector3(x,.07f,z)),new Vector3(1.75f,3,3.5f),unit.eulerAngles.y+yaw,false).name="Bunk bed / two beds";foreach(var c in new[]{0}){var b=unit.gameObject.AddComponent<BoxCollider>();b.center=new Vector3(x,1.4f,z);b.size=new Vector3(1.75f,2.8f,3.5f);}}
        Bunk(-1.5f,.6f,0);Bunk(-1.5f,4.6f,0);Bunk(1.5f,3.6f,0);
        foreach(float z in new[]{-3.2f,3.2f}){Box("Ceiling lamp",unit,new Vector3(0,ContainerHeight-.5f,z),new Vector3(1.1f,.08f,.5f),Material("Lamp glow",new Color(1,.93f,.76f),true));}
        // End wall, seen from the door: scratched rook on the left, nineteen marks beside it, the last one pale.
        wallMarks=Group("Wall marks / nineteen and a tower",unit);float face=ContainerLength/2-.83f;var dark=Material("Scratch dark",new Color(.12f,.12f,.11f),true);var fresh=Material("Scratch fresh",new Color(.97f,.94f,.85f),true);
        var rook=new[]{new Vector2(-.45f,0),new Vector2(-.45f,.22f),new Vector2(-.27f,.34f),new Vector2(-.24f,1.05f),new Vector2(-.42f,1.2f),new Vector2(-.42f,1.55f),new Vector2(-.2f,1.55f),new Vector2(-.2f,1.38f),new Vector2(-.1f,1.38f),new Vector2(-.1f,1.55f),new Vector2(.1f,1.55f),new Vector2(.1f,1.38f),new Vector2(.2f,1.38f),new Vector2(.2f,1.55f),new Vector2(.42f,1.55f),new Vector2(.42f,1.2f),new Vector2(.24f,1.05f),new Vector2(.27f,.34f),new Vector2(.45f,.22f),new Vector2(.45f,0),new Vector2(-.45f,0)};
        for(int i=0;i<rook.Length-1;i++)Stroke(wallMarks,rook[i]+new Vector2(-1.15f,2.75f),rook[i+1]+new Vector2(-1.15f,2.75f),.06f,dark,face);
        int n=0;for(int g=0;g<4;g++){var o=new Vector2(-.2f+(g%2)*1.15f,3.85f-(g/2)*.95f);for(int k=0;k<4&&n<19;k++){n++;Stroke(wallMarks,o+new Vector2(k*.2f,0),o+new Vector2(k*.2f+.02f,.72f),n==19?.085f:.055f,n==19?fresh:dark,face);}if(g<3){n++;Stroke(wallMarks,o+new Vector2(-.14f,.62f),o+new Vector2(.76f,.1f),.055f,dark,face);}}
        Require(n==19,"Nineteen marks, got "+n);
        vent=Group("Forced roof vent",unit);vent.localPosition=new Vector3(1.25f,ContainerHeight-.47f,.9f);vent.localScale=Vector3.one*.8f;Box("Open sky",vent,Vector3.zero,new Vector3(1.3f,.05f,1.3f),Material("Vent sky",new Color(.36f,.5f,.64f),true));foreach(int s in new[]{-1,1}){Box("Bent frame",vent,new Vector3(s*.7f,-.05f,0),new Vector3(.12f,.12f,1.5f),dark);Box("Bent frame",vent,new Vector3(0,-.05f,s*.7f),new Vector3(1.5f,.12f,.12f),dark);}
        var flap=Box("Forced grille",vent,new Vector3(-.75f,-.5f,0),new Vector3(.07f,1.1f,1.2f),Material("Vent grille",new Color(.3f,.32f,.33f)));flap.transform.localRotation=Quaternion.Euler(8,0,-24);
        foreach(var t in vent.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
        // The camouflage net over it.
        var net=Fit("SM_Bld_CamoNet_Tent_05",dressing,On(new Vector3(98,0,-131)),new Vector3(23,8.8f,11.2f),90,false);net.name="Camouflage net";foreach(var r in net.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>Shade("Camouflage net",m,new Color(.6f,.62f,.45f))).ToArray();var nb=Bounds(net);var space=Group("Net volume",solid);space.position=new Vector3(nb.center.x,nb.min.y,nb.center.z);Occlude(space,new Bounds(Vector3.up*nb.size.y/2,nb.size),net.GetComponentsInChildren<Renderer>(),null);
    }
    static Transform clerkA,clerkB;static GameObject registerBook,orderPaper;static Vector3 tableTop;
    static void RegisterTent()
    {
        var table=Prop("SM_Prop_Table_01",solid,On(new Vector3(-5.4f,0,-69.6f)),90,1.5f);table.name="Yard register table";var b=Bounds(table);
        registerBook=Prop("SM_Prop_Paper_Pile_01",dressing,new Vector3(b.center.x,b.max.y,b.center.z),80,1.7f,false);registerBook.name="Yard register";Prop("SM_Prop_Paper_Pile_02",dressing,new Vector3(b.center.x,b.max.y,b.center.z+1.1f),20,1.4f,false);
    }
    static void RadioPost()
    {
        var table=Prop("SM_Prop_Table_01",solid,On(new Vector3(70,0,-71.9f)),0,1.6f);table.name="Radio table";var b=Bounds(table);tableTop=new Vector3(b.center.x,b.max.y,b.center.z);
        Prop("SM_Prop_Radio_01",dressing,tableTop+new Vector3(-b.extents.x*.45f,0,.1f),200,1.7f,false).name="Patrol radio";orderPaper=Prop("SM_Prop_Paper_Pile_02",dressing,tableTop+new Vector3(b.extents.x*.35f,0,-.15f),12,1.7f,false);orderPaper.name="Transfer order papers";
        Prop("SM_Prop_Crate_Stack_02",solid,On(new Vector3(65.4f,0,-71.4f)),8,1.75f).name="Radio post crates";
    }
    static void Stores()
    {
        void Set(string prefab,float scale,params float[] at){for(int i=0;i<at.Length;i+=3){var go=Prop(prefab,solid,On(M(at[i],at[i+1])),at[i+2],scale);if(prefab.Contains("Cover"))foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>Shade("Store netting",m,new Color(.5f,.47f,.36f))).ToArray();}}
        Set("SM_Prop_Crate_Stack_02",1.55f, 1136,258,8, 1290,283,95, 996,434,15);
        Set("SM_Prop_Barrel_Stack_01",1.75f, 1219,217,0, 1241,324,14, 1300,389,4, 1237,434,24);
        Set("SM_Prop_Crate_Stack_Cover_01",1.35f, 888,327,20, 1106,474,75, 1443,400,10);
        Set("SM_Prop_Crate_Stack_01",1.2f, 883,255,4, 1125,367,12, 948,578,30, 1298,533,22, 1283,146,0);
        Set("SM_Prop_Crate_Cube_01",1.6f, 855,206,14);
        Set("SM_Prop_Pallet_Loaded_01",2.1f, 946,222,0, 974,369,10, 893,476,0, 1422,163,5, 849,53,0, 973,53,0);
    }
    static void Shore()
    {
        var random=new System.Random(41);float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        void Rock(float px,float py,float s,bool sea){var p=M(px,py);if(sea)Fit("SM_Env_Rock_01",dressing,new Vector3(p.x,-14,p.z),new Vector3(s*1.7f,13.2f,s*1.6f),random.Next(360),false);else Fit("SM_Env_Rock_01",solid,On(p,-.25f),new Vector3(s*1.25f,s*.95f,s),random.Next(360),true);}
        foreach(var (x,y,s) in new[]{(704f,208f,3.4f),(704f,398f,3.6f),(733,480,4.2f),(716,568,3.2f),(1594,350,3.4f),(1554,434,3.6f),(1566,585,4.2f)})Rock(x,y,s,true);
        foreach(var (x,y,s) in new[]{(903f,684f,3.4f),(852f,528f,2.4f),(992f,552f,3.1f),(1271f,567f,3.5f),(1531f,180f,4.2f),(1431,545,2.6f)})Rock(x,y,s,false);
        foreach(var (x,y,s) in new[]{(752f,180f,2.6f),(750f,340f,2.2f),(752f,436f,2f),(766f,560f,2.2f),(752,610,2.3f),(969,664,2.8f),(870,432,2f),(1444,612,2.4f),(1384,35,3f),(1552,48,2.9f),(1135,76,2.4f),(1539,560,2.5f),(1537,622,2.4f),(806,510,2),(1012,600,1.8f)})Prop(random.Next(2)==0?"SM_Env_Bush_Large_01":"SM_Env_Bush_Large_02",dressing,On(M(x,y),-.1f),random.Next(360),s*.36f,false).GetComponentsInChildren<Renderer>().ToList().ForEach(r=>r.sharedMaterials=r.sharedMaterials.Select(m=>Shade("Shore bush",m,new Color(.82f,1,.86f))).ToArray());
        foreach(var (x,y) in new[]{(780f,530f),(800f,552f),(915f,522f),(970f,492f),(850f,588f),(880f,672f),(760f,100f),(765f,52f),(770f,24f),(757,130),(840,560),(825,640),(790,612),(900,600),(950,640),(1000,520),(765,650),(860,505),(935,690),(1005,655)})Prop("SM_Env_Fern_01",dressing,On(M(x,y),-.05f),random.Next(360),R(1.5f,2.4f),false);
        int i=0;foreach(var (x,y) in new[]{(1115f,118f),(1205f,122f),(1460f,322f),(932f,703f),(884f,592f),(802f,602f),(764f,470f),(1010f,572f),(756f,528f),(1486,418),(1405,130),(1528,300),(758,700),(842,488),(1535,470),(770,240)}){var p=On(M(x,y));var tree=Prop("SM_Generic_TreeDead_01",dressing,p,random.Next(360),R(1.15f,1.6f),false);tree.name="Dead tree "+ ++i;var trunk=Group("Trunk "+i,solid);trunk.position=p+Vector3.up*1.5f;trunk.gameObject.AddComponent<BoxCollider>().size=new Vector3(.7f,3,.7f);}
    }
    // The grey fog and the sky the user chose by hand.
    static void Look()
    {
        var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityTechnologies/ParticlePack/Shared/Environment/Materials/Skybox.mat");Require(sky!=null,"Missing sky material.");
        // A copy for this level: the original is near black below the horizon, which drew a dark band where the water ends.
        const string own=Folder+"/Larynx sky.mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(own);if(copy==null){copy=new Material(sky);AssetDatabase.CreateAsset(copy,own);}
        copy.CopyPropertiesFromMaterial(sky);copy.SetColor("_GroundColor",new Color(.494f,.494f,.494f));EditorUtility.SetDirty(copy);sky=copy;
        RenderSettings.skybox=sky;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.5566038f,.5566038f,.5566038f);RenderSettings.fogDensity=.008f;
        foreach(var c in All<Camera>().Where(c=>c.CompareTag("MainCamera"))){c.clearFlags=CameraClearFlags.Skybox;c.backgroundColor=RenderSettings.fogColor;}
    }
    // Changes only the look of the built scene, without rebuilding it.
    static void ApplyLook()
    {
        Require(File.ReadAllText(BuiltHash)==Hash(ScenePath),"The Larynx scene was changed outside this builder; nothing was overwritten.");
        Open();Look();Save();File.WriteAllText(BuiltHash,Hash(ScenePath));
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.5f,.57f,.67f);RenderSettings.ambientEquatorColor=new Color(.42f,.47f,.53f);RenderSettings.ambientGroundColor=new Color(.24f,.24f,.25f);Look();
        foreach(var c in All<Camera>().Where(c=>c.CompareTag("MainCamera"))){c.farClipPlane=Mathf.Max(c.farClipPlane,420);}
        var sun=Group("Low evening sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.92f,.82f);sun.intensity=1.55f;sun.transform.rotation=Quaternion.Euler(38,58,0);sun.shadows=LightShadows.Soft;sun.shadowStrength=.6f;RenderSettings.sun=sun;
        var glow=Material("Lamp glow",new Color(1,.93f,.76f),true);
        void Pool(Vector3 at,float height,float intensity,float range,float angle){var l=Group("Flood pool",world).gameObject.AddComponent<Light>();l.type=LightType.Spot;l.transform.position=new Vector3(at.x,height,at.z);l.transform.rotation=Quaternion.Euler(90,0,0);l.color=new Color(1,.84f,.58f);l.intensity=intensity;l.range=range;l.spotAngle=angle;l.innerSpotAngle=angle*.35f;l.shadows=LightShadows.None;}
        void Pole(float x,float z,float yaw){var p=On(new Vector3(x,0,z));var pole=Prop("SM_Prop_Spotlight_01",dressing,p,yaw,1.75f,false);pole.name="Yard floodlight";var c=Group("Floodlight post",solid);c.position=p+Vector3.up*1.5f;c.gameObject.AddComponent<BoxCollider>().size=new Vector3(.5f,3,.5f);var fwd=Quaternion.Euler(0,yaw,0)*Vector3.forward;var pb=Bounds(pole);foreach(int gx in new[]{-1,1})foreach(float gy in new[]{.42f,1.42f}){var lampFace=Box("Lit lamp",dressing,p+Quaternion.Euler(0,yaw,0)*new Vector3(gx*.6f,0,.36f)+Vector3.up*(pb.max.y-p.y-gy),new Vector3(.62f,.46f,.05f),glow,false,yaw);lampFace.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}Pool(p+fwd*2,10.5f,105,20,96);}
        Pole(63.6f,-79.6f,200);Pole(62.9f,-91.6f,90);Pole(62.9f,-106.6f,90);Pole(91.4f,-88.6f,200);Pole(91.6f,-105.2f,230);Pole(45.2f,-117.6f,180);Pole(29.4f,-84.4f,160);Pole(8.4f,-112.6f,120);Pole(91.2f,-137.4f,0);
        foreach(var t in environment.Find("Outdoor").Cast<Transform>().Where(t=>t.name.StartsWith("SM_Prop_Spotlight_01")).ToArray())Pool(t.position+t.forward*2.2f,10.8f,105,20,92);
        Pool(new Vector3(-55.6f,0,-88),7,90,22,100);Pool(new Vector3(54,0,-209),7,90,22,100);Pool(new Vector3(90,0,-168),11,130,24,100);
        void Lamp(Vector3 at,float intensity,float range){var l=Group("Interior lamp",world).gameObject.AddComponent<Light>();l.type=LightType.Point;l.transform.position=at;l.color=new Color(1,.86f,.62f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;}
        Lamp(cargo.TransformPoint(new Vector3(0,4.3f,-2)),9,9);Lamp(unit.TransformPoint(new Vector3(0,3.9f,-3)),5,9);Lamp(unit.TransformPoint(new Vector3(0,3.9f,3.2f)),5,9);Lamp(new Vector3(30,3.4f,-67.2f),14,8);Lamp(new Vector3(-1.7f,3.6f,-66.5f),14,9);Lamp(tableTop+new Vector3(.4f,3,-1.2f),10,7);
        var sea=Named("Plane").GetComponent<Renderer>();sea.shadowCastingMode=ShadowCastingMode.Off;sea.sharedMaterial=Shade("Larynx sea",sea.sharedMaterial,new Color(.12f,.3f,.42f),true);
    }
    // Existing buildings and vehicles: hidden from the camera line in the same way as the containers.
    static void BlockBuildings()
    {
        foreach(var t in environment.GetComponentsInChildren<Transform>().Where(t=>!t.IsChildOf(world)&&(t.name.StartsWith("SM_Bld_Tent_01")||t.name=="SM_Bld_SmallBuilding_02"||t.name.StartsWith("SM_Bld_ControlTower_Destroyed")||t.name.StartsWith("SM_Bld_GuardTower_Destroyed")||t.name=="SM_Prop_GuardTower_01"||t.name=="SM_Veh_Plane_Destroyed_01"||t.name.StartsWith("SM_Prop_BaseWall")||t.name=="SM_Bld_Ruins_03")).ToArray()){
            var rs=t.GetComponentsInChildren<Renderer>();if(rs.Length==0||t.name=="SM_Veh_Plane_Destroyed_01")continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);var root=Group("Camera volume / "+t.name,world);root.position=new Vector3(b.center.x,b.min.y,b.center.z);var v=new Bounds(Vector3.up*b.size.y/2,b.size*.94f);
            Occlude(root,v,rs,t.name=="SM_Prop_GuardTower_01"?null:Outline(root,v,Material("Building outline",new Color(.3f,.34f,.29f)),null));}
        // Spotlight heads and netting on piers never block the view enough to matter.
        var add=new[]{(new Vector3(101,1.4f,-86),"First aid"),(new Vector3(12,1.4f,-181),"First aid"),(new Vector3(43.5f,1.4f,-87),"First aid")};int i=0;foreach(var c in Named("Collectibles").Cast<Transform>()){var p=add[i++].Item1;c.position=new Vector3(p.x-(i==1?4:0),GroundAt(p.x,p.z)+1.9f,p.z);}
    }
    static readonly (Vector3 at,Vector3 step)[] HidingPlaces={(new Vector3(98,0,-76.4f),new Vector3(-2.6f,0,0)),(new Vector3(63.4f,0,-86.4f),new Vector3(0,0,-2.6f)),(new Vector3(42.6f,0,-94),new Vector3(0,0,-3)),(new Vector3(30.6f,0,-127.6f),new Vector3(0,0,-2.6f)),(new Vector3(16,0,-170),new Vector3(0,0,-2.6f))};
    static void Hiding()
    {
        for(int i=0;i<5;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));var p=On(HidingPlaces[i].at);spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.Euler(0,90,0));crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=On(HidingPlaces[i].at+HidingPlaces[i].step);}
    }
    // Anything the new yard would grow through is put away rather than left inside it.
    static void ClearOverlaps()
    {
        Physics.SyncTransforms();var log=new List<string>();var boxes=solid.Cast<Transform>().Where(t=>t.name.Contains("ontainer")).ToArray();
        foreach(var t in environment.Find("Outdoor").Cast<Transform>().Concat(environment.Cast<Transform>()).Where(t=>t.gameObject.activeSelf&&t!=world&&t.name!="Outdoor"&&!t.name.Contains("Grass_Square")&&!t.name.StartsWith("Jettty")&&!t.name.Contains("Plane_")).ToArray()){
            var b=Bounds(t.gameObject);b.Expand(t.name.Contains("Tree")?-1.6f:-.1f);foreach(var c in boxes){var v=new Bounds(c.position+Vector3.up*3,new Vector3(Mathf.Abs(c.forward.x)>.5f?14.4f:5.6f,6,Mathf.Abs(c.forward.x)>.5f?5.6f:14.4f));if(v.Intersects(b)){log.Add(t.name+" "+t.position+" in "+c.name);PutAway(t);break;}}}
        legacy.gameObject.SetActive(false);File.WriteAllLines(Evidence+"/put-away.txt",log);
    }
    static void Bake()
    {
        Physics.SyncTransforms();foreach(var s in All<NavMeshSurface>()){s.RemoveData();if(s.transform!=environment)s.enabled=false;}var surface=environment.GetComponent<NavMeshSurface>();surface.enabled=true;
        bool Walk(Transform t)=>t.name.StartsWith("SM_Env_Grass_Square")||t.name.StartsWith("Jettty")||t.name.StartsWith("SM_Env_Bridge");
        foreach(var t in environment.Cast<Transform>().Concat(environment.Find("Outdoor").Cast<Transform>()).Concat(solid.Cast<Transform>()).Where(t=>t.name!="Outdoor"&&t!=world&&!Walk(t)).ToArray()){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.17f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Larynx NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/LarynxNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var tri=NavMesh.CalculateTriangulation();var log=new List<string>{"NavMesh vertices "+tri.vertices.Length+(tri.vertices.Length>0?" y "+tri.vertices.Min(v=>v.y)+".."+tri.vertices.Max(v=>v.y):"")};
        foreach(var x in new[]{-41f,-30,-12,-4,10})foreach(var h in Physics.RaycastAll(new Vector3(x,30,-90.4f),Vector3.down,60))log.Add(x+" "+Hierarchy(h.collider.transform)+" y "+h.point.y+" layer "+h.collider.gameObject.layer+" convex "+(h.collider is MeshCollider mc&&mc.convex));
        foreach(var x in new[]{-41f,-30,-12,-4,10})log.Add(x+" nav "+NavMesh.SamplePosition(new Vector3(x,0,-90.4f),out var nh,3,NavMesh.AllAreas)+" "+nh.position);File.WriteAllLines(Evidence+"/navigation.txt",log);
    }
    static Vector3 Floor(Vector3 p)
    {
        p.y=GroundY;Require(NavMesh.SamplePosition(new Vector3(Insertion.x,GroundY,Insertion.z),out var start,2.5f,NavMesh.AllAreas),"Insertion must stand on the west pier");var path=new NavMeshPath();
        foreach(float r in new[]{0f,.6f,1.2f,2f})for(int i=0;i<(r==0?1:12);i++){var c=p+new Vector3(Mathf.Cos(i*Mathf.PI/6)*r,0,Mathf.Sin(i*Mathf.PI/6)*r);if(NavMesh.SamplePosition(c,out var hit,.8f,NavMesh.AllAreas)&&NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return hit.position;}
        throw new InvalidOperationException("Missing connected ground at "+p);
    }
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    // One straight-sided loop per guard, from the red dots and cones on the attached map.
    static readonly (string area,Vector3[] loop)[] Routes={
        ("Register tent",L(4.2f,-73,4.2f,-84.5f,1.8f,-84.5f,1.8f,-73)),("Lane B west",L(31,-97.4f,15,-97.4f,15,-99.6f,31,-99.6f)),("Lane A east",L(55.5f,-81.6f,42,-81.6f,42,-83.8f,55.5f,-83.8f)),
        ("Lane B east",L(46,-98.3f,61,-98.3f,61,-100.5f,46,-100.5f)),("Lane C",L(39,-114.8f,20,-114.8f,20,-117,39,-117)),("Marked cargo",L(67.4f,-117,67.4f,-101,65.2f,-101,65.2f,-117)),
        ("Holding unit",L(76,-129.7f,86,-129.7f,86,-127.4f,76,-127.4f)),("South-west scrub",L(3,-128.4f,16.6f,-128.4f,16.6f,-130.6f,3,-130.6f)),("South yard",L(32,-149,21.5f,-149,21.5f,-151.2f,32,-151.2f)),
        ("Launch crew 1",L(48,-131.6f,36,-131.6f,36,-133.8f,48,-133.8f)),("Launch crew 2",L(72,-133,84,-133,84,-135.2f,72,-135.2f))};
    static readonly (int guard,Vector3[] loop)[] Searches={(0,L(1.6f,-87,1.6f,-99,4,-99,4,-87)),(4,L(39,-114.8f,20,-114.8f,20,-117,39,-117)),(5,L(67.2f,-94,67.2f,-117,65,-117,65,-94))};
    static Waypoint[] Route(string name,Vector3[] loop,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in loop){var t=Group(name,group);t.position=Floor(p);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static NPCController[] Patrols(NPCController[] guards)
    {
        Require(guards.Length==11,"Eleven retained guard identities");var group=Group("Patrol routes / one per guard",world);
        for(int i=0;i<guards.Length;i++){
            var g=guards[i];for(var t=g.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);g.enabled=true;var ws=Route("Patrol / "+Routes[i].area,Routes[i].loop,group,3+i%3*.5f);
            g.waypoints=ws;g.patrolInOrder=true;var a=g.GetComponent<NavMeshAgent>();g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(ws[1].transform.position-ws[0].transform.position,Vector3.up));
            var f=g.GetComponent<FieldOfView>();f.obstacleMask|=1;f.sightHeight=1.6f;
        }
        return guards;
    }
    // Still frames of each cutscene at its key moments, posed exactly as the Timeline poses them.
    static void CaptureCutscenes()
    {
        var flow=All<MissionFlowController>().SingleOrDefault();if(flow==null)return;var cine=flow.manager.missionCinematic;var island=flow.GetComponent<LarynxIsland>();
        void Stills(string name,UnityEngine.Playables.PlayableDirector d,GameObject actors,MissionCinematicController.StagedActor[] staging,Cinemachine.CinemachineVirtualCamera[] cams)
        {
            actors.SetActive(true);var clips=((UnityEngine.Timeline.TimelineAsset)d.playableAsset).GetOutputTracks().OfType<CinemachineTrack>().Single().GetClips().OrderBy(c=>c.start).ToArray();Vector3 west=island.westBoat.position,south=island.launch.position;
            for(int i=0;i<clips.Length;i++){double t=clips[i].start+clips[i].duration*.6;foreach(var c in cams)c.gameObject.SetActive(true);d.time=t;d.Evaluate();MissionCinematicController.EvaluateStaging(d,staging,Array.Empty<MissionCinematicController.StagedShot>());if(d==cine.opening)island.westBoat.position=west+island.arrivalOffset*(1-Mathf.Clamp01((float)t/island.arrivalSeconds));if(d==flow.closing.director)island.launch.position=south+island.departureOffset*(float)(t/d.duration);foreach(var card in island.cards)if(card.panel!=null&&card.sequence==flow.closing)card.panel.SetActive(d==flow.closing.director);
                var cam=cams.First(c=>c.name==clips[i].displayName);foreach(var s in actors.GetComponentsInChildren<SkinnedMeshRenderer>())s.forceMatrixRecalculationPerRender=true;Capture("scene-"+name+"-"+(i+1),cam.transform.position,cam.transform.position+cam.transform.forward*10,false,0,cam.m_Lens.FieldOfView);}
        }
        try{Stills("1",cine.opening,cine.stagedActors,cine.actorStaging,cine.shots);int n=2;foreach(var s in flow.interludes.Concat(new[]{flow.closing}))Stills((n++).ToString(),s.director,s.actors,s.actorStaging,s.cameras);}
        finally{Open();}
    }
    static void CaptureFinal()
    {
        bool fog=RenderSettings.fog;RenderSettings.fog=false;Capture("after-reference-view",new Vector3(27,92,-222),new Vector3(44,0,-122),false,0,48);Capture("after-map",new Vector3(28,180,-127),new Vector3(28,0,-127),true,77);RenderSettings.fog=fog;
        Capture("after-lanes",new Vector3(16,22,-150),new Vector3(50,0,-100));Capture("after-marked",new Vector3(58,13,-126),new Vector3(80,2,-105));Capture("after-unit-inside",unit==null?new Vector3(98,3.6f,-123.4f):unit.TransformPoint(new Vector3(-.2f,3.7f,-6.6f)),new Vector3(98,2.4f,-137));Capture("after-radio",new Vector3(76.5f,3.6f,-76.5f),new Vector3(66,1.8f,-70));Capture("after-pier",new Vector3(-30,4,-91),new Vector3(20,3,-86));Capture("after-south",new Vector3(36,7,-152),new Vector3(54,0,-178));
    }
}
