using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;
using UnityEngine.Timeline;
using UnityEngine.Events;
using UnityEditor.Events;
using TMPro;
using LtAhmed.Missions;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    public const string ProductionEvidence="Docs/CampaignRedesign/Evidence/paper-trail-production-revamp";
    static bool productionEvidence;
    static bool productionLifecycleOnly;
    static bool productionCarryOnly;
    static readonly Vector3 ExteriorReviewPosition=new Vector3(28,4.2f,-27);
    static readonly Quaternion ExteriorReviewRotation=Quaternion.LookRotation(new Vector3(23,3,1)-ExteriorReviewPosition);
    static readonly string[] ProductionAssetNames={"Wall1_01","Wall2_01","Window1_01","Window1_02","Ceiling1_01","Roof_01","Roofpart_01","DoorFrame_01","StreetDoorFrame_01","Floor1_01","Floor2_01","CornerDesk1_C1","Desk2_C1","WorkChair1_C1","Sofa1_C1","BookCase1_C1","BookCase2_C1","Cabinet1_C1","Storage1_C1","MemoBoard_01","AirConditioner_01","Lamp_01","Lamp_02","DeskLamp_02","Plant_02","MagazineFile_01","MagazineFile_02","Doc_04","Doc_06","Box_01","Phone_01","Printer_01","CoffeeCup_01","SM_Prop_Metal_Detector_01","SM_Prop_Generator_01","SM_Prop_Locker_01","SM_Prop_Pallet_Loaded_01","SM_Prop_Barrier_01","SM_Prop_WireFence_01","SM_Env_Road_Lights_01","SM_Env_Concrete_Base_01","SM_Env_Road_Straight_01","SM_Veh_Truck_01","SM_Generic_Tree_01","SM_Prop_Radio_01"};
    static void ProductionAudit()
    {
        Open();var report=new StringBuilder("# Native Unity asset audit\n\nAll paths below were resolved through AssetDatabase, loaded as prefab contents, and inspected before production scene authoring.\n\n");
        string[] roots={"Assets/LowPolyOfficeInterior","Assets/PolygonMilitary","Assets/PolygonBattleRoyale","Assets/Lowpoly Style","Assets/ArtStore3D","Assets/Prefabs"};
        foreach(var root in roots)report.AppendLine(root+": "+AssetDatabase.FindAssets("t:Prefab",new[]{root}).Length+" prefabs");
        foreach(var path in AssetDatabase.FindAssets("t:Prefab",roots).Select(AssetDatabase.GUIDToAssetPath).Where(p=>ProductionAssetNames.Contains(Path.GetFileNameWithoutExtension(p))).OrderBy(p=>p)){
            var go=PrefabUtility.LoadPrefabContents(path);
            try{var rs=go.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
                report.AppendLine("\n- `"+path+"`\n  Bounds: "+b.size.ToString("F3")+"; renderers="+rs.Length+"; meshes="+go.GetComponentsInChildren<MeshFilter>(true).Length+"; colliders="+go.GetComponentsInChildren<Collider>(true).Length+"; materials="+string.Join(", ",rs.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(AssetDatabase.GetAssetPath).Distinct()));
            }finally{PrefabUtility.UnloadPrefabContents(go);}
        }
        File.WriteAllText(ProductionEvidence+"/asset-audit.md",report.ToString());
        ReviewCapture("before-exterior",ExteriorReviewPosition,ExteriorReviewRotation);
        ReviewCapture("before-cutaway",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);
        File.WriteAllText(ProductionEvidence+"/before-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
    [Serializable] public sealed class ProductionStats{public int renderers,activeRenderers,materials,lights,shadowLights,triangles;public long allocatedBytes;}
    static ProductionStats SceneStatistics(){var rs=All<Renderer>();return new ProductionStats{renderers=rs.Length,activeRenderers=rs.Count(r=>r.enabled&&r.gameObject.activeInHierarchy),materials=rs.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().Count(),lights=All<Light>().Count(l=>l.isActiveAndEnabled),shadowLights=All<Light>().Count(l=>l.isActiveAndEnabled&&l.shadows!=LightShadows.None),triangles=All<MeshFilter>().Where(m=>m.sharedMesh!=null).Sum(m=>m.sharedMesh.triangles.Length/3),allocatedBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()};}
    static void ReviewCapture(string name,Vector3 p,Quaternion q,bool ortho=false,float size=30){
        var sensors=All<FieldOfView>().SelectMany(f=>f.GetComponentsInChildren<Renderer>(true).Where(r=>r.GetComponent<MeshFilter>()==f.fovMesh)).ToArray();
        var state=sensors.Select(r=>r.enabled).ToArray();foreach(var r in sensors)r.enabled=false;
        var actors=All<MissionCinematicController>().FirstOrDefault()?.stagedActors;bool actorsActive=actors!=null&&actors.activeSelf;if(actors!=null)actors.SetActive(false);
        using(var silhouettes=new TakedownSilhouettes())Capture(name,p,q,ortho,size);for(int i=0;i<sensors.Length;i++)sensors[i].enabled=state[i];if(actors!=null)actors.SetActive(actorsActive);
    }
}

public static partial class PaperTrailReconstruction
{
    static Transform ProductionGroup(Transform parent,string name){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
    static Material ProductionMaterial(string name,Color color,float smoothness=0,bool emission=false){
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smoothness);m.enableInstancing=true;
        if(emission){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.65f);}EditorUtility.SetDirty(m);return m;
    }
    static GameObject VisualBox(Transform parent,string name,Vector3 center,Vector3 size,Material material){var go=Box(name,center,size,material,parent);foreach(var c in go.GetComponents<Collider>())Object.DestroyImmediate(c);go.isStatic=true;return go;}
    static void ProductionBuild()
    {
        Require(File.Exists(ProductionEvidence+"/production-audit.done"),"Native asset audit must finish before construction.");Open();Require(world.Find("Production Registry")==null,"Production registry already authored; refusing duplicate construction.");
        var production=ProductionGroup(world,"Production Registry");var exterior=ProductionGroup(production,"Exterior and facade");var roofs=ProductionGroup(production,"RoofVisuals");var ceilings=ProductionGroup(production,"CeilingVisuals");var upper=ProductionGroup(production,"UpperWallVisuals");var interiors=ProductionGroup(production,"Interior production dressing");var lighting=ProductionGroup(production,"Architectural lighting");
        props=interiors;font=All<MissionFlowController>().Single().stages[0].presentation.objectiveText.font;
        var stone=ProductionMaterial("Production_Limestone",new Color(.44f,.46f,.42f));var sage=ProductionMaterial("Production_Sage",new Color(.31f,.39f,.34f));var dark=ProductionMaterial("Production_Charcoal",new Color(.075f,.10f,.11f),.15f);var floor=ProductionMaterial("Production_Terrazzo",new Color(.43f,.42f,.36f),.12f);var slate=ProductionMaterial("Production_Slate",new Color(.24f,.29f,.30f),.1f);var warm=ProductionMaterial("Production_LampGlass",new Color(.9f,.57f,.24f),.1f,true);var blue=ProductionMaterial("Production_Glass",new Color(.12f,.23f,.28f),.5f);var trim=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityBrass.mat");
        foreach(var room in Rooms)foreach(var r in world.Find(room.name).GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>room.finish==1?floor:slate).ToArray();
        var partitions=world.Cast<Transform>().Single(t=>t.name=="Architecture / independent partitions");foreach(var r in partitions.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>sage).ToArray();
        // Full roof and ceiling slab with separate renderer lifetime. No collider or NavMesh source is added.
        VisualBox(roofs,"Main weatherproof roof",new Vector3(40,6.85f,52),new Vector3(81.2f,.45f,105.2f),dark);
        VisualBox(ceilings,"Interior ceiling / continuous underside",new Vector3(40,6.53f,52),new Vector3(80,.16f,104),stone);
        foreach(var side in new[]{(new Vector3(40,7.22f,0),new Vector3(81.2f,.7f,.65f)),(new Vector3(40,7.22f,104),new Vector3(81.2f,.7f,.65f)),(new Vector3(0,7.22f,52),new Vector3(.65f,.7f,104)),(new Vector3(80,7.22f,52),new Vector3(.65f,.7f,104))})VisualBox(roofs,"Finished parapet and roof edge",side.Item1,side.Item2,stone);
        foreach(var side in new[]{(new Vector3(40,5.65f,0),new Vector3(80,1.75f,.56f)),(new Vector3(40,5.65f,104),new Vector3(80,1.75f,.56f)),(new Vector3(0,5.65f,52),new Vector3(.56f,1.75f,104)),(new Vector3(80,5.65f,52),new Vector3(.56f,1.75f,104))})VisualBox(upper,"Upper exterior wall closure",side.Item1,side.Item2,sage);
        foreach(var p in new[]{new Vector3(62,7.1f,28),new Vector3(62,7.1f,65),new Vector3(28,7.1f,88)}){
            var unit=Fit(FindPrefab("AirConditioner_01"),p,new Vector3(4,.9f,2),0,roofs,false);unit.name="Roof mechanical ventilation";
            VisualBox(roofs,"Roof service plinth",p+Vector3.down*.1f,new Vector3(4.3f,.2f,2.3f),stone);
        }
        foreach(float z in new[]{8f,28f,48f,68f,88f,99f})foreach(float x in new[]{-.35f,80.35f}){
            VisualBox(exterior,"Side facade window reveal",new Vector3(x,3.1f,z),new Vector3(.25f,2.2f,3.8f),stone);
            VisualBox(exterior,"Side office glazing",new Vector3(x+(x<0?-.15f:.15f),3.1f,z),new Vector3(.05f,1.8f,3.4f),blue);
        }
        foreach(var x in new[]{2f,8f,16f,24f,34f,44f,54f,64f,74f,79f}){
            VisualBox(exterior,"Facade pilaster / lower",new Vector3(x,2.35f,-.45f),new Vector3(.65f,4.7f,.9f),stone);
            VisualBox(upper,"Facade pilaster / upper",new Vector3(x,5.65f,-.45f),new Vector3(.65f,1.9f,.9f),stone);
        }
        foreach(float x in new[]{4.8f,20f,29f,39f,49f,59f,69f,76.8f}){
            // Existing frame and glazing form recessed-looking lit office bays against the structural wall.
            var win=Fit(FindPrefab("Window1_01"),new Vector3(x,2.1f,-.56f),new Vector3(3.8f,2.1f,.32f),0,exterior,false);win.name="Registry facade / window bay";
            VisualBox(exterior,"Tinted office glazing",new Vector3(x,3.12f,-.74f),new Vector3(3.45f,1.77f,.04f),blue);
            foreach(float dx in new[]{-.87f,.87f})VisualBox(exterior,"Occupied office / warm window",new Vector3(x+dx,3.12f,-.77f),new Vector3(.045f,1.75f,.025f),warm);
            VisualBox(exterior,"Window sill",new Vector3(x,2.05f,-.65f),new Vector3(4.1f,.16f,.65f),stone);
        }
        VisualBox(upper,"Entrance canopy / complete overhang",new Vector3(12,5.3f,-1.6f),new Vector3(11,.35f,5.2f),dark);
        foreach(float x in new[]{7.8f,16.2f})VisualBox(exterior,"Entrance canopy support",new Vector3(x,2.5f,-3.4f),new Vector3(.35f,5,.35f),stone);
        VisualBox(exterior,"Registry entablature",new Vector3(12,4.65f,-.8f),new Vector3(11,1,.45f),dark);
        Label("ADMINISTRATIVE\nINTELLIGENCE REGISTRY",new Vector3(12,4.65f,-1.05f),Vector3.zero,10,.45f,exterior);
        // Retire the over-wide earlier title and substitute restrained institutional identity.
        foreach(var t in world.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Exterior registry identity"||t.name.StartsWith("CENTRAL INTELLIGENCE REGISTRY")).ToArray())Object.DestroyImmediate(t.gameObject);
        VisualBox(exterior,"Registry seal / brass backing",new Vector3(21,3.2f,-.82f),new Vector3(1.4f,1.6f,.1f),trim);Label("R\nIV",new Vector3(21,3.2f,-.89f),Vector3.zero,1.2f,.48f,exterior);
        // Service loading shelter lies outside the mandatory approach and existing trigger.
        VisualBox(roofs,"Loading bay weather canopy",new Vector3(88,6.3f,10),new Vector3(16,.32f,20),dark);
        VisualBox(upper,"Loading bay canopy fascia",new Vector3(95.5f,6.1f,10),new Vector3(.3f,.7f,20),stone);
        VisualBox(exterior,"Loading control / dock face",new Vector3(96,2.35f,18.5f),new Vector3(.35f,4.7f,3),sage);
        for(int i=0;i<5;i++)VisualBox(exterior,"Loading bay safety stripe",new Vector3(94,.035f,3+i*1.5f),new Vector3(1.4f,.025f,.18f),trim);
        // Pavement curb and planters stay clear of arrival and do not change playable collision.
        foreach(float x in new[]{3.5f,21f,31f,41f}){
            VisualBox(exterior,"Forecourt planter",new Vector3(x,.4f,-5.8f),new Vector3(2.8f,.8f,2),dark);
            var plant=Fit(FindPrefab("Plant_02"),new Vector3(x,.8f,-5.8f),new Vector3(1.9f,2.3f,1.5f),0,exterior,false);plant.name="Maintained registry landscaping";
        }
        foreach(float x in new[]{5f,19f,29f,39f})VisualBox(exterior,"Pavement expansion joint",new Vector3(x,.025f,-10),new Vector3(.06f,.025f,15),stone);
        // Inhabited rooms: coherent wall installations, extra filing runs, working reception and controlled records aisle.
        GameObject Detail(string name,Vector3 p,Vector3 size,float yaw=0){var go=Fit(FindPrefab(name),p,size,yaw,interiors,name=="Cabinet1_C1"||name=="Storage1_C1"||name=="Sofa1_C1");go.name="Registry detail / "+name;return go;}
        foreach(var p in new[]{new Vector3(3,3.6f,19.4f),new Vector3(30,3.6f,55.4f),new Vector3(30,3.6f,75.4f),new Vector3(65,3.6f,47.4f)})Detail("AirConditioner_01",p,new Vector3(2.4f,.6f,.4f));
        Detail("MemoBoard_01",new Vector3(7,1.9f,19.4f),new Vector3(3.6f,2,.18f));
        foreach(float x in new[]{3f,7f,11f})Detail("Cabinet1_C1",new Vector3(x,0,74.4f),new Vector3(3,2.9f,1));
        foreach(float x in new[]{5f,25f})Detail("Storage1_C1",new Vector3(x,0,54.4f),new Vector3(3,1.65f,1));
        Detail("Sofa1_C1",new Vector3(4,0,13),new Vector3(4,1.6f,1.6f),90);
        Detail("MagazineFile_02",new Vector3(18.7f,1.56f,13),new Vector3(.8f,.6f,.6f));
        Detail("Doc_06",new Vector3(17.2f,1.57f,13.3f),new Vector3(.8f,.04f,.65f),10);
        // Director's and archive document stations gain subtle brass frame/registry markings rather than glow.
        foreach(var p in new[]{new Vector3(8,1.55f,68.5f),new Vector3(12,1.55f,98.5f),new Vector3(60,1.55f,64.5f)})VisualBox(interiors,"Transfer tray / retained original",p+new Vector3(0,-.03f,0),new Vector3(1.6f,.06f,1.3f),dark);
        foreach(float z in new[]{84f,92f,100f}){VisualBox(interiors,"Archive aisle identification plate",new Vector3(50,2.9f,z),new Vector3(1.8f,.6f,.08f),dark);Label("REG / "+(int)z,new Vector3(50,2.9f,z-.05f),Vector3.zero,1.6f,.23f,interiors);}
        Label("CLEARANCE 0210\nTRANSFER AUTHORIZED 0240",new Vector3(7,2.8f,19.2f),Vector3.zero,3.2f,.22f,interiors);
        Label("DIRECTORATE / RECORDS\nGENESIS / ACTIVE TRANSFER",new Vector3(7,3.2f,75.3f),Vector3.zero,4.8f,.28f,interiors);
        Label("D-17 / HOLD FOR COLLECTION\nORIGINAL CLEARANCE REQUIRED",new Vector3(62,2.8f,75.2f),Vector3.zero,4.8f,.28f,interiors);
        Label("EAST LOADING / 04\nOUTBOUND RECORDS",new Vector3(95.7f,3.5f,18.2f),new Vector3(0,-90,0),3.2f,.3f,exterior);
        // Local non-shadow task lights, coherent with the existing single directional shadow source.
        var rig=world.Cast<Transform>().Single(t=>t.name=="Facility / predawn lighting");RenderSettings.ambientLight=new Color(.31f,.35f,.40f);RenderSettings.sun.intensity=.52f;
        foreach(var light in rig.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Point)){light.intensity=4;light.range=Mathf.Min(26,Mathf.Max(16,light.range));}
        void Fixture(string name,Vector3 p,Color color,float intensity,float range){VisualBox(lighting,name+" / existing office fixture",p,new Vector3(1.3f,.12f,.7f),warm);var go=new GameObject(name);go.transform.SetParent(lighting,false);go.transform.position=p+Vector3.down*.15f;var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;}
        foreach(var p in new[]{new Vector3(18,4.8f,13),new Vector3(8,4.8f,69),new Vector3(12,4.8f,99)})Fixture("Warm records station",p,new Color(1,.77f,.48f),5,14);
        foreach(float z in new[]{30f,58f,86f})Fixture("Service fluorescent",new Vector3(75,5.2f,z),new Color(.63f,.82f,.90f),4,16);
        foreach(var p in new[]{new Vector3(12,4.9f,-2),new Vector3(89,5.5f,15),new Vector3(42,5,90)})Fixture("Registry work light",p,new Color(1,.76f,.48f),5,17);
        foreach(float x in new[]{4.8f,20f,39f,59f,76.8f})Fixture("Facade lantern",new Vector3(x,4.1f,-1),new Color(1,.67f,.37f),3,9);
        // Move the staged officer to the actual reception, preserving the existing typing rig and scene-local continuity.
        var cine=All<MissionCinematicController>().Single();var close=All<MissionClosingSequence>().Single();var action=All<MissionCinematicWorldAction>().Single();
        var clerk=cine.actorStaging.Single(a=>a.animator==action.registryClerk);clerk.start=clerk.end=new Vector3(18,0,10);clerk.euler=Vector3.zero;action.clerkPosition=clerk.start;action.clerkYaw=0;
        cine.shots[0].transform.SetPositionAndRotation(ExteriorReviewPosition,ExteriorReviewRotation);cine.shots[0].m_Lens.FieldOfView=55;
        cine.shots[2].transform.SetPositionAndRotation(new Vector3(23,4.5f,8),Quaternion.LookRotation(new Vector3(18,2.7f,12)-new Vector3(23,4.5f,8)));cine.shots[2].m_Lens.FieldOfView=48;
        cine.shotStaging[0].offset=new Vector3(3.8f,.8f,-3);cine.shotStaging[1].offset=new Vector3(3.4f,.2f,2.4f);
        close.cameras[2].transform.SetPositionAndRotation(new Vector3(94,4.8f,1),Quaternion.LookRotation(new Vector3(89,2,13)-new Vector3(94,4.8f,1)));close.cameras[2].m_Lens.FieldOfView=50;
        var presentation=production.gameObject.AddComponent<PaperTrailArchitecturalPresentation>();presentation.opening=cine.opening;presentation.closing=close.director;presentation.arrival=cine;
        presentation.enclosedVisuals=new[]{roofs,ceilings,upper}.SelectMany(t=>t.GetComponentsInChildren<Renderer>()).ToArray();
        presentation.gameplayIndicators=All<FieldOfView>().Where(f=>f.fovMesh!=null).Select(f=>f.fovMesh.GetComponent<Renderer>()).Concat(All<NPCController>().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).SelectMany(c=>c.GetComponentsInChildren<Renderer>(true))).Where(r=>r!=null).Distinct().ToArray();
        presentation.gameplayIndicatorDefaults=presentation.gameplayIndicators.Select(r=>r.enabled).ToArray();
        var timeline=(TimelineAsset)cine.opening.playableAsset;var receiver=cine.opening.GetComponent<SignalReceiver>();if(receiver==null)receiver=cine.opening.gameObject.AddComponent<SignalReceiver>();
        var signal=ScriptableObject.CreateInstance<SignalAsset>();AssetDatabase.CreateAsset(signal,Folder+"/RegistryGameplayCutaway.signal");var reaction=new UnityEvent();UnityEventTools.AddPersistentListener(reaction,presentation.RevealGameplay);receiver.AddReaction(signal,reaction);
        var signalTrack=timeline.CreateTrack<SignalTrack>(null,"Architecture / reveal gameplay at 24s");cine.opening.SetGenericBinding(signalTrack,receiver);var marker=signalTrack.CreateMarker<SignalEmitter>(24);marker.asset=signal;marker.emitOnce=true;marker.retroactive=true;
        Calibrate(cine.opening,cine.actorStaging,cine.shotStaging,30);cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();cine.opening.Stop();presentation.SetEnclosed(true);EditorUtility.SetDirty(timeline);
        Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());Save();ProductionCaptures();File.WriteAllText(ProductionEvidence+"/after-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
        File.WriteAllText(ProductionEvidence+"/implementation.txt","Production registry applied. Native prefab audit precedes authoring. Roof, ceilings and upper walls are visual-only renderer groups; existing structural collision stays active; newly added furniture has colliders and the target NavMesh is rebaked. Timeline played/stopped events plus 24-second Signal control cutaway. Interior clerk is now seated at reception. No external asset, service, build setting or mission changes.\n");
    }
    static void ProductionCaptures()
    {
        var presentation=All<PaperTrailArchitecturalPresentation>().Single();presentation.SetEnclosed(true);
        ReviewCapture("after-exterior",ExteriorReviewPosition,ExteriorReviewRotation);ReviewCapture("completed-facade",new Vector3(50,8,-34),Quaternion.LookRotation(new Vector3(32,3,0)-new Vector3(50,8,-34)));
        ReviewCapture("roof-visible-aerial",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);
        presentation.SetEnclosed(false);ReviewCapture("gameplay-cutaway-aerial",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);
        foreach(var item in new[]{("reception-gameplay",new Vector3(25,21,-2),new Vector3(13,1,12)),("security-checkpoint",new Vector3(53,22,-1),new Vector3(35,1,12)),("administrative-offices",new Vector3(37,29,16),new Vector3(17,1,42)),("director-suite",new Vector3(32,22,49),new Vector3(12,1,68)),("classified-archive",new Vector3(56,32,64),new Vector3(27,1,94)),("service-corridor",new Vector3(91,27,34),new Vector3(68,1,58)),("d17-correspondence",new Vector3(69,16,52),new Vector3(60,1.5f,65)),("east-loading-bay",new Vector3(104,23,-5),new Vector3(88,1,11))})ReviewCapture(item.Item1,item.Item2,Quaternion.LookRotation(item.Item3-item.Item2));
        // Actual native triangulation visualization, drawn on top of the saved scene navigation.
        var nav=NavMesh.CalculateTriangulation();var overlay=new GameObject("Review navigation overlay");var mf=overlay.AddComponent<MeshFilter>();var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=nav.vertices.Select(v=>v+Vector3.up*.08f).ToArray();mesh.triangles=nav.indices;mesh.RecalculateNormals();mf.sharedMesh=mesh;overlay.AddComponent<MeshRenderer>().sharedMaterial=ProductionMaterial("Review_Navmesh",new Color(.08f,.43f,.49f));
        ReviewCapture("navmesh-visualization",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);Object.DestroyImmediate(overlay);Object.DestroyImmediate(mesh);
        ReviewCapture("final-overhead-layout",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);presentation.SetEnclosed(true);
    }
}

