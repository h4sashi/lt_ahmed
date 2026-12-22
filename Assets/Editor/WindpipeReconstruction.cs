using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class WindpipeReconstruction
{
    const string ScenePath="Assets/Scenes/WINDPIPE SURREAL.unity",Folder="Assets/CampaignRedesign/WindpipeSurreal",Evidence="Docs/CampaignRedesign/Evidence/windpipe-surreal",Request="Library/WindpipeReconstruction.request";
    const string World="WINDPIPE / industrial exchange in the ruined valley",Mission="Cold State | Windpipe exchange";
    static readonly HashSet<string> assets=new HashSet<string>();
    static TMP_FontAsset font;static Transform world,solid,dressing;static NavMeshSurface surface;
    static WindpipeReconstruction(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var compiled=File.GetLastWriteTimeUtc(typeof(WindpipeReconstruction).Assembly.Location);
        if((DateTime.UtcNow-compiled).TotalSeconds<6)return;
        if(Directory.GetFiles("Assets/Editor","WindpipeReconstruction*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        var command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);
        try{
            Require(File.ReadAllText(".git/HEAD").Trim()=="ref: refs/heads/codex/cold-state-campaign-redesign","Campaign branch required.");
            var scene=SceneManager.GetActiveScene();if(scene.IsValid()&&scene.isDirty){Directory.CreateDirectory("Library/WindpipeRecovery");EditorSceneManager.SaveScene(scene,"Library/WindpipeRecovery/unsaved-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",true);}
            File.Delete(Evidence+"/"+command+".error");
            if(command=="report-page")ApplyReportPage();else if(command=="patrol-audit")AuditPatrols();else if(command=="patrol-routes")BuildSeparatedPatrols();else if(command=="patrol-playtest")PlaytestPatrols();else if(command=="voice-install")InstallWindpipeVoice();else if(command=="voice-validate"){Open();ValidateWindpipeVoice();}else if(command=="voice-playtest")PlaytestWindpipeVoice();else if(command=="courier-book")BuildCourierBook();else if(command=="departure")BuildScriptedDeparture();else if(command=="depth")BuildInvestigationDepth();else if(command=="audit")Audit();else if(command=="build")Build();else if(command=="stealth")BuildStealthPass();else if(command=="validate")Validate();else if(command=="capture")CaptureFinal();else if(command=="camera-polish"){Open();ConfigureGameplayCamera();Save();Validate();CaptureFinal();}else if(command=="surface-polish"){Open();PolishSurfaceLayers();Save();Validate();CaptureFinal();}else if(command=="surface-review")ReviewSurfaces();else if(command=="tree-review")ReviewTrees();else if(command=="prop-review")ReviewIndustrialProps();else if(command=="refine")RefineVisuals();else if(command=="polish")Polish();else if(command=="repair-patrols"){Open();world=All<Transform>().Single(t=>t.name==World);var routes=world.Cast<Transform>().FirstOrDefault(t=>t.name=="Retained enemy identities / new patrol circuits");if(routes!=null)Object.DestroyImmediate(routes.gameObject);Patrols(All<NPCController>());Save();Validate();CaptureFinal();}else if(command=="playtest")Playtest();else if(command=="views")PlaytestViews();else if(command=="cleanup"){CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.None;Open();}else throw new ArgumentException(command);
            File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));
        }catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static void Require(bool pass,string text){if(!pass)throw new InvalidOperationException(text);}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
    static void Open()=>EditorSceneManager.OpenScene(ScenePath);
    static void Save(){foreach(var c in All<Component>())if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
    static string Resolve(string name)
    {
        var matches=AssetDatabase.FindAssets(name+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name).OrderBy(p=>p).ToArray();Require(matches.Length>0,"Missing existing prefab: "+name);assets.Add(matches[0]);return matches[0];
    }
    static Bounds Bounds(GameObject go){var rs=go.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer)).ToArray();Require(rs.Length>0,"Missing mesh: "+go.name);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static GameObject Prop(string name,Transform parent,Vector3 floor,float yaw=0,float scale=1,bool collide=true)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(name)),parent);go.transform.SetPositionAndRotation(floor,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*scale;var b=Bounds(go);go.transform.position+=Vector3.up*(floor.y-b.min.y);SetCollision(go,collide);return go;
    }
    static GameObject Fit(string name,Transform parent,Vector3 center,Vector3 size,float yaw=0,bool collide=true)
    {
        var go=Prop(name,parent,Vector3.zero,0,1,false);var b=Bounds(go);var local=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad))>.5f?new Vector3(size.z,size.y,size.x):size;
        go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(local.x/Mathf.Max(.001f,b.size.x),local.y/Mathf.Max(.001f,b.size.y),local.z/Mathf.Max(.001f,b.size.z)));go.transform.rotation=Quaternion.Euler(0,yaw,0);b=Bounds(go);go.transform.position+=center-b.center;SetCollision(go,collide);return go;
    }
    static void SetCollision(GameObject go,bool collide){foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var t in go.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=0;t.gameObject.isStatic=true;}if(collide){var b=Bounds(go);var c=go.AddComponent<BoxCollider>();c.center=go.transform.InverseTransformPoint(b.center);var s=go.transform.InverseTransformVector(b.size);c.size=new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z));}}
    static void Audit()
    {
        Open();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var log=new StringBuilder("Windpipe baseline before scene edits.\n");
        foreach(var r in SceneManager.GetActiveScene().GetRootGameObjects())log.AppendLine("ROOT "+r.name+" "+r.transform.position+" active="+r.activeSelf);
        foreach(var c in All<Component>().Where(c=>c is PlayerScript||c is NPCController||c is MissionObjective||c is ArrowTrigger||c is NavMeshSurface||c is BodyHidingSpot||c is DialogueTrigger||c is Light||c is PlayableDirector))log.AppendLine(c.GetType().Name+" "+Hierarchy(c.transform)+" "+c.transform.position+" enabled="+(c is Behaviour b?b.enabled:true));
        foreach(var d in All<DialogueTrigger>())log.AppendLine("LORE "+JsonUtility.ToJson(d.dialogue));
        foreach(var r in All<Renderer>().Where(r=>r.GetComponentInParent<Canvas>()==null&&!(r is SkinnedMeshRenderer)&&!(r is ParticleSystemRenderer)))log.AppendLine("MESH "+Hierarchy(r.transform)+" "+r.bounds+" "+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject));
        File.WriteAllText(Evidence+"/baseline-inventory.txt",log.ToString());
        var player=All<PlayerScript>().Single();Capture("before-overhead",player.transform.position+new Vector3(70,100,70),player.transform.position+new Vector3(0,0,-35),true,85);
        Capture("before-gameplay",Camera.main.transform.position,player.transform.position);
        var names=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/PolygonBattleRoyale","Assets/PolygonMilitary"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>System.Text.RegularExpressions.Regex.IsMatch(p,"Tank|Pipe|Refin|Ruin|Watch|Warehouse|Shed|Hangar|Tent|Truck|Mountain|Rock|Tree|Road|Wall|Stair|Roof",System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        File.WriteAllText(Evidence+"/available-environment.txt",string.Join("\n",names));
    }
    static void Capture(string name,Vector3 position,Vector3 target,bool ortho=false,float size=65)
    {
        var go=new GameObject("Windpipe evidence camera");var c=go.AddComponent<Camera>();c.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));c.orthographic=ortho;c.orthographicSize=size;c.fieldOfView=52;c.nearClipPlane=.1f;c.farClipPlane=1400;c.cullingMask=Camera.main!=null?Camera.main.cullingMask:~((1<<9)|(1<<13)|(1<<16));var rt=new RenderTexture(1600,900,24);var old=RenderTexture.active;
        try{if(Camera.main!=null){c.clearFlags=Camera.main.clearFlags;c.backgroundColor=Camera.main.backgroundColor;}rt.Create();c.targetTexture=rt;RenderPipeline.SubmitRenderRequest(c,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);}finally{RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);}
    }
    static partial void Build();static partial void Validate();static partial void CaptureFinal();static partial void Playtest();
}
