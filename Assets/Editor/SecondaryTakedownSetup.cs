using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Builds the secondary takedowns: import settings, animator states and the shared list.
[InitializeOnLoad]
public static partial class SecondaryTakedownSetup
{
    const string Request="Library/SecondaryTakedown.request",Evidence="Docs/SecondaryTakedowns";
    public const string Pack="Assets/Raise Creation/Acrobatic_Takedown/Animations/";
    const string Stealth="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/";
    static SecondaryTakedownSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var built=File.GetLastWriteTimeUtc(typeof(SecondaryTakedownSetup).Assembly.Location);
        if(Directory.GetFiles("Assets/Editor","*Takedown*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>built)){AssetDatabase.Refresh();return;}
        var game=File.GetLastWriteTimeUtc(typeof(PlayerScript).Assembly.Location);if(Directory.GetFiles("Assets/Scripts","*Takedown*.cs").Append("Assets/Scripts/PlayerScript.cs").Any(p=>File.GetLastWriteTimeUtc(p)>game)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        var command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);
        try{File.Delete(Evidence+"/"+command+".error");Dispatch(command);File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));}
        catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static void Dispatch(string command)
    {
        if(command=="measure"){MakeHumanoid("AS_AB_T_DiveDrop");Measure();}else Run(command);
    }
    static partial void Run(string command);

    public static AnimationClip Clip(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
    // The pack ships Generic clips. Both halves keep their authored shared origin, so the pair lines up from one point.
    public static void MakeHumanoid(string name)
    {
        foreach(var path in new[]{Pack+name+".fbx",Pack+name+"_React.fbx"}){
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);if(importer==null)throw new FileNotFoundException(path);
            var clips=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations;bool ready=importer.animationType==ModelImporterAnimationType.Human;
            foreach(var c in clips){ready&=c.lockRootRotation&&c.lockRootHeightY&&c.lockRootPositionXZ&&c.keepOriginalOrientation&&c.keepOriginalPositionXZ;c.lockRootRotation=c.lockRootHeightY=c.lockRootPositionXZ=true;c.keepOriginalOrientation=c.keepOriginalPositionY=c.keepOriginalPositionXZ=true;c.loopTime=false;c.loopPose=false;}
            if(ready)continue;importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.clipAnimations=clips;importer.SaveAndReimport();
            var avatar=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();if(avatar==null||!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("No valid human avatar: "+path);}
    }
    sealed class Puppet:IDisposable
    {
        public readonly Animator animator;readonly PlayableGraph graph;readonly AnimationClipPlayable play;public readonly AnimationClip clip;
        public Puppet(GameObject go,AnimationClip source){clip=source;animator=go.GetComponentInChildren<Animator>(true);animator.enabled=true;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.runtimeAnimatorController=null;
            graph=PlayableGraph.Create("Measure");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);play=AnimationClipPlayable.Create(graph,source);play.SetApplyFootIK(false);AnimationPlayableOutput.Create(graph,"o",animator).SetSourcePlayable(play);}
        public void At(float phase){play.SetTime(phase*clip.length);graph.Evaluate(0);}
        public Vector3 Bone(HumanBodyBones b)=>animator.GetBoneTransform(b).position;
        public void Dispose(){graph.Destroy();}
    }
    static void Measure()
    {
        var log=new StringBuilder();var scene=EditorSceneManager.NewPreviewScene();
        try{
            foreach(var (name,att,vic) in new[]{("failed",Stealth+"Paired_H2H_Stealth_FailedAttack_Att.FBX",Stealth+"Paired_H2H_Stealth_FailedAttack_Vic.FBX"),("dive",Pack+"AS_AB_T_DiveDrop.fbx",Pack+"AS_AB_T_DiveDrop_React.fbx")}){
                var a=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/Ahmed.prefab"),scene);var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);
                foreach(var g in new[]{a,v}){g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);}
                foreach(var c in a.GetComponentsInChildren<Canvas>(true).Concat(v.GetComponentsInChildren<Canvas>(true)))c.gameObject.SetActive(false);
                using(var pa=new Puppet(a,Clip(att)))using(var pv=new Puppet(v,Clip(vic))){
                    log.AppendLine("== "+name+" length "+pa.clip.length+" / "+pv.clip.length+" fps "+pa.clip.frameRate+" human "+pa.clip.isHumanMotion+" scale "+pa.animator.humanScale+" / "+pv.animator.humanScale+" root scale "+pa.animator.transform.lossyScale.y+" / "+pv.animator.transform.lossyScale.y);
                    for(int i=0;i<=30;i++){float t=i/30f;pa.At(t);pv.At(t);Vector3 ah=pa.Bone(HumanBodyBones.Hips),vh=pv.Bone(HumanBodyBones.Hips);log.AppendLine(t.ToString("F2")+" att hips "+ah.ToString("F2")+" low foot "+Mathf.Min(pa.Bone(HumanBodyBones.LeftFoot).y,pa.Bone(HumanBodyBones.RightFoot).y).ToString("F2")+" head "+pa.Bone(HumanBodyBones.Head).y.ToString("F2")+" | vic hips "+vh.ToString("F2")+" head "+pv.Bone(HumanBodyBones.Head).ToString("F2"));}
                    for(int i=0;i<12;i++){float t=i/11f;pa.At(t);pv.At(t);Picture(scene,name+"-"+i.ToString("00"),(pa.Bone(HumanBodyBones.Hips)+pv.Bone(HumanBodyBones.Hips))/2);}
                }
                Object.DestroyImmediate(a);Object.DestroyImmediate(v);
            }
        }finally{EditorSceneManager.ClosePreviewScene(scene);File.WriteAllText(Evidence+"/measure.txt",log.ToString());}
    }
    static void Picture(UnityEngine.SceneManagement.Scene scene,string name,Vector3 focus)
    {
        var go=new GameObject("cam");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);var cam=go.AddComponent<Camera>();cam.scene=scene;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.45f,.5f,.58f);cam.fieldOfView=40;cam.nearClipPlane=.05f;focus.y=Mathf.Max(1.6f,focus.y);go.transform.position=focus+new Vector3(8.2f,1f,0);go.transform.LookAt(focus);
        var lamp=new GameObject("sun");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lamp,scene);lamp.transform.rotation=Quaternion.Euler(45,-60,0);lamp.AddComponent<Light>().type=LightType.Directional;
        var rt=new RenderTexture(600,450,24);cam.targetTexture=rt;foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<SkinnedMeshRenderer>()))r.forceMatrixRecalculationPerRender=true;
        RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(600,450,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,600,450),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);Object.DestroyImmediate(lamp);
    }
}
