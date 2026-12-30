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

// The airfield: two rows of numbered containers, a runway, a tower and dry bush. X runs east and Z north, as in the brief.
public static partial class VeiledReconstruction
{
    const float Spacing=10.28f,CW=6.1f,CH=6.2f,CL=16;
    static float DoorX(int n)=>110+(n%10-6)*Spacing;static bool North(int n)=>n<20;
    static Vector3 DoorAt(int n)=>new Vector3(DoorX(n),0,North(n)?50.4f:31.6f);
    static readonly Vector3 Start=new Vector3(6,0,9),ListAt=new Vector3(48.8f,0,34.9f),BoardAt=new Vector3(149,0,36.1f),KeyBoxAt=new Vector3(33.6f,0,24),GeneratorAt=new Vector3(150.6f,0,26.6f),DeskAt=new Vector3(110,0,64),ScannerAt=new Vector3(163,0,70.4f),WireAt=new Vector3(30.2f,0,110),ExitAt=new Vector3(30,0,114),LaneEnd=new Vector3(160,0,39),FuelAt=new Vector3(141.4f,0,75),MastAt=new Vector3(152,0,110.6f),TowerLamp=new Vector3(20.5f,33.5f,61);
    static readonly Vector3[] ShelfAt=L(109,56,111,56,109,59.2f,111,59.2f,109,62.2f,111,62.2f),RadioAt=L(173,26.6f,147.4f,72.2f),CarAt=L(45,45.2f,39.4f,76,149.6f,49.2f,154.4f,59,36.6f,17,113,110.6f),AlarmAt=L(25.6f,55.6f,20,33,181,41.8f),FuseAt=L(138,80.6f,62,110),SweepPath=L(100,42,130,42,150,40,166,37,158,75,128,78,76,79);
    static readonly int[] Cooled={13,16,17,24},Stacked={12,13,17,21,24,25,28};
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(34,0,8.6f),new Vector3(0,0,-2.8f),0),(new Vector3(100,0,72.4f),new Vector3(0,0,2.8f),0),(new Vector3(149,0,20),new Vector3(0,0,-2.8f),0),(new Vector3(186,0,19),new Vector3(0,0,-2.8f),0),(new Vector3(168,0,74),new Vector3(0,0,2.8f),0)};
    static readonly (string,Vector3)[] Checks=new[]{("start",Start),("loading list",ListAt),("power board",BoardAt),("key box",KeyBoxAt),("generator",GeneratorAt),("archive door",new Vector3(110,0,50.4f)),("desk",DeskAt),("lane end",LaneEnd),("scanner",ScannerAt),("fence path, west",new Vector3(54,0,11)),("fence path, east",new Vector3(150,0,11)),("bush",new Vector3(172,0,22)),("behind the north row",new Vector3(120,0,71)),("runway",new Vector3(100,0,110.4f)),("under the wing",new Vector3(92,0,76)),("wire",WireAt)}.Concat(Enumerable.Range(11,9).Concat(Enumerable.Range(21,9)).Select(n=>("door "+n,DoorAt(n)))).ToArray();
    static float H(float x,float z)=>0;

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else if(command=="map")Begin("map",MapTest());else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();lamps.Clear();boxes.Clear();fans.Clear();taken.Clear();given.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/VeiledRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            foreach(var step in new Action[]{Ground,Fences,Containers,Archive,Buildings,Plane,Signs,Cables,Vehicles,Lamps,Props,TowerLight,Bush,Outside,Approach,Decals,Hiding,Flatten,Dust,Lighting,Bake,Populate,Shut,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/VeiledRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Veiled Surge environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>g.name).ToArray();crew.AddRange(all.Take(Posts.Length));Require(crew.Count==Posts.Length,Posts.Length+" guards, found "+crew.Count);
        foreach(var g in all.Except(crew))g.gameObject.SetActive(false);var home=crew[0].transform.parent;foreach(var g in crew)if(g.transform.parent!=home)g.transform.SetParent(home,true);var post=home;while(post.parent!=null)post=post.parent;
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||keep.Contains(r.name)||Enumerable.Range(1,5).Any(i=>r.name.Contains("BodyHide - 0"+i))||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
        // Three value boxes of the old objective. They would stand and glow outside the new fence.
        foreach(var old in All<CustomScore>())old.gameObject.SetActive(false);
    }

    // ---- Ground
    static void Ground()
    {
        var earth=Wet("Red earth",Grain("Earth grain",new Color(.355f,.250f,.172f),new Color(.515f,.385f,.270f),.55f,.85f,21),.05f);var tar=Wet("Dusty tarmac",Grain("Tarmac grain",new Color(.170f,.152f,.138f),new Color(.315f,.268f,.226f),.40f,.55f,22),.12f);var pad=Wet("Dusty concrete",Mottled("Concrete texture",new Color(.31f,.26f,.215f),new Color(.41f,.335f,.265f),4,3),.10f);
        {var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();foreach(var (a,b,c,d) in new[]{(-420f,-300f,-2f,620f),(208f,-300f,640f,620f),(-2,-300,208,0),(-2,0,208,124),(-2,124,208,620)})Quad(v,t,uv,a,b,c,d,b==0?0:-.02f,30);Shape("Earth",dressing,v,t,earth,uv);}
        Slab("Lane",45,33.4f,156,48.8f,.016f,22,tar);Slab("West road",-160,36,45,47,.012f,22,tar);Slab("Taxiway",151,48.8f,164.6f,84,.012f,22,tar);Slab("Runway",-220,84,300,108,.020f,24,tar);Slab("Warehouse apron",156,40,204,43.4f,.014f,44,pad);Slab("Tower pad",7,54,26,73,.014f,44,pad);Slab("Hangar floor",171,79,240,116,.024f,44,pad);
        {var v=new List<Vector3>();var t=new List<int>();for(float x=-200;x<160;x+=9)Quad(v,t,null,x,95.8f,x+5,96.2f,.034f,1);for(int i=0;i<7;i++)Quad(v,t,null,24,86.6f+i*2.9f,33.4f,88.1f+i*2.9f,.034f,1);foreach(float z in new[]{85.3f,106.6f})Quad(v,t,null,-220,z-.12f,172,z+.12f,.034f,1);Shape("Runway paint",dressing,v,t,Material("Runway white",new Color(.60f,.55f,.48f)));v=new List<Vector3>();t=new List<int>();foreach(float z in new[]{34.4f,47.8f})Quad(v,t,null,46,z-.09f,155,z+.09f,.030f,1);Shape("Lane paint",dressing,v,t,Material("Lane yellow",new Color(.55f,.39f,.15f)));}
        Hard("Ground / airfield",new Vector3(110,-.5f,62),new Vector3(232,1,130));
    }

    // ---- Fence one can see through, open to the runway
    static readonly List<(Vector3 a,Vector3 b)> fence=new List<(Vector3,Vector3)>();
    static List<Vector3> meshV=new List<Vector3>(),frameV=new List<Vector3>();static List<int> meshT=new List<int>(),frameT=new List<int>();static List<Vector2> meshU=new List<Vector2>();
    static void Beam(List<Vector3> fv,List<int> ft,Vector3 a,Vector3 b,float w){var d=(b-a).normalized;var s=Vector3.Cross(Mathf.Abs(d.y)>.95f?Vector3.forward:Vector3.up,d).normalized*w/2;var u=Vector3.Cross(d,s).normalized*w/2;var q=new[]{a-s-u,a-s+u,a+s+u,a+s-u,b-s-u,b-s+u,b+s+u,b+s-u};foreach(var f in new[]{new[]{4,5,1,0},new[]{3,2,6,7},new[]{1,5,6,2},new[]{0,3,7,4}}){int k=fv.Count;foreach(int i in f)fv.Add(q[i]);ft.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
    static void Link(float x0,float z0,float x1,float z1,bool collide=true)
    {
        var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);fence.Add((a,b));float len=(b-a).magnitude;int n=Mathf.Max(1,Mathf.RoundToInt(len/4.4f));int k=meshV.Count;foreach(var (p,h,u) in new[]{(a,.12f,0f),(a,3.7f,0),(b,3.7f,len),(b,.12f,len)}){meshV.Add(p+Vector3.up*h);meshU.Add(new Vector2(u,h)/1.3f);}meshT.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});foreach(float y in new[]{.14f,3.7f})Beam(frameV,frameT,a+Vector3.up*y,b+Vector3.up*y,.13f);foreach(float y in new[]{4.1f,4.45f})Beam(frameV,frameT,a+Vector3.up*y,b+Vector3.up*y,.045f);for(int i=0;i<=n;i++)Cube(frameV,frameT,Vector3.Lerp(a,b,i/(float)n)+Vector3.up*2.25f,new Vector3(.2f,4.5f,.2f));
        if(collide)Hard("Fence",(a+b)/2+Vector3.up*3,new Vector3(.5f,6,len+.4f),Quaternion.LookRotation(b-a).eulerAngles.y,walls);
    }
    static Material WireMesh(){var link=Folder+"/Chain link.png";{const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);for(int y=0;y<n;y++)for(int x=0;x<n;x++){float u=Mathf.Repeat((x+y)/32f,1),w=Mathf.Repeat((x-y)/32f+4,1);bool on=Mathf.Min(u,1-u)<.11f||Mathf.Min(w,1-w)<.11f;t.SetPixel(x,y,new Color(.72f,.68f,.62f,on?1:0));}t.Apply();File.WriteAllBytes(link,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(link);var i=(TextureImporter)AssetImporter.GetAtPath(link);i.wrapMode=TextureWrapMode.Repeat;i.alphaIsTransparency=true;i.mipMapsPreserveCoverage=true;i.alphaTestReferenceValue=.4f;i.SaveAndReimport();}var m=Material("Fence mesh",new Color(.40f,.36f,.32f),false,true);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(link));m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.4f);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;EditorUtility.SetDirty(m);return m;}
    static GameObject wirePanel;
    static void Fences()
    {
        fence.Clear();meshV=new List<Vector3>();frameV=new List<Vector3>();meshT=new List<int>();frameT=new List<int>();meshU=new List<Vector2>();var m=WireMesh();var steel=Material("Fence steel",new Color(.31f,.29f,.27f),false,true);
        Link(0,0,205,0);Link(0,0,0,35.4f);Link(0,47.6f,0,82);Link(205,0,205,79);Link(26,82,0,82,false);Hard("Fence",new Vector3(13,3,82),new Vector3(26,6,.5f),0,walls);
        // The wire in the north, before the trees.
        Link(12,111.6f,28.2f,111.6f);Link(32.2f,111.6f,50,111.6f);Link(12,111.6f,12,122);Link(50,111.6f,50,122);
        MeshObject("Fence panels",dressing,SaveMesh("VeiledFencePanels",meshV,new[]{meshT},meshU),m).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;MeshObject("Fence frame",dressing,SaveMesh("VeiledFenceFrame",frameV,new[]{frameT}),steel);
        meshV=new List<Vector3>();frameV=new List<Vector3>();meshT=new List<int>();frameT=new List<int>();meshU=new List<Vector2>();Link(28.2f,111.6f,32.2f,111.6f,false);var gate=Group("Wire to be cut",world);MeshObject("Panel",gate,SaveMesh("VeiledWirePanel",meshV,new[]{meshT},meshU),m);MeshObject("Frame",gate,SaveMesh("VeiledWireFrame",frameV,new[]{frameT}),Material("Wire marked",new Color(.62f,.30f,.12f),false,true));Stop(gate,new Vector3(30.2f,3,111.6f),new Vector3(4.2f,6,.5f));wirePanel=gate.gameObject;wirePanel.SetActive(false);taken[VeiledSite.Wire]=gate.gameObject;
        // West gate, and the ends of the world where there is no fence.
        void Leaf(float z0,float z1,float turn){var h=Group("Gate leaf",dressing);h.position=new Vector3(0,0,z0);h.rotation=Quaternion.LookRotation(new Vector3(0,0,z1-z0));h.rotation*=Quaternion.Euler(0,turn,0);float w=Mathf.Abs(z1-z0);foreach(float y in new[]{.3f,2f,3.8f})Box("Rail",h,new Vector3(0,y,w/2),new Vector3(.16f,.16f,w),Steel());for(int i=0;i<=6;i++)Box("Bar",h,new Vector3(0,2.05f,w*i/6),new Vector3(.12f,3.6f,.12f),Steel());}
        Leaf(35.6f,41.3f,-74);Leaf(47.4f,41.7f,74);foreach(float z in new[]{35.2f,47.8f})Box("Gate post",dressing,new Vector3(0,2.4f,z),new Vector3(.7f,4.8f,.7f),Concrete());Hard("Edge of the site / west gate",new Vector3(-7,3,41.5f),new Vector3(.5f,6,15),0,walls);foreach(float z in new[]{34.8f,48.2f})Hard("Edge of the site / west gate",new Vector3(-3.6f,3,z),new Vector3(7.4f,6,.5f),0,walls);
        for(float z=85.4f;z<109;z+=2.9f)P("SM_Prop_Barrier_01",2,z,90,1.6f,false);Hard("Edge of the site / runway",new Vector3(1.4f,3,102),new Vector3(1.6f,6,40),0,walls);Hard("Edge of the site / north",new Vector3(103,3,122),new Vector3(210,6,.6f),0,walls);Hard("Edge of the site / east",new Vector3(205,3,100),new Vector3(.6f,6,46),0,walls);
    }
    // Something that stops people until it is taken away. It is not part of the walkable map; it cuts itself out of it.
    static void Stop(Transform parent,Vector3 at,Vector3 size){var g=Group("Sight / stop",parent);g.position=at;g.gameObject.AddComponent<BoxCollider>().size=size;g.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;var o=g.gameObject.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.size=size;o.carving=true;o.carveOnlyStationary=false;}

    // ---- Containers: ribbed boxes with two leaves that really turn
    static Mesh bodyMesh,roomMesh,leafMesh;static readonly List<VeiledSite.Container> boxes=new List<VeiledSite.Container>();
    static Mesh BodyMesh(string name,float deep)
    {
        var v=new List<Vector3>();var paint=new List<int>();var dark=new List<int>();void Face(List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        const float w=CW/2,l=CL/2,rib=.14f;int n=26;float Z(int i)=>-l+.3f+(CL-.6f)*i/n;float In(int i)=>i%4==1||i%4==2?rib:0;
        for(int i=0;i<n;i++){float a=Z(i),b=Z(i+1),p=In(i),q=In(i+1);Face(paint,new Vector3(-w+p,.25f,a),new Vector3(-w+q,.25f,b),new Vector3(-w+q,CH-.2f,b),new Vector3(-w+p,CH-.2f,a));Face(paint,new Vector3(w-q,.25f,b),new Vector3(w-p,.25f,a),new Vector3(w-p,CH-.2f,a),new Vector3(w-q,CH-.2f,b));Face(paint,new Vector3(-w+.1f,CH-p*.8f,a),new Vector3(-w+.1f,CH-q*.8f,b),new Vector3(w-.1f,CH-q*.8f,b),new Vector3(w-.1f,CH-p*.8f,a));}
        int m=10;for(int i=0;i<m;i++){float a=-w+.2f+(CW-.4f)*i/m,b=-w+.2f+(CW-.4f)*(i+1)/m,p=i%2==0?0:rib,q=i%2==0?rib:0;Face(paint,new Vector3(b,.25f,l-q),new Vector3(a,.25f,l-p),new Vector3(a,CH-.2f,l-p),new Vector3(b,CH-.2f,l-q));}
        foreach(float x in new[]{-w+.17f,w-.17f})foreach(float z in new[]{-l+.17f,l-.17f})Cube(v,paint,new Vector3(x,CH/2,z),new Vector3(.34f,CH,.34f));foreach(float y in new[]{.14f,CH-.12f}){foreach(float x in new[]{-w+.12f,w-.12f})Cube(v,paint,new Vector3(x,y,0),new Vector3(.24f,.26f,CL));foreach(float z in new[]{-l+.12f,l-.12f})if(y>1||z>0)Cube(v,paint,new Vector3(0,y,z),new Vector3(CW,.26f,.24f));}
        // Inside, seen when the doors stand open.
        float r=w-.24f,f=-l+.2f,e=f+deep,h=CH-.3f;Face(dark,new Vector3(-r,.03f,e),new Vector3(-r,.03f,f),new Vector3(-r,h,f),new Vector3(-r,h,e));Face(dark,new Vector3(r,.03f,f),new Vector3(r,.03f,e),new Vector3(r,h,e),new Vector3(r,h,f));Face(dark,new Vector3(-r,.03f,e),new Vector3(-r,h,e),new Vector3(r,h,e),new Vector3(r,.03f,e));Face(dark,new Vector3(-r,h,f),new Vector3(r,h,f),new Vector3(r,h,e),new Vector3(-r,h,e));if(deep<5)Face(dark,new Vector3(-r,.05f,f),new Vector3(-r,.05f,e),new Vector3(r,.05f,e),new Vector3(r,.05f,f));
        return SaveMesh(name,v,new[]{paint,dark});
    }
    // One leaf, hinge at the origin, reaching to the right. It is turned over for the other side.
    static Mesh LeafMesh()
    {
        var v=new List<Vector3>();var paint=new List<int>();var steel=new List<int>();const float w=2.8f,h=5.5f;Cube(v,paint,new Vector3(w/2,.3f+h/2,0),new Vector3(w-.04f,h,.09f));for(int i=0;i<5;i++)Cube(v,paint,new Vector3(.32f+i*.54f,.3f+h/2,-.07f),new Vector3(.24f,h-.5f,.09f));foreach(float x in new[]{.75f,1.95f}){Cube(v,steel,new Vector3(x,.3f+h/2,-.17f),new Vector3(.10f,h-.1f,.10f));foreach(float y in new[]{.6f,5.5f})Cube(v,steel,new Vector3(x,y,-.17f),new Vector3(.3f,.22f,.16f));Cube(v,steel,new Vector3(x+.22f,2.1f,-.20f),new Vector3(.52f,.10f,.07f));}
        return SaveMesh("VeiledDoorLeaf",v,new[]{paint,steel});
    }
    static Material Paint(Color c){float grey=c.grayscale;c=Color.Lerp(new Color(grey,grey*.95f,grey*.88f),c,.72f);c.a=1;var m=Wet("Container "+ColorUtility.ToHtmlStringRGB(c),AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Paint texture.png"),.16f,c);m.SetFloat("_Cull",0);m.enableInstancing=true;return m;}
    static readonly Dictionary<int,Color> Paints=new Dictionary<int,Color>{{11,new Color(.86f,.47f,.14f)},{12,new Color(.27f,.33f,.40f)},{13,new Color(.86f,.47f,.14f)},{14,new Color(.52f,.61f,.65f)},{15,new Color(.60f,.18f,.13f)},{16,new Color(.36f,.36f,.36f)},{17,new Color(.20f,.33f,.47f)},{18,new Color(.88f,.52f,.13f)},{19,new Color(.25f,.42f,.56f)},{21,new Color(.21f,.25f,.31f)},{22,new Color(.24f,.30f,.37f)},{23,new Color(.62f,.20f,.15f)},{24,new Color(.20f,.25f,.32f)},{25,new Color(.58f,.18f,.13f)},{26,new Color(.33f,.41f,.24f)},{27,new Color(.55f,.63f,.67f)},{28,new Color(.85f,.48f,.13f)},{29,new Color(.55f,.19f,.15f)}};
    static readonly Dictionary<int,string> Cargo=new Dictionary<int,string>{{11,"tyres and engine oil."},{12,"tents, still packed."},{13,"boxes of medicine, kept cold."},{14,"rice, stacked to the roof."},{15,"spare parts for the plane."},{17,"meat for the kitchen, frozen."},{18,"empty shelves."},{19,"blankets."},{21,"rope and nets."},{22,"cooking gas."},{23,"uniforms in bags."},{24,"batteries, kept cold."},{25,"drinking water."},{26,"field beds."},{27,"paint and brushes."},{28,"runway lamps."},{29,"scrap metal."}};
    static Transform Box16;
    static void Containers()
    {
        Mottled("Paint texture",new Color(.70f,.64f,.58f),new Color(1,.98f,.95f),0,11);bodyMesh=BodyMesh("VeiledContainerBody",2.8f);roomMesh=BodyMesh("VeiledContainerRoom",CL-.5f);leafMesh=LeafMesh();var dark=Material("Container inside",new Color(.17f,.15f,.13f),false,true);var steel=Steel();var white=new Color(.90f,.88f,.82f);var luck=new System.Random(16);
        foreach(int n in Enumerable.Range(11,9).Concat(Enumerable.Range(21,9)))
        {
            bool room=n==VeiledSite.Right;var root=Group("Container "+n,room?world:solid);root.SetPositionAndRotation(new Vector3(DoorX(n),0,North(n)?60:22),Quaternion.Euler(0,North(n)?0:180,0));var c=Paints[n];var shell=new List<Renderer>();
            GameObject Body(float y,Color tone){var g=MeshObject("Body",root,room?roomMesh:bodyMesh,Paint(tone),room?Material("Archive lining",new Color(.40f,.35f,.28f),false,true):dark);g.transform.localPosition=Vector3.up*y;shell.Add(g.GetComponent<Renderer>());return g;}
            Transform Leaf(int side,float y,Color tone,bool words){var h=Group(side<0?"Left leaf":"Right leaf",root);h.localPosition=new Vector3(side*2.8f,y,-CL/2+.02f);var g=MeshObject("Leaf",h,leafMesh,Paint(tone),steel);g.isStatic=false;g.transform.localRotation=Quaternion.identity;if(side>0)g.transform.localScale=new Vector3(-1,1,1);shell.Add(g.GetComponent<Renderer>());if(words){var t=Words(n.ToString(),h,Vector3.zero,Quaternion.identity,new Vector2(2.6f,2),17,white);t.transform.localPosition=new Vector3(-side*1.4f,3.3f,-.27f);t.transform.localRotation=Quaternion.identity;shell.Add(t.GetComponent<Renderer>());}return h;}
            Body(0,c);var left=Leaf(-1,0,c,false);var right=Leaf(1,0,c,true);if(room)Box16=root;
            if(room){var t=Words("16",right,Vector3.zero,Quaternion.identity,new Vector2(2.6f,2),17,white);t.transform.localPosition=new Vector3(-1.4f,3.3f,.12f);t.transform.localRotation=Quaternion.Euler(0,180,0);shell.Add(t.GetComponent<Renderer>());}
            // Drawn only while the door stands open.
            Transform load=null;if(!room){load=Group("Cargo behind the door",root);load.localPosition=Vector3.zero;load.localRotation=Quaternion.identity;for(int k=0;k<7;k++){var b=Box("Cargo",load,new Vector3(-1.9f+k%3*1.9f,k<3?.95f:k<6?2.75f:4.4f,-CL/2+2.1f),new Vector3(1.75f,1.7f,1.5f),Material("Cargo "+(n+k)%4,new[]{new Color(.45f,.33f,.20f),new Color(.33f,.36f,.28f),new Color(.50f,.44f,.34f),new Color(.36f,.27f,.20f)}[(n+k)%4]));shell.Add(b.GetComponent<Renderer>());}load.gameObject.SetActive(false);}
            bool two=Stacked.Contains(n);if(two){var tone=new[]{new Color(.36f,.44f,.27f),new Color(.25f,.29f,.34f),new Color(.45f,.50f,.53f)}[n%3];Body(CH+.04f,tone);Leaf(-1,CH+.04f,tone,false);Leaf(1,CH+.04f,tone,false);}
            // On the roof and on the ground, so the number can be read from every side.
            float top=two?CH*2+.04f:CH;var roof=Words(n.ToString(),root,Vector3.zero,Quaternion.identity,new Vector2(5,3),22,white);roof.transform.SetPositionAndRotation(root.position+new Vector3(0,top+.05f,North(n)?-5.4f:5.4f),Quaternion.Euler(90,0,0));shell.Add(roof.GetComponent<Renderer>());
            var floor=Words(n.ToString(),dressing,new Vector3(DoorX(n)+(North(n)?0:0),.05f,North(n)?47.2f:34.9f),Quaternion.Euler(90,0,0),new Vector2(5,2.4f),14,new Color(.80f,.74f,.62f));floor.name="Number on the ground "+n;
            var volume=new Bounds(Vector3.up*(top/2),new Vector3(CW,top,CL));if(!room){var box=root.gameObject.AddComponent<BoxCollider>();box.center=volume.center;box.size=volume.size;}Occlude(root,volume,shell,null);
            boxes.Add(new VeiledSite.Container{number=n,left=left,right=right,cargo=Cargo.TryGetValue(n,out var said)?said:"",load=load==null?null:load.gameObject});
        }
    }

    // ---- The archive inside container 16
    static GameObject doorStop;static Transform archiveInside;
    static void Archive()
    {
        float x=110,front=52,back=68;foreach(int s in new[]{-1,1}){Hard("Archive wall",new Vector3(x+s*(CW/2-.12f),3,60),new Vector3(.24f,6,CL));}Hard("Archive wall",new Vector3(x,3,back-.15f),new Vector3(CW,6,.3f));
        // Above everybody's head: stops the tower light, not a guard's look.
        Shade("Archive roof",new Vector3(x,CH+.1f,60),new Vector3(CW,.2f,CL));Slab("Archive floor",x-CW/2+.2f,front+.1f,x+CW/2-.2f,back-.2f,.030f,12,Wet("Archive floor",Mottled("Floor texture",new Color(.34f,.26f,.18f),new Color(.45f,.35f,.24f),8,9),.16f));
        var stop=Group("Closed door 16",world);Stop(stop,new Vector3(x,3,front+.2f),new Vector3(5.7f,6,.5f));doorStop=stop.gameObject;doorStop.SetActive(false);
        archiveInside=Group("Archive / furniture",world);var tones=new[]{new Color(.62f,.45f,.24f),new Color(.36f,.42f,.32f),new Color(.72f,.64f,.48f),new Color(.45f,.24f,.15f)};var luck=new System.Random(3);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());
        foreach(int s in new[]{-1,1})
        {
            var wood=new List<int>();var files=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};var v=new List<Vector3>();float cx=x+s*2.33f;for(int k=0;k<4;k++)Cube(v,wood,new Vector3(cx,.35f+k*1.15f,59.4f),new Vector3(.9f,.09f,9.6f));for(int i=0;i<=3;i++)foreach(int e in new[]{-1,1})Cube(v,wood,new Vector3(cx+e*.42f,2.2f,54.7f+i*3.13f),new Vector3(.09f,4.4f,.12f));
            for(int k=0;k<4;k++)for(float z=54.95f;z<63.9f;){float w=U(.16f,.42f),h=U(.62f,.92f);if(luck.Next(9)>0)Cube(v,files[luck.Next(4)],new Vector3(cx-s*U(0,.05f),.40f+k*1.15f+h/2,z+w/2),new Vector3(U(.6f,.74f),h,w-.02f));z+=w+(luck.Next(7)==0?U(.1f,.5f):.012f);}
            Hard("Archive shelf",new Vector3(cx,2.2f,59.4f),new Vector3(.95f,4.4f,9.7f));MeshObject(s<0?"Shelves and files, left":"Shelves and files, right",archiveInside,SaveMesh(s<0?"VeiledArchiveLeft":"VeiledArchiveRight",v,new[]{wood}.Concat(files).ToArray()),new[]{Material("Shelf wood",new Color(.26f,.19f,.13f))}.Concat(tones.Select((c,i)=>Material("File "+i,c))).ToArray());
        }
        var names=new[]{"PAPER TRAIL","GENESIS","SINUS","VOICEBOX","KEYBOARD","LARYNX"};for(int i=0;i<6;i++){int s=i%2==0?-1:1;var at=new Vector3(x+s*1.84f,4.35f,ShelfAt[i].z);Box("Shelf label",archiveInside,at,new Vector3(.05f,.42f,2.2f),Material("Label",new Color(.86f,.80f,.64f)));Words(names[i],archiveInside,at+new Vector3(-s*.04f,0,0),Quaternion.Euler(0,s*90,0),new Vector2(2.1f,.4f),2.4f,new Color(.16f,.12f,.09f));}
        Fit("SM_Prop_Desk_01",solid,new Vector3(x,.03f,66.1f),new Vector3(3.1f,1.35f,1.4f),180);Box("Lamp foot",archiveInside,new Vector3(x+1.1f,1.75f,66.3f),new Vector3(.1f,.75f,.1f),Steel());Box("Desk lamp",archiveInside,new Vector3(x+.95f,2.15f,66.2f),new Vector3(.55f,.22f,.4f),Glow("Lamp",new Color(1,.80f,.46f),3));Note("Open file",new Vector3(x-.25f,1.42f,65.9f),new Vector2(.62f,.8f),6,null,1,new Color(.90f,.87f,.78f));Note("Open file 2",new Vector3(x+.38f,1.425f,65.95f),new Vector2(.62f,.8f),-4,null,1,new Color(.86f,.82f,.72f));
        Box("Ceiling lamp",Box16,new Vector3(0,CH-.45f,1.5f),new Vector3(.5f,.16f,1.6f),Glow("Lamp",new Color(1,.80f,.46f),3));
    }
    // A shape only for the tower light: it hangs over people's heads.
    static void Shade(string name,Vector3 at,Vector3 size){var g=Group("Sight / "+name,world);g.position=at;g.gameObject.AddComponent<BoxCollider>().size=size;g.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;}

    static void Buildings()
    {
        P("SM_Bld_Barracks_01",21,22,90,1.38f);{var g=Centred("SM_Bld_ControlTower_01",16,64,20,1.32f);var b=Bounds(g);Round("Control tower",16,64,5.2f);RoundVeil("tower",16,64,5.6f,b.size.y,g.GetComponentsInChildren<Renderer>());}
        P("SM_Bld_Warehouse_01",177.6f,55.7f,270,1.07f);
        foreach(float x in new[]{187.4f,220.6f}){var g=Centred("SM_Bld_Hangar_01",x,97.4f,180,1);var b=Bounds(g);if(x<200){Hard("Hangar",new Vector3(x,5,97.4f),new Vector3(b.size.x-.6f,10,b.size.z-.6f));Veil(g);}}
    }
    static void Plane()
    {
        var g=Centred("SM_Veh_TransportPlane_01",95,95,94,1.08f);var b=Bounds(g);var s=Group("Camera volume / transport plane",world);s.position=new Vector3(95,0,95);var e=Occlude(s,new Bounds(Vector3.up*b.size.y/2,b.size),g.GetComponentsInChildren<Renderer>(),null);e.parts=new[]{new Bounds(new Vector3(0,4,0),new Vector3(b.size.x,8,6.5f)),new Bounds(new Vector3(4,6,0),new Vector3(13,4,b.size.z)),new Bounds(new Vector3(-b.size.x/2+6,9,0),new Vector3(14,14,19))};
        Hard("Transport plane",new Vector3(96,3,95),new Vector3(b.size.x-9,6,5.6f),4);Shade("wing",new Vector3(99,7.4f,95),new Vector3(9,.6f,b.size.z-3));File.WriteAllText(Evidence+"/plane.txt",b.min+" "+b.max);
    }

    // ---- The two signs, the generator and everything with a key or a button
    static readonly Dictionary<string,GameObject> taken=new Dictionary<string,GameObject>();static readonly List<Transform> fans=new List<Transform>();static Transform generatorWheel,scannerLid;
    static Transform SignBoard(string name,Vector3 stand,float w,float h,Color plate)
    {
        var at=stand+new Vector3(0,0,1.9f);var root=Group(name,world);root.position=at;Box("Plate",root,new Vector3(0,2.6f,0),new Vector3(w,h,.14f),Material(name+" plate",plate));foreach(int s in new[]{-1,1})Box("Post",root,new Vector3(s*(w/2+.06f),1.9f,.02f),new Vector3(.18f,3.8f,.2f),Steel());Box("Edge",root,new Vector3(0,2.6f+h/2+.08f,0),new Vector3(w+.3f,.16f,.26f),Steel());Hard(name,at+Vector3.up*2,new Vector3(w+.3f,4,.4f));return root;
    }
    static void Cover(string id,Transform sign,float w,float h){var g=Group("Cover / "+id,world);g.position=sign.position;for(int i=0;i<5;i++)Box("Slat",g,new Vector3(0,2.6f-h/2+h*(i+.5f)/5,-.13f),new Vector3(w-.1f,h/5-.03f,.07f),i%2==0?Steel():Material("Cover grey",new Color(.42f,.41f,.39f)));taken[id]=g.gameObject;}
    static void Signs()
    {
        var ink=new Color(.14f,.12f,.11f);{var s=SignBoard("Loading list",ListAt,3.6f,2.2f,new Color(.87f,.83f,.73f));void T(string t,float y,float size)=>Words(t,s,s.position+new Vector3(0,y,-.09f),Quaternion.identity,new Vector2(3.4f,.5f),size,ink);T("LOADING LIST: RECORDS",3.42f,2.2f);T("NORTH ROW",2.86f,4);T("EVEN NUMBER",2.34f,4);T("Keep cool and dry.",1.80f,2);Cover(VeiledSite.CaseKey,s,3.6f,2.2f);}
        {var s=SignBoard("Power board",BoardAt,3.4f,2.2f,new Color(.80f,.61f,.13f));void T(string t,float y,float size)=>Words(t,s,s.position+new Vector3(0,y,-.09f),Quaternion.identity,new Vector2(3.2f,.5f),size,ink);T("COOLED UNITS",3.36f,2.4f);T("13   16",2.74f,4.6f);T("17   24",2.12f,4.6f);Cover(VeiledSite.Generator,s,3.4f,2.2f);}
        {var at=KeyBoxAt+new Vector3(-1.5f,0,0);Box("Key box",dressing,at+new Vector3(-.1f,2,0),new Vector3(.3f,1.1f,1),Material("Key box",new Color(.62f,.20f,.13f)));Words("KEYS",dressing,at+new Vector3(.07f,2.2f,0),Quaternion.Euler(0,-90,0),new Vector2(.9f,.4f),2,new Color(.93f,.88f,.76f));var post=Box("Post",dressing,at+new Vector3(-.15f,1,0),new Vector3(.16f,2,.16f),Steel());Hard("Key box",at+Vector3.up,new Vector3(.5f,2,1));}
        {var g=P("SM_Prop_Generator_Large_01",GeneratorAt.x,GeneratorAt.z+3,90,1.5f);var b=Bounds(g);generatorWheel=Group("Generator fan",world);generatorWheel.position=new Vector3(GeneratorAt.x-1,1.9f,b.min.z-.06f);foreach(float a in new[]{0f,60,120}){var q=Box("Blade",generatorWheel,Vector3.zero,new Vector3(1.5f,.2f,.05f),Material("Blade",new Color(.66f,.60f,.50f)));q.transform.localPosition=Vector3.zero;q.transform.localRotation=Quaternion.Euler(0,0,a);q.isStatic=false;}}
        // Second copy: a scanner on a table by the warehouse.
        {Box("Table",dressing,new Vector3(165,1,70.4f),new Vector3(1.6f,.12f,2.4f),Material("Shelf wood",new Color(.26f,.19f,.13f)));foreach(int a in new[]{-1,1})foreach(int c in new[]{-1,1})Box("Leg",dressing,new Vector3(165+a*.7f,.5f,70.4f+c*1.05f),new Vector3(.1f,1,.1f),Steel());Fit("Xerox_01",dressing,new Vector3(165,1.06f,70.4f),new Vector3(1.25f,1.05f,1.35f),270,false);Hard("Scanner",new Vector3(165,1,70.4f),new Vector3(1.6f,2,2.4f));}
        // Three alarm boxes, all containers wired to them. The lamp is red until the box is switched off.
        foreach(var (id,at) in AlarmAt.Select((q,i)=>(VeiledSite.Alarm+(i+1),q)))Switchbox(id,"ALARM",at,new Color(.60f,.13f,.09f),new Color(1,.16f,.08f),new Color(.25f,1,.40f));
        // Two fuse boxes for the lights along the runway.
        foreach(var (id,at) in FuseAt.Select((q,i)=>(VeiledSite.Fuse+(i+1),q)))Switchbox(id,"RUNWAY",at,new Color(.62f,.50f,.16f),new Color(1,.86f,.50f),null);
        // Fuel for the generator: drums, and the can that goes along.
        foreach(var (x,z) in new[]{(139.2f,72.9f),(140.1f,72.1f),(139.0f,71.6f)})P("SM_Prop_Barrel_02",x,z,x*31,1.9f);{var c=Fit("SM_Prop_GasCan_01",world,FuelAt+new Vector3(0,0,-1.3f),new Vector3(.42f,1.0f,.85f),20,false);c.name="Fuel can";taken[VeiledSite.Fuel]=c;var h=Fit("SM_Prop_GasCan_01",world,Vector3.zero,new Vector3(.30f,.72f,.62f),0,false);h.name="Fuel can in the hand";var hold=Group("Fuel can / carried",world);foreach(var q in h.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;h.transform.SetParent(hold,true);carriedCan=hold;hold.gameObject.SetActive(false);}
        // The mast that carries their radio.
        {var g=Fit("SM_Prop_RadioTower_01",solid,MastAt+new Vector3(0,0,3),new Vector3(3.2f,13,3.2f),0,false);Hard("Radio mast",MastAt+new Vector3(0,2,3),new Vector3(3.2f,4,3.2f));Veil(g);}
        // Two field radios on a crate, one for each way out.
        int r=0;foreach(var at in RadioAt){r++;var c=P("SM_Prop_Crate_Wood_01",at.x,at.z-1.9f,8,1.1f);var top=Bounds(c).max.y;var radio=Prop("SM_Prop_Radio_01",world,new Vector3(at.x,top+.01f,at.z-1.9f),190,1.6f,false);radio.name="Field radio "+r;}
    }
    static Transform carriedCan;
    static readonly Dictionary<string,GameObject> given=new Dictionary<string,GameObject>();
    static void Switchbox(string id,string word,Vector3 stand,Color paint,Color lit,Color? after)
    {
        var at=stand+new Vector3(0,0,1.5f);var root=Group("Switch box / "+id,world);root.position=at;Box("Post",root,new Vector3(0,1.5f,.12f),new Vector3(.2f,3,.2f),Steel());Box("Case",root,new Vector3(0,2.1f,-.06f),new Vector3(1.1f,1.3f,.34f),Material("Switch box "+word,paint));Box("Hood",root,new Vector3(0,2.82f,-.12f),new Vector3(1.3f,.1f,.6f),Steel());Words(word,root,at+new Vector3(0,2.35f,-.25f),Quaternion.identity,new Vector2(1.05f,.4f),1.9f,new Color(.94f,.90f,.80f));
        var on=Box("Lamp on",root,new Vector3(0,3.05f,0),new Vector3(.34f,.34f,.34f),Glow("Box lamp "+word,lit,3));on.isStatic=false;taken[id]=on;if(after!=null){var g=Box("Lamp after",root,new Vector3(0,3.05f,0),new Vector3(.34f,.34f,.34f),Glow("Box lamp after",after.Value,2));g.isStatic=false;given[id]=g;}Hard("Switch box",at+Vector3.up*1.5f,new Vector3(1.1f,3,.6f));
    }
    // Orange cables from the board to the four cooled units, and a cooler on each of them.
    static void Cables()
    {
        var v=new List<Vector3>();var t=new List<int>();void Run(params float[] q){var l=Smooth(L(q),2);for(int i=1;i<l.Count;i++)Beam(v,t,l[i-1]+Vector3.up*.10f,l[i]+Vector3.up*.10f,.20f);}
        Run(150.6f,31,152,34.6f,149.4f,37.7f);Run(149,37.7f,146.4f,34.2f,140,33.2f,120,33.0f,100,33.3f,86,33.0f);Run(86,33,83.4f,37,80.6f,44,DoorX(13)+2.6f,51.8f);Run(114.6f,33.1f,113.4f,40,113.9f,46,DoorX(16)+3.6f,51.9f);Run(126,33.1f,123.8f,40,124.6f,46,DoorX(17)+2.8f,51.8f);Run(89.4f,33.1f,DoorX(24)+1.6f,31.8f,DoorX(24)+2.8f,30.2f);
        var o=Material("Cable orange",new Color(.93f,.37f,.05f));MeshObject("Power cables",dressing,SaveMesh("VeiledCables",v,new[]{t}),o).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        foreach(int n in Cooled)
        {
            float f=North(n)?-1:1;var at=new Vector3(DoorX(n)+(n==24?2.2f:2.2f),0,North(n)?51.4f:30.6f);if(n==16)at.x+=1.9f;var root=Group("Cooler "+n,world);root.position=at;Box("Case",root,new Vector3(0,1,0),new Vector3(1.5f,1.7f,.9f),Material("Cooler",new Color(.72f,.70f,.64f)));Box("Grille",root,new Vector3(0,1.1f,f*.46f),new Vector3(1.2f,1.2f,.03f),Material("Container inside",new Color(.17f,.15f,.13f),false,true));var fan=Group("Fan",root);fan.localPosition=new Vector3(0,1.1f,f*.50f);foreach(float a in new[]{0f,90}){var q=Box("Blade",fan,Vector3.zero,new Vector3(1.05f,.2f,.03f),Material("Blade",new Color(.66f,.60f,.50f)));q.transform.localPosition=Vector3.zero;q.transform.localRotation=Quaternion.Euler(0,0,a);}foreach(var q in fan.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;fans.Add(fan);Hard("Cooler",at+Vector3.up,new Vector3(1.5f,2,.9f));
        }
    }
    static void Vehicles()
    {
        // Truck by the west gate, covered truck by the tower, jeep in the lane, truck by the warehouse, pickup by the barracks, tanker behind the runway.
        void Car(string name,float x,float z,float yaw,float s,string load=null){P(name,x,z,yaw,s);if(load!=null){var g=Prop(load,dressing,Vector3.zero,0,s,false);var b=Bounds(g);g.transform.SetPositionAndRotation(new Vector3(x,1.25f*s,z)+Quaternion.Euler(0,yaw,0)*new Vector3(0,0,-1.15f*s),Quaternion.Euler(0,yaw,0));}}
        Car("SM_Veh_Truck_01",43.6f,41.4f,90,1.5f,"SM_Veh_Truck_01_Canopy");Car("SM_Veh_Truck_01",34.6f,75.6f,20,1.5f,"SM_Veh_Truck_01_Canopy");Car("SM_Veh_SUV_01",149.4f,45.6f,98,1.55f);Car("SM_Veh_Truck_01",158.6f,57,180,1.5f,"SM_Veh_Truck_01_Canopy");Car("SM_Veh_Pickup_Small_01",40.6f,17.6f,14,1.5f);Car("SM_Veh_Truck_01",115,114.4f,84,1.5f,"SM_Veh_Truck_01_Tanker");
    }

    // ---- Floodlights, runway lights
    static readonly List<VeiledSite.Lamp> lamps=new List<VeiledSite.Lamp>();static readonly Color Warm=new Color(1,.80f,.52f);
    static readonly (float x,float z,float tx,float tz,float r)[] Floods={(49.3f,52,58,43.6f,11),(49.3f,30.6f,72,38.4f,11),(155.4f,50.6f,146,43.4f,10.6f),(155.4f,31.4f,133,38.6f,11),(41,81,50,76.4f,11),(149,82.2f,140,76.6f,11)};
    static readonly List<(LightZone zone,GameObject lit,GameObject dark)> runway=new List<(LightZone,GameObject,GameObject)>();
    static void Lamps()
    {
        LightPictures();poolLight=Additive("Light pool",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(1,.88f,.70f,.24f));beam=Additive("Light beam",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light beam.png"),new Color(1,.82f,.58f,.13f));
        foreach(var (x,z,tx,tz,r) in Floods)
        {
            var root=Group("Floodlight",dressing);const float high=13.4f;var pole=Box("Pole",root,new Vector3(x,high/2,z),new Vector3(.32f,high,.32f),Material("Lamp pole",new Color(.17f,.15f,.14f)));Hard("Lamp post",new Vector3(x,2,z),new Vector3(.7f,4,.7f));var to=new Vector3(tx,.1f,tz);var head=new Vector3(x,high+.1f,z);var look=Quaternion.LookRotation(to-head);var tops=new List<Renderer>{pole.GetComponent<Renderer>()};foreach(int s in new[]{-1,1}){var q=Box("Lamp head",root,head+look*new Vector3(s*.75f,0,.2f),new Vector3(1.05f,.6f,.35f),Glow("Lamp head",new Color(1,.93f,.76f),3));q.transform.rotation=look;tops.Add(q.GetComponent<Renderer>());}var bar=Box("Cross bar",root,head,new Vector3(3,.16f,.16f),Material("Lamp pole",new Color(.17f,.15f,.14f)));bar.transform.rotation=Quaternion.Euler(0,look.eulerAngles.y,0);tops.Add(bar.GetComponent<Renderer>());
            // The lamp goes when it hangs between the camera and the player; the foot of the pole stays.
            var over=Group("Camera volume / floodlight",world);over.position=new Vector3(x,0,z);over.rotation=Quaternion.Euler(0,look.eulerAngles.y,0);Occlude(over,new Bounds(Vector3.up*high,new Vector3(7,3,6)),tops,null);
            PoolAt(root,to,r*1.12f,r*1.12f);var cone=MeshObject("Light beam",root,coneMesh,beam);var d=head-to;cone.transform.position=to;cone.transform.rotation=Quaternion.FromToRotation(Vector3.up,d.normalized);cone.transform.localScale=new Vector3(r*.8f,d.magnitude,r*.8f);cone.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            lamps.Add(new VeiledSite.Lamp{zone=Zone("floodlight",to,r),bulb=Spot("floodlight",to+Vector3.up*7.4f),color=Warm,power=95});
        }
        // Small lights along both edges of the runway; the strip under them is bright.
        runway.Clear();foreach(float z in new[]{84f,107.4f}){var v=new List<Vector3>();var t=new List<int>();var root2=Group("Runway lights / "+(z<100?"south":"north"),dressing);for(float x=-116;x<171;x+=12){Cube(v,t,new Vector3(x,.32f,z),new Vector3(.42f,.5f,.42f));if(x>0)PoolAt(root2,new Vector3(x,0,z),7.4f,3.1f);}var zone=BoxZone("runway lights",new Vector3(86,0,z),new Vector2(172,3.6f),0);lamps.Add(new VeiledSite.Lamp{zone=zone});var mesh=SaveMesh("VeiledRunwayLamps"+(z<100?"South":"North"),v,new[]{t});MeshObject("Runway lamps",root2,mesh,Glow("Lamp head",new Color(1,.93f,.76f),3)).isStatic=false;var off=MeshObject("Runway lamps, dark",dressing,mesh,Material("Lamp off",new Color(.20f,.19f,.18f)));off.isStatic=false;runway.Add((zone,root2.gameObject,off));}
        // The open archive.
        var door=PoolAt(world,new Vector3(110,0,49),4.6f,5.2f);var inside=PoolAt(world,new Vector3(110,0,60),4,8.6f);lamps.Add(new VeiledSite.Lamp{archive=true,zone=BoxZone("archive door",new Vector3(110,0,57.6f),new Vector2(6,20),0),bulb=Spot("archive",new Vector3(110,4.6f,57.6f)),color=new Color(1,.72f,.40f),power=52,shine=new[]{door,inside}});
    }
    static void Props()
    {
        foreach(var (x,z,a,k) in new[]{(66.6f,46.4f,8f,0),(75.6f,35.2f,-6,1),(84.6f,46.2f,0,0),(95.6f,35.4f,12,0),(103.4f,47.6f,-8,1),(115.6f,46.4f,4,1),(125.7f,35.6f,8,0),(136.6f,46.6f,-6,1),(142.4f,35.6f,0,0),(53,72,8,0),(63,74.4f,-4,1),(79,72.6f,6,0),(108,74.8f,0,1),(128.6f,72.6f,10,0),(133.6f,72.4f,-8,1),(161.6f,46,14,0),(58,17,0,0),(27.6f,33,10,0),(27.6f,52,0,1),(170.6f,41.6f,0,1)})P(k==0?"SM_Prop_Crate_Stack_01":"SM_Prop_Pallet_Loaded_01",x,z,a,1.65f);
        foreach(var (x,z) in new[]{(56f,34f),(121,47.8f),(147.4f,33.4f),(12,14),(70,72.6f),(158,81),(196,42)})P("SM_Prop_Barrel_02",x,z,x*17,1.9f);foreach(var (x,z,a) in new[]{(52f,49.6f,0f),(52,32.6f,0),(153,33.6f,0),(28.6f,36,90),(28.6f,46.6f,90)})P("SM_Prop_Barrier_01",x,z,a,1.6f);P("SM_Bld_CamoNet_Tent_02",190,38,0,1.5f,false);
    }

    // ---- The light on the tower
    static SearchlightSweep sweep;
    static void TowerLight()
    {
        var root=Group("Tower light",world);var stand=Group("Lamp on the balcony",root);stand.position=TowerLamp;Box("Foot",stand,new Vector3(0,-1.1f,0),new Vector3(.5f,1.4f,.5f),Steel());var head=Group("Head",stand);var drum=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(drum.GetComponent<Collider>());drum.name="Drum";drum.transform.SetParent(head,false);drum.transform.localRotation=Quaternion.Euler(90,0,0);drum.transform.localScale=new Vector3(2,.7f,2);drum.GetComponent<Renderer>().sharedMaterial=Steel();
        var glass=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(glass.GetComponent<Collider>());glass.name="Glass";glass.transform.SetParent(head,false);glass.transform.localPosition=new Vector3(0,0,.74f);glass.transform.localRotation=Quaternion.Euler(90,0,0);glass.transform.localScale=new Vector3(1.8f,.05f,1.8f);glass.GetComponent<Renderer>().sharedMaterial=Glow("Search glass",new Color(1,.97f,.88f),5);
        var ring=Painted("Search patch",256,256,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Clamp01((1-r)*18)*(.58f+.42f*Mathf.Clamp01(1-Mathf.Abs(r-.94f)*22));});var m=Water("Search patch",ring);m.SetFloat("_Blend",2);m.SetFloat("_DstBlend",(float)BlendMode.One);m.renderQueue=(int)RenderQueue.Transparent-28;EditorUtility.SetDirty(m);
        var patch=Group("Patch",root).gameObject;var mf=patch.AddComponent<MeshFilter>();var pr=patch.AddComponent<MeshRenderer>();pr.sharedMaterial=m;pr.shadowCastingMode=ShadowCastingMode.Off;pr.receiveShadows=false;var cone=MeshObject("Beam",root,coneMesh,Additive("Search beam",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light beam.png"),new Color(1,.95f,.85f,.20f)));cone.isStatic=false;var cr=cone.GetComponent<Renderer>();cr.shadowCastingMode=ShadowCastingMode.Off;
        foreach(var q in root.GetComponentsInChildren<Transform>())q.gameObject.isStatic=false;var spot=Lamp("Tower light on the ground",SweepPath[0]+Vector3.up*13,Color.white,420,20,true,46);var zone=Zone("tower light",SweepPath[0],4.7f);zone.on=false;zone.lamp=head;zone.blocks=1;
        sweep=root.gameObject.AddComponent<SearchlightSweep>();sweep.zone=zone;sweep.lamp=head;sweep.head=head;sweep.blocks=1;sweep.points=SweepPath;sweep.beam=cone.transform;sweep.patch=mf;sweep.spot=spot;sweep.tinted=new[]{pr,cr};sweep.shown=new[]{patch,cone,glass};sweep.white=new Color(1,.95f,.85f,.34f);sweep.red=new Color(1,.20f,.10f,.55f);spot.enabled=false;
    }

    // ---- Dry trees and thick bush
    static void Plant(string name,float x,float z,float height,bool near,bool veil,Transform parent=null)
    {
        var g=Prop(name,parent??dressing,new Vector3(x,0,z),dice.Next(360),1,false);var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,-.08f-b.min.y,z-b.center.z);foreach(var l in g.GetComponentsInChildren<LODGroup>())Object.DestroyImmediate(l);
        if(veil){b=Bounds(g);var s=Group("Camera volume / tree",world);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),g.GetComponentsInChildren<Renderer>(),null);}
        foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(q=>{string n="Dry "+(q==null?"plant":q.name)+(name.Contains("Generic_Tree_")?" green":"");var path=Folder+"/"+Safe(n)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=q==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(q);AssetDatabase.CreateAsset(m,path);}m.enableInstancing=true;var c=name.Contains("Generic_Tree_")?new Color(1.05f,1.22f,.70f):new Color(.92f,.98f,.70f);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);m.color=c;EditorUtility.SetDirty(m);return m;}).ToArray();if(!near)r.shadowCastingMode=ShadowCastingMode.Off;}
    }
    static readonly string[] Savanna={"Military/SM_Generic_Tree_01","Military/SM_Generic_Tree_04","SM_Env_Tree_Round_01"};
    static void Bush()
    {
        // Free lines: both patrols, the way through, and everything one has to reach.
        var free=new[]{L(182,22,190,16,178,11),L(160,36,166,33,161,30),L(160,39,170,24,167,13,150,11),L(170,24,182,22),L(167,13,178,11)};var spots=new[]{HidingPlaces[3].at,HidingPlaces[3].at+HidingPlaces[3].step,RadioAt[0],RadioAt[0]+Vector3.back*1.9f,GeneratorAt};var stand=new List<Vector3>();bool Ok(Vector3 p,float room)=>free.All(l=>ToLine(p,l)>room)&&spots.All(s=>Flat(p,s)>room+1.2f);int bushes=0,trees=0;
        for(int i=0;i<4000&&bushes<26;i++){var p=new Vector3(R(159,203),0,R(3.4f,33));if(p.x>164&&p.z>30||!Ok(p,3.5f)||stand.Any(q=>Flat(p,q)<4.7f))continue;stand.Add(p);bushes++;Plant("SM_Env_Bush_Large_01",p.x,p.z,R(3,4),true,false);Round("Bush",p.x,p.z,1.75f);}
        for(int i=0;i<4000&&trees<15;i++){var p=new Vector3(R(158,203),0,R(3.4f,34));if(!Ok(p,1.9f)||stand.Any(q=>Flat(p,q)<3.1f))continue;stand.Add(p);trees++;Tree(Pick(Savanna),p.x,p.z,R(8,11));}
        // Single trees inside the fence.
        foreach(var (x,z,h,n) in new[]{(63f,5.4f,9f,0),(96,4.4f,8,2),(118.6f,5,9,1),(134,4.6f,8.4f,0),(14,34,8,2),(9,78,8.6f,1),(196,72,9,0),(52,24,0,3),(140,6,6.4f,3),(88,118.4f,9,0),(140,117,8.4f,2),(160,116,9.4f,1),(66,117.6f,8.6f,2)})if(n==3)Tree("Military/SM_Generic_TreeDead_01",x,z,6.4f);else Tree(Savanna[n],x,z,h);
        for(int i=0,k=0;i<3000&&k<170;i++){float x=R(2,203),z=R(1.5f,120);if(Within(x,z,44,31,158,50)||Within(x,z,-1,35,46,48)||Within(x,z,0,83,205,109)||Within(x,z,150,44,206,82)||boxes.Any(c=>Mathf.Abs(x-DoorX(c.number))<4&&Mathf.Abs(z-(North(c.number)?60:22))<9)||Within(x,z,8,14,34,30)||Within(x,z,8,56,24,72))continue;k++;Plant("SM_Env_Grass_01",x,z,R(.7f,1.5f),false,false);}
        File.WriteAllText(Evidence+"/plants.txt",bushes+" bushes, "+trees+" trees in the bush\n");
    }
    static void Tree(string name,float x,float z,float h){Plant(name,x,z,h,true,h>5);Hard("Trunk",new Vector3(x,2,z),new Vector3(.8f,4,.8f));if(!name.Contains("Dead"))Shade("crown",new Vector3(x,h*.72f,z),new Vector3(h*.5f,h*.5f,h*.5f));}
    static void Outside()
    {
        var stand=new List<Vector2>();float Off(float x,float z)=>Mathf.Max(Mathf.Max(-x,x-206),Mathf.Max(-z,z-121));
        for(int i=0;i<5000&&stand.Count<170;i++){float x=R(-90,300),z=R(-46,230),d=Off(x,z);bool south=z<0&&x>-10&&x<216;if(d<(south?5:3)||Within(x,z,-220,82,0,110)||Within(x,z,-160,33,0,50)||Within(x,z,205,76,240,118)||Within(x,z,-60,-44,-2,24)&&i%3>0||south&&i%4>0)continue;var p=new Vector2(x,z);float room=d<40?9:14;if(stand.Any(q=>(q-p).sqrMagnitude<room*room))continue;stand.Add(p);bool dead=i%7==0;Plant(dead?"Military/SM_Generic_TreeDead_01":Pick(Savanna),x,z,dead?R(5,7.5f):R(7,11.5f)*(south?.8f:1),d<14,d<13);}
        // A thick edge behind the wire in the north: that is where he disappears.
        for(int i=0;i<26;i++){float x=R(8,56),z=R(119.4f,133);if(Mathf.Abs(x-30)<5&&z<125)continue;Plant(i%3==0?Pick(Savanna):"SM_Env_Bush_Large_01",x,z,i%3==0?R(8,10):R(2.6f,4),true,false);}
        // Bare granite hills far outside, simple shapes.
        Sphere();var stone=Material("Granite hill",new Color(.62f,.50f,.40f));foreach(var (x,z,r,h) in new[]{(-70f,300f,74f,52f),(62,330,78,60),(128,318,40,34),(214,340,84,82),(286,330,50,46),(-190,240,70,48),(350,180,70,50),(-230,60,60,40),(380,20,64,44),(-150,-190,70,46)})
        {
            var v=new List<Vector3>();var t=new List<int>();var luck=new System.Random((int)(x*7+z));var bump=ball.Select(_=>.90f+(float)luck.NextDouble()*.18f).ToArray();for(int i=0;i<ballFaces.Length;i+=3){var q=new[]{ballFaces[i],ballFaces[i+1],ballFaces[i+2]};if(q.All(k=>ball[k].y<-.15f))continue;foreach(int k in q){t.Add(v.Count);v.Add(new Vector3(x,-6,z)+Vector3.Scale(ball[k],new Vector3(r,h*1.05f,r))*bump[k]);}}Shape("Hill "+(int)x+" "+(int)z,dressing,v,t,stone,null,true);
        }
        File.AppendAllText(Evidence+"/plants.txt",stand.Count+" trees outside\n");
    }
    static void Hiding()
    {
        // The old scene has eight; the three that are not used would stand and glow outside the fence.
        for(int i=HidingPlaces.Length+1;i<=8;i++)foreach(var t in new[]{"BodyHide - 0"+i,"Concealment for BodyHide - 0"+i})Named(t).gameObject.SetActive(false);
        for(int i=0;i<HidingPlaces.Length;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var h=HidingPlaces[i];spot.SetPositionAndRotation(h.at,Quaternion.identity);crate.SetPositionAndRotation(h.at,Quaternion.identity);crate.position+=Vector3.up*(-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=h.at;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=h.at+h.step;}
    }
    // The archive door and the wire stay open until every place is measured; from here on they are shut.
    static void Shut(){doorStop.SetActive(true);wirePanel.SetActive(true);}
    static void Bases(){if(!All<MissionOccluders>().Any(c=>c.entries.Length>0)){File.WriteAllText(Evidence+"/bases-skipped.txt","No mission yet: the see-through bases were not made.");return;}File.Delete(Evidence+"/bases-skipped.txt");CampaignSeeThroughSetup.AddBases("VEILED SURGE");}

    // ---- Dusk in the harmattan
    static Transform dust;
    static void Dust()
    {
        var puff=Water("Dust puff",Painted("Dust puff",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),1.7f)*(.6f+.4f*Mathf.PerlinNoise(x*6+2,y*6+5));}));
        var p=Drops("Dust",world,puff,70,new Color(.80f,.60f,.42f,.17f),.7f);var m=p.main;m.prewarm=true;m.startLifetime=new ParticleSystem.MinMaxCurve(7,10);m.startSize=new ParticleSystem.MinMaxCurve(7,14);m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);var e=p.emission;e.enabled=true;e.rateOverTime=7;var s=p.shape;s.enabled=true;s.shapeType=ParticleSystemShapeType.Box;s.scale=new Vector3(48,5,36);var v=p.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.World;v.x=new ParticleSystem.MinMaxCurve(1.6f,3.2f);v.y=new ParticleSystem.MinMaxCurve(-.1f,.2f);v.z=new ParticleSystem.MinMaxCurve(-.6f,.2f);var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.35f),new GradientAlphaKey(1,.65f),new GradientAlphaKey(0,1)});var c=p.colorOverLifetime;c.color=g;dust=p.transform;dust.position=Start+Vector3.up*5;
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Low sun in the dust",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(33,58,0);sun.color=new Color(1,.78f,.56f);sun.intensity=1.25f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.62f;{var u=sun.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;sun.shadowBias=.35f;sun.shadowNormalBias=.35f;}RenderSettings.sun=sun;
        // The fog colour is the one set for all levels. The colour of the dust comes from the grade, the sky and the light.
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogStartDistance=70;RenderSettings.fogEndDistance=760;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Dusk sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Dusk sky.mat");}sky.SetColor("_Zenith",new Color(.62f,.54f,.46f));sky.SetColor("_Shade",new Color(.66f,.57f,.48f));sky.SetColor("_Lit",new Color(.78f,.68f,.57f));sky.SetColor("_Glow",new Color(.90f,.77f,.62f));sky.SetFloat("_Cover",.45f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.50f,.44f,.39f);RenderSettings.ambientEquatorColor=new Color(.42f,.355f,.30f);RenderSettings.ambientGroundColor=new Color(.24f,.19f,.15f);
        string path=Folder+"/Veiled grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(1.38f);c.contrast.Override(3);c.saturation.Override(-24);c.colorFilter.Override(new Color(1,.93f,.82f));EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(10);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        // The moving lamps are placed by the running game; here they are put where the picture is taken.
        var site=All<VeiledSite>().FirstOrDefault();void Light(Vector3 at){if(site==null)return;var on=site.lamps.Where(l=>l.bulb!=null&&!l.archive).OrderBy(l=>Flat(l.bulb.position,at)).Take(site.near.Length).ToArray();for(int i=0;i<on.Length;i++){site.near[i].transform.position=on[i].bulb.position;site.near[i].color=on[i].color;site.near[i].intensity=on[i].power*Mathf.Clamp01((site.lampReach-Flat(on[i].bulb.position,at))/6);}site.glow.transform.position=at+new Vector3(0,4.4f,-1.2f);}
        Light(new Vector3(100,0,40));Capture("after-reference-view",new Vector3(100,58,-46),new Vector3(100,2,56),false,0,58);Capture("after-map",new Vector3(103,180,62),new Vector3(103,0,62),true,68);Capture("look-west",new Vector3(-20,16,0),new Vector3(60,9,67),false,0,50);
        foreach(var (n,p) in new[]{("start",Start),("barracks",new Vector3(35,0,26)),("list",ListAt),("lane",new Vector3(100,0,41)),("archive",new Vector3(110,0,47)),("inside",DeskAt),("board",BoardAt),("generator",GeneratorAt),("laneend",LaneEnd),("bush",new Vector3(172,0,22)),("fencepath",new Vector3(100,0,11)),("behindrow",new Vector3(120,0,71)),("wing",new Vector3(92,0,76)),("scanner",ScannerAt),("runway",new Vector3(150,0,96)),("northtrees",new Vector3(110,0,110)),("tower",new Vector3(28,0,62)),("wire",WireAt)})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;Light(p);var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
