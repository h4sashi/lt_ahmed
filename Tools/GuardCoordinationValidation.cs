using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class GuardCoordinationValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly List<GameObject> extras = new List<GameObject>();
    static readonly List<string> results = new List<string>();
    static string error;
    static double deadline;
    static NPCController source;
    static GuardAlertCoordinator coordinator;
    static PlayerScript player;
    static float defaultSearchDuration;
    static string resultPath = "/private/tmp/lt-ahmed-guard-coordination-result.txt";
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation)
        .GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation)
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    static GameObject Extra(string name) { var go = new GameObject(name); extras.Add(go); return go; }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        results.Add("PASS: " + message); Debug.Log(results.Last());
    }
    public static void Run() => Begin(Tests());
    public static void RunHearing()
    {
        resultPath = "/private/tmp/lt-ahmed-hearing-regression-result.txt";
        Begin(HearingTests());
    }
    public static void RunRevisits()
    {
        resultPath = "/private/tmp/lt-ahmed-patrol-revisits-result.txt";
        Begin(RevisitTests());
    }
    static void Begin(IEnumerator tests)
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 180;
        routines.Push(tests); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Suite timed out");
            while (routines.Count > 0)
            {
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            Finish(0);
        }
        catch (Exception e) { results.Add("FAIL: " + e); Debug.LogException(e); Finish(1); }
    }
    static void Finish(int status)
    {
        File.WriteAllText(resultPath, (status == 0 ? "PASS: " : "FAIL: ") +
            results.Count(item => item.StartsWith("PASS:")) + " checks\n" + string.Join("\n", results) + "\n");
        EditorApplication.update -= Tick; EditorApplication.Exit(status);
    }
    static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }
    static IEnumerator Until(Func<bool> condition, float seconds = 20)
    {
        float until = Time.time + seconds;
        while (!condition())
        {
            if (Time.time > until) throw new Exception("Condition timed out");
            yield return null;
        }
    }
    static IEnumerator Setup(GuardEscalation mode = GuardEscalation.WiderSearch)
    {
        foreach(var existing in Object.FindObjectsByType<GuardAlertCoordinator>(FindObjectsSortMode.None))
            Object.DestroyImmediate(existing.gameObject);
        foreach(var go in extras) if(go != null) Object.DestroyImmediate(go);
        extras.Clear(); Fixture("Cleanup"); Fixture("Setup", true, true, false);
        source = Field<NPCController>("enemy"); player = Field<PlayerScript>("player");
        yield return null;
        player.enabled = false;
        Set(source,"bodyViewDistance",0f); Set(source,"nextTimeToFire",Time.time+1000);
        Set(source,"inspectionDuration",.2f); Set(source,"investigationSpeed",4.1f);
        source.GetComponent<NavMeshAgent>().stoppingDistance=.2f;
        coordinator=GuardAlertCoordinator.For(source);
        defaultSearchDuration = Get<float>(coordinator, "searchDuration");
        Set(coordinator,"escalation",mode); Set(coordinator,"searchDuration",5f);
        Set(coordinator,"postSearchBehaviour",GuardPostSearchBehaviour.NormalPatrol);
        Time.timeScale=3;
    }
    static NPCController Guard(Vector3 position)
    {
        var go=Object.Instantiate(source.gameObject,position,Quaternion.identity);extras.Add(go);
        var guard=go.GetComponent<NPCController>();
        var point=Extra("Original guard route").AddComponent<Waypoint>();
        point.transform.position=position+Vector3.forward;point.idleDuration=100f;
        guard.waypoints=new[]{point};guard.isFiring=false;
        Set(guard,"bodyViewDistance",0f);Set(guard,"nextTimeToFire",Time.time+1000);
        guard.GetComponent<NavMeshAgent>().stoppingDistance=.2f;
        return guard;
    }
    static Transform Point(string name,Vector3 position)
    {var point=Extra(name).transform;point.position=position;return point;}
    static GuardIncident Body(int identity,Vector3 position) => new GuardIncident(identity,GuardEvidence.Body,position);
    static void Report(int identity,Vector3 position) => coordinator.Report(source,Body(identity,position));
    static bool Revisiting(NPCController guard) => guard.ActiveSearchJob.HasValue && guard.ActiveSearchJob.Value.IsPatrolRevisit;
    static IEnumerator RevisitTests()
    {
        yield return null;Fixture("SetupNavigation");yield return Setup();
        Check(Get<bool>(coordinator,"allowPatrolBodyRevisits")&&Mathf.Approximately(Get<float>(coordinator,"patrolBodyRevisitInterval"),20f),
            "Later patrol body visits are enabled by default with a twenty-second interval");
        Set(coordinator,"maxRespondersPerIncident",1);Set(coordinator,"searchDuration",1f);
        Set(coordinator,"patrolBodyRevisitInterval",3f);Set(coordinator,"patrolBodyRevisitInspectionDuration",.7f);
        var outside=Guard(new Vector3(8,0,-4));yield return null;
        Vector3 bodyPosition=new Vector3(0,0,3);
        var evidence=Extra("Evidence later removed");evidence.transform.position=bodyPosition;
        int identity=evidence.GetInstanceID();Report(identity,bodyPosition);
        int incidentId=source.ActiveSearchJob.Value.IncidentId;
        yield return Until(()=>!source.IsCoordinatedResponder);
        Check(!coordinator.TryGetBodySearchStatus(out _,out _)&&coordinator.ActivePatrolRevisitCount==0,
            "The confirmed search ends before any later patrol visit starts");
        yield return Until(()=>source.enemyState==EnemyState.Patrol&&Vector3.Distance(source.transform.position,bodyPosition)>3f);
        Check(!Revisiting(source),"The guard first physically rejoins its own patrol away from the body");
        Object.DestroyImmediate(evidence);
        yield return Until(()=>Revisiting(source));
        Check(source.ActiveSearchJob.Value.Kind==GuardSearchJobKind.RevisitBody&&
            Vector3.Distance(source.ActiveSearchJob.Value.Destination,bodyPosition)<.1f,
            "After a delay the original responder returns to the remembered body position even after evidence is destroyed");
        Check(source.ActiveSearchJob.Value.IncidentId==incidentId&&coordinator.AcceptedReportCount==1&&coordinator.AcceptedBodyReportCount==1&&
            !coordinator.TryGetBodySearchStatus(out _,out _),"A patrol visit reuses knowledge without restarting a search or BODY FOUND feedback");
        Check(!outside.IsCoordinatedResponder,"Guards outside the original response group keep their normal duties during later visits");
        yield return Until(()=>source.enemyState==EnemyState.Inspecting);
        Check(Vector3.Distance(source.transform.position,bodyPosition)<1f,"The delayed visit physically reaches the old body position");
        source.SetInvestigationPaused(true);source.GetComponent<NavMeshAgent>().enabled=false;source.enabled=false;
        yield return Wait(1.5f);
        Check(Revisiting(source)&&coordinator.ActivePatrolRevisitCount==1,"Pause retains a later patrol visit and freezes its inspection timer");
        source.GetComponent<NavMeshAgent>().enabled=true;source.enabled=true;source.SetInvestigationPaused(false);
        yield return Until(()=>!source.IsCoordinatedResponder);
        yield return Until(()=>source.enemyState==EnemyState.Patrol&&Vector3.Distance(source.transform.position,bodyPosition)>3f);
        Check(coordinator.AcceptedReportCount==1,"The visit finishes by physically resuming the interrupted patrol without another report");
        yield return Until(()=>Revisiting(source));
        Check(source.ActiveSearchJob.Value.IncidentId==incidentId,"Later visits recur after the guard returns to patrol");
        Set(coordinator,"allowPatrolBodyRevisits",false);yield return Wait(.7f);
        Check(!source.IsCoordinatedResponder&&coordinator.ActivePatrolRevisitCount==0,"Turning off later visits releases an active detour safely");
        yield return Wait(4f);Check(coordinator.ActivePatrolRevisitCount==0,"Disabling later visits prevents further detours");

        yield return Setup();Set(coordinator,"maxResponders",1);Set(coordinator,"maxRespondersPerIncident",1);
        Set(coordinator,"searchDuration",1f);Set(coordinator,"patrolBodyRevisitInterval",1f);
        Set(coordinator,"patrolBodyRevisitInspectionDuration",.5f);
        Vector3 soundPosition=new Vector3(0,0,-3);
        source.RespondToSound(new Sound(soundPosition,20,Sound.SoundType.Interesting,99101));
        Report(99101,bodyPosition);
        yield return Until(()=>Revisiting(source));
        yield return Until(()=>!source.IsCoordinatedResponder);
        yield return Until(()=>Revisiting(source));
        Check(source.ActiveSearchJob.Value.Kind==GuardSearchJobKind.RevisitSoundOrigin&&
            Vector3.Distance(source.ActiveSearchJob.Value.Destination,soundPosition)<.1f,
            "Later visits alternate the last observed body position with a different original heard position");
        source.RespondToSound(new Sound(new Vector3(7,0,3),20,Sound.SoundType.Interesting,99101));
        Check(Vector3.Distance(source.ActiveSearchJob.Value.Destination,soundPosition)<.1f,
            "A repeated emitter cannot move the remembered origin during a later visit");
        int oldIncident=source.ActiveSearchJob.Value.IncidentId;
        Set(coordinator,"searchDuration",5f);Report(99102,new Vector3(-3,0,2));
        Check(source.IsCoordinatedResponder&&!Revisiting(source)&&source.ActiveSearchJob.Value.IncidentId!=oldIncident&&
            coordinator.ActivePatrolRevisitCount==0,"A fresh confirmed incident immediately outranks the routine patrol visit even with a one-guard budget");
        var priorityJob=source.ActiveSearchJob.Value;yield return Wait(.7f);
        Check(source.ActiveSearchJob.Value.IncidentId==priorityJob.IncidentId,"Old body knowledge cannot steal an active new-incident assignment");

        yield return Setup();Set(coordinator,"maxRespondersPerIncident",2);Set(coordinator,"searchDuration",1f);
        Set(coordinator,"patrolBodyRevisitInterval",1f);Set(coordinator,"patrolBodyRevisitInspectionDuration",.5f);
        var survivor=Guard(new Vector3(4,0,1));outside=Guard(new Vector3(9,0,-4));yield return null;
        Report(99103,bodyPosition);
        Check(source.IsCoordinatedResponder&&survivor.IsCoordinatedResponder&&!outside.IsCoordinatedResponder,
            "The test records two original participants and leaves a third guard on its own patrol");
        yield return Until(()=>coordinator.ActiveResponderCount==0);
        source.isDead=true;yield return null;
        yield return Until(()=>Revisiting(survivor));
        Check(!outside.IsCoordinatedResponder&&coordinator.ActivePatrolRevisitCount==1,
            "A surviving original responder handles later visits after the witness dies without recruiting outside guards");
        survivor.GetComponent<NavMeshAgent>().enabled=false;yield return Wait(.7f);
        Check(!survivor.IsCoordinatedResponder&&coordinator.ActivePatrolRevisitCount==0,"Losing navigation releases a later patrol visit instead of leaving a stuck reservation");
        survivor.GetComponent<NavMeshAgent>().enabled=true;yield return null;
        yield return Until(()=>Revisiting(survivor));
        Check(coordinator.AcceptedReportCount==1,"Restored navigation can revisit again without new evidence or another alarm");
        Object.DestroyImmediate(coordinator.gameObject);
        Check(!survivor.IsCoordinatedResponder,"Coordinator teardown releases a later visit's movement ownership");
        foreach(var go in extras)if(go!=null)Object.DestroyImmediate(go);
        extras.Clear();Fixture("Cleanup");
    }
    static IEnumerator HearingTests()
    {
        yield return null;Fixture("SetupNavigation");yield return Setup();
        var near=Guard(new Vector3(2,0,0));var outside=Guard(new Vector3(10,0,0));yield return null;
        source.isDead=true;yield return null;
        var audio=source.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.loop=true;
        var clip=AudioClip.Create("Already playing victim audio",44100,1,44100,false);audio.clip=clip;
        var emitter=source.gameObject.AddComponent<TriggerSound>();Set(emitter,"source",audio);emitter.soundRange=4f;
        audio.Play();yield return null;
        Check(audio.isPlaying,"Fixture reproduces a victim AudioSource already playing before its death notification");
        Physics.SyncTransforms();emitter.PlaySound();
        Check(Get<Sound>(near,"lastHeardSound")!=null,"Already-playing victim audio cannot suppress death hearing for a nearby guard");
        Check(Get<Sound>(outside,"lastHeardSound")==null,"A death sound still excludes guards outside hearing range");
        Check(near.enemyState==EnemyState.ReactingToSound,"A nearby guard begins the existing reaction delay after the emitted death");
        emitter.PlaySound();
        Check(emitter.EmittedSoundCount==1&&near.HearingEventsReceived==1,"Repeated death calls do not duplicate hearing or restart the guard's reaction");
        audio.Stop();audio.clip=null;Object.DestroyImmediate(clip);

        yield return Setup();near=Guard(new Vector3(2,0,0));yield return null;
        source.isDead=true;yield return null;
        emitter=source.gameObject.AddComponent<TriggerSound>();emitter.soundRange=4f;
        Physics.SyncTransforms();emitter.PlaySound();
        Check(Get<Sound>(near,"lastHeardSound")!=null,"A missing optional AudioSource cannot break logical death hearing");
        Sound heard=Get<Sound>(near,"lastHeardSound");
        emitter.PlaySound();Check(ReferenceEquals(heard,Get<Sound>(near,"lastHeardSound")),"A dead guard broadcasts its death only once even without an AudioSource");

        yield return Setup();near=Guard(new Vector3(2,0,0));yield return null;
        near.GetComponent<Collider>().enabled=false;
        var child=Extra("Child hearing collider");child.transform.SetParent(near.transform,false);
        child.AddComponent<SphereCollider>().radius=.3f;
        Physics.SyncTransforms();var sound=new Sound(Vector3.zero,4,Sound.SoundType.Interesting);
        Sounds.MakeSound(sound);
        Check(ReferenceEquals(Get<Sound>(near,"lastHeardSound"),sound),"Child colliders deliver sound to the guard component on their parent");
        child.AddComponent<BoxCollider>();Physics.SyncTransforms();
        sound=new Sound(Vector3.zero,4,Sound.SoundType.Interesting);Sounds.MakeSound(sound);
        Check(near.HearingEventsReceived==2,"Multiple child hitboxes deliver each logical sound once to their guard");

        yield return Setup();near=Guard(new Vector3(2,0,0));yield return null;
        near.GetComponent<Collider>().isTrigger=true;
        bool previousTriggers=Physics.queriesHitTriggers;
        Physics.queriesHitTriggers=false;Physics.SyncTransforms();
        sound=new Sound(Vector3.zero,4,Sound.SoundType.Interesting);
        try {Sounds.MakeSound(sound);} finally {Physics.queriesHitTriggers=previousTriggers;}
        Check(ReferenceEquals(Get<Sound>(near,"lastHeardSound"),sound),"Hearing includes guard trigger colliders independently of global raycast trigger settings");

        yield return Setup();near=Guard(new Vector3(2,0,0));yield return null;
        near.gameObject.layer=2;Physics.SyncTransforms();sound=new Sound(Vector3.zero,4,Sound.SoundType.Interesting);
        Sounds.MakeSound(sound);
        Check(ReferenceEquals(Get<Sound>(near,"lastHeardSound"),sound),"A camera Ignore Raycast layer does not make a nearby guard deaf");

        yield return Setup();near=Guard(new Vector3(2,0,0));yield return null;
        Set(coordinator,"maxResponders",1);Set(coordinator,"maxRespondersPerIncident",1);
        Report(99001,new Vector3(0,0,3));var reserved=source.ActiveSearchJob.Value;
        sound=new Sound(new Vector3(1,0,0),4,Sound.SoundType.Interesting);Physics.SyncTransforms();Sounds.MakeSound(sound);
        Check(source.HearingEventsReceived==1&&source.LastHearingResponse.Contains("assigned"),
            "Assigned responders record hearing and explain why they keep their stronger incident job");
        Check(source.ActiveSearchJob.Value.Destination==reserved.Destination&&Get<Sound>(near,"lastHeardSound")==sound,
            "Search-job priority stays intact while an unassigned nearby guard investigates the new sound");

        foreach(var go in extras)if(go!=null)Object.DestroyImmediate(go);
        extras.Clear();Fixture("Cleanup");
    }
    static IEnumerator Tests()
    {
        yield return null; Fixture("SetupNavigation");
        yield return Setup();
        Check(Mathf.Approximately(defaultSearchDuration,30f),"New level coordinators default to a thirty-second confirmed search");
        Set(coordinator,"searchDuration",10f);
        Check(coordinator.Escalation==GuardEscalation.WiderSearch,"Unconfigured levels automatically support wider confirmed searches");
        var near=Guard(new Vector3(4,0,1));var third=Guard(new Vector3(-4,0,1));var outside=Guard(new Vector3(10,0,-8));
        yield return null;
        Set(coordinator,"widerSearchRadius",9f);
        var exit=Point("Designer exit",new Vector3(-3,0,4));exit.rotation=Quaternion.Euler(0,90,0);
        Set(coordinator,"watchedExits",new[]{exit});
        var bad=Point("Disconnected high point",new Vector3(3,15,0));
        var inspect=Point("Nearby inspection",new Vector3(5,0,3));
        Set(coordinator,"inspectionPoints",new[]{bad,inspect});
        Vector3 outsideDestination=outside.GetComponent<NavMeshAgent>().destination;
        Report(10001,new Vector3(0,0,3));
        var responders=new[]{source,near,third};
        Check(coordinator.ActiveResponderCount==3&&responders.All(g=>g.IsCoordinatedResponder),"A limited three-guard group receives a confirmed body report");
        Check(!outside.IsCoordinatedResponder&&outside.GetComponent<NavMeshAgent>().destination==outsideDestination,"An unselected guard keeps its original route and destination");
        var jobs=responders.Select(g=>g.ActiveSearchJob.Value).ToArray();
        Check(jobs.Select(j=>j.Kind).Distinct().Count()==3,"Responders inspect the incident, inspect a marker, and watch a designer exit");
        Check(jobs.Select(j=>j.Destination).Distinct().Count()==3&&jobs.All(j=>j.Destination.y<1),"Jobs reserve distinct reachable destinations and skip disconnected markers");
        Check(jobs.All(j=>responders.First(g=>g.ActiveSearchJob.Value.Destination==j.Destination).GetComponent<NavMeshAgent>().pathStatus==NavMeshPathStatus.PathComplete),"Every accepted assignment has a complete native NavMesh path");
        int reports=coordinator.AcceptedReportCount;
        for(int i=0;i<100;i++) coordinator.Report(near,Body(10001,new Vector3(0,0,3)));
        Check(coordinator.AcceptedReportCount==reports&&coordinator.KnownIncidentCount==1,"One hundred repeated body reports do not rebroadcast or create incidents");
        Check(responders.Select(g=>g.ActiveSearchJob.Value.Destination).SequenceEqual(jobs.Select(j=>j.Destination)),"Duplicate reports never overwrite live jobs");
        var watcher=responders.First(g=>g.ActiveSearchJob.Value.Kind==GuardSearchJobKind.WatchExit);
        yield return Until(()=>watcher.enemyState==EnemyState.Inspecting);
        yield return Until(()=>Vector3.Dot(watcher.transform.forward,exit.forward)>.9f,4f);
        Check(Vector3.Dot(watcher.transform.forward,exit.forward)>.9f,"An exit watcher faces the designer's marker orientation");
        yield return Until(()=>coordinator.ActiveResponderCount==0);
        yield return Until(()=>responders.All(g=>g.enemyState==EnemyState.Patrol));
        Check(responders.All(g=>!g.IsHeightenedPatrol&&g.LastInvestigationOutcome==InvestigationOutcome.BodyConfirmed),"Normal post-search policy physically returns responders to their original patrols");
        Report(10001,new Vector3(0,0,3));yield return Wait(.7f);
        Check(coordinator.ActiveResponderCount==0&&coordinator.AcceptedReportCount==reports,"Stationary rediscovery cannot restart a completed alarm");
        Set(coordinator,"searchDuration",1f);
        var carrierFact=new GuardIncident(10001,GuardEvidence.BodyCarrying,new Vector3(0,0,3));
        coordinator.Report(source,carrierFact);
        Check(coordinator.KnownIncidentCount==1&&coordinator.AcceptedReportCount==reports+1,"Seeing a carrier adds a meaningful fact to the known body incident at the same position");
        Check(coordinator.ActiveResponderCount>0,"A newly observed hostile fact can reopen a completed body search");
        float repeatedUntil=Time.time+2f;
        while(Time.time<repeatedUntil){coordinator.Report(source,carrierFact);yield return null;}
        Check(coordinator.AcceptedReportCount==reports+1&&coordinator.ActiveResponderCount==0,"Per-frame repeats of a hostile fact cannot extend or restart the finite search");

        yield return Setup();Set(coordinator,"pathQueryBudget",4);Set(coordinator,"searchDuration",5f);
        var islandData=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
            new List<NavMeshBuildSource>{new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(8,.2f,8),
                transform=Matrix4x4.TRS(new Vector3(30,-.1f,0),Quaternion.identity,Vector3.one)}},
            new Bounds(new Vector3(30,0,0),new Vector3(10,10,10)),Vector3.zero,Quaternion.identity);
        var island=NavMesh.AddNavMeshData(islandData);
        var reachable=Guard(new Vector3(30,0,0));yield return null;
        Report(10012,new Vector3(30,0,2));
        Check(!source.IsCoordinatedResponder,"An unreachable witness does not receive an invalid job when the query budget is exhausted");
        yield return Until(()=>reachable.IsCoordinatedResponder,5f);
        Check(reachable.GetComponent<NavMeshAgent>().pathStatus==NavMeshPathStatus.PathComplete,"Bounded retries advance past unreachable guards to a reachable responder");
        Object.DestroyImmediate(reachable.gameObject);NavMesh.RemoveNavMeshData(island);

        yield return Setup(GuardEscalation.LocalInvestigation);
        near=Guard(new Vector3(3,0,0));yield return null;
        Report(10002,new Vector3(0,0,2));
        Check(source.IsCoordinatedResponder&&!near.IsCoordinatedResponder,"Local mode investigates with the witness and recruits no nearby guard");
        yield return Until(()=>!source.IsCoordinatedResponder);
        Check(source.LastInvestigationOutcome==InvestigationOutcome.BodyConfirmed,"Local mode preserves finite inspection and confirmed outcome");

        yield return Setup(GuardEscalation.NearbyResponse);
        Set(source,"nearbyAlertRadius",4f);
        near=Guard(new Vector3(3,0,0));third=Guard(new Vector3(8,0,0));yield return null;
        Report(10003,new Vector3(0,0,2));
        Check(near.IsCoordinatedResponder&&!third.IsCoordinatedResponder,"Nearby mode uses the witness's authored outgoing radius");

        yield return Setup();Set(coordinator,"maxRespondersPerIncident",2);Set(coordinator,"searchDuration",10f);
        near=Guard(new Vector3(4,0,1));third=Guard(new Vector3(-4,0,1));var fourth=Guard(new Vector3(8,0,1));yield return null;
        Report(10004,new Vector3(0,0,3));var firstJob=source.ActiveSearchJob.Value;
        Report(10005,new Vector3(-6,0,-3));
        Check(coordinator.ActiveResponderCount==4&&new[]{source,near,third,fourth}.Select(g=>g.ActiveSearchJob.Value.IncidentId).Distinct().Count()==2,"Simultaneous incidents share the global response budget");
        Check(source.ActiveSearchJob.Value.IncidentId==firstJob.IncidentId&&source.ActiveSearchJob.Value.Destination==firstJob.Destination,"A second incident does not steal an existing responder's assignment");
        var oldJobs=new[]{near,third,fourth}.Select(g=>g.ActiveSearchJob.Value).ToArray();
        Report(10004,new Vector3(3,0,5));
        Check(coordinator.AcceptedReportCount==3&&source.ActiveSearchJob.Value.Destination==firstJob.Destination,"Observed relocation updates the incident without interrupting a travel leg");
        yield return Until(()=>source.ActiveSearchJob.HasValue&&source.ActiveSearchJob.Value.Revision>firstJob.Revision);
        Check(source.ActiveSearchJob.Value.Destination!=firstJob.Destination,"The inspector takes a changed observation after completing its current inspection");
        Check(new[]{near,third,fourth}.Select(g=>g.ActiveSearchJob.Value.Destination).SequenceEqual(oldJobs.Select(j=>j.Destination)),"Other responders retain their distinct jobs when new evidence arrives");

        yield return Setup();Set(coordinator,"maxResponders",2);Set(coordinator,"maxRespondersPerIncident",2);Set(coordinator,"searchDuration",10f);
        near=Guard(new Vector3(4,0,1));third=Guard(new Vector3(8,0,1));yield return null;
        Report(10006,new Vector3(0,0,3));
        var victim=new[]{source,near,third}.First(g=>g.IsCoordinatedResponder&&g!=source);
        var spare=new[]{near,third}.First(g=>!g.IsCoordinatedResponder);
        victim.isDead=true;yield return null;yield return Wait(2.2f);
        Check(!victim.IsCoordinatedResponder&&spare.IsCoordinatedResponder&&coordinator.ActiveResponderCount==2,"Responder death releases a job and recruits a reachable replacement");
        spare.GetComponent<NavMeshAgent>().enabled=false;yield return Wait(.7f);
        Check(!spare.IsCoordinatedResponder&&coordinator.ActiveResponderCount==1,"A responder that loses navigation releases its reservation safely");
        spare.GetComponent<NavMeshAgent>().enabled=true;yield return null;
        Check(spare.enemyState==EnemyState.ReturningToPatrol||spare.enemyState==EnemyState.Patrol,"Navigation restoration rejoins the responder's own route");

        yield return Setup();Set(coordinator,"searchDuration",3f);Report(10007,new Vector3(0,0,2));
        var pausedJob=source.ActiveSearchJob.Value;
        source.SetInvestigationPaused(true);source.GetComponent<NavMeshAgent>().enabled=false;source.enabled=false;
        yield return Wait(4f);
        Check(source.IsCoordinatedResponder&&coordinator.ActiveResponderCount==1,"Pause retains reservations and freezes the shared search deadline");
        source.GetComponent<NavMeshAgent>().enabled=true;source.enabled=true;source.SetInvestigationPaused(false);
        yield return null;yield return Wait(.2f);
        Check(source.ActiveSearchJob.Value.Destination==pausedJob.Destination,"Resume rebuilds the same reserved movement target");
        source.enabled=false;
        Check(!source.IsCoordinatedResponder&&coordinator.ActiveResponderCount==0,"Ordinary disable releases a response reservation immediately");
        source.enabled=true;yield return null;
        Check(source.enemyState==EnemyState.ReturningToPatrol||source.enemyState==EnemyState.Patrol,"A normally re-enabled responder resumes patrol rather than a stale job");

        yield return Setup();Set(coordinator,"searchDuration",1f);Set(coordinator,"heightenedPatrolDuration",2f);
        Set(coordinator,"postSearchBehaviour",GuardPostSearchBehaviour.HeightenedPatrol);Report(10008,new Vector3(0,0,2));
        yield return Until(()=>source.IsHeightenedPatrol);
        Check(source.GetComponent<NavMeshAgent>().speed>source.patrolSpeed,"Heightened return/patrol uses the existing movement speed with its configured multiplier");
        yield return Until(()=>!source.IsHeightenedPatrol);
        Check(Mathf.Approximately(source.GetComponent<NavMeshAgent>().speed,source.patrolSpeed),"Heightened patrol expires and restores authored speed");

        yield return Setup();Set(coordinator,"maxResponders",1);Set(coordinator,"searchDuration",2f);
        near=Guard(new Vector3(6,0,1));yield return null;
        Report(10009,new Vector3(0,0,2));int firstIncident=source.ActiveSearchJob.Value.IncidentId;Report(10010,new Vector3(5,0,3));
        Check(!near.IsCoordinatedResponder,"A queued incident cannot preempt the occupied response budget");
        yield return Until(()=>new[]{source,near}.Any(g=>g.ActiveSearchJob.HasValue&&g.ActiveSearchJob.Value.IncidentId!=firstIncident));
        Check(coordinator.KnownIncidentCount==2&&coordinator.ActiveResponderCount==1,"A queued simultaneous incident receives the next available responder");

        yield return Setup();Set(coordinator,"searchDuration",1f);Report(10011,new Vector3(0,0,2));
        Check(source.TryBeginExecution()&&!source.IsCoordinatedResponder,"An execution reservation releases coordinated movement ownership");
        source.CancelExecution();yield return null;
        Check(!source.IsBeingExecuted,"Execution cancellation retains its existing restoration path");
        yield return Wait(1.5f);
        Report(10011,new Vector3(4,0,2));
        Check(coordinator.AcceptedReportCount==2,"Meaningful new evidence can reopen a completed incident");
        Object.DestroyImmediate(coordinator.gameObject);
        Check(!source.IsCoordinatedResponder,"Coordinator teardown releases all guard ownership without stale references");

        yield return Setup();
        Set(coordinator,"searchDuration",30f);Set(coordinator,"bodyRevisitInterval",1f);
        var canvasObject = Extra("Actual main HUD test canvas");
        canvasObject.layer = 5;
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        var objectiveObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/Objective.prefab"),canvas.transform);
        objectiveObject.SetActive(true);yield return null;
        var objective=objectiveObject.GetComponent<ObjectivePresentation>();
        var notice=canvasObject.GetComponentInChildren<GuardAlertPresentation>(true);
        var objectiveGroup=objective.GetComponent<CanvasGroup>();
        Check(notice!=null&&notice.GetComponent<CanvasGroup>().alpha==0f,"Actual imported main HUD creates an initially hidden incident notice");
        Check(notice.transform.parent==objective.transform.parent,"Incident feedback has independent visibility beside the mission objective");
        Check(notice.GetComponentsInChildren<Transform>().All(t=>t.gameObject.layer==objective.gameObject.layer),
            "Runtime incident graphics retain the main HUD's UI layer for camera culling compatibility");
        var objectiveImage=objective.GetComponent<Image>();
        Check(notice.GetComponentsInChildren<Image>().Any(i=>i.sprite==objectiveImage.sprite),"The notice reuses the imported Lt. Ahmed HUD panel artwork");
        foreach(var graphic in notice.GetComponentsInChildren<Graphic>())
            Check(!graphic.raycastTarget,"Incident artwork/text passes mobile input through: "+graphic.name);

        Vector3 originalSound=new Vector3(0,0,-3);
        source.RespondToSound(new Sound(originalSound,20,Sound.SoundType.Interesting,10020));
        yield return Wait(.3f);
        Check(coordinator.AcceptedBodyReportCount==0&&notice.GetComponent<CanvasGroup>().alpha==0f,
            "Hearing a death alone does not show BODY FOUND or confirm an incident");
        near=Guard(new Vector3(4,0,1));yield return null;
        exit=Point("Persistent exit watch",new Vector3(-3,0,3));Set(coordinator,"watchedExits",new[]{exit});
        Report(10020,new Vector3(0,0,3));yield return Wait(.3f);
        Check(notice.Heading=="BODY FOUND"&&notice.GetComponent<CanvasGroup>().alpha==1f,
            "A confirmed body report displays visible BODY FOUND feedback");
        Check(notice.Guidance.Contains("sightlines")&&notice.Guidance.Contains("concealed"),"The player receives actionable concealment/escape guidance");
        Check(objectiveGroup.alpha==0f,"The body notice remains visible after the objective panel has faded");
        int bodyReports=coordinator.AcceptedBodyReportCount;
        for(int i=0;i<20;i++)Report(10020,new Vector3(0,0,3));
        Check(coordinator.AcceptedBodyReportCount==bodyReports,"Repeated body reports cannot retrigger player feedback");
        Check(coordinator.TryGetBodySearchStatus(out float seconds,out bool queued)&&seconds>25f,
            "Confirmed body search keeps the requested thirty-second episode instead of twelve seconds");
        var exitJob=near.ActiveSearchJob.Value;
        yield return Until(()=>source.ActiveSearchJob.HasValue&&source.ActiveSearchJob.Value.Kind==GuardSearchJobKind.RevisitSoundOrigin);
        Check((source.ActiveSearchJob.Value.Destination-originalSound).sqrMagnitude<.1f,
            "The inspector circulates back to the original heard death position");
        Check(near.ActiveSearchJob.Value.Destination==exitJob.Destination&&near.ActiveSearchJob.Value.Kind==GuardSearchJobKind.WatchExit,
            "Circulation leaves the exit watcher's assignment intact");
        // A later sound at a moved body must not rewrite the first heard snapshot.
        source.RespondToSound(new Sound(new Vector3(7,0,3),20,Sound.SoundType.Interesting,10020));
        Check((source.ActiveSearchJob.Value.Destination-originalSound).sqrMagnitude<.1f,"A repeat emitter cannot move the original sound return target");
        yield return Until(()=>source.ActiveSearchJob.HasValue&&source.ActiveSearchJob.Value.Kind==GuardSearchJobKind.InspectPoint);
        Check((source.ActiveSearchJob.Value.Destination-originalSound).sqrMagnitude>2f,"The inspector checks a separate reachable point between return visits");
        yield return Until(()=>source.ActiveSearchJob.HasValue&&source.ActiveSearchJob.Value.Kind==GuardSearchJobKind.RevisitSoundOrigin);
        Check((source.ActiveSearchJob.Value.Destination-originalSound).sqrMagnitude<.1f,"A later circulation leg returns to the same immutable sound origin");
        coordinator.TryGetBodySearchStatus(out float beforePause,out _);coordinator.SetPaused(true);
        yield return Wait(.6f);coordinator.TryGetBodySearchStatus(out float afterPause,out _);
        Check(Mathf.Approximately(beforePause,afterPause),"Pause freezes the thirty-second search and its HUD countdown");
        coordinator.SetPaused(false);

        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            var preview=Extra("HUD preview camera").AddComponent<Camera>();
            preview.cullingMask=1<<objective.gameObject.layer;
            preview.clearFlags=CameraClearFlags.SolidColor;preview.backgroundColor=new Color(.045f,.055f,.055f);
            var target=new RenderTexture(1920,1080,24);preview.targetTexture=target;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=preview;canvas.planeDistance=1f;
            Canvas.ForceUpdateCanvases();preview.Render();RenderTexture.active=target;
            var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
            File.WriteAllBytes("/private/tmp/lt-ahmed-body-found-hud.png",image.EncodeToPNG());
            RenderTexture.active=null;preview.targetTexture=null;Object.DestroyImmediate(image);Object.DestroyImmediate(target);
            Check(true,"Rendered the actual imported HUD artwork and live body-found notice to a preview");
        }
        foreach(var text in notice.GetComponentsInChildren<TextMeshProUGUI>())
        {text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Live incident text fits its mobile HUD bounds: "+text.name);}
        Set(coordinator,"postSearchBehaviour",GuardPostSearchBehaviour.HeightenedPatrol);
        Set(coordinator,"heightenedPatrolDuration",1f);
        yield return Until(()=>!source.IsCoordinatedResponder,40f);yield return Wait(.3f);
        Check(notice.Heading=="GUARDS ON ALERT","Search completion explains the heightened patrol state to the player");
        yield return Wait(1.1f);
        Check(notice.Heading=="SEARCH ENDED"&&notice.Guidance.Contains("carefully"),"After heightened patrol the HUD gives the next step without erasing incident knowledge");
        coordinator.enabled=false;yield return Wait(.3f);
        Check(notice.GetComponent<CanvasGroup>().alpha==0f,"Disabling coordination clears stale search feedback safely");
        coordinator.enabled=true;
        Object.DestroyImmediate(objective.gameObject);yield return null;
        Check(notice==null,"Destroying the source HUD cleans up its runtime notice");

        yield return Setup();
        near=Guard(new Vector3(2,0,0));outside=Guard(new Vector3(10,0,0));yield return null;
        source.isDead=true;yield return null;
        var audio=source.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;
        var clip=AudioClip.Create("Fixture death sound",4410,1,44100,false);audio.clip=clip;
        var emitter=source.gameObject.AddComponent<TriggerSound>();Set(emitter,"source",audio);emitter.soundRange=4f;
        Vector3 emittedPosition=source.transform.position;Physics.SyncTransforms();emitter.PlaySound();
        var heard=Get<Sound>(near,"lastHeardSound");
        Check(heard!=null&&heard.SubjectInstanceId==source.GetInstanceID(),"The real death-sound emitter associates a heard sound with its dead guard identity");
        Check(Get<Sound>(outside,"lastHeardSound")==null,"The real hearing dispatch still excludes guards outside the sound radius");
        Check(coordinator.AcceptedBodyReportCount==0&&coordinator.KnownIncidentCount==0,"An actual emitted death sound alone cannot confirm a body or raise BODY FOUND");
        source.transform.position+=Vector3.right*5f;
        Check(heard.pos==emittedPosition,"Moving the actual dead emitter preserves the original heard sound snapshot");
        audio.Stop();audio.clip=null;Object.DestroyImmediate(clip);
        foreach(var go in extras)if(go!=null)Object.DestroyImmediate(go);
        extras.Clear();Fixture("Cleanup");
    }
}
