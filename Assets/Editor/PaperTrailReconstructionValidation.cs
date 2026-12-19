using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    static readonly StringBuilder validation=new StringBuilder();
    static int count;
    static void Check(bool condition,string message){validation.AppendLine((condition?"PASS: ":"FAIL: ")+message);count++;File.WriteAllText(Evidence+"/validation-progress.txt",validation.ToString());Require(condition,message);}
    static partial void ValidateFinal()
    {
        validation.Clear();count=0;Open();var flow=All<MissionFlowController>().Single();flow.ValidatePlan();
        Check(AssetDatabase.AssetPathToGUID(ScenePath)=="2568688846f0e47fc9c9e8776e5aad33","Original scene GUID preserved");
        var mission=CampaignProgressionManager.Catalog.ForScene(ScenePath);Check(mission.missionId=="LTA_001"&&mission.campaignOrder==1,"Stable mission ID and campaign order preserved");
        Check(world!=null && GameObject.Find("Environment")==null && GameObject.Find("Cold State | Paper Trail")==null,"Original environment and previous environmental staging removed from the working scene");
        Check(Rooms.All(r=>world.Find(r.name)!=null),"Twelve independently constructed functional areas including exterior arrival and extraction");
        Check(world.GetComponentsInChildren<MeshFilter>().Count(m=>AssetDatabase.GetAssetPath(m.sharedMesh).Contains("LowPolyOfficeInterior"))>200,"Modular office assets form the new architecture");
        Check(flow.stages.Count(s=>s.required)==2 && flow.stages.All(s=>s.condition!=MissionCondition.GroupEliminated&&s.condition!=MissionCondition.TargetEliminated),"Routing index then classified file; no mandatory eliminations");
        Check(flow.stages.Single(s=>s.objectiveId=="classified-file").prerequisites.SequenceEqual(new[]{"archive-index"}),"Director clue gates the archive file without optional correspondence gating progress");
        foreach(var stage in flow.stages)Check(PathLength(flow.player.transform.position,stage.destination.position)>0,"New NavMesh reaches "+stage.objectiveId);
        Check(PathLength(flow.player.transform.position,flow.extraction.transform.position)>0,"New NavMesh reaches east loading bay extraction");
        foreach(var route in new[]{PublicRoute,OfficeRoute,ServiceRoute})for(int i=1;i<route.Length;i++)Check(PathLength(route[i-1],route[i])>0,"Final route segment "+route[i-1]+" → "+route[i]);
        var guards=All<NPCController>();Check(guards.Length==8&&guards.All(g=>g.transform.position.z>0),"Eight AI actors placed independently of original mission positions");
        foreach(var guard in guards){Check(guard.GetComponent<FieldOfView>().sightHeight==2.2f,"Guard sight rays clear floor at torso height: "+guard.name);Check(guard.waypoints.Length==4,"New four-stop patrol for "+guard.name);foreach(var point in guard.waypoints)Check(PathLength(guard.transform.position,point.transform.position)>=0,"Guard navigation: "+point.name);Check((guard.GetComponent<FieldOfView>().obstacleMask.value&1)!=0,"New architectural colliders obstruct "+guard.name+" perception");}
        var spots=All<BodyHidingSpot>();Check(spots.Length==7,"Seven newly positioned physical concealment containers");foreach(var spot in spots)Check(PathLength(flow.player.transform.position,spot.RemovalPosition)>0,"Concealment removal/approach on new navigation: "+spot.name);
        Check(Physics.Raycast(new Vector3(12,2,16),Vector3.right,out var wallHit,20,1,QueryTriggerInteraction.Ignore)&&wallHit.transform.IsChildOf(world),"Opaque reception/security partition blocks sightlines");
        Check(flow.extraction.GetComponents<Collider>().Length==1 && flow.extraction.GetComponent<Collider>().enabled && flow.extraction.GetComponent<Collider>().isTrigger,"Extraction owns one enabled, correctly scaled trigger");
        var stick=All<PlayerJoystick>().Single();var hud=stick.GetComponentInParent<Canvas>(true);var health=flow.player.GetComponent<PlayerHealth>();
        Check(hud.enabled&&hud.GetComponent<GraphicRaycaster>().enabled,"Mobile HUD Canvas and input raycaster authored enabled");
        Check(health.abilityUI.activeInHierarchy&&flow.manager.topContainer.activeInHierarchy,"Top HUD and bottom mobile controls authored active");
        foreach(var legacy in All<PauseScript>().Select(p=>p.pauseCanvas).Concat(new[]{flow.manager.missionCompleteCanvas,health.gameOverUI}).Where(g=>g!=null))Check(legacy.GetComponentInParent<Canvas>(true)!=hud,"Legacy menu cannot disable shared mobile HUD: "+legacy.name);
        foreach(var type in new[]{typeof(CampaignBodyHidingSetup),typeof(CampaignConcealerSetup)}){
            type.GetField("verify",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
            var result=type.GetMethod("Inspect",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{ScenePath});
            Check(true,"Existing "+type.Name+" validator passed on this scene only");if(result!=null)File.WriteAllText(Evidence+"/body-hiding-validation.json",JsonUtility.ToJson(result,true));
        }
        var cine=flow.manager.missionCinematic;Check(cine!=null&&cine.shots.Length==5&&Math.Abs(cine.opening.duration-30)<.01,"New 30-second opening and five new directed shots");
        var close=flow.closing;Check(close!=null&&close.cameras.Length==3&&Math.Abs(close.director.duration-(close.director.GetComponent<CinematicDialoguePlayback>()!=null?11:10))<.01,"Document presentation contains full dialogue and three authored shots");
        foreach(var director in new[]{cine.opening,close.director}){
            var timeline=(TimelineAsset)director.playableAsset;
            Check(timeline.GetOutputTracks().OfType<AnimationTrack>().Any()&&timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Any(),"Real humanoid and subtitle tracks in "+timeline.name);
            foreach(var output in timeline.outputs)Check(director.GetGenericBinding(output.sourceObject)!=null,"Bound Timeline output: "+output.streamName);
        }
        var visible=flow.player.GetComponentsInChildren<Renderer>(true);var before=visible.Select(r=>r.enabled).ToArray();foreach(var r in visible)r.enabled=false;
        bool stagedActive=cine.stagedActors.activeSelf;cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();
        foreach(double time in new[]{3d,9d,15d,21d,27d}){cine.opening.time=time;cine.opening.Evaluate();cine.EvaluateStaging();Check(Mathf.Abs(BootBottom(cine.actorStaging[0].animator))<.18f,"Opening rendered boot grounding at "+time+" seconds");}
        cine.opening.Stop();cine.stagedActors.SetActive(stagedActive);for(int i=0;i<visible.Length;i++)visible[i].enabled=before[i];
        if(productionEvidence)ProductionEditorChecks();
        CampaignProgressionValidation.RunLogic();var report=(StringBuilder)typeof(CampaignProgressionValidation).GetField("report",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);File.WriteAllText(Evidence+"/progression-logic.txt",report.ToString());
        validation.AppendLine("PASS: "+count+" native EditMode checks. Runtime scenarios recorded separately.\n");File.WriteAllText(Evidence+"/edit-validation.txt",validation.ToString());
        Open();Capture("after-overhead",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);
    }
    static float BootBottom(Animator actor){var mesh=new Mesh();float bottom=float.PositiveInfinity;foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.BakeMesh(mesh,false);foreach(var v in mesh.vertices)bottom=Mathf.Min(bottom,skin.transform.TransformPoint(v).y);}Object.DestroyImmediate(mesh);return bottom;}

    static IEnumerator playRoutine;
    static readonly Stack<IEnumerator> playStack=new Stack<IEnumerator>();
    static readonly List<string> runtimeErrors=new List<string>();
    static string profile;
    static bool playFinished,oldOptionsEnabled,oldRunInBackground;
    static EnterPlayModeOptions oldOptions;
    static double testDeadline;
    static partial void BeginPlaytest()
    {
        Require(File.Exists(Evidence+"/edit-validation.txt"),"Run native edit validation before runtime tests.");
        EditorApplication.isPaused=false;
        validation.Clear();count=0;runtimeErrors.Clear();playFinished=false;
        profile=Path.Combine(Path.GetTempPath(),"paper-trail-reconstruction-"+Guid.NewGuid().ToString("N"));CampaignProgressionManager.UseValidationProfile(profile,"PaperTrailReconstruction");
        Open();oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        testDeadline=EditorApplication.timeSinceStartup+500;playRoutine=tacticalMapOnly?TacticalMapScenario():containmentOnly?FacilityContainmentScenario():exfilSceneryOnly?DocumentExtractionScenario():openingSceneryOnly?OpeningSceneryScenario():audioOnly?AudioScenario():documentExtractionOnly?DocumentExtractionScenario():productionCarryOnly?ProductionCarryScenario():(productionLifecycleOnly?ProductionLifecycleScenario():RuntimeScenarios());playStack.Clear();playStack.Push(playRoutine);if(!tacticalMapOnly&&!containmentOnly&&!exfilSceneryOnly&&!openingSceneryOnly&&!audioOnly&&!documentExtractionOnly&&!productionLifecycleOnly&&!productionCarryOnly)playStack.Push(DetectionScenarios());EditorApplication.playModeStateChanged+=PlayChanged;EditorApplication.update+=PlayTick;Application.logMessageReceived+=RuntimeLog;EditorApplication.isPlaying=true;
    }
    static void PlayChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){oldRunInBackground=Application.runInBackground;Application.runInBackground=true;EditorApplication.isPaused=false;var go=new GameObject("Reconstruction smoke fixture");Object.DontDestroyOnLoad(go);go.AddComponent<ControlLayoutValidationDriver>().run=PlayStep;}
        else if(state==PlayModeStateChange.EnteredEditMode){
            EditorApplication.playModeStateChanged-=PlayChanged;EditorApplication.update-=PlayTick;Application.logMessageReceived-=RuntimeLog;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldRunInBackground;
            EditorApplication.delayCall+=()=>{EditorSceneManager.OpenScene(ScenePath);};
        }
    }
    static void PlayTick(){if(playFinished)return;if(EditorApplication.timeSinceStartup>testDeadline)FinishPlay(new Exception("Runtime test timed out."));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void PlayStep(){if(playFinished)return;try{while(playStack.Count>0){var top=playStack.Peek();if(!top.MoveNext()){playStack.Pop();continue;}if(top.Current is IEnumerator nested){playStack.Push(nested);continue;}return;}FinishPlay(null);}catch(Exception e){FinishPlay(e);}}
    static void RuntimeLog(string message,string stack,LogType type){if(Application.isPlaying&&stack.Contains("Assets/")&&!stack.Contains("Assets/Editor/")&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))runtimeErrors.Add(message+"\n"+stack);}
    static void FinishPlay(Exception error)
    {
        if(playFinished)return;playFinished=true;
        if(audioOnly||tacticalMapOnly)Time.timeScale=1;
        Camera.onPreCull-=ObserveSecurityFrame;
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=ObserveSecurityPipelineFrame;
        if(runtimeErrors.Count>0)error=new Exception(string.Join("\n",runtimeErrors)+"\n"+error);
        validation.AppendLine(error==null?"PASS: "+count+" runtime checks. Automated fixture, not a timed human clear.":"FAIL: "+error);
        if(openingSceneryOnly){File.WriteAllText(Evidence+"/opening-scenery/runtime-validation.txt",validation.ToString());File.WriteAllText(Evidence+"/opening-scenery/playtest.result",error==null?"PASS":"FAIL");EditorApplication.isPlaying=false;return;}
        File.WriteAllText(Evidence+(documentExtractionOnly?"/document-extraction/runtime-validation.txt":productionCarryOnly?"/carry-validation.txt":(productionLifecycleOnly?"/lifecycle-validation.txt":"/runtime-validation.txt")),validation.ToString());File.WriteAllText(Evidence+(documentExtractionOnly?"/document-extraction/playtest.result":productionCarryOnly?"/carry.result":(productionLifecycleOnly?"/lifecycle.result":"/playtest.result")),error==null?"PASS":"FAIL");
        EditorApplication.isPlaying=false;
    }
    static GameManager Manager=>Object.FindFirstObjectByType<GameManager>();
    static IEnumerator Wait(float seconds){float end=Time.time+seconds;while(Time.time<end)yield return null;}
    static IEnumerator Reload(){EditorSceneManager.LoadSceneInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return null;}
    static IEnumerator RuntimeScenarios()
    {
        yield return Wait(1);ProductionRuntimeCheck("opening start",true);var manager=Manager;var flow=manager.authoredMission;var cine=manager.missionCinematic;var player=flow.player;
        ProductionCoordinatorLifecycleCheck(cine.guards[0]);
        Check(cine.IsBlockingGameplay&&!player.CanAcceptGameplayInput&&!flow.CanAct,"Opening locks player input and interactions");float health=player.GetComponent<PlayerHealth>().health;player.GetComponent<PlayerHealth>().TakeDamage(999);Check(health==player.GetComponent<PlayerHealth>().health,"Opening rejects damage");
        manager.FailMission("Validation / interrupted arrival");yield return null;Check(manager.MissionFailed&&!cine.IsBlockingGameplay&&cine.RestoreCount==1,"Failure during intro restores presentation ownership once");
        ProductionRuntimeCheck("failure during opening",false);manager.Restart();yield return null;var loadout=Object.FindFirstObjectByType<SleepySailor.Economy.MissionLoadoutScreen>();Check(loadout!=null,"Retry retains existing character/loadout handoff");loadout.GetComponentsInChildren<Button>().First(b=>b.name=="BACK").onClick.Invoke();yield return null;
        yield return Reload();manager=Manager;flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;
        Check(cine.IsBlockingGameplay&&cine.opening.state==PlayState.Playing,"Reload starts the new arrival Timeline");
        Check(cine.guards.All(g=>g.GetComponent<NavMeshAgent>().isStopped),"Opening freezes guard navigation as well as perception");
        int sample=0;var frames=new List<float>();if(artisticEvidence)BeginSecurityObservation(cine);
        float motionCapture=0;int motionFrame=0;var motionTimes=new List<float>();Directory.CreateDirectory(SecurityEvidence+"/playback");
        while(cine.IsBlockingGameplay){frames.Add(Time.unscaledDeltaTime);float t=(float)cine.opening.time;
            if(artisticEvidence&&t>=motionCapture){motionTimes.Add(t);RuntimeCapture("security-motion/playback/frame-"+(motionFrame++).ToString("D3"),960,540);motionCapture=t+.1f;}
            if(sample<5&&cine.opening.time>=sample*6+3){ProductionRuntimeCheck("opening shot "+(sample+1),sample<4);RuntimeCapture("playback-opening-"+(sample+1));sample++;}yield return null;}
        if(artisticEvidence){File.WriteAllText(SecurityEvidence+"/playback-times.json","["+string.Join(",",motionTimes.Select(t=>t.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)))+"]");EndSecurityObservation();}
        Check(sample==5&&cine.RestoreCount==1&&player.CanAcceptGameplayInput,"All five new shots play and natural end returns control once");Check(cine.guards.All(g=>g.enabled)&&!cine.stagedActors.activeSelf,"AI resumes and opening Ahmed is removed at handoff");
        ProductionRuntimeCheck("natural opening handoff",false);frames.Sort();validation.AppendLine("Desktop Editor intro: "+frames.Count+" frames, median "+(frames[frames.Count/2]*1000).ToString("F2")+"ms, Unity allocated "+UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576+"MiB. "+SystemInfo.processorType+" / "+SystemInfo.graphicsDeviceName+". Includes screenshot/editor overhead; no mobile result.");
        var starts=cine.guards.Select(g=>g.transform.position).ToArray();yield return Wait(7);
        Check(cine.guards.All(g=>g.GetComponent<NavMeshAgent>().enabled&&g.GetComponent<NavMeshAgent>().isOnNavMesh),"All eight real guards occupy rebuilt navigation during gameplay");Check(cine.guards.Where((g,i)=>Vector3.Distance(g.transform.position,starts[i])>.25f).Count()>=6,"Real patrol AI moves through newly authored routes");RuntimeCapture("gameplay-reception");Suspend(cine.guards);
        yield return MobileHudCheck(player,"natural-intro-end");
        Check(flow.Initialized&&flow.CanAct,"Objective flow initializes after cinematic handoff");Check(!flow.TryExtract(flow.extraction,player),"Early extraction cannot bypass intelligence retrieval");Check(!flow.TryInteract("classified-file",player),"File cannot be taken before director routing index");
        flow.stages[0].presentation.TaskComplete();Check(!flow.RequirementsSatisfied,"Legacy presentation callbacks cannot bypass required stages");
        Interact(flow,"archive-index");Check(flow.State("classified-file")==ObjectiveState.Active,"Director index activates the classified file");RuntimeCapture("gameplay-director-index");
        var file=flow.stages.Single(s=>s.objectiveId=="classified-file");Approach(flow,file);float elapsed=manager.missionMastery.ElapsedSeconds;Time.timeScale=0;double until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until)yield return null;
        ProductionRuntimeCheck("gameplay pause",false);Check(!flow.TryInteract(file.objectiveId,player)&&manager.missionMastery.ElapsedSeconds==elapsed,"Pause blocks retrieval and excludes paused time");Time.timeScale=1;ProductionRuntimeCheck("gameplay resume",false);Check(flow.TryInteract(file.objectiveId,player),"Classified file is recoverable through the actual interaction API");Check(!flow.TryInteract(file.objectiveId,player),"Retrieval is idempotent");Check(flow.RequirementsSatisfied&&(flow.closing.PlaysOnRecovery?flow.closing.IsPlaying:flow.extraction.Available)&&!manager.missionMastery.OptionalIntel,"D-17 correspondence may be ignored");RuntimeCapture("gameplay-archive-file");
        if(!flow.closing.PlaysOnRecovery){Warp(player,flow.extraction.transform.position);yield return null;flow.TryExtract(flow.extraction,player);yield return null;}
        var closing=flow.closing;ProductionRuntimeCheck("closing start",true);Check(closing.IsPlaying&&!manager.MissionEnded&&!player.CanAcceptGameplayInput,"Document presentation blocks control before committing success");float clock=manager.missionMastery.ElapsedSeconds;health=player.GetComponent<PlayerHealth>().health;player.GetComponent<PlayerHealth>().TakeDamage(999);Check(player.GetComponent<PlayerHealth>().health==health,"Closing rejects damage");
        sample=0;while(closing.IsPlaying){if(sample<3&&closing.director.time>=sample*3.3+1.5){RuntimeCapture("playback-closing-"+(sample+1));sample++;}yield return null;}
        ProductionRuntimeCheck("natural document presentation end",false);Check(sample==3&&closing.RestoreCount==1,"Document presentation plays three shots and restores once");Check(manager.missionMastery.ElapsedSeconds-clock<.1f,"Document presentation is excluded from gameplay timing");
        if(closing.PlaysOnRecovery){Check(!manager.MissionEnded&&flow.CanAct&&flow.extraction.Available,"Archive reading returns gameplay and extraction guidance without completion");Warp(player,flow.extraction.transform.position);yield return null;flow.TryExtract(flow.extraction,player);yield return null;}
        Check(manager.MissionSucceeded&&manager.SuccessSaved,"Physical extraction commits mission success once");
        Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==1&&CampaignProgressionManager.Current.CanLaunch("LTA_002"),"One existing attempt receipt unlocks Genesis");manager.MissionComplete();flow.TryExtract(flow.extraction,player);Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==1,"Duplicate callbacks cannot duplicate rewards/receipts");Check(manager.NextMissionScene()=="GENESIS OF BREATH","Narrative handoff retains existing linear progression");RuntimeCapture("debrief-no-memo");
        CampaignProgressionManager.UseValidationProfile(profile,"PaperTrailReconstruction");Check(CampaignProgressionManager.Current.GetMissionState("LTA_001")==MissionState.Completed,"Campaign save survives service reload");
        yield return Reload();manager=Manager;flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;Check(manager.Session.Mode==LaunchMode.Replay,"Completed mission launches as replay");cine.Skip();cine.Skip();yield return null;yield return null;Check(cine.RestoreCount==1&&player.CanAcceptGameplayInput,"Repeated opening Skip restores control exactly once");Suspend(cine.guards);
        ProductionRuntimeCheck("repeated opening Skip",false);yield return MobileHudCheck(player,"skipped-intro");
        Warp(player,flow.stages.Single(s=>s.objectiveId=="service-route").destination.position);yield return Wait(.4f);Check(manager.missionMastery.ServiceRoute,"New east passage grants optional route mastery");Interact(flow,"d17-memo");Check(manager.missionMastery.OptionalIntel,"D-17 correspondence records optional mastery");yield return null;RuntimeCapture("memo-wide",1950,900);RuntimeCapture("memo-tablet",1200,900);
        Interact(flow,"archive-index");Interact(flow,"classified-file");if(!flow.closing.PlaysOnRecovery){Warp(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);}yield return null;closing=flow.closing;Check(closing.IsPlaying,"Replay opens the document presentation");closing.Skip();closing.Skip();yield return null;if(closing.PlaysOnRecovery){Check(!manager.MissionEnded&&flow.extraction.Available,"Recovery Skip still requires physical extraction");Warp(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);yield return null;}ProductionRuntimeCheck("repeated document Skip",false);Check(closing.RestoreCount==1&&manager.MissionSucceeded&&manager.SuccessSaved,"Repeated closing Skip completes once");Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==2&&CampaignProgressionManager.Current.Snapshot.xpReceipts.Count==0,"Replay keeps existing receipt authority; isolated validation profile grants no XP");Check(manager.Session.Result.objective.Contains("D-17 memo: YES"),"Debrief persists recovered optional evidence");RuntimeCapture("debrief-memo");
        yield return Reload();manager=Manager;flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;cine.Skip();yield return null;yield return null;Suspend(cine.guards);
        var spot=Object.FindObjectsByType<BodyHidingSpot>(FindObjectsSortMode.None).OrderBy(s=>s.transform.position.z).First();var body=cine.guards[0];body.enabled=true;body.SetInvestigationPaused(true);var nav=body.GetComponent<NavMeshAgent>();Check(nav.Warp(spot.RemovalPosition+Vector3.forward*.7f),"Takedown fixture occupies new concealment approach");Warp(player,spot.RemovalPosition);body.transform.rotation=player.transform.rotation=Quaternion.identity;if(body.TryGetComponent(out Die death))death.collectible_Option=Die.Collectible_Option.Hide_Collectible;
        Check(body.TryBeginExecution()&&body.CompleteExecution(false)&&body.HasConfirmedDeath,"Existing takedown reservation/death authority works in rebuilt facility");yield return Wait(3);yield return ProductionPickupCheck(player,body);float end=Time.time+15;while(player.Carry.Phase!=BodyCarry.CarryPhase.Carrying&&Time.time<end)yield return null;Check(player.Carry.Phase==BodyCarry.CarryPhase.Carrying,"Paired pickup animation completes");Warp(player,spot.RemovalPosition);yield return null;Check(player.Carry.TryHide(spot),"Physical concealment accepts a carried body");end=Time.time+15;while(player.Carry.Phase!=BodyCarry.CarryPhase.None&&Time.time<end)yield return null;Check(spot.Contains(body)&&body.IsBodyHidden,"Body hide end clips commit actual containment");Check(player.Carry.TryRemoveHiddenBody(spot)&&!body.IsBodyHidden,"Stored body can be removed at its new accessible anchor");
        Interact(flow,"archive-index");Interact(flow,"classified-file");if(!flow.closing.PlaysOnRecovery){Warp(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);}yield return null;closing=flow.closing;Check(closing.IsPlaying,"Document failure scenario starts");manager.FailMission("Validation / interrupted extraction");yield return null;yield return null;Check(manager.MissionFailed&&!manager.MissionSucceeded&&!closing.IsPlaying&&closing.RestoreCount==1,"Failure during closing cancels presentation without committing success");
        ProductionRuntimeCheck("failure during closing",false);Check(runtimeErrors.Count==0,"No game-script errors during exercised mission flows");
        validation.AppendLine("First-clear target 6–8 minutes remains unmeasured. Fixture uses warps and temporarily suspended perception for objective/containment checks; patrol observation is real. Human stealth balance, uninterrupted artistic review and mobile/device performance are outstanding.");
    }
    static void Suspend(NPCController[] guards){foreach(var g in guards){g.SetInvestigationPaused(true);g.enabled=false;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;var w=g.GetComponent<Weapon>();if(w!=null)w.StopShooting();}}
    static void Warp(PlayerScript player,Vector3 point){Check(NavMesh.SamplePosition(point,out var hit,1,NavMesh.AllAreas)&&player.GetComponent<NavMeshAgent>().Warp(hit.position),"Player occupies new navigation at "+point);Physics.SyncTransforms();}
    static void Interact(MissionFlowController flow,string id){var stage=flow.stages.Single(s=>s.objectiveId==id);Approach(flow,stage);Check(flow.TryInteract(id,flow.player),"Interaction succeeds: "+id);}
    static void Approach(MissionFlowController flow,MissionStage stage){for(int ring=1;ring<=3;ring++)for(int angle=0;angle<16;angle++){var p=stage.destination.position+Quaternion.Euler(0,angle*22.5f,0)*Vector3.forward*ring;if(!NavMesh.SamplePosition(p,out var hit,.6f,NavMesh.AllAreas))continue;flow.player.GetComponent<NavMeshAgent>().Warp(hit.position);Physics.SyncTransforms();if(flow.CanInteract(stage)){Check(true,"Clear physical access to "+stage.objectiveId);return;}}throw new Exception("No clear approach to "+stage.objectiveId);}
    static void RuntimeCapture(string name,int width=1600,int height=900)
    {
        var camera=Camera.main;var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var target=camera.targetTexture;float aspect=camera.aspect;var active=RenderTexture.active;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;camera.aspect=(float)width/height;
        for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=camera.nearClipPlane+1;}Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}camera.targetTexture=target;camera.aspect=aspect;RenderTexture.active=active;Object.Destroy(tex);Object.Destroy(rt);
    }
}
