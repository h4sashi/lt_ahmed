using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Explicit, target-scene authoring requests. Never runs on another mission or at startup.
[InitializeOnLoad]
public static partial class PaperTrailReconstruction
{
    public const string ScenePath = ColdStatePaperTrailSetup.ScenePath;
    public static string Evidence => tacticalMapOnly ? MapEvidence : containmentOnly ? ContainmentEvidence : exfilSceneryOnly ? ExfilEvidence : audioOnly ? AudioEvidence : artisticEvidence ? ArtisticEvidence : productionEvidence ? ProductionEvidence : "Docs/CampaignRedesign/Evidence/paper-trail-reconstruction";
    public const string Folder = "Assets/CampaignRedesign/PaperTrailProtocol1";
    const string Request = "Library/PaperTrailReconstruction.request";
    static PaperTrailReconstruction() { EditorApplication.update += Poll; }
    static void Poll()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var compiled=File.GetLastWriteTimeUtc(typeof(PaperTrailReconstruction).Assembly.Location);
        var runtimeCompiled=File.GetLastWriteTimeUtc(typeof(LtAhmed.Missions.MissionCinematicWorldAction).Assembly.Location);
        if(Directory.GetFiles("Assets/Editor","PaperTrailReconstruction*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)||
            Directory.GetFiles("Assets/Scripts/Missions","*.cs").Concat(Directory.GetFiles("Assets/Scripts/Map","*.cs")).Any(p=>File.GetLastWriteTimeUtc(p)>runtimeCompiled)) { AssetDatabase.Refresh(); return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.isPlaying = false; return; }
        var command = File.ReadAllText(Request).Trim(); File.Delete(Request);
        Directory.CreateDirectory(Evidence);
        try {
            File.Delete(Evidence+"/"+command+".done");File.Delete(Evidence+"/"+command+".error");
            Require(File.ReadAllText(".git/HEAD").Trim()=="ref: refs/heads/codex/cold-state-campaign-redesign", "Authoring is restricted to the campaign redesign branch.");
            // Do not discard unsaved editor work when opening the authored scene.
            var current = EditorSceneManager.GetActiveScene();
            if (current.IsValid() && current.isDirty) {
                Directory.CreateDirectory("Library/PaperTrailRecovery");
                EditorSceneManager.SaveScene(current, "Library/PaperTrailRecovery/unsaved-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".unity", true);
            }
            if (command == "inventory") Inventory();
            else Dispatch(command);
            File.WriteAllText(Evidence + "/" + command + ".done", DateTime.UtcNow.ToString("O"));
        } catch (Exception e) { File.WriteAllText(Evidence + "/" + command + ".error", e.ToString()); Debug.LogException(e); }
    }
    static void Inventory()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var log = new StringBuilder();
        foreach (var root in scene.GetRootGameObjects()) {
            log.AppendLine("ROOT " + root.name + " " + root.transform.position + " components=" + string.Join(",", root.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name)));
            if (new[]{"Environment","-- Disabled Objects --","CAMERA SYSTEM","MANAGERS","Collectibles","Enemy","LIGHTS","Mission Design | LTA_001"}.Contains(root.name))
                foreach (Transform t in root.transform) log.AppendLine("  CHILD " + t.name + " " + t.position + " components=" + string.Join(",", t.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name)));
        }
        File.WriteAllText(Evidence+"/current-systems.txt", log.ToString());
        log.Clear();
        string[] roots={"Assets/LowPolyOfficeInterior","Assets/Lowpoly Style","Assets/PolygonMilitary","Assets/PolygonBattleRoyale","Assets/ArtStore3D","Assets/Model","Assets/Prefabs"};
        foreach(var path in AssetDatabase.FindAssets("t:Prefab",roots).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p)) {
            var name=Path.GetFileNameWithoutExtension(path);
            if (!new[]{"Wall1_01","Wall2_01","Floor1_01","Floor2_01","DoorFrame_01","StreetDoorFrame_01","Window1_01","Ceiling1_01","CornerDesk1_C1","Desk2_C1","Shelf4_C2","StorageBox_C3","Cabinet1_C1","WorkChair1_C1","ConferenceTable_01","Sofa1_C1","SM_Prop_Pallet_Loaded_01","SM_Prop_Locker_01","SM_Prop_Cinderblock_Wall_01","SM_Prop_WireFence_01","SM_Env_Road_Lights_01","SM_Prop_Barrier_01","BodyHidingSpot","BodyHideOfficeCabinet","BodyHideUtilityLocker","BodyHideSupplyCrate"}.Contains(name) && !name.Contains("DeskLamp") && !name.Contains("Computer") && !name.Contains("CeilingLight") && !name.Contains("Security") && !name.Contains("LampPost")) continue;
            var go=PrefabUtility.LoadPrefabContents(path);
            try {
                var rs=go.GetComponentsInChildren<Renderer>(true);var bounds=rs.Length==0?new Bounds():rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);
                log.AppendLine(path+" | center="+bounds.center.ToString("F3")+" size="+bounds.size.ToString("F3")+" colliders="+go.GetComponentsInChildren<Collider>(true).Length+" materials="+string.Join(",",rs.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(AssetDatabase.GetAssetPath).Distinct()));
            } finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        File.WriteAllText(Evidence+"/prefab-dimensions.txt",log.ToString());
    }
}
