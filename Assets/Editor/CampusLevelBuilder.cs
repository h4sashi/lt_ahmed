using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CampusLevelBuilder
{
    const string Target = "Assets/Scenes/KEYBOARD KAMIKAZE 1.unity";
    public const string OutputFolder = "Assets/Scenes/KeyboardCampus";
    static Transform shell, furniture, details;
    static Material navy, amber, ivory, teal, charcoal;
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    public static readonly Vector3 Spawn = new Vector3(-20, 0, -26);
    // These points form the clear central route and the west-side flanking loop.
    public static readonly Vector3[] RouteChecks = {
        Spawn, P(-20,-18),P(-20,-12),P(-30,-5),P(-30,10),P(-23,18),P(-17,26),P(-11,26),
        P(-11,18),P(0,0),P(0,10),P(0,16),P(-4,19),P(7,20),P(13.5f,34),P(0,34),
        P(20,-20),P(32,-12),P(32,5),P(20,20),P(21,36),P(-30,33),P(-5,-30)
    };

    [MenuItem("Tools/Lt Ahmed/Campus/Rebuild Keyboard Kamikaze 1")]
    public static void BuildCampus()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before rebuilding the office.");
        if (SceneManager.GetActiveScene().path != Target)
            throw new InvalidOperationException("Open KEYBOARD KAMIKAZE 1 before rebuilding the office.");
        var scene = SceneManager.GetActiveScene();
        Directory.CreateDirectory(OutputFolder);
        AssetDatabase.Refresh();
        prefabs.Clear();
        var player = Find<PlayerScript>().Single();
        var guards = Find<NPCController>().Where(c=>c.gameObject.activeInHierarchy).OrderBy(c=>c.name).ToArray();
        if (guards.Length != 7) throw new InvalidOperationException("Expected the mission's seven active guards.");
        var manager = Find<GameManager>().Single();
        var score = Find<ScoreSystem>().Single();
        var missions = Find<MissionObjective>().OrderBy(c=>c.name).ToArray();
        var main = Find<Camera>().Single(c=>c.CompareTag("MainCamera"));
        // Retain the mission actors and HUD while replacing the world and its old navigation.
        var retained = new HashSet<string> {"Player","CANVASES","CAMERA SYSTEM","MANAGERS","Enemy","MissionObjective","ScoreSystem","EventSystem","Bar System Manager","Collectibles","Sound_Instance","--STATIC SOUND--","Campus currency service"};
        foreach (var root in scene.GetRootGameObjects())
            if (!retained.Contains(root.name)) Object.DestroyImmediate(root);
        foreach (var guard in Find<NPCController>())
            if (!guards.Contains(guard)) Object.DestroyImmediate(guard.gameObject);
        foreach(var timeline in Find<UnityEngine.Playables.PlayableDirector>()) timeline.enabled=false;
        foreach(var level in Find<LevelManager>()) level.enabled=false;
        foreach(var sky in Find<SkyboxManager>()) sky.enabled=false;
        foreach(Transform c in main.transform.parent.Cast<Transform>().ToArray())
            if(c!=main.transform) Object.DestroyImmediate(c.gameObject);
        foreach(var vol in Find<Volume>()) vol.enabled=false;
        UnityEditor.AI.NavMeshBuilder.ClearAllNavMeshes();

        var environment = new GameObject("KEYBOARD | Signals compound");
        if(Find<CurrencyManager>().Length==0) new GameObject("Campus currency service",typeof(CurrencyManager));
        shell = Group("01 Architecture",environment.transform);
        furniture = Group("02 Furniture and tactical cover",environment.transform);
        details = Group("03 Wayfinding and lighting",environment.transform);
        navy = MaterialAsset("Ink",new Color(.055f,.10f,.15f));
        charcoal = MaterialAsset("Charcoal",new Color(.17f,.21f,.23f));
        amber = MaterialAsset("Amber",new Color(1f,.57f,.16f));
        ivory = MaterialAsset("Ivory",new Color(.84f,.87f,.82f));
        teal = MaterialAsset("Extraction",new Color(.15f,.83f,.66f));
        BuildLandscape();
        BuildHeadquarters();
        BuildCourtyard();
        BuildLogistics();
        BuildPerimeter();
        BuildLighting();
        var geometryLog=new System.Text.StringBuilder();
        foreach(var t in Find<Transform>().Where(t=>t.name.StartsWith("Military:SM_Veh_Helicopter")))
        {
            geometryLog.AppendLine(t.name+" root="+t.position);
            foreach(var r in t.GetComponentsInChildren<Renderer>())geometryLog.AppendLine(r.name+" enabled="+r.enabled+" bounds="+r.bounds);
        }
        File.WriteAllText("/private/tmp/campus-geometry.txt",geometryLog.ToString());

        var patrols=Group("04 Guard patrol routes",environment.transform);
        Vector3[][] routes = {
            new[]{P(-4,-15),P(3,-15),P(3,-8)},
            new[]{P(-25,-5),P(-18,-5),P(-18,4)},
            new[]{P(7,-2),P(7,7),P(1,8)},
            new[]{P(20,-8),P(20,2),P(20,10)},
            new[]{P(28,24),P(20,24),P(20,31)},
            new[]{P(-10,19),P(-10,29),P(-5,34)},
            new[]{P(13.5f,20),P(13.5f,34),P(6,34)}
        };
        for(int i=0;i<guards.Length;i++)
        {
            var guard=guards[i];
            var nav=guard.GetComponent<NavMeshAgent>(); nav.enabled=false;
            guard.transform.position=routes[i][0]; guard.transform.rotation=Quaternion.Euler(0,i==2?270:0,0);
            guard.waypoints=routes[i].Select((pos,k)=>{
                var go=new GameObject($"G{i+1:00} / {k+1:00}"); go.transform.SetParent(patrols); go.transform.position=pos;
                var waypoint=go.AddComponent<Waypoint>(); waypoint.idleDuration=3f+k; waypoint.gizmoSize=.18f; return waypoint;
            }).ToArray();
            var serialized = new SerializedObject(guard);
            serialized.FindProperty("currentWaypoint").objectReferenceValue=null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            nav.speed=1.8f; nav.acceleration=8f; nav.radius=.45f; nav.height=2f; nav.baseOffset=0;
            guard.chaseSpeed=3.8f;
            var fov=guard.GetComponent<FieldOfView>();
            if(fov!=null) { fov.viewRadius=9f; fov.viewAngle=80f; fov.targetMask=1<<7; fov.obstacleMask=1; }
            nav.enabled=true;
        }

        var playerNav=player.GetComponent<NavMeshAgent>(); playerNav.enabled=false;
        player.transform.position=Spawn; player.transform.rotation=Quaternion.identity;
        playerNav.speed=5.2f; playerNav.baseOffset=0; playerNav.radius=.5f; playerNav.height=2f; playerNav.enabled=true;
        player.GetComponent<Animator>().applyRootMotion=false;
        player.enabled=true; player.enableClickToMove=false;
        player.GetComponent<PlayerHealth>().enabled=true;
        // The current HUD uses the takedown wheel; the old ability UI is no longer present.
        player.GetComponent<StealthAbility>().enabled=false;
        player.GetComponent<RampageAbility>().enabled=false;
        var joystick=Find<PlayerJoystick>().Single();
        SetReference(player,"joystick",joystick); SetReference(player,"movementCamera",main.transform); SetReference(joystick,"player",player);
        var radial=Find<TakedownRadialWheel>().Single(); SetReference(radial,"player",player); radial.enabled=true;
        foreach(var group in Find<Transform>().Where(t=> t.name=="TopContainer" || t.name=="BottomContainer")) group.gameObject.SetActive(true);
        var orbit=main.GetComponent<PlayerCameraOrbit>() ?? main.gameObject.AddComponent<PlayerCameraOrbit>();
        SetReference(orbit,"player",player); SetFloat(orbit,"distance",15f); SetFloat(orbit,"initialPitch",50f);
        SetFloat(orbit,"initialFieldOfView",74.18f); SetFloat(orbit,"focusHeight",1.5f);
        var orbitSettings=new SerializedObject(orbit);
        var drivers=orbitSettings.FindProperty("cameraDriversToSuspend"); drivers.arraySize=1;
        drivers.GetArrayElementAtIndex(0).objectReferenceValue=main.GetComponent<CinemachineBrain>();
        orbitSettings.ApplyModifiedPropertiesWithoutUndo(); orbit.enabled=true;
        main.transform.position=Spawn+Vector3.up*1.5f+Quaternion.Euler(50,0,0)*Vector3.back*15f;
        main.transform.rotation=Quaternion.Euler(50,0,0); main.fieldOfView=74.18f;
        main.clearFlags=CameraClearFlags.SolidColor; main.backgroundColor=new Color(.025f,.04f,.055f);
        main.cullingMask |= 1<<15;
        var gameplayRig=new GameObject("Office gameplay camera",typeof(CinemachineVirtualCamera));
        gameplayRig.transform.SetParent(main.transform.parent,false);
        var virtualCamera=gameplayRig.GetComponent<CinemachineVirtualCamera>();
        virtualCamera.Follow=player.transform; virtualCamera.LookAt=player.transform; virtualCamera.Priority=1;
        virtualCamera.m_Lens.FieldOfView=58;
        var body=virtualCamera.AddCinemachineComponent<CinemachineTransposer>();
        body.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;
        body.m_FollowOffset=new Vector3(0,16.35f,-10.6f);
        virtualCamera.AddCinemachineComponent<CinemachineComposer>().m_TrackedObjectOffset=Vector3.up*1.2f;
        var pause=Find<PauseScript>().Single(); pause.playerCamera=gameplayRig; pause.enabled=true;
        main.GetComponent<CinemachineBrain>().m_DefaultBlend=new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut,.25f);
        player.GetComponent<PlayerHealth>().playerCam=gameplayRig;
        var minimap=Find<MinimapFollow>().FirstOrDefault();
        if(minimap!=null)
        {
            minimap.player=player.transform; minimap.yOffset=30;
            var mapCamera=minimap.GetComponent<Camera>();
            if(mapCamera!=null) { mapCamera.orthographic=true;mapCamera.orthographicSize=18;mapCamera.cullingMask=(1<<0)|(1<<6)|(1<<9); }
        }
        foreach(var health in Find<Collectible>().Where(x=>x.gameObject.activeInHierarchy).Select((c,i)=>new{c,i}))
        {
            health.c.transform.position=health.i==0 ? P(-23,11)+Vector3.up*.8f : P(32,16)+Vector3.up*.8f;
            health.c.moveDistance=.25f; health.c.moveSpeed=.4f;
        }

        var flow=environment.AddComponent<OfficeMissionFlow>();
        flow.player=player; flow.gameManager=manager; flow.guards=guards;
        flow.assaultObjective=missions[0]; flow.extractionObjective=missions[1];
        var extraction = Group("Extraction point",environment.transform); extraction.position=Spawn;
        flow.extractionPoint=extraction;
        var beacon=Group("Extraction available",details);
        for(int i=0;i<4;i++)
        {
            var p=Spawn+new Vector3(i<2?-2:2,.03f,i%2==0?-2:2);
            Block("Extraction corner",p,new Vector3(.65f,.035f,.18f),teal,beacon,false);
        }
        FloorText("EXFIL AVAILABLE",Spawn+new Vector3(0,.04f,-.3f),.65f,teal,beacon);
        flow.extractionBeacon=beacon.gameObject; beacon.gameObject.SetActive(false);
        foreach(var mission in missions) { mission.onStart=new UnityEvent(); mission.onComplete=new UnityEvent(); mission.timer=30; mission.enabled=true; }
        missions[0].Objectives="Objective(1/2): Infiltrate the Signals campus. Eliminate all seven enemy operatives.";
        missions[1].Objectives="Objective(2/2): Campus secured. Return to the green extraction point beside the helipad.";
        missions[0].gameObject.SetActive(true); missions[1].gameObject.SetActive(false);
        UnityEventTools.AddPersistentListener(missions[0].onComplete,flow.EnableExtraction);
        score.enabled=true; score.totalKills=guards.Length; score.missionObjective=missions[0]; score.TaskComplete=false; score.eventTaskHandler=new UnityEvent();
        if(score.textScore==null) score.textScore=Find<TextMeshProUGUI>().First(t=>t.name=="KillText");
        foreach(var m in missions) if(m.objectiveText==null) throw new Exception("Missing objective HUD reference");

        var surface=environment.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Children; surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask=(1<<0)|(1<<6); surface.overrideVoxelSize=true; surface.voxelSize=.1f;
        surface.overrideTileSize=true; surface.tileSize=128;
        Physics.SyncTransforms(); surface.BuildNavMesh();
        if(surface.navMeshData==null) throw new Exception("Office navigation bake failed");
        string navPath=OutputFolder+"/CampusNavigation.asset";
        var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
        if(old!=null) AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData,navPath);
        RenderCampus("/private/tmp/lt-ahmed-campus-overview.png",new Vector3(65,85,-85),new Vector3(0,0,1),true);
        ValidateCampusRoutes(flow);
        // Direct assignments on prefab-backed guards and props need explicit override records.
        // Otherwise patrol arrays and collider changes can disappear on a fresh scene load.
        foreach(var transform in Find<Transform>())
        {
            if(!PrefabUtility.IsPartOfPrefabInstance(transform)) continue;
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform.gameObject);
            foreach(var component in transform.GetComponents<Component>())
                if(component!=null) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        // Keep the campaign index stable so restart, progression, and the mission menu load this redesign.
        var buildScenes=EditorBuildSettings.scenes;
        for(int i=0;i<buildScenes.Length;i++)
            if(buildScenes[i].path=="Assets/Scenes/KEYBOARD KAMIKAZE.unity" || buildScenes[i].path==Target) buildScenes[i]=new EditorBuildSettingsScene(Target,true);
        EditorBuildSettings.scenes=buildScenes;
        // Unity can retain the old GUID when an existing path is assigned again.
        if(EditorBuildSettings.scenes.Any(s=>s.path==Target && s.guid.ToString()!=AssetDatabase.AssetPathToGUID(Target)))
        {
            EditorBuildSettings.scenes=Array.Empty<EditorBuildSettingsScene>();
            EditorBuildSettings.scenes=buildScenes;
        }
        RenderCampus("/private/tmp/lt-ahmed-campus-player.png",main.transform.position,Spawn+Vector3.up*1.2f,false);
    }

    static void BuildLandscape()
    {
        Sized("Tropical:TerrainPatchGreen",new Vector3(0,-1.5f,0),new Vector3(118,1.1f,122),0,shell,false);
        // Continuous ground keeps all three approaches on one connected walking surface.
        for(int x=0;x<6;x++)for(int z=0;z<7;z++)
        {
            var slab=Sized("BR:SM_Env_Concrete_Base_01",new Vector3(-30+x*12,-.25f,-36+z*12),new Vector3(12,.25f,12),0,shell,true);
            foreach(var t in slab.GetComponentsInChildren<Transform>()){t.gameObject.layer=6;t.gameObject.tag="Clickable";}
        }
        Block("Service road",new Vector3(0,.008f,-16),new Vector3(11,.012f,48),charcoal,details,false);
        for(int z=-37;z<9;z+=6)Block("Lane dash",new Vector3(0,.025f,z),new Vector3(.13f,.012f,2.4f),ivory,details,false);
        Block("HQ apron",new Vector3(1,.012f,9),new Vector3(34,.02f,5.5f),navy,details,false);
        // Larger vegetation stays outside playable sight lines; trunk colliders match the visible trunks.
        var random=new System.Random(2701);
        for(int i=0;i<28;i++)
        {
            float angle=i*Mathf.PI*2/28;
            float x=Mathf.Cos(angle)*(42+(float)random.NextDouble()*8);
            float z=Mathf.Sin(angle)*(48+(float)random.NextDouble()*7);
            var tree=Place("Desert:Palmtree1",P(x,z),i*37,Vector3.one*(.9f+(float)random.NextDouble()*.5f),details,false);
            if(i%3==0) Sized("Tropical:Rock",P(x+3,z-1)-Vector3.up*.4f,new Vector3(5,2.5f,4),i*23,details,false);
        }
        foreach(var p in new[]{P(-31,9),P(-24,18),P(-30,30),P(10,-28),P(31,20),P(31,-28)})
        {
            var palm=Place("Desert:Palmtree1",p,17+p.z,Vector3.one*.82f,furniture,false);
            var trunk=palm.AddComponent<CapsuleCollider>();trunk.center=Vector3.up*1.6f;trunk.radius=.3f;trunk.height=3.2f;
            Sized("Tropical:TerrainPatchGreen",p-Vector3.up*.12f,new Vector3(5,.14f,5),0,details,false);
        }
        foreach(var p in new[]{P(-29,3),P(-23,9),P(-27,24),P(-24,31)})
        {
            Sized("Tropical:Rock",p,new Vector3(3,1.3f,2.2f),p.z*5,furniture,true);
            Place("Military:SM_Env_Bush_Large_01",p+Vector3.right*1.6f,0,Vector3.one*.42f,details,false);
        }
        Sized("Tropical:TerrainPatchGreen",new Vector3(-26,-.02f,18),new Vector3(18,.045f,40),0,details,false);
        Block("Garden path",new Vector3(-20,.04f,12),new Vector3(3,.02f,40),ivory,details,false);
        Block("Garden access to HQ",new Vector3(-17,.04f,26),new Vector3(8,.02f,3),ivory,details,false);
        foreach(var p in new[]{P(-27,7),P(-26,18),P(-27,31)})
        {
            Block("Garden cover bed",p+Vector3.up*.45f,new Vector3(3.2f,.9f,3.2f),ivory,furniture,true);
            Place("Military:SM_Env_Bush_Large_01",p+Vector3.up*.85f,31,Vector3.one*.65f,details,false);
        }
        FloorText("GARDEN / WEST APPROACH",new Vector3(-23,.035f,4),.55f,charcoal,details);
    }

    static void BuildHeadquarters()
    {
        for(int x=0;x<12;x++)for(int z=0;z<10;z++)
        {
            var floor=Place(x>6?"Floor9_01":"Floor5_01",new Vector3(-12.75f+x*2.5f,-.175f,13.25f+z*2.5f),0,Vector3.one,shell,true);
            foreach(var t in floor.GetComponentsInChildren<Transform>()){t.gameObject.layer=6;t.gameObject.tag="Clickable";}
        }
        WallLine(P(-14,37),P(16,37),3);
        WallLine(P(-14,12),P(-14,23.5f),1.5f);WallLine(P(-14,28.5f),P(-14,37),1.5f);
        WallLine(P(16,12),P(16,19.5f),1.5f);WallLine(P(16,24.5f),P(16,37),1.5f);
        WallLine(P(-14,12),P(-2,12),1.25f);WallLine(P(3,12),P(16,12),1.25f);
        WallLine(P(2,21),P(2,30),1.35f);
        WallLine(P(-14,18.5f),P(-2,18.5f),1.2f);
        WallLine(P(-14,32.5f),P(-7,32.5f),1.25f);
        foreach(float x in new[]{-11f,-7f})Place("GlassPartition_02",new Vector3(x,1.2f,18.5f),0,new Vector3(1.5f,.4f,1),details,false);
        for(int i=0;i<4;i++)Place("Window2_02",new Vector3(-10+i*7,.55f,36.9f),0,new Vector3(1.1f,.85f,1),shell,false);
        // A raised fascia and columns give the HQ a readable silhouette without covering the playfield.
        Block("HQ fascia",new Vector3(1,3.1f,12),new Vector3(30,.65f,.4f),navy,shell,true);
        foreach(float x in new[]{-14f,-2.5f,3.5f,16f})Block("HQ column",new Vector3(x,1.5f,12),new Vector3(.3f,3,.3f),ivory,shell,true);
        WallLabel("SIGNALS / 07",new Vector3(8,3.08f,11.76f),.7f,ivory);
        FloorText("OPERATIONS HQ",new Vector3(1,.045f,8.5f),.9f,ivory,details);
        Place("Reception_02",P(-7,16),180,Vector3.one*1.5f,furniture,true);
        Place("Pc2_C1",new Vector3(-7,1.81f,16),180,Vector3.one*1.2f,details,false);
        Place("WorkChair2_C1",P(-7,17.6f),0,Vector3.one*1.25f,furniture,true);
        Place("Sofa1_C1",P(10,15),180,Vector3.one*1.8f,furniture,true);
        Place("SideTable1_C1",P(6.5f,15),0,Vector3.one*1.4f,furniture,true);
        Place("WaterCooler_01",P(-12.8f,14.8f),90,Vector3.one*1.3f,furniture,true);
        Place("VendingMachine_01",P(-12.8f,17.2f),90,Vector3.one*1.2f,furniture,true);
        foreach(float x in new[]{-6f,-.5f})foreach(float z in new[]{23f,28f})
        {
            foreach(int side in new[]{-1,1})
            {
                float dz=z+side*.62f;float yaw=side<0?0:180;
                Place("Desk2_C1",P(x,dz),yaw,Vector3.one*1.6f,furniture,true);
                Place("Pc2_C1",new Vector3(x,1.29f,dz),yaw,Vector3.one*1.3f,details,false);
                Place("PC_Keyboard_01",new Vector3(x,1.29f,dz+side*.25f),yaw,Vector3.one*1.2f,details,false);
                Place("WorkChair1_C1",P(x,z+side*1.65f),side<0?180:0,Vector3.one*1.25f,furniture,true);
                Place("Doc_08",new Vector3(x+.65f,1.29f,dz),20,Vector3.one*1.2f,details,false);
            }
            Place("Partition2_01",P(x,z),0,new Vector3(1.7f,1.5f,1),furniture,true);
        }
        Block("Briefing carpet",new Vector3(8.5f,.04f,28),new Vector3(9,.015f,10),navy,details,false);
        Place("ConferenceTable_01",P(8.5f,28),0,new Vector3(1.8f,1.5f,1.5f),furniture,true);
        foreach(float x in new[]{6.5f,10.5f})foreach(int side in new[]{-1,1})Place("WorkChair1_C1",P(x,28+side*2.4f),side<0?0:180,Vector3.one*1.3f,furniture,true);
        Place("Notebook2_C1",new Vector3(8.5f,1.21f,28),0,Vector3.one*1.5f,details,false);
        Place("Doc_03",new Vector3(10,1.21f,28),12,Vector3.one*1.5f,details,false);
        foreach(float x in new[]{-11f,-7f,-3f})Place("BookCase1_C1",P(x,35.8f),180,Vector3.one*1.6f,furniture,true);
        Place("Safe_01",P(13.5f,35.5f),180,Vector3.one*1.6f,furniture,true);
        Place("Printer_02",new Vector3(-12.5f,1f,19),90,Vector3.one*1.4f,details,false);
        Place("Drawer1_C1",P(-12.5f,19),90,Vector3.one*1.4f,furniture,true);
        Place("MemoBoard_01",new Vector3(7,1.2f,36.9f),0,Vector3.one*2,details,false);
        foreach(var p in new[]{P(-12,13.8f),P(14,13.8f),P(14,25),P(-12,32)})Place("Plant_07",p,0,Vector3.one*1.4f,furniture,true);
        FloorText("ANALYSIS",new Vector3(-5,.05f,19),.55f,charcoal,details);
        FloorText("BRIEFING",new Vector3(8,.05f,21),.55f,charcoal,details);
        FloorText("RECORDS",new Vector3(-5,.05f,33),.45f,charcoal,details);
    }

    static void BuildCourtyard()
    {
        // Insertion is sheltered from every initial guard sight cone.
        Sized("Military:SM_Env_Helipad_01",new Vector3(-22,-.12f,-31),new Vector3(20,.15f,19),0,furniture,false);
        var helicopter=Place("Military:SM_Veh_Helicopter_Transport_01",P(-25,-34),0,Vector3.one*.55f,furniture,false);
        var hull=helicopter.AddComponent<BoxCollider>();hull.center=new Vector3(0,1.1f,0);hull.size=new Vector3(2.8f,2.2f,7.5f);
        foreach(var component in helicopter.GetComponentsInChildren<MonoBehaviour>())component.enabled=false;
        foreach(float x in new[]{-4f,4f})Sized("Military:SM_Prop_Barrier_01",P(x,-19),new Vector3(.7f,1.1f,5),90,furniture,true);
        Place("BR:SM_Bld_SmallBuilding_01",P(10,-20),0,Vector3.one*.9f,furniture,true);
        Sized("BR:SM_Prop_Crate_Large_01",P(-11,-16),new Vector3(2,1.4f,1.6f),0,furniture,true);
        Sized("BR:SM_Prop_Crate_Large_01",P(11,-11),new Vector3(2,1.4f,1.6f),15,furniture,true);
        Place("Military:SM_Veh_SUV_01",P(-25,-12),90,Vector3.one,furniture,true);
        Place("BR:SM_Prop_Pallet_Loaded_01",P(-26,-1),0,Vector3.one,furniture,true);
        Place("Military:SM_Prop_Barrel_Stack_01",P(-21,-1),0,Vector3.one,furniture,true);
        var tent=Place("Military:SM_Bld_Tent_Open_01",P(-27,-9),90,new Vector3(.6f,.65f,.6f),furniture,false);
        foreach(var collider in tent.GetComponentsInChildren<Collider>())collider.enabled=true;
        // Low planters interrupt the courtyard sightline without sealing off either side.
        foreach(var p in new[]{P(-6,1),P(12,4)})
        {
            Block("Courtyard planter",p+Vector3.up*.55f,new Vector3(3.6f,1.1f,5),ivory,furniture,true);
            Place("Military:SM_Env_Bush_Large_01",p+Vector3.up*1.05f,0,new Vector3(.6f,.4f,.75f),details,false);
        }
        Sized("BR:SM_Prop_Crate_Large_01",P(-7,-7),new Vector3(2.2f,1.25f,1.8f),0,furniture,true);
        Sized("BR:SM_Prop_Crate_Large_01",P(5,3),new Vector3(1.8f,1.2f,1.5f),0,furniture,true);
        FloorText("CHECKPOINT",new Vector3(0,.04f,-24),.7f,ivory,details);
        FloorText("LZ / RETURN",new Vector3(-20,.05f,-23),.65f,teal,details);
        for(int z=-11;z<10;z+=6)Block("Route marker",new Vector3(-13,.025f,z),new Vector3(.18f,.015f,1.4f),amber,details,false);
    }

    static void BuildLogistics()
    {
        // Cargo is solid cover; gaps between rows stay wide enough for two agents.
        Sized("BR:SM_Prop_Container_01",P(25,0),new Vector3(3.7f,3.1f,10),0,furniture,true);
        Sized("BR:SM_Prop_Container_01",P(28,15),new Vector3(3.7f,3.1f,10),0,furniture,true);
        Place("Military:SM_Veh_Truck_01",P(27,-19),180,Vector3.one,furniture,true);
        Place("BR:SM_Prop_Pallet_Loaded_01",P(24,-8),10,Vector3.one,furniture,true);
        Place("BR:SM_Prop_Pallet_Loaded_01",P(30,6),0,Vector3.one*.85f,furniture,true);
        Sized("BR:SM_Prop_Crate_Large_01",P(24,-11),new Vector3(1.8f,1.2f,1.7f),0,furniture,true);
        Sized("BR:SM_Prop_Crate_Large_01",P(31,-9),new Vector3(1.6f,1.5f,1.4f),20,furniture,true);
        Place("BR:SM_Prop_RadioTower_01",P(28,34),0,Vector3.one*1.2f,furniture,true);
        Sized("BR:SM_Prop_Generator_01",P(26,29),new Vector3(2.8f,2,3.5f),0,furniture,true);
        Place("Military:SM_Prop_Barrel_Stack_01",P(31,28),0,Vector3.one,furniture,true);
        Place("BR:SM_Prop_Container_Small_01",P(23,38),90,Vector3.one,furniture,true);
        Block("Communications equipment pad",new Vector3(27,.015f,32),new Vector3(12,.02f,14),navy,details,false);
        FloorText("CARGO / EAST APPROACH",new Vector3(25,.04f,-27),.6f,charcoal,details);
        FloorText("COMMS / 07",new Vector3(27,.05f,23),.6f,charcoal,details);
        for(int i=0;i<4;i++)Block("Loading bay stripe",new Vector3(32,.04f,-17+i*2),new Vector3(3,.015f,.13f),ivory,details,false);
    }

    static void BuildPerimeter()
    {
        // Visible fences sit on continuous physical boundaries; there are no walkable voids.
        foreach(float x in new[]{-36f,36f})
        {
            Block("Boundary footing",new Vector3(x,.35f,0),new Vector3(.3f,.7f,84),charcoal,shell,true);
            for(int z=-39;z<=39;z+=6)Sized("BR:SM_Prop_WireFence_01",P(x,z),new Vector3(6,2.3f,.22f),90,shell,true);
        }
        foreach(float z in new[]{-42f,42f})
        {
            Block("Boundary footing",new Vector3(0,.35f,z),new Vector3(72,.7f,.3f),charcoal,shell,true);
            for(int x=-33;x<=33;x+=6)Sized("BR:SM_Prop_WireFence_01",P(x,z),new Vector3(6,2.3f,.22f),0,shell,true);
        }
        foreach(var p in new[]{P(-15,-21),P(14,-21),P(-17,11),P(18,11)})
            Place("Military:SM_Prop_Light_Portable_01",p,0,Vector3.one*.85f,details,false);
    }

    static void BuildLighting()
    {
        RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.55f,.67f,.77f);RenderSettings.ambientEquatorColor=new Color(.38f,.43f,.42f);
        RenderSettings.ambientGroundColor=new Color(.24f,.25f,.22f);RenderSettings.ambientIntensity=1;
        var sun=new GameObject("Late afternoon sun",typeof(Light));sun.transform.SetParent(details);sun.transform.rotation=Quaternion.Euler(43,-32,0);
        var light=sun.GetComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.87f,.68f);light.intensity=1.65f;light.shadows=LightShadows.Soft;light.shadowStrength=.7f;
        RenderSettings.sun=light;
        foreach(var p in new[]{P(-6,24),P(9,28)})
        {
            var go=new GameObject("Office ceiling fill",typeof(Light));go.transform.SetParent(details);go.transform.position=p+Vector3.up*4.5f;
            var fill=go.GetComponent<Light>();fill.type=LightType.Point;fill.intensity=2;fill.range=12;fill.shadows=LightShadows.None;fill.color=new Color(.75f,.87f,1);
        }
    }

    static GameObject Sized(string name,Vector3 position,Vector3 dimensions,float yaw,Transform parent,bool collision)
    {
        var go=Place(name,position,0,Vector3.one,parent,collision);
        var renderers=go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();var bounds=renderers[0].bounds;
        foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
        go.transform.localScale=new Vector3(dimensions.x/bounds.size.x,dimensions.y/bounds.size.y,dimensions.z/bounds.size.z);
        go.transform.rotation=Quaternion.Euler(0,yaw,0);return go;
    }
    static void WallLabel(string text,Vector3 position,float size,Material color)
    {
        var go=new GameObject(text);go.transform.SetParent(details);go.transform.position=position;
        var label=go.AddComponent<TextMeshPro>();label.text=text;label.fontSize=size*10;label.color=color.color;label.alignment=TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta=new Vector2(14,1);label.fontStyle=FontStyles.Bold;
    }

    public static void ValidateCampusRoutes(OfficeMissionFlow flow)
    {
        var positions=RouteChecks.Concat(flow.guards.SelectMany(g=>g.waypoints.Select(w=>w.transform.position))).ToArray();
        var failures=new List<string>();
        foreach(var p in positions)
        {
            if(!NavMesh.SamplePosition(p,out var hit,.7f,NavMesh.AllAreas) || Vector3.Distance(hit.position,p)>.7f) { failures.Add("No walkable floor at "+p);continue; }
            var path=new NavMeshPath();
            if(!NavMesh.CalculatePath(Spawn,hit.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete) failures.Add("Disconnected office route "+p);
        }
        if(failures.Count>0) throw new Exception(string.Join("\n",failures));
        File.WriteAllText("/private/tmp/lt-ahmed-campus-routes.txt",$"PASS: {positions.Length} spawn-to-room and patrol paths are complete.\n");
    }

    public static void BatchBuild()
    {
        try { EditorSceneManager.OpenScene(Target); BuildCampus(); EditorSceneManager.OpenScene(Target); CampusLevelValidation.Begin(); }
        catch(Exception ex) { File.WriteAllText("/private/tmp/lt-ahmed-campus-result.txt",ex.ToString()); Debug.LogException(ex);EditorApplication.Exit(1); }
    }
    public static void BatchValidate()
    {
        EditorSceneManager.OpenScene(Target); CampusLevelValidation.Begin();
    }
    static T[] Find<T>() where T: Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    static Vector3 P(float x,float z) => new Vector3(x,0,z);
    static Transform Group(string name,Transform parent) { var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform; }
    static Material MaterialAsset(string name,Color color)
    {
        string path=OutputFolder+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null) {mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
        mat.color=color;mat.SetFloat("_Smoothness",.15f);return mat;
    }
    static GameObject Place(string name,Vector3 position,float yaw,Vector3 scale,Transform parent,bool collision)
    {
        if(!prefabs.TryGetValue(name,out var prefab))
        {
            string pack="Assets/LowPolyOfficeInterior/Prefabs";
            string assetName=name;
            if(name.Contains(":"))
            {
                string[] pieces=name.Split(':');assetName=pieces[1];
                pack=pieces[0]=="Military"?"Assets/PolygonMilitary/Prefabs":pieces[0]=="BR"?"Assets/PolygonBattleRoyale/Prefabs":pieces[0]=="Tropical"?"Assets/Lowpoly Style/Tropical Islands/Prefabs":"Assets/Lowpoly Style/Desert/Prefabs";
            }
            string path=AssetDatabase.FindAssets(assetName+" t:Prefab",new[]{pack})
                .Select(AssetDatabase.GUIDToAssetPath).First(p=>Path.GetFileNameWithoutExtension(p)==assetName);
            prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);prefabs[name]=prefab;
        }
        var root=new GameObject(name);root.transform.SetParent(parent,false);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=scale;
        // Some vendor variants offset lower-detail meshes far from LOD0. Use the actual
        // visible mesh for placement so collision and rendered geometry stay aligned.
        foreach(var group in go.GetComponentsInChildren<LODGroup>())
        {
            var levels=group.GetLODs();group.enabled=false;
            for(int i=1;i<levels.Length;i++)foreach(var renderer in levels[i].renderers)if(renderer!=null)renderer.enabled=false;
            if(levels.Length>0)foreach(var renderer in levels[0].renderers)if(renderer!=null)renderer.enabled=true;
        }
        foreach(var c in go.GetComponentsInChildren<Collider>(true)) c.enabled=false;
        var renderers=go.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();var b=renderers[0].bounds;
        foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
        go.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        if(collision) {var box=root.AddComponent<BoxCollider>();box.center=new Vector3(0,b.size.y*.5f,0);box.size=b.size;}
        root.transform.position=position;root.transform.rotation=Quaternion.Euler(0,yaw,0);
        return root;
    }
    static void WallLine(Vector3 start,Vector3 end,float height)
    {
        float length=Vector3.Distance(start,end);int count=Mathf.CeilToInt(length/2.5f);
        float yaw=Mathf.Abs(end.x-start.x)>.1f?0:90;
        for(int i=0;i<count;i++)
        {
            var pos=Vector3.Lerp(start,end,(i+.5f)/count);
            var go=Place("Wall1_01",pos,yaw,new Vector3(length/count/2.5f,height/3,1.6f),shell,true);
            foreach(var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial=ivory;
            Block("Wall cap",pos+Vector3.up*(height+.015f),yaw==0?new Vector3(length/count,.08f,.3f):new Vector3(.3f,.08f,length/count),navy,shell,false);
        }
    }
    static GameObject Block(string name,Vector3 position,Vector3 size,Material mat,Transform parent,bool collision)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent);go.transform.position=position;go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>());return go;
    }
    static void FloorText(string text,Vector3 position,float size,Material color,Transform parent)
    {
        var go=new GameObject(text);go.transform.SetParent(parent);go.transform.position=position;go.transform.rotation=Quaternion.Euler(90,0,0);
        var label=go.AddComponent<TextMeshPro>();label.text=text;label.fontSize=size*10;label.color=color.color;label.alignment=TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta=new Vector2(12,1.4f);label.fontStyle=FontStyles.Bold;label.enableWordWrapping=false;
    }
    static void SetReference(Object obj,string property,Object value) {var s=new SerializedObject(obj);s.FindProperty(property).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    static void SetFloat(Object obj,string property,float value) {var s=new SerializedObject(obj);s.FindProperty(property).floatValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    public static void RenderCampus(string path,Vector3 position,Vector3 lookAt,bool orthographic)
    {
        var go=new GameObject("Office verification camera",typeof(Camera));var cam=go.GetComponent<Camera>();
        cam.transform.position=position;cam.transform.LookAt(lookAt);cam.orthographic=orthographic;cam.orthographicSize=54;
        cam.fieldOfView=58;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.04f,.055f);
        cam.cullingMask=~((1<<9)|(1<<5));cam.nearClipPlane=.1f;cam.farClipPlane=350;
        var target=new RenderTexture(1600,1000,24);cam.targetTexture=target;cam.Render();
        var previous=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
        RenderTexture.active=previous;cam.targetTexture=null;Object.DestroyImmediate(target);Object.DestroyImmediate(image);Object.DestroyImmediate(go);
    }
}
