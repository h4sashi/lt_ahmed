using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    const string WorldName="Cold State | Rebuilt Facility";
    const string Office="Assets/LowPolyOfficeInterior/Prefabs/";
    static Transform world;
    static Material blockWall, blockFloor;
    struct Room {
        public string name; public float x,z,w,d; public int finish;
        public Room(string n,float a,float b,float c,float e,int f=1){name=n;x=a;z=b;w=c;d=e;finish=f;}
    }
    static readonly Room[] Rooms={
        new Room("01 Arrival forecourt",0,-20,48,20,2),new Room("02 Reception",0,0,24,20),
        new Room("03 Security checkpoint",24,0,24,20,2),new Room("04 Dispatch",48,0,22,20,2),
        new Room("05 Administrative offices",0,20,36,36),new Room("06 Public circulation",36,20,12,56,2),
        new Room("07 Storage",48,20,22,28,2),new Room("08 Maintenance",48,48,22,28,2),
        new Room("09 Director suite",0,56,36,20),new Room("10 Service corridor",70,0,10,76,2),
        new Room("11 Classified archive",0,76,80,28,2),new Room("12 Extraction loading bay",80,0,16,20,2)
    };
    static void Dispatch(string command)
    {
        tacticalMapOnly=command.StartsWith("production-map-");
        containmentOnly=command.StartsWith("production-containment-");
        exfilSceneryOnly=command.StartsWith("production-exfil-");
        openingSceneryOnly=command=="production-art-scenery-playtest";
        audioOnly=command.StartsWith("production-audio-");
        artisticEvidence=command.StartsWith("production-art-");if(artisticEvidence)Directory.CreateDirectory(ArtisticEvidence);
        documentExtractionOnly=command=="production-art-document-playtest";productionLifecycleOnly=command=="production-lifecycle";productionCarryOnly=command=="production-carry";productionEvidence=command.StartsWith("production-");if(productionEvidence)System.IO.Directory.CreateDirectory(ProductionEvidence);
        if(command=="production-map-build") BuildTacticalMapLabels();
        else if(command=="production-map-validate") ValidateTacticalMapScenes();
        else if(command=="production-map-playtest") BeginPlaytest();
        else if(command=="production-containment-build") BuildFacilityContainment();
        else if(command=="production-containment-validate") ValidateFacilityContainment();
        else if(command=="production-containment-playtest") BeginPlaytest();
        else if(command=="production-exfil-hair-roster") ValidatePlayableHairProfiles();
        else if(command=="production-exfil-fix") FixExtractionSceneryAndHair();
        else if(command=="production-exfil-playtest") BeginPlaytest();
        else if(command=="production-art-scenery") BuildOpeningScenery();
        else if(command=="production-art-scenery-playtest") BeginPlaytest();
        else if(command=="production-audio-install") InstallPaperTrailAudio();
        else if(command=="production-audio-compile") {}
        else if(command=="production-audio-validate") ValidatePaperTrailAudio();
        else if(command=="production-audio-playtest") BeginPlaytest();
        else if(command=="production-art-height-entry") HeightAndEntryFix();
        else if(command=="production-art-extraction-fix") FixDocumentExtraction();
        else if(command=="production-art-document-playtest") BeginPlaytest();
        else if(command=="production-art-extraction-inspect") InspectDocumentExtraction();
        else if(command=="production-art-radio-calm") CalmCommanderGestures();
        else if(command=="production-art-radio-inspect") InspectCommanderGestures();
        else if(command=="production-art-entry-arm") SettleEntryArm();
        else if(command=="production-art-entry-smooth") SmoothEntryMotion();
        else if(command=="production-art-entry-probe") ProbeEntryGround();
        else if(command=="production-art-entry-inspect") InspectEntryMotion();
        else if(command=="production-art-entry-refresh") RefreshSneakEntry();
        else if(command=="production-art-security-audit") SecurityMotionAudit("before");
        else if(command=="production-art-security-fix") SecurityMotionFix();
        else if(command=="production-art-security-check") SecurityMotionAudit("after");
        else if(command=="production-art-motion-candidates") SecurityMotionCandidates();
        else if(command=="production-art-detail-before") ArtisticCaptures("before-detail");
        else if(command=="production-art-extras") ArtisticExtras();
        else if(command=="production-art-batch") ArtisticBatch();
        else if(command=="production-art-validate") ValidateFinal();
        else if(command=="production-art-playtest") BeginPlaytest();
        else if(command=="production-art-patch") ArtisticPatch();
        else if(command=="production-art-reverse") ArtisticReverseAudit();
        else if(command=="production-art-audit") ArtisticAudit();
        else if(command=="production-art-capture") ArtisticCaptures("after");
        else if(command=="production-audit") ProductionAudit();
        else if(command=="production-build") ProductionBuild();
        else if(command=="production-clear-concealment") ProductionClearConcealment();
        else if(command=="production-final-touch") ProductionFinalTouch();
        else if(command=="production-lighting") ProductionLightingTune();
        else if(command=="production-refine") ProductionRefine();
        else if(command=="production-validate") ValidateFinal();
        else if(command=="production-playtest"||command=="production-lifecycle"||command=="production-carry") BeginPlaytest();
        else if(command=="blockout") Blockout();
        else if(command=="validate-blockout") ValidateBlockout();
        else if(command=="dress") Dress();
        else if(command=="cinematics") Cinematics();
        else if(command=="refine") Refine();
        else if(command=="polish") PolishEnvironment();
        else if(command=="final-polish") FinalPolish();
        else if(command=="tune-final-polish") TuneFinalPolish();
        else if(command=="validate") ValidateFinal();
        else if(command=="playtest") BeginPlaytest();
        else if(command=="repair-hud") RepairMobileHud();
        else if(command=="inspect-detection") InspectDetection();
        else if(command=="repair-detection") RepairDetection();
        else throw new ArgumentException("Unknown explicit request: "+command);
    }
    static void Require(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
    static T[] All<T>() where T:Component => SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static void Save(){foreach(var c in All<Component>().Where(c=>c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))){PrefabUtility.RecordPrefabInstancePropertyModifications(c);EditorUtility.SetDirty(c);}EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static void Open(){EditorSceneManager.OpenScene(ScenePath);world=GameObject.Find(WorldName)?.transform;}
    static void Blockout()
    {
        Require(File.Exists(Evidence+"/inventory.done"),"Inventory must precede blockout.");
        Open();Require(world==null,"Reconstruction exists; refusing to overwrite authored work.");
        Capture("before-overhead",new Vector3(27,130,-124),Quaternion.Euler(90,0,0),true,78);
        var manager=All<GameManager>().Single();var player=All<PlayerScript>().Single();var flow=manager.authoredMission;
        var nav=All<NavMeshSurface>().First();int agentType=nav.agentTypeID;
        manager.missionCinematic=null;manager.missionMastery=null;
        var extraction=flow.extraction;extraction.transform.SetParent(flow.transform,true);
        foreach(var s in flow.stages) if(s.presentation!=null)s.presentation.transform.SetParent(flow.transform,true);
        if(flow.extractionBriefing!=null)flow.extractionBriefing.transform.SetParent(flow.transform,true);
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if(new[]{"Environment","Collectibles","-- Disabled Objects --","LIGHTS","SM_Veh_Boat_01","--STATIC SOUND--","Cube","Cold State | Paper Trail","Acid aura"}.Contains(root.name)||root.GetComponent<BodyHidingSpot>()!=null||root.name.StartsWith("Concealment for "))Object.DestroyImmediate(root);
        foreach(var t in All<CameraTrigger>())Object.DestroyImmediate(t.gameObject);
        foreach(var t in All<DialogueTrigger>())t.enabled=false;
        foreach(var t in All<PlayableDirector>())t.enabled=false;
        foreach(var t in All<ScoreSystem>())t.enabled=false;
        var waypointManager=All<WaypointManager>().FirstOrDefault();if(waypointManager!=null)foreach(Transform child in waypointManager.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
        var rootWorld=new GameObject(WorldName);world=rootWorld.transform;
        blockWall=NewMaterial("BlockoutWall",new Color(.38f,.48f,.49f));blockFloor=NewMaterial("BlockoutFloor",new Color(.68f,.67f,.57f));
        foreach(var room in Rooms){var parent=new GameObject(room.name).transform;parent.SetParent(world,false);Box("Blockout floor",new Vector3(room.x+room.w/2,-.15f,room.z+room.d/2),new Vector3(room.w,.3f,room.d),blockFloor,parent);}
        var walls=new GameObject("Architecture / independent partitions").transform;walls.SetParent(world,false);
        Wall(walls,false,0,0,104);Wall(walls,false,80,0,104,10);Wall(walls,true,0,0,80,12);Wall(walls,true,104,0,80);
        Wall(walls,true,20,0,70,10,42,60);Wall(walls,true,56,0,36,10);Wall(walls,true,76,0,80,16,42,62,75);
        Wall(walls,false,24,0,20,10);Wall(walls,false,36,20,76,36,66);Wall(walls,false,48,0,76,10,34,62);
        Wall(walls,false,70,0,76,10,34,62);Wall(walls,true,48,48,70,60);
        Wall(walls,false,18,20,56,38);Wall(walls,true,38,0,18,10);Wall(walls,false,54,76,104,90);
        player.transform.SetPositionAndRotation(new Vector3(12,0,-6),Quaternion.identity);
        var orbit=All<PlayerCameraOrbit>().Single();var so=new SerializedObject(orbit);so.FindProperty("initialPitch").floatValue=50;so.FindProperty("distance").floatValue=15;so.FindProperty("initialFieldOfView").floatValue=74.18f;so.FindProperty("focusHeight").floatValue=1.5f;so.ApplyModifiedPropertiesWithoutUndo();
        var camera=Camera.main;camera.transform.SetPositionAndRotation(new Vector3(12,24,-20),Quaternion.Euler(60,0,0));
        var mainCamera=All<Cinemachine.CinemachineVirtualCamera>().FirstOrDefault(c=>c.Follow!=null);if(mainCamera!=null)mainCamera.transform.position=new Vector3(12,22,-20);
        foreach(var guard in All<NPCController>())guard.gameObject.SetActive(false);
        extraction.transform.position=new Vector3(89,.5f,10);extraction.transform.localScale=Vector3.one;extraction.transform.rotation=Quaternion.identity;var collider=extraction.GetComponent<BoxCollider>();if(collider==null)collider=extraction.gameObject.AddComponent<BoxCollider>();foreach(var old in extraction.GetComponents<Collider>())if(old!=collider)Object.DestroyImmediate(old);collider.center=Vector3.zero;collider.size=new Vector3(6,3,6);collider.isTrigger=true;
        foreach(var r in extraction.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        // Temporary destinations belong to the new floor plan, never to old scene geometry.
        Vector3[] destinations={new Vector3(12,0,96),new Vector3(60,0,62),new Vector3(75,0,54)};
        for(int i=0;i<flow.stages.Length;i++){var dest=new GameObject("Blockout destination / "+flow.stages[i].objectiveId);dest.transform.SetParent(world);dest.transform.position=destinations[Math.Min(i,2)];flow.stages[i].destination=dest.transform;flow.stages[i].marker=null;}
        var surface=rootWorld.AddComponent<NavMeshSurface>();surface.agentTypeID=agentType;surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        Bake(surface);RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.68f,.7f);RenderSettings.fog=false;
        var sun=new GameObject("Blockout work light");sun.transform.SetParent(world,false);sun.transform.rotation=Quaternion.Euler(55,-25,0);var light=sun.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;
        Save();Capture("blockout-overhead",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);
    }
    static void Wall(Transform parent,bool horizontal,float fixedAt,float low,float high,params float[] doors)
    {
        float start=low;
        foreach(float door in doors.OrderBy(d=>d)) {Segment(start,door-3);start=door+3;}
        Segment(start,high);
        void Segment(float a,float b){if(b-a<.01f)return;Box(horizontal?"Partition EW":"Partition NS",horizontal?new Vector3((a+b)/2,2.4f,fixedAt):new Vector3(fixedAt,2.4f,(a+b)/2),horizontal?new Vector3(b-a,4.8f,.55f):new Vector3(.55f,4.8f,b-a),blockWall,parent);}
    }
    static GameObject Box(string name,Vector3 position,Vector3 size,Material material,Transform parent)
    {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=position;go.transform.localScale=size;if(material!=null)go.GetComponent<Renderer>().sharedMaterial=material;return go;}
    static Material NewMaterial(string name,Color color)
    {var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.color=color;EditorUtility.SetDirty(m);return m;}
    static void Bake(NavMeshSurface surface)
    {
        Physics.SyncTransforms();surface.BuildNavMesh();Require(surface.navMeshData!=null,"New navigation bake failed.");
        const string path=Folder+"/RebuiltFacilityNavigation.asset";
        var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if(old==null)AssetDatabase.CreateAsset(surface.navMeshData,path);
        else {var generated=surface.navMeshData;surface.RemoveData();EditorUtility.CopySerialized(generated,old);surface.navMeshData=old;surface.AddData();Object.DestroyImmediate(generated);EditorUtility.SetDirty(old);}
        EditorUtility.SetDirty(surface);
    }
    static readonly Vector3[] PublicRoute={new Vector3(12,0,3),new Vector3(12,0,10),new Vector3(30,0,10),new Vector3(42,0,10),new Vector3(42,0,26),new Vector3(42,0,52),new Vector3(42,0,70),new Vector3(42,0,82),new Vector3(24,0,90),new Vector3(12,0,96)};
    static readonly Vector3[] OfficeRoute={new Vector3(12,0,10),new Vector3(10,0,26),new Vector3(10,0,44),new Vector3(10,0,62),new Vector3(16,0,70),new Vector3(16,0,82),new Vector3(12,0,96)};
    static readonly Vector3[] ServiceRoute={new Vector3(42,0,10),new Vector3(60,0,10),new Vector3(75,0,10),new Vector3(75,0,34),new Vector3(75,0,62),new Vector3(60,0,62),new Vector3(62,0,82),new Vector3(62,0,90),new Vector3(42,0,90),new Vector3(24,0,90),new Vector3(12,0,96)};
    static void ValidateBlockout()
    {
        Open();Require(world!=null,"Build the fresh blockout first.");Physics.SyncTransforms();var report=new StringBuilder();
        foreach(var pair in new[]{("Public",PublicRoute),("Offices",OfficeRoute),("Service",ServiceRoute)}){
            float length=0;
            for(int i=0;i<pair.Item2.Length;i++){
                var p=pair.Item2[i];Require(NavMesh.SamplePosition(p,out var hit,.6f,NavMesh.AllAreas),"Blockout sample off navigation: "+p);
                var blockers=Physics.OverlapCapsule(p+Vector3.up*.85f,p+Vector3.up*2.3f,.8f,~0,QueryTriggerInteraction.Ignore).Where(c=>c.transform.IsChildOf(world)).ToArray();
                Require(blockers.Length==0,"Player clearance blocked at "+p+": "+string.Join(",",blockers.Select(c=>c.name)));
                var target=p+Vector3.up*2.2f;var camera=target+new Vector3(0,23,-13);
                var occluders=Physics.RaycastAll(camera,(target-camera).normalized,Vector3.Distance(camera,target)-.5f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.transform.IsChildOf(world)).ToArray();
                report.AppendLine("Camera sample "+pair.Item1+" "+p+" physical occluders="+occluders.Length);
                if(i>0)length+=PathLength(pair.Item2[i-1],p);
            }
            report.AppendLine("PASS "+pair.Item1+": continuous route, standing capsule clearance; length="+length.ToString("F1"));
        }
        PathLength(new Vector3(75,0,10),new Vector3(89,0,10));
        foreach(var r in Rooms)Capture("blockout-"+r.name.Split(' ')[0],new Vector3(r.x+r.w/2,24,r.z+r.d/2-14),Quaternion.Euler(60,0,0));
        File.WriteAllText(Evidence+"/blockout-validation.txt",report.ToString());
    }
    static float PathLength(Vector3 from,Vector3 to)
    {
        var agent=All<PlayerScript>().Single().GetComponent<NavMeshAgent>();var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};var path=new NavMeshPath();
        Require(NavMesh.SamplePosition(from,out var a,1,filter)&&NavMesh.SamplePosition(to,out var b,1,filter)&&NavMesh.CalculatePath(a.position,b.position,filter,path)&&path.status==NavMeshPathStatus.PathComplete,"No complete new-layout path: "+from+" → "+to);
        float distance=0;for(int i=1;i<path.corners.Length;i++)distance+=Vector3.Distance(path.corners[i-1],path.corners[i]);return distance;
    }
    static void Capture(string name,Vector3 position,Quaternion rotation,bool ortho=false,float size=30,float fov=55)
    {
        var go=new GameObject("Reconstruction review camera");var c=go.AddComponent<Camera>();c.transform.SetPositionAndRotation(position,rotation);c.orthographic=ortho;c.orthographicSize=size;c.fieldOfView=fov;c.farClipPlane=400;c.nearClipPlane=.1f;if(Camera.main!=null)c.cullingMask=Camera.main.cullingMask;c.backgroundColor=new Color(.055f,.075f,.085f);c.clearFlags=CameraClearFlags.SolidColor;
        var rt=new RenderTexture(1600,1000,24);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;Object.DestroyImmediate(tex);c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
    }
    // Separate stages are implemented in the dressing, cinematic and validation files.
    static partial void Dress();
    static partial void Cinematics();
    static partial void ValidateFinal();
    static partial void BeginPlaytest();
}
