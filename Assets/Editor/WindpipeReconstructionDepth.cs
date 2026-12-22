using System;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    // Update this mission in place: keep its native routes, identities, opening and objective receipts.
    static void BuildInvestigationDepth()
    {
        Open(); font = All<TMP_Text>().First(t => t.font != null).font;
        var flow = All<MissionFlowController>().Single(); var local = flow.GetComponent<WindpipeExchange>();
        foreach(var old in flow.transform.Cast<Transform>().Where(t=>t.name=="Investigation / witnessed exchange").ToArray()) Object.DestroyImmediate(old.gameObject);
        var root = Group("Investigation / witnessed exchange", flow.transform);
        foreach(var old in flow.transform.Cast<Transform>().Where(t=>t.name=="Courier confirmation / separate screened sightlines").ToArray())Object.DestroyImmediate(old.gameObject);
        var confirmation=Group("Courier confirmation / separate screened sightlines",flow.transform);
        var westConfirm=Group("Western courier sightline",confirmation);westConfirm.position=Floor(WestConfirm);
        var eastConfirm=Group("Eastern courier sightline",confirmation);eastConfirm.position=Floor(EastConfirm);
        // A second, distinct concealed landing gives the face match a new angle.
        var identify=flow.stages.Single(s=>s.objectiveId=="identify-courier");
        flow.stages.Single(s=>s.objectiveId=="observe-exchange").radius=2.5f;
        identify.destination=westConfirm;identify.alternativeDestinations=new[]{eastConfirm};identify.radius=1.8f;
        BuildIdentificationCover();
        westConfirm.position=Floor(WestConfirm);eastConfirm.position=Floor(EastConfirm);
        var cast = flow.transform.Cast<Transform>().Single(t=>t.name=="Exchange participants / scene-local character copies").gameObject;
        MissionClosingSequence Scene(string name, string objective, double duration, bool all)
        {
            var go = Group(name, root); var sequence = go.gameObject.AddComponent<MissionClosingSequence>();
            sequence.flow = flow; sequence.playAfterObjectiveId = objective; sequence.requiresAllObjectives = all; sequence.showGameplayPlayer = true;
            sequence.guards = flow.manager.missionCinematic.guards;
            var guides=sequence.guards.Select(g=>g.GetComponent<FieldOfView>().fovMesh.gameObject).Concat(All<TMP_Text>().Where(t=>t.name.StartsWith("OBSERVE /")).Select(t=>t.gameObject));
            sequence.hideDuringSequence = (all ? guides : guides.Concat(new[] { cast })).Distinct().ToArray();
            sequence.actors = Group("Staged participants", go).gameObject;
            sequence.director = go.gameObject.AddComponent<PlayableDirector>(); sequence.director.playOnAwake = false; sequence.director.extrapolationMode = DirectorWrapMode.None;
            var timeline = Timeline(name + ".playable", duration); sequence.director.playableAsset = timeline;
            sequence.overlay = Overlay(name + " / subtitles and skip", go, out var words, sequence.Skip);
            var subtitles = timeline.CreateTrack<MissionSubtitleTrack>(null, "Speaker labelled exchange / subtitle-only until recorded"); sequence.director.SetGenericBinding(subtitles, words);
            sequence.overlay.gameObject.SetActive(false); sequence.actors.SetActive(false); return sequence;
        }
        void Shot(MissionClosingSequence sequence,string name,Vector3 position,Vector3 target,double start,double length,float fov)
        {
            var timeline = (TimelineAsset)sequence.director.playableAsset;
            var track = timeline.GetOutputTracks().OfType<CinemachineTrack>().FirstOrDefault() ?? timeline.CreateTrack<CinemachineTrack>(null,"Witness / exchange / evidence / response");
            sequence.director.SetGenericBinding(track,Camera.main.GetComponent<CinemachineBrain>());
            var go = Group(name,sequence.transform); go.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
            var cam = go.gameObject.AddComponent<CinemachineVirtualCamera>(); cam.Priority=-100; cam.m_Lens.FieldOfView=fov; cam.m_Lens.NearClipPlane=.08f; cam.m_Lens.FarClipPlane=1000;
            sequence.cameras=sequence.cameras==null?new[]{cam}:sequence.cameras.Concat(new[]{cam}).ToArray();
            var clip=track.CreateClip<CinemachineShot>(); clip.start=start; clip.duration=length; clip.displayName=name;
            var asset=(CinemachineShot)clip.asset; asset.VirtualCamera.exposedName=new PropertyName(sequence.name+name); sequence.director.SetReferenceValue(asset.VirtualCamera.exposedName,cam); go.gameObject.SetActive(false);
        }
        void Actors(MissionClosingSequence sequence,bool depart)
        {
            var courier=Actor("octane",sequence.actors.transform,new Vector3(3,0,-2),270);
            var contact=Actor("switch",sequence.actors.transform,new Vector3(-1,0,-2),90);
            sequence.actorStaging=new[]{
                new MissionCinematicController.StagedActor{animator=courier,start=new Vector3(3,0,-2),end=depart?new Vector3(14,0,-4):new Vector3(3,0,-2),moveStart=14,moveEnd=21,euler=new Vector3(0,270,0),yaw=depart?new AnimationCurve(new Keyframe(0,270),new Keyframe(13,270),new Keyframe(14,100.3f)):null,groundFeet=true},
                new MissionCinematicController.StagedActor{animator=contact,start=new Vector3(-1,0,-2),end=depart?new Vector3(-1,0,10):new Vector3(-1,0,-2),moveStart=14,moveEnd=21,euler=new Vector3(0,90,0),
                    xPosition=null,
                    zPosition=depart?new AnimationCurve(new Keyframe(0,-2),new Keyframe(14,-2),new Keyframe(21,10),new Keyframe(25,10)):null,
                    yaw=depart?new AnimationCurve(new Keyframe(0,90),new Keyframe(13,90),new Keyframe(14,0)):null,groundFeet=true}};
            foreach(var actor in sequence.actorStaging){
                var timeline=(TimelineAsset)sequence.director.playableAsset; var track=timeline.CreateTrack<AnimationTrack>(null,actor.animator==courier?"Octane / terms and withdrawal":"Contact / routing copy and withdrawal");track.trackOffset=TrackOffset.ApplyTransformOffsets;sequence.director.SetGenericBinding(track,actor.animator);
                Motion(track,actor.animator==courier?"Assets/Animation/Cinematics/Talking.fbx":"Assets/Animation/Cinematics/Listening Idle.fbx",0,depart?14:timeline.duration);
                if(depart){Motion(track,"Assets/Ultimate_Ninja_Anims/Animations/Ninja_Walk_Forward.fbx",14,7);
                    ((AnimationPlayableAsset)track.GetClips().Last().asset).clip=DepartureGait();}
            }
            sequence.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
        }
        void Words(MissionClosingSequence scene,double start,double length,string words)=>Cue(((TimelineAsset)scene.director.playableAsset).GetOutputTracks().OfType<MissionSubtitleTrack>().Single(),start,length,words);
        var observation=Scene("WindpipeObservation","observe-exchange",24,false); Actors(observation,false);
        Shot(observation,"01 / From the operative's actual cover",WestObserve+new Vector3(0,2,3),new Vector3(1,1.8f,-2),0,5,56);
        Shot(observation,"02 / The exchange beside the truck",new Vector3(9,4,6),new Vector3(1,1.7f,-2),5,12,48);
        Shot(observation,"03 / The red D-17 case",new Vector3(5.8f,2.6f,.5f),new Vector3(3.4f,1.1f,-2),17,4,42);
        Shot(observation,"04 / Back to cover",WestObserve+new Vector3(-3,3,3),WestObserve+Vector3.up*1.4f,21,3,52);
        Words(observation,.5,4,"OPERATIVE: Two men at the truck. Listening.");
        Words(observation,5,5,"CONTACT: D-17. The case goes with you. The routing copy stays here.");
        Words(observation,10,5,"COURIER: And the personnel transfer? It isn't on the cargo count.");
        Words(observation,15,5,"CONTACT: Separate manifest. No names over the radio.");
        Words(observation,20,4,"COMMANDER: Change your angle. Use the courier sightline to confirm his face and callsign. Stay concealed.");
        var identification=Scene("WindpipeIdentification","identify-courier",25,false); Actors(identification,true);
        Shot(identification,"01 / Confirm from screened observation",WestObserve+new Vector3(0,2.7f,0),new Vector3(3,2.2f,-2),0,4,56);
        Shot(identification,"02 / Octane answers his callsign",new Vector3(.5f,2,1),new Vector3(3,1.8f,-2),4,7,40);
        Shot(identification,"03 / The discarded routing copy",new Vector3(6.5f,3,-2),new Vector3(4,.6f,-5),11,3,48);
        Shot(identification,"04 / They separate",new Vector3(10,5,6),new Vector3(2,1.5f,-4),14,6,52);
        Shot(identification,"05 / Recovery opportunity",new Vector3(7,2.6f,-3),new Vector3(4,.3f,-5),20,5,45);
        Words(identification,.5,4,"CONTACT: Octane. Take the case to Larynx. Leave the duplicate here.");
        Words(identification,4.5,5,"OCTANE: Seal D-17 intact. Leave the personnel page out of the shipment.");
        Words(identification,9.5,4.5,"OPERATIVE: Face and callsign confirmed. That's Octane. He's hiding a transfer.");
        Words(identification,14,5,"CONTACT: Use the service exit. I'll take the yard exit.");
        Words(identification,19,6,"COMMANDER: Wait until they're clear. Then recover the page. No confrontation.");
        local.stagedManifest=Object.Instantiate(local.droppedManifest,identification.actors.transform).transform;local.stagedManifest.name="Witnessed discarded routing copy";local.stagedManifest.gameObject.SetActive(true);
        var report=Scene("WindpipeManifestReview","manifest",23,true);
        report.actorStaging=Array.Empty<MissionCinematicController.StagedActor>();report.shotStaging=Array.Empty<MissionCinematicController.StagedShot>();
        Shot(report,"01 / Operative reports from recovery position",new Vector3(8,3,-3),new Vector3(4,1.5f,-5),0,7,48);
        Shot(report,"02 / D-17 transfer context",new Vector3(10,5,6),new Vector3(1,1.5f,-4),7,8,48);
        Shot(report,"03 / Ground exit and way forward",new Vector3(30,28,58),new Vector3(0,1,40),15,8,55);
        Words(report,.5,6,"OPERATIVE: Manifest recovered. D-17, bound for LARYNX LABYRINTH. There's a separate personnel entry: ROOK.");
        Words(report,6.5,5.5,"COMMANDER: Our missing team's Rook? Is the transfer confirmed?");
        Words(report,12,5,"OPERATIVE: Listed, not accounted for. The operative's report led us to a cover shipment.");
        Words(report,17,6,"COMMANDER: Bring the original out through the southern arch. We follow the record to Larynx.");
        var dossier=new GameObject("Recovered original / transfer evidence",typeof(RectTransform),typeof(Image));dossier.transform.SetParent(report.overlay.transform,false);
        var rect=(RectTransform)dossier.transform;rect.anchorMin=new Vector2(.72f,.32f);rect.anchorMax=new Vector2(.97f,.75f);rect.offsetMin=rect.offsetMax=Vector2.zero;dossier.GetComponent<Image>().color=new Color(.04f,.07f,.09f,.94f);
        var record=new GameObject("D-17 personnel record",typeof(RectTransform),typeof(TextMeshProUGUI));record.transform.SetParent(rect,false);var text=record.GetComponent<TMP_Text>();text.font=font;text.fontSize=25;text.color=new Color(.95f,.88f,.69f);text.text="RECOVERED ORIGINAL\nD-17 / ROUTING COPY\n\nTO: LARYNX LABYRINTH\nPERSONNEL: ROOK\nSTATUS: UNACCOUNTED\n\nCargo count excludes\nthe personnel transfer.";text.raycastTarget=false;text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;text.rectTransform.offsetMin=new Vector2(20,10);text.rectTransform.offsetMax=new Vector2(-15,-15);
        var archive=Object.Instantiate(local.archivedPortrait,report.overlay.transform);archive.name="ROOK / personnel archive in recovered original";archive.SetActive(true);var photo=(RectTransform)archive.transform;photo.anchorMin=new Vector2(.73f,.76f);photo.anchorMax=new Vector2(.82f,.93f);photo.offsetMin=photo.offsetMax=Vector2.zero;photo.localScale=Vector3.one;
        local.observationSequence=observation;local.identificationSequence=identification;local.reportSequence=report;
        local.observationCamera=observation.cameras[0].transform;local.identificationCamera=identification.cameras[0].transform;local.reportCamera=report.cameras[0].transform;
        local.observationReturnCamera=observation.cameras.Last().transform;local.redCase=All<Transform>().Single(t=>t.name=="D-17").parent;local.redCaseStart=local.redCase.position;
        var caseMeshes=local.redCase.GetComponentsInChildren<MeshRenderer>().Where(r=>r.GetComponent<TMP_Text>()==null).ToArray();var caseBounds=caseMeshes[0].bounds;foreach(var mesh in caseMeshes.Skip(1))caseBounds.Encapsulate(mesh.bounds);
        local.redCaseGrip=local.redCase.InverseTransformPoint(caseBounds.center+Vector3.up*caseBounds.extents.y);
        foreach(var movable in new[]{local.redCase,local.stagedManifest})foreach(var child in movable.GetComponentsInChildren<Transform>(true))child.gameObject.isStatic=false;
        flow.interludes=new[]{observation,identification};flow.closing=report;
        BuildWindpipeReportPerformance(report,local);
        foreach(var sequence in flow.interludes.Concat(new[]{report}))sequence.actors.transform.localScale=Vector3.one*1.95f;
        ConfigureCourierBook(local);
        identify.presentation.Objectives="Move to the separate screened courier sightline.\nConfirm Octane's face and overhear his callsign from cover.";
        flow.stages.Single(s=>s.objectiveId=="manifest").presentation.Objectives="Octane and the contact have left the exchange.\nRecover their discarded personnel manifest behind the shelter.";
        var intel=flow.GetComponent<EnvironmentalIntel>();intel.cues=intel.cues.Where(c=>c.objectiveId=="manifest"||c.objectiveId=="second-observation").ToArray();
        intel.cues.Single(c=>c.objectiveId=="second-observation").text="CORROBORATING VIEW / D-17\nFrom this angle the contact's dispatch desk is visible.\nPersonnel are routed separately from the red-case cargo.\nThe manifest, rather than the case, is the evidence to recover.";
        foreach(var sequence in flow.interludes.Concat(new[]{report})){EditorUtility.SetDirty(sequence.director.playableAsset);EditorUtility.SetDirty(sequence);}
        System.IO.File.WriteAllText(Evidence+"/depth-authoring.txt", "Original cast hidden during exchange: "+Hierarchy(cast.transform)+"\n"+string.Join("\n",flow.interludes.Concat(new[]{report}).Select(s=>s.playAfterObjectiveId+" / "+s.director.duration+"s / "+s.cameras.Length+" Cinemachine shots")));
        Save();Validate();
    }
    static void BuildIdentificationCover()
    {
        world=All<Transform>().Single(t=>t.name==World);solid=world.Cast<Transform>().Single(t=>t.name=="Navigation / collision and purposeful cover");
        foreach(var old in solid.Cast<Transform>().Where(t=>t.name=="Identification / low forward barricades").ToArray())Object.DestroyImmediate(old.gameObject);
        var cover=Group("Identification / low forward barricades",solid);var modifier=cover.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>();modifier.overrideArea=true;modifier.area=UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
        foreach(var stance in new[]{WestObserve,EastObserve,WestConfirm,EastConfirm}){
            var direction=(new Vector3(3,0,-2)-stance).normalized;var point=stance+direction*(stance==WestConfirm?2.8f:4.2f);
            bool confirmation=stance==WestConfirm||stance==EastConfirm;
            var frame=Group((stance.x<0?"Western":"Eastern")+(confirmation?" courier confirmation / front screen":" exchange observation / front screen"),cover);
            float bottom=GroundElevation(point.x,point.z),top=GroundElevation(stance.x,stance.z)+2.1f;
            // Size the local box before rotating its parent so collision follows the visible barricade.
            Fit("SM_Prop_BaseWall_01",frame,Vector3.zero,new Vector3(5.2f,top-bottom,.65f),0,true);
            frame.SetPositionAndRotation(point+Vector3.up*((bottom+top)/2),Quaternion.LookRotation(direction));
            if(confirmation)foreach(float side in new[]{-1f,1f}){
                float length=stance==WestConfirm?3.6f:5.2f;
                var rotation=Quaternion.LookRotation(direction);var flankPoint=stance+rotation*new Vector3(side*3.6f,0,stance==WestConfirm?.6f:1);
                float baseHeight=new[]{-length/2,0,length/2}.Min(z=>{var p=flankPoint+direction*z;return GroundElevation(p.x,p.z);});
                float height=GroundElevation(stance.x,stance.z)+3.1f-baseHeight;
                var flank=Group((stance.x<0?"Western":"Eastern")+" courier confirmation / side "+side,cover);
                Fit("SM_Prop_BaseWall_01",flank,Vector3.zero,new Vector3(.7f,height,length),0,true);
                flank.SetPositionAndRotation(flankPoint+Vector3.up*(baseHeight+height/2),rotation);
            }
        }
        Bake();ConfigureGameplayCamera();
    }
}
