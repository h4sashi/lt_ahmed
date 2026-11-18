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

public static class NearbyGuardAlertValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly List<GameObject> extras = new List<GameObject>();
    static readonly List<string> results = new List<string>();
    static string error;
    static double deadline;
    static NPCController source;
    static PlayerScript player;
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
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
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
        File.WriteAllText("/private/tmp/lt-ahmed-nearby-alert-result.txt", (status == 0 ? "PASS: " : "FAIL: ") +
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
    static IEnumerator Setup()
    {
        foreach (var coordinator in Object.FindObjectsByType<GuardAlertCoordinator>(FindObjectsSortMode.None))
            Object.DestroyImmediate(coordinator.gameObject);
        foreach (var go in extras) if (go != null) Object.DestroyImmediate(go);
        extras.Clear(); Fixture("Cleanup"); Fixture("Setup", true, true, false);
        source = Field<NPCController>("enemy"); player = Field<PlayerScript>("player");
        yield return null;
        var policy = GuardAlertCoordinator.For(source);
        Set(policy, "escalation", GuardEscalation.NearbyResponse);
        Set(policy, "postSearchBehaviour", GuardPostSearchBehaviour.NormalPatrol);
        Set(policy, "searchDuration", 30f);
        Set(policy, "maxResponders", 1); Set(policy, "maxRespondersPerIncident", 1);
        Set(policy, "searchDuration", 5f);
        player.enabled = false;
        Set(source, "bodyViewDistance", 0f); Set(source, "nearbyAlertRadius", 10f);
        Set(source, "nextTimeToFire", Time.time + 1000);
        source.GetComponent<NavMeshAgent>().stoppingDistance = .2f;
        Time.timeScale = 4;
    }
    static NPCController Guard(Vector3 position)
    {
        var go = Object.Instantiate(source.gameObject, position, Quaternion.identity); extras.Add(go);
        var guard = go.GetComponent<NPCController>();
        var waypoint = Extra("Recruit's original waypoint").AddComponent<Waypoint>();
        waypoint.transform.position = position + Vector3.forward * 5;
        waypoint.idleDuration = 100;
        guard.waypoints = new[] {waypoint};
        guard.isFiring = false; // A late fixture clone must not inherit its source's live public combat flag.
        Set(guard, "bodyViewDistance", 0f); Set(guard, "nearbyAlertRadius", 10f);
        Set(guard, "nextTimeToFire", Time.time + 1000);
        return guard;
    }
    static void Confirm()
    {
        source.DetectedPlayer(true);
        Call(source, "SwitchToShooting");
    }
    static IEnumerator Tests()
    {
        yield return null; Fixture("SetupNavigation");
        yield return Setup();
        var near = Guard(new Vector3(3, 0, 0)); var far = Guard(new Vector3(6, 0, 0)); var outside = Guard(new Vector3(12, 0, 0));
        yield return null;
        Check(NPCController.allNPCs.Contains(source) && NPCController.allNPCs.Contains(near) &&
            NPCController.allNPCs.Distinct().Count() == NPCController.allNPCs.Count,
            "The active guard registry includes every enabled guard exactly once");
        Vector3 report = player.transform.position;
        Confirm();
        Check(near.enemyState == EnemyState.RespondingToPlayerAlert && near.IsRespondingToPlayerAlert &&
            !far.IsRespondingToPlayerAlert && !outside.IsRespondingToPlayerAlert,
            "A confirmed sighting recruits only the nearest available guard within range");
        Check(Vector3.Distance(far.GetComponent<NavMeshAgent>().destination, far.waypoints[0].transform.position) < .1f,
            "Reachability checks do not overwrite an unselected guard's patrol movement");
        Check(Mathf.Approximately(near.GetComponent<NavMeshAgent>().speed, near.chaseSpeed) &&
            Vector3.Distance(near.GetComponent<NavMeshAgent>().destination, report) < .1f,
            "The recruit approaches the reported position at existing chase speed without a sound reaction delay");
        source.DetectedPlayer(false); player.GetComponent<NavMeshAgent>().Warp(new Vector3(-10, 0, -10));
        yield return Wait(.2f);
        Check(Get<Vector3>(near, "investigationPosition") == report &&
            Vector3.Distance(near.GetComponent<NavMeshAgent>().destination, report) < .1f,
            "Moving an unseen Ahmed does not move the recruit's reported destination");
        near.RespondToSound(new Sound(new Vector3(10, 0, 10), 30, Sound.SoundType.Interesting));
        near.PatrolToDestination();
        Check(near.enemyState == EnemyState.RespondingToPlayerAlert && Get<Vector3>(near, "investigationPosition") == report,
            "Ordinary noise and patrol commands cannot override the confirmed player report");
        yield return Until(() => near.enemyState == EnemyState.Inspecting);
        yield return Until(() => near.enemyState == EnemyState.Patrol);
        Check(!near.IsRespondingToPlayerAlert && Get<Waypoint>(near, "currentWaypoint") == near.waypoints[0],
            "An unsuccessful manhunt physically returns to the recruit's original route");
        Check(!far.IsRespondingToPlayerAlert, "Finishing or repeating the source's combat state does not recruit extra guards");

        yield return Setup(); near = Guard(new Vector3(3, 0, 0)); far = Guard(new Vector3(6, 0, 0));
        yield return null; Confirm();
        Check(near.IsRespondingToPlayerAlert, "The nearest recruit receives a fresh encounter report");
        Set(near, "nextTimeToFire", Time.time + 1000);
        near.DetectedPlayer(true); yield return null;
        Check(near.enemyState == EnemyState.ShootAtSight && near.isFiring,
            "The recruit's own sight of Ahmed immediately switches it into combat");
        Check(!far.IsRespondingToPlayerAlert, "The recruit does not relay the report into a chain alert");

        yield return Setup();
        var busy = Guard(new Vector3(2, 0, 0)); var disabled = Guard(new Vector3(3, 0, 0));
        var reserved = Guard(new Vector3(4, 0, 0)); var dead = Guard(new Vector3(5, 0, 0)); var cancelling = Guard(new Vector3(6, 0, 0));
        var available = Guard(new Vector3(7, 0, 0));
        yield return null;
        Call(busy, "SwitchToShooting"); disabled.enabled = false;
        Check(reserved.TryBeginExecution(), "An eligible guard can be reserved for an existing takedown");
        Check(cancelling.TryBeginExecution(), "A second guard can enter the existing execution reservation");
        cancelling.CancelExecution();
        dead.isDead = true; Confirm();
        Check(available.IsRespondingToPlayerAlert && !busy.IsRespondingToPlayerAlert && !reserved.IsRespondingToPlayerAlert &&
            !dead.IsRespondingToPlayerAlert && !cancelling.IsRespondingToPlayerAlert && !NPCController.allNPCs.Contains(disabled),
            "Combatants, disabled/dead guards, execution victims and pending execution restorations are excluded");
        disabled.enabled = true;
        Check(NPCController.allNPCs.Count(item => item == disabled) == 1, "Re-enabling a guard restores its registration without duplication");
        available.isDead = true; yield return null;
        Check(!available.IsRespondingToPlayerAlert && !available.GetComponent<NavMeshAgent>().enabled &&
            !NPCController.allNPCs.Contains(available), "A recruited guard's death stops its response and unregisters it");

        yield return Setup(); near = Guard(new Vector3(3, 0, 0)); yield return null;
        Set(source, "nearbyAlertRadius", 2f); Confirm();
        Check(!near.IsRespondingToPlayerAlert, "A guard outside the configured distance is not recruited");
        Set(source, "nearbyAlertRadius", 0f); Set(source, "nextNearbyAlertAttempt", Time.time - 1); Call(source, "TryAlertNearestGuard");
        Check(!near.IsRespondingToPlayerAlert, "Zero radius disables outgoing alerts");

        yield return Setup(); near = Guard(new Vector3(3, 0, 0)); yield return null;
        Set(source, "alertDuration", 1f); source.DetectedPlayer(true); yield return null;
        Check(source.enemyState == EnemyState.Alert && !near.IsRespondingToPlayerAlert,
            "An uncertain ordinary sighting does not recruit a guard before confirmation");
        yield return Until(() => near.IsRespondingToPlayerAlert);
        Check(source.enemyState == EnemyState.ShootAtSight, "The existing alert countdown recruits a guard when the sighting becomes confirmed");

        yield return Setup();
        Confirm();
        float nextAttempt = Get<float>(source, "nextNearbyAlertAttempt");
        near = Guard(new Vector3(3, 0, 0)); yield return null;
        Call(source, "TryAlertNearestGuard");
        Check(!near.IsRespondingToPlayerAlert && Get<float>(source, "nextNearbyAlertAttempt") == nextAttempt,
            "An empty-neighborhood retry is throttled rather than searched every frame");
        yield return Until(() => near.IsRespondingToPlayerAlert);
        Check(near.IsRespondingToPlayerAlert, "A guard that becomes available can be recruited on the next bounded retry");

        yield return Setup();
        source.GetComponent<NavMeshAgent>().Warp(new Vector3(14, 0, 0)); Set(source, "nearbyAlertRadius", 20f);
        var islandData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
            new List<NavMeshBuildSource> {new NavMeshBuildSource {shape = NavMeshBuildSourceShape.Box, size = new Vector3(8, .2f, 8),
                transform = Matrix4x4.TRS(new Vector3(30, -.1f, 0), Quaternion.identity, Vector3.one)}},
            new Bounds(new Vector3(30, 0, 0), new Vector3(10, 10, 10)), Vector3.zero, Quaternion.identity);
        var island = NavMesh.AddNavMeshData(islandData);
        var unreachable = Guard(new Vector3(30, 0, 0)); var reachable = Guard(new Vector3(-5, 0, 0));
        yield return null; Confirm();
        Check(!unreachable.IsRespondingToPlayerAlert && reachable.IsRespondingToPlayerAlert,
            "An unreachable nearer guard is skipped in favor of the nearest reachable recruit");
        Object.DestroyImmediate(unreachable.gameObject); NavMesh.RemoveNavMeshData(island);

        yield return Setup(); near = Guard(new Vector3(3, 0, 0)); yield return null;
        source.RespondToSound(new Sound(new Vector3(4, 0, 0), 20, Sound.SoundType.Interesting));
        Check(!near.IsRespondingToPlayerAlert, "Suspicious sound does not create a player alert");
        Call(source, "SwitchToShooting");
        Check(!near.IsRespondingToPlayerAlert, "An unseen target cannot be reported just because a combat state was entered");
        Confirm(); Vector3 before = near.GetComponent<NavMeshAgent>().destination;
        source.isDead = true; yield return null;
        Check(near.IsRespondingToPlayerAlert && Vector3.Distance(near.GetComponent<NavMeshAgent>().destination, before) < .1f,
            "The reporter's death does not replace or cancel the recruit's stored evidence");
        foreach (var go in extras) if (go != null) Object.DestroyImmediate(go);
        extras.Clear(); Fixture("Cleanup");
    }
}
