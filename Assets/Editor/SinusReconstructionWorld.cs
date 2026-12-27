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

// The freight yard. X runs east and Z north from the south-west corner of the fence, exactly as in the brief.
public static partial class SinusReconstruction
{
    const float K=3,F=1.9f,High=9,GroundY=0,CW=5.6f,CH=5.5f,CL=14.4f,YardX=150,YardZ=96,Divide=98.2f;
    const string Shared="Assets/CampaignRedesign/LarynxLabyrinth/";
    static readonly Vector3 Start=new Vector3(-6,0,14.8f),KeyAt=new Vector3(88.6f,0,81.5f),SecondAt=new Vector3(137,0,86.2f),Car=new Vector3(-29.8f,0,13),PassEast=new Vector3(97.4f,0,14.2f),PassWest=new Vector3(52.6f,0,14.2f);
    static readonly Vector3[] LabelAt={new Vector3(42.4f,0,25.6f),new Vector3(50.3f,0,80.8f),new Vector3(72.6f,0,49.4f),new Vector3(126.9f,0,62.6f)};
    static readonly float[] OutZ={6.2f,13.2f,20.2f,27.2f,34.2f};const float OutX=134;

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
    // The three painted marks: the shape carries the meaning, the colour only repeats it.
    static readonly Color Blue=new Color(.16f,.50f,.80f),Yellow=new Color(.95f,.66f,.12f),Green=new Color(.17f,.62f,.30f);
    static Mesh MarkMesh(string shape,float thick)
    {
        var v=new List<Vector3>();var t=new List<int>();int n=shape=="circle"?40:shape=="square"?4:3;float turn=shape=="square"?45:0;
        var p=Enumerable.Range(0,n).Select(i=>{float a=(turn+i*360f/n)*Mathf.Deg2Rad;return new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*(shape=="square"?.7071f:shape=="triangle"?.58f:.5f);}).ToArray();
        for(int i=0;i<n;i++){int k=v.Count;v.Add(p[i]);v.Add(p[(i+1)%n]);v.Add(p[(i+1)%n]*(1-thick));v.Add(p[i]*(1-thick));t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        return SaveMesh("SinusMark "+shape+(thick<1?" outline":""),v,new[]{t});
    }
    static GameObject Mark(string shape,Transform parent,Vector3 at,Quaternion rotation,float size,float thick=1)
    {
        var g=MeshObject("Mark / "+shape,parent,MarkMesh(shape,thick),Material("Mark "+shape,shape=="circle"?Blue:shape=="square"?Green:Yellow,false,true,.12f));g.transform.SetPositionAndRotation(at,rotation);g.transform.localScale=Vector3.one*size;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;
    }

    // ---- Commands
    static partial void Run(string command)
    {
        if(command=="build")Build();else if(command=="capture"){Open();CaptureFinal();}else if(command=="look"){Open();CaptureLook();}else RunMission(command);
    }
    static partial void RunMission(string command);
    static partial void Populate();
    const string BaseScene="Library/SinusRecovery/user-base.unity",BuiltHash="Library/SinusRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Sinus scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform environment,legacy,walls;
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();doors.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            legacy=Group(Legacy,null);environment=All<NavMeshSurface>().First().transform;PutOldYardAway();
            world=Group(World,environment);world.position=Vector3.zero;walls=Group("Walls, fences and gates",world);solid=Group("Containers and props with collision",world);dressing=Group("Dressing without collision",world);
            Ground();Fences();Buildings();Stacks();Outbound();Labels();Furnish();Outside();Hiding();Lighting();Bake();
            Populate();
            Save();File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureFinal();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static readonly List<NPCController> crew=new List<NPCController>();
    // The old warehouse stays in the file, switched off, so nothing of the original level is lost.
    static void PutOldYardAway()
    {
        foreach(var t in environment.Cast<Transform>().ToArray())t.SetParent(legacy,true);environment.SetPositionAndRotation(Vector3.zero,Quaternion.identity);environment.localScale=Vector3.one;
        var post=Named("Enemy");crew.Clear();var all=All<NPCController>().OrderBy(g=>int.TryParse(new string(g.name.Where(char.IsDigit).ToArray()),out int n)?n:0).ToArray();Require(all.Length>=10,"Guards already in the scene");crew.AddRange(all.Take(10));
        post.gameObject.SetActive(true);foreach(var g in crew){g.gameObject.SetActive(true);g.transform.SetParent(post,true);}foreach(var t in post.Cast<Transform>().Where(t=>t.GetComponent<NPCController>()==null||!crew.Contains(t.GetComponent<NPCController>())).ToArray())t.SetParent(legacy,true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Collectibles","MissionObjective","LevelManager","Sound_Instance","Bar System Manager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray())if(r!=legacy&&r!=environment&&!keep.Contains(r.name)&&!Enumerable.Range(1,6).Any(i=>r.name.EndsWith("BodyHide - 0"+i)))r.SetParent(legacy,true);
        int k=0;var kit=Named("Collectibles");kit.gameObject.SetActive(true);foreach(var c in kit.Cast<Transform>().ToArray()){var at=new[]{new Vector3(33,1.9f,38.4f),new Vector3(93.6f,1.9f,73),new Vector3(147.4f,1.9f,24)};if(k<3){c.gameObject.SetActive(true);c.position=at[k++];}else c.SetParent(legacy,true);}
        legacy.gameObject.SetActive(false);
    }

    // ---- Ground
    static readonly Rect StoresRect=new Rect(6,57.5f,52.5f,33.75f),DispatchRect=new Rect(81,70.5f,15,15);
    static readonly (string name,float x0,float x1,float z0,float z1)[] Areas={("Water yard",3,51,3,39),("Cargo stacks",53.5f,96.5f,4.5f,24),("Weighbridge",55,97,24,41),("Outbound yard",99,147,3,39),("Loading street",0,150,42.5f,53.5f),("Box stores",6,58.5f,57.5f,91.25f),("Dispatch office",81,96,70.5f,85.5f),("Exit yard",99,150,53.5f,96),("West road",-36,-1,4,40)};
    static void Ground()
    {
        // Collision only where people may walk; the picture carries on into the haze.
        void Walk(string n,float x0,float x1,float z0,float z1){var g=Group("Ground / "+n,solid).gameObject;g.transform.position=new Vector3((x0+x1)/2,-.5f,(z0+z1)/2);g.AddComponent<BoxCollider>().size=new Vector3(x1-x0,1,z1-z0);}
        Walk("yard",0,YardX+6,0,YardZ);Walk("outside the cut fence",-36,0,2,40);
        var random=new System.Random(6);var root=Group("Paving",dressing);
        // Three tones each of plain, water-blue and outbound-green slab, then joints.
        var tones=new List<Material>();foreach(var (n,c) in new[]{("Paving",new Color(.36f,.35f,.355f)),("Paving water",new Color(.19f,.30f,.41f)),("Paving outbound",new Color(.20f,.325f,.26f))})for(int i=0;i<3;i++)tones.Add(Material(n+" "+i,c*(.92f+.08f*i)));tones.Add(Material("Paving joint",new Color(.15f,.145f,.15f)));
        int block=0;for(float cx=0;cx<YardX;cx+=30)for(float cz=0;cz<YardZ;cz+=24){
            var v=new List<Vector3>();var t=Enumerable.Range(0,10).Select(_=>new List<int>()).ToArray();
            for(float x=cx+3;x<cx+30;x+=6)for(float z=cz+3;z<cz+24;z+=6){if(z>42&&z<54)continue;int kind=x<51&&z<39?1:x>99&&x<147&&z<39?2:0;Cube(v,t[kind*3+random.Next(3)],new Vector3(x,-.1f,z),new Vector3(5.92f,.2f,5.92f));Cube(v,t[9],new Vector3(x,-.13f,z),new Vector3(6,.2f,6));}
            if(v.Count>0)MeshObject("Paving "+block,root,SaveMesh("SinusPaving"+block++,v,t),tones.ToArray());}
        var road=Material("Road",new Color(.135f,.13f,.14f));var white=Material("Road edge",new Color(.72f,.70f,.66f));var line=Material("Road line",new Color(.80f,.62f,.22f));
        Box("Loading street",root,new Vector3(60,-.1f,48),new Vector3(192,.2f,12),road);foreach(float z in new[]{42.5f,53.5f})Box("Street edge",root,new Vector3(75,.012f,z),new Vector3(150,.02f,.22f),white);for(float x=-32;x<148;x+=7.3f)if(Mathf.Abs(x-Divide)>3)Box("Street line",root,new Vector3(x,.012f,48),new Vector3(3.6f,.02f,.32f),line);
        Mark("circle",dressing,new Vector3(23.8f,.03f,20),Quaternion.Euler(90,90,0),16,.16f);Mark("square",dressing,new Vector3(111,.03f,20),Quaternion.Euler(90,90,0),14,.13f);
        var sand=Box("Desert",dressing,new Vector3(75,-.62f,40),new Vector3(1100,.8f,900),Material("Desert sand",new Color(.47f,.41f,.31f)));sand.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        var patch=new List<Vector3>();var patchT=new List<int>();for(int i=0;i<90;i++){var c=new Vector3((float)random.NextDouble()*360-110,-.205f+i*.0004f,(float)random.NextDouble()*280-90);if(c.x>-14&&c.x<164&&c.z>-14&&c.z<110)continue;float rx=5+(float)random.NextDouble()*13,rz=rx*(.4f+(float)random.NextDouble()*.4f);int k=patch.Count;patch.Add(c);for(int j=0;j<14;j++){float a=j*Mathf.PI/7,w=.8f+.35f*(float)random.NextDouble();patch.Add(c+new Vector3(Mathf.Sin(a)*rx*w,0,Mathf.Cos(a)*rz*w));patchT.AddRange(new[]{k,k+1+j,k+1+(j+1)%14});}}
        MeshObject("Sand patches",root,SaveMesh("SinusSand",patch,new[]{patchT}),Material("Desert patch",new Color(.42f,.365f,.28f))).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        // West road past the car, the south road, and the loop out of the exit gate.
        void Road(float x0,float x1,float z0,float z1)=>Box("Road",root,new Vector3((x0+x1)/2,-.16f,(z0+z1)/2),new Vector3(x1-x0,.2f,z1-z0),road);
        Road(-34.5f,-26,-12,54);Road(-220,380,-34,-12);Road(150,176,70,82);Road(168,176,-12,70);for(float x=-215;x<380;x+=12)Box("Road line",root,new Vector3(x,-.05f,-23),new Vector3(6,.03f,.45f),line);
        var floor=Material("Stores floor",new Color(.40f,.33f,.28f));Box("Stores floor",root,new Vector3(32.25f,-.04f,74.4f),new Vector3(52.4f,.1f,33.6f),floor);Box("Dispatch floor",root,new Vector3(88.5f,-.04f,78),new Vector3(14.9f,.1f,14.9f),Material("Dispatch floor",new Color(.21f,.235f,.27f)));
        Mark("triangle",dressing,new Vector3(32.3f,.03f,62),Quaternion.Euler(90,90,0),6.4f,.2f);
    }

    // ---- Fences and the two gates
    static GameObject streetBlock,exitBlock;static Transform[] streetLeaves,exitLeaves;static Light[] gateReds;static GameObject gateLamps;
    static void Fence(float x0,float z0,float x1,float z1,string kind="Military/SM_Prop_Fence_01")
    {
        var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);float length=Vector3.Distance(a,b);int n=Mathf.Max(1,Mathf.RoundToInt(length/7.5f));float yaw=Mathf.Abs(x1-x0)>.1f?0:90;
        for(int i=0;i<n;i++){var g=Fit(kind,solid,Vector3.Lerp(a,b,(i+.5f)/n),new Vector3(length/n,4.6f,.4f),yaw);g.name="Yard fence";var bound=Bounds(g);var space=Group("Camera volume / fence",world);space.position=new Vector3(bound.center.x,0,bound.center.z);Occlude(space,new Bounds(Vector3.up*bound.size.y/2,bound.size),g.GetComponentsInChildren<Renderer>(),Low(space,Material("Cut fence",new Color(.34f,.35f,.37f)),(new Vector3(0,.25f,0),new Vector3(yaw==0?length/n:.16f,.5f,yaw==0?.16f:length/n))));}
    }
    static (GameObject block,Transform[] leaves) Gate(string name,float x,float z0,float z1)
    {
        var steel=Material("Gate post",new Color(.23f,.25f,.29f));foreach(float z in new[]{z0,z1})Box("Gate post",solid,new Vector3(x,2.7f,z),new Vector3(.6f,5.4f,.6f),steel,true);
        var block=Group(name+" shut",walls).gameObject;block.transform.position=new Vector3(x,0,(z0+z1)/2);var c=block.AddComponent<BoxCollider>();c.center=new Vector3(0,2.3f,0);c.size=new Vector3(.4f,4.6f,z1-z0);var o=block.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=c.center;o.size=new Vector3(1.6f,4.6f,z1-z0+.4f);o.carving=true;o.carveOnlyStationary=false;
        var leaves=new Transform[2];float half=(z1-z0)/2-.35f;
        for(int s=0;s<2;s++){var hinge=Group(name+" leaf "+s,walls);hinge.position=new Vector3(x,0,s==0?z0+.3f:z1-.3f);var leaf=Fit("Military/SM_Prop_Fence_Gate_01",hinge,new Vector3(x,0,s==0?z0+.3f+half/2:z1-.3f-half/2),new Vector3(half,4.4f,.3f),90,false);foreach(var t in leaf.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;leaves[s]=hinge;}
        return (block,leaves);
    }
    static void Fences()
    {
        Fence(0,0,YardX,0);Fence(0,YardZ,YardX,YardZ);
        Fence(0,0,0,11);Fence(0,18.6f,0,42.2f);Fence(0,53.8f,0,YardZ);Fence(YardX,0,YardX,69.8f);Fence(YardX,82.2f,YardX,YardZ);
        // The west end of the street is shut for the night, which is why Ahmed uses the cut panel.
        foreach(float z in new[]{45.1f,50.9f})Fit("Military/SM_Prop_Fence_Gate_01",solid,new Vector3(0,0,z),new Vector3(5.7f,4.5f,.35f),90).name="West street gate / always shut";
        // The cut panel: two bent halves folded back, the gap between them open.
        foreach(var (z,yaw) in new[]{(11.6f,60f),(18.1f,118f)}){var g=Fit("Military/SM_Prop_Fence_Damaged_01",dressing,new Vector3(-1.1f,0,z),new Vector3(2.6f,3.9f,1),yaw,false);g.name="Cut fence panel";}
        foreach(float z in new[]{11f,18.6f})Box("Cut fence post",solid,new Vector3(0,2.4f,z),new Vector3(.36f,4.8f,.36f),Material("Gate post",new Color(.23f,.25f,.29f)),true);
        // Dividing fence: only the passage and the street gate go through it.
        Fence(Divide,0,Divide,11.05f);Fence(Divide,17.35f,Divide,42.2f);Fence(Divide,53.8f,Divide,YardZ);
        foreach(float z in new[]{11.2f,17.2f})Box("Passage side panel",solid,new Vector3(97.5f,2.3f,z),new Vector3(1.9f,4.6f,.3f),Material("Passage panel",new Color(.27f,.29f,.32f)),true);
        (streetBlock,streetLeaves)=Gate("Street gate",Divide,42.5f,53.5f);(exitBlock,exitLeaves)=Gate("Exit gate",YardX,70,82);
        var reds=new List<Light>();gateLamps=Group("Gate lamps / red after the lockdown",walls).gameObject;
        foreach(var at in new[]{new Vector3(Divide,5.7f,42.5f),new Vector3(Divide,5.7f,53.5f),new Vector3(YardX,5.7f,70),new Vector3(YardX,5.7f,82)}){Box("Gate lamp",gateLamps.transform,at,new Vector3(.75f,.55f,.75f),Material("Gate red",new Color(1,.12f,.08f),true));var l=Group("Gate glow",gateLamps.transform).gameObject.AddComponent<Light>();l.transform.position=at+new Vector3(at.x>140?-2:2,.6f,at.z==42.5f||at.z==70?1.6f:-1.6f);l.type=LightType.Point;l.color=new Color(1,.12f,.08f);l.range=17;l.intensity=26;l.shadows=LightShadows.None;reds.Add(l);}
        gateReds=reds.ToArray();
    }

    // ---- Walls: box stores and dispatch office. One camera volume for each 7.5-unit module.
    sealed class Door{public Transform leaf,root;public GameObject blocker;public bool shut;}
    static readonly List<Door> doors=new List<Door>();
    static Material trimMat,cutMat;
    static Transform Wall(string kind,float x,float z,bool alongX,bool trim)
    {
        var root=Group("Wall "+kind+" "+x+","+z,walls);root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,alongX?0:90,0));bool door=kind.StartsWith("door"),half=kind=="half";float width=half?3.75f:7.5f;
        GameObject Part(string name){var g=Prop(name,root,Vector3.zero,0,K,false);g.transform.localPosition=new Vector3(0,g.transform.position.y,0);g.transform.localRotation=Quaternion.identity;return g;}
        if(half)Box("Half wall",root,new Vector3(0,High/2,0),new Vector3(width,High,.45f),Material("Wall white",new Color(.86f,.85f,.84f)));else Part(door?"Wall1_02":kind=="win"?"Wall1_03":"Wall1_01");if(kind=="win")Part("Window2_01");
        if(trim)Box("Roof trim",root,new Vector3(0,High+.16f,0),new Vector3(width+.02f,.42f,.66f),trimMat);
        void Solid(float cx,float w){var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(cx,High/2,0);c.size=new Vector3(w,High,.5f);}
        var volume=new Bounds(new Vector3(0,High/2,0),new Vector3(half?8:16,High+.4f,.7f));
        if(!door){Solid(0,width);Occlude(root,volume,root.GetComponentsInChildren<Renderer>(),Low(root,cutMat,(new Vector3(0,.4f,0),new Vector3(width,.8f,.34f))));return root;}
        foreach(int s in new[]{-1,1})Solid(s*2.65f,2.2f);
        var frame=Part("DoorFrame_02");frame.name="Door frame";var leaf=frame.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Door1_"));var handle=frame.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("DoorHandle"));if(!handle.IsChildOf(leaf))handle.SetParent(leaf,true);
        Occlude(root,volume,root.GetComponentsInChildren<Renderer>(),Low(root,cutMat,(new Vector3(-2.65f,.4f,0),new Vector3(2.2f,.8f,.34f)),(new Vector3(2.65f,.4f,0),new Vector3(2.2f,.8f,.34f))));
        bool shut=kind=="door shut";if(shut){var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(0,3.4f,0);c.size=new Vector3(3.2f,6.8f,.4f);}
        leaf.localRotation=Quaternion.Euler(0,shut?0:165,0);doors.Add(new Door{root=root,leaf=leaf,shut=shut});return root;
    }
    static void Buildings()
    {
        trimMat=Material("Stores trim",new Color(.93f,.64f,.12f));cutMat=Material("Cut wall",new Color(.62f,.61f,.62f));
        // Box stores: seven modules wide, four and a half deep, measured from the north wall.
        for(int i=0;i<7;i++){float x=9.75f+i*7.5f;Wall(i==1||i==5?"door":"solid",x,57.5f,true,true);Wall("solid",x,91.25f,true,true);}
        for(int i=0;i<4;i++){float z=87.5f-i*7.5f;Wall("solid",6,z,false,true);Wall(i==1?"door":"solid",58.5f,z,false,true);}Wall("half",6,59.375f,false,true);Wall("half",58.5f,59.375f,false,true);
        // Dispatch: two by two, one door and one window on the south side, the east door locked.
        Wall("door",84.75f,70.5f,true,false);Wall("win",92.25f,70.5f,true,false);Wall("solid",84.75f,85.5f,true,false);Wall("solid",92.25f,85.5f,true,false);Wall("solid",81,74.25f,false,false);Wall("solid",81,81.75f,false,false);Wall("door shut",96,74.25f,false,false);Wall("win",96,81.75f,false,false);
        foreach(var (r,trim) in new[]{(StoresRect,true),(DispatchRect,false)})foreach(float x in new[]{r.xMin,r.xMax})foreach(float z in new[]{r.yMin,r.yMax}){var root=Group("Corner post",walls);root.position=new Vector3(x,0,z);var post=Box("Post",root,new Vector3(0,High/2+.01f,0),new Vector3(.62f,High+.04f,.62f),Material("Wall white",new Color(.86f,.85f,.84f)),true);var cap=Box("Post cap",root,new Vector3(0,High+.16f,0),new Vector3(.68f,.43f,.68f),trim?trimMat:Material("Wall white",new Color(.86f,.85f,.84f)));Occlude(root,new Bounds(new Vector3(0,High/2,0),new Vector3(8,High,8)),new[]{post.GetComponent<Renderer>(),cap.GetComponent<Renderer>()},Low(root,cutMat,(new Vector3(0,.4f,0),new Vector3(.55f,.8f,.55f))));}
        Sign("STORES","triangle",32.25f,57.5f,180,7.4f,7.7f);Sign("DISPATCH","",92.25f,70.5f,180,5.6f,7.9f);
    }
    // Belongs to the wall behind it, so it disappears with that wall.
    static void Sign(string text,string mark,float x,float z,float yaw,float width,float height)
    {
        var wall=walls.Cast<Transform>().First(t=>t.name.StartsWith("Wall")&&Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(x,z))<.1f);var n=Quaternion.Euler(0,yaw,0)*Vector3.forward;var s=Group("Sign / "+text,wall);var turn=Quaternion.Euler(0,yaw+180,0);s.SetPositionAndRotation(new Vector3(x,height,z)+n*.36f,turn);
        bool dark=mark=="";Box("Board",s,Vector3.zero,new Vector3(width,1.5f,.14f),Material(dark?"Sign dark":"Sign board",dark?new Color(.07f,.1f,.14f):new Color(.86f,.84f,.79f)));Words(text,s,s.position+n*.09f+turn*Vector3.right*(dark?0:.7f),turn,new Vector2(width,1.4f),8.6f,dark?new Color(.93f,.95f,.97f):new Color(.13f,.13f,.14f));if(!dark)Mark(mark,s,s.position+n*.1f+turn*Vector3.left*(width/2-1.1f),turn,1.05f);
        var e=occluders.Single(o=>o.space==wall);var more=s.GetComponentsInChildren<Renderer>();foreach(var r in more)r.gameObject.isStatic=false;e.shell=e.shell.Concat(more).ToArray();
    }
    // Free-standing yard sign on two posts, facing the street and the high camera.
    static void YardSign(string text,string mark,float x,float z)
    {
        var s=Group("Yard sign / "+text,solid);s.position=new Vector3(x,0,z);var post=Material("Gate post",new Color(.23f,.25f,.29f));foreach(int k in new[]{-1,1})Box("Sign post",s,new Vector3(k*3.6f,2,0),new Vector3(.22f,4,.22f),post,true);
        Box("Board",s,new Vector3(0,3.9f,0),new Vector3(8.4f,1.7f,.18f),Material("Sign board",new Color(.86f,.84f,.79f)));foreach(int side in new[]{-1,1}){var turn=Quaternion.Euler(0,side<0?0:180,0);var at=s.position+new Vector3(0,3.9f,side*.12f);Words(text,s,at+turn*Vector3.right*.9f,turn,new Vector2(6,1.6f),9,new Color(.13f,.13f,.14f));Mark(mark,s,at+turn*Vector3.left*3.1f,turn,1.15f);}
    }

    // ---- Containers
    static readonly Dictionary<string,Color> paints=new Dictionary<string,Color>{{"blue",new Color(.17f,.30f,.45f)},{"green",new Color(.29f,.35f,.18f)},{"red",new Color(.52f,.17f,.14f)},{"yellow",new Color(.86f,.58f,.16f)},{"white",new Color(.62f,.62f,.60f)}};
    static Material[] Paint(string paint,bool open=false)=>new[]{Material("Container "+paint+(open?" open":""),paints[paint],false,open),AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat")};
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
    static Vector3 Hinge(int i){var h=new[]{new Vector3(-2.44f,0,-7.1f),new Vector3(2.69f,0,-7.1f),new Vector3(-2.69f,0,7.1f),new Vector3(2.44f,0,7.1f)}[i];return h;}
    static readonly List<Renderer> passageShell=new List<Renderer>();
    static void Stacks()
    {
        // Middle row first: three empty containers open at both ends.
        string[] colours={"red","yellow","blue"};passageShell.Clear();
        for(int i=0;i<3;i++){
            var root=Group("Hollow passage "+(i+1),solid);root.SetPositionAndRotation(new Vector3(60.7f+i*CL,0,14.2f),Quaternion.Euler(0,90,0));var shell=Group("Shell",root);MeshObject("Open shell",shell,SharedMesh("LarynxContainerShell"),Paint(colours[i],true));
            foreach(int side in new[]{-1,1}){var c=root.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(side*(CW/2-.12f),CH/2,0);c.size=new Vector3(.24f,CH,CL);}var top=root.gameObject.AddComponent<BoxCollider>();top.center=new Vector3(0,CH-.12f,0);top.size=new Vector3(CW,.24f,CL);
            var floor=SharedMaterial("Container floor");Box("Floor boards",root,new Vector3(0,.04f,0),new Vector3(CW-.5f,.05f,CL-.1f),floor);
            // Doors stay folded back against the outside at the two ends of the passage.
            foreach(int leaf in i==0?new[]{0,1}:i==2?new[]{2,3}:Array.Empty<int>()){var hinge=Group("Door hinge",shell);hinge.localPosition=Hinge(leaf);var d=MeshObject("Door leaf",hinge,SharedMesh("LarynxContainerDoor"+leaf),Paint(colours[i],true));hinge.localRotation=Quaternion.Euler(0,(leaf%2==0?1:-1)*(leaf<2?1:-1)*(i==0?150:92),0);d.isStatic=false;}
            var volume=new Bounds(Vector3.up*CH/2,new Vector3(CW,CH,CL));Occlude(root,volume,shell.GetComponentsInChildren<Renderer>().Where(r=>r.name!="Door leaf"),Outline(root,volume,Paint(colours[i])[0],floor));}
        string[] north={"red","yellow","red"},south={"green","red","green"};
        for(int i=0;i<3;i++){Container("stack north "+(i+1),north[i],60.7f+i*CL,21.1f,90);Container("stack south "+(i+1),south[i],60.7f+i*CL,7.3f,90,i==1?"blue":null);}
        // The slots between the rows are blocked, so the passage is the only way through.
        foreach(float x in new[]{53.9f,96.3f})foreach(float z in new[]{10.75f,17.65f})Box("Slot between rows",solid,new Vector3(x,2.2f,z),new Vector3(.5f,4.4f,1.4f),Material("Passage panel",new Color(.27f,.29f,.32f)),true);
        Container("water yard north-west","blue",8.2f,36,90);Container("water yard north-east","blue",44.2f,36,90);Container("water yard south","blue",32.8f,4.2f,90);
        Container("between stores and dispatch / yellow","yellow",70,78,0);Container("between stores and dispatch / red","red",70,63.4f,0);
        Container("exit yard west","blue",106.6f,89.6f,90);Container("exit yard stacked","green",121.2f,89.6f,90,"red");Container("exit yard label","yellow",112.4f,62.6f,90);
        foreach(float x in new[]{PassWest.x+1.6f,PassEast.x-1.4f})Lamp("Passage lamp",new Vector3(x,4.3f,14.2f),new Color(1,.78f,.46f),x>90?0:9,13).name=x>90?"Passage east light / on after the lockdown":"Passage west light";
        Box("Passage lamp bar",solid,new Vector3(96.4f,5.65f,14.2f),new Vector3(.3f,.25f,3),Material("Lamp warm",new Color(1,.83f,.5f),true));
    }

    // ---- The outbound row
    sealed class Outgoing{public Transform root;public Transform[] leaves=new Transform[2];public GameObject cargo;}
    static readonly Outgoing[] outs=new Outgoing[5];static readonly (string shape,string load,bool vent,string paint)[] Specs={("triangle","0 KG",true,"red"),("square","18,400 KG",true,"blue"),("square","0 KG",true,"green"),("square","0 KG",false,"white"),("square","0 KG",true,"red")};
    static void Vent(Transform root,Vector3 local,bool outside)
    {
        // The LARYNX holding-unit vent, with its cover still in place.
        var vent=Group("Roof vent",root);vent.localPosition=local;vent.localScale=Vector3.one*(outside?1.15f:.8f);var dark=SharedMaterial("Scratch dark");Box("Vent opening",vent,Vector3.zero,new Vector3(1.3f,.05f,1.3f),outside?SharedMaterial("Outline fill"):SharedMaterial("Vent sky"));
        foreach(int s in new[]{-1,1}){Box("Frame",vent,new Vector3(s*.7f,outside?.06f:-.05f,0),new Vector3(.12f,.16f,1.5f),dark);Box("Frame",vent,new Vector3(0,outside?.06f:-.05f,s*.7f),new Vector3(1.5f,.16f,.12f),dark);}
        for(int i=-2;i<=2;i++)Box("Cover slat",vent,new Vector3(i*.24f,outside?.1f:-.07f,0),new Vector3(.13f,.05f,1.3f),SharedMaterial("Vent grille"));foreach(var t in vent.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
    }
    static void Outbound()
    {
        var plate=SharedMaterial("Marking plate");var ink=new Color(.08f,.08f,.09f);
        for(int i=0;i<5;i++){
            var o=outs[i]=new Outgoing();var spec=Specs[i];var root=o.root=Group("OUT "+(i+1),solid);root.SetPositionAndRotation(new Vector3(OutX,0,OutZ[i]),Quaternion.Euler(0,90,0));var paint=Paint(spec.paint,true);
            var shell=Group("Shell",root);MeshObject("Shell",shell,SharedMesh("LarynxContainerShell"),paint);for(int d=2;d<4;d++)MeshObject("Closed rear door",shell,SharedMesh("LarynxContainerDoor"+d),paint).transform.localPosition=Hinge(d);
            for(int d=0;d<2;d++){var hinge=Group("Door "+d,shell);hinge.localPosition=Hinge(d);MeshObject("Door leaf",hinge,SharedMesh("LarynxContainerDoor"+d),paint);o.leaves[d]=hinge;}
            var pale=SharedMaterial("Interior lining");foreach(int side in new[]{-1,1})Box("Side lining",shell,new Vector3(side*(CW/2-.34f),CH/2,0),new Vector3(.06f,CH-.5f,CL-.7f),pale);Box("Ceiling lining",shell,new Vector3(0,CH-.42f,0),new Vector3(CW-.6f,.06f,CL-.7f),pale);Box("End lining",shell,new Vector3(0,CH/2,CL/2-.78f),new Vector3(CW-.6f,CH-.5f,.06f),SharedMaterial("End lining"));Box("Floor boards",shell,new Vector3(0,.04f,0),new Vector3(CW-.5f,.05f,CL-.3f),SharedMaterial("Container floor"));
            if(i==4){var up=MeshObject("Container on top",shell,SharedMesh("LarynxContainerClosed"),Paint("yellow"));up.transform.localPosition=Vector3.up*CH;}
            // Header over the doors: mark, number, load and vent, facing the yard.
            Quaternion west=root.rotation;Vector3 W(float x,float y,float z)=>root.TransformPoint(new Vector3(x,y,z));float face=-CL/2-.34f;
            Box("Door plate",shell,new Vector3(0,CH+.75f,face),new Vector3(5.5f,2.3f,.12f),plate);Mark(spec.shape,shell,W(-1.95f,CH+1.2f,face-.08f),west,1.05f);Words("OUT "+(i+1),shell,W(.55f,CH+1.22f,face-.08f),west,new Vector2(3.6f,1),9.6f,ink);Words("LOAD: "+spec.load,shell,W(0,CH+.42f,face-.08f),west,new Vector2(5.3f,.6f),5.2f,ink);Words("ROOF VENT: "+(spec.vent?"YES":"NO"),shell,W(0,CH-.1f,face-.08f),west,new Vector2(5.3f,.6f),5.2f,ink);
            // Both sides, and the roof for the high camera.
            foreach(int s in new[]{-1,1}){var turn=west*Quaternion.Euler(0,s>0?270:90,0);var at=W(s*(CW/2+.1f),3.2f,-4.4f);Box("Side plate",shell,new Vector3(s*(CW/2+.07f),3.2f,-4.4f),new Vector3(.06f,1.5f,4.4f),plate);Mark(spec.shape,shell,at+turn*new Vector3(-1.45f,0,-.02f),turn,1);Words("OUT "+(i+1),shell,at+turn*new Vector3(.6f,0,-.02f),turn,new Vector2(3,1.2f),8.4f,ink);}
            var flat=Quaternion.Euler(90,90,0);float roof=(i==4?2:1)*CH+.09f;Box("Roof plate",shell,new Vector3(0,roof-.03f,-3.7f),new Vector3(4.9f,.05f,5.2f),plate);Mark(spec.shape,shell,W(0,roof+.02f,-2.4f),flat,2.1f);Words("OUT "+(i+1),shell,W(0,roof+.02f,-4.9f),flat,new Vector2(4.8f,2),15.5f,ink);
            if(spec.vent&&i<4)Vent(shell,new Vector3(1.25f,CH+.1f,.9f),true);
            // Ordinary cargo behind the wrong doors; bunks in OUT 3.
            var cargo=Group(i==2?"Clean holding unit":"Ordinary cargo",root);o.cargo=cargo.gameObject;
            void In(string prefab,float x,float z,float scale,float yaw=0){var g=Prop(prefab,cargo,root.TransformPoint(new Vector3(x,.07f,z)),90+yaw,scale,false);}
            if(i==0)for(int k=0;k<3;k++){In("Military/SM_Prop_Crate_Stack_01",-1.3f,-5.2f+k*2.8f,1.45f,k*6);In("SM_Prop_PalletStack_01",1.25f,-5+k*2.8f,1.15f,k*9);}
            if(i==1)for(int k=0;k<3;k++){In("Military/SM_Prop_Barrel_Stack_01",-1.3f,-5.2f+k*2.6f,1.6f);In("Military/SM_Prop_Barrel_Stack_01",1.3f,-5.2f+k*2.6f,1.6f);}
            if(i==3)for(int k=0;k<3;k++){In("SM_Prop_Pallet_Loaded_02",-1.3f,-5.2f+k*2.7f,1.6f);In("Military/SM_Prop_Crate_Cube_01",1.4f,-5.1f+k*2.7f,1.9f,k*11);}
            if(i==4)for(int k=0;k<3;k++){In("Military/SM_Prop_Crate_Stack_Cover_01",-1.25f,-5.1f+k*2.9f,1.5f);In("SM_Prop_Pallet_Loaded_01",1.3f,-5.1f+k*2.8f,1.6f);}
            if(i==2){foreach(var (x,z) in new[]{(-1.5f,.6f),(-1.5f,4.6f),(1.5f,3.6f)})Fit("SM_Prop_BunkBed_01",cargo,root.TransformPoint(new Vector3(x,.07f,z)),new Vector3(1.75f,3,3.5f),90,false).name="Bunk bed / two made beds";
                foreach(float z in new[]{-3.2f,3.2f})Box("Ceiling lamp",cargo,new Vector3(0,CH-.5f,z),new Vector3(1.1f,.08f,.5f),SharedMaterial("Lamp glow"));Vent(cargo,new Vector3(1.25f,CH-.47f,.9f),false);foreach(float z in new[]{-2.6f,3.4f}){var l=Lamp("Unit light",root.TransformPoint(new Vector3(0,4.3f,z)),new Color(.84f,.92f,1),15,10);l.transform.SetParent(cargo,true);}}
            var volume=new Bounds(Vector3.up*(i==4?CH:CH/2),new Vector3(CW,CH*(i==4?2:1),CL));var box=root.gameObject.AddComponent<BoxCollider>();box.center=volume.center;box.size=volume.size;foreach(var t in shell.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
            Occlude(root,volume,shell.GetComponentsInChildren<Renderer>().Where(r=>!r.transform.IsChildOf(o.leaves[0])&&!r.transform.IsChildOf(o.leaves[1])),Outline(root,volume,paint[0],null));cargo.gameObject.SetActive(false);
        }
        Box("Container row line",dressing,new Vector3(125.6f,.02f,20.2f),new Vector3(.24f,.03f,34),Material("Road edge",new Color(.72f,.70f,.66f)));
    }

    // ---- The four D-17 labels
    static readonly (string to,string holds,string clue)[] Labelled={("EAST CAMP","WATER","LOAD INTO: SQUARE MARK"),("RIVER POST","RATIONS","KEEP TOP CLEAR. DO NOT STACK"),("NORTH DEPOT","BEDS","LOGGED AS: 0 KG"),("SOUTH POST","AIR VENTS","FITTED WITH A ROOF VENT")};
    static void Labels()
    {
        string[] pallets={"SM_Prop_Pallet_Loaded_02","SM_Prop_Pallet_Loaded_01","SM_Prop_Pallet_Loaded_01","SM_Prop_Pallet_Loaded_02"};var board=Material("Label card",new Color(.93f,.90f,.83f));var ink=new Color(.12f,.11f,.11f);
        for(int i=0;i<4;i++){var at=LabelAt[i]+new Vector3(3.5f,0,.5f);P(pallets[i],at.x,at.z,0,2);var s=Group("D-17 label / "+Labelled[i].to,dressing);s.SetPositionAndRotation(at+new Vector3(-1.85f,0,0),Quaternion.Euler(0,90,0));
            var post=Material("Gate post",new Color(.23f,.25f,.29f));foreach(int k in new[]{-1,1})Box("Card stand",s,new Vector3(k*1.35f,1.5f,.06f),new Vector3(.1f,3,.1f),post);Box("Card",s,new Vector3(0,2.45f,0),new Vector3(3.1f,1.75f,.06f),board);
            Words("D-17",s,s.TransformPoint(new Vector3(0,2.87f,-.05f)),s.rotation,new Vector2(3,.8f),8.4f,new Color(.66f,.12f,.1f));Words(Labelled[i].to,s,s.TransformPoint(new Vector3(0,2.08f,-.05f)),s.rotation,new Vector2(3,.7f),5.4f,ink);foreach(var t in s.GetComponentsInChildren<Transform>())t.gameObject.isStatic=true;}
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
    static void Barrels(string kind,float x,float z,int nx,int nz){float step=kind=="white"?1.62f:1.6f;for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)P(kind=="white"?"SM_Prop_Barrel_01":"Military/SM_Prop_Barrel_02",x+(i-(nx-1)/2f)*step,z+(j-(nz-1)/2f)*step,kind=="white"?0:dice.Next(4)*90,kind=="white"?2.6f:2.25f);}
    static void Crates(float x,float z,float yaw=0,string kind="Military/SM_Prop_Crate_Stack_01")=>P(kind,x,z,yaw,1.75f);
    static GameObject Stock(GameObject shelf,float scale,int seed)
    {
        // Files and boxes standing in an open shelf, as one mesh.
        var random=new System.Random(seed);float N(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());var b=Bounds(shelf);bool along=b.size.x>b.size.z;float width=along?b.size.x:b.size.z,depth=along?b.size.z:b.size.x;float cw=(width-.1f*scale)/4,ch=(b.size.y-.06f*scale)/4;
        var v=new List<Vector3>();var t=Enumerable.Range(0,3).Select(_=>new List<int>()).ToArray();for(int r=0;r<4;r++)for(int c=0;c<4;c++){if(random.NextDouble()<.2)continue;float x=-width/2+.05f*scale+(c+.5f)*cw,y=.05f*scale+r*ch,h=ch*N(.5f,.8f);Cube(v,t[random.Next(3)],new Vector3(x,y+h/2,0),new Vector3(cw*N(.6f,.8f),h,depth*.82f));}
        var g=MeshObject("Stock on "+shelf.name,dressing,SaveMesh("SinusStock"+seed,v,t),Material("Stock card",new Color(.62f,.47f,.32f)),Material("Stock pale",new Color(.72f,.68f,.6f)),Material("Stock dark",new Color(.2f,.22f,.25f)));g.transform.SetPositionAndRotation(new Vector3(b.center.x,b.min.y,b.center.z),Quaternion.Euler(0,along?0:90,0));return g;
    }
    static GameObject keyDesk,secondCrate;static Vector3 keyPlace,secondPlace;
    static void Furnish()
    {
        // Water yard
        Barrels("red",11,28.6f,2,4);Barrels("white",24.6f,34.2f,4,2);Barrels("white",36.2f,30,5,2);Barrels("white",11.4f,10.6f,5,2);Barrels("red",37.4f,10.6f,3,2);
        foreach(var (x,z) in new[]{(5.4f,20.6f),(20.6f,7.8f),(30.4f,17),(43.6f,17.4f)})P("Military/SM_Prop_Barrel_Stack_01",x,z,0,2);P("SM_Prop_PalletStack_01",47.6f,7.2f,90,1.8f);Crates(48.6f,3.4f,0,"Military/SM_Prop_Crate_Stack_Cover_01");YardSign("WATER","circle",26.4f,40.7f);
        // Street and weighbridge
        P("Military/SM_Veh_Truck_01",16.4f,50.4f,90,1.6f);P("SM_Prop_Pallet_Loaded_01",29.8f,50.8f,0,2);Crates(38,43.4f);Crates(52,51);Crates(65.8f,43.4f);Crates(88,51);
        P("Military/SM_Veh_Truck_01",76.4f,33.4f,90,1.6f);P("SM_Prop_Pallet_Loaded_01",91.8f,36.6f,0,2);Crates(60,36.4f);P("Military/SM_Prop_Barrel_Stack_01",64.6f,36.4f,0,2);Crates(60.4f,29.8f);Crates(91.6f,30.2f);Box("Weighbridge plate",dressing,new Vector3(77,.02f,33.4f),new Vector3(15,.04f,6.4f),Material("Weighbridge steel",new Color(.27f,.28f,.3f)));
        // Between stores and dispatch
        P("Military/SM_Prop_Barrel_Stack_01",64.2f,87.4f,0,2);Crates(78,90);P("Military/SM_Prop_WireSpool_01",79,64.4f,0,1.9f);P("SM_Prop_Pallet_Loaded_01",89.6f,63.6f,0,2);Crates(94.4f,92.4f);
        // Box stores: two blocks of three shelves in three rows, and a run along the north wall.
        int seed=0;foreach(float z in new[]{67f,74.9f,82.8f})foreach(float x0 in new[]{12.4f,31.2f})for(int i=0;i<3;i++){var s=P("Shelf2_C2",x0+i*3.86f,z,0,2.55f);Stock(s,2.55f,seed++%7);}
        for(int i=0;i<7;i++){var s=P("Shelf2_C3",14.4f+i*3.8f,90.4f,180,2.5f);Stock(s,2.5f,7+i%4);}
        foreach(var (x,z,h) in new[]{(8,84,3),(7.8f,74,2),(8,66.6f,3),(9.2f,65.6f,1),(25.4f,77.8f,2),(26.6f,78.2f,1),(26.4f,60.2f,2),(55.6f,89.6f,3),(54,90,2),(47.6f,88.8f,2),(56.8f,75,3),(56.6f,65,3),(55,63.8f,2),(49.8f,65.4f,2),(47.8f,72.6f,1),(38,60,2),(46.6f,84.6f,2)})Boxes(x,z,h,dice.Next(40));
        // Roof beams across the stores, gone while the player is inside.
        var beams=Group("Roof beams",world);beams.position=new Vector3(32.25f,0,74.4f);for(int i=1;i<7;i++)Box("Beam",beams,new Vector3(-26.25f+i*7.5f,High+.15f,0),new Vector3(.32f,.34f,33.4f),Material("Beam steel",new Color(.33f,.34f,.38f)));Occlude(beams,new Bounds(Vector3.up*4.8f,new Vector3(52,9.8f,33.4f)),beams.GetComponentsInChildren<Renderer>(),null);
        // Dispatch
        keyDesk=P("Desk1",88.6f,83.7f,180,2.3f);var b=Bounds(keyDesk);keyPlace=new Vector3(88.3f,b.max.y,b.min.z+.45f);On("TV_02",keyDesk,new Vector2(.5f,.35f),180,1.6f);On("LetterTray_01",keyDesk,new Vector2(-1.3f,.2f),0,1.8f);P("Plant_07",94.2f,72.4f,0,1.7f);P("Cabinet1_C1",82,79.4f,90);P("Storage3_C1",93.6f,84.6f,180);P("SideTable3_C1",94.4f,78.6f,270);P("Sofa2_C2",82.4f,74.6f,90);
        var hook=Group("Container key",dressing);hook.position=keyPlace;var key=Prop("SM_Prop_Key_02",hook,keyPlace,40,4.2f,false);key.name="Key";foreach(var t in hook.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
        // Outbound yard
        Crates(104,34);P("SM_Prop_PalletStack_01",121,37.2f,0,1.7f);Crates(120.4f,31.6f,0,"Military/SM_Prop_Crate_Stack_02");Boxes(105,25.6f,2);P("SM_Prop_Pallet_Loaded_01",121.6f,17.6f,0,2);Crates(121.2f,10.4f);Crates(103.4f,6.6f);P("SM_Prop_Pallet_Loaded_02",111.8f,7.4f,0,2);P("Military/SM_Prop_Crate_Stack_Cover_02",110.6f,35.4f,10,1.8f);YardSign("OUTBOUND","square",110,40.7f);
        // Exit yard
        P("Military/SM_Veh_Truck_01",124.4f,50.8f,270,1.6f);P("Military/SM_Veh_Truck_01",127.4f,45,270,1.6f);Crates(138.4f,44);
        Crates(105.4f,57.2f);P("Military/SM_Prop_Barrel_Stack_01",101,74.4f,0,2);Crates(106,75.8f);Crates(111,75.8f,0,"Military/SM_Prop_Crate_Stack_02");P("Military/SM_Prop_Crate_Stack_Cover_03",119,76.4f,20,1.8f);Crates(126,80.6f);Crates(127.4f,75.2f);P("SM_Prop_Pallet_Loaded_02",135.6f,70,0,2);Crates(139.6f,62.6f);P("Military/SM_Bld_GuardTower_01",144.6f,58.2f,0,1.6f);
        // The tent with the second manifest, open to the south.
        var tent=Fit("Military/SM_Bld_Tent_Open_01",solid,new Vector3(137,0,87.4f),new Vector3(12.4f,6.6f,16),0,false);tent.name="Records tent";var tb=Bounds(tent);var volume=Group("Tent volume",solid);volume.position=new Vector3(tb.center.x,0,tb.center.z);foreach(int s in new[]{-1,1}){var c=volume.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(s*(tb.extents.x-.5f),2,0);c.size=new Vector3(1,4,tb.size.z-.4f);}var back=volume.gameObject.AddComponent<BoxCollider>();back.center=new Vector3(0,2,tb.extents.z-.4f);back.size=new Vector3(tb.size.x,4,.7f);
        Occlude(volume,new Bounds(Vector3.up*tb.size.y/2,tb.size),tent.GetComponentsInChildren<Renderer>(),Low(volume,Material("Cut tent",new Color(.55f,.44f,.31f)),(new Vector3(-tb.extents.x+.4f,.35f,0),new Vector3(.4f,.7f,tb.size.z)),(new Vector3(tb.extents.x-.4f,.35f,0),new Vector3(.4f,.7f,tb.size.z)),(new Vector3(0,.35f,tb.extents.z-.3f),new Vector3(tb.size.x,.7f,.4f))));
        secondCrate=P("Military/SM_Prop_Crate_Cube_02",137,88.6f,8,1.15f);b=Bounds(secondCrate);secondPlace=new Vector3(b.center.x,b.max.y+.02f,b.center.z-.1f);Crates(133.6f,92.4f,0,"Military/SM_Prop_Crate_Stack_02");Boxes(140.6f,91.8f,3);Boxes(140.8f,89.6f,2);Lamp("Tent lamp",new Vector3(137,5,87),new Color(1,.8f,.52f),16,13);
        // Flood lamps
        poles.Clear();foreach(var (x,z) in new[]{(2.4f,41.2f),(50.6f,41.2f),(96.4f,41.2f),(62.4f,55.4f),(96.4f,55.2f),(147.6f,55.4f),(147.8f,40.9f),(2.2f,2.2f),(52,2.4f),(100,2.2f),(147.8f,2.4f),(100.2f,94.2f),(78.6f,94)}){P("SM_Prop_Spotlight_01",x,z,z>50?180:0,1.65f);poles.Add(new Vector3(x,0,z));}
    }
    static readonly List<Vector3> poles=new List<Vector3>();
    static GameObject exitCar;
    static void Outside()
    {
        exitCar=P("Military/SM_Veh_SUV_01",-30.2f,8.4f,4,1.55f);exitCar.name="Ahmed's car";
        var parked=P("Military/SM_Veh_SUV_01",158.6f,76.4f,90,1.5f);foreach(var (n,x,z,yaw) in new[]{("Military/SM_Veh_SUV_01",96f,-17.4f,90f),("Military/SM_Veh_Car_Medium_01",20,-17.6f,90)})P(n,x,z,yaw,1.5f,false);
        // Rocks and scrub round the cut fence are real cover; the rest is scenery.
        P("SM_Env_Rock_02",-11.4f,22.4f,20,.85f);P("SM_Env_Rock_01",-13.8f,25.4f,120,1.1f);P("SM_Env_Bush_Large_03",-9.4f,33.6f,40,.6f);P("SM_Env_Rock_01",-16.6f,8.2f,200,1.2f);
        var spots=new List<Vector3>();for(int i=0;i<150;i++){var p=new Vector3(R(-95,250),-.1f,R(-85,190));bool road=p.z<-9&&p.z>-37||p.x>-37&&p.x<-23&&p.z<58&&p.z>-14||p.x>164&&p.x<180&&p.z<86||p.x>146&&p.x<180&&p.z>66&&p.z<86||p.x<4&&p.z>39&&p.z<57;if(road||p.x>-8&&p.x<157&&p.z>-7&&p.z<103||p.x>-37&&p.x<0&&p.z>1&&p.z<41||spots.Any(q=>Vector3.Distance(p,q)<11))continue;spots.Add(p);
            string n=Pick("SM_Env_Rock_01","SM_Env_Rock_02","SM_Env_Bush_Large_03","SM_Env_Bush_Large_03","SM_Env_Bush_Small_01","SM_Env_Bush_Small_01","SM_Env_Tree_Round_01","SM_Generic_TreeDead_01","Military/SM_Generic_Small_Rocks_01");P(n,p.x,p.z,dice.Next(360),n.Contains("Tree")?R(1.1f,1.7f):n.Contains("Large")?R(.6f,1):n.Contains("Rock_02")?R(.5f,.9f):R(1,1.8f),false).transform.position+=Vector3.down*.2f;}
    }
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(4.2f,0,31),new Vector3(0,0,-2.8f),90),(new Vector3(9,0,88.6f),new Vector3(0,0,-2.6f),90),(new Vector3(65.4f,0,27),new Vector3(0,0,2.8f),90),(new Vector3(147,0,37.6f),new Vector3(0,0,-2.8f),90),(new Vector3(75.8f,0,74),new Vector3(0,0,-2.8f),0),(new Vector3(104.6f,0,84),new Vector3(0,0,-2.8f),90)};
    static void Hiding()
    {
        for(int i=0;i<6;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var p=HidingPlaces[i].at;spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.Euler(0,HidingPlaces[i].yaw,0));crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);
            var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+HidingPlaces[i].step;}
    }

    // ---- Light: a low sun behind the camera, long shadows, floodlights just coming on.
    static Light Lamp(string name,Vector3 at,Color color,float intensity,float range,bool spot=false,float angle=110)
    {
        var l=Group(name,world).gameObject.AddComponent<Light>();l.transform.position=at;l.type=spot?LightType.Spot:LightType.Point;if(spot){l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=angle;l.innerSpotAngle=angle*.35f;}l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;
    }
    static readonly Color Warm=new Color(1,.80f,.52f);
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Low evening sun",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(31,48,0);sun.color=new Color(1,.83f,.66f);sun.intensity=1.75f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.8f;RenderSettings.sun=sun;
        foreach(var p in poles)Lamp("Flood lamp",p+new Vector3(p.x<5?4:p.x>145?-4:0,10.4f,p.z<5?4:p.z>90?-4:p.z>50?3:-3),Warm,170,25,true);
        foreach(var x in new[]{17f,33,49})Lamp("Stores lamp",new Vector3(x,7.6f,74.4f),new Color(1,.86f,.66f),30,21);Lamp("Dispatch lamp",new Vector3(88.5f,7.2f,79),new Color(.85f,.92f,1),30,15);Lamp("Cut fence lamp",new Vector3(-2,6,14.8f),Warm,10,14);Lamp("Outbound row light",new Vector3(119,11,20.2f),Warm,60,26);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.0036f;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Sinus sunset sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Sinus sunset sky.mat");}
        sky.SetColor("_Zenith",new Color(.36f,.31f,.46f));sky.SetColor("_Shade",new Color(.45f,.33f,.40f));sky.SetColor("_Lit",new Color(.86f,.56f,.45f));sky.SetColor("_Glow",new Color(1,.62f,.38f));sky.SetFloat("_Cover",.42f);sky.SetFloat("_Scale",.14f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.60f,.57f,.68f);RenderSettings.ambientEquatorColor=new Color(.50f,.46f,.50f);RenderSettings.ambientGroundColor=new Color(.24f,.21f,.21f);
        string path=Folder+"/Sinus grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Campaign grade");
        // The night grade cools and darkens; this level only wants its contrast.
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(new Color(1,.97f,.93f));c.postExposure.Override(.18f);c.saturation.Override(-12);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(0);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.gameObject.layer=0;volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;
        foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=RenderSettings.fogColor;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }

    // ---- Navigation: both gates are baked open; a shut gate carves its own opening.
    static void Bake()
    {
        Physics.SyncTransforms();var surface=environment.GetComponent<NavMeshSurface>();surface.RemoveData();surface.enabled=true;foreach(var s in environment.GetComponents<NavMeshSurface>().Where(s=>s!=surface))s.enabled=false;streetBlock.SetActive(false);exitBlock.SetActive(false);
        foreach(var t in solid.Cast<Transform>().Concat(walls.Cast<Transform>()).Where(t=>!t.name.StartsWith("Ground /"))){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.17f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Sinus NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/SinusNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var v=NavMesh.CalculateTriangulation().vertices;File.WriteAllText(Evidence+"/navigation.txt","vertices "+v.Length+" y "+v.Min(p=>p.y)+".."+v.Max(p=>p.y)+"\n");
        foreach(var (n,p) in LabelAt.Select((p,i)=>("label "+(i+1),p)).Concat(new[]{("key",KeyAt),("second",SecondAt),("car",Car),("passage",new Vector3(75,0,14.2f))}))File.AppendAllText(Evidence+"/navigation.txt",n+" "+Floor(p).ToString("F2")+"\n");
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
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(44,76,-66),new Vector3(78,0,40),false,0,56);RenderSettings.fog=false;Capture("after-map",new Vector3(66,180,42),new Vector3(66,0,42),true,66);RenderSettings.fog=fog;CaptureLook();
    }
    static void CaptureLook()
    {
        foreach(var (n,p,yaw) in new[]{("start",Start,0f),("water",LabelAt[0],0),("stores",LabelAt[1],0),("street",LabelAt[2],0),("dispatch",KeyAt,0),("exit-yard",LabelAt[3],0),("outbound",new Vector3(124.4f,0,20.2f),0),("passage",new Vector3(75,0,14.2f),0),("passage-east",new Vector3(95,0,14.2f),0),("tent",SecondAt,0),("car",Car,0),("street-gate",new Vector3(103,0,48),0)}){
            // Same angle as the tap-to-move camera, with the walls it would open taken away.
            var eye=p+new Vector3(-14,17,0);var hidden=new List<MissionOccluders.Entry>();foreach(var e in occluders.Count>0?occluders:All<MissionOccluders>().SelectMany(o=>o.entries).ToList()){if(e.space==null)continue;if(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f)){hidden.Add(e);foreach(var r in e.shell)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}}
            Capture("look-"+n,eye,p+Vector3.up*1.4f,false,0,56);foreach(var e in hidden){foreach(var r in e.shell)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}}
    }
}
