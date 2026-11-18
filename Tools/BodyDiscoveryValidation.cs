using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Uses the previous real-animation fixture; new perception cases include collider-free corpses.
public static class BodyDiscoveryValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly List<GameObject> extras = new List<GameObject>();
    static readonly List<string> results = new List<string>();
    static string error;
    static double deadline;
    static NPCController guard;
    static NavMeshAgent agent;
    static PlayerScript player;
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation)
        .GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation)
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    static GameObject Extra(string name)
    {
        var item = new GameObject(name); extras.Add(item); return item;
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message + "; state=" + guard.enemyState + ", pos=" + guard.transform.position);
        results.Add("PASS: " + message); Debug.Log(results.Last());
    }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 150;
        routines.Push(Tests()); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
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
        File.WriteAllText("/private/tmp/lt-ahmed-body-discovery-result.txt", (status == 0 ? "PASS: " : "FAIL: ") +
            results.Count(item => item.StartsWith("PASS: ")) + " checks\n" + string.Join("\n", results) + "\n");
        EditorApplication.update -= Tick; EditorApplication.Exit(status);
    }
    static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }
    static IEnumerator Until(Func<bool> condition, float seconds = 20f)
    {
        float until = Time.time + seconds;
        while (!condition())
        {
            if (Time.time > until) throw new Exception("Condition timed out; state=" + guard.enemyState + ", pos=" + guard.transform.position);
            yield return null;
        }
    }
    static IEnumerator Setup(bool perception = true)
    {
        foreach (var coordinator in Object.FindObjectsByType<GuardAlertCoordinator>(FindObjectsSortMode.None))
            Object.DestroyImmediate(coordinator.gameObject);
        foreach (var extra in extras) if (extra != null) Object.DestroyImmediate(extra);
        extras.Clear(); Fixture("Cleanup"); Fixture("Setup", true, true, false);
        guard = Field<NPCController>("enemy"); agent = guard.GetComponent<NavMeshAgent>(); player = Field<PlayerScript>("player");
        yield return null;
        var policy = GuardAlertCoordinator.For(guard);
        Set(policy, "escalation", GuardEscalation.LocalInvestigation);
        Set(policy, "postSearchBehaviour", GuardPostSearchBehaviour.NormalPatrol);
        Set(policy, "searchDuration", 30f);
        player.enabled = false;
        Time.timeScale = 2;
        Set(guard, "reactionDuration", 1.25f);
        Set(guard, "investigationSpeed", 2f);
        Set(guard, "inspectionDuration", 2f);
        Set(guard, "bodyViewDistance", perception ? 9f : 0f);
        agent.stoppingDistance = .2f;
        var eye = Extra("Explicit test eye"); eye.transform.SetParent(guard.transform, false); eye.transform.localPosition = Vector3.up * 1.5f;
        Set(guard, "perceptionOrigin", eye.transform);
    }
    static NPCController Body(Vector3 position)
    {
        var go = Extra("Collider-free body"); go.SetActive(false); go.transform.position = position;
        var body = go.AddComponent<NPCController>(); body.enabled = false; body.isDead = true;
        body.GetComponent<NavMeshAgent>().enabled = false;
        go.SetActive(true); NPCController.DeadBodies.Add(body);
        return body;
    }
    static Transform Point(Vector3 position)
    {
        var go = Extra("Inspection marker"); go.transform.position = position; return go.transform;
    }
    static void Hear(Vector3 position) => guard.RespondToSound(new Sound(position, 18.5f, Sound.SoundType.Interesting));
    static void Scan() { Physics.SyncTransforms(); Call(guard, "ScanBodies"); }
    static GameObject Wall()
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); extras.Add(wall);
        wall.transform.position = new Vector3(0, 1.5f, 2.5f); wall.transform.localScale = new Vector3(4, 3, .3f);
        return wall;
    }
    static IEnumerator Tests()
    {
        yield return null; Fixture("SetupNavigation");
        yield return Setup(false);
        int waypoint = Get<int>(guard, "currentWaypointIndex");
        Vector3 original = guard.transform.position;
        Hear(new Vector3(6, 0, 0));
        Check(guard.enemyState == EnemyState.ReactingToSound && agent.isStopped && !agent.hasPath,
            "Suspicious sound enters a stationary reaction before requesting an approach path");
        yield return Wait(.5f);
        Check(guard.enemyState == EnemyState.ReactingToSound && Vector3.Distance(original, guard.transform.position) < .05f &&
            Get<int>(guard, "currentWaypointIndex") == waypoint, "Reaction freezes patrol progress and prevents movement");
        yield return Until(() => guard.enemyState == EnemyState.SoundDetected);
        Check(Mathf.Approximately(agent.speed, 2f), "Approach uses the configurable investigation speed");
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(Get<int>(guard, "currentWaypointIndex") == waypoint, "Delayed investigation still resumes the original patrol target");

        float pickup = GuardResponseTiming.PickupSeconds(player.Carry, out float length, out float speed);
        Check(pickup > 0f && Mathf.Abs(pickup - length / speed) < .001f, "Pickup estimate reads the actual imported clip and existing playback rate");
        results.Add($"MEASURED PICKUP: {length:F3}s / {speed:F2}x = {pickup:F3}s");
        MeasureSavedLayout(pickup);

        yield return Setup();agent.isStopped=true;guard.transform.rotation=Quaternion.identity;
        Set(guard,"perceptionOrigin",null);
        var head=guard.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
        var lowBody=Body(new Vector3(0,0,5));
        Check(head!=null&&head.position.y>lowBody.transform.position.y+.5f,
            "An unassigned perception origin falls back to a real humanoid head above the fallen body");
        Scan();
        Check(guard.LastDiscoveredBody==lowBody&&Mathf.Abs(agent.destination.y-lowBody.transform.position.y)<.5f,
            "A downward head-to-body sightline discovers the body while navigation targets its ground position");
        yield return Until(()=>guard.enemyState==EnemyState.Inspecting);
        Check(Vector3.Distance(guard.transform.position,lowBody.transform.position)<1f,
            "The guard physically approaches the fallen body without moving toward the head-height sight origin");

        yield return Setup(); agent.isStopped = true; guard.transform.rotation = Quaternion.identity;
        var corpse = Body(new Vector3(0, 0, 5));
        int discoveries = 0; Vector3 report = Vector3.zero;
        guard.BodyDiscovered += (body, position) => { discoveries++; report = position; };
        var wall = Wall(); Scan();
        Check(discoveries == 0 && guard.LastDiscoveredBody == null, "Solid cover blocks a collider-free corpse without any prior sound");
        Object.DestroyImmediate(wall);
        guard.transform.rotation = Quaternion.Euler(0, 180, 0); Scan();
        Check(discoveries == 0, "A body outside the horizontal viewing angle remains undiscovered");
        guard.transform.rotation = Quaternion.identity; corpse.transform.position = new Vector3(0, 0, 11); Scan();
        Check(discoveries == 0, "A body outside visual range remains undiscovered");
        corpse.transform.position = new Vector3(0, 0, 5); Scan();
        Check(discoveries == 1 && guard.LastDiscoveredBody == corpse && report == corpse.transform.position &&
            guard.enemyState == EnemyState.SoundDetected && !guard.heardSomething,
            "An exposed unheard body raises local discovery with a position snapshot and bypasses sound delay");
        Scan(); Check(discoveries == 1, "Repeated sight of a stationary body does not repeat discovery or restart inspection");
        Set(guard, "bodyViewDistance", 0f); corpse.transform.position = new Vector3(-5, 0, 5);
        yield return Wait(.2f);
        Check(guard.LastBodyDiscoveryPosition == report && Vector3.Distance(agent.destination, report) < .1f,
            "Unseen body relocation cannot move the guard's last observed destination");
        Set(guard, "bodyViewDistance", 9f); guard.transform.rotation = Quaternion.LookRotation(corpse.transform.position - guard.transform.position); Scan();
        Check(discoveries == 2 && guard.LastBodyDiscoveryPosition == corpse.transform.position,
            "A later visible relocation is new local evidence");
        Object.DestroyImmediate(corpse.gameObject); Scan();
        Check(!NPCController.DeadBodies.Contains(corpse), "Destroyed bodies leave the existing registry without missing-reference errors");

        yield return Setup(); agent.isStopped = true; guard.transform.rotation = Quaternion.identity;
        var realObject = Object.Instantiate(guard.gameObject, new Vector3(0, 0, 5), Quaternion.identity); extras.Add(realObject);
        var realBody = realObject.GetComponent<NPCController>(); realBody.waypoints = new Waypoint[0];
        yield return null;
        Check(realBody.TryBeginExecution() && realBody.CompleteExecution(false), "The existing real humanoid death path completes");
        guard.transform.rotation = Quaternion.identity; Scan();
        Check(guard.LastDiscoveredBody == realBody && realObject.GetComponentsInChildren<Collider>().All(item => !item.enabled),
            "Cached humanoid body bones are discoverable after all corpse colliders are disabled");

        // Optional points form a finite local detour; no point changes the patrol array.
        yield return Setup(false);
        Waypoint[] originalRoute = guard.waypoints;
        Transform far = Point(new Vector3(12, 0, 10));
        Transform unreachable = Point(new Vector3(4, 5, 0));
        Transform first = Point(new Vector3(4, 0, 3));
        Transform second = Point(new Vector3(1, 0, 3));
        Set(guard, "inspectionPoints", new[] {null, far, unreachable, first, second});
        Set(guard, "maxInspectionPoints", 2);
        Hear(new Vector3(4, 0, 0));
        yield return Until(() => guard.enemyState == EnemyState.Inspecting);
        yield return Until(() => guard.enemyState == EnemyState.SoundDetected && Vector3.Distance(agent.destination, first.position) < .1f);
        Check(ReferenceEquals(guard.waypoints, originalRoute), "Missing, distant and unreachable markers are skipped without altering the authored patrol array");
        agent.enabled = false; guard.enabled = false; yield return Wait(.1f);
        agent.enabled = true; guard.enabled = true; yield return Wait(.2f);
        Check(Vector3.Distance(agent.destination, first.position) < .1f, "Pause restores the current inspection leg rather than the original incident leg");
        Object.DestroyImmediate(first.gameObject);
        yield return Until(() => guard.enemyState == EnemyState.SoundDetected && Vector3.Distance(agent.destination, second.position) < .1f);
        Check(Get<int>(guard, "visitedInspectionPoints") == 2, "The next local marker is visited once after a marker reference is removed");
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(ReferenceEquals(guard.waypoints, originalRoute), "A finite inspection route physically returns to the original patrol");

        yield return Setup(false);
        Set(guard, "inspectionPoints", null);
        Hear(new Vector3(3, 0, 0));
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(guard.LastDiscoveredBody == null, "A missing inspection array safely retains the original sound-only behavior");

        yield return Setup(false);
        Set(guard, "inspectionPoints", new[] {Point(new Vector3(4, 0, 3)), Point(new Vector3(1, 0, 3))});
        Set(guard, "maxInspectionPoints", 1);
        Hear(new Vector3(4, 0, 0));
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(Get<int>(guard, "visitedInspectionPoints") == 1, "The per-incident marker budget limits extra path requests");

        // A marker behind ordinary cover can expose a body that the original route did not reveal.
        yield return Setup();
        corpse = Body(new Vector3(0, 0, 5)); wall = Wall();
        Set(guard, "inspectionPoints", new[] {Point(new Vector3(4, 0, 4)), Point(new Vector3(0, 0, 4))});
        Hear(new Vector3(5, 0, 0));
        Check(guard.LastDiscoveredBody == null, "A body behind cover is not discovered from incident knowledge alone");
        yield return Until(() => guard.LastDiscoveredBody == corpse, 30);
        Check(guard.LastBodyDiscoveryPosition == corpse.transform.position, "Reaching a local inspection route and turning exposes a previously occluded body");

        // Hostile witnessing uses the actual attack and the existing FOV callback, not body knowledge.
        yield return Setup(false);
        var witnessObject = Object.Instantiate(guard.gameObject, new Vector3(0, 0, -4), Quaternion.identity); extras.Add(witnessObject);
        var witness = witnessObject.GetComponent<NPCController>(); witness.waypoints = new Waypoint[0];
        Set(witness, "reactionDuration", 10f); Set(witness, "bodyViewDistance", 0f);
        yield return null;
        var targetCollider = player.gameObject.AddComponent<SphereCollider>();
        player.gameObject.layer = LayerMask.NameToLayer("Player");
        var fov = witnessObject.AddComponent<FieldOfView>(); fov.enabled = false;
        fov.fovMesh = witnessObject.AddComponent<MeshFilter>(); fov.targetMask = 1 << player.gameObject.layer;
        fov.obstacleMask = 1 << 0; fov.viewRadius = 5; fov.viewAngle = 110;
        witness.RespondToSound(new Sound(new Vector3(5, 0, -4), 18.5f, Sound.SoundType.Interesting));
        Check(witness.enemyState == EnemyState.ReactingToSound, "Witness starts in the configurable suspicious-sound reaction");
        player.enabled = true; Set(player, "enableTakedownCamera", false);
        Check(player.TryBeginRearAttack(guard), "The actual existing takedown starts within a nearby witness's view");
        Set(witness, "nextTimeToFire", Time.time + 100);
        Physics.SyncTransforms(); Call(fov, "FindPlayer"); yield return null;
        Check(witness.enemyState == EnemyState.ShootAtSight && witness.isFiring && witness.GetComponent<NavMeshAgent>().isStopped,
            "Seeing the killing immediately pre-empts the sound reaction, without waiting for its timer");
        player.enabled = false; Object.DestroyImmediate(targetCollider);

        // Real pickup and physical relocation against an 8m sound-only approach.
        yield return Setup(false);
        witnessObject = Object.Instantiate(guard.gameObject, new Vector3(8, 0, 0), Quaternion.identity); extras.Add(witnessObject);
        witness = witnessObject.GetComponent<NPCController>(); witness.waypoints = new Waypoint[0];
        Set(witness, "reactionDuration", 1.25f); Set(witness, "investigationSpeed", 2f); Set(witness, "bodyViewDistance", 0f);
        yield return null;
        player.enabled = true; Set(player, "enableTakedownCamera", false);
        Set(player.Carry, "enableCarryCamera", false);
        Check(player.TryBeginRearAttack(guard), "Timing fixture starts the real takedown before body pickup");
        yield return Until(() => !player.IsAttacking);
        Vector3 soundPosition = guard.transform.position;
        witness.RespondToSound(new Sound(soundPosition, 18.5f, Sound.SoundType.Interesting));
        float beganPickup = Time.time;
        Check(player.Carry.TryPickup(guard), "The actual existing pickup animation starts alongside a sound-only approach");
        yield return Until(() => player.Carry.Phase == BodyCarry.CarryPhase.Carrying);
        float finishedPickup = Time.time;
        Check(witness.enemyState == EnemyState.SoundDetected && player.Carry.CarriedBody == guard,
            "Ahmed finishes the real pickup before the 8m responding guard arrives with starting settings");
        Vector3 escapeStart = player.transform.position;
        var playerAgent = player.GetComponent<NavMeshAgent>();
        playerAgent.speed = player.Carry.MoveSpeed; playerAgent.isStopped = false;
        playerAgent.SetDestination(escapeStart + Vector3.back * 5f);
        yield return Until(() => witness.enemyState == EnemyState.Inspecting);
        float escaped = Vector3.Distance(player.transform.position, escapeStart);
        Check(escaped > 1f && player.Carry.IsActive &&
            Get<Vector3>(witness, "investigationPosition") == soundPosition,
            "The remaining interval permits physical body relocation while the guard still approaches the original sound");
        results.Add($"MEASURED INTEGRATION: real pickup {finishedPickup - beganPickup:F3}s; " +
            $"guard arrived {Time.time - finishedPickup:F3}s after pickup; carried relocation {escaped:F3}m. " +
            "Sound-only fixture: visual pre-emption disabled; no safety guarantee.");
        player.Carry.Cancel();

        yield return Setup();
        corpse = Body(new Vector3(0, 0, 5)); agent.isStopped = true;
        Set(guard, "bodyScanInterval", 1f); Set(guard, "bodyScanTimer", .8f);
        guard.transform.rotation = Quaternion.identity;
        yield return Wait(.25f);
        Check(guard.LastDiscoveredBody == null, "Body perception is scheduled rather than performed every frame");
        yield return Until(() => guard.LastDiscoveredBody == corpse);
        Check(guard.LastDiscoveredBody == corpse, "The scheduled registry scan detects visible evidence without an audio event");
        foreach (var extra in extras) if (extra != null) Object.DestroyImmediate(extra);
        extras.Clear(); Fixture("Cleanup");
    }

    static void MeasureSavedLayout(float pickup)
    {
        var data = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Scenes/AORTIC ARSENAL/NavMesh-Environment.asset");
        var instance = NavMesh.AddNavMeshData(data, new Vector3(60.3f, -.7f, -90.5f), Quaternion.identity);
        var snapshot = JsonUtility.FromJson<AorticCameraValidation.Snapshot>(File.ReadAllText("Assets/Fixtures/AorticArsenal.json"));
        var filter = new NavMeshQueryFilter {agentTypeID = 0, areaMask = NavMesh.AllAreas};
        var path = new NavMeshPath(); float closest = float.PositiveInfinity; string pair = "";
        foreach (var from in snapshot.actors.Where(item => !item.player))
        foreach (var to in snapshot.actors.Where(item => !item.player && item != from))
        {
            if (Vector3.Distance(from.position, to.position) > 18.5f ||
                !NavMesh.SamplePosition(from.position, out NavMeshHit a, 2f, filter) ||
                !NavMesh.SamplePosition(to.position, out NavMeshHit b, 2f, filter) ||
                !NavMesh.CalculatePath(a.position, b.position, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                continue;
            float distance = GuardResponseTiming.PathLength(path);
            if (distance < closest) { closest = distance; pair = from.name + " / " + to.name; }
        }
        NavMesh.RemoveNavMeshData(instance);
        Check(!float.IsInfinity(closest) && closest > 0, "Typical nearby response is measured on the saved level's real NavMesh");
        float remaining = 1.25f + closest / 2f - pickup;
        results.Add($"MEASURED LEVEL: {pair}; {closest:F3}m path; 1.25s + path / 2m/s - pickup = {remaining:F3}s after pickup.");
        Check(remaining > 0f, "Starting sound timing gives this measured close pair a positive pickup remainder; sight can still pre-empt it");
        Check(1.25f + 1f / 2f - pickup < 0f, "A very close guard can still arrive before pickup; the timing formula provides no universal safe window");
    }
}
