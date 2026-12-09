using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using LtAhmed.Progression;
using SixPathStudios.ControlsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Actual saved scene components and physics/navmesh. Controlled callbacks, not a manual playthrough.
public static class MissionDesignValidation
{
    static readonly List<string> results = new List<string>();
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static string missionId;
    static double deadline;
    static bool finishing;
    static bool enteredPlay;
    static Queue<string> remaining;
    static int failedRuns;
    static readonly List<string> runtimeErrors=new List<string>();
    public static void RunPaperBatch() => Begin("LTA_001");
    public static void RunVoiceboxBatch() => Begin("LTA_007");
    public static void RunKeyboardBatch() => Begin("LTA_011");
    public static void RunKeyboardAndCaptureBatch() { MissionDesignSetup.ValidateInstallerIdempotence(); MissionDesignAudit.CapturePilots(); Begin("LTA_011"); }
    public static void RunAllPilotsBatch()
    {
        MissionDesignSetup.FinalizePilotBindings();
        MissionDesignSetup.ValidateInstallerIdempotence();MissionDesignAudit.CapturePilots();
        remaining=new Queue<string>(new[]{"LTA_007","LTA_011"});failedRuns=0;Begin("LTA_001");
    }
    static void Begin(string id)
    {
        missionId=id; results.Clear(); runtimeErrors.Clear(); routines.Clear(); finishing=false;enteredPlay=false;
        string directory=Path.Combine(Path.GetTempPath(),"ltahmed-design-"+Guid.NewGuid().ToString("N"));
        CampaignProgressionManager.UseValidationProfile(directory,"MissionDesign");
        var mission=CampaignProgressionManager.Catalog.Find(id);
        if(mission.availableInRelease) {
            // Editor CanStreamedLevelBeLoaded is not a reliable prerequisite seeding predicate.
            var seed=new CampaignProgression(CampaignProgressionManager.Catalog,new CampaignSaveStore(directory,"validation:MissionDesign"),"validation:MissionDesign",m=>m.availableInRelease);
            foreach(var prerequisite in seed.PlayableMissions) {
                if(prerequisite.missionId==(remaining!=null?"LTA_007":id))break;
                var attempt=seed.BeginAttempt(prerequisite.missionId);
                if(seed.TryCommitSuccess(attempt,new MissionResult{attemptId=attempt.AttemptId,missionId=attempt.MissionId,objective="Controlled fixture prerequisite"})!=CommitResult.Committed)
                    throw new Exception("Unable to seed isolated prerequisites.");
            }
        }
        EditorSceneManager.OpenScene(mission.scenePath);
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        PlayModeWindow.SetCustomRenderingResolution(1280,720,"Mission design validation");
        EditorApplication.playModeStateChanged+=Changed;
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=RuntimeLog;
        // Full-project shader/asset bootstrap is separate from the bounded gameplay checks.
        deadline=EditorApplication.timeSinceStartup+900;
        routines.Push(Tests());EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        enteredPlay=true;deadline=EditorApplication.timeSinceStartup+300;
        Application.runInBackground=true;
        var host=new GameObject("Mission design validation driver");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<ControlLayoutValidationDriver>().run=Step;
    }
    static void Tick()
    {
        if(finishing)return;
        if(EditorApplication.timeSinceStartup>deadline){Finish(new Exception(enteredPlay?"Native scene check timed out":"Native Play mode bootstrap timed out before any gameplay check"));return;}
        if(enteredPlay&&EditorApplication.isPlaying){
            foreach(var guard in Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None)){guard.SetInvestigationPaused(true);guard.enabled=false;var sight=guard.GetComponent<FieldOfView>();if(sight!=null)sight.enabled=false;}
            EditorApplication.QueuePlayerLoopUpdate();EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();}
    }
    static void Step()
    {
        try {
            while(routines.Count>0){var current=routines.Peek();if(!current.MoveNext()){routines.Pop();continue;}
                if(current.Current is IEnumerator child){routines.Push(child);continue;}return;}
            Finish(null);
        }catch(Exception e){Finish(e);}
    }
    static void Check(bool condition,string label)
    {
        results.Add((condition?"PASS: ":"FAIL: ")+label);
        if(!condition)throw new Exception(label);
    }
    static IEnumerator Wait(float seconds){double until=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<until)yield return null;}
    static void Finish(Exception failure)
    {
        if(finishing)return;finishing=true;
        Application.logMessageReceived-=RuntimeLog;
        if(runtimeErrors.Count>0)failure=new Exception(string.Join("\n",runtimeErrors)+(failure!=null?"\n"+failure:""));
        EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=Changed;
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/mission-design-"+missionId+".txt","UTC "+DateTime.UtcNow.ToString("O")+" | Unity "+Application.unityVersion+"\n"+string.Join("\n",results)+"\n"+(failure==null?"PASS: "+results.Count+" native controlled scene checks":"FAIL: "+failure)+"\nManual playthrough/device tests NOT RUN.\n");
        if(failure!=null)failedRuns++;
        if(remaining!=null&&remaining.Count>0) {
            missionId=remaining.Dequeue();results.Clear();runtimeErrors.Clear();routines.Clear();
            routines.Push(LoadNext());finishing=false;deadline=EditorApplication.timeSinceStartup+300;
            EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;
            Application.logMessageReceived+=RuntimeLog;
            return;
        }
        CampaignProgressionManager.ClearValidationProfile();
        EditorApplication.Exit(failedRuns==0&&failure==null?0:1);
    }
    static void RuntimeLog(string message,string stack,LogType type)
    {
        if(!finishing&&Application.isPlaying&&(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)&&stack.Contains("Assets/")&&!stack.Contains("Assets/Editor/"))
            runtimeErrors.Add("Runtime error: "+message+"\n"+stack);
    }
    static IEnumerator LoadNext()
    {
        var definition=CampaignProgressionManager.Catalog.Find(missionId);
        EditorSceneManager.LoadSceneInPlayMode(definition.scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;yield return Tests();
    }
    static void Activate(Transform t){for(;t!=null;t=t.parent)t.gameObject.SetActive(true);}
    static void Prepare(GameManager manager,PlayerScript player)
    {
        foreach(var director in Object.FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include,FindObjectsSortMode.None))director.Stop();
        foreach(var trigger in Object.FindObjectsByType<CameraTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None)){trigger.StopAllCoroutines();trigger.enabled=false;}
        // Complete the actual authored introduction instead of making invisible packages interactable.
        // The disabled campus remains read-only: its full legacy intro is a separate regression gate.
        if(missionId!="LTA_011")foreach(var dialogue in Object.FindObjectsByType<DialogueManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))dialogue.dialogueOnEnd?.Invoke();
        foreach(var tutorial in Object.FindObjectsByType<TutorialManager>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
            if(!tutorial.gameObject.activeInHierarchy||tutorial.tutorialCanvas==null||!tutorial.tutorialCanvas.activeInHierarchy)continue;
            int guard=0;
            while(!tutorial.isTutorialEnded&&guard++<8)tutorial.Next();
            Check(tutorial.isTutorialEnded&&!tutorial.tutorialCanvas.activeInHierarchy,"MD-25 original tutorial Next flow finishes before gameplay UI checks");
        }
        foreach(var guard in Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None)){
            guard.SetInvestigationPaused(true);guard.enabled=false;
            var sight=guard.GetComponent<FieldOfView>();if(sight!=null)sight.enabled=false;
            var weapon=guard.GetComponent<Weapon>();if(weapon!=null)weapon.StopShooting();
        }
        Activate(player.transform);Activate(manager.transform);manager.enabled=true;player.enabled=true;player.SetCombatPaused(false);
        player.GetComponent<PlayerHealth>().enabled=true;
        foreach(var stick in Object.FindObjectsByType<PlayerJoystick>(FindObjectsInactive.Include,FindObjectsSortMode.None))Activate(stick.transform);
        var agent=player.GetComponent<NavMeshAgent>();agent.enabled=true;
        Check(NavMesh.SamplePosition(player.transform.position,out var spawn,4,NavMesh.AllAreas)&&agent.Warp(spawn.position),"MD-02 player starts on baked navigation");
    }
    static void Warp(PlayerScript player,Vector3 goal)
    {
        Check(NavMesh.SamplePosition(goal,out var hit,4,NavMesh.AllAreas)&&player.GetComponent<NavMeshAgent>().Warp(hit.position),"Native player can occupy authored destination "+goal);
        Physics.SyncTransforms();
    }
    static void Kill(NPCController actor)
    {
        Activate(actor.transform);actor.enabled=true;
        Check(actor.TryBeginExecution()&&actor.CompleteExecution(false)&&actor.HasConfirmedDeath,"Confirmed unique actor death: "+actor.name);
        Check(!actor.CompleteExecution(false),"Duplicate execution callback is rejected");
        Object.FindFirstObjectByType<ScoreSystem>()?.AddScore(1);
    }
    static IEnumerator ValidatePrompt(MissionInteractionPrompt prompt)
    {
        var presentation=prompt.flow.stages.First(s=>s.required).presentation.presentation;
        presentation.SetReducedMotion(true);yield return Wait(.25f);
        var body=(TMPro.TMP_Text)new SerializedObject(presentation).FindProperty("body").objectReferenceValue;
        Directory.CreateDirectory("Docs/MissionDesignCaptures");
        ScreenCapture.CaptureScreenshot("Docs/MissionDesignCaptures/"+missionId+"-interaction-hud.png");yield return Wait(.3f);
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1560,720),new Vector2Int(960,720)}) {
            PlayModeWindow.SetCustomRenderingResolution((uint)size.x,(uint)size.y,"Mission interaction layout");yield return Wait(.3f);
            var bounds=HudControlLayout.ScreenBounds((RectTransform)prompt.PromptButton.transform);
            var safe=Screen.safeArea;
            body.ForceMeshUpdate();Check(!body.isTextOverflowing,"MD-25 full mission briefing fits the existing panel at "+Screen.width+"x"+Screen.height);
            Check(bounds.xMin>=safe.xMin-1&&bounds.xMax<=safe.xMax+1&&bounds.yMin>=safe.yMin-1&&bounds.yMax<=safe.yMax+1,
                "MD-25 action stays inside editor safe area at "+Screen.width+"x"+Screen.height);
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=bounds.center},hits);
            Check(hits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==prompt.PromptButton.gameObject,
                "MD-25 action receives the foremost HUD raycast; hits="+string.Join(",",hits.Take(4).Select(h=>h.gameObject.name+"/"+(h.gameObject.transform.parent!=null?h.gameObject.transform.parent.name:"root"))));
        }
        PlayModeWindow.SetCustomRenderingResolution(1280,720,"Mission design validation");yield return Wait(.2f);
        Directory.CreateDirectory("Docs/MissionDesignCaptures");
        ScreenCapture.CaptureScreenshot("Docs/MissionDesignCaptures/"+missionId+"-interaction-hud.png");
        yield return Wait(.3f);
    }
    static IEnumerator Tests()
    {
        yield return Wait(.5f);
        var manager=Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        var player=Object.FindFirstObjectByType<PlayerScript>(FindObjectsInactive.Include);
        Prepare(manager,player);yield return Wait(.5f);
        Check(manager.Session!=null&&!manager.MissionEnded,"MD-02 fresh attempt has no terminal result");
        int before=CampaignProgressionManager.Current.Snapshot.receipts.Count;
        if(missionId=="LTA_011") {
            var office=Object.FindFirstObjectByType<OfficeMissionFlow>();
            Check(office!=null&&office.guards.Length==7,"MD-27 saved campus retains its seven required guards");
            office.EnableExtraction();office.CompleteExtraction();Check(!office.Completed&&!office.ExtractionReady,"MD-07/08 early campus extraction blocked");
            Warp(player,office.extractionPoint.position+Vector3.forward*6);
            Check(Vector3.Distance(player.transform.position,office.extractionPoint.position)>office.extractionRadius,"Campus fixture leaves the entry/extraction area before remote controlled deaths");
            foreach(var actor in office.guards){Kill(actor);yield return null;}
            yield return Wait(.3f);Check(office.ExtractionReady,"MD-07 confirmed clearance opens helipad extraction");
            Warp(player,office.extractionPoint.position);yield return Wait(.3f);office.CompleteExtraction();
            Check(manager.MissionSucceeded&&office.Completed,"MD-09 existing campus success path works");
            Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==before,"Disabled benchmark remains non-persistent validation");
            yield break;
        }
        var flow=manager.authoredMission;Check(flow!=null,"Saved scene binds actual authored mission flow");
        yield return Wait(.3f);Check(flow.Initialized&&flow.CanAct,"MD-02 flow activates after gameplay/attempt initialization");
        var start=player.transform.position;
        foreach(var stage in flow.stages.Where(s=>s.destination!=null)) {
            var path=new NavMeshPath();
            Check(NavMesh.SamplePosition(stage.destination.position,out var target,4,NavMesh.AllAreas)&&
                NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,
                "MD-23 baked route reaches stage "+stage.objectiveId);
        }
        Check(!flow.TryExtract(flow.extraction,player),"MD-08 early extraction cannot grant progress");
        manager.requiredObjectives.FirstOrDefault()?.TaskComplete();Check(!flow.RequirementsSatisfied,"MD-03 legacy callback cannot bypass authored conditions");
        if(missionId=="LTA_001") {
            Check(flow.stages.Single(s=>!s.required).condition==MissionCondition.Interact,"Optional retrieval adapter is authored in Paper Trail");
            foreach(var actor in flow.stages.First(s=>s.required).actors){Kill(actor);yield return null;}
            yield return Wait(.3f);
            Check(flow.RequirementsSatisfied,"MD-07 unique required actor identities complete clearance");
            Check(flow.State("field-notes")==ObjectiveState.Active,"MD-10 optional retrieval can be skipped without blocking extraction");
        } else {
            Check(!flow.TryInteract("relocated-intel",player),"MD-03 out-of-order replacement interaction rejected");
            var approach=flow.stages.Single(s=>s.objectiveId=="reach-cache");
            Warp(player,approach.destination.position);Time.timeScale=0;yield return Wait(.25f);
            Check(flow.State("reach-cache")==ObjectiveState.Active,"MD-18 pause blocks proximity progression");Time.timeScale=1;
            yield return Wait(.35f);
            Check(flow.State("original-intel")==ObjectiveState.Superseded&&flow.complications[0].Applied,"MD-11 original intel superseded by one relocation");
            Check(!flow.complications[0].TryApply(flow,"reach-cache"),"MD-04 complication is one-shot");
            Check(!flow.TryInteract("original-intel",player),"MD-11 old cache cannot complete after relocation");
            foreach(var stage in flow.stages.Where(s=>s.condition==MissionCondition.Interact&&flow.State(s.objectiveId)!=ObjectiveState.Superseded)) {
                Warp(player,stage.destination.position);yield return Wait(.3f);
                Check(stage.destination.gameObject.activeInHierarchy,"MD-05 authored package is visible after the real intro callbacks");
                stage.destination.gameObject.SetActive(false);
                Check(!flow.CanInteract(stage),"MD-03 inactive item cannot be collected");
                stage.destination.gameObject.SetActive(true);yield return Wait(.2f);
                Check(!flow.TryInteract(stage.objectiveId,null),"MD-04 wrong actor cannot retrieve package");
                var prompt=flow.GetComponent<MissionInteractionPrompt>();
                Check(flow.CanInteract(stage),"MD-05 authored package has valid range and unobstructed access");
                Check(prompt.PromptButton!=null&&prompt.PromptButton.gameObject.activeInHierarchy,"MD-25 contextual action appears on the real HUD");
                if(stage.objectiveId=="relocated-intel") {
                    Warp(player,stage.destination.position+Vector3.left*1.2f);yield return Wait(.2f);
                    var obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var origin=player.transform.position+Vector3.up;
                    var delta=stage.destination.position+Vector3.up*.35f-origin;
                    obstruction.transform.position=origin+delta*.5f;
                    obstruction.transform.localScale=Vector3.one*.25f;Physics.SyncTransforms();yield return Wait(.2f);
                    Check(obstruction.GetComponent<Collider>().Raycast(new Ray(origin,delta.normalized),out var blocked,delta.magnitude),"Obstruction fixture actually intersects the player-to-item access ray");
                    Check(!flow.CanInteract(stage),"MD-05 obstruction blocks retrieval through geometry");
                    Object.Destroy(obstruction);yield return null;Physics.SyncTransforms();
                    Warp(player,stage.destination.position);yield return Wait(.2f);
                    yield return ValidatePrompt(prompt);
                }
                ExecuteEvents.Execute(prompt.PromptButton.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
                Check(flow.State(stage.objectiveId)==ObjectiveState.Satisfied,"MD-04 actual HUD click completes exactly one interaction");
                Check(!flow.TryInteract(stage.objectiveId,player),"MD-04 duplicate retrieval rejected");
                yield return Wait(.2f);
            }
            Check(flow.RequirementsSatisfied&&Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(g=>!g.isDead),"MD-05 retrieval succeeds with unrelated guards alive");
            var packages=Object.FindObjectsByType<CustomScore>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(s=>s.customScore.Length==3);
            Check(packages.currentValue==3&&packages.textScoreValue.text=="3/3","MD-26 package display counts all actual authorized retrievals");
            Object.FindFirstObjectByType<ScoreSystem>(FindObjectsInactive.Include).AddScore(1);
            Check(packages.textScoreValue.text=="3/3","MD-26 unrelated elimination cannot overwrite package counter");
        }
        Activate(flow.extraction.transform);Warp(player,flow.extraction.transform.position);yield return Wait(.4f);
        if(!manager.MissionSucceeded)flow.TryExtract(flow.extraction,player);
        Check(manager.MissionSucceeded&&manager.SuccessSaved,"MD-09 real GameManager commits successful extraction; succeeded="+manager.MissionSucceeded+" saved="+manager.SuccessSaved+" mode="+manager.Session.Mode+
            " canAct="+flow.CanAct+" available="+flow.extraction.Available+" contains="+flow.extraction.Contains(player)+" saveError="+CampaignProgressionManager.Current.Error);
        Check(manager.CompletionView!=null&&manager.CompletionView.IsShown,"MD-26 existing shared completion view presents the result");
        flow.TryExtract(flow.extraction,player);manager.MissionComplete();manager.TryFailMission("late death");
        Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==before+1&&!manager.MissionFailed,"MD-19/28 one terminal result and one committed receipt");
        Check(!player.CanAcceptGameplayInput,"MD-25 terminal gameplay input remains locked");
        var next=CampaignProgressionManager.Current.GetNextMission(manager.Session.MissionId);
        Check(next==null||CampaignProgressionManager.Current.CanLaunch(next.missionId),"MD-28 next catalog entry unlocks from the same committed result");
        var attempt=manager.Session.AttemptId;
        var load=SceneManager.LoadSceneAsync(manager.gameObject.scene.path);
        while(!load.isDone)yield return null;
        yield return Wait(.5f);
        manager=Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        player=Object.FindFirstObjectByType<PlayerScript>(FindObjectsInactive.Include);
        Prepare(manager,player);yield return Wait(.5f);flow=manager.authoredMission;
        Check(manager.Session!=null&&manager.Session.AttemptId!=attempt&&!manager.MissionEnded,"MD-20 scene restart begins a fresh non-terminal attempt");
        Check(flow.Initialized&&!flow.RequirementsSatisfied&&!flow.ExtractionReached&&!flow.extraction.Available,"MD-20 fresh scene resets requirements and extraction");
        if(missionId=="LTA_007")Check(!flow.complications[0].Applied&&flow.State("reach-cache")==ObjectiveState.Active&&flow.State("relocated-intel")==ObjectiveState.Inactive,"MD-20 retry restores original complication plan");
        if(missionId=="LTA_001") {
            var notes=flow.stages.Single(s=>!s.required);Warp(player,notes.destination.position);yield return Wait(.3f);
            var prompt=flow.GetComponent<MissionInteractionPrompt>();
            Check(flow.CanInteract(notes)&&prompt.PromptButton.gameObject.activeInHierarchy,"MD-05 optional field notes are reachable and interactable in the saved scene");
            yield return ValidatePrompt(prompt);
            ExecuteEvents.Execute(prompt.PromptButton.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
            Check(flow.State(notes.objectiveId)==ObjectiveState.Satisfied&&!flow.RequirementsSatisfied,"MD-10 collecting optional intel does not replace required clearance");
        }
        Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==before+1,"MD-21 restart/abandonment cannot grant another receipt");
    }
}
