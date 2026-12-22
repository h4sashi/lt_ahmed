using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using LtAhmed.Missions;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// LARYNX LABYRINTH only. Commands arrive through Library/LarynxReconstruction.request, as for Windpipe.
[InitializeOnLoad]
public static partial class LarynxReconstruction
{
    const string ScenePath="Assets/Scenes/LARYNX LABYRINTH.unity",Folder="Assets/CampaignRedesign/LarynxLabyrinth",Evidence="Docs/CampaignRedesign/Evidence/larynx-labyrinth",Request="Library/LarynxReconstruction.request";
    const string World="LARYNX / added set pieces",Mission="Cold State | Larynx nineteen marks",Legacy="Legacy Larynx objects / preserved";
    static readonly HashSet<string> assets=new HashSet<string>();
    static TMP_FontAsset font;static Transform world,solid,dressing;
    static LarynxReconstruction(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var compiled=File.GetLastWriteTimeUtc(typeof(LarynxReconstruction).Assembly.Location);
        if((DateTime.UtcNow-compiled).TotalSeconds<6)return;
        if(Directory.GetFiles("Assets/Editor","LarynxReconstruction*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        var command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);
        try{
            Require(File.ReadAllText(".git/HEAD").Trim()=="ref: refs/heads/codex/cold-state-campaign-redesign","Campaign branch required.");
            var scene=SceneManager.GetActiveScene();if(scene.IsValid()&&scene.isDirty){Directory.CreateDirectory("Library/LarynxRecovery");EditorSceneManager.SaveScene(scene,"Library/LarynxRecovery/unsaved-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",true);}
            File.Delete(Evidence+"/"+command+".error");
            Dispatch(command);
            File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));
        }catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static void Dispatch(string command)
    {
        if(command=="audit")Audit();else Run(command);
    }
    static partial void Run(string command);
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
    static void Open()=>EditorSceneManager.OpenScene(ScenePath);
    static void Save(){foreach(var c in All<Component>())if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    static string Resolve(string name)
    {
        // "Pack/Name" picks one of two packs that share a prefab name.
        string pack=name.Contains("/")?name.Split('/')[0]:"";name=name.Split('/').Last();
        var matches=AssetDatabase.FindAssets(name+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name&&p.Contains(pack)).OrderBy(p=>p).ToArray();Require(matches.Length>0,"Missing existing prefab: "+name);assets.Add(matches[0]);return matches[0];
    }
    static Bounds Bounds(GameObject go){var rs=go.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer)).ToArray();Require(rs.Length>0,"Missing mesh: "+go.name);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static GameObject Prop(string name,Transform parent,Vector3 floor,float yaw=0,float scale=1,bool collide=true)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(name)),parent);go.transform.SetPositionAndRotation(floor,Quaternion.identity);go.transform.localScale=Vector3.one*scale;SetCollision(go,collide);go.transform.rotation=Quaternion.Euler(0,yaw,0);var b=Bounds(go);go.transform.position+=Vector3.up*(floor.y-b.min.y);return go;
    }
    // Scale an existing model to an exact footprint, then turn it.
    static GameObject Fit(string name,Transform parent,Vector3 floor,Vector3 size,float yaw=0,bool collide=true)
    {
        var go=Prop(name,parent,Vector3.zero,0,1,false);var b=Bounds(go);
        go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z)));SetCollision(go,collide);
        go.transform.rotation=Quaternion.Euler(0,yaw,0);b=Bounds(go);go.transform.position+=new Vector3(floor.x-b.center.x,floor.y-b.min.y,floor.z-b.center.z);return go;
    }
    // Called while unrotated, so the box matches the model rather than its rotated bounds.
    static void SetCollision(GameObject go,bool collide){foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var t in go.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=0;t.gameObject.isStatic=true;}if(collide){var b=Bounds(go);var c=go.AddComponent<BoxCollider>();c.center=go.transform.InverseTransformPoint(b.center);var s=go.transform.InverseTransformVector(b.size);c.size=new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z));}}
    static void Audit()
    {
        Open();var log=new StringBuilder("Larynx baseline before scene edits.\n");
        void Walk(Transform t,int depth){
            var rs=t.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)).ToArray();string b="";if(rs.Length>0&&t.GetComponent<RectTransform>()==null){var x=rs[0].bounds;foreach(var r in rs)x.Encapsulate(r.bounds);b=" B["+x.min.x.ToString("F1")+".."+x.max.x.ToString("F1")+" | "+x.min.y.ToString("F1")+".."+x.max.y.ToString("F1")+" | "+x.min.z.ToString("F1")+".."+x.max.z.ToString("F1")+"]";}
            var pre=PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
            log.AppendLine(new string(' ',depth)+t.name+(t.gameObject.activeSelf?"":" (off)")+" p"+t.position.ToString("F1")+" ry"+t.eulerAngles.y.ToString("F0")+" s"+t.lossyScale.x.ToString("F2")+b+" {"+string.Join(",",t.GetComponents<Component>().Where(c=>c!=null&&!(c is Transform)&&!(c is MeshFilter)).Select(c=>c.GetType().Name+(c is Behaviour h&&!h.enabled||c is Collider k&&!k.enabled||c is Renderer m&&!m.enabled?"-":"")))+"}"+(pre?" @"+Path.GetFileName(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)):""));
            if(t.GetComponent<Canvas>()!=null||t.GetComponent<Animator>()!=null||pre&&t.GetComponentInChildren<PlayerScript>(true)==null&&t.childCount>0&&rs.Length>0||depth>7)return;
            foreach(Transform c in t)Walk(c,depth+1);}
        foreach(var r in SceneManager.GetActiveScene().GetRootGameObjects())Walk(r.transform,0);
        log.AppendLine("== lighting ambient "+RenderSettings.ambientMode+" "+RenderSettings.ambientLight+" "+RenderSettings.ambientSkyColor+" fog "+RenderSettings.fog+" "+RenderSettings.fogMode+" "+RenderSettings.fogColor+" "+RenderSettings.fogDensity+" "+RenderSettings.fogStartDistance+".."+RenderSettings.fogEndDistance+" sky "+(RenderSettings.skybox!=null?RenderSettings.skybox.name:"none"));
        foreach(var l in All<Light>())log.AppendLine("LIGHT "+Hierarchy(l.transform)+" "+l.type+" "+l.transform.position.ToString("F1")+" "+l.transform.eulerAngles.ToString("F0")+" "+l.color+" i"+l.intensity+" r"+l.range+" on="+l.isActiveAndEnabled+" "+l.shadows);
        foreach(var g in All<NPCController>())log.AppendLine("GUARD "+Hierarchy(g.transform)+" "+g.transform.position.ToString("F1")+" s"+g.transform.lossyScale.x+" active="+g.gameObject.activeInHierarchy+" wps "+string.Join(" ",(g.waypoints??new Waypoint[0]).Where(w=>w!=null).Select(w=>w.transform.position.ToString("F0"))));
        foreach(var s in All<NavMeshSurface>())log.AppendLine("NAV "+Hierarchy(s.transform)+" "+s.collectObjects+" "+s.useGeometry+" mask "+s.layerMask.value+" data "+AssetDatabase.GetAssetPath(s.navMeshData)+" on="+s.isActiveAndEnabled);
        foreach(var a in All<AudioSource>())log.AppendLine("AUDIO "+Hierarchy(a.transform)+" "+(a.clip!=null?AssetDatabase.GetAssetPath(a.clip):"NO CLIP")+" loop="+a.loop+" awake="+a.playOnAwake);
        foreach(var d in All<DialogueTrigger>())log.AppendLine("LORE "+JsonUtility.ToJson(d.dialogue));
        File.WriteAllText(Evidence+"/baseline-inventory.txt",log.ToString());
        var cam=Camera.main;log.AppendLine("CAM "+cam.transform.position+cam.clearFlags+cam.backgroundColor);
        bool fog=RenderSettings.fog;var p=All<PlayerScript>().Single().transform.position;Capture("before-gameplay",p+new Vector3(-12,17,-14),p);
        RenderSettings.fog=false;Capture("before-overhead",new Vector3(40,180,-110),new Vector3(40,0,-110),true,85);Capture("before-island",new Vector3(20,95,-215),new Vector3(42,0,-105));RenderSettings.fog=fog;
        File.WriteAllText(Evidence+"/baseline-inventory.txt",log.ToString());
    }
    static Material Tint(string name,Color color)
    {
        Directory.CreateDirectory(Folder);var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);EditorUtility.SetDirty(m);return m;
    }
    static void Capture(string name,Vector3 position,Vector3 target,bool ortho=false,float size=65,float fov=52)
    {
        var go=new GameObject("Larynx evidence camera");var c=go.AddComponent<Camera>();c.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position,Mathf.Abs((target-position).normalized.y)>.99f?Vector3.forward:Vector3.up));c.orthographic=ortho;c.orthographicSize=size;c.fieldOfView=fov;c.nearClipPlane=.1f;c.farClipPlane=1400;c.cullingMask=Camera.main!=null?Camera.main.cullingMask:~((1<<9)|(1<<13)|(1<<16));var rt=new RenderTexture(1600,900,24);var old=RenderTexture.active;
        try{if(Camera.main!=null){c.clearFlags=Camera.main.clearFlags;c.backgroundColor=Camera.main.backgroundColor;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main).renderPostProcessing;}rt.Create();c.targetTexture=rt;RenderPipeline.SubmitRenderRequest(c,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);}finally{RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);}
    }
}
