using System;
using System.Collections;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    static bool campaignTesting;
    static void CampaignValidate()
    {
        Open();validation.Clear();checks=0;var manager=All<GameManager>().Single();var flow=manager.authoredMission;Require(flow!=null,"Genesis investigation must be installed.");flow.ValidatePlan();
        Check(AssetDatabase.AssetPathToGUID(ScenePath)=="99c9720ab356a0642a771bea13969a05","Original scene GUID retained");
        var catalog=CampaignProgressionManager.Catalog;var mission=catalog.ForScene(ScenePath);Check(mission.missionId=="LTA_002"&&mission.campaignOrder==2,"Stable mission ID LTA_002 and campaign order 2 retained");
        File.WriteAllText(CampaignEvidence+"/catalog-audit.txt",string.Join("\n",catalog.Ordered.Select(m=>m.missionId+" | "+m.campaignOrder+" | "+m.scenePath+" | release="+m.availableInRelease))+"\nMaster proposes 21 missions; actual release roster retained without enabling scenes.\n");
        Check(flow.stages.Count(s=>s.required)==3&&flow.stages.Where(s=>s.required).All(s=>s.condition==MissionCondition.Interact),"Three mandatory interaction objectives; no compulsory elimination");
        Check(flow.stages.Where(s=>s.objectiveId=="workstation"||s.objectiveId=="severed-lead").All(s=>s.prerequisites.Length==0),"Two independent clues support either order");
        Check(flow.stages.Single(s=>s.objectiveId=="operative-log").prerequisites.OrderBy(s=>s).SequenceEqual(new[]{"severed-lead","workstation"}),"Operative log requires both clues");
        Check(!flow.stages.Single(s=>s.objectiveId=="personal-note").required,"Personal note never blocks completion");
        Check(All<NPCController>().Length==6,"Six existing guard identities retained");
        Check(All<Transform>().Where(t=>t.parent==null&&t.name.StartsWith("Chopper")).All(t=>!t.gameObject.activeSelf),"Helicopters retired in this scene only");
        Check(flow.extraction.transform.position.z>15&&flow.extraction.GetComponent<Collider>().isTrigger,"Ground exit uses a physical checkpoint trigger");
        Check(manager.missionCinematic.opening.duration>=20&&manager.missionCinematic.opening.duration<=40,"Opening is a real 32-second Timeline");
        var timeline=(TimelineAsset)manager.missionCinematic.opening.playableAsset;
        Check(timeline.GetOutputTracks().OfType<AnimationTrack>().Count()>=2&&manager.missionCinematic.shots.Length==5,"Five bound Cinemachine shots plus humanoid and reveal animation tracks");
        var words=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().Select(c=>((MissionSubtitleClip)c.asset).subtitle).ToArray();
        Check(words.Contains("Ahmed: He didn’t leave voluntarily.")&&words.Contains("Commander: Recover his report."),"Both approved dialogue lines preserved exactly");
        Check(manager.missionMastery.narrativeHandoff.Contains("WINDPIPE SURREAL")&&All<EnvironmentalIntel>().Single().cues.Single(c=>c.objectiveId=="operative-log").text.Contains("Scheduled exchange: FIRST LIGHT"),"Recovered log identifies scheduled exchange and Windpipe handoff");
        Check(manager.missionMastery.timeTargetSeconds==540&&manager.missionMastery.allEvidenceIds.Length==4,"Nine-minute upper mastery target and all-evidence set authored");
        var player=flow.player;
        foreach(var stage in flow.stages)Check(RouteLength(player.transform.position,stage.destination.position)>0,"Baked insertion path reaches "+stage.objectiveId);
        foreach(var w in Wings)Check(RouteLength(player.transform.position,w.Centre)>0,"Retained building footprint reachable: "+w.name);
        foreach(var p in new[]{new Vector3(-30,0,-24),new Vector3(30,0,-44),new Vector3(0,0,-44),new Vector3(0,0,-81),flow.extraction.transform.position})Check(RouteLength(player.transform.position,p)>0,"Alternate/central/exit path reaches "+p);
        foreach(var guard in All<NPCController>()){
            var sight=guard.GetComponent<FieldOfView>();Check((sight.obstacleMask.value&1)!=0&&sight.sightHeight>0,"Architecture occludes guard sight: "+guard.name);
            for(int i=0;i<guard.waypoints.Length;i++)Check(RouteLength(guard.waypoints[i].transform.position,guard.waypoints[(i+1)%guard.waypoints.Length].transform.position)>0,"Patrol path "+guard.name+" / "+i);
        }
        var hiding=CampaignBodyHidingSetup.VerifyAuthoredScene(ScenePath,true);Check(hiding.verified==7,"Existing body-hiding validator verifies seven containers and their anchors");
        Check(All<BodyHidingSpot>().Count(s=>s.isActiveAndEnabled)==7,"Seven body-hiding spots remain active");
        var decor=All<Transform>().Single(t=>t.name==CampaignWorld);
        Check(decor.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),"All terrain dressing and loose decorative debris are noncolliding");
        Check(decor.GetComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild,"Decoration excluded from navigation bake");
        Check(decor.GetComponentsInChildren<MeshFilter>().All(f=>f.sharedMesh!=null),"All environmental meshes resolve through AssetDatabase");
        Check(All<Light>().Where(l=>l.isActiveAndEnabled&&l.type!=LightType.Directional).All(l=>l.shadows==LightShadows.None),"Local lights avoid realtime shadow maps for mobile");
        Check(decor.GetComponentsInChildren<LODGroup>().Length>30,"Woodland uses screen-relative culling LODs");
        string result=validation+"PASS: "+checks+" Genesis scene/navigation checks. Device and human timing QA remain separate.\n";
        File.WriteAllText(CampaignEvidence+"/edit-validation.txt",result);File.WriteAllText(Evidence+"/edit-validation.txt",result);
    }
    static void CampaignPlaytest(){CampaignValidate();campaignTesting=true;Playtest();}
    static void SeedGenesisValidation()
    {
        // Build availability is deliberately unchanged. The isolated fixture supplies its own
        // availability predicate to exercise save/progression logic for these disabled scenes.
        var scope="validation:GenesisLayout";
        var directory=SessionState.GetString("CampaignProgression.TestDirectory","");
        Require(Path.GetFullPath(directory).StartsWith(Path.GetTempPath(),StringComparison.Ordinal),"Test store must remain temporary.");
        var service=new CampaignProgression(CampaignProgressionManager.Catalog,new CampaignSaveStore(directory,scope),scope,m=>m.availableInRelease&&File.Exists(m.scenePath));
        var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
        var facade=typeof(CampaignProgressionManager);
        var profiles=(System.Collections.Generic.Dictionary<string,CampaignProgression>)facade.GetField("profiles",flags).GetValue(null);
        profiles[scope]=service;facade.GetField("current",flags).SetValue(null,service);facade.GetField("scope",flags).SetValue(null,scope);
        validation.AppendLine("FIXTURE: Genesis/Windpipe remain disabled in Build Settings. Save/progression testing uses an isolated temporary profile and test-only availability predicate; release launchability is not certified.");
        // Only a temporary validation profile is used. Seed the predecessor receipt to test
        // the real Genesis campaign unlock/save path without opening or editing that scene.
        var session=service.BeginAttempt("LTA_001");Require(session!=null,"Temporary predecessor fixture must launch.");
        var committed=service.TryCommitSuccess(session,new MissionResult{attemptId=session.AttemptId,missionId=session.MissionId,completedUtc=DateTime.UtcNow.ToString("O"),objective="Genesis fixture predecessor"});
        Require(committed==CommitResult.Committed&&service.CanLaunch("LTA_002"),"Temporary Genesis profile must be unlocked.");
    }
    static void SuspendGenesisGuards()
    {
        foreach(var g in All<NPCController>()){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is Weapon||b is TriggerSound)b.enabled=false;g.GetComponent<Weapon>()?.StopShooting();}
    }
    static void WarpGenesis(PlayerScript player,Vector3 point)
    {
        var a=player.GetComponent<NavMeshAgent>();Require(NavMesh.SamplePosition(point,out var hit,3,NavMesh.AllAreas)&&a.Warp(hit.position),"Player warp onto authored navigation at "+point);Physics.SyncTransforms();
    }
    static void ApproachGenesis(MissionFlowController flow,string id)
    {
        var stage=flow.stages.Single(s=>s.objectiveId==id);
        for(int ring=1;ring<=3;ring++)for(int i=0;i<24;i++){
            var p=stage.destination.position+Quaternion.Euler(0,i*15,0)*Vector3.forward*(ring*.8f);
            if(!NavMesh.SamplePosition(p,out var hit,.45f,NavMesh.AllAreas))continue;WarpGenesis(flow.player,hit.position);if(flow.CanInteract(stage))return;
        }
        throw new Exception("No physical interaction access to "+id);
    }
    static void InteractGenesis(MissionFlowController flow,string id){ApproachGenesis(flow,id);Check(flow.TryInteract(id,flow.player),"Actual interaction API succeeds: "+id);Check(!flow.TryInteract(id,flow.player),"Repeated interaction is idempotent: "+id);}
    static IEnumerator ReloadGenesis(){EditorSceneManager.LoadSceneInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return Wait(.5f);}
    static IEnumerator CampaignScenario()
    {
        yield return Wait(.5f);SeedGenesisValidation();yield return ReloadGenesis();
        var manager=All<GameManager>().Single();var flow=manager.authoredMission;var cine=manager.missionCinematic;var player=flow.player;var mastery=manager.missionMastery;var health=player.GetComponent<PlayerHealth>();
        Check(cine.IsBlockingGameplay&&!player.CanAcceptGameplayInput&&!flow.CanAct,"Opening blocks input and objective interactions");
        float hp=health.health;health.TakeDamage(999);Check(health.health==hp,"Opening rejects damage");Check(mastery.ElapsedSeconds==0,"Gameplay timer excludes opening");
        int sample=0;double[] times={3,11,17,22,29};var frames=new System.Collections.Generic.List<float>();
        while(cine.IsBlockingGameplay){frames.Add(Time.unscaledDeltaTime);if(sample<times.Length&&cine.opening.time>=times[sample]){RuntimeCapture("genesis-opening-"+(sample+1));sample++;}yield return null;}
        Check(sample==5&&cine.RestoreCount==1,"Natural opening plays all five shots and restores once");
        Check(player.CanAcceptGameplayInput&&cine.guards.All(g=>g.enabled)&&!cine.stagedActors.activeSelf,"Handoff restores player, AI and actor visibility");
        Check(cine.shots.All(s=>!s.gameObject.activeSelf)&&cine.overlay.gameObject.activeSelf==false,"Handoff releases cinematic cameras and overlay");
        cine.Skip();Check(cine.RestoreCount==1,"Skip after natural completion is harmless");yield return Wait(.4f);
        Check(flow.Initialized&&flow.CanAct&&mastery.ElapsedSeconds<2,"Objective flow starts after control returns");
        frames.Sort();validation.AppendLine("Desktop Editor opening sample: "+frames.Count+" frames, median delta "+(frames[frames.Count/2]*1000).ToString("F2")+" ms, allocated Unity memory "+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MiB. Includes screenshot/editor overhead; not a mobile benchmark.");
        RuntimeCapture("genesis-gameplay-insertion");
        var tactical=Object.FindFirstObjectByType<TacticalMapView>();Check(tactical!=null&&tactical.CanOpen,"Existing tactical map is available after opening");tactical.Open();yield return null;
        Check(tactical.IsOpen&&tactical.AreaCount>=10,"Expanded map includes retained functional areas and investigation destinations");RuntimeCapture("genesis-expanded-map");tactical.Close();yield return null;
        // Navigation/logic fixture suspends combat. A separate AI smoke section below restores it.
        SuspendGenesisGuards();
        Check(!flow.TryInteract("operative-log",player)&&!flow.TryExtract(flow.extraction,player),"Early log and ground extraction are blocked");
        flow.stages[0].presentation.TaskComplete();Check(!flow.stages[0].presentation.IsCompleted,"Legacy objective callback cannot bypass managed state");
        Check(!flow.TryInteract("workstation",player),"Distant interaction rejected");
        InteractGenesis(flow,"workstation");Check(flow.State("operative-log")==ObjectiveState.Inactive,"One clue does not unlock the report");
        InteractGenesis(flow,"severed-lead");Check(flow.State("operative-log")==ObjectiveState.Active,"Both clues unlock log, workstation-first order");
        Check(mastery.ClueOrder=="workstation → severed-lead","Workstation-first clue order is recorded");
        ApproachGenesis(flow,"operative-log");float clock=mastery.ElapsedSeconds;Time.timeScale=0;double stop=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<stop)yield return null;
        Check(!flow.TryInteract("operative-log",player)&&mastery.ElapsedSeconds==clock,"Pause blocks interactions and gameplay timing");Time.timeScale=1;
        var prompt=All<MissionInteractionPrompt>().Single();yield return Wait(.4f);
        if(prompt.PromptButton==null||!prompt.PromptButton.gameObject.activeInHierarchy)File.WriteAllText(CampaignEvidence+"/prompt-diagnostic.txt","CanAct="+flow.CanAct+" interact="+flow.CanInteract(flow.stages.Single(s=>s.objectiveId=="operative-log"))+"\n"+(prompt.PromptButton==null?"NO BUTTON":string.Join("\n",prompt.PromptButton.GetComponentsInParent<Transform>(true).Select(t=>Hierarchy(t)+" active="+t.gameObject.activeSelf)))+"\nPlayer="+player.transform.position);
        Check(prompt.PromptButton!=null&&prompt.PromptButton.gameObject.activeInHierarchy,"Existing touch interaction prompt is visible at the log");
        RuntimeCapture("genesis-gameplay-log");prompt.PromptButton.onClick.Invoke();flow.closing?.Skip();yield return null;
        Check(flow.RequirementsSatisfied&&flow.extraction.Available&&!mastery.OptionalIntel&&!mastery.AllEvidence,"Report unlocks ground extraction while personal note is ignored");
        Check(All<EnvironmentalIntel>().Single().label.text.Contains("FIRST LIGHT"),"Recovered log displays scheduled exchange");
        WarpGenesis(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);yield return Wait(.3f);
        Check(manager.MissionSucceeded&&manager.SuccessSaved,"Investigation plus ground exit commits success through GameManager");
        Check(manager.Session.Result.objective.Contains("All evidence: —")&&manager.Session.Result.objective.Contains("WINDPIPE SURREAL"),"Saved result records optional-evidence omission and narrative handoff");
        Check(mastery.Nonlethal&&manager.Session.Result.eliminations==0,"No-elimination clear is accepted");
        var data=CampaignProgressionManager.Current.Snapshot;Check(data.receipts.Count==2&&CampaignProgressionManager.Current.CanLaunch("LTA_003"),"One Genesis receipt unlocks Windpipe in isolated profile");
        manager.MissionComplete();flow.TryExtract(flow.extraction,player);Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==2,"Duplicate success/extraction cannot duplicate receipts");
        Check(manager.NextMissionScene()=="WINDPIPE SURREAL"&&manager.CompletionView.next.interactable,"Continue points to existing Windpipe scene");yield return Wait(.7f);RuntimeCapture("genesis-debrief-no-note");
        yield return ReloadGenesis();manager=All<GameManager>().Single();flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;mastery=manager.missionMastery;
        Check(manager.Session.Mode==LaunchMode.Replay,"Completed Genesis launches as replay");cine.Skip();cine.Skip();yield return Wait(.4f);
        Check(cine.RestoreCount==1&&player.CanAcceptGameplayInput&&cine.guards.All(g=>g.enabled),"Repeated cinematic skip restores input and guards exactly once");
        SuspendGenesisGuards();Check(flow.State("operative-log")==ObjectiveState.Inactive&&mastery.ClueOrder=="","Replay resets evidence and order state");
        // Exercise continuous native movement through both routes and interior doorways.
        bool originalMovement=player.enableClickToMove;player.SetClickToMove(true);yield return null;
        var agent=player.GetComponent<NavMeshAgent>();float travelled=0;var previous=player.transform.position;
        foreach(var point in new[]{new Vector3(-30,0,-24),new Vector3(-21,0,-43),new Vector3(-21,0,-66),new Vector3(0,0,-81),new Vector3(18,0,-66),new Vector3(29,0,-44),new Vector3(25,0,-24),new Vector3(0,0,12)}){
            Require(NavMesh.SamplePosition(point,out var hit,3,NavMesh.AllAreas),"Route target must be navigable");agent.isStopped=false;Require(agent.SetDestination(hit.position),"Destination accepted");float until=Time.time+90;
            while(Time.time<until&&(agent.pathPending||Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(hit.position.x,hit.position.z))>.8f)){travelled+=Vector3.Distance(previous,player.transform.position);previous=player.transform.position;yield return null;}
            Check(Time.time<until,"Continuous agent traversal reaches "+point);agent.ResetPath();RuntimeCapture("genesis-traversal-"+point.x+"-"+point.z);
        }
        Check(travelled>240,"Native agent traverses alternate routes and interiors ("+travelled.ToString("F1")+" m)");
        player.SetClickToMove(originalMovement);yield return null;
        WarpGenesis(player,flow.stages.Single(s=>s.objectiveId=="covered-route").destination.position);yield return Wait(.4f);Check(mastery.ServiceRoute,"Covered route mastery records physical route checkpoint");
        InteractGenesis(flow,"severed-lead");Check(flow.State("operative-log")==ObjectiveState.Inactive,"Severed-lead-first still requires desk clue");InteractGenesis(flow,"workstation");
        Check(mastery.ClueOrder=="severed-lead → workstation","Reverse clue order is recorded");InteractGenesis(flow,"personal-note");Check(mastery.OptionalIntel&&!mastery.AllEvidence,"Optional personal note is recoverable before log");yield return Wait(1);RuntimeCapture("genesis-personal-note");RuntimeCapture("genesis-personal-note-wide",1950,900);RuntimeCapture("genesis-personal-note-tablet",1200,900);
        InteractGenesis(flow,"operative-log");flow.closing?.Skip();Check(mastery.AllEvidence,"All-evidence mastery requires all four evidence items");
        WarpGenesis(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);yield return Wait(.3f);
        Check(manager.MissionSucceeded&&manager.Session.Result.objective.Contains("All evidence: YES")&&manager.Session.Result.objective.Contains("Lead → Desk"),"Replay saves all-evidence mastery and alternate clue order");
        Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==3&&CampaignProgressionManager.Current.Snapshot.xpReceipts.Count==0,"Replay uses one attempt receipt and grants no validation XP");yield return Wait(.7f);RuntimeCapture("genesis-debrief-all-evidence");RuntimeCapture("genesis-debrief-tablet",1200,900);
        var restored=new CampaignProgression(CampaignProgressionManager.Catalog,new CampaignSaveStore(SessionState.GetString("CampaignProgression.TestDirectory",""),"validation:GenesisLayout"),"validation:GenesisLayout",m=>m.availableInRelease&&File.Exists(m.scenePath));
        Check(restored.GetMissionState("LTA_002")==MissionState.Completed&&restored.CanLaunch("LTA_003")&&restored.Snapshot.receipts.Count==3,"Persisted campaign result and Windpipe unlock survive store reload in isolated fixture");
        yield return ReloadGenesis();manager=All<GameManager>().Single();flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;
        string failedAttempt=manager.Session.AttemptId;Check(manager.TryFailMission("Validation: opening interruption"),"Failure during opening commits through existing terminal authority");yield return null;
        Check(manager.MissionFailed&&!cine.IsBlockingGameplay&&cine.RestoreCount==1&&!player.CanAcceptGameplayInput,"Failure during opening restores ownership while retaining terminal lock");
        manager.ChangeLoadout();yield return null;var loadout=Object.FindFirstObjectByType<SleepySailor.Economy.MissionLoadoutScreen>();Check(loadout!=null,"Change Loadout opens the gear screen");loadout.GetComponentsInChildren<Button>().Single(b=>b.name=="BACK").onClick.Invoke();yield return null;
        yield return ReloadGenesis();manager=All<GameManager>().Single();flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;cine.Skip();yield return Wait(.4f);
        Check(manager.Session.AttemptId!=failedAttempt&&!manager.MissionEnded&&flow.State("operative-log")==ObjectiveState.Inactive,"Retry creates fresh attempt with reset objectives");
        Check(All<NPCController>().All(g=>g.enabled&&g.GetComponent<FieldOfView>().enabled),"Retry restores active AI sensors");
        yield return Wait(2);Check(All<NPCController>().All(g=>g.GetComponent<NavMeshAgent>().isOnNavMesh),"Active-AI smoke: all six guards occupy rebuilt NavMesh");
        SuspendGenesisGuards();player.GetComponent<PlayerHealth>().TakeDamage(999);yield return Wait(.2f);Check(manager.MissionFailed&&!flow.CanAct&&!flow.TryExtract(flow.extraction,player),"Gameplay death and terminal state block extraction");
        Check(errors.Count==0,"No game-script errors in exercised Genesis paths");
    }
}
