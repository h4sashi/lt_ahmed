using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class TakedownPoseReview
{
    static TakedownPoseReview() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (!File.Exists("Library/TakedownPoseReview.request") || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete("Library/TakedownPoseReview.request");
        try { Render(); } catch (Exception e) { File.WriteAllText("Library/TakedownPoseReview-error.txt", e.ToString()); Debug.LogException(e); }
    }
    static float Foot(Animator a) => Mathf.Min(a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, a.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
    public static void Render()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var previous = GraphicsSettings.defaultRenderPipeline; var quality = QualitySettings.renderPipeline;
        var materials = new System.Collections.Generic.List<Material>();
        var target = new RenderTexture(480,480,24); var tile = new Texture2D(480,480,TextureFormat.RGB24,false);
        var sheet = new Texture2D(2400,960,TextureFormat.RGB24,false);
        var oldTarget = RenderTexture.active;
        try
        {
            GraphicsSettings.defaultRenderPipeline = null; QualitySettings.renderPipeline = null;
            var camera = EditorUtility.CreateGameObjectWithHideFlags("Pose camera", HideFlags.HideAndDontSave, typeof(Camera)).GetComponent<Camera>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
            camera.scene = scene; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.18f,.2f,.24f);
            camera.orthographic = true; camera.orthographicSize = 1.9f; camera.targetTexture = target;
            var light = new GameObject("Pose light").AddComponent<Light>(); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(light.gameObject, scene);
            light.type = LightType.Directional; light.intensity = 1.5f; light.transform.rotation = Quaternion.Euler(35,-35,0);
            foreach (int index in new[] {6,8})
            {
                for (int frame=0;frame<5;frame++)
                {
                    var root = new GameObject("Player"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/Ahmed.prefab"),root.transform);
                    var a=model.GetComponentInChildren<Animator>(); a.Rebind(); a.Update(0);
                    CharacterVisualScale.FitStanding(model.transform,a,model.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);
                    float opening=Foot(a);
                    var enemy=new GameObject("Enemy"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(enemy,scene);
                    var v=enemy.AddComponent<Animator>(); v.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                    enemy.AddComponent<EnemyModelReplacement>().ApplyModel(new EnemyModelCatalog.Entry {id="taliban",model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/Taliban.prefab")});
                    foreach(var actor in new[]{root,enemy}) foreach(var renderer in actor.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterials=renderer.sharedMaterials.Select(original=>{
                            var m=new Material(Shader.Find("Standard")); materials.Add(m);
                            m.mainTexture=original.HasProperty("_BaseMap")?original.GetTexture("_BaseMap"):original.mainTexture;
                            m.color=actor==root?new Color(.7f,.85f,1):new Color(1,.8f,.7f); return m;
                        }).ToArray();
                    var pair=new PairedTakedown {animatorId=index+1,attackerState=TakedownContact.Pairs[index]+"_Att",victimState=TakedownContact.Pairs[index]+"_Vic"};
                    PairedTakedownAlignment.TryGetOffset(a,v,pair,root.transform,enemy.transform,out var offset); root.transform.position=offset;
                    PairedTakedown.SetAnimatorSelection(a,true,index+1); PairedTakedown.SetAnimatorSelection(v,true,index+1);
                    a.Play(pair.AttackerStatePath,0,0);v.Play(pair.VictimStatePath,0,0);a.Update(0);v.Update(0);a.transform.position+=Vector3.up*(opening-Foot(a));
                    float phase=new[]{.15f,.3f,.45f,.65f,.8f}[frame];
                    a.Play(pair.AttackerStatePath,0,phase);v.Play(pair.VictimStatePath,0,phase);a.Update(0);v.Update(0);
                    var solver=root.AddComponent<TakedownContact>();solver.Begin(a,v,pair);solver.Apply();
                    Vector3 centre=(a.GetBoneTransform(HumanBodyBones.Hips).position+v.GetBoneTransform(HumanBodyBones.Hips).position)*.5f+Vector3.up*.4f;
                    camera.transform.position=centre+new Vector3(6,1.5f,4);camera.transform.LookAt(centre);camera.Render();
                    RenderTexture.active=target;tile.ReadPixels(new Rect(0,0,480,480),0,0);tile.Apply();
                    sheet.SetPixels(frame*480,index==6?480:0,480,480,tile.GetPixels());
                    Object.DestroyImmediate(root);Object.DestroyImmediate(enemy);
                }
            }
            sheet.Apply(); File.WriteAllBytes("/private/tmp/lt-ahmed-stab-choke-review.png",sheet.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=oldTarget; GraphicsSettings.defaultRenderPipeline=previous; QualitySettings.renderPipeline=quality;
            EditorSceneManager.ClosePreviewScene(scene); Object.DestroyImmediate(target);Object.DestroyImmediate(tile);Object.DestroyImmediate(sheet);
            foreach(var material in materials) Object.DestroyImmediate(material);
        }
    }
}
