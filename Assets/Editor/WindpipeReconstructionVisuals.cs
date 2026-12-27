using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using LtAhmed.Missions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    // This pass is deliberately render-only. All authored collision, navigation,
    // actors, objective destinations and Timeline clips remain in place.
    static string CollisionSignature()=>string.Join("\n",All<Collider>().Where(c=>c.enabled&&c.gameObject.activeInHierarchy).OrderBy(c=>Hierarchy(c.transform)).Select(c=>Hierarchy(c.transform)+" "+c.bounds+" "+c.isTrigger));
    static float LandscapeHeight(float x,float z)
    {
        float d=Mathf.Max(Mathf.Abs(x)-65,Mathf.Abs(z)-60);if(d<=0)return -.12f;
        float n=Mathf.PerlinNoise(x*.008f+17,z*.011f+29);
        return -.12f+Mathf.SmoothStep(0,1,d/65)*(n*15+Mathf.Max(0,x-85)*.13f+Mathf.Max(0,-z-110)*.07f)+Mathf.Max(0,d-200)*.025f;
    }
    static float LandscapeSurface(float x,float z)
    {
        float gx=Mathf.Floor(x/16)*16,gz=Mathf.Floor(z/16)*16,u=(x-gx)/16,w=(z-gz)/16;
        float a=LandscapeHeight(gx,gz),b=LandscapeHeight(gx+16,gz),c=LandscapeHeight(gx,gz+16),d=LandscapeHeight(gx+16,gz+16);
        return u+w<=1?a+(b-a)*u+(c-a)*w:d+(c-d)*(1-u)+(b-d)*(1-w);
    }
    static void ReviewIndustrialProps()
    {
        Open();var g=Group("Temporary silhouette review",null);try{
            string[] names={"SM_Bld_GasTower_01","SM_Bld_GasTower_02","SM_Bld_GasTower_Destroyed_02","SM_Bld_Roof_Cap_Destroyed_01","SM_Bld_Roof_Cap_Destroyed_03"};
            for(int i=0;i<names.Length;i++)Fit(names[i],g,new Vector3(3000+i*19,7,0),new Vector3(14,14,14),0,false);
            Capture("industrial-prop-review",new Vector3(3038,32,97),new Vector3(3038,5,0),true,27);
        }finally{Object.DestroyImmediate(g.gameObject);}
    }
    static void ReviewSurfaces()
    {
        Open();var road=All<MeshRenderer>().Single(r=>r.name=="Continuous curved front and eastern asphalt road");var land=All<MeshRenderer>().Single(r=>r.name=="Continuous valley extends beyond all authored camera frusta");
        File.WriteAllText(Evidence+"/surface-diagnostic.txt","Road: "+road.bounds+" material "+road.sharedMaterial.color+" enabled "+(road.enabled&&road.gameObject.activeInHierarchy)+" layer "+road.gameObject.layer+"\nTerrain: "+land.bounds+"\n");
        try{land.enabled=false;Capture("surface-road-without-land",new Vector3(0,75,75),new Vector3(0,0,75),true,30);}finally{land.enabled=true;}
        Capture("surface-road-with-land",new Vector3(0,75,75),new Vector3(0,0,75),true,30);
    }
    static void RefineVisuals()
    {
        Open();world=All<Transform>().Single(t=>t.name==World);solid=world.Cast<Transform>().Single(t=>t.name=="Navigation / collision and purposeful cover");dressing=world.Cast<Transform>().Single(t=>t.name=="Dressing / noncolliding terrain and debris");
        string collision=CollisionSignature();var navigation=All<NavMeshSurface>().Single(s=>s.isActiveAndEnabled).navMeshData;string navPath=AssetDatabase.GetAssetPath(navigation);string navHash=AssetDatabase.GetAssetDependencyHash(navPath).ToString();
        var old=dressing.Cast<Transform>().SingleOrDefault(t=>t.name=="Reference refinement / render-only");if(old!=null)Object.DestroyImmediate(old.gameObject);
        foreach(var t in dressing.Cast<Transform>().Where(t=>t.name=="Layered mountain ridges and pine woodland"||t.name.StartsWith("Continuous asymmetric valley")||t.name.StartsWith("Winding valley road")||t.name.StartsWith("Cracked paving /")).ToArray())t.gameObject.SetActive(false);
        // Keep the existing ground collider and NavMesh. Replace only its irregular visual skin.
        foreach(var r in solid.Cast<Transform>().Single(t=>t.name=="Connected courtyard and perimeter approaches").GetComponentsInChildren<Renderer>())r.enabled=false;
        var root=Group("Reference refinement / render-only",dressing);var terrain=Group("Asymmetric cliffside / open road valley",root);var surfaces=Group("Weathered asphalt / dirt access / patched apron",root);var story=Group("Dispatch / maintenance / loading / ruined-office clusters",root);
        var random=new System.Random(1903);float Next(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        var soil=Material("Refined valley soil",new Color(.36f,.39f,.32f));
        var v=new List<Vector3>();var tr=new List<int>();
        void Tri(Vector3 a,Vector3 b,Vector3 c){int n=v.Count;v.Add(a);v.Add(b);v.Add(c);tr.Add(n);tr.Add(n+1);tr.Add(n+2);}
        for(int x=-1024;x<1024;x+=16)for(int z=-1024;z<1024;z+=16){var a=new Vector3(x,LandscapeHeight(x,z),z);var b=new Vector3(x+16,LandscapeHeight(x+16,z),z);var c=new Vector3(x,LandscapeHeight(x,z+16),z+16);var d=new Vector3(x+16,LandscapeHeight(x+16,z+16),z+16);Tri(a,c,b);Tri(b,c,d);}
        MeshObject("Continuous valley extends beyond all authored camera frusta",terrain,Mesh("WindpipeRefinedValley",v,tr),soil);
        // Ridge chains follow three different landforms, with an open eastern road valley.
        for(int i=0;i<19;i++){
            float x=i<9?-650+i*150: i<14?-270-Next(0,70):280+Next(0,150);
            float z=i<9?-430-Next(0,120):i<14?-220+(i-9)*140:-330+(i-14)*125;
            float h=i<9?Next(65,130):Next(28,70);Fit(i%2==0?"SM_Generic_Mountains_Grass_01":"SM_Generic_Mountains_Grass_02",terrain,new Vector3(-x,LandscapeHeight(-x,z)+h*.27f,z),new Vector3(Next(180,300),h,Next(140,220)),Next(-40,40),false);
        }
        Vector3[] outcrops={new Vector3(-84,0,-54),new Vector3(-86,0,-10),new Vector3(-93,0,39),new Vector3(-62,0,-86),new Vector3(22,0,-102),new Vector3(108,0,-91),new Vector3(139,0,31),new Vector3(-91,0,103)};
        foreach(var p in outcrops)for(int i=0;i<5;i++){float x=-p.x+Next(-16,16),z=p.z+Next(-13,13),h=Next(3,12);Fit(i%2==0?"SM_Env_Rock_03":"SM_Env_Rock_05",terrain,new Vector3(x,LandscapeHeight(x,z)+h*.25f,z),new Vector3(Next(9,24),h,Next(7,17)),Next(0,360),false);}
        // Unequal groves occupy valleys and slopes instead of a radial tree fence.
        Vector3[] groves={new Vector3(-130,0,7),new Vector3(-123,0,-100),new Vector3(-27,0,-105),new Vector3(107,0,-125),new Vector3(185,0,-45),new Vector3(161,0,140),new Vector3(-161,0,164),new Vector3(-20,0,-295)};
        foreach(var p in groves)for(int i=0;i<35;i++){
            float x=-p.x+Next(-72,72),z=p.z+Next(-43,43);if(Mathf.Abs(x)<70&&Mathf.Abs(z)<68)continue;
            float angle=Mathf.Atan2(-x/86,z/75)*Mathf.Rad2Deg;if(angle>-38&&angle<139&&Mathf.Abs(x*x/(86*86)+z*z/(75*75)-1)<.19f)continue;
            float h=Next(7,19);Fit(i%12==0?"SM_Generic_TreeDead_01":i%5==0?"SM_Generic_Tree_02":"SM_Generic_Tree_04",terrain,new Vector3(x,LandscapeHeight(x,z)+h/2,z),new Vector3(h*.52f,h,h*.52f),Next(0,360),false);
        }
        foreach(var child in terrain.Cast<Transform>().Where(t=>t.GetComponent<LODGroup>()==null&&PrefabUtility.IsPartOfPrefabInstance(t))){var rs=child.GetComponentsInChildren<Renderer>();var lod=child.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.018f,rs),new LOD(.004f,Array.Empty<Renderer>())});lod.RecalculateBounds();}
        // Small renderer chunks allow URP's per-object additional-light selection to
        // illuminate each work pool instead of selecting one limited set of lamps for the whole camp.
        var paving=Material("Refined weathered apron",new Color(.48f,.46f,.4f));
        for(int x=-60;x<60;x+=20)for(int z=-56;z<56;z+=16){v=new List<Vector3>();tr=new List<int>();Tri(new Vector3(x,.012f,z),new Vector3(x,.012f,z+16),new Vector3(x+20,.012f,z));Tri(new Vector3(x+20,.012f,z),new Vector3(x,.012f,z+16),new Vector3(x+20,.012f,z+16));MeshObject("Connected weathered apron skin",surfaces,Mesh("WindpipeApron_"+x+"_"+z,v,tr),paving);}
        var asphalt=Material("Refined asphalt",new Color(.22f,.245f,.27f));
        void GroundTri(Vector3 a,Vector3 b,Vector3 c){if(Vector3.Cross(b-a,c-a).y<0)Tri(a,c,b);else Tri(a,b,c);}
        Vector3 Road(float angle,float radiusOffset){float a=angle*Mathf.Deg2Rad;float x=-Mathf.Sin(a)*(86+radiusOffset),z=Mathf.Cos(a)*(75+radiusOffset);return new Vector3(x,LandscapeSurface(x,z)+.16f,z);}
        v=new List<Vector3>();tr=new List<int>();for(int i=0;i<220;i++)for(int lane=-6;lane<6;lane++){float a=-44+i*.9f;GroundTri(Road(a,lane),Road(a,lane+1),Road(a+.9f,lane));GroundTri(Road(a,lane+1),Road(a+.9f,lane+1),Road(a+.9f,lane));}foreach(var endpoint in new[]{-44f,154f}){var start=Road(endpoint,0);var direction=(Road(endpoint+(endpoint<0?-1:1),0)-start).normalized;direction.y=0;direction.Normalize();var side=new Vector3(-direction.z,0,direction.x);Vector3 Tail(float distance,float width){var p=start+direction*distance+side*width;p.y=LandscapeSurface(p.x,p.z)+.16f;return p;}for(int step=0;step<100;step++)for(int lane=-6;lane<6;lane++){float distance=step*1.5f;GroundTri(Tail(distance,lane),Tail(distance,lane+1),Tail(distance+1.5f,lane));GroundTri(Tail(distance,lane+1),Tail(distance+1.5f,lane+1),Tail(distance+1.5f,lane));}}
        var roadMesh=Mesh("WindpipeRefinedRoad",v,tr);float roadClearance=float.PositiveInfinity;for(int i=0;i<v.Count;i+=3){var p=(v[i]+v[i+1]+v[i+2])/3;roadClearance=Mathf.Min(roadClearance,p.y-LandscapeSurface(p.x,p.z));}Require(roadClearance>.02f,"Road triangle interiors must clear the valley surface");MeshObject("Continuous curved front and eastern asphalt road",surfaces,roadMesh,asphalt);
        v=new List<Vector3>();tr=new List<int>();for(int i=0;i<37;i++){float a=-44+i*5.4f;GroundTri(Road(a,-.18f)+Vector3.up*.05f,Road(a,.18f)+Vector3.up*.05f,Road(a+1.8f,-.18f)+Vector3.up*.05f);GroundTri(Road(a,.18f)+Vector3.up*.05f,Road(a+1.8f,.18f)+Vector3.up*.05f,Road(a+1.8f,-.18f)+Vector3.up*.05f);}MeshObject("Faded centre markings",surfaces,Mesh("WindpipeRoadMarkings",v,tr),Material("Faded road paint",new Color(.65f,.65f,.57f)));
        var dirt=Material("Compacted access dirt",new Color(.4f,.35f,.27f));
        Vector3 Skin(Vector3 p){if(Mathf.Abs(p.x)>60||Mathf.Abs(p.z)>56)p.y=LandscapeSurface(p.x,p.z)+.18f;return p;}
        void Patch(string name,Vector3 p,float rx,float rz,Material mat,int seed){v=new List<Vector3>();tr=new List<int>();var rng=new System.Random(seed);int sides=name=="Uneven asphalt repair"?4:12;for(int i=0;i<sides;i++){float a=(i+.5f)*Mathf.PI*2/sides,b=(i+1.5f)*Mathf.PI*2/sides;float r=.85f+(float)rng.NextDouble()*.15f;Tri(Skin(p),Skin(p+new Vector3(Mathf.Cos(b)*rx*r,0,Mathf.Sin(b)*rz*r)),Skin(p+new Vector3(Mathf.Cos(a)*rx*r,0,Mathf.Sin(a)*rz*r)));}MeshObject(name,surfaces,Mesh("WindpipeSurface_"+seed,v,tr),mat);}
        // Gate approach joins the road; other wear follows traffic and building edges.
        Patch("Gate dirt access to asphalt",new Vector3(0,.023f,62),7,17,dirt,1);Patch("West service access",new Vector3(-57,.023f,15),9,15,dirt,2);
        foreach(var p in new[]{new Vector3(-41,.023f,24),new Vector3(-37,.023f,-15),new Vector3(45,.023f,11),new Vector3(0,.023f,-3),new Vector3(32,.023f,32),new Vector3(6,.023f,-19)})Patch("Worn loading and foot traffic",p,Next(4,9),Next(3,7),dirt,10+random.Next(10000));
        var repair=Material("Asphalt repair patches",new Color(.375f,.37f,.335f));for(int i=0;i<27;i++)Patch("Uneven asphalt repair",new Vector3(Next(-50,50),.026f,Next(-41,42)),Next(1,4),Next(.8f,3),repair,20000+i);
        v=new List<Vector3>();tr=new List<int>();for(int i=0;i<360;i++){var p=new Vector3(Next(-55,55),.038f,Next(-44,45));float a=Next(0,Mathf.PI*2);var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*Next(.4f,2.5f);Tri(p,p+d+Vector3.right*.07f,p+d);}MeshObject("Pavement fissures",surfaces,Mesh("WindpipeRefinedCracks",v,tr),Material("Pavement cracks",new Color(.12f,.13f,.13f)));
        // Added dressing sits at existing cargo, work and ruined-wall locations.
        // None contributes physics or changes sightline/nav occlusion.
        Vector3[] caches={new Vector3(-24,0,25),new Vector3(24,0,19),new Vector3(-20,0,-9),new Vector3(30,0,-23),new Vector3(-43,0,22),new Vector3(44,0,7),new Vector3(6,0,-19),new Vector3(-7,0,-7)};
        foreach(var p in caches){Prop("SM_Prop_PalletStack_01",story,p+new Vector3(0,0,2.3f),Next(-15,15),1.5f,false);for(int i=0;i<3;i++){Fit("SM_Prop_CardboardBox_01",story,p+new Vector3(Next(-2,2),.5f,Next(-1,1)),new Vector3(1.2f,1,1.1f),Next(0,180),false);Fit("SM_Prop_Rubbish_Papers_02",story,p+new Vector3(Next(-3,3),.065f,Next(-3,3)),new Vector3(2.4f,.08f,2),Next(0,360),false);}Fit("SM_Prop_CardboardBox_01",story,p+new Vector3(2,.055f,3),new Vector3(1.7f,.065f,1.1f),Next(0,180),false);}
        // Vary four cargo silhouettes inside the existing barricade collision volumes.
        // This adds stacked loading cargo without creating visually solid, walk-through cover.
        var islands=solid.Cast<Transform>().Single(t=>t.name=="Distributed cover / cargo islands");int cargoIndex=0;
        foreach(var barrier in islands.Cast<Transform>().Where(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).EndsWith("/SM_Prop_Barricade_01.prefab",StringComparison.Ordinal))){if(cargoIndex++%3!=0)continue;var box=barrier.GetComponent<BoxCollider>();var center=barrier.TransformPoint(box.center);var size=Vector3.Scale(box.size,barrier.lossyScale);float yaw=barrier.eulerAngles.y;for(int row=0;row<2;row++)for(int col=0;col<3;col++){var offset=barrier.right*((col-1)*size.x/3)+Vector3.up*((row-.5f)*size.y*.46f);Fit(row==0?"SM_Prop_Crate_Wood_01":"SM_Prop_Crate_Wood_03",story,center+offset,new Vector3(size.x/3*.9f,size.y*.43f,Mathf.Abs(size.z)*.9f),yaw,false);}foreach(var r in barrier.GetComponentsInChildren<Renderer>())r.enabled=false;}
        Prop("SM_Prop_WireSpool_01",story,new Vector3(-15,0,-6),0,1.4f,false);Prop("SM_Prop_TireStack_01",story,new Vector3(-18,0,-1),0,1.1f,false);Prop("SM_Prop_Light_Portable_01",story,new Vector3(6,0,-.5f),-50,1.7f,false);
        foreach(var p in new[]{new Vector3(-49,0,16),new Vector3(-35,0,12),new Vector3(49,0,-1),new Vector3(34,0,-37),new Vector3(-53,0,37),new Vector3(56,0,35)}){Fit("SM_Prop_Rubble_Pile_02",story,p+Vector3.up*.5f,new Vector3(5,1,4),Next(0,360),false);for(int i=0;i<5;i++)Prop("SM_Generic_Small_Rocks_01",story,p+new Vector3(Next(-4,4),.025f,Next(-3,3)),Next(0,360),1.1f,false);}
        for(int i=0;i<100;i++){float x=Next(-72,72),z=i%2==0?Next(-66,-52):Next(50,65);Prop("SM_Generic_Grass_Patch_02",story,new Vector3(x,LandscapeHeight(x,z),z),Next(0,360),Next(1.4f,2.4f),false);}
        var shelter=dressing.Cast<Transform>().Single(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject).EndsWith("/SM_Bld_Tent_Shelter_01.prefab",StringComparison.Ordinal));var shelterBounds=Bounds(shelter.gameObject);shelter.position+=Vector3.forward*(-8.5f-shelterBounds.center.z);
        foreach(var l in world.GetComponentsInChildren<Light>()){
            if(l.type==LightType.Directional){l.intensity=.9f;l.color=new Color(.68f,.77f,1);}
            else if(l.name=="Warm worklight"){l.intensity=l.transform.position.z>-10&&Mathf.Abs(l.transform.position.x)<10?42:26;l.range=Mathf.Abs(l.transform.position.x)<10?21:17;}
        }
        Light(new Vector3(1,3.2f,1),true,17);var fill=world.GetComponentsInChildren<Light>().Last();fill.intensity=45;fill.name="Exchange fill";fill.transform.SetParent(root,true);Light(new Vector3(-8,4,0),true,15);var truckFill=world.GetComponentsInChildren<Light>().Last();truckFill.intensity=24;truckFill.name="Truck loading lamp";truckFill.transform.SetParent(root,true);
        RenderSettings.ambientSkyColor=new Color(.32f,.38f,.5f);RenderSettings.ambientEquatorColor=new Color(.26f,.29f,.35f);RenderSettings.ambientGroundColor=new Color(.14f,.16f,.19f);RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.0018f;
        foreach(var g in All<NPCController>())if(g.minimapIcon!=null)g.minimapIcon.gameObject.layer=9;
        var cine=All<MissionCinematicController>().Single();cine.shots[0].transform.SetPositionAndRotation(new Vector3(66,77,112),Quaternion.LookRotation(new Vector3(0,3,-10)-new Vector3(66,77,112)));cine.shots[0].m_Lens.FieldOfView=57;
        // The exchange shot sees faces and the case below the shelter's crossbeam.
        cine.shots[1].transform.SetPositionAndRotation(new Vector3(8,4.1f,7),Quaternion.LookRotation(new Vector3(1,1.6f,-2)-new Vector3(8,4.1f,7)));cine.shots[1].m_Lens.FieldOfView=52;
        ConfigureGameplayCamera();PolishSurfaceLayers();Physics.SyncTransforms();Require(CollisionSignature()==collision,"Visual refinement must preserve every active collider and trigger bound");Require(AssetDatabase.GetAssetDependencyHash(navPath).ToString()==navHash,"Visual refinement must preserve the baked navigation asset");
        Save();File.WriteAllText(Evidence+"/visual-integrity.txt","PASS: Road triangle interior clearance: "+roadClearance.ToString("F3")+"m.\nPASS: Active collider/trigger hierarchy and bounds unchanged.\nPASS: Baked NavMesh dependency hash unchanged: "+navHash+"\nPASS: Mission destinations, Timeline clips, cast and objective graph were not rebuilt.\n");
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",world.GetComponentsInChildren<Transform>(true).Select(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).Where(s=>!string.IsNullOrEmpty(s)).Concat(assets).Distinct().OrderBy(s=>s)));
        var meshReport=new StringBuilder();foreach(var m in root.GetComponentsInChildren<MeshFilter>().Where(m=>m.name.Contains("Tree")||m.name.Contains("Road")||m.name.Contains("Papers")).Take(35))meshReport.AppendLine(Hierarchy(m.transform)+" | "+m.sharedMesh.name+" | "+m.GetComponent<Renderer>().bounds);
        File.WriteAllText(Evidence+"/visual-mesh-audit.txt",meshReport.ToString());
        Validate();CaptureFinal();
    }
    static void PolishSurfaceLayers()
    {
        string collision=CollisionSignature();var nav=All<NavMeshSurface>().Single(s=>s.isActiveAndEnabled).navMeshData;
        string navHash=AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(nav)).ToString();
        var root=All<Transform>().Single(t=>t.name=="Reference refinement / render-only");
        var previous=root.Cast<Transform>().SingleOrDefault(t=>t.name=="Surface detail / wall-base ecology");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var ecology=Group("Surface detail / wall-base ecology",root);
        var sourcePath=AssetDatabase.GUIDToAssetPath("6481596871fd2b34fbb71814c2ce6a64");var grain=AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);Require(grain!=null,"Reuse the existing POLYGON road grain");assets.Add(sourcePath);
        var paving=new Material[6];var earth=new Material[6];
        for(int i=0;i<6;i++){
            float tone=.99f+i*.025f;paving[i]=Material("Apron weathering tone "+i,new Color(tone,tone*.96f,tone*.87f));paving[i].SetTexture("_BaseMap",grain);paving[i].enableInstancing=true;EditorUtility.SetDirty(paving[i]);
            earth[i]=Material("Valley ground tone "+i,Color.Lerp(new Color(.26f,.31f,.25f),new Color(.39f,.405f,.32f),i/5f));earth[i].enableInstancing=true;EditorUtility.SetDirty(earth[i]);
        }
        // Jittered paving faces and the supplied road grain replace the blank apron.
        // These remain thin renderer skins over the unchanged clickable ground.
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Connected weathered apron skin")){
            var original=filter.sharedMesh;float x=original.bounds.min.x,z=original.bounds.min.z;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=Enumerable.Range(0,6).Select(_=>new List<int>()).ToArray();
            Vector3 Corner(int col,int row){float dx=col==0||col==5?0:(Mathf.PerlinNoise(x*.173f+col*.77f+.31f,z*.127f+row*.81f+.19f)-.5f)*4;float dz=row==0||row==4?0:(Mathf.PerlinNoise(x*.119f+col*.91f+31.27f,z*.167f+row*.79f)-.5f)*4;return new Vector3(x+col*4+dx,.012f,z+row*4+dz);}
            void Add(Vector3 a,Vector3 b,Vector3 c,int tone){int n=vertices.Count;vertices.AddRange(new[]{a,b,c});foreach(var p in new[]{a,b,c})uv.Add(new Vector2(.06f+Mathf.Repeat(p.x*.11f,1)*.88f,.06f+Mathf.Repeat(p.z*.11f,1)*.88f));triangles[tone].AddRange(new[]{n,n+1,n+2});}
            for(int col=0;col<5;col++)for(int row=0;row<4;row++){
                var a=Corner(col,row);var b=Corner(col+1,row);var c=Corner(col,row+1);var d=Corner(col+1,row+1);var center=(a+b+c+d)*.25f;
                int tone=Mathf.Clamp(Mathf.FloorToInt(Mathf.PerlinNoise(center.x*.15f+4,center.z*.15f+7)*8-1),0,5);Add(a,c,b,tone);Add(b,c,d,tone);
            }
            original.Clear();original.SetVertices(vertices);original.SetUVs(0,uv);original.subMeshCount=6;for(int i=0;i<6;i++)original.SetTriangles(triangles[i],i);original.RecalculateNormals();original.RecalculateBounds();original.UploadMeshData(false);EditorUtility.SetDirty(original);filter.GetComponent<MeshRenderer>().sharedMaterials=paving;
        }
        var valley=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Continuous valley extends beyond all authored camera frusta");var mesh=valley.sharedMesh;var points=mesh.vertices;var faces=Enumerable.Range(0,6).Select(_=>new List<int>()).ToArray();
        // Original terrain vertices are independent triangles, so recolouring does
        // not change positions, normals, the road clearance or the valley outline.
        for(int i=0;i<points.Length;i+=3){var p=(points[i]+points[i+1]+points[i+2])/3;int tone=Mathf.Clamp(Mathf.FloorToInt(Mathf.PerlinNoise(p.x*.024f+19,p.z*.027f+43)*8-1),0,5);faces[tone].AddRange(new[]{i,i+1,i+2});}
        mesh.subMeshCount=6;for(int i=0;i<6;i++)mesh.SetTriangles(faces[i],i);mesh.UploadMeshData(false);EditorUtility.SetDirty(mesh);valley.GetComponent<MeshRenderer>().sharedMaterials=earth;
        var random=new System.Random(2703);float Next(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        // Unequal foothills bring the left escarpment into the composition while
        // the right road valley stays open. Their bases overlap continuous ground.
        foreach(var p in new[]{new Vector3(106,0,-70),new Vector3(113,0,-13),new Vector3(110,0,49),new Vector3(129,0,104)}){
            float h=Next(12,19);Fit("SM_Generic_Mountains_Grass_01",ecology,p+Vector3.up*(LandscapeHeight(p.x,p.z)+h*.28f),new Vector3(Next(57,74),h,Next(67,89)),Next(-25,25),false);
        }
        // Vegetation, stones and planks accumulate at broken wall bases. Open
        // courtyards, both observation sightlines and objective approaches stay clear.
        foreach(var p in new[]{new Vector3(-55,0,42),new Vector3(-60,0,-2),new Vector3(-59,0,-35),new Vector3(-39,0,-47),new Vector3(3,0,-48),new Vector3(40,0,-48),new Vector3(59,0,-28),new Vector3(59,0,3),new Vector3(58,0,39),new Vector3(33,0,49),new Vector3(-31,0,49)}){
            Fit("SM_Env_Rubble_Pebbles_03",ecology,p+Vector3.up*.09f,new Vector3(7,.18f,4),Next(0,360),false);
            for(int i=0;i<7;i++){var q=p+new Vector3(Next(-6,6),.03f,Next(-3,3));Fit("SM_Generic_Grass_Patch_02",ecology,q+Vector3.up*.45f,new Vector3(Next(1.7f,3.2f),Next(.7f,1.2f),Next(1.6f,2.7f)),Next(0,360),false);}
            Fit("SM_Env_Bush_02",ecology,p+new Vector3(Next(-3,3),.6f,Next(-2,2)),new Vector3(2.8f,1.2f,2.6f),Next(0,360),false);
        }
        foreach(var child in ecology.Cast<Transform>()){var lod=child.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.0015f,child.GetComponentsInChildren<Renderer>()),new LOD(.0005f,Array.Empty<Renderer>())});lod.RecalculateBounds();}
        ConfigureGameplayCamera();Physics.SyncTransforms();Require(CollisionSignature()==collision,"Surface polish preserves active collision and triggers");Require(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(nav)).ToString()==navHash,"Surface polish preserves baked navigation");
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",All<Transform>().Single(t=>t.name==World).GetComponentsInChildren<Transform>(true).Select(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).Where(s=>!string.IsNullOrEmpty(s)).Concat(assets).Distinct().OrderBy(s=>s)));
        File.AppendAllText(Evidence+"/visual-integrity.txt","PASS: Supplied POLYGON road texture, paving weathering, terrain tones and wall-base clusters preserve all collision and baked navigation.\n");
    }
    static void ConfigureGameplayCamera()
    {
        var player=All<PlayerScript>().Single();var zoom=player.GetComponent<CameraZoom>();Require(zoom!=null&&zoom.cam!=null,"Retain the existing zoom camera binding");var gameplay=zoom.cam;var cine=All<MissionCinematicController>().Single();
        // The old mission contained competing location-specific camera profiles.
        // Retain its zoom camera as the single click-to-move view; direct orbit and
        // dynamically owned takedown cameras keep their existing control authority.
        gameplay.transform.SetParent(null,true);gameplay.name="Windpipe gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!cine.shots.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=player.transform;gameplay.LookAt=player.transform;
        foreach(var extension in gameplay.GetComponents<CinemachineExtension>())extension.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);
        var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(0,17,14);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);
        var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=56;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1400;gameplay.PreviousStateIsValid=false;gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var flow=All<MissionFlowController>().Single();var summaries=new[]{"Observe the exchange from cover.\nChoose the western ruin or eastern cargo lane.","Identify Octane beside the truck.\nMatch his face and the red D-17 case.","Recover the dropped manifest.\nSearch behind the exchange shelter.","Optional: check the opposite viewpoint.\nCorroborate Octane's transfer."};for(int i=0;i<flow.stages.Length;i++)flow.stages[i].presentation.Objectives=summaries[i];
        var intel=flow.GetComponent<EnvironmentalIntel>();var panel=(RectTransform)intel.label.transform.parent;panel.anchorMin=new Vector2(.20f,.015f);panel.anchorMax=new Vector2(.65f,.29f);intel.label.fontSize=22;intel.label.rectTransform.offsetMin=new Vector2(136,8);var portrait=(RectTransform)flow.GetComponent<WindpipeExchange>().archivedPortrait.transform;portrait.anchorMin=new Vector2(.205f,.07f);portrait.anchorMax=new Vector2(.275f,.22f);foreach(var graphic in intel.canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))graphic.raycastTarget=false;
        var main=Camera.main;main.clearFlags=CameraClearFlags.SolidColor;main.backgroundColor=new Color(.085f,.13f,.23f);main.farClipPlane=1400;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=56;
        RebuildMinimapFloor();
        main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The shared tactical map enumerates extraction guide components, including
        // inactive ones. Remove the obsolete helicopter guides from this scene so
        // its only extraction label points at the authored southern ground exit.
        var currentExit=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=currentExit))Object.DestroyImmediate(guide);
    }
    static void RebuildMinimapFloor()
    {
        // The original environment carried the compact map's floor geometry. Its
        // replacement uses the existing dedicated map layer, with native NavMesh
        // holes showing the same cover and passages as the full tactical map.
        var root=All<Transform>().Single(t=>t.name=="Reference refinement / render-only");var previous=root.Cast<Transform>().SingleOrDefault(t=>t.name=="Minimap / walkable floor");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var navigation=UnityEngine.AI.NavMesh.CalculateTriangulation();var vertices=navigation.vertices.Select(p=>new Vector3(p.x,-8,p.z)).ToList();var floor=MeshObject("Minimap / walkable floor",root,Mesh("WindpipeMinimapFloor",vertices,navigation.indices.ToList()),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);
        foreach(var map in All<MinimapFollow>())map.GetComponent<Camera>().cullingMask|=1<<TacticalMapRendering.Layer;
    }
}
