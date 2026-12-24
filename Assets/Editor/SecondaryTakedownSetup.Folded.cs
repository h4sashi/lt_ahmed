using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class SecondaryTakedownSetup
{
    // Pictures of a guard folded by a takedown, from four sides, and the posed body for measuring.
    static bool repaired;
    static void Folded(string model)
    {
        var folder="Library/GuardFold"+(repaired?"/after":"");Directory.CreateDirectory(folder);var scene=EditorSceneManager.NewPreviewScene();
        try{
            foreach(var (move,at) in new[]{("DiveDrop",.72f),("DoubleKnee",.45f),("SpinKick",.7f),("DiveDrop",.02f)}){
                var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/"+model+".prefab"),scene);v.SetActive(true);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                using(var pose=new Puppet(v,Clip(Pack+"AS_AB_T_"+move+"_React.fbx"))){pose.At(at);var hips=(pose.Bone(HumanBodyBones.Hips)*2+pose.Bone(HumanBodyBones.Chest))/3;
                    var skin=v.GetComponentInChildren<SkinnedMeshRenderer>();var baked=new Mesh();skin.BakeMesh(baked);File.WriteAllLines(folder+"/"+model+"-"+move+at+".txt",baked.vertices.Select(p=>p.x+" "+p.y+" "+p.z));
                    foreach(var cull in new[]{2f,0f}){var material=new Material(skin.sharedMaterial);material.SetFloat("_Cull",cull);skin.sharedMaterial=material;
                        for(int side=0;side<4;side++)Close(scene,folder+"/"+model+"-"+move+at+"-"+(cull==0?"both":"front")+"-"+side,hips,Quaternion.Euler(25,side*90,0)*Vector3.back);}
                    Object.DestroyImmediate(baked);}
                Object.DestroyImmediate(v);}
        }finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    static void Close(UnityEngine.SceneManagement.Scene scene,string path,Vector3 focus,Vector3 from)
    {
        var go=new GameObject("cam");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);var cam=go.AddComponent<Camera>();cam.scene=scene;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.9f,.2f,.9f);cam.fieldOfView=30;cam.nearClipPlane=.05f;go.transform.position=focus+from*2.4f;go.transform.LookAt(focus);
        var lamp=new GameObject("sun");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lamp,scene);lamp.transform.rotation=go.transform.rotation*Quaternion.Euler(20,-25,0);var sun=lamp.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=2;
        var rt=new RenderTexture(480,480,24);cam.targetTexture=rt;foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<SkinnedMeshRenderer>()))r.forceMatrixRecalculationPerRender=true;
        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(480,480,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,480,480),0,0);tex.Apply();File.WriteAllBytes(path+".png",tex.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);Object.DestroyImmediate(lamp);
    }
}
