using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class ColdStatePaperTrailSetup
{
    public static void InspectStaging()
    {
        try {
            EditorSceneManager.OpenScene(ScenePath);var cine=Object.FindFirstObjectByType<MissionCinematicController>();var log=new StringBuilder();
            foreach(double time in new[]{0d,9d,15d,20d,25d}){
                cine.opening.time=time;cine.opening.Evaluate();log.AppendLine("TIME "+time);
                foreach(var t in cine.stagedActors.GetComponentsInChildren<Transform>(true).Where(t=>t.GetComponent<Animator>()!=null || t==cine.stagedActors.transform))log.AppendLine(t.name+" local="+t.localPosition+" world="+t.position+" scale="+t.lossyScale+" active="+t.gameObject.activeInHierarchy);
                foreach(var r in cine.stagedActors.GetComponentsInChildren<Renderer>(true))log.AppendLine(r.name+" enabled="+r.enabled+" active="+r.gameObject.activeInHierarchy+" bounds="+r.bounds);
            }
            File.WriteAllText(Evidence+"/staging-diagnostic.txt",log.ToString());EditorApplication.Exit(0);
        }catch(Exception e){File.WriteAllText(Evidence+"/staging-diagnostic.txt",e.ToString());EditorApplication.Exit(1);}
    }
    public static void RepairWorldStagingAndValidate()
    {
        try {
            var scene=EditorSceneManager.OpenScene(ScenePath);var cine=Object.FindFirstObjectByType<MissionCinematicController>();var timeline=(TimelineAsset)cine.opening.playableAsset;
            var path=timeline.GetOutputTracks().OfType<AnimationTrack>().FirstOrDefault(t=>t.name.Contains("staged walk"));if(path!=null){cine.opening.ClearGenericBinding(path);timeline.DeleteTrack(path);}
            var heroTrack=timeline.GetOutputTracks().OfType<AnimationTrack>().First(t=>t.name.StartsWith("Ahmed / walk"));var hero=(Animator)cine.opening.GetGenericBinding(heroTrack);
            var desk=timeline.GetOutputTracks().OfType<AnimationTrack>().First(t=>t.name.StartsWith("Occupied desk"));var clerk=(Animator)cine.opening.GetGenericBinding(desk);
            var generic=cine.stagedActors.GetComponentsInChildren<Animator>(true).FirstOrDefault(a=>a.name=="Ahmed arrival path");if(generic!=null)Object.DestroyImmediate(generic);
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder+"/CinematicBody.mask");if(mask==null){mask=new AvatarMask();mask.name="Humanoid motion without actor translation";for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,i!=(int)AvatarMaskBodyPart.Root);AssetDatabase.CreateAsset(mask,Folder+"/CinematicBody.mask");}
            foreach(var track in timeline.GetOutputTracks().OfType<AnimationTrack>()){track.trackOffset=TrackOffset.ApplyTransformOffsets;track.position=Vector3.zero;track.rotation=Quaternion.identity;track.avatarMask=mask;track.applyAvatarMask=true;EditorUtility.SetDirty(track);}
            cine.player.transform.SetPositionAndRotation(new Vector3(-17,.21f,-96),Quaternion.identity);
            cine.shots[0].transform.SetPositionAndRotation(new Vector3(-10,16,-112),Quaternion.LookRotation(new Vector3(-3,2,-91)-new Vector3(-10,16,-112)));
            cine.shots[4].transform.SetPositionAndRotation(new Vector3(-17,15,-111),Quaternion.LookRotation(new Vector3(-17,1.8f,-96)-new Vector3(-17,15,-111)));
            const string compatible="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/";
            foreach(var clip in heroTrack.GetClips()) {
                string file=clip.start==8?"H2H_Stealth_WalkForward_rm.fbx":clip.start==18?"H2H_Stealth_TurnLeft90.FBX":"H2H_Stealth_Idle.FBX";
                var sourceClip=AssetDatabase.LoadAllAssetsAtPath(compatible+file).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
                if(!sourceClip.isHumanMotion)throw new Exception("Gameplay locomotion must remain humanoid.");
                var playable=(AnimationPlayableAsset)clip.asset;playable.clip=sourceClip;playable.applyFootIK=false;playable.loop=clip.start==18?AnimationPlayableAsset.LoopMode.Off:AnimationPlayableAsset.LoopMode.On;EditorUtility.SetDirty(playable);
            }
            heroTrack.applyAvatarMask=false;
            foreach(var t in cine.stagedActors.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            foreach(var r in cine.stagedActors.GetComponentsInChildren<Renderer>(true))r.renderingLayerMask=1;
            foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name=="KillContainer")t.gameObject.SetActive(false);
            var signRoot=scene.GetRootGameObjects().Single(r=>r.name=="Cold State | Paper Trail").transform.Find("Archive staging");
            foreach(Transform child in signRoot)if(child.name=="RECEPTION / EXTRACTION"){child.SetPositionAndRotation(new Vector3(-19.2f,3,-103),Quaternion.Euler(0,270,0));}
            foreach(var label in signRoot.GetComponentsInChildren<TMPro.TMP_Text>(true))if(label.text=="RECEPTION / EXTRACTION")label.transform.SetPositionAndRotation(new Vector3(-19.12f,3,-103),Quaternion.Euler(0,270,0));
            var readout=Object.FindFirstObjectByType<EnvironmentalIntel>();var panel=(RectTransform)readout.label.transform.parent;panel.anchorMin=new Vector2(.25f,.03f);panel.anchorMax=new Vector2(.75f,.23f);panel.offsetMin=panel.offsetMax=Vector2.zero;
            cine.actorStaging=new[]{new MissionCinematicController.StagedActor{animator=hero,start=new Vector3(-17,.21f,-100),end=new Vector3(-17,.21f,-96),euler=Vector3.zero,groundFeet=true},new MissionCinematicController.StagedActor{animator=clerk,start=new Vector3(-16,.95f,-88),end=new Vector3(-16,.95f,-88),euler=new Vector3(0,180,0),seatedHeadHeight=3.5f}};
            cine.shotStaging=new[]{new MissionCinematicController.StagedShot{camera=cine.shots[1],actor=hero,focusBone=HumanBodyBones.Chest,offset=new Vector3(4.5f,1.2f,-4)},new MissionCinematicController.StagedShot{camera=cine.shots[2],actor=clerk,focusBone=HumanBodyBones.Head,offset=new Vector3(0,1,-5.5f)},new MissionCinematicController.StagedShot{camera=cine.shots[3],actor=hero,focusBone=HumanBodyBones.Head,offset=new Vector3(3.5f,.7f,-1.5f)}};
            foreach(var skin in cine.stagedActors.GetComponentsInChildren<SkinnedMeshRenderer>(true)){skin.updateWhenOffscreen=true;skin.localBounds=new Bounds(Vector3.up,new Vector3(5,6,5));}
            AssetDatabase.DeleteAsset(Folder+"/AhmedArrival.anim");
            var correction=new AnimationCurve();var bodyMesh=new Mesh();var heroSkins=hero.GetComponentsInChildren<SkinnedMeshRenderer>();
            for(int frame=0;frame<=112;frame++) {
                double time=Math.Min(27.99,frame*.25);cine.opening.time=time;cine.opening.Evaluate();cine.EvaluateStaging();float bottom=float.PositiveInfinity;
                foreach(var skin in heroSkins){skin.BakeMesh(bodyMesh,false);foreach(var v in bodyMesh.vertices)bottom=Mathf.Min(bottom,skin.transform.TransformPoint(v).y);}
                if(float.IsInfinity(bottom))throw new Exception("No rendered boot geometry for cinematic calibration.");
                correction.AddKey((float)time,.21f-bottom);
            }
            Object.DestroyImmediate(bodyMesh);cine.actorStaging[0].soleCorrection=correction;
            File.WriteAllText(Evidence+"/staging-grounding.txt","Boot-geometry grounding sampled in Editor every 0.25s across the opening; stored curve, no runtime mesh baking.\nCorrection range "+correction.keys.Min(k=>k.value)+" to "+correction.keys.Max(k=>k.value)+" world units.\n");
            cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();EditorUtility.SetDirty(timeline);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();ColdStatePaperTrailValidation.Run();
        }catch(Exception e){Debug.LogException(e);File.WriteAllText(Evidence+"/staging.error",e.ToString());EditorApplication.Exit(1);}
    }

}
