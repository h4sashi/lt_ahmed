using System;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class ColdStatePaperTrailSetup
{
    static void Polish()
    {
        try{
            var scene=EditorSceneManager.OpenScene(ScenePath);var manager=Object.FindFirstObjectByType<GameManager>();var cine=manager.missionCinematic;var flow=manager.authoredMission;
            world=scene.GetRootGameObjects().Single(r=>r.name=="Cold State | Paper Trail").transform.Find("Archive staging");font=flow.stages[0].presentation.objectiveText.font;amber=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/ArchiveAmber.mat");ink=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/ArchiveInk.mat");
            flow.player.transform.position=new Vector3(-8,.21f,-95);
            flow.extraction.transform.localScale=Vector3.one;flow.extraction.transform.position=new Vector3(-15,.5f,-97);
            foreach(var r in flow.extraction.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            if(flow.extraction.beacon!=null)flow.extraction.beacon.SetActive(false);
            var beacon=new GameObject("Reception extraction / amber perimeter",typeof(LineRenderer));beacon.transform.SetParent(world,false);beacon.transform.position=new Vector3(-15,.4f,-97);var line=beacon.GetComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=32;line.startWidth=line.endWidth=.1f;line.sharedMaterial=amber;
            for(int i=0;i<32;i++)line.SetPosition(i,new Vector3(Mathf.Sin(i*Mathf.PI/16)*1.5f,0,Mathf.Cos(i*Mathf.PI/16)*1.5f));flow.extraction.beacon=beacon;
            var movement=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/AhmedArrival.anim");movement.SetCurve("",typeof(Transform),"localPosition.x",new AnimationCurve(new Keyframe(0,-12),new Keyframe(8,-12),new Keyframe(10,-8),new Keyframe(28,-8)));movement.SetCurve("",typeof(Transform),"localPosition.z",AnimationCurve.Constant(0,28,-95));EditorUtility.SetDirty(movement);
            cine.stagedActors.transform.Find("Ahmed arrival path").position=new Vector3(-12,.21f,-95);
            var original=cine.stagedActors.transform.Find("Archive officer");Object.DestroyImmediate(original.gameObject);
            var source=Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath).models.First(e=>e.id=="faceoff").model;
            var clerk=(GameObject)PrefabUtility.InstantiatePrefab(source,cine.stagedActors.transform);clerk.name="Archive officer";clerk.transform.localPosition=new Vector3(-16,.95f,-88);clerk.transform.localRotation=Quaternion.Euler(0,180,0);var animator=clerk.GetComponentInChildren<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            CharacterVisualScale.FitStanding(clerk.transform,animator,clerk.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,.95f);
            var timeline=(TimelineAsset)cine.opening.playableAsset;var desk=timeline.GetOutputTracks().OfType<AnimationTrack>().Single(t=>t.name.StartsWith("Occupied desk"));cine.opening.SetGenericBinding(desk,animator);
            Vector3[] positions={new Vector3(-21,13,-112),new Vector3(-11,4.8f,-99.5f),new Vector3(-16,5.4f,-94),new Vector3(-11.5f,3.6f,-97.7f),new Vector3(-18,14,-111)};
            Vector3[] targets={new Vector3(0,2,-93),new Vector3(-10,1.9f,-95),new Vector3(-16,3,-88.8f),new Vector3(-8,2.2f,-95),new Vector3(-8,1.8f,-95)};
            for(int i=0;i<cine.shots.Length;i++){cine.shots[i].transform.SetPositionAndRotation(positions[i],Quaternion.LookRotation(targets[i]-positions[i]));}
            var lightGo=new GameObject("Reception practical fill",typeof(Light));lightGo.transform.SetParent(cine.stagedActors.transform,false);lightGo.transform.position=new Vector3(-12,7,-93);var light=lightGo.GetComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.8f,.57f);light.range=18;light.intensity=5;light.shadows=LightShadows.None;
            // A local personnel file anchors the counter insert and the contradiction visually.
            var dossier=Intel("Occupied desk / clearance order",new Vector3(-16,.3f,-91),2f);dossier.transform.SetParent(cine.stagedActors.transform,true);
            Sign("RECEPTION / EXTRACTION",new Vector3(-17,2.8f,-100),Vector3.zero,5);
            Physics.SyncTransforms();foreach(var surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None)){
                var saved=surface.navMeshData;surface.BuildNavMesh();var fresh=surface.navMeshData;EditorUtility.CopySerialized(fresh,saved);Object.DestroyImmediate(fresh);surface.navMeshData=saved;surface.AddData();EditorUtility.SetDirty(saved);EditorUtility.SetDirty(surface);
            }
            cine.opening.time=0;cine.opening.Evaluate();cine.opening.Stop();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Capture("after-layout",new Vector3(27,55,-124),Quaternion.Euler(90,0,0),true,62);
            File.WriteAllText(Evidence+"/polish.done","Reception framing and extraction marker corrected.\n");
            RepairWorldStagingAndValidate();
        }catch(Exception e){Debug.LogException(e);File.WriteAllText(Evidence+"/polish.error",e.ToString());EditorApplication.Exit(1);}
    }
}
