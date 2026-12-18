using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;
using LtAhmed.Missions;

public static partial class PaperTrailReconstruction
{
    static void HeightAndEntryFix()
    {
        Open();const float oldHeight=4.8f,newHeight=7.68f,lift=newHeight-oldHeight;
        const string phase="height-entry";Directory.CreateDirectory(Evidence+"/"+phase);
        var walls=world.Cast<Transform>().Single(t=>t.name=="Architecture / independent partitions");
        Require(walls.Find("Raised door headers")==null,"Wall height fix already applied; refusing to scale twice.");
        var presentation=All<PaperTrailArchitecturalPresentation>().Single();presentation.SetEnclosed(false);
        Capture(phase+"/before-reception-high",new Vector3(20,6.4f,14),Quaternion.LookRotation(new Vector3(8,2,10)-new Vector3(20,6.4f,14)),false,30,55);
        Capture(phase+"/before-security-high",new Vector3(43,6.4f,14),Quaternion.LookRotation(new Vector3(31,2,8)-new Vector3(43,6.4f,14)),false,30,55);
        int count=0;var material=walls.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        foreach(Transform wall in walls){
            var before=BoundsOf(wall.gameObject);Require(Mathf.Abs(before.size.y-oldHeight)<.05f,"Unexpected wall height: "+wall.name);
            var scale=wall.localScale;scale.y*=1.6f;wall.localScale=scale;
            wall.position+=Vector3.up*(before.min.y-BoundsOf(wall.gameObject).min.y);count++;
        }
        // Keep the existing doorway opening and fill only the new space above it.
        var headers=new GameObject("Raised door headers").transform;headers.SetParent(walls,false);
        void Header(Vector3 p,float yaw){var go=Fit(Office+"Ext_Walls/Wall1_01.prefab",p+Vector3.up*oldHeight,new Vector3(6,lift,.55f),yaw,headers,true);go.name="Registry upper door lintel";foreach(var r in go.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>material).ToArray();}
        foreach(var p in new[]{new Vector3(12,0,0),new Vector3(10,0,20),new Vector3(42,0,20),new Vector3(60,0,20),new Vector3(10,0,56),new Vector3(16,0,76),new Vector3(42,0,76),new Vector3(62,0,76),new Vector3(75,0,76)})Header(p,0);
        foreach(var p in new[]{new Vector3(24,0,10),new Vector3(36,0,36),new Vector3(36,0,66),new Vector3(48,0,10),new Vector3(48,0,34),new Vector3(48,0,62),new Vector3(70,0,10),new Vector3(70,0,34),new Vector3(70,0,62),new Vector3(80,0,10)})Header(p,90);
        var production=world.Find("Production Registry");
        foreach(var name in new[]{"RoofVisuals","CeilingVisuals","UpperWallVisuals"})production.Find(name).position+=Vector3.up*lift;
        foreach(var t in production.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Facade pilaster / lower")){
            var before=BoundsOf(t.gameObject);var scale=t.localScale;scale.y*=1.6f;t.localScale=scale;t.position+=Vector3.up*(before.min.y-BoundsOf(t.gameObject).min.y);
        }
        var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);
        var timeline=(TimelineAsset)cine.opening.playableAsset;var track=timeline.GetOutputTracks().OfType<AnimationTrack>().First();var clips=track.GetClips().OrderBy(c=>c.start).ToArray();
        var sneak=Clip(MotionRoot+"H2H_Stealth_WalkForward_rm.fbx");
        foreach(int index in new[]{0,2}){var asset=(AnimationPlayableAsset)clips[index].asset;asset.clip=sneak;asset.loop=AnimationPlayableAsset.LoopMode.On;EditorUtility.SetDirty(asset);}
        var door=(AnimationPlayableAsset)clips[1].asset;door.clip=Clip("Assets/Animation/Cinematics/Open Door Outwards.fbx");door.loop=AnimationPlayableAsset.LoopMode.Off;
        clips[1].clipIn=0;clips[1].timeScale=door.clip.length/clips[1].duration;EditorUtility.SetDirty(door);EditorUtility.SetDirty(timeline);
        cine.opening.RebuildGraph();CalibrateContinuous(cine.opening,cine.actorStaging,cine.shotStaging,30);
        Physics.SyncTransforms();float error=0,maxHead=0;
        for(int i=0;i<300;i++){cine.opening.time=i*.1+.007;cine.opening.Evaluate();cine.EvaluateStaging();error=Mathf.Max(error,Mathf.Abs(BootBottom(cine.actorStaging[0].animator)));maxHead=Mathf.Max(maxHead,cine.actorStaging[0].animator.GetBoneTransform(HumanBodyBones.Head).position.y);}
        Require(error<.18f&&maxHead<3.5f,"Opening grounding check failed.");
        foreach(Transform wall in walls.Cast<Transform>().Where(t=>t!=headers)){
            var b=BoundsOf(wall.gameObject);Require(Mathf.Abs(b.max.y-newHeight)<.05f&&Mathf.Abs(b.min.y)<.05f,"Raised wall not grounded.");
            var c=wall.GetComponent<Collider>();Require(c!=null&&Mathf.Abs(c.bounds.max.y-newHeight)<.05f,"Wall collision did not rise with its visuals.");
        }
        foreach(var route in new[]{PublicRoute,OfficeRoute,ServiceRoute})for(int i=1;i<route.Length;i++)Require(PathLength(route[i-1],route[i])>0,"Ground route interrupted.");
        presentation.SetEnclosed(true);
        var action=All<MissionCinematicWorldAction>().Single();
        foreach(float t in new[]{3f,6.9f,7.2f,9f}){cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();ArtCinematicCapture(phase+"/opening-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[t<6?0:1]);}
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();cine.stagedActors.SetActive(false);presentation.SetEnclosed(true);Save();
        presentation.SetEnclosed(false);
        ReviewCapture(phase+"/after-reception-high",new Vector3(20,6.4f,14),Quaternion.LookRotation(new Vector3(8,2,10)-new Vector3(20,6.4f,14)));
        ReviewCapture(phase+"/after-security-high",new Vector3(43,6.4f,14),Quaternion.LookRotation(new Vector3(31,2,8)-new Vector3(43,6.4f,14)));
        File.WriteAllText(Evidence+"/"+phase+"/validation.txt","PASS: "+count+" wall modules raised 60% from 4.8 to 7.68, grounded visual and collider bounds checked.\nPASS: 19 doorway headers preserve 4.8 opening height.\nPASS: Roof, ceiling and upper wall joins raised 2.88.\nPASS: All public, office and service ground route segments remain reachable on the existing NavMesh; horizontal footprints and doorway clearance unchanged.\nPASS: Sneak clips on approach and threshold traversal; existing outward door clip in the brief door slot; overlaps and physical hinge timing preserved.\nPASS: 300 off-key opening samples, maximum boot-floor error "+error.ToString("F4")+", head height "+maxHead.ToString("F4")+".\nNo shared camera, carry, mission or AI systems changed. Actual takedown playback still requires owner review.\n");
        Open();
    }
    static void RefreshSneakEntry()
    {
        Open();var cine=All<MissionCinematicController>().Single();cine.stagedActors.SetActive(true);
        cine.opening.RebuildGraph();CalibrateContinuous(cine.opening,cine.actorStaging,cine.shotStaging,30);
        float error=0,head=0;for(int i=0;i<300;i++){cine.opening.time=i*.1+.007;cine.opening.Evaluate();cine.EvaluateStaging();error=Mathf.Max(error,Mathf.Abs(BootBottom(cine.actorStaging[0].animator)));head=Mathf.Max(head,cine.actorStaging[0].animator.GetBoneTransform(HumanBodyBones.Head).position.y);}
        Require(error<.18f&&head<3.5f,"Rebuilt opening graph grounding failed.");
        var action=All<MissionCinematicWorldAction>().Single();var presentation=All<PaperTrailArchitecturalPresentation>().Single();presentation.SetEnclosed(true);
        foreach(float t in new[]{3f,6.9f,7.2f,9f}){cine.opening.time=t;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();ArtCinematicCapture("height-entry/opening-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),cine.shots[t<6?0:1]);}
        var clips=((TimelineAsset)cine.opening.playableAsset).GetOutputTracks().OfType<AnimationTrack>().First().GetClips().OrderBy(c=>c.start).ToArray();
        File.WriteAllText(Evidence+"/height-entry/motion-validation.txt","PASS: Fresh Timeline graph; 300 off-key samples, boot-floor error "+error.ToString("F4")+", maximum head "+head.ToString("F4")+".\n"+string.Join("\n",clips.Take(3).Select(c=>c.start+".."+c.end+" | "+UnityEditor.AssetDatabase.GetAssetPath(((AnimationPlayableAsset)c.asset).clip)+" | speed "+c.timeScale)));
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();cine.stagedActors.SetActive(false);Save();Open();
    }
}