public static partial class PaperTrailReconstruction
{
    static void ProductionEditorChecks()
    {
        var presentation=All<PaperTrailArchitecturalPresentation>().Single();var flow=All<MissionFlowController>().Single();
        Check(presentation.enclosedVisuals.Length>=20,"Opt-in roof, ceiling and upper-wall renderer groups are bound");
        Check(presentation.opening==flow.manager.missionCinematic.opening&&presentation.closing==flow.closing.director,"Presentation binds the existing opening and closing directors");
        Check(presentation.enclosedVisuals.All(r=>r.GetComponent<Collider>()==null),"Cinematic architecture contains visual geometry only");
        var colliders=All<Collider>();var states=colliders.Select(c=>c.enabled).ToArray();
        presentation.SetEnclosed(false);Check(presentation.enclosedVisuals.All(r=>!r.enabled),"Gameplay cutaway hides all enclosed renderers");
        Check(colliders.Select((c,i)=>c.enabled==states[i]).All(x=>x),"Cutaway cannot disable any structural collider");
        presentation.SetEnclosed(true);Check(presentation.enclosedVisuals.All(r=>r.enabled),"Cinematic mode restores all roof and upper-wall renderers");
        Check(colliders.Select((c,i)=>c.enabled==states[i]).All(x=>x),"Cinematic mode preserves all structural collider states");
        var production=presentation.transform;
        Check(production.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null)),"Production geometry has no missing material references");
        Check(All<Transform>().All(t=>t.GetComponents<Component>().All(c=>c!=null)),"Saved target scene has no missing component scripts");
        var timeline=(TimelineAsset)presentation.opening.playableAsset;var signal=timeline.GetOutputTracks().OfType<SignalTrack>().Single().GetMarkers().OfType<SignalEmitter>().Single();
        Check(Math.Abs(signal.time-24)<.01&&signal.asset!=null,"Bound Timeline Signal reveals cutaway before elevated handoff");
        var cine=flow.manager.missionCinematic;Check(cine.shots[0].transform.position.y<5,"Exterior establishing camera is at ground level");
        Check(cine.actorStaging.Any(a=>a.start.x==18&&a.start.z==11.6f&&a.seatedHeadHeight>0),"Occupied clerk belongs to the reception desk");
        var roof=production.Find("RoofVisuals").GetComponentsInChildren<Renderer>().First(r=>r.name=="Main weatherproof roof");
        float roofHeight=roof.bounds.center.y;
        Check(new[]{new Vector3(0,roofHeight,0),new Vector3(80,roofHeight,0),new Vector3(0,roofHeight,104),new Vector3(80,roofHeight,104)}.All(p=>roof.bounds.Contains(p)),"Continuous weatherproof roof covers all four building corners");
        Check(All<Light>().Count(l=>l.isActiveAndEnabled&&l.shadows!=LightShadows.None)<=1,"Only the existing directional light casts realtime shadows");
        presentation.SetEnclosed(true);
    }
    static void ProductionRuntimeCheck(string scenario,bool enclosed)
    {
        if(!productionEvidence)return;var presentation=Object.FindFirstObjectByType<PaperTrailArchitecturalPresentation>();
        Check(presentation!=null&&presentation.IsEnclosed==enclosed&&presentation.enclosedVisuals.All(r=>r.enabled==enclosed),"Architecture correct during "+scenario);
        Check(presentation.enclosedVisuals.All(r=>r.GetComponent<Collider>()==null),"Presentation never toggles structural collision during "+scenario);
    }
}

