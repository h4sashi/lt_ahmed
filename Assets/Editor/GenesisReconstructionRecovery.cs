using System.Collections;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    const string RecoveryEvidence=Evidence+"/report-recovery";
    static bool recoveryTesting;
    static void BuildGenesisRecovery(MissionFlowController flow)
    {
        Directory.CreateDirectory(RecoveryEvidence);font=flow.stages[0].presentation.objectiveText.font;
        flow.manager.missionCinematic.allowOpeningPatrols=true;
        var previous=flow.closing;if(previous!=null)Object.DestroyImmediate(previous.gameObject);
        var root=Group("Report recovery / Commander exchange",flow.transform);
        // Preserve the supplied voice performances at their natural playback speed.
        double firstVoice=3,commanderReply=firstVoice+GenesisVoice("Ending-Ahmed-1").length+.25;
        double operativeQuestion=commanderReply+GenesisVoice("Ending-Commander-1").length+.25;
        double finalReply=operativeQuestion+GenesisVoice("Ending-Ahmed-2").length+.25;
        double wideStart=finalReply+GenesisVoice("Ending-Commander-2").length,duration=wideStart+3;
        var close=root.gameObject.AddComponent<MissionClosingSequence>();close.flow=flow;close.guards=flow.manager.missionCinematic.guards;close.playAfterObjectiveId="operative-log";flow.closing=close;
        var timeline=AssetDatabase.LoadAssetAtPath<TimelineAsset>(Folder+"/GenesisRecovery.playable");
        if(timeline==null){timeline=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(timeline,Folder+"/GenesisRecovery.playable");}
        else foreach(var track in timeline.GetOutputTracks().ToArray())timeline.DeleteTrack(track);
        timeline.name="Genesis / recovered report and Commander exchange";timeline.durationMode=TimelineAsset.DurationMode.FixedLength;timeline.fixedDuration=duration;
        var director=root.gameObject.AddComponent<PlayableDirector>();director.playableAsset=timeline;director.playOnAwake=false;director.extrapolationMode=DirectorWrapMode.None;close.director=director;
        close.overlay=GenesisOverlay("Recovery / subtitles and skip",root,out var subtitle,close.Skip);
        var actors=Group("Recovery / staged selected character",root);close.actors=actors.gameObject;
        var model=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.Single(c=>c.id=="ahmed").model;
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(model,actors);var hero=visual.GetComponentInChildren<Animator>();
        Require(hero!=null&&hero.isHuman&&hero.avatar.isValid,"Recovery needs the verified humanoid player role.");
        hero.runtimeAnimatorController=null;hero.applyRootMotion=false;hero.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        CharacterVisualScale.FitStanding(visual.transform,hero,visual.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);
        foreach(var t in visual.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
        foreach(var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.updateWhenOffscreen=true;skin.localBounds=new Bounds(Vector3.up,new Vector3(5,6,5));}
        // Restore the native template before independent Editor samples. Otherwise
        // manual Evaluate can retain the previous procedural hip/leg correction.
        var bones=visual.GetComponentsInChildren<Transform>(true);var bonePositions=bones.Select(t=>t.localPosition).ToArray();var boneRotations=bones.Select(t=>t.localRotation).ToArray();
        System.Action resetPose=()=>{for(int i=0;i<bones.Length;i++){bones[i].localPosition=bonePositions[i];bones[i].localRotation=boneRotations[i];}};
        close.playerActor=hero;
        var log=flow.stages.Single(s=>s.objectiveId=="operative-log").destination;
        var report=log.GetChild(0);var restPosition=report.position;var restRotation=report.rotation;
        foreach(var t in report.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
        var position=Floor(log.position+new Vector3(0,0,.32f));
        close.actorStaging=new[]{new MissionCinematicController.StagedActor{animator=hero,start=position,end=position,euler=new Vector3(0,180,0),groundFeet=true,yaw=AnimationCurve.Constant(0,(float)duration,180)}};
        var body=timeline.CreateTrack<AnimationTrack>(null,"One-handed bend / standing report review");body.trackOffset=TrackOffset.ApplyTransformOffsets;director.SetGenericBinding(body,hero);
        GenesisMotion(body,"Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/Standing_Idle.FBX",0,duration);
        var shots=timeline.CreateTrack<CinemachineTrack>(null,"Report pickup → radio exchange → gameplay return");director.SetGenericBinding(shots,Camera.main.GetComponent<CinemachineBrain>());
        Vector3[] positions={log.position+new Vector3(-3,2.5f,-2),position+new Vector3(-3.8f,3.1f,-2.6f),position+new Vector3(4.2f,4.3f,-3.2f)};
        Vector3[] targets={log.position+Vector3.up*.65f,position+Vector3.up*1.9f,position+Vector3.up*1.3f};
        string[] names={"01 / Lift the discarded report","02 / Report findings to Commander","03 / Return to extraction gameplay"};double[] starts={0,3,wideStart},lengths={3,wideStart-3,3};close.cameras=new CinemachineVirtualCamera[3];
        for(int i=0;i<3;i++){
            var t=Group(names[i],root);t.SetPositionAndRotation(positions[i],Quaternion.LookRotation(targets[i]-positions[i]));
            var camera=t.gameObject.AddComponent<CinemachineVirtualCamera>();camera.Priority=-100;camera.m_Lens.FieldOfView=i==1?48:55;camera.m_Lens.NearClipPlane=.05f;camera.m_Lens.FarClipPlane=500;close.cameras[i]=camera;
            var clip=shots.CreateClip<CinemachineShot>();clip.start=starts[i];clip.duration=lengths[i];clip.displayName=names[i];var asset=(CinemachineShot)clip.asset;asset.DisplayName=names[i];asset.VirtualCamera.exposedName=new PropertyName("genesis-recovery-"+i);director.SetReferenceValue(asset.VirtualCamera.exposedName,camera);
        }
        close.shotStaging=new[]{new MissionCinematicController.StagedShot{camera=close.cameras[1],actor=hero,focusBone=HumanBodyBones.Chest,offset=new Vector3(-3.8f,1,-2.6f)}};
        var words=timeline.CreateTrack<MissionSubtitleTrack>(null,"Report and Commander / recorded dialogue");director.SetGenericBinding(words,subtitle);
        var voice=GenesisVoiceTrack(director,timeline);
        GenesisVoiceLine(voice,words,"Ending-Ahmed-1",firstVoice,"AHMED: I’ve recovered the report.",0,1.55);
        GenesisCue(words,firstVoice+1.78,1.52,"AHMED: There’s a scheduled exchange.");
        GenesisCue(words,firstVoice+3.44,1.96,"AHMED: Location and time are both listed.");
        GenesisVoiceLine(voice,words,"Ending-Commander-1",commanderReply,"COMMANDER: Then we know where to look.",0,2);
        GenesisCue(words,commanderReply+GenesisSpeechDelay("Ending-Commander-1")+2.26,1.44,"COMMANDER: Proceed to the location, Lieutenant.");
        GenesisVoiceLine(voice,words,"Ending-Ahmed-2",operativeQuestion,"AHMED: And the missing operative, sir?",0,1.7);
        GenesisVoiceLine(voice,words,"Ending-Commander-2",finalReply,"COMMANDER: Stay focused on the assignment.",0,2.1);
        GenesisCue(words,wideStart+.15,2.85,"REPORT D-17 / SCHEDULED EXCHANGE\nFirst light — WINDPIPE SURREAL\nReturn to the communications checkpoint.");
        // The real evidence prop remains visible before recovery, follows the retargeted
        // palm during the shot, and is removed on natural completion or Skip.
        var visibility=timeline.CreateTrack<ActivationTrack>(null,"Recovered log / remove from world after pickup");visibility.postPlaybackState=ActivationTrack.PostPlaybackState.Inactive;director.SetGenericBinding(visibility,report.gameObject);visibility.CreateDefaultClip().duration=duration;
        var action=root.gameObject.AddComponent<MissionCinematicWorldAction>();action.closing=close;action.closingActor=hero;action.recoveredFolder=report;action.alignDocumentAtContact=true;action.standingDocumentPickup=true;action.documentHoldEnd=(float)duration;action.documentReleaseEnd=(float)duration+1;action.documentPickupLean=15;action.documentReadingOffset=new Vector3(-.2f,-.65f,.6f);
        var rest=Group("Log / original resting pose",actors);rest.SetPositionAndRotation(restPosition,restRotation);action.documentRest=rest;
        foreach(var t in report.Cast<Transform>().Where(t=>t.name=="Log / edge grip").ToArray())Object.DestroyImmediate(t.gameObject);
        var grip=Group("Log / edge grip",report);var bounds=GenesisBookBounds(report);
        grip.localPosition=new Vector3(bounds.min.x+.012f/Mathf.Abs(report.lossyScale.x),bounds.min.y-.004f/Mathf.Abs(report.lossyScale.y),bounds.center.z);action.documentGrip=grip;
        director.time=0;director.Evaluate();MissionCinematicController.EvaluateStaging(director,close.actorStaging,close.shotStaging);
        var hand=hero.GetBoneTransform(HumanBodyBones.RightHand);var palm=Group("Log / palm contact",hand);var finger=hero.GetBoneTransform(HumanBodyBones.RightMiddleProximal);palm.position=finger!=null?Vector3.Lerp(hand.position,finger.position,.55f):hand.position;action.documentPalm=palm;
        var index=hero.GetBoneTransform(HumanBodyBones.RightIndexProximal);var little=hero.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        var fingerAxis=hand.InverseTransformDirection((finger.position-hand.position).normalized);
        var palmAxis=hand.InverseTransformDirection(Vector3.Cross(little.position-hand.position,index.position-hand.position).normalized);
        var wristFrame=Quaternion.LookRotation(fingerAxis,palmAxis);
        var contactRotation=Quaternion.LookRotation(-report.forward,report.up)*Quaternion.Inverse(wristFrame);
        action.documentRotationInHand=Quaternion.Inverse(contactRotation)*restRotation;
        float contactError=0;
        for(int pass=0;pass<8;pass++) {
            resetPose();director.RebuildGraph();director.time=1.599;director.Evaluate();MissionCinematicController.EvaluateStaging(director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(1.599f);
            var error=action.documentPalm.position-grip.position;contactError=error.magnitude;
            if(contactError<.025f)break;
            var shoulder=hero.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
            var adjustment=new Vector3(error.x,0,error.z);
            if(pass==0&&contactError>.04f)adjustment+=new Vector3(shoulder.x-grip.position.x,0,shoulder.z-grip.position.z)*.7f;
            close.actorStaging[0].start-=adjustment;close.actorStaging[0].end-=adjustment;
        }
        File.WriteAllText(RecoveryEvidence+"/contact-authoring.txt","Rest contact error="+contactError+"\nPalm="+palm.position+"\nGrip world="+grip.position+"\nBook local bounds="+bounds+"\nGrip="+grip.localPosition+"\nActor="+close.actorStaging[0].start+"\nLean="+action.documentPickupLean+" Shoulder="+hero.GetBoneTransform(HumanBodyBones.RightUpperArm).position+" Head="+hero.GetBoneTransform(HumanBodyBones.Head).position+" Arm length="+(Vector3.Distance(hero.GetBoneTransform(HumanBodyBones.RightUpperArm).position,hero.GetBoneTransform(HumanBodyBones.RightLowerArm).position)+Vector3.Distance(hero.GetBoneTransform(HumanBodyBones.RightLowerArm).position,hand.position))+"\n");
        Capture("report-recovery/contact-authoring",close.cameras[0].transform.position,grip.position+Vector3.up*.4f);
        Require(contactError<.04f,"Palm must reach the book edge before it lifts: "+contactError);
        resetPose();director.RebuildGraph();director.time=5;director.Evaluate();MissionCinematicController.EvaluateStaging(director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(5);
        Capture("report-recovery/reading-authoring",close.cameras[1].transform.position,hero.GetBoneTransform(HumanBodyBones.Head).position+Vector3.down*.25f);
        director.Stop();resetPose();report.SetPositionAndRotation(restPosition,restRotation);report.gameObject.SetActive(true);actors.gameObject.SetActive(false);close.overlay.gameObject.SetActive(false);foreach(var camera in close.cameras)camera.gameObject.SetActive(false);
        EditorUtility.SetDirty(timeline);
        BuildGenesisOpeningVoice(flow.manager.missionCinematic);
        WriteGenesisVoiceSchedule(flow.manager.missionCinematic.opening,director);
        File.WriteAllText(RecoveryEvidence+"/authored.txt",duration.ToString("F3")+"-second native Timeline; three Cinemachine shots; one-handed standing bend, planted feet, standing review, selected-character retargeting and four recorded replies. Opening retains 32 seconds and uses both supplied recordings.\nReport: "+restPosition+"\nActor: "+close.actorStaging[0].start+"\nCompletion still requires the ground checkpoint.\n");
    }
    static Bounds GenesisBookBounds(Transform book)
    {
        bool found=false;var result=new Bounds();
        foreach(var mesh in book.GetComponentsInChildren<MeshFilter>(true)) {
            var b=mesh.sharedMesh.bounds;
            for(int i=0;i<8;i++) {
                var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                var local=book.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                if(!found){result=new Bounds(local,Vector3.zero);found=true;}else result.Encapsulate(local);
            }
        }
        Require(found,"Book mesh bounds must resolve.");return result;
    }
    static void RecoveryPlaytest()
    {
        CampaignValidate();Directory.CreateDirectory(RecoveryEvidence);File.Delete(RecoveryEvidence+"/playtest.result");campaignTesting=false;usabilityTesting=false;recoveryTesting=true;Playtest();
    }
    static IEnumerator RecoveryScenario()
    {
        yield return Wait(.5f);SeedGenesisValidation();yield return ReloadGenesis();
        var manager=All<GameManager>().Single();var flow=manager.authoredMission;var player=flow.player;
        var opening=manager.missionCinematic;CheckGenesisVoice(opening.opening,2);int openingSample=0;bool openingAudio=false;
        var patrols=opening.guards.Where(g=>g!=null).ToArray();var patrolPrevious=patrols.Select(g=>g.transform.position).ToArray();var patrolDistance=new float[patrols.Length];var detections=patrols.Select(g=>g.PlayerDetectionCount).ToArray();bool patrolProtection=true;int patrolCapture=0;
        Check(opening.allowOpeningPatrols&&patrols.All(g=>g.enabled),"Opening keeps the existing patrol controllers active");
        var openingSource=opening.opening.GetGenericBinding(((TimelineAsset)opening.opening.playableAsset).GetOutputTracks().OfType<AudioTrack>().Single()) as AudioSource;
        while(opening.IsBlockingGameplay){
            for(int i=0;i<patrols.Length;i++){patrolDistance[i]+=Vector3.Distance(patrolPrevious[i],patrols[i].transform.position);patrolPrevious[i]=patrols[i].transform.position;patrolProtection&=patrols[i].PlayerDetectionCount==detections[i]&&patrols[i].GetComponentsInChildren<Behaviour>(true).Where(b=>b is FieldOfView||b is Weapon).All(b=>!b.enabled);}
            if(patrolCapture==0&&opening.opening.time>=2){RuntimeCapture("report-recovery/opening-patrols-start");patrolCapture++;}
            if(patrolCapture==1&&opening.opening.time>=7){RuntimeCapture("report-recovery/opening-patrols-moving");patrolCapture++;}
            openingAudio|=openingSource.isPlaying;
            if(openingSample==0&&opening.opening.time>=20.5){Check(opening.subtitle.text.Contains("He didn’t leave voluntarily."),"Opening Ahmed subtitle follows his voice");RuntimeCapture("report-recovery/opening-ahmed-voice");openingSample++;}
            if(openingSample==1&&opening.opening.time>=23.5){Check(opening.subtitle.text.Contains("Recover his report."),"Opening Commander subtitle follows his voice");RuntimeCapture("report-recovery/opening-commander-voice");openingSample++;}
            yield return null;
        }
        Check(patrolDistance.All(d=>d>1),"Every opening guard traverses its patrol route ("+string.Join(", ",patrolDistance.Select(d=>d.ToString("F1")))+" m)");
        Check(patrolProtection,"Opening patrols do not detect or shoot at the controlled player");
        File.WriteAllText(RecoveryEvidence+"/opening-patrols.txt",string.Join("\n",patrols.Select((g,i)=>g.name+" travelled="+patrolDistance[i].ToString("F3")+" m detections="+(g.PlayerDetectionCount-detections[i])))+"\nPerception and weapons disabled throughout opening.\n");
        Check(openingSample==2&&openingAudio&&!openingSource.isPlaying,"Opening voice plays and stops on natural handoff");yield return Wait(.4f);
        Check(patrols.All(g=>g.enabled&&g.GetComponent<FieldOfView>().enabled),"Natural handoff restores patrol perception without resetting their routes");
        var handoffPositions=patrols.Select(g=>g.transform.position).ToArray();yield return Wait(1.5f);
        Check(patrols.Where((g,i)=>Vector3.Distance(g.transform.position,handoffPositions[i])>.5f).Any(),"Patrol locomotion continues after the opening handoff");
        Check(flow.closing!=null&&flow.closing.PlaysOnRecovery&&flow.closing.director.duration>=18&&flow.closing.director.duration<=25,"Log recovery Timeline accommodates all four recorded replies");
        CheckGenesisVoice(flow.closing.director,4);
        var authored=(TimelineAsset)flow.closing.director.playableAsset;
        var dialogue=authored.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().Select(c=>((MissionSubtitleClip)c.asset).subtitle).ToArray();
        Check(flow.closing.cameras.Length==3&&dialogue.Any(s=>s.Contains("First light — WINDPIPE SURREAL"))&&dialogue.Contains("COMMANDER: Stay focused on the assignment."),"Three bound shots preserve the exchange location and supplied Commander replies");
        Check(!flow.TryInteract("operative-log",player)&&!flow.extraction.Available,"Recovery cinematic and exit cannot bypass the two clues");
        SuspendGenesisGuards();InteractGenesis(flow,"workstation");InteractGenesis(flow,"severed-lead");ApproachGenesis(flow,"operative-log");yield return Wait(.15f);
        var pickupPosition=player.transform.position;var health=player.GetComponent<PlayerHealth>();float hp=health.health;
        Check(flow.TryInteract("operative-log",player),"Report interaction starts recovery cinematic");var close=flow.closing;var action=close.GetComponent<MissionCinematicWorldAction>();
        Check(close.IsPlaying&&manager.CinematicBlocksGameplay&&!flow.CanAct&&!flow.extraction.Available&&!manager.MissionEnded,"Cinematic owns control and delays extraction without completing the mission");
        Check(!flow.TryInteract("operative-log",player)&&!close.Begin(player),"Repeated pickup cannot replay the recovery");
        health.TakeDamage(999);Check(health.health==hp,"Recovery protects player from damage");
        var world=player.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true).GetComponent<Canvas>();Check(!world.enabled,"Player world health bar is hidden during recovery");
        var voiceTrack=authored.GetOutputTracks().OfType<AudioTrack>().Single();var voiceSource=(AudioSource)close.director.GetGenericBinding(voiceTrack);var voiceClips=voiceTrack.GetClips().ToArray();
        float clock=manager.missionMastery.ElapsedSeconds;int sample=0;float gripError=0;float standingHead=0,freeHandClearance=float.PositiveInfinity,kneeClearance=float.PositiveInfinity;bool recoveryAudio=false;int spokenPhrases=0;
        var phrases=authored.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().Where(c=>((MissionSubtitleClip)c.asset).subtitle.Contains(":")).OrderBy(c=>c.start).ToArray();
        double[] samples={1.5,5,voiceClips[1].start+.6,close.director.duration-1.5};
        while(close.IsPlaying){
            recoveryAudio|=voiceSource.isPlaying;
            if(spokenPhrases<phrases.Length&&close.director.time>=phrases[spokenPhrases].start+.2){var expected=((MissionSubtitleClip)phrases[spokenPhrases].asset).subtitle.Split(':')[1].Trim();Check(close.overlay.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains(expected)),"Recovery subtitle matches recorded phrase "+(spokenPhrases+1));spokenPhrases++;}
            if(close.director.time>2.7&&close.director.time<8)gripError=Mathf.Max(gripError,Vector3.Distance(action.documentPalm.position,action.documentGrip.position));
            if(close.director.time>1.3&&close.director.time<1.6){
                freeHandClearance=Mathf.Min(freeHandClearance,Vector3.Distance(close.playerActor.GetBoneTransform(HumanBodyBones.LeftHand).position,action.documentGrip.position));
                kneeClearance=Mathf.Min(kneeClearance,Mathf.Min(close.playerActor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position.y,close.playerActor.GetBoneTransform(HumanBodyBones.RightLowerLeg).position.y)-close.actorStaging[0].start.y);
            }
            if(close.director.time>4&&close.director.time<6)standingHead=close.playerActor.GetBoneTransform(HumanBodyBones.Head).position.y-close.actorStaging[0].start.y;
            if(sample<samples.Length&&close.director.time>=samples[sample]){
                if(sample==3)Check(!Physics.Linecast(close.cameras[2].transform.position,close.playerActor.GetBoneTransform(HumanBodyBones.Head).position,1,QueryTriggerInteraction.Ignore),"Final recovery shot has a clear view of the standing player's head");
                RuntimeCapture("report-recovery/shot-"+(sample+1));if(sample==2)RuntimeCapture("report-recovery/commander-tablet",1200,900);sample++;
            }
            yield return null;
        }
        Check(sample==4&&close.RestoreCount==1&&close.ReadyToComplete,"All three recovery shots play and naturally restore once");
        Check(recoveryAudio&&!voiceSource.isPlaying&&spokenPhrases==7,"All recorded recovery phrases play and audio stops on handoff");
        Check(gripError<.02f,"Recovered log stays attached to the selected character's palm ("+gripError.ToString("F4")+" m)");
        Check(action.standingDocumentPickup&&standingHead>2.4f,"Player stands at full height while reviewing the report (head "+standingHead.ToString("F2")+" m)");
        Check(!float.IsInfinity(freeHandClearance)&&freeHandClearance>.7f,"Free hand stays away from the resting book during the one-handed pickup");
        Check(!float.IsInfinity(kneeClearance)&&kneeClearance>.35f,"Both knees stay off the floor during the standing bend");
        Check(manager.missionMastery.ElapsedSeconds-clock<.12f,"Recovery is excluded from gameplay timing");
        yield return Wait(.2f);
        File.WriteAllText(RecoveryEvidence+"/handoff.txt","CanAct="+flow.CanAct+" HUD="+world.enabled+" input="+player.CanAcceptGameplayInput+" displacement="+Vector3.Distance(player.transform.position,pickupPosition)+" paused="+player.IsCombatPaused+" ended="+manager.MissionEnded+" cinematic="+manager.CinematicBlocksGameplay+"\n");
        Check(flow.CanAct&&world.enabled&&player.CanAcceptGameplayInput&&Vector3.Distance(player.transform.position,pickupPosition)<.15f,"Recovery restores world health HUD and control at the actual pickup location");
        Check(!action.recoveredFolder.gameObject.activeSelf&&flow.extraction.Available&&!manager.MissionEnded,"Collected log disappears and the blinking ground exit unlocks");
        Check(!flow.TryExtract(flow.extraction,player),"Recovery alone cannot complete the mission from Operations");
        player.SetClickToMove(true);yield return WalkGenesis(player,new Vector3(0,0,8));RuntimeCapture("report-recovery/return-to-extraction");yield return WalkGenesis(player,flow.extraction.transform.position,true);yield return Wait(.4f);
        Check(manager.SuccessSaved&&manager.missionMastery.Nonlethal,"Natural recovery plus physical extraction saves nonlethal completion");
        yield return ReloadGenesis();manager=All<GameManager>().Single();flow=manager.authoredMission;player=flow.player;
        manager.missionCinematic.opening.time=20.4;manager.missionCinematic.opening.Evaluate();yield return Wait(.2f);manager.missionCinematic.Skip();yield return Wait(.4f);
        Check(!manager.missionCinematic.opening.GetComponentsInChildren<AudioSource>(true).Any(s=>s.isPlaying),"Opening Skip stops the active voice recording");
        Check(manager.missionCinematic.guards.All(g=>g.enabled&&g.GetComponent<FieldOfView>().enabled),"Opening Skip restores normal patrol perception");SuspendGenesisGuards();
        InteractGenesis(flow,"severed-lead");InteractGenesis(flow,"workstation");InteractGenesis(flow,"personal-note");ApproachGenesis(flow,"operative-log");yield return Wait(.15f);pickupPosition=player.transform.position;
        var armored=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.Single(c=>c.id=="rook");
        // Select the cinematic role before its normal one-time preparation. This only
        // changes the temporary scene instance; equipment preferences/purchases are untouched.
        typeof(CharacterActivator).GetProperty(nameof(CharacterActivator.ActiveCharacter)).SetValue(player.GetComponent<CharacterActivator>(),armored);
        flow.TryInteract("operative-log",player);close=flow.closing;yield return Wait(.3f);
        close.director.time=1.599;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action=close.GetComponent<MissionCinematicWorldAction>();action.EvaluateDocumentPickup(1.599f);
        float armoredContact=Vector3.Distance(action.documentPalm.position,action.documentGrip.position);
        Check(armoredContact<.015f,"Armored ROOK reaches the resting book before lift ("+armoredContact.ToString("F4")+" m)");
        yield return Wait(4);action=close.GetComponent<MissionCinematicWorldAction>();
        Check(action.closingActor==close.playerActor&&Vector3.Distance(action.documentPalm.position,action.documentGrip.position)<.02f,"Armored ROOK also holds the report using the retargeted palm");
        Check(close.playerActor.GetBoneTransform(HumanBodyBones.Head).position.y-close.actorStaging[0].start.y>2.4f,"Armored ROOK also stands while reviewing the report");
        RuntimeCapture("report-recovery/armored-rook-reading");close.Skip();close.Skip();yield return Wait(.4f);
        Check(!close.GetComponentsInChildren<AudioSource>(true).Any(s=>s.isPlaying),"Recovery Skip stops its voice immediately");
        Check(close.RestoreCount==1&&close.ReadyToComplete&&flow.CanAct&&flow.extraction.Available&&!manager.MissionEnded,"Repeated recovery Skip restores once and still requires extraction");
        Check(Vector3.Distance(player.transform.position,pickupPosition)<.15f&&player.GetComponentInChildren<Canvas>(true).enabled,"Recovery Skip preserves player location and restores the world HUD");
        Check(manager.missionMastery.AllEvidence&&manager.missionMastery.ClueOrder=="severed-lead → workstation","Reverse clue order and optional personal note remain valid");
        WarpGenesis(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);yield return Wait(.4f);Check(manager.SuccessSaved&&CampaignProgressionManager.Current.CanLaunch("LTA_003"),"Skipped recovery preserves all-evidence save and Windpipe continuity");
        yield return ReloadGenesis();manager=All<GameManager>().Single();flow=manager.authoredMission;player=flow.player;manager.missionCinematic.Skip();yield return Wait(.4f);SuspendGenesisGuards();InteractGenesis(flow,"workstation");InteractGenesis(flow,"severed-lead");ApproachGenesis(flow,"operative-log");flow.TryInteract("operative-log",player);close=flow.closing;
        Check(close.IsPlaying&&close.RestoreCount==0,"Fresh attempt resets the recovery presentation");yield return Wait(3.4f);
        Check(close.GetComponentsInChildren<AudioSource>(true).Any(s=>s.isPlaying),"Interruption fixture reaches an actively voiced recovery");manager.TryFailMission("Validation: recovery interruption");yield return Wait(.2f);
        Check(manager.MissionFailed&&!close.IsPlaying&&!close.ReadyToComplete&&!flow.extraction.Available&&close.RestoreCount==1,"Failure cancels recovery without unlocking extraction or success");
        Check(!close.GetComponentsInChildren<AudioSource>(true).Any(s=>s.isPlaying),"Failure stops the recovery voice output");
        yield return RecoveryCharacterMatrix();
        yield return ReloadGenesis();manager=All<GameManager>().Single();yield return Wait(1);
        Check(manager.missionCinematic.IsBlockingGameplay&&manager.missionCinematic.guards.Any(g=>g.GetComponent<NavMeshAgent>().velocity.sqrMagnitude>.01f),"Opening interruption fixture reaches moving patrols");
        manager.TryFailMission("Validation: opening patrol interruption");yield return Wait(.25f);
        Check(manager.MissionFailed&&!manager.missionCinematic.IsBlockingGameplay&&manager.missionCinematic.guards.All(g=>!g.enabled&&(!g.GetComponent<NavMeshAgent>().enabled||!g.GetComponent<NavMeshAgent>().isOnNavMesh||g.GetComponent<NavMeshAgent>().isStopped)),"Opening failure stops patrol movement and restores the cinematic once");
        Check(errors.Count==0,"No game-script errors in exercised recovery paths");
    }
}
