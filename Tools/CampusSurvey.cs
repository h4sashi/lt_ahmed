using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Run in an isolated project; this surveys authored levels without changing them.
public static class CampusSurvey
{
    public static void Run()
    {
        var report=new StringBuilder();
        foreach(string name in new[]{"GENESIS OF BREATH","PAPER TRAIL PROTOCOL","WINDPIPE SURREAL","MEMO MELTDOWN","BOARDROOM BREACH","KEYBOARD KAMIKAZE 1"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var player=Object.FindObjectsByType<PlayerScript>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault();
            var guards=Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None);
            var b=new Bounds(player!=null?player.transform.position:Vector3.zero,Vector3.one*20);
            foreach(var g in guards)b.Encapsulate(g.transform.position);
            report.AppendLine($"SCENE {name}: player={player?.transform.position} guards={guards.Length} actorBounds={b}");
            foreach(var root in scene.GetRootGameObjects())report.AppendLine($"  {root.name} active={root.activeSelf} children={root.transform.childCount}");
            foreach(var mission in Object.FindObjectsByType<MissionObjective>(FindObjectsInactive.Include,FindObjectsSortMode.None))report.AppendLine("  OBJECTIVE "+mission.Objectives);
            foreach(var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))v.enabled=false;
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
            var sun=new GameObject("Survey fill",typeof(Light));var light=sun.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;sun.transform.rotation=Quaternion.Euler(55,-30,0);
            Capture("/private/tmp/campus-survey-"+name.Replace(' ','_')+".png",b.center,Mathf.Max(30,Mathf.Max(b.size.x,b.size.z)*.65f));
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        string[] names={"SM_Prop_Container_01","SM_Prop_Container_Small_01","SM_Prop_Crate_Large_01","SM_Prop_Pallet_Loaded_01","SM_Prop_Generator_01","SM_Prop_RadioTower_01","SM_Prop_Barrier_01","SM_Prop_WireFence_01","SM_Prop_WireFence_02","SM_Bld_SmallBuilding_01","SM_Bld_Warehouse_01","SM_Bld_Tent_Open_01","SM_Env_Helipad_01","SM_Veh_Helicopter_Transport_01","SM_Veh_Truck_01","SM_Veh_SUV_01","SM_Env_Concrete_Base_01","SM_Prop_Sandbag_Straight_01","SM_Prop_Sandbag_Corner_01","SM_Prop_Barrel_Stack_01","SM_Prop_MilitaryCrate_01","SM_Env_Rock_01","SM_Env_Bush_Large_01","Palmtree1","Palmtree2","TerrainPatchGreen","Rock","Bush","Wall1_01","Floor5_01"};
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/PolygonMilitary","Assets/PolygonBattleRoyale","Assets/Lowpoly Style","Assets/LowPolyOfficeInterior"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            if(!names.Contains(Path.GetFileNameWithoutExtension(path)))continue;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var renderers=go.GetComponentsInChildren<Renderer>();if(renderers.Length==0){Object.DestroyImmediate(go);continue;}
            var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
            report.AppendLine($"ASSET {path} bounds={b} colliders={go.GetComponentsInChildren<Collider>().Length} materials={string.Join(",",renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader.name).Distinct())}");
            Object.DestroyImmediate(go);
        }
        File.WriteAllText("/private/tmp/campus-survey.txt",report.ToString());EditorApplication.Exit(0);
    }
    public static void Capture(string path,Vector3 focus,float size)
    {
        var go=new GameObject("Survey camera",typeof(Camera));var cam=go.GetComponent<Camera>();
        cam.transform.position=focus+new Vector3(.7f,1,-1)*size*2;cam.transform.LookAt(focus);
        cam.orthographic=true;cam.orthographicSize=size;cam.farClipPlane=2000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.055f,.075f,.085f);cam.cullingMask=~((1<<9)|(1<<5));
        var target=new RenderTexture(1400,900,24);cam.targetTexture=target;cam.Render();var old=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(1400,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,900),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
        RenderTexture.active=old;cam.targetTexture=null;Object.DestroyImmediate(image);Object.DestroyImmediate(target);Object.DestroyImmediate(go);
    }
}