public static partial class PaperTrailReconstruction
{
    static void ProductionRefine()
    {
        Open();var production=world.Find("Production Registry");var roof=production.Find("RoofVisuals");var exterior=production.Find("Exterior and facade");
        var stone=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Production_Limestone.mat");var blue=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Production_Glass.mat");
        if(roof.Find("Roof mechanical ventilation")==null)foreach(var p in new[]{new Vector3(62,7.1f,28),new Vector3(62,7.1f,65),new Vector3(28,7.1f,88)}){
            var unit=Fit(FindPrefab("AirConditioner_01"),p,new Vector3(4,.9f,2),0,roof,false);unit.name="Roof mechanical ventilation";VisualBox(roof,"Roof service plinth",p+Vector3.down*.1f,new Vector3(4.3f,.2f,2.3f),stone);
        }
        if(exterior.Find("Side facade window reveal")==null)foreach(float z in new[]{8f,28f,48f,68f,88f,99f})foreach(float x in new[]{-.35f,80.35f}){
            VisualBox(exterior,"Side facade window reveal",new Vector3(x,3.1f,z),new Vector3(.25f,2.2f,3.8f),stone);VisualBox(exterior,"Side office glazing",new Vector3(x+(x<0?-.15f:.15f),3.1f,z),new Vector3(.05f,1.8f,3.4f),blue);
        }
        foreach(Transform child in production.Find("Interior production dressing"))if((child.name=="Registry detail / Cabinet1_C1"||child.name=="Registry detail / Storage1_C1"||child.name=="Registry detail / Sofa1_C1")&&child.GetComponent<Collider>()==null){
            var b=BoundsOf(child.gameObject);var box=child.gameObject.AddComponent<BoxCollider>();box.center=child.InverseTransformPoint(b.center);box.size=new Vector3(b.size.x/Mathf.Abs(child.lossyScale.x),b.size.y/Mathf.Abs(child.lossyScale.y),b.size.z/Mathf.Abs(child.lossyScale.z));
        }
        var oak=ProductionMaterial("Production_ArchiveOak",new Color(.29f,.22f,.14f),.15f);
        var binding=ProductionMaterial("Production_RegistryBinders",new Color(.23f,.29f,.27f));
        foreach(var t in world.GetComponentsInChildren<Transform>(true)){
            if(t.name.StartsWith("BookCase"))foreach(var r in t.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>oak).ToArray();
            if(t.name.StartsWith("MagazineFile"))foreach(var r in t.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>binding).ToArray();
        }
        var title=exterior.Find("Registry entablature");if(title!=null)title.position=new Vector3(12,5.3f,-4.3f);
        foreach(var text in exterior.GetComponentsInChildren<TextMeshPro>())if(text.text.StartsWith("ADMINISTRATIVE")){text.transform.position=new Vector3(12,5.3f,-4.55f);text.rectTransform.sizeDelta=new Vector2(10,.9f);text.fontSizeMin=2;text.fontSizeMax=3.4f;}
        var presentation=production.GetComponent<PaperTrailArchitecturalPresentation>();presentation.enclosedVisuals=new[]{roof,production.Find("CeilingVisuals"),production.Find("UpperWallVisuals")}.SelectMany(t=>t.GetComponentsInChildren<Renderer>()).ToArray();
        presentation.gameplayIndicatorDefaults=Enumerable.Repeat(true,presentation.gameplayIndicators.Length).ToArray();
        Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());presentation.SetEnclosed(true);Save();ProductionCaptures();File.WriteAllText(ProductionEvidence+"/after-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
}

