using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

public static partial class PaperTrailReconstruction
{
    static void FixDocumentExtraction()
    {
        Open();const string phase="document-extraction";Directory.CreateDirectory(Evidence+"/"+phase);
        var flow=All<MissionFlowController>().Single();var close=flow.closing;var action=All<MissionCinematicWorldAction>().Single();
        close.playAfterObjectiveId="classified-file";close.actors.name="Archive / recover and read GENESIS dossier";
        var actor=close.actorStaging[0];actor.start=actor.end=new Vector3(12,0,97.8f);actor.euler=Vector3.zero;
        action.recoveredFolder.localScale=new Vector3(.6f,.025f,.8f);
        var rest=action.documentRest;if(rest==null){rest=new GameObject("Archive document / resting pose").transform;rest.SetParent(close.actors.transform,false);action.documentRest=rest;}
        rest.SetPositionAndRotation(new Vector3(12,1.58f,98.35f),Quaternion.identity);action.recoveredFolder.SetPositionAndRotation(rest.position,rest.rotation);
        var grip=action.documentGrip;if(grip==null){grip=new GameObject("Right palm / dossier edge grip").transform;grip.SetParent(action.recoveredFolder,false);action.documentGrip=grip;}
        grip.localPosition=new Vector3(.48f,0,0);grip.localRotation=Quaternion.identity;
        var hand=action.closingActor.GetBoneTransform(HumanBodyBones.RightHand);
        if(action.documentPalm==null){var palm=new GameObject("Dossier / palm contact").transform;palm.SetParent(hand,false);var middle=action.closingActor.GetBoneTransform(HumanBodyBones.RightMiddleProximal);palm.position=middle!=null?Vector3.Lerp(hand.position,middle.position,.55f):hand.position;action.documentPalm=palm;}
        close.cameras[0].transform.SetPositionAndRotation(new Vector3(13.3f,3.1f,97.9f),Quaternion.LookRotation(new Vector3(12.2f,2.05f,98.2f)-new Vector3(13.3f,3.1f,97.9f)));close.cameras[0].m_Lens.FieldOfView=62;
        close.shotStaging[0].focusBone=HumanBodyBones.Chest;close.shotStaging[0].offset=new Vector3(1.8f,.95f,.45f);close.cameras[1].m_Lens.FieldOfView=55;
        close.cameras[2].transform.SetPositionAndRotation(new Vector3(12,4.2f,92),Quaternion.LookRotation(new Vector3(12,2,97.8f)-new Vector3(12,4.2f,92)));close.cameras[2].m_Lens.FieldOfView=50;
        var timeline=(TimelineAsset)close.director.playableAsset;timeline.name="Archive recovery / read GENESIS, then move to extraction";
        var words=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().OrderBy(c=>c.start).ToArray();
        ((MissionSubtitleClip)words.Last().asset).subtitle="COMMANDER: Head for the east loading bay. Follow the extraction marker.";
        UnityEditor.EditorUtility.SetDirty(words.Last().asset);UnityEditor.EditorUtility.SetDirty(timeline);
        flow.extractionBriefing.Objectives="EXTRACT / EAST LOADING BAY\nFollow the green route to the extraction marker. Move out on foot.";
        // The legacy arrow animates its root scale to 100. Keep that animation off the trigger.
        if(flow.extraction.GetComponent<Animator>()!=null){
            var old=flow.extraction;var visual=old.transform;var source=old.GetComponent<ArrowTrigger>();var beacon=old.beacon;
            var root=new GameObject("Extraction / stationary loading bay trigger");root.transform.SetParent(visual.parent,false);root.transform.position=new Vector3(89,.5f,10);
            var box=root.AddComponent<BoxCollider>();box.size=new Vector3(6,3,6);box.isTrigger=true;
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var gate=root.AddComponent<MissionExtractionGate>();gate.flow=flow;gate.beacon=beacon;
            var routeGuide=root.AddComponent<ArrowTrigger>();routeGuide.enabled=false;routeGuide.player=flow.player.gameObject;routeGuide.lineRendererPrefab=source.lineRendererPrefab;
            UnityEngine.Object.DestroyImmediate(old);foreach(var c in visual.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);
            var oldBody=visual.GetComponent<Rigidbody>();if(oldBody!=null)UnityEngine.Object.DestroyImmediate(oldBody);
            var sizing=new GameObject("Extraction marker / visual sizing only").transform;sizing.SetParent(root.transform,false);sizing.localPosition=Vector3.up*1.3f;
            visual.SetParent(sizing,false);visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;
            var pulse=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Model/Arrow/ArrowAnim.anim");pulse.SampleAnimation(visual.gameObject,0);
            var b=BoundsOf(visual.gameObject);sizing.localScale=Vector3.one*(2.6f/Mathf.Max(b.size.x,b.size.y,b.size.z));
            gate.markerRenderers=visual.GetComponentsInChildren<Renderer>(true);flow.extraction=gate;
        }
        var guide=flow.extraction.GetComponent<ArrowTrigger>();Require(guide!=null&&guide.lineRendererPrefab!=null,"Existing extraction route renderer must be bound.");guide.enabled=false;guide.player=flow.player.gameObject;
        flow.extraction.markerRenderers=flow.extraction.GetComponentsInChildren<Renderer>(true);
        var route=guide.lineRendererPrefab.GetComponent<LineRenderer>();Require(route!=null,"Existing green route prefab must contain a LineRenderer.");
        foreach(var line in flow.extraction.beacon.GetComponentsInChildren<LineRenderer>(true))line.sharedMaterial=route.sharedMaterial;
        flow.extraction.SetAvailable(false);
        close.actors.SetActive(true);close.director.RebuildGraph();CalibrateContinuous(close.director,close.actorStaging,close.shotStaging,10);
        close.director.time=1.599;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(1.599f);
        float contact=Vector3.Distance(action.documentPalm.position,grip.position);File.WriteAllText(Evidence+"/"+phase+"/contact.txt","Palm "+action.documentPalm.position+" grip "+grip.position+" shoulder "+action.closingActor.GetBoneTransform(HumanBodyBones.RightUpperArm).position+" error "+contact);Require(contact<.08f,"Hand must reach the resting folder before attachment: "+contact);
        action.documentRotationInHand=Quaternion.Inverse(hand.rotation)*rest.rotation;
        float error=0;for(int i=0;i<240;i++){
            float t=1.6f+i/30f;close.director.time=t;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(t);error=Mathf.Max(error,Vector3.Distance(action.documentPalm.position,grip.position));
        }
        Require(error<.001f,"Folder edge must remain attached to the palm.");
        All<PaperTrailArchitecturalPresentation>().Single().SetEnclosed(true);
        var fileMarker=flow.stages.Single(s=>s.objectiveId=="classified-file").marker;bool markerWasActive=fileMarker.activeSelf;fileMarker.SetActive(false);
        foreach(float t in new[]{1f,1.6f,2.8f,4f,6.5f,8.5f}){close.director.time=t;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(t);if(t==4)File.WriteAllText(Evidence+"/"+phase+"/reading-pose.txt","Head "+action.closingActor.GetBoneTransform(HumanBodyBones.Head).position+" palm "+action.documentPalm.position+" folder "+action.recoveredFolder.position+" bounds "+BoundsOf(action.recoveredFolder.gameObject));ArtCinematicCapture(phase+"/after-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),close.cameras[t<3.5?0:t<7?1:2]);}
        fileMarker.SetActive(markerWasActive);
        Require(PathLength(flow.stages.Single(s=>s.objectiveId=="classified-file").destination.position,flow.extraction.transform.position)>100,"Extraction must require a real cross-facility walk.");
        close.director.time=0;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(0);close.director.Stop();close.actors.SetActive(false);Save();Open();
        File.WriteAllText(Evidence+"/"+phase+"/art-validation.txt","PASS: Recovery presentation relocated to the archive; completion remains at the east loading bay.\nPASS: Resting contact error "+contact+"; 240 held-pose samples, maximum palm/grip error "+error+".\nPASS: Existing arrow renderers restored under extraction-gate visibility control; existing green route prefab retained.\nPASS: Complete NavMesh route from archive to extraction exceeds 100 world units.\nRuntime walk, natural handoff, skip and completion authority require the focused playtest.\n");
    }
    static void InspectDocumentExtraction()
    {
        Open();var flow=All<MissionFlowController>().Single();var action=All<MissionCinematicWorldAction>().Single();var close=flow.closing;
        var log=new StringBuilder();
        foreach(var s in flow.stages)log.AppendLine(s.objectiveId+" at "+s.destination.position+" marker="+s.marker+" callbacks="+s.interactionCallbacks.Length);
        log.AppendLine("Extraction "+flow.extraction.transform.position+" bounds="+flow.extraction.GetComponent<Collider>().bounds);
        var guide=flow.extraction.GetComponent<ArrowTrigger>();log.AppendLine("Guidance "+guide+" enabled="+(guide!=null&&guide.enabled)+" prefab="+(guide==null?"":AssetDatabase.GetAssetPath(guide.lineRendererPrefab)));
        foreach(var r in flow.extraction.GetComponentsInChildren<Renderer>(true))log.AppendLine("Arrow renderer "+r.name+" enabled="+r.enabled+" active="+r.gameObject.activeSelf+" position="+r.transform.position);
        log.AppendLine("Folder "+action.recoveredFolder.position+" bounds="+BoundsOf(action.recoveredFolder.gameObject)+" scale="+action.recoveredFolder.lossyScale);
        foreach(var a in close.actorStaging)log.AppendLine("Closing actor "+a.start+" yaw="+a.euler);
        foreach(var t in world.GetComponentsInChildren<Transform>(true).Where(t=>Vector3.Distance(t.position,new Vector3(12,1,98))<5&&t.GetComponent<MeshRenderer>()!=null))log.AppendLine("Archive prop "+t.name+" "+BoundsOf(t.gameObject));
        Directory.CreateDirectory(Evidence+"/document-extraction");File.WriteAllText(Evidence+"/document-extraction/inspection.txt",log.ToString());
        close.actors.SetActive(true);close.director.RebuildGraph();
        foreach(float t in new[]{1f,2.8f,4f,6.5f}){close.director.time=t;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);ArtCinematicCapture("document-extraction/before-"+t.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),close.cameras[t<3.5?0:1]);}
        close.director.Stop();Open();
    }
}
