using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    static readonly StringBuilder validation=new StringBuilder();static int checks;
    static void Check(bool pass,string message){validation.AppendLine((pass?"PASS: ":"FAIL: ")+message);checks++;File.WriteAllText(Evidence+(voiceValidation?"/voice-validation-progress.txt":"/validation-progress.txt"),validation.ToString());Require(pass,message);}
    static float Route(Vector3 a,Vector3 b)
    {
        if(!NavMesh.SamplePosition(a,out var start,4,NavMesh.AllAreas)||!NavMesh.SamplePosition(b,out var end,4,NavMesh.AllAreas))return -1;var path=new NavMeshPath();if(!NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return -1;float n=0;for(int i=1;i<path.corners.Length;i++)n+=Vector3.Distance(path.corners[i-1],path.corners[i]);return n;
    }
    static partial void Validate()
    {
        Open();Physics.SyncTransforms();validation.Clear();checks=0;var flow=All<MissionFlowController>().Single();flow.ValidatePlan();var catalog=CampaignProgressionManager.Catalog;var cine=flow.manager.missionCinematic;var exchange=flow.GetComponent<WindpipeExchange>();var timeline=(TimelineAsset)cine.opening.playableAsset;
        var legacyStage=JsonUtility.FromJson<MissionStage>("{\"radius\":2.5}");legacyStage.destination=flow.player.transform;
        Check(flow.InRange(legacyStage,flow.player),"Old serialized single-destination stages remain in range without the new field");
        legacyStage.alternativeDestinations=null;Check(flow.InRange(legacyStage,flow.player),"A null optional destination array retains legacy single-destination behavior");
        var firstStage=flow.stages[0];var alternatives=firstStage.alternativeDestinations;try{firstStage.alternativeDestinations=null;flow.ValidatePlan();Check(true,"Legacy stage plans accept an absent optional destination array");}finally{firstStage.alternativeDestinations=alternatives;}
        Check(AssetDatabase.AssetPathToGUID(ScenePath)=="f9674e921beb143cf868f3fedbda8925","Original Windpipe scene GUID retained");Check(catalog.ForScene(ScenePath).description.Contains("identify the courier"),"Windpipe menu description matches its investigation objective");Check(catalog.ForScene(ScenePath).missionId=="LTA_003"&&catalog.ForScene(ScenePath).campaignOrder==3,"Stable LTA_003 and campaign order retained");
        Check(flow.stages.Count(s=>s.required)==3&&flow.stages.All(s=>s.condition==MissionCondition.Interact),"Observation → courier identification → manifest; no compulsory elimination");Check(flow.stages.Single(s=>s.objectiveId=="observe-exchange").alternativeDestinations.Length==1,"Either observation point starts the same required objective");Check(flow.stages.Single(s=>s.objectiveId=="manifest").prerequisites.SequenceEqual(new[]{"identify-courier"}),"Manifest gated by correct courier identification");
        var confirmation=flow.stages.Single(s=>s.objectiveId=="identify-courier");var observation=flow.stages.Single(s=>s.objectiveId=="observe-exchange");Check(Vector3.Distance(confirmation.destination.position,Floor(WestConfirm))<.2f&&Vector3.Distance(confirmation.alternativeDestinations.Single().position,Floor(EastConfirm))<.2f,"Courier identification has its own two screened landings");foreach(var a in new[]{observation.destination}.Concat(observation.alternativeDestinations))foreach(var b in new[]{confirmation.destination}.Concat(confirmation.alternativeDestinations))Check(Vector3.Distance(a.position,b.position)>observation.radius+confirmation.radius,"Exchange and courier triggers cannot overlap: "+a.name+" / "+b.name);
        Check(flow.stages.Single(s=>s.objectiveId=="second-observation").required==false,"Opposing observation remains optional");Check(exchange.courier!=null&&exchange.courier.name.Contains("OCTANE")&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(exchange.courier.gameObject).Contains("Octane"),"Octane is the identifiable existing-model courier");
        var subtitles=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().Select(c=>((MissionSubtitleClip)c.asset).subtitle).ToArray();Check(subtitles.Any(s=>s.Contains("I backed you when the board wanted your badge. I still do."))&&subtitles.Any(s=>s.Contains("I know, sir."))&&subtitles.Any(s=>s.Contains("Identify the courier before you act.")),"Mentor bond and courier order preserved in Timeline");Check(cine.opening.duration==36&&cine.shots.Length==5,"36-second opening with five Cinemachine shots");if(timeline.GetOutputTracks().OfType<AudioTrack>().Any()){ValidateWindpipeVoice();Check(true,"All supplied Windpipe dialogue recordings are bound and synchronized");}else Check(true,"No unrecorded dialogue represented as voice acting");
        Check(exchange.archivedPortrait!=null&&exchange.archivedPortrait.GetComponent<UnityEngine.UI.RawImage>().texture!=null,"Manifest includes the existing Rook archived portrait");
        var intel=flow.GetComponent<EnvironmentalIntel>();Check(intel.cues.Single(c=>c.objectiveId=="manifest").text.Contains("ROOK")&&intel.cues.Single(c=>c.objectiveId=="manifest").text.Contains("LARYNX LABYRINTH"),"Required manifest includes Rook transfer and logistics handoff");
        var surfaces=All<NavMeshSurface>().Where(s=>s.isActiveAndEnabled).ToArray();Check(surfaces.Length==1&&surfaces[0].navMeshData!=null,"One native scene-owned NavMesh baked");
        foreach(var p in new[]{Insertion,WestObserve,EastObserve,WestConfirm,EastConfirm,new Vector3(-54,0,14),new Vector3(35,0,17),new Vector3(3,0,1),new Vector3(4,0,-5),new Vector3(0,0,48)})Check(Route(Insertion,p)>=0,"Complete route from insertion to "+p);
        File.WriteAllText(Evidence+"/access-pass/observation-sightlines.txt",string.Join("\n",new[]{WestObserve,EastObserve,WestConfirm,EastConfirm}.Select(p=>{var eye=Floor(p)+Vector3.up*2.7f;return p+" eye="+eye+" / "+(Physics.Linecast(eye,new Vector3(3,1.5f,-2),out var hit,1,QueryTriggerInteraction.Ignore)?Hierarchy(hit.transform)+" / "+hit.point:"clear");})));
        foreach(var p in new[]{WestObserve,EastObserve,WestConfirm,EastConfirm})Check(!Physics.Linecast(Floor(p)+Vector3.up*2.7f,new Vector3(3,1.5f,-2),1,QueryTriggerInteraction.Ignore),"Observation sightline clears architecture at "+p);
        foreach(var actor in exchange.identificationSequence.actorStaging){
            bool clear=true;
            for(int i=0;i<=30;i++){
                float time=Mathf.Lerp(14,21,i/30f);var p=Vector3.Lerp(actor.start,actor.end,Mathf.InverseLerp(actor.moveStart,actor.moveEnd,time));
                if(actor.xPosition!=null&&actor.xPosition.length>0)p.x=actor.xPosition.Evaluate(time);
                if(actor.zPosition!=null&&actor.zPosition.length>0)p.z=actor.zPosition.Evaluate(time);
                clear &= !Physics.CheckCapsule(p+Vector3.up*.45f,p+Vector3.up*1.2f,.25f,1,QueryTriggerInteraction.Ignore);
            }
            Check(clear,"Single departure clears physical scenery: "+actor.animator.name);
        }
        foreach(var g in cine.guards){Check(g.waypoints.Length==4,"Retained guard has four authored waypoints: "+g.name);for(int i=0;i<4;i++)Check(Route(g.waypoints[i].transform.position,g.waypoints[(i+1)%4].transform.position)>=0,"Complete guard path "+g.name+" / "+i);Check((g.GetComponent<FieldOfView>().obstacleMask.value&1)!=0,"Architecture blocks guard sight: "+g.name);}
        var hiding=CampaignBodyHidingSetup.VerifyAuthoredScene(ScenePath,true);Check(hiding.verified==8,"Existing body-hiding validator verifies eight new containers and anchors");
        Check(All<Light>().Where(l=>l.isActiveAndEnabled&&l.type!=LightType.Directional).All(l=>l.shadows==LightShadows.None),"Local lighting avoids realtime shadow maps");Check(All<Transform>().Single(t=>t.name=="Dressing / noncolliding terrain and debris").GetComponentsInChildren<Collider>().All(c=>!c.enabled),"Decorative debris and scenic terrain are noncolliding");
        Check(flow.extraction.pulseBeacon&&flow.extraction.GetComponent<Rigidbody>().isKinematic,"Visible pulsing ground exit has native trigger physics");
        var mapFloor=All<MeshRenderer>().Single(r=>r.name=="Minimap / walkable floor");Check(mapFloor.gameObject.layer==TacticalMapRendering.Layer&&mapFloor.GetComponent<Collider>()==null&&mapFloor.GetComponent<MeshFilter>().sharedMesh.vertexCount==NavMesh.CalculateTriangulation().vertices.Length,"Compact minimap reuses native navigation geometry on the existing map-only layer");
        Check((Camera.main.cullingMask&(1<<TacticalMapRendering.Layer))==0&&All<MinimapFollow>().All(m=>(m.GetComponent<Camera>().cullingMask&(1<<TacticalMapRendering.Layer))!=0),"Minimap floor is visible to map cameras and excluded from gameplay framing");
        Check(All<ArrowTrigger>().Length==1&&All<ArrowTrigger>()[0]==flow.extraction.GetComponent<ArrowTrigger>(),"Only the current ground exit supplies the tactical map extraction label");
        ValidateStealthPass();ValidateAccessPass();ValidatePatrols();File.WriteAllText(Evidence+"/edit-validation.txt",validation+"PASS: "+checks+" native scene/navigation checks.\n");
    }
    static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();static bool finished,oldOptionsEnabled,oldBackground;static EnterPlayModeOptions oldOptions;static double deadline;static readonly List<string> runtimeErrors=new List<string>();static readonly List<float> frameTimes=new List<float>();static float captureCooldown;static int peakDrawCalls,peakTriangles;
    static partial void Playtest()
    {
        Validate();Open();Physics.SyncTransforms();validation.Clear();checks=0;runtimeErrors.Clear();frameTimes.Clear();captureCooldown=0;peakDrawCalls=peakTriangles=0;finished=false;File.Delete(Evidence+(voiceValidation?"/voice-playtest.result":"/playtest.result"));CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"windpipe-"+Guid.NewGuid().ToString("N")),"Windpipe");oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;stack.Clear();stack.Push(Scenario());deadline=EditorApplication.timeSinceStartup+1000;EditorApplication.playModeStateChanged+=PlayChanged;EditorApplication.update+=PlayTick;Application.logMessageReceived+=RuntimeLog;EditorApplication.isPlaying=true;
    }
    static void PlaytestViews()
    {
        Playtest();stack.Clear();stack.Push(RemoteViewScenario());
    }
    static IEnumerator RemoteViewScenario()
    {
        int attempt=0;foreach(var pair in new[]{new[]{WestObserve,WestConfirm},new[]{EastObserve,EastConfirm},new[]{WestObserve,WestConfirm}}){
            var point=pair[1];yield return Reload();var flow=All<MissionFlowController>().Single();flow.manager.missionCinematic.Skip();yield return Wait(.5f);SuspendGuards();
            Warp(flow.player,pair[0]);yield return Wait(.2f);Interact(flow,"observe-exchange");yield return Investigation(flow,"observe-exchange",true);
            Check(!flow.TryInteract("identify-courier",flow.player),"Remaining at the exchange viewpoint cannot identify the courier");
            Check(All<MissionAreaCue>().Count(c=>c.Visible&&c.objectiveIds.Contains("identify-courier"))==2,"Only the two separate courier landings supply the next required glows");
            flow.player.SetClickToMove(false);Warp(flow.player,point);yield return Wait(3.8f);
            var cue=All<MissionAreaCue>().Single(c=>c.objectiveIds.Contains("identify-courier")&&Vector3.Distance(c.anchor.position,flow.player.transform.position)<1.8f);
            var beacon=Camera.main.WorldToViewportPoint(cue.overheadBeacon.position);
            Check(cue.Visible&&beacon.z>0&&beacon.x>0&&beacon.x<1&&beacon.y>0&&beacon.y<1&&!Physics.Linecast(Camera.main.transform.position,cue.overheadBeacon.position,1,QueryTriggerInteraction.Ignore),"Separate courier landing glows clearly above its concealment");
            if(attempt<2)RuntimeCapture("../area-readability/WINDPIPE-SURREAL-identify-courier"+(point==EastConfirm?"-east":""));
            Interact(flow,"identify-courier");yield return Investigation(flow,"identify-courier",attempt++==2);
            Check(flow.GetComponent<WindpipeExchange>().droppedManifest.activeSelf,"Remote confirmation leaves the manifest recovery opportunity / "+point);Check(All<MissionAreaCue>().Where(c=>c.objectiveIds.Contains("identify-courier")).All(c=>!c.Visible),"Completed courier landings stop glowing");yield return Wait(1);var local=flow.GetComponent<WindpipeExchange>();Check(local.ParticipantsDeparted&&!local.courier.gameObject.activeSelf&&!local.contact.gameObject.activeSelf&&!local.exchangePresentation.enabled,"Departed actors stay disabled on later gameplay frames");
        }
        Check(runtimeErrors.Count==0,"No game-script errors in both remote camera performances");
    }
    static void PlayChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){oldBackground=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Windpipe native validation fixture");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(state==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=PlayChanged;EditorApplication.update-=PlayTick;Application.logMessageReceived-=RuntimeLog;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldBackground;EditorApplication.delayCall+=Open;}
    }
    static void PlayTick(){if(finished)return;if(EditorApplication.timeSinceStartup>deadline)Finish(new Exception("Windpipe validation timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Step(){if(finished)return;if(Time.timeScale==1&&Time.realtimeSinceStartup>captureCooldown&&Time.unscaledDeltaTime>0){frameTimes.Add(Time.unscaledDeltaTime*1000);peakDrawCalls=Mathf.Max(peakDrawCalls,UnityStats.drawCalls);peakTriangles=Mathf.Max(peakTriangles,UnityStats.triangles);}try{while(stack.Count>0){var s=stack.Peek();if(!s.MoveNext()){stack.Pop();continue;}if(s.Current is IEnumerator child){stack.Push(child);continue;}return;}Finish(null);}catch(Exception e){Finish(e);}}
    static void RuntimeLog(string message,string trace,LogType type){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(type==LogType.Error||type==LogType.Exception))runtimeErrors.Add(message+"\n"+trace);}
    static void Finish(Exception e){if(finished)return;finished=true;Time.timeScale=1;if(runtimeErrors.Count>0)e=new Exception(string.Join("\n",runtimeErrors)+"\n"+e);if(!voiceValidation)WriteProfile();validation.AppendLine(e==null?"PASS: "+checks+" native Play Mode checks; isolated profile, no production saves.":"FAIL: "+e);File.WriteAllText(Evidence+(voiceValidation?"/voice-runtime-validation.txt":"/runtime-validation.txt"),validation.ToString());File.WriteAllText(Evidence+(voiceValidation?"/voice-playtest.result":"/playtest.result"),e==null?"PASS":"FAIL");voiceValidation=false;EditorApplication.isPlaying=false;}
    static IEnumerator Wait(float n){float until=Time.time+n;while(Time.time<until)yield return null;}
    static IEnumerator Reload(){EditorSceneManager.LoadSceneInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return Wait(.5f);}
    static void Seed()
    {
        const string scope="validation:Windpipe";var directory=SessionState.GetString("CampaignProgression.TestDirectory","");Require(Path.GetFullPath(directory).StartsWith(Path.GetTempPath(),StringComparison.Ordinal),"Isolated temporary profile required");var service=new CampaignProgression(CampaignProgressionManager.Catalog,new CampaignSaveStore(directory,scope),scope,m=>m.availableInRelease&&File.Exists(m.scenePath));var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;var facade=typeof(CampaignProgressionManager);var profiles=(Dictionary<string,CampaignProgression>)facade.GetField("profiles",flags).GetValue(null);profiles[scope]=service;facade.GetField("current",flags).SetValue(null,service);facade.GetField("scope",flags).SetValue(null,scope);
        foreach(var id in new[]{"LTA_001","LTA_002"}){var a=service.BeginAttempt(id);Require(a!=null,"Seed predecessor "+id);Require(service.TryCommitSuccess(a,new MissionResult{attemptId=a.AttemptId,missionId=a.MissionId,completedUtc=DateTime.UtcNow.ToString("O"),objective="Windpipe fixture predecessor"})==CommitResult.Committed,"Seed saved");}Check(service.CanLaunch("LTA_003"),"Isolated predecessor receipts unlock Windpipe; Build Settings remain unchanged");
    }
    static void SuspendGuards(){foreach(var g in All<NPCController>()){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;g.GetComponent<Weapon>()?.StopShooting();}}
    static void Warp(PlayerScript p,Vector3 point){var a=p.GetComponent<NavMeshAgent>();var target=Floor(point);Require(a.Warp(target),"Warp fixture to navigation");Physics.SyncTransforms();}
    static IEnumerator Walk(PlayerScript p,Vector3 point,bool terminal=false)
    {
        var a=p.GetComponent<NavMeshAgent>();p.SetClickToMove(true);a.isStopped=false;Require(a.SetDestination(Floor(point)),"Walk destination accepted");float end=Time.time+80;
        while(Time.time<end&&!p.GetComponent<PlayerHealth>().isDead&&(!terminal||!All<GameManager>().Single().MissionEnded)&&(a.pathPending||Vector2.Distance(new Vector2(p.transform.position.x,p.transform.position.z),new Vector2(point.x,point.z))>.8f))yield return null;
        Check(Time.time<end&&(terminal?All<GameManager>().Single().MissionSucceeded:true),"Continuous movement reaches "+point);if(!terminal){a.ResetPath();yield return Wait(.15f);}
    }
    static void Interact(MissionFlowController f,string id){Check(f.TryInteract(id,f.player),"Actual interaction succeeds: "+id);Check(!f.TryInteract(id,f.player),"Repeated interaction is idempotent: "+id);}
    static IEnumerator Investigation(MissionFlowController flow,string objective,bool skip=false)
    {
        var sequence=flow.interludes.Concat(new[]{flow.closing}).Single(s=>s.playAfterObjectiveId==objective);
        float clock=flow.manager.missionMastery.ElapsedSeconds;var position=flow.player.transform.position;
        if(objective=="identify-courier")Check(Vector3.Distance(position,flow.GetComponent<WindpipeExchange>().courier.transform.position)>20,"Identification never requires entering the courier exchange circle");
        Check(sequence.IsPlaying&&flow.manager.CinematicBlocksGameplay&&!flow.CanAct,"Investigation owns input: "+objective);
        Check(!flow.extraction.Available,"Ground extraction stays locked during investigation: "+objective);
        Check(sequence.guards.All(g=>!g.GetComponent<FieldOfView>().fovMesh.gameObject.activeInHierarchy),"Guard vision overlays hidden during investigation: "+objective);
        Check(!flow.TryInteract("manifest",flow.player),"Investigation cannot be bypassed by another interaction: "+objective);
        if(skip){sequence.Skip();sequence.Skip();yield return Wait(.4f);}
        else{
            var track=((TimelineAsset)sequence.director.playableAsset).GetOutputTracks().OfType<CinemachineTrack>().Single();
            var times=track.GetClips().Select(c=>c.start+c.duration*.5).ToArray();int next=0;bool departureChecked=false;float gripError=0,standingHeight=0,caseError=0,bookError=0;bool bookCaptured=false;var action=sequence.GetComponent<MissionCinematicWorldAction>();
            var previousExitPositions=new Vector3[2];var previousHeads=new Vector3[2];int departureFrame=0;bool sampledExit=false;float lastExitTime=0;int exitSamples=0;
            while(sequence.IsPlaying){
                if(objective=="identify-courier"&&sequence.director.time>1&&sequence.director.time<10.8){
                    var local=flow.GetComponent<WindpipeExchange>();var actor=sequence.actorStaging[0].animator;
                    var palm=Vector3.Lerp(actor.GetBoneTransform(HumanBodyBones.RightHand).position,actor.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position,.55f);
                    bookError=Mathf.Max(bookError,Vector3.Distance(palm,local.stagedManifest.TransformPoint(local.bookGrip)));
                    if(!bookCaptured&&sequence.director.time>6){bookCaptured=true;Capture("courier-book-grip-"+(local.ObservedFromEast?"east":"west"),palm+actor.transform.forward*2+actor.transform.right*2+Vector3.up*1.2f,palm);}
                }
                if(objective=="identify-courier"&&sequence.director.time>14.15&&sequence.director.time<20.9){
                    var exits=flow.GetComponent<WindpipeExchange>().Exits;
                    Require(exits!=null&&exits.Length==2,"Dedicated scripted departure starts for both actors");
                    for(int i=0;i<2;i++){
                        var stage=sequence.actorStaging[i];var current=stage.animator.transform.position;
                        Require(stage.externalMovement&&!stage.animator.applyRootMotion,"Script exclusively owns actor root movement");
                        if(sampledExit){
                            var movement=current-previousExitPositions[i];var direction=(stage.end-stage.start).normalized;
                            Require(Vector3.Dot(movement,direction)>=-.002f,"Departure never loops backwards");
                            Require(movement.magnitude<4*(float)(sequence.director.time-lastExitTime)+.04f,"Departure has no root reset or teleport");
                            Require(Mathf.Abs(movement.y)<.002f,"Departure does not snap between support feet");
                            Require(Vector3.Distance(stage.animator.GetBoneTransform(HumanBodyBones.Head).position,previousHeads[i])<8*(float)(sequence.director.time-lastExitTime)+.12f,"Rendered skeleton does not reset at gait seams");
                        }
                        previousExitPositions[i]=current;previousHeads[i]=stage.animator.GetBoneTransform(HumanBodyBones.Head).position;
                    }
                    if(sequence.director.time>=15+departureFrame*2&&departureFrame<3){
                        File.WriteAllText(Evidence+"/scripted-departure-actors.txt",string.Join("\n",All<SkinnedMeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>Hierarchy(r.transform)+" / bounds="+r.bounds+" / animator="+(r.GetComponentInParent<Animator>()!=null?Hierarchy(r.GetComponentInParent<Animator>().transform):"none"))));
                        Capture("scripted-departure-"+(flow.GetComponent<WindpipeExchange>().ObservedFromEast?"east":"west")+"-"+(departureFrame+1),new Vector3(19,14,24),new Vector3(4,1,2));departureFrame++;
                    }
                    sampledExit=true;lastExitTime=(float)sequence.director.time;exitSamples++;
                }
                if(objective=="identify-courier"&&!departureChecked&&sequence.director.time>=21.1){departureChecked=true;var departed=flow.GetComponent<WindpipeExchange>();Check(departed.ParticipantsDeparted&&sequence.actorStaging.All(a=>!a.animator.gameObject.activeSelf)&&!departed.courier.gameObject.activeSelf&&!departed.contact.gameObject.activeSelf&&!departed.redCase.gameObject.activeSelf,"Both participants disable immediately after leaving, before the cutscene ends");}if(objective=="identify-courier"&&sequence.director.time>15&&!flow.GetComponent<WindpipeExchange>().ParticipantsDeparted){var local=flow.GetComponent<WindpipeExchange>();caseError=Mathf.Max(caseError,Vector3.Distance(local.redCase.TransformPoint(local.redCaseGrip),sequence.actorStaging[0].animator.GetBoneTransform(HumanBodyBones.RightHand).position));}if(action!=null&&sequence.director.time>3&&sequence.director.time<7){gripError=Mathf.Max(gripError,Vector3.Distance(action.documentPalm.position,action.documentGrip.position));standingHeight=action.closingActor.GetBoneTransform(HumanBodyBones.Head).position.y;}if(next<times.Length&&sequence.director.time>=times[next]){if(objective=="identify-courier"&&next==1){var view=sequence.cameras[1];var head=sequence.actorStaging[0].animator.GetBoneTransform(HumanBodyBones.Head).position;Check(Vector3.Distance(view.transform.position,head)>20&&!Physics.Linecast(view.transform.position,head,1,QueryTriggerInteraction.Ignore),"Remote identity close-up has a clear sightline from cover");var face=Camera.main.WorldToViewportPoint(head);Check(face.x>.3f&&face.x<.7f&&face.y>.3f&&face.y<.7f,"Octane face remains centered above the subtitle band in the remote close-up");}RuntimeCapture("depth-"+objective+(objective=="identify-courier"&&flow.GetComponent<WindpipeExchange>().ObservedFromEast?"-east":"")+"-"+(next+1));if(next==0||objective=="identify-courier"&&next==1)RuntimeCapture("depth-"+objective+(objective=="identify-courier"&&flow.GetComponent<WindpipeExchange>().ObservedFromEast?"-east":"")+"-4x3-"+(next+1),1200,900);next++;}yield return null;}
            Check(next==times.Length,"Every investigation shot plays naturally: "+objective);
            if(objective=="identify-courier"){Check(bookError<.015f,"Courier book grip stays aligned to the enlarged actor palm throughout dialogue");Check(sequence.actors.transform.localScale==Vector3.one*1.95f,"User participant scale 1.95 is retained");Check(exitSamples>30,"Scripted exits advance smoothly in one direction across native rendered frames");
                Check(sequence.actorStaging.All(a=>Vector2.Distance(new Vector2(a.animator.transform.position.x,a.animator.transform.position.z),new Vector2(a.end.x,a.end.z))<.02f),"Both actors reach their separate exits before disabling");}
            if(objective=="identify-courier")Check(caseError<.04f,"Red case follows courier hand after actor movement");
            if(action!=null)Check(gripError<.04f&&standingHeight>2.4f,"Selected operative stands and holds the manifest with an aligned hand");
            yield return Wait(.4f);
        }
        if(objective=="identify-courier"){var local=flow.GetComponent<WindpipeExchange>();Check(local.ParticipantsDeparted&&!local.courier.gameObject.activeSelf&&!local.contact.gameObject.activeSelf&&!local.redCase.gameObject.activeSelf&&!local.exchangePresentation.enabled&&local.exchangePresentation.state!=PlayState.Playing&&sequence.actorStaging.All(a=>!a.animator.gameObject.activeSelf),"Courier, contact and case stay disabled after a single departure, including Skip");}
        Check(sequence.ReadyToComplete&&sequence.RestoreCount==1&&flow.CanAct,"Investigation restores once: "+objective);
        Check(Vector3.Distance(position,flow.player.transform.position)<.2f,"Investigation returns to actual player position: "+objective);
        Check(flow.manager.missionMastery.ElapsedSeconds-clock<1.2f,"Investigation excluded from gameplay clock: "+objective);
    }
    static IEnumerator Scenario()
    {
        yield return Wait(.5f);Seed();yield return Reload();var manager=All<GameManager>().Single();var f=manager.authoredMission;var cine=manager.missionCinematic;var p=f.player;var h=p.GetComponent<PlayerHealth>();var local=f.GetComponent<WindpipeExchange>();float hp=h.health;
        Check(cine.IsBlockingGameplay&&!f.CanAct&&!p.CanAcceptGameplayInput,"Opening owns input and objectives");h.TakeDamage(999);Check(h.health==hp,"Opening prevents damage");Check(manager.missionMastery.ElapsedSeconds==0,"Opening excluded from gameplay clock");
        var initialGuardPositions=cine.guards.Select(g=>g.transform.position).ToArray();int shot=0;double[] times={4,12,20,26,33};while(cine.IsBlockingGameplay){if(shot<times.Length&&cine.opening.time>=times[shot]){RuntimeCapture("opening-"+(shot+1));if(shot==0)Capture("runtime-overhead",new Vector3(55,105,165),new Vector3(0,2,-8),true,52);if(shot==1)Capture("runtime-exchange-world",new Vector3(11,5.8f,10),new Vector3(1,1.7f,-2));if(shot==4)Check(cine.guards.Where((g,i)=>Vector3.Distance(g.transform.position,initialGuardPositions[i])>.5f).Any()&&cine.guards.All(g=>!g.GetComponent<FieldOfView>().enabled),"Opening patrols move while hostile perception remains paused");shot++;}yield return null;}
        yield return Wait(.25f);Check(shot==5&&cine.RestoreCount==1&&p.CanAcceptGameplayInput&&cine.guards.All(g=>g.enabled),"Five shots naturally hand off once with input and patrols restored");Check(!f.extraction.Available&&!f.TryInteract("identify-courier",p)&&!f.TryInteract("manifest",p),"Identification and manifest cannot bypass observation");
        SuspendGuards();p.SetClickToMove(false);yield return Wait(1);CheckGameplayCamera(p,"direct control");RuntimeCapture("gameplay-direct-control");p.SetClickToMove(true);yield return Wait(1);CheckGameplayCamera(p,"click to move");RuntimeCapture("gameplay-click-control");var map=All<TacticalMapView>().Single();Check(map.CanOpen,"Existing tactical map becomes available after cinematic handoff");map.Open();Check(map.IsOpen&&Time.timeScale==0&&map.AreaCount>=5,"Existing tactical map pauses play and displays authored Windpipe areas");RuntimeCapture("gameplay-tactical-map");map.Close();Check(!map.IsOpen&&Time.timeScale==1&&p.CanAcceptGameplayInput,"Closing the tactical map restores gameplay control");if(All<Transform>().Any(t=>t.name==StealthCover)){foreach(var point in westernStealthPath.Skip(1).Take(5))yield return Walk(p,point);}else yield return Walk(p,new Vector3(-20,0,32));yield return Walk(p,WestObserve);Interact(f,"observe-exchange");yield return Investigation(f,"observe-exchange");Check(!local.ObservedFromEast&&f.stages.Single(s=>s.objectiveId=="second-observation").destination==local.eastObservation,"Western observation makes eastern corroboration optional");Check(!local.droppedManifest.activeSelf,"Manifest hidden until correct identification");CheckGameplayCamera(p,"western observation");RuntimeCapture("gameplay-west-observation");
        Check(Vector3.Distance(p.transform.position,local.courier.transform.position)>20,"Courier identification starts over twenty units away behind observation cover");Warp(p,new Vector3(3,0,1));yield return Wait(.2f);Check(!f.TryInteract("identify-courier",p),"Standing beside the courier cannot trigger identification");Warp(p,WestObserve);yield return Wait(.2f);Check(!f.TryInteract("identify-courier",p),"Exchange observation trigger cannot resolve courier identification");yield return Walk(p,WestConfirm);Interact(f,"identify-courier");yield return Investigation(f,"identify-courier");Check(local.droppedManifest.activeSelf,"Correct courier reveals the physical dropped manifest");yield return Walk(p,new Vector3(-20.5f,0,8));yield return Walk(p,new Vector3(-20,0,-10));yield return Walk(p,new Vector3(4,0,-5));Interact(f,"manifest");yield return Investigation(f,"manifest");Check(!local.droppedManifest.activeSelf&&f.RequirementsSatisfied&&f.extraction.Available&&!manager.MissionEnded,"Manifest recovered without optional observation; exit unlocks");Check(local.ParticipantsDeparted&&!local.courier.gameObject.activeInHierarchy&&!local.contact.gameObject.activeInHierarchy&&!local.exchangePresentation.enabled,"Departed participants never restart during manifest recovery");RuntimeCapture("gameplay-manifest");RuntimeCapture("gameplay-manifest-4x3",1200,900);
        yield return Walk(p,new Vector3(17,0,9));yield return Walk(p,new Vector3(14,0,31));yield return Walk(p,new Vector3(0,0,41));RuntimeCapture("gameplay-extraction");yield return Walk(p,new Vector3(0,0,48),true);yield return Wait(.3f);Check(manager.SuccessSaved&&manager.missionMastery.Ghost&&manager.missionMastery.Nonlethal,"Physical extraction commits ghost and nonlethal completion");Check(CampaignProgressionManager.Current.CanLaunch("LTA_004"),"Saved manifest clear unlocks Larynx in isolated fixture");var receiptCount=CampaignProgressionManager.Current.Snapshot.receipts.Count;manager.MissionComplete();Check(CampaignProgressionManager.Current.Snapshot.receipts.Count==receiptCount,"Repeated completion does not duplicate receipt");
        yield return Reload();manager=All<GameManager>().Single();f=manager.authoredMission;cine=manager.missionCinematic;p=f.player;var attempt=manager.Session.AttemptId;cine.Skip();cine.Skip();yield return Wait(.3f);Check(cine.RestoreCount==1&&f.CanAct&&p.CanAcceptGameplayInput,"Repeated Skip restores once");SuspendGuards();if(All<Transform>().Any(t=>t.name==StealthCover)){foreach(var point in easternStealthPath.Skip(1).Take(6))yield return Walk(p,point);}else Warp(p,EastObserve);yield return Wait(.2f);Interact(f,"observe-exchange");yield return Investigation(f,"observe-exchange",true);RuntimeCapture("gameplay-east-observation");local=f.GetComponent<WindpipeExchange>();Check(local.ObservedFromEast&&f.stages.Single(s=>s.objectiveId=="second-observation").destination==local.westObservation,"Eastern observation works first and selects the opposing optional point");Warp(p,WestObserve);yield return Wait(.2f);Interact(f,"second-observation");Warp(p,EastObserve);yield return Wait(.2f);Check(!f.TryInteract("identify-courier",p),"Eastern exchange trigger is separate from courier confirmation");yield return Walk(p,EastConfirm);Interact(f,"identify-courier");yield return Investigation(f,"identify-courier");Warp(p,new Vector3(4,0,-5));yield return Wait(.2f);Interact(f,"manifest");yield return Investigation(f,"manifest",true);Check(manager.missionMastery.AllEvidence&&manager.missionMastery.ServiceRoute,"Both observation routes satisfy all-evidence mastery");Warp(p,new Vector3(0,0,42));yield return Wait(.2f);yield return Walk(p,new Vector3(0,0,48),true);yield return Wait(.3f);Check(manager.SuccessSaved,"Replay with optional evidence saves through existing authority");
        yield return Reload();manager=All<GameManager>().Single();manager.missionCinematic.Skip();yield return Wait(.3f);yield return ExerciseStealthCover(manager.authoredMission.player);
        yield return Reload();manager=All<GameManager>().Single();manager.missionCinematic.Skip();yield return Wait(.4f);SuspendGuards();f=manager.authoredMission;Warp(f.player,WestObserve);yield return Wait(.2f);Interact(f,"observe-exchange");
        Check(manager.TryFailMission("Validation: witnessed exchange interrupted"),"Failure during intermediate exchange uses existing authority");yield return Wait(.3f);
        Check(!f.interludes[0].IsPlaying&&f.interludes[0].RestoreCount==1&&!f.CanAct&&!f.extraction.Available,"Failed observation releases its camera and preserves terminal lock");
        yield return Reload();manager=All<GameManager>().Single();manager.missionCinematic.Skip();yield return Wait(.4f);
        Check(!manager.authoredMission.GetComponent<WindpipeExchange>().ParticipantsDeparted&&manager.authoredMission.GetComponent<WindpipeExchange>().courier.gameObject.activeSelf&&manager.authoredMission.GetComponent<WindpipeExchange>().contact.gameObject.activeSelf&&manager.authoredMission.interludes.All(s=>!s.ReadyToComplete&&!s.IsPlaying)&&!manager.authoredMission.closing.ReadyToComplete&&!manager.authoredMission.GetComponent<WindpipeExchange>().droppedManifest.activeSelf,"Fresh attempt resets every investigation scene and manifest");
        CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"windpipe-retry-"+Guid.NewGuid().ToString("N")),"WindpipeRetry");yield return Reload();manager=All<GameManager>().Single();cine=manager.missionCinematic;Check(manager.Session.Mode==LaunchMode.Validation,"Disabled-scene retry uses the existing Editor validation route in a fresh temporary profile");Check(manager.TryFailMission("Validation: Windpipe opening interrupted"),"Failure uses existing terminal authority");yield return Wait(.2f);Check(manager.MissionFailed&&!cine.IsBlockingGameplay&&cine.RestoreCount==1&&!manager.authoredMission.CanAct,"Failure during opening preserves terminal lock");var failedAttempt=manager.Session.AttemptId;manager.Restart();yield return Wait(1);manager=All<GameManager>().Single();Check(manager.Session.AttemptId!=failedAttempt&&!manager.MissionEnded&&manager.authoredMission.State("manifest")!=ObjectiveState.Satisfied,"Retry starts a fresh attempt and resets objectives");manager.missionCinematic.Skip();yield return Wait(.3f);Check(manager.missionCinematic.guards.All(g=>g.enabled&&g.GetComponent<FieldOfView>().enabled),"Retry restores active guard perception");h=manager.authoredMission.player.GetComponent<PlayerHealth>();h.TakeDamage(999);yield return Wait(.2f);Check(manager.MissionFailed&&!manager.authoredMission.extraction.Available,"Gameplay death cannot unlock extraction");Check(runtimeErrors.Count==0,"No game-script errors in exercised Windpipe paths");
    }
    static void CheckGameplayCamera(PlayerScript player,string phase)
    {
        var camera=Camera.main;var point=camera.WorldToViewportPoint(player.transform.position+Vector3.up*1.5f);
        Check(camera.transform.position.y>player.transform.position.y+5&&Vector3.Dot(camera.transform.forward,Vector3.down)>.35f,"Gameplay camera stays above terrain and looks down during "+phase);
        Check(point.z>camera.nearClipPlane&&point.x>.05f&&point.x<.95f&&point.y>.05f&&point.y<.95f,"Player remains inside gameplay framing during "+phase);
        var mapFloor=All<MeshRenderer>().Single(r=>r.name=="Minimap / walkable floor");Check(All<NPCController>().Where(g=>g.minimapIcon!=null&&g.minimapIcon.enabled&&g.minimapIcon.gameObject.activeInHierarchy).All(g=>g.minimapIcon.bounds.min.y>mapFloor.bounds.max.y),"Minimap floor stays below guard icons during "+phase);
        var worldBar=player.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true);var canvas=worldBar.GetComponent<Canvas>();Check(worldBar.gameObject.activeInHierarchy&&canvas.enabled&&canvas.renderMode==RenderMode.WorldSpace,"Player world health canvas is restored during "+phase);
    }
    static void WriteProfile()
    {
        var times=frameTimes.OrderBy(n=>n).ToArray();var text=new StringBuilder("Native Unity Editor validation measurements; not device/build performance.\n");
        text.AppendLine(SystemInfo.operatingSystem+" | "+SystemInfo.processorType+" | "+SystemInfo.systemMemorySize+" MB RAM");text.AppendLine(SystemInfo.graphicsDeviceName+" | "+SystemInfo.graphicsDeviceType+" | "+SystemInfo.graphicsMemorySize+" MB GPU");text.AppendLine("Pipeline: "+GraphicsSettings.currentRenderPipeline+"; quality: "+QualitySettings.names[QualitySettings.GetQualityLevel()]);
        text.AppendLine("Frames sampled outside two-second screenshot cooldown: "+times.Length);if(times.Length>0)text.AppendLine("Median frame ms: "+times[times.Length/2].ToString("F2")+"; p95 ms: "+times[Mathf.Min(times.Length-1,(int)(times.Length*.95f))].ToString("F2"));text.AppendLine("Peak Editor UnityStats draw calls: "+peakDrawCalls+"; triangles: "+peakTriangles);text.AppendLine("Player-loop intervals include Editor background pacing; not an isolated GPU benchmark. Target frame rate: "+Application.targetFrameRate+"; vSync: "+QualitySettings.vSyncCount);text.AppendLine("Includes Editor/Game View, validation, scene loading and AI costs. No mobile target certification. Local lights cast no realtime shadows; scenic groves use authored LOD/cull groups; render-only dressing adds no physics.");File.WriteAllText(Evidence+"/editor-profile.txt",text.ToString());
    }
    static void RuntimeCapture(string name,int width=1600,int height=900)
    {
        var main=Camera.main;var canvases=All<Canvas>().Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var original=main.targetTexture;float aspect=main.aspect;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);
        try{rt.Create();main.targetTexture=rt;main.aspect=(float)width/height;for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=main;canvases[i].planeDistance=main.nearClipPlane+1;}CaptureLayout();RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);try{tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());}finally{Object.Destroy(tex);}}
        finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}main.targetTexture=original;main.aspect=aspect;CaptureLayout();RenderTexture.active=old;Object.Destroy(rt);captureCooldown=Time.realtimeSinceStartup+2;}
    }
    static void CaptureLayout(){foreach(var scaler in All<UnityEngine.UI.CanvasScaler>().Where(c=>c.isActiveAndEnabled))scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);Canvas.ForceUpdateCanvases();}

}