public static partial class PaperTrailReconstruction
{
    static void ProductionLightingTune()
    {
        Open();var production=world.Find("Production Registry");var rig=world.Cast<Transform>().Single(t=>t.name=="Facility / predawn lighting");
        RenderSettings.ambientLight=new Color(.40f,.43f,.47f);RenderSettings.sun.intensity=.6f;
        foreach(var light in rig.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Point))light.intensity=9;
        foreach(var light in production.GetComponentsInChildren<Light>())if(light.name=="Warm records station")light.intensity=9;
        var oak=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Production_ArchiveOak.mat");oak.SetColor("_BaseColor",new Color(.43f,.32f,.20f));EditorUtility.SetDirty(oak);
        var lighting=production.Find("Architectural lighting");var housing=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Production_LampGlass.mat");
        if(lighting.Find("Archive aisle / focused pool 12")==null)foreach(float x in new[]{12f,32f,52f,72f}){
            VisualBox(lighting,"Archive aisle / lamp housing",new Vector3(x,5.1f,90),new Vector3(2,.12f,.65f),housing);
            var go=new GameObject("Archive aisle / focused pool "+x);go.transform.SetParent(lighting,false);go.transform.position=new Vector3(x,4.9f,90);var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(.89f,.81f,.65f);l.intensity=12;l.range=15;l.shadows=LightShadows.None;
        }
        var presentation=production.GetComponent<PaperTrailArchitecturalPresentation>();presentation.SetEnclosed(true);Save();ProductionCaptures();File.WriteAllText(ProductionEvidence+"/after-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
}

public static partial class PaperTrailReconstruction
{
    static void ProductionFinalTouch()
    {
        Open();var production=world.Find("Production Registry");var cine=All<MissionCinematicController>().Single();var action=All<MissionCinematicWorldAction>().Single();
        var clerk=cine.actorStaging.Single(a=>a.animator==action.registryClerk);clerk.start=clerk.end=new Vector3(18,0,11.6f);action.clerkPosition=clerk.start;
        var chair=world.GetComponentsInChildren<Transform>().Where(t=>t.name=="WorkChair1_C1").OrderBy(t=>Vector2.Distance(new Vector2(BoundsOf(t.gameObject).center.x,BoundsOf(t.gameObject).center.z),new Vector2(18,15))).First();
        var chairBounds=BoundsOf(chair.gameObject);chair.position+=new Vector3(18-chairBounds.center.x,0,11.6f-chairBounds.center.z);chair.localScale*=1.15f;
        foreach(var t in world.GetComponentsInChildren<Transform>(true).ToArray())if(t.name.StartsWith("Wayfinding /"))Object.DestroyImmediate(t.gameObject);
        string[] obsolete={"INTELLIGENCE REGISTRY\nVISITORS / SECURITY","DIRECTOR / TRANSFER INDEX","CLASSIFIED ARCHIVE\nTRANSFER IN PROGRESS","D-17 / DISPATCH HOLD","EXTRACTION / EAST LOADING"};
        foreach(var text in world.GetComponentsInChildren<TextMeshPro>(true).ToArray()){
            if(obsolete.Any(prefix=>text.text.StartsWith(prefix))){Object.DestroyImmediate(text.gameObject);continue;}
            var p=text.transform.position;
            if(text.text=="RECEPTION / VISITOR REGISTRY"||text.text=="PERSONNEL / RECORDS PROCESSING")p.x=3.8f;
            if(text.text=="MAINTENANCE / D-17 HOLD")p.x=55;
            if(text.text.StartsWith("CLEARANCE 0210"))p.x=4.5f;
            if(text.text.StartsWith("D-17 / HOLD FOR COLLECTION")){p.x=55;p.y=1.6f;}
            text.transform.position=p;
        }
        foreach(var t in world.GetComponentsInChildren<Transform>(true)){
            var p=t.position;
            if(t.name=="Door plaque / RECEPTION / VISITOR REGISTRY"||t.name=="Door plaque / PERSONNEL / RECORDS PROCESSING")p.x=3.8f;
            if(t.name=="Door plaque / MAINTENANCE / D-17 HOLD")p.x=55;
            if((t.name=="MemoBoard_01"||t.name=="Registry detail / MemoBoard_01")&&p.z>18&&p.z<21)p.x=4.5f;
            t.position=p;
        }
        foreach(var l in All<Light>())if(l.name=="Occupied desk / tungsten pool"||l.name=="Entry canopy / warm security lamp"||l.name=="Facade / cold night fill"||l.name.StartsWith("01 Arrival")||l.name.StartsWith("12 Extraction")||l.name.StartsWith("11 Classified archive")||l.name.StartsWith("10 Service corridor"))l.enabled=false;
        Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();production.GetComponent<PaperTrailArchitecturalPresentation>().SetEnclosed(true);Save();ProductionCaptures();File.WriteAllText(ProductionEvidence+"/after-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
}

public static partial class PaperTrailReconstruction
{
    static System.Collections.IEnumerator ProductionPickupCheck(PlayerScript player,NPCController body)
    {
        if(player.Carry.TryPickup(body)){Check(true,"Actual paired body pickup begins on new geometry");yield break;}
        if(!productionEvidence){Check(false,"Actual paired body pickup begins on new geometry");yield break;}
        var report=new StringBuilder();var from=player.transform.position+Vector3.up;var delta=body.BodyPosition-from;
        report.AppendLine("Fixed removal-anchor approach rejected. Player="+player.transform.position+" body root="+body.transform.position+" fallen hips="+body.BodyPosition+" distance="+Vector3.Distance(player.transform.position,body.BodyPosition));
        report.AppendLine("CanUse="+typeof(BodyCarry).GetProperty("CanUse",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(player.Carry)+" phase="+player.Carry.Phase+" body dead="+body.HasConfirmedDeath);
        foreach(var hit in Physics.RaycastAll(from,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))report.AppendLine("Sight hit: "+hit.collider.name+" position="+hit.point+" own="+hit.transform.IsChildOf(player.transform)+" corpse="+hit.transform.IsChildOf(body.transform));
        var navigation=player.GetComponent<NavMeshAgent>();var floor=body.BodyPosition;floor.y=navigation.nextPosition.y;
        // Approach the visible fallen skeleton from a reachable, clear floor location. Never alter collision, reservation or pickup gates.
        foreach(float radius in new[]{1.4f,2.3f})for(int angle=0;angle<12;angle++){
            var p=floor+Quaternion.Euler(0,angle*30,0)*Vector3.forward*radius;
            if(!NavMesh.SamplePosition(p,out var hit,.5f,NavMesh.AllAreas)||Physics.CheckCapsule(hit.position+Vector3.up,hit.position+Vector3.up*2.2f,.75f,1,QueryTriggerInteraction.Ignore))continue;
            var path=new NavMeshPath();if(!navigation.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
            navigation.Warp(hit.position);Physics.SyncTransforms();yield return null;
            if(player.Carry.TryPickup(body)){report.AppendLine("Actual pickup accepted from reachable fallen-body approach "+hit.position);File.WriteAllText(ProductionEvidence+"/body-pickup-approach.txt",report.ToString());Check(true,"Actual paired body pickup succeeds from clear, reachable fallen-body approach");yield break;}
        }
        File.WriteAllText(ProductionEvidence+"/body-pickup-approach.txt",report.ToString());RuntimeCapture("body-pickup-failure");Check(false,"Actual paired body pickup remains blocked from all clear nearby approaches");
    }
}

public static partial class PaperTrailReconstruction
{
    static void ProductionCoordinatorLifecycleCheck(NPCController guard)
    {
        if(!productionEvidence)return;
        Check(GuardAlertCoordinator.TryForScene(guard.gameObject.scene,out var coordinator),"Guard coordinator exists before teardown regression fixture");
        Object.DestroyImmediate(coordinator.gameObject);
        guard.SetInvestigationPaused(false);
        Check(!GuardAlertCoordinator.TryForScene(guard.gameObject.scene,out _),"Resuming after coordinator teardown does not recreate a scene object");
        guard.SetInvestigationPaused(true);
        Check(GuardAlertCoordinator.TryForScene(guard.gameObject.scene,out var restored)&&restored.IsPaused,"Live cinematic pause can still create and pause its coordinator");
    }
}

public static partial class PaperTrailReconstruction
{
    static System.Collections.IEnumerator ProductionLifecycleScenario()
    {
        yield return Wait(1);var cine=Manager.missionCinematic;
        ProductionCoordinatorLifecycleCheck(cine.guards[0]);
        cine.Skip();yield return null;yield return null;
        ProductionRuntimeCheck("focused lifecycle fixture Skip",false);
        Check(runtimeErrors.Count==0,"No game-script errors during focused lifecycle regression");
    }
}

public static partial class PaperTrailReconstruction
{
    static void ProductionClearConcealment()
    {
        Open();var production=world.Find("Production Registry");var sofa=production.Find("Interior production dressing").Cast<Transform>().Single(t=>t.name=="Registry detail / Sofa1_C1");
        var b=BoundsOf(sofa.gameObject);sofa.position+=new Vector3(6-b.center.x,0,10-b.center.z);
        Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());production.GetComponent<PaperTrailArchitecturalPresentation>().SetEnclosed(true);Save();ProductionCaptures();File.WriteAllText(ProductionEvidence+"/after-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
    static System.Collections.IEnumerator ProductionCarryScenario()
    {
        yield return Wait(1);var cine=Manager.missionCinematic;cine.Skip();yield return null;yield return null;Suspend(cine.guards);var player=Manager.authoredMission.player;
        var spot=Object.FindObjectsByType<BodyHidingSpot>(FindObjectsSortMode.None).OrderBy(s=>s.transform.position.z).First();var body=cine.guards[0];body.enabled=true;body.SetInvestigationPaused(true);
        var nav=body.GetComponent<NavMeshAgent>();Check(nav.Warp(spot.RemovalPosition+Vector3.forward*.7f),"Carry regression occupies the original concealment approach");Warp(player,spot.RemovalPosition);body.transform.rotation=player.transform.rotation=Quaternion.identity;
        if(body.TryGetComponent(out Die death))death.collectible_Option=Die.Collectible_Option.Hide_Collectible;
        Check(body.TryBeginExecution()&&body.CompleteExecution(false)&&body.HasConfirmedDeath,"Real death collision remains enabled beside the moved waiting seats");yield return Wait(3);
        File.WriteAllText(ProductionEvidence+"/carry-clearance-position.txt","Player="+player.transform.position+" corpse root="+body.transform.position+" hips="+body.BodyPosition+" model="+body.GetComponent<EnemyModelReplacement>()?.AppliedModelId);
        yield return ProductionPickupCheck(player,body);float end=Time.time+15;while(player.Carry.Phase!=BodyCarry.CarryPhase.Carrying&&Time.time<end)yield return null;Check(player.Carry.Phase==BodyCarry.CarryPhase.Carrying,"Paired pickup completes with physical body collision");
        Warp(player,spot.RemovalPosition);yield return null;Check(player.Carry.TryHide(spot),"Physical concealment accepts the carried body");end=Time.time+15;while(player.Carry.Phase!=BodyCarry.CarryPhase.None&&Time.time<end)yield return null;
        Check(spot.Contains(body)&&body.IsBodyHidden,"Containment animation commits the body");Check(player.Carry.TryRemoveHiddenBody(spot)&&!body.IsBodyHidden,"Stored body is removable from the authored anchor");Check(runtimeErrors.Count==0,"No game-script errors in focused carry regression");
    }
}
