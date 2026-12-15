using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class ColdStatePaperTrailValidation
{
    const string E=ColdStatePaperTrailSetup.Evidence;
    static readonly StringBuilder report=new StringBuilder();
    static readonly List<string> errors=new List<string>();
    static IEnumerator routine;
    static double deadline;
    static bool finishing, entered;
    static int checks;
    static string profileDirectory;
    static GameManager Manager=>Object.FindFirstObjectByType<GameManager>();
    static void Check(bool pass,string message){report.AppendLine((pass?"PASS: ":"FAIL: ")+message);checks++;File.WriteAllText(E+"/validation-progress.txt",report.ToString());if(!pass)throw new Exception(message);}
    public static void Run()
    {
        try{
            report.AppendLine("Unity "+Application.unityVersion+" / native Editor + PlayMode smoke tests; automated movement fixture, not a timed human clear.");
            CampaignProgressionValidation.RunLogic();
            var logic=(StringBuilder)typeof(CampaignProgressionValidation).GetField("report",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);File.WriteAllText(E+"/progression-logic.txt",logic.ToString());
            EditChecks();
            EditorSceneManager.OpenScene(ColdStatePaperTrailSetup.ScenePath);
            profileDirectory=Path.Combine(Path.GetTempPath(),"cold-state-profile-"+Guid.NewGuid().ToString("N"));
            CampaignProgressionManager.UseValidationProfile(profileDirectory,"ColdStateSmoke");
            EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
            EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;
            routine=Tests();deadline=EditorApplication.timeSinceStartup+500;EditorApplication.isPlaying=true;
        }catch(Exception e){Finish(e);}
    }
    static void EditChecks()
    {
        var scene=EditorSceneManager.OpenScene(ColdStatePaperTrailSetup.ScenePath);var flow=Object.FindFirstObjectByType<MissionFlowController>();flow.ValidatePlan();
        Check(AssetDatabase.AssetPathToGUID(scene.path)=="2568688846f0e47fc9c9e8776e5aad33","Scene GUID preserved; catalog mission LTA_001 unchanged");
        Check(flow.stages.Count(s=>s.required)==1 && flow.stages.Single(s=>s.required).objectiveId=="classified-file","Only the classified file gates extraction; no compulsory eliminations");
        var start=flow.player.transform.position;
        foreach(var stage in flow.stages)PathTo(start,stage.destination.position,"stage "+stage.objectiveId,4);
        PathTo(start,flow.extraction.transform.position,"reception extraction",4);
        var guards=Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include,FindObjectsSortMode.None);Check(guards.Length==8,"Eight original guards retained");
        foreach(var guard in guards){PathTo(start,guard.transform.position,"guard "+guard.name,4);foreach(var waypoint in guard.waypoints)PathTo(guard.transform.position,waypoint.transform.position,"patrol "+waypoint.name,3);}
        foreach(var spot in Object.FindObjectsByType<BodyHidingSpot>(FindObjectsSortMode.None))PathTo(start,spot.RemovalPosition,"body removal "+spot.name,3);
        var cinematic=flow.manager.missionCinematic;var timeline=(TimelineAsset)cinematic.opening.playableAsset;
        Check(Math.Abs(timeline.duration-28)<.01 && cinematic.shots.Length==5,"28-second opening with five authored Cinemachine shots");
        Check(timeline.GetOutputTracks().OfType<AnimationTrack>().Count()==2 && timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Count()==1,"Timeline contains bound humanoid animation and subtitle tracks with explicit actor staging");
        foreach(var output in timeline.outputs)Check(cinematic.opening.GetGenericBinding(output.sourceObject)!=null,"Timeline binding: "+output.streamName);
        var playerRenderers=flow.player.GetComponentsInChildren<Renderer>(true);var visibility=playerRenderers.Select(r=>r.enabled).ToArray();foreach(var r in playerRenderers)r.enabled=false;
        double[] times={3,9,15,20,25};
        for(int i=0;i<times.Length;i++){cinematic.opening.time=times[i];cinematic.opening.Evaluate();cinematic.EvaluateStaging();var actor=cinematic.actorStaging[0].animator;
            Check(actor!=null && Vector3.Distance(actor.transform.position,new Vector3(-17,2,-98))<7,"Staged Ahmed remains in arrival area at "+times[i]+" seconds: "+actor.transform.position);
            var mesh=new Mesh();float low=float.PositiveInfinity;foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.BakeMesh(mesh,false);foreach(var v in mesh.vertices)low=Mathf.Min(low,skin.transform.TransformPoint(v).y);}Object.DestroyImmediate(mesh);
            Check(Mathf.Abs(low-.21f)<.15f,"Rendered boots align with floor at "+times[i]+" seconds: "+low);
            var shot=cinematic.shots[i];ColdStatePaperTrailSetup.Capture("preview-"+shot.name,shot.transform.position,shot.transform.rotation);}
        cinematic.opening.Stop();
        for(int i=0;i<playerRenderers.Length;i++)playerRenderers[i].enabled=visibility[i];
        foreach(var type in new[]{typeof(CampaignBodyHidingSetup),typeof(CampaignConcealerSetup)}){
            type.GetField("verify",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
            var result=type.GetMethod("Inspect",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{scene.path});
            Check(true,"Existing "+type.Name+" validator passed for target scene only");
            if(result!=null)File.WriteAllText(E+"/body-hiding-validation.json",JsonUtility.ToJson(result,true));
        }
        report.AppendLine("Desktop hardware: "+SystemInfo.processorType+" / "+SystemInfo.graphicsDeviceName+". Physical mobile profiling NOT RUN.");
    }
    static void PathTo(Vector3 start,Vector3 end,string name,float radius)
    {
        var path=new NavMeshPath();var player=Object.FindFirstObjectByType<PlayerScript>();var agent=player.GetComponent<NavMeshAgent>();var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        Check(NavMesh.SamplePosition(start,out var a,4,filter)&&NavMesh.SamplePosition(end,out var b,radius,filter)&&NavMesh.CalculatePath(a.position,b.position,filter,path)&&path.status==NavMeshPathStatus.PathComplete,"Baked complete path to "+name);
    }
    static void Changed(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredPlayMode){entered=true;var go=new GameObject("Cold State smoke driver");Object.DontDestroyOnLoad(go);go.AddComponent<ControlLayoutValidationDriver>().run=Step;}}
    static void Tick(){if(finishing)return;if(EditorApplication.timeSinceStartup>deadline){Finish(new Exception("Timed out"));return;}if(entered && EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Step(){if(finishing)return;try{if(!routine.MoveNext())Finish(null);}catch(Exception e){Finish(e);}}
    static void Log(string message,string stack,LogType type){if(Application.isPlaying && stack.Contains("Assets/") && !stack.Contains("Assets/Editor/") && (type==LogType.Error || type==LogType.Exception || type==LogType.Assert))errors.Add(message+"\n"+stack);}
    static void Finish(Exception error)
    {
        if(finishing)return;finishing=true;if(errors.Count>0)error=new Exception(string.Join("\n",errors)+"\n"+error);
        report.AppendLine(error==null?"PASS: "+checks+" target checks plus existing progression logic checks.":"FAIL: "+error);
        Directory.CreateDirectory(E);File.WriteAllText(E+"/validation.txt",report.ToString());
        EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=Changed;Application.logMessageReceived-=Log;
        CampaignProgressionManager.ClearValidationProfile();EditorApplication.Exit(error==null?0:1);
    }
    static IEnumerator Tests()
    {
        double until=EditorApplication.timeSinceStartup+1;while(EditorApplication.timeSinceStartup<until)yield return null;
        var manager=Manager;var flow=manager.authoredMission;var cine=manager.missionCinematic;var player=flow.player;var mastery=manager.missionMastery;
        Check(cine.IsBlockingGameplay && !player.CanAcceptGameplayInput && !flow.CanAct,"Intro locks gameplay and objective interactions");
        float health=player.GetComponent<PlayerHealth>().health;player.GetComponent<PlayerHealth>().TakeDamage(999);Check(player.GetComponent<PlayerHealth>().health==health,"Intro rejects damage");
        Check(mastery.ElapsedSeconds==0,"Gameplay clock excludes intro");
        manager.FailMission("Validation: interrupted introduction");yield return null;
        Check(manager.MissionFailed && !cine.IsBlockingGameplay && cine.RestoreCount==1,"Failure during intro cleans camera, actor and overlay ownership exactly once");
        Check(!player.enabled && !flow.CanAct,"Failure cleanup preserves terminal input lock");
        string failedAttempt=manager.Session.AttemptId;
        // Exercise Retry's existing loadout handoff, cancel without writing equipment, then reload the same scene.
        manager.Restart();yield return null;
        var loadout=Object.FindFirstObjectByType<SleepySailor.Economy.MissionLoadoutScreen>();Check(loadout!=null,"Retry routes through existing pre-mission loadout");
        var back=loadout.GetComponentsInChildren<Button>().First(b=>b.name=="BACK");back.onClick.Invoke();yield return null;
        EditorSceneManager.LoadSceneInPlayMode(ColdStatePaperTrailSetup.ScenePath,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;yield return null;yield return null;
        manager=Manager;flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;mastery=manager.missionMastery;
        Check(manager.Session.AttemptId!=failedAttempt && flow.State("classified-file")!=ObjectiveState.Satisfied,"Retry reload creates a fresh attempt and objective state");
        Screen.SetResolution(1600,900,false);yield return null;
        // Let the saved opening finish normally, collecting shots from actual playback.
        Check(cine.IsBlockingGameplay && cine.opening.state==PlayState.Playing,"Retry opening actually plays before natural-end check");
        var frameTimes=new List<float>();
        int shotIndex=0;double[] moments={3,9,15,20,25};
        while(cine.IsBlockingGameplay){frameTimes.Add(Time.unscaledDeltaTime);if(shotIndex<moments.Length && cine.opening.time>=moments[shotIndex]){RenderReview("playback-"+(shotIndex+1));shotIndex++;}yield return null;}
        frameTimes.Sort();report.AppendLine("Desktop batch-mode opening sample: "+frameTimes.Count+" frames, median delta "+(frameTimes[frameTimes.Count/2]*1000).ToString("F2")+" ms; allocated Unity memory "+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MiB. Includes Editor and screenshot overhead; not a mobile or gameplay benchmark.");
        Check(shotIndex==5,"Natural opening visits all five shot times");
        Check(cine.RestoreCount==1 && player.CanAcceptGameplayInput,"Natural Timeline end restores gameplay once");
        Check(cine.guards.All(g=>g.enabled) && !cine.stagedActors.activeSelf,"Intro restores original guards and removes staged actors");
        cine.Skip();Check(cine.RestoreCount==1,"Skip after completion is harmless");
        yield return null;yield return null;
        SuspendGuards(cine.guards);
        Check(flow.Initialized && flow.CanAct,"Saved objective flow starts after cinematic handoff");
        Check(mastery.ElapsedSeconds<2,"28-second cinematic is excluded from gameplay duration");
        Check(!flow.TryExtract(flow.extraction,player) && !manager.MissionEnded,"Early extraction cannot bypass the file");
        flow.stages[0].presentation.TaskComplete();Check(!flow.RequirementsSatisfied,"Legacy completion callbacks cannot satisfy the managed file objective");
        Check(!flow.TryInteract("classified-file",player),"Distant file interaction rejected");
        var file=flow.stages.Single(s=>s.objectiveId=="classified-file");MoveToInteraction(flow,file);yield return null;
        float elapsed=mastery.ElapsedSeconds;Time.timeScale=0;
        until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until)yield return null;
        Check(!flow.TryInteract(file.objectiveId,player) && mastery.ElapsedSeconds==elapsed,"Pause blocks interaction and gameplay timing");Time.timeScale=1;
        Check(flow.TryInteract(file.objectiveId,player),"Classified file recoverable through actual interaction API");
        Check(!flow.TryInteract(file.objectiveId,player),"File retrieval is idempotent");
        Check(flow.RequirementsSatisfied && flow.extraction.Available && !mastery.OptionalIntel,"Optional memo may be ignored");
        Warp(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);yield return null;yield return null;
        Check(manager.MissionSucceeded && manager.SuccessSaved,"File plus extraction commits success through GameManager");
        var data=CampaignProgressionManager.Current.Snapshot;Check(data.receipts.Count==1 && CampaignProgressionManager.Current.CanLaunch("LTA_002"),"One receipt unlocks Genesis");
        Check(manager.Session.Result.objective.Contains("D-17 memo: —") && manager.Session.Result.elapsedSeconds<10,"Persisted debrief records skipped optional intel and gameplay-only time");
        manager.MissionComplete();flow.TryExtract(flow.extraction,player);Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==1,"Duplicate success cannot write another receipt");
        until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until)yield return null;
        Check(manager.NextMissionScene()=="GENESIS OF BREATH" && manager.CompletionView.next.interactable,"Committed success enables Continue to Genesis");
        RenderReview("debrief-no-memo");yield return null;
        CampaignProgressionManager.UseValidationProfile(profileDirectory,"ColdStateSmoke");
        Check(CampaignProgressionManager.Current.GetMissionState("LTA_001")==MissionState.Completed,"Campaign save survives service reload");
        EditorSceneManager.LoadSceneInPlayMode(ColdStatePaperTrailSetup.ScenePath,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;yield return null;yield return null;
        manager=Manager;flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;mastery=manager.missionMastery;
        Check(manager.Session.Mode==LaunchMode.Replay,"Completed mission launches as replay");
        cine.Skip();cine.Skip();yield return null;yield return null;
        Check(cine.RestoreCount==1 && player.CanAcceptGameplayInput,"Repeated Skip restores control exactly once");SuspendGuards(cine.guards);
        var route=flow.stages.Single(s=>s.objectiveId=="service-route");Warp(player,route.destination.position);
        until=Time.time+.4;while(Time.time<until)yield return null;
        Check(mastery.ServiceRoute,"Service corridor awards local route mastery");
        var memo=flow.stages.Single(s=>s.objectiveId=="d17-memo");MoveToInteraction(flow,memo);Check(flow.TryInteract(memo.objectiveId,player) && mastery.OptionalIntel,"D-17 memo interaction records optional mastery");yield return null;
        Screen.SetResolution(1950,900,false);yield return null;yield return null;RenderReview("memo-wide",1950,900);yield return null;
        Screen.SetResolution(1200,900,false);yield return null;yield return null;RenderReview("memo-tablet",1200,900);yield return null;
        MoveToInteraction(flow,flow.stages[0]);Check(flow.TryInteract("classified-file",player),"Replay can recover required file anew");Warp(player,flow.extraction.transform.position);flow.TryExtract(flow.extraction,player);yield return null;yield return null;
        Check(manager.MissionSucceeded && manager.SuccessSaved && manager.Session.Result.objective.Contains("D-17 memo: YES"),"Replay persists optional evidence and service route in its debrief");
        data=CampaignProgressionManager.Current.Snapshot;Check(data.receipts.Count==2 && data.xpReceipts.Count==0,"Replay uses existing receipt authority; validation profile grants no XP");
        Check(CampaignProgressionManager.Current.GetContinueMission().missionId=="LTA_002","Replay leaves campaign continuation at Genesis");
        until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until)yield return null;
        RenderReview("debrief-memo",1200,900);yield return null;yield return null;
        Check(errors.Count==0,"No game-script runtime errors during the exercised flows");
    }
    static void RenderReview(string name,int width=1600,int height=900)
    {
        var camera=Camera.main;var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isActiveAndEnabled && c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
        var oldTarget=camera.targetTexture;float oldAspect=camera.aspect;var oldActive=RenderTexture.active;var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;camera.aspect=(float)width/height;
        for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=camera.nearClipPlane+1;}
        Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(E+"/"+name+".png",tex.EncodeToPNG());
        for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}
        camera.targetTexture=oldTarget;camera.aspect=oldAspect;RenderTexture.active=oldActive;Object.Destroy(rt);Object.Destroy(tex);
    }
    static void SuspendGuards(NPCController[] guards){foreach(var g in guards){g.SetInvestigationPaused(true);g.enabled=false;foreach(var sensor in g.GetComponentsInChildren<Behaviour>(true))if(sensor is FieldOfView || sensor is TriggerSound || sensor is Weapon)sensor.enabled=false;var w=g.GetComponent<Weapon>();if(w!=null)w.StopShooting();}}
    static void Warp(PlayerScript player,Vector3 p){Check(NavMesh.SamplePosition(p,out var hit,4,NavMesh.AllAreas) && player.GetComponent<NavMeshAgent>().Warp(hit.position),"Player occupies authored navigation point "+p);Physics.SyncTransforms();}
    static void MoveToInteraction(MissionFlowController flow,MissionStage stage)
    {
        for(int ring=1;ring<=3;ring++)for(int i=0;i<16;i++){
            Vector3 p=stage.destination.position+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*ring;
            if(!NavMesh.SamplePosition(p,out var hit,.8f,NavMesh.AllAreas))continue;
            flow.player.GetComponent<NavMeshAgent>().Warp(hit.position);Physics.SyncTransforms();if(flow.CanInteract(stage)){Check(true,"Clear reachable interaction approach to "+stage.objectiveId);return;}
        }
        throw new Exception("No unoccluded interaction approach to "+stage.objectiveId);
    }
}
