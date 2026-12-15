using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using LtAhmed.Missions;
using LtAhmed.Progression;
using Object = UnityEngine.Object;
using Cinemachine;
using TMPro;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEditor.Events;

public static partial class ColdStatePaperTrailSetup
{
    public const string ScenePath = "Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity";
    public const string Evidence = "Docs/CampaignRedesign/Evidence/paper-trail-protocol-1";
    public static void Audit()
    {
        try {
            Directory.CreateDirectory(Evidence);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Component>(true)).Where(c=>c!=null).ToArray();
            var log = new StringBuilder();
            log.AppendLine("Scene GUID: "+AssetDatabase.AssetPathToGUID(ScenePath));
            var catalog=Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource);
            foreach(var m in catalog.Ordered) log.AppendLine("CATALOG "+m.missionId+" "+m.campaignOrder+" "+m.scenePath+" available="+m.availableInRelease);
            foreach(var root in scene.GetRootGameObjects()) Hierarchy(root.transform,log,0);
            foreach(var c in all.Where(c=>c is PlayerScript || c is NPCController || c is MissionObjective || c is NavMeshSurface || c is MissionFlowController || c is ArrowTrigger || c is BodyHidingSpot || c is Camera || c is UnityEngine.Playables.PlayableDirector)) {
                log.AppendLine("COMPONENT "+c.GetType().Name+" "+PathOf(c.transform)+" pos="+c.transform.position+" active="+c.gameObject.activeInHierarchy);
                if(c is MissionObjective o) log.AppendLine("  TEXT "+o.Objectives);
                if(c is NPCController n) foreach(var w in n.waypoints) if(w!=null)log.AppendLine("  WAYPOINT "+w.name+" "+w.transform.position);
                if(c is MissionFlowController f) foreach(var s in f.stages)log.AppendLine("  STAGE "+s.objectiveId+" "+s.condition+" dest="+(s.destination!=null?s.destination.position.ToString():"none"));
            }
            foreach(var r in all.OfType<Renderer>().Where(r=>r.gameObject.activeInHierarchy))log.AppendLine("RENDERER "+PathOf(r.transform)+" bounds="+r.bounds+" asset="+AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(r)));
            foreach(var p in AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>new[]{"CornerDesk","Shelf4","StorageBox","Desk2_","MagazineFile","Wall","Floor"}.Any(p.Contains)))log.AppendLine("PREFAB "+p);
            foreach(var p in AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/Animation","Assets/Model"}).Select(AssetDatabase.GUIDToAssetPath).Distinct())log.AppendLine("ANIMATION "+p);
            File.WriteAllText(Evidence+"/baseline-inventory.txt",log.ToString());
            var player=all.OfType<PlayerScript>().Single();
            Capture("before-overview",new Vector3(player.transform.position.x,85,player.transform.position.z),Quaternion.Euler(90,0,0),true,60);
            Capture("before-insertion",player.transform.position+new Vector3(0,9,-12),Quaternion.Euler(28,0,0));
            Capture("before-full-layout",new Vector3(27,55,-124),Quaternion.Euler(90,0,0),true,62);
            File.WriteAllText(Evidence+"/audit.done","OK");
            EditorApplication.Exit(0);
        } catch(Exception e){Debug.LogException(e);File.WriteAllText(Evidence+"/audit.error",e.ToString());EditorApplication.Exit(1);}
    }
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
    static void Hierarchy(Transform t,StringBuilder log,int depth){log.AppendLine(new string(' ',depth)+t.name+" "+t.position+" active="+t.gameObject.activeSelf);foreach(Transform child in t)Hierarchy(child,log,depth+1);}
    public static void Capture(string name,Vector3 position,Quaternion rotation,bool ortho=false,float size=30)
    {
        var go=new GameObject("Review camera");var cam=go.AddComponent<Camera>();cam.transform.SetPositionAndRotation(position,rotation);cam.orthographic=ortho;cam.orthographicSize=size;cam.fieldOfView=55;cam.farClipPlane=500;cam.nearClipPlane=.1f;
        var rt=new RenderTexture(1600,900,24);cam.targetTexture=rt;cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
    }
}
