using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    static readonly Vector3 Insertion=new Vector3(0,0,43),Exchange=new Vector3(0,0,-3),WestObserve=new Vector3(-23,0,20),EastObserve=new Vector3(25,0,8);
    static readonly Vector3 WestConfirm=new Vector3(-28,0,21),EastConfirm=new Vector3(19,0,16);
    static Material Material(string name,Color color,bool unlit=false)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.color=color;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(m);return m;
    }
    static Mesh Mesh(string name,List<Vector3> vs,List<int> ts)
    {
        var path=Folder+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool create=saved==null;if(create)saved=new Mesh{name=name};
        saved.Clear();saved.indexFormat=IndexFormat.UInt32;saved.SetVertices(vs);saved.SetTriangles(ts,0);saved.RecalculateNormals();saved.RecalculateBounds();saved.UploadMeshData(false);
        if(create)AssetDatabase.CreateAsset(saved,path);else EditorUtility.SetDirty(saved);return saved;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material material,bool collider=false)
    {
        var go=Group(name,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.isStatic=true;if(collider)go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
    }
    static float Height(float x,float z)
    {
        float d=Mathf.Max(Mathf.Abs(x)-67,Mathf.Abs(z)-62);if(d<0)return -.12f;
        return -.15f+Mathf.Max(0,d-8)*(.13f+.07f*Mathf.Sin(x*.027f+z*.018f))+Mathf.PerlinNoise(x*.019f+77,z*.024f+67)*Mathf.Min(d*.04f,8);
    }
    static partial void Build()
    {
        Open();Directory.CreateDirectory(Folder);Directory.CreateDirectory(Evidence);AssetDatabase.Refresh();assets.Clear();font=All<TMPro.TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        Require(File.Exists(Evidence+"/baseline-inventory.txt"),"Record baseline audit first.");
        var guards=All<NPCController>();var player=All<PlayerScript>().Single();
        var previous=All<Transform>().FirstOrDefault(t=>t.name==World);if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var preserved=All<Transform>().FirstOrDefault(t=>t.name=="Legacy Windpipe environment / preserved");
        if(preserved==null){preserved=Group("Legacy Windpipe environment / preserved",null);foreach(var s in All<NavMeshSurface>())s.enabled=false;
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(r=>r.transform!=preserved&&r.GetComponentInChildren<PlayerScript>(true)==null&&r.GetComponentInChildren<NPCController>(true)==null&&r.GetComponentInChildren<Canvas>(true)==null&&r.GetComponentInChildren<GameManager>(true)==null&&r.GetComponentInChildren<Camera>(true)==null&&r.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true)==null&&r.GetComponentInChildren<PauseScript>(true)==null).ToArray()){
                if(root.GetComponentsInChildren<Renderer>(true).Any()||root.GetComponent<NavMeshSurface>()!=null||root.GetComponent<Light>()!=null||root.GetComponent<BodyHidingSpot>()!=null)root.transform.SetParent(preserved,true);
            }
        }preserved.gameObject.SetActive(false);
        world=Group(World,null);solid=Group("Navigation / collision and purposeful cover",world);dressing=Group("Dressing / noncolliding terrain and debris",world);dressing.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        var stone=Material("Weathered limestone",new Color(.42f,.43f,.41f));var soil=Material("Valley scrub",new Color(.19f,.24f,.23f));var asphalt=Material("Worn asphalt",new Color(.19f,.22f,.26f));
        var vs=new List<Vector3>();var ts=new List<int>();
        void Tri(Vector3 a,Vector3 b,Vector3 c){int n=vs.Count;vs.Add(a);vs.Add(b);vs.Add(c);ts.Add(n);ts.Add(n+1);ts.Add(n+2);}
        for(int x=-420;x<420;x+=12)for(int z=-420;z<420;z+=12){var a=new Vector3(x,Height(x,z),z);var b=new Vector3(x+12,Height(x+12,z),z);var c=new Vector3(x,Height(x,z+12),z+12);var d=new Vector3(x+12,Height(x+12,z+12),z+12);Tri(a,c,b);Tri(b,c,d);}
        MeshObject("Continuous asymmetric valley / no exposed foundation edges",dressing,Mesh("WindpipeValley",vs,ts),soil);
        // A single low cost walkable apron, visually overlaid with broken paving.
        var apron=Fit("SM_Generic_Ground_01",solid,new Vector3(0,-.3f,0),new Vector3(122,.6f,116));apron.name="Connected courtyard and perimeter approaches";foreach(var r in apron.GetComponentsInChildren<Renderer>())r.sharedMaterial=Material("Courtyard worn stone",new Color(.39f,.39f,.36f));apron.layer=LayerMask.NameToLayer("Clickable");foreach(var t in apron.GetComponentsInChildren<Transform>())t.gameObject.layer=apron.layer;
        vs=new List<Vector3>();ts=new List<int>();
        for(int i=0;i<80;i++){float t=i/79f;float angle=Mathf.Lerp(-37,138,t)*Mathf.Deg2Rad;var p=new Vector3(Mathf.Sin(angle)*80,-.02f,Mathf.Cos(angle)*69);var q=new Vector3(Mathf.Sin(angle)*92,-.02f,Mathf.Cos(angle)*81);if(i>0){var angle0=Mathf.Lerp(-37,138,(i-1)/79f)*Mathf.Deg2Rad;var p0=new Vector3(Mathf.Sin(angle0)*80,-.02f,Mathf.Cos(angle0)*69);var q0=new Vector3(Mathf.Sin(angle0)*92,-.02f,Mathf.Cos(angle0)*81);Tri(p0,q0,p);Tri(q0,q,p);}}
        MeshObject("Winding valley road / wraps the eastern perimeter",dressing,Mesh("WindpipeRoad",vs,ts),asphalt);
        var random=new System.Random(317);var scenic=Group("Layered mountain ridges and pine woodland",dressing);
        for(int i=0;i<22;i++){float a=i*Mathf.PI*2/22;float x=Mathf.Cos(a)*(175+i%3*20),z=Mathf.Sin(a)*(165+i%4*17);Fit("SM_Generic_Mountains_Grass_01",scenic,new Vector3(x,14+i%5*5,z),new Vector3(120,30+i%4*9,100),i*73,false);}
        for(int i=0;i<180;i++){float a=i*Mathf.PI*2/180;float distance=1+(float)random.NextDouble()*1.4f;float x=Mathf.Cos(a)*(80+distance*25),z=Mathf.Sin(a)*(70+distance*32);float h=Height(x,z);Fit(i%7==0?"SM_Generic_TreeDead_01":"SM_Env_Tree_01",scenic,new Vector3(x,h+5+i%4,z),new Vector3(6+i%3,10+i%4*2,6+i%3),random.Next(360),false);}
        for(int i=0;i<65;i++){float a=i*Mathf.PI*2/65;var p=new Vector3(Mathf.Cos(a)*(104+i%3*10),0,Mathf.Sin(a)*(97+i%4*7));p.y=Height(p.x,p.z);Fit("SM_Env_Rock_03",scenic,p+Vector3.up*(2+i%3),new Vector3(12+i%4*3,5+i%3*3,11+i%5),i*79,false);}
        var walls=Group("Ruined limestone perimeter / entry and service breach",solid);
        for(int i=0;i<24;i++){float x=-57+i*5;if(Mathf.Abs(x)>7)Wall(x,49,5,0,i);Wall(x,-48,5,0,i+1);}
        for(int i=0;i<19;i++){float z=-45+i*5;if(z<7||z>20)Wall(-59,z,5,90,i);Wall(59,z,5,90,i+2);}
        void Wall(float x,float z,float length,float yaw,int i){Fit(i%4==0?"SM_Prop_BaseWall_Broken_02":"SM_Prop_BaseWall_Broken_01",walls,new Vector3(x,1.4f,z),new Vector3(length,2.8f+i%3*.35f,1),yaw);}
        // Two broken piers and a retained arch silhouette frame the ground exit.
        Fit("SM_Bld_Village_Wall_Gate_01",dressing,new Vector3(0,3.4f,49),new Vector3(15,6.8f,2),0,false);
        var industry=Group("Industrial backdrop / fuel and gas transfer",solid);
        Fit("SM_Prop_Pipeline_Tank_01",industry,new Vector3(-39,7,-31),new Vector3(16,14,16));Fit("SM_Prop_Pipeline_Tank_01",industry,new Vector3(-19,7,-34),new Vector3(15,14,15));
        Fit("SM_Bld_OilTower_01",industry,new Vector3(-6,14,-39),new Vector3(10,28,10));
        Fit("SM_Bld_GasTower_01",industry,new Vector3(10,8,-34),new Vector3(13,16,13));Fit("SM_Bld_GasTower_Destroyed_01",industry,new Vector3(27,7,-35),new Vector3(13,14,13));
        for(int i=0;i<6;i++)Fit("SM_Bld_GasTower_Pipe_01",dressing,new Vector3(-37+i*11,3,-22),new Vector3(11,3,4),0,false);
        for(int i=0;i<12;i++)Fit("SM_Prop_WireFence_01",dressing,new Vector3(-53+i*7.7f,1.5f,-20),new Vector3(7.5f,3,.3f),0,false);
        // Open ruined shells use their native mesh colliders, so their interiors stay useful.
        Ruin("Western customs house / long covered approach","SM_Bld_Village_House_07_Destroyed",new Vector3(-42,0,4),new Vector3(23,12,24),90);
        Ruin("Front service ruin / insertion cover","SM_Bld_Village_House_03_Destroyed",new Vector3(-44,0,33),new Vector3(16,8,14),180);
        Ruin("Eastern records office","SM_Bld_Village_House_02_Destroyed",new Vector3(41,0,-9),new Vector3(22,9,20),180);
        Ruin("Northern dispatch ruin","SM_Bld_Village_House_01_Destroyed",new Vector3(43,0,-32),new Vector3(17,10,16),0);
        Fit("SM_Prop_GuardTower_01",solid,new Vector3(45,7,27),new Vector3(11,14,11),180);
        Fit("SM_Prop_GuardTower_01",solid,new Vector3(-52,7,-22),new Vector3(9,14,9),90);
        // The truck and exchange shelter occupy the clear centre, as in the reference.
        Fit("SM_Veh_Truck_01",solid,new Vector3(-10,2.5f,0),new Vector3(13,5,6),90);
        Fit("SM_Bld_Tent_Shelter_01",dressing,new Vector3(1,4,-5),new Vector3(20,8,12),0,false);
        Fit("SM_Bld_CamoNet_Tent_01",dressing,new Vector3(7,3.8f,-20),new Vector3(23,7.6f,12),0,false);
        Prop("SM_Prop_Generator_Small_01",solid,new Vector3(-1,0,15),25,1.4f);
        Prop("SM_Veh_Car_Destroyed_01",solid,new Vector3(35,0,29),-20,1.2f);
        var crates=Group("Distributed cover / cargo islands",solid);
        foreach(var p in new[]{new Vector3(-25,0,24),new Vector3(-25,0,4),new Vector3(-20,0,-8),new Vector3(19,0,18),new Vector3(26,0,-2),new Vector3(22,0,-13),new Vector3(2,0,29),new Vector3(-14,0,34),new Vector3(37,0,14),new Vector3(-47,0,-13),new Vector3(12,0,-10)}){
            for(int i=0;i<3;i++)Prop("SM_Prop_Crate_Large_01",crates,p+new Vector3(i*1.8f,0,0),i*7,1.6f);Prop("SM_Prop_Barrel_01",crates,p+Vector3.back*2,0,1.1f);Fit("SM_Prop_Barricade_01",crates,p+new Vector3(1,1,3),new Vector3(6,2,1),p.x>0?-20:20);
        }
        var props=Group("Story furnishings / dispatch tables and abandoned cargo",dressing);
        foreach(var p in new[]{new Vector3(1,0,-6),new Vector3(9,0,-22),new Vector3(-42,0,5),new Vector3(42,0,-9)}){Prop("SM_Prop_Desk_01",props,p,0,1.5f,false);Prop("SM_Prop_Radio_01",props,p+new Vector3(.5f,1.5f,0),13,1,false);Prop("SM_Prop_Book_Open_01",props,p+new Vector3(-.4f,1.5f,0),-13,1,false);}
        var debris=Group("Cracked paving / noncolliding papers cardboard and rubble",dressing);
        for(int i=0;i<155;i++){float x=-54+(float)random.NextDouble()*108,z=-44+(float)random.NextDouble()*87;if(i%4==0)Prop("SM_Prop_Rubbish_Papers_01",debris,new Vector3(x,.025f,z),random.Next(360),.6f+i%3*.3f,false);else if(i%4==1)Prop("SM_Generic_Small_Rocks_01",debris,new Vector3(x,.025f,z),random.Next(360),.8f,false);else Prop("SM_Generic_Grass_Patch_02",debris,new Vector3(x,.015f,z),random.Next(360),1.2f,false);}
        vs=new List<Vector3>();ts=new List<int>();for(int i=0;i<230;i++){float x=-55+(float)random.NextDouble()*110,z=-45+(float)random.NextDouble()*90;float a=(float)random.NextDouble()*Mathf.PI*2;var p=new Vector3(x,.035f,z);var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.5f+(float)random.NextDouble()*2.5f);Tri(p,p+d+Vector3.right*.055f,p+d);}
        MeshObject("Cracks / worn pavement fissures",debris,Mesh("WindpipeCracks",vs,ts),Material("Pavement cracks",new Color(.12f,.13f,.13f)));
        // Brush stays outside observation sightlines and all required interaction approaches.
        for(int i=0;i<100;i++){float a=i*Mathf.PI*2/100;var p=new Vector3(Mathf.Cos(a)*(65+i%3*4),0,Mathf.Sin(a)*(57+i%4*3));Prop("SM_Env_Bush_02",dressing,p,random.Next(360),1+i%3*.25f,false);}
        foreach(var child in scenic.Cast<Transform>())if(child.GetComponent<LODGroup>()==null){var rs=child.GetComponentsInChildren<Renderer>();if(rs.Length>0){var lod=child.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.025f,rs),new LOD(.008f,Array.Empty<Renderer>())});lod.RecalculateBounds();}}
        Lighting();AddConcealment();Bake();Patrols(guards);BuildMission(player,guards);Save();RefineVisuals();
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));
    }
    static void Ruin(string label,string prefab,Vector3 p,Vector3 size,float yaw)
    {
        var go=Fit(prefab,solid,p+Vector3.up*(size.y/2),size,yaw,false);go.name=label;
        foreach(var m in go.GetComponentsInChildren<MeshFilter>()){var c=m.gameObject.AddComponent<MeshCollider>();c.sharedMesh=m.sharedMesh;}
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.24f,.31f,.44f);RenderSettings.ambientEquatorColor=new Color(.2f,.25f,.33f);RenderSettings.ambientGroundColor=new Color(.09f,.11f,.14f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.0025f;
        var moon=Group("Cool moonlight",world).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.color=new Color(.55f,.69f,1);moon.intensity=.65f;moon.transform.rotation=Quaternion.Euler(48,-35,0);moon.shadows=LightShadows.Soft;RenderSettings.sun=moon;
        foreach(var p in new[]{new Vector3(0,5,-4),new Vector3(-42,6,5),new Vector3(41,5,-9),new Vector3(43,5,-32),new Vector3(45,11,27),new Vector3(-52,11,-22),new Vector3(-30,9,-22),new Vector3(8,6,-22),new Vector3(0,5,48)})Light(p,true,15);
        foreach(var p in new[]{new Vector3(-49,9,-10),new Vector3(32,9,8),new Vector3(17,11,-34)}){Prop("SM_Prop_Street_Light_01",dressing,p-Vector3.up*9,180,1.2f,false);Light(p,false,22);}
    }
    static void Light(Vector3 p,bool warm,float range){var l=Group(warm?"Warm worklight":"Cool exterior pool",world).gameObject.AddComponent<Light>();l.transform.position=p;l.type=LightType.Point;l.color=warm?new Color(1,.64f,.29f):new Color(.57f,.78f,1);l.intensity=warm?18:10;l.range=range;l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;}
    static void AddConcealment()
    {
        int index=0;foreach(var p in new[]{new Vector3(-55,0,43),new Vector3(-30,0,30),new Vector3(-38,0,-15),new Vector3(-10,0,-17),new Vector3(23,0,32),new Vector3(49,0,13),new Vector3(31,0,-23),new Vector3(4,0,33)}){
            var container=Prop("BodyHideSupplyCrate",solid,p,0,1,false);var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve("BodyHidingSpot")),container.transform);go.transform.localPosition=Vector3.zero;go.name="Windpipe concealment / "+(++index);var spot=go.GetComponent<BodyHidingSpot>();var so=new SerializedObject(spot);so.FindProperty("concealer").objectReferenceValue=container.transform;((Transform)so.FindProperty("storageAnchor").objectReferenceValue).localPosition=new Vector3(0,.288f,0);((Transform)so.FindProperty("removalAnchor").objectReferenceValue).localPosition=new Vector3(0,.288f,2);so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    static void Bake()
    {
        foreach(var s in All<NavMeshSurface>())s.RemoveData();surface=solid.GetComponent<NavMeshSurface>()??solid.gameObject.AddComponent<NavMeshSurface>();surface.enabled=true;surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.18f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));var blockers=NavigationBlockers();try{Physics.SyncTransforms();surface.BuildNavMesh();}finally{Object.DestroyImmediate(blockers);}Require(surface.navMeshData!=null,"Windpipe NavMesh bake required.");var data=surface.navMeshData;var path=Folder+"/WindpipeNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
    }
    static Vector3 Floor(Vector3 p,float radius=4)
    {
        if(HasRelief)p.y=GroundElevation(p.x,p.z);
        Require(NavMesh.SamplePosition(Insertion,out var start,2,NavMesh.AllAreas),"Insertion must occupy the connected floor");var path=new NavMeshPath();
        foreach(float r in new[]{0f,.75f,1.5f,3f,5f})for(int i=0;i<(r==0?1:12);i++){
            var candidate=p+new Vector3(Mathf.Cos(i*Mathf.PI/6)*r,0,Mathf.Sin(i*Mathf.PI/6)*r);
            if(NavMesh.SamplePosition(candidate,out var hit,.8f,NavMesh.AllAreas)&&Mathf.Abs(hit.position.y-p.y)<1&&NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return hit.position;
        }
        throw new InvalidOperationException("Missing connected ground floor at "+p);
    }
    static void Patrols(NPCController[] guards)
    {
        var group=Group("Retained enemy identities / new patrol circuits",world);
        Vector3[][] routes={new[]{new Vector3(-18,0,20),new Vector3(-17,0,7),new Vector3(-29,0,-12),new Vector3(-34,0,20)},new[]{new Vector3(19,0,24),new Vector3(30,0,21),new Vector3(31,0,1),new Vector3(15,0,5)},new[]{new Vector3(-4,0,-13),new Vector3(16,0,-13),new Vector3(20,0,-3),new Vector3(10,0,7)},new[]{new Vector3(46,0,38),new Vector3(54,0,18),new Vector3(53,0,-4),new Vector3(34,0,31)},new[]{new Vector3(-43,0,40),new Vector3(-54,0,25),new Vector3(-54,0,17),new Vector3(-36,0,32)},new[]{new Vector3(-48,0,-17),new Vector3(-48,0,-28),new Vector3(-7,0,-19),new Vector3(-19,0,-16)},new[]{new Vector3(32,0,-18),new Vector3(53,0,-18),new Vector3(52,0,-40),new Vector3(34,0,-42)},new[]{new Vector3(4,0,23),new Vector3(14,0,28),new Vector3(18,0,38),new Vector3(-7,0,37)}};
        for(int i=0;i<guards.Length;i++){var g=guards[i];for(var t=g.transform;t!=null;t=t.parent)t.gameObject.SetActive(true);g.enabled=true;var ws=new List<Waypoint>();foreach(var p in routes[i%routes.Length]){var t=Group("Patrol "+(i+1),group);t.position=Floor(p+new Vector3(i/8*2,0,i/8*3));var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=3+i%3;ws.Add(w);}g.waypoints=ws.ToArray();var a=g.GetComponent<NavMeshAgent>();g.transform.position=ws[0].transform.position+Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);g.transform.rotation=Quaternion.LookRotation(ws[1].transform.position-ws[0].transform.position);var f=g.GetComponent<FieldOfView>();if(f!=null){f.obstacleMask|=1;f.sightHeight=1.6f;}}
    }
    static partial void BuildMission(PlayerScript player,NPCController[] guards);
    static void Polish()
    {
        Open();world=All<Transform>().Single(t=>t.name==World);solid=world.Cast<Transform>().Single(t=>t.name=="Navigation / collision and purposeful cover");dressing=world.Cast<Transform>().Single(t=>t.name=="Dressing / noncolliding terrain and debris");font=All<TMPro.TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        var cover=All<BodyHidingSpot>().Single(s=>s.isActiveAndEnabled&&s.name=="Windpipe concealment / 3").Concealer;var p=cover.position;cover.position=new Vector3(-38,p.y,-15);
        foreach(var go in dressing.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterials.Any(m=>m!=null&&m.name=="Courier red case")).Select(r=>PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject)).Where(g=>g!=null).Distinct().ToArray())Object.DestroyImmediate(go);
        BuildMission(All<PlayerScript>().Single(),All<NPCController>());Save();File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",world.GetComponentsInChildren<Transform>(true).Select(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).Where(s=>!string.IsNullOrEmpty(s)).Concat(assets).Distinct().OrderBy(s=>s)));Validate();CaptureFinal();
    }
    static void ReviewTrees()
    {
        Open();var group=Group("Temporary tree review",null);try{int i=0;foreach(var name in new[]{"SM_Generic_Tree_01","SM_Generic_Tree_02","SM_Generic_Tree_03","SM_Generic_Tree_04","SM_Env_Tree_03"}){Fit(name,group,new Vector3(3000+i*12,6,0),new Vector3(7,12,7),0,false);i++;}Capture("tree-review",new Vector3(3024,18,67),new Vector3(3024,5,0),true,18);}finally{Object.DestroyImmediate(group.gameObject);}
    }
    static partial void CaptureFinal(){if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)Open();Capture("after-overhead",new Vector3(55,105,165),new Vector3(0,2,-8),true,52);Capture("after-exchange",new Vector3(37,29,42),Exchange+Vector3.up*2);Capture("after-west-route",new Vector3(-29,9,31),Exchange+Vector3.up);Capture("after-industry",new Vector3(-47,25,10),new Vector3(-15,7,-32));Capture("after-road",new Vector3(28,16,88),new Vector3(15,4,0));}
}
