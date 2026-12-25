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

// VOCAL CORD VORTEX only. Commands arrive through Library/VocalReconstruction.request, as for Sinus.
[InitializeOnLoad]
public static partial class VocalReconstruction
{
    const string ScenePath="Assets/Scenes/VOCAL CORD VORTEX.unity",Folder="Assets/CampaignRedesign/VocalCordVortex",Evidence="Docs/CampaignRedesign/Evidence/vocal-cord-vortex",Request="Library/VocalReconstruction.request";
    const string World="VOCAL CORD / station",Mission="Cold State | Vocal Cord station",Legacy="Legacy Vocal Cord objects / preserved";
    static readonly HashSet<string> assets=new HashSet<string>();
    static TMP_FontAsset font;static Transform world,solid,dressing;
    static VocalReconstruction(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var compiled=File.GetLastWriteTimeUtc(typeof(VocalReconstruction).Assembly.Location);
        if((DateTime.UtcNow-compiled).TotalSeconds<6)return;
        if(Directory.GetFiles("Assets/Editor","VocalReconstruction*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        var command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);
        try{
            Require(File.ReadAllText(".git/HEAD").Trim()=="ref: refs/heads/codex/cold-state-campaign-redesign","Campaign branch required.");
            var scene=SceneManager.GetActiveScene();if(scene.IsValid()&&scene.isDirty){Directory.CreateDirectory("Library/VocalRecovery");EditorSceneManager.SaveScene(scene,"Library/VocalRecovery/unsaved-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",true);}
            File.Delete(Evidence+"/"+command+".error");
            Dispatch(command);
            File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));
        }catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static void Dispatch(string command)
    {
        if(command=="audit")Audit();else if(command=="kit")Kit();else if(command.StartsWith("sheet"))Sheet(command);else Run(command);
    }
    static partial void Run(string command);
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
    static void Open()=>EditorSceneManager.OpenScene(ScenePath);
    static void Save(){foreach(var c in All<Component>())if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    static readonly Dictionary<string,string> resolved=new Dictionary<string,string>();
    static string Resolve(string name)
    {
        if(resolved.TryGetValue(name,out var known)){assets.Add(known);return known;}string asked=name;
        // "Pack/Name" picks one of two packs that share a prefab name.
        string pack=name.Contains("/")?name.Split('/')[0]:"";name=name.Split('/').Last();
        var matches=AssetDatabase.FindAssets(name+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name&&p.Contains(pack)).OrderBy(p=>p).ToArray();Require(matches.Length>0,"Missing existing prefab: "+name);assets.Add(matches[0]);resolved[asked]=matches[0];return matches[0];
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
        Open();var log=new StringBuilder("Vocal Cord baseline before scene edits.\n");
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
RenderSettings.fog=false;var all=All<Renderer>().Where(r=>!(r is ParticleSystemRenderer)).Select(r=>r.bounds.center).ToArray();var mid=new Vector3((all.Min(v=>v.x)+all.Max(v=>v.x))/2,0,(all.Min(v=>v.z)+all.Max(v=>v.z))/2);log.AppendLine("MID "+mid);Capture("before-overhead",p+Vector3.up*180,p,true,110);RenderSettings.fog=fog;
        File.WriteAllText(Evidence+"/baseline-inventory.txt",log.ToString());
    }
    // Sizes and pivots of the office modules, measured unrotated at scale 1.
    static void Kit()
    {
        Open();var log=new StringBuilder();
        foreach(var path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/LowPolyOfficeInterior/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p=>p)){
            if(path.Contains("Int_Food")||path.Contains("Curtains"))continue;var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length>0){var b=Bounds(go);log.AppendLine(path.Substring(38)+" min"+b.min.ToString("F2")+" max"+b.max.ToString("F2")+" kids["+string.Join(",",go.GetComponentsInChildren<Transform>().Skip(1).Select(t=>t.name).Take(8))+"] mats["+string.Join(",",rs.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.name).Distinct())+"]");}Object.DestroyImmediate(go);}
        foreach(var n in new[]{"SM_Prop_Container_01","SM_Prop_Barrel_01","SM_Prop_Fence_01","SM_Prop_Fence_Wire_01"})foreach(var g in AssetDatabase.FindAssets(n+" t:Prefab"))log.AppendLine("ALT "+AssetDatabase.GUIDToAssetPath(g));
        foreach(var word in new[]{"Fence","Barrel","Truck","Crate","Pallet","Palm","StreetL","Lamp","Barrier","BaseWall","Net_","Armory","Ammo","Jeep","SUV","Car_","FX_Fire","FX_Smoke","FX_Ember","Book","Folder","Paper","Box_"})foreach(var g in AssetDatabase.FindAssets(word+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("Polygon")||p.Contains("Synty")||p.Contains("FX")).Distinct())log.AppendLine("SYNTY "+g);
        File.WriteAllText(Evidence+"/office-kit.txt",log.ToString());
    }
    // Labelled picture of candidate models. Request: "sheet-name|columns|spacing|scale|A,B,C".
    static void Sheet(string command)
    {
        Open();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);var a=File.ReadAllText(Evidence+"/../"+command+".txt").Trim().Split('|');int cols=int.Parse(a[0]);float gap=float.Parse(a[1]),scale=float.Parse(a[2]);var names=a[3].Split(',');var root=Group("Sheet",null);root.position=new Vector3(3000,0,3000);var o=root.position;
        var sun=new GameObject("Sheet sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.3f;sun.transform.rotation=Quaternion.Euler(45,-25,0);RenderSettings.fog=false;
        for(int i=0;i<names.Length;i++){var at=o+new Vector3(i%cols*gap,0,-(i/cols)*gap);try{var g=Prop(names[i],root,at,0,1,false);var b=Bounds(g);File.AppendAllText(Evidence+"/model-sizes.txt",names[i]+" "+b.size.ToString("F2")+" pivot "+(at-b.center).ToString("F2")+"\n");Object.DestroyImmediate(g);Prop(names[i],root,at,180,scale*Mathf.Min(1,gap*.8f/scale/Mathf.Max(b.size.x,b.size.y,b.size.z)),false);}catch(Exception e){File.AppendAllText(Evidence+"/model-sizes.txt",names[i]+" "+e.Message+"\n");continue;}var t=Group("L",root).gameObject.AddComponent<TextMeshPro>();t.font=font;t.text=names[i];t.fontSize=gap*1.1f;t.alignment=TextAlignmentOptions.Center;t.color=Color.white;t.enableWordWrapping=false;t.transform.SetPositionAndRotation(at+new Vector3(0,.1f,-gap*.42f),Quaternion.Euler(55,0,0));}
        int rows=(names.Length+cols-1)/cols;float w=(cols-1)*gap,h=(rows-1)*gap;var mid=o+new Vector3(w/2,0,-h/2);Capture(command,mid+Quaternion.Euler(55,0,0)*Vector3.back*300,mid,true,Mathf.Max(h*.82f+gap,(w+gap)*.5f*9/16f)*.62f+gap*.2f);Open();
    }
    static Material Tint(string name,Color color)
    {
        Directory.CreateDirectory(Folder);var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);EditorUtility.SetDirty(m);return m;
    }
    static void Capture(string name,Vector3 position,Vector3 target,bool ortho=false,float size=65,float fov=52)
    {
        var go=new GameObject("Vocal evidence camera");var c=go.AddComponent<Camera>();c.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position,Mathf.Abs((target-position).normalized.y)>.99f?Vector3.forward:Vector3.up));c.orthographic=ortho;c.orthographicSize=size;c.fieldOfView=fov;c.nearClipPlane=.1f;c.farClipPlane=1400;c.cullingMask=Camera.main!=null?Camera.main.cullingMask:~((1<<9)|(1<<13)|(1<<16));var rt=new RenderTexture(1600,900,24);var old=RenderTexture.active;
        try{if(Camera.main!=null){c.clearFlags=Camera.main.clearFlags;c.backgroundColor=Camera.main.backgroundColor;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(c).renderPostProcessing=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main).renderPostProcessing;}rt.Create();c.targetTexture=rt;RenderPipeline.SubmitRenderRequest(c,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);}finally{RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);}
    }
}
