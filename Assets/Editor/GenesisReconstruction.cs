using System;
using System.Collections;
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
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class GenesisReconstruction
{
    const string ScenePath="Assets/Scenes/GENESIS OF BREATH.unity";
    const string Folder="Assets/CampaignRedesign/GenesisOfBreath";
    const string Evidence="Docs/CampaignRedesign/Evidence/genesis-of-breath";
    const string Request="Library/GenesisReconstruction.request";
    static GenesisReconstruction(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var compiled=File.GetLastWriteTimeUtc(typeof(GenesisReconstruction).Assembly.Location);
        var runtime=File.GetLastWriteTimeUtc(typeof(MissionFlowController).Assembly.Location);
        // Unity can copy a new assembly before its queued domain reload has run.
        // Leave the request pending so the old loaded authoring code cannot consume it.
        if((DateTime.UtcNow-compiled).TotalSeconds<5||(DateTime.UtcNow-runtime).TotalSeconds<5)return;
        if(Directory.GetFiles("Assets/Editor","GenesisReconstruction*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)||Directory.GetFiles("Assets/Scripts/Missions","*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>runtime)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        string command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);
        try{
            Require(File.ReadAllText(".git/HEAD").Trim()=="ref: refs/heads/codex/cold-state-campaign-redesign","Use the existing campaign redesign branch.");
            var scene=SceneManager.GetActiveScene();if(scene.IsValid()&&scene.isDirty){Directory.CreateDirectory("Library/GenesisRecovery");EditorSceneManager.SaveScene(scene,"Library/GenesisRecovery/unsaved-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".unity",true);}
            File.Delete(Evidence+"/"+command+".error");File.Delete(Evidence+"/"+command+".done");
            Dispatch(command);File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));
        }catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static void Dispatch(string command)
    {
        if(command=="campaign-finalize"){CampaignEnvironment();CampaignInstall();CampaignCapture();}
        else if(command=="campaign-cleanup"){
            CampaignProgressionManager.ClearValidationProfile();
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.None;
            Open();
        }
        else if(command=="campaign-review")CampaignReview();
        else if(command=="usability-audit")UsabilityAudit();
        else if(command=="usability-fix")UsabilityFix();
        else if(command=="usability-playtest")UsabilityPlaytest();
        else if(command=="world-health-fix"){Open();RestoreGenesisHealthHud(All<PlayerHealth>().Single());Save();}
        else if(command=="recovery-install"){Open();BuildGenesisRecovery(All<MissionFlowController>().Single());Save();CampaignValidate();}
        else if(command=="recovery-playtest")RecoveryPlaytest();
        else if(command=="recovery-rig-audit")RecoveryRigAudit();
        else if(command=="campaign-environment")CampaignEnvironment();
        else if(command=="campaign-install")CampaignInstall();
        else if(command=="campaign-validate")CampaignValidate();
        else if(command=="campaign-playtest")CampaignPlaytest();
        else if(command=="campaign-capture")CampaignCapture();
        else if(command=="polish-audit")PolishAudit();
        else if(command=="polish")Polish();
        else if(command=="polish-capture")PolishCapture();
        else if(command=="audit")Audit();
        else if(command=="build")Build();
        else if(command=="validate")Validate();
        else if(command=="capture")CaptureLayout();
        else if(command=="playtest")Playtest();
        else throw new ArgumentException(command);
    }
    static partial void Build();static partial void Validate();static partial void Playtest();
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
    static void Open()=>EditorSceneManager.OpenScene(ScenePath);
    static void Save(){EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());foreach(var c in All<Component>())if(c!=null&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    static readonly string[] PreviewNames={"Floor2_01","Wall2_01","Wall2_03","StreetDoorFrame_01","Window2_01","Ceiling2_01","Roof_02","SM_Prop_Cinderblock_Wall_01","SM_Env_Ground_Square_02","SM_Prop_Barricade_01","SM_Prop_Generator_Small_01","SM_Prop_Light_Portable_01","Cabinet1_C1","BookCase1_C1","Sofa1_C1","SM_Prop_Cable_01"};
    static string Resolve(string name)
    {
        var paths=AssetDatabase.FindAssets(name+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name).OrderBy(p=>p).ToArray();
        Require(paths.Length>0,"No verified prefab: "+name);return paths[0];
    }
    static void Audit()
    {
        Open();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        if(!File.Exists(Evidence+"/baseline.unity"))File.Copy(ScenePath,Evidence+"/baseline.unity");
        var log=new StringBuilder();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())log.AppendLine("ROOT "+root.name+" "+root.transform.position+" active="+root.activeSelf);
        foreach(var c in All<Component>().Where(c=>c is PlayerScript||c is NPCController||c is MissionObjective||c is ArrowTrigger||c is NavMeshSurface||c is BodyHidingSpot||c is DialogueTrigger||c is Light||c is MinimapFollow||c is PlayableDirector))log.AppendLine(c.GetType().Name+" "+Hierarchy(c.transform)+" "+c.transform.position+" active="+c.gameObject.activeInHierarchy+" enabled="+(c is Behaviour b?b.enabled:true));
        foreach(var r in All<Renderer>().Where(r=>!(r is ParticleSystemRenderer)&&r.GetComponentInParent<Canvas>()==null&&r.gameObject.layer!=9&&!(r is SkinnedMeshRenderer)))log.AppendLine("RENDER "+Hierarchy(r.transform)+" center="+r.bounds.center.ToString("F2")+" size="+r.bounds.size.ToString("F2")+" asset="+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject));
        foreach(var d in All<DialogueTrigger>())log.AppendLine("LORE "+JsonUtility.ToJson(d.dialogue));
        foreach(var g in All<NPCController>())log.AppendLine("GUARD "+g.name+" waypoints="+string.Join(";",g.waypoints.Select(w=>w.transform.position.ToString("F2"))));
        File.WriteAllText(Evidence+"/baseline-inventory.txt",log.ToString());
        Capture("before-overview",new Vector3(65,100,80),new Vector3(6,0,-30),true,68);
        Capture("before-entry",new Vector3(12,9,19),new Vector3(3,1,-6));
        Capture("before-post",new Vector3(-18,8,-34),new Vector3(0,1,-44));
        var sheet=new Texture2D(960,Mathf.CeilToInt(PreviewNames.Length/4f)*240,TextureFormat.RGB24,false);var inventory=new StringBuilder();
        for(int i=0;i<PreviewNames.Length;i++){
            var matches=AssetDatabase.FindAssets(PreviewNames[i]+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==PreviewNames[i]).OrderBy(p=>p).ToArray();
            if(matches.Length==0){inventory.AppendLine("NOT AVAILABLE: "+PreviewNames[i]);continue;}
            string path=matches[0];var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);var preview=new PreviewRenderUtility();
            try{var instance=Object.Instantiate(source);preview.AddSingleGO(instance);var rs=instance.GetComponentsInChildren<Renderer>();var bounds=rs.Length>0?rs[0].bounds:new Bounds(Vector3.zero,Vector3.one);foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);
                inventory.AppendLine(i+" "+path+" center="+bounds.center.ToString("F3")+" size="+bounds.size.ToString("F3"));
                preview.camera.transform.position=bounds.center+new Vector3(1,.65f,-1).normalized*Mathf.Max(.4f,bounds.size.magnitude*1.6f);preview.camera.transform.LookAt(bounds.center);preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=1000;preview.camera.fieldOfView=35;preview.camera.clearFlags=CameraClearFlags.Color;preview.camera.backgroundColor=new Color(.09f,.12f,.15f);preview.lights[0].intensity=1.2f;preview.lights[0].transform.rotation=Quaternion.Euler(35,25,0);preview.lights[1].intensity=.7f;
                preview.BeginStaticPreview(new Rect(0,0,240,240));preview.Render(true);var tex=preview.EndStaticPreview();sheet.SetPixels((i%4)*240,(Mathf.CeilToInt(PreviewNames.Length/4f)-1-i/4)*240,240,240,tex.GetPixels());Object.DestroyImmediate(tex);
            }finally{preview.Cleanup();}
        }
        sheet.Apply();File.WriteAllBytes(Evidence+"/prefab-contact-sheet.png",sheet.EncodeToPNG());Object.DestroyImmediate(sheet);File.WriteAllText(Evidence+"/verified-prefabs.txt",inventory.ToString());
    }
    static void Capture(string name,Vector3 position,Vector3 target,bool ortho=false,float size=40)
    {
        var go=new GameObject("Genesis native evidence camera");var camera=go.AddComponent<Camera>();camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));camera.orthographic=ortho;camera.orthographicSize=size;camera.fieldOfView=55;camera.nearClipPlane=.05f;camera.farClipPlane=600;camera.cullingMask=~((1<<9)|(1<<16));var rt=new RenderTexture(1280,800,24);var old=RenderTexture.active;
        try{camera.targetTexture=rt;rt.Create();UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.DestroyImmediate(tex);}finally{RenderTexture.active=old;camera.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(go);}
    }
}
