using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Copy into Assets/Editor in the isolated project prepared by
// Tools/prepare_mission_design_validation.py. Never run against a player profile.
public static class PaperTrailGameplayValidation
{
    const BindingFlags Private = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly List<string> results = new List<string>();
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static double deadline;
    static bool entered, finishing;
    static readonly List<string> runtimeErrors = new List<string>();

    public static void Run()
    {
        CampaignProgressionManager.UseValidationProfile(
            Path.Combine(Path.GetTempPath(), "ltahmed-patrol-" + Guid.NewGuid().ToString("N")), "PaperTrailGameplay");
        EditorSceneManager.OpenScene("Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity");
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.playModeStateChanged += Changed;
        EditorApplication.update += Tick;
        Application.logMessageReceived += Log;
        deadline = EditorApplication.timeSinceStartup + 900;
        routines.Push(Tests());
        EditorApplication.isPlaying = true;
    }

    static void Changed(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        entered = true;
        deadline = EditorApplication.timeSinceStartup + 240;
        Application.runInBackground = true;
        new GameObject("Paper Trail gameplay validation").AddComponent<ControlLayoutValidationDriver>().run = Step;
    }

    static void Tick()
    {
        if (finishing) return;
        if (EditorApplication.timeSinceStartup > deadline) { Finish(new Exception("Validation timed out")); return; }
        if (entered && EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate();
    }

    static void Step()
    {
        if (finishing) return;
        try
        {
            while (routines.Count > 0)
            {
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                if (routine.Current is IEnumerator child) { routines.Push(child); continue; }
                return;
            }
            Finish(null);
        }
        catch (Exception e) { Finish(e); }
    }

    static void Check(bool condition, string message)
    {
        results.Add((condition ? "PASS: " : "FAIL: ") + message);
        Debug.Log(results[results.Count - 1]);
        if (!condition) throw new Exception(message);
    }

    static IEnumerator Wait(float seconds)
    {
        double until = EditorApplication.timeSinceStartup + seconds;
        while (EditorApplication.timeSinceStartup < until) yield return null;
    }

    static void Log(string message, string stack, LogType type)
    {
        if (Application.isPlaying && (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) &&
            stack.Contains("Assets/") && !stack.Contains("Assets/Editor/")) runtimeErrors.Add(message + "\n" + stack);
    }

    static void Finish(Exception failure)
    {
        if (finishing) return;
        finishing = true;
        if (runtimeErrors.Count > 0) failure = new Exception(string.Join("\n", runtimeErrors) + "\n" + failure);
        File.WriteAllText("/private/tmp/lt-ahmed-paper-gameplay-result.txt", string.Join("\n", results) + "\n" +
            (failure == null ? "PASS: " + results.Count(r => r.StartsWith("PASS: ")) + " native gameplay checks" : "FAIL: " + failure));
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= Changed;
        Application.logMessageReceived -= Log;
        CampaignProgressionManager.ClearValidationProfile();
        EditorApplication.Exit(failure == null ? 0 : 1);
    }

    static LineRenderer Trail(ArrowTrigger arrow) => (LineRenderer)typeof(ArrowTrigger)
        .GetField("lineRenderer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(arrow);

    static void Warp(PlayerScript player, Vector3 position)
    {
        var agent = player.GetComponent<NavMeshAgent>();
        Check(NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas) && agent.Warp(hit.position),
            "Player can reach " + position);
        Physics.SyncTransforms();
    }

    static IEnumerator Tests()
    {
        yield return Wait(.5f);
        var player = Object.FindFirstObjectByType<PlayerScript>(FindObjectsInactive.Include);
        var manager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        typeof(MissionDesignValidation).GetField("missionId", Private).SetValue(null, "LTA_001");
        typeof(MissionDesignValidation).GetMethod("Prepare", Private).Invoke(null, new object[] { manager, player });
        yield return Wait(.5f);
        var flow = manager.authoredMission;
        Check(flow != null && flow.Initialized && flow.CanAct, "Saved Paper Trail mission initializes");
        var arrow = flow.extraction.GetComponent<ArrowTrigger>();
        Check(!arrow.enabled && !flow.extraction.Available && Trail(arrow) == null,
            "No extraction trail before all operators are eliminated; legacy trigger stays disabled");
        var guards = flow.stages.Single(s => s.required).actors;
        Check(guards.Length == 8, "Saved mission retains all eight assigned guards");
        var indexField = typeof(NPCController).GetField("currentWaypointIndex", BindingFlags.Instance | BindingFlags.NonPublic);
        var pointField = typeof(NPCController).GetField("currentWaypoint", BindingFlags.Instance | BindingFlags.NonPublic);
        var chooseNext = typeof(NPCController).GetMethod("SetNextWaypointIndex", BindingFlags.Instance | BindingFlags.NonPublic);
        var randomState = UnityEngine.Random.state;
        foreach (var guard in guards)
        {
            int originalIndex = (int)indexField.GetValue(guard);
            var originalPoint = pointField.GetValue(guard);
            bool advances = true;
            for (int attempt = 0; attempt < 32; attempt++)
            {
                int prior = (int)indexField.GetValue(guard);
                pointField.SetValue(guard, guard.waypoints[prior]);
                chooseNext.Invoke(guard, null);
                advances &= (int)indexField.GetValue(guard) != prior;
            }
            indexField.SetValue(guard, originalIndex);
            pointField.SetValue(guard, originalPoint);
            Check(advances, guard.name + " selects another waypoint after every idle stop");
        }
        UnityEngine.Random.state = randomState;
        var starts = guards.ToDictionary(g => g, g => g.transform.position);
        var travelled = guards.ToDictionary(g => g, g => 0f);
        var previous = new Dictionary<NPCController, Vector3>(starts);
        foreach (var guard in guards)
        {
            guard.SetInvestigationPaused(false);
            guard.enabled = true;
            Check(guard.waypoints.Length >= 2 && guard.GetComponent<NavMeshAgent>().isOnNavMesh,
                guard.name + " has an assigned route and starts on navigation");
        }
        Time.timeScale = 4f;
        float until = Time.time + 45f;
        while (Time.time < until)
        {
            foreach (var guard in guards)
            {
                travelled[guard] += Vector3.Distance(previous[guard], guard.transform.position);
                previous[guard] = guard.transform.position;
            }
            yield return null;
        }
        Time.timeScale = 1f;
        foreach (var guard in guards)
        {
            var agent = guard.GetComponent<NavMeshAgent>();
            results.Add("PATROL: " + guard.name + " travel=" + travelled[guard] + " state=" + guard.enemyState +
                " stopped=" + agent.isStopped + " path=" + agent.hasPath + " remaining=" + agent.remainingDistance +
                " position=" + guard.transform.position + " destination=" + agent.destination);
        }
        foreach (var guard in guards)
        {
            Check(travelled[guard] > 2f, guard.name + " actively patrols: travelled " + travelled[guard].ToString("F2") + "m");
            guard.SetInvestigationPaused(true);
            guard.enabled = false;
        }
        for (int i = 0; i < guards.Length; i++)
        {
            typeof(MissionDesignValidation).GetMethod("Kill", Private).Invoke(null, new object[] { guards[i] });
            yield return null;
            if (i < guards.Length - 1) Check(!flow.extraction.Available, "Extraction remains locked with operators alive");
        }
        yield return Wait(.4f);
        Check(flow.RequirementsSatisfied && flow.extraction.Available && !manager.MissionEnded,
            "Last confirmed operator death unlocks extraction without ending the mission");
        var trail = Trail(arrow);
        Check(trail != null && trail.enabled && trail.positionCount >= 2 && !arrow.enabled,
            "Extraction gate displays a route with the legacy trigger disabled");
        Vector3 priorStart = trail.GetPosition(0);
        Warp(player, guards[0].transform.position);
        yield return Wait(.4f);
        Check(trail.enabled && Vector3.Distance(trail.GetPosition(0), priorStart) > 2f,
            "Route updates when the joystick-controlled player changes position");
        Check(NavMesh.SamplePosition(player.transform.position, out var source, 2f, NavMesh.AllAreas) &&
            Vector3.Distance(trail.GetPosition(0), source.position + Vector3.up * .08f) < .2f,
            "Trail begins at the player above the floor");
        Check(NavMesh.SamplePosition(arrow.transform.position, out var destination, 4f, NavMesh.AllAreas) &&
            Vector3.Distance(trail.GetPosition(trail.positionCount - 1), destination.position + Vector3.up * .08f) < .2f,
            "Trail ends at the walkable point beneath the extraction arrow");
        int instance = trail.GetInstanceID();
        flow.extraction.enabled = false;
        Check(!trail.enabled && trail.positionCount == 0, "Disabling extraction clears its route");
        flow.extraction.enabled = true;
        yield return Wait(.3f);
        Check(Trail(arrow).enabled && Trail(arrow).GetInstanceID() == instance, "Re-enabling extraction reuses its route renderer");
        Warp(player, arrow.transform.position);
        yield return Wait(.4f);
        if (!manager.MissionSucceeded) flow.TryExtract(flow.extraction, player);
        yield return null;
        Check(manager.MissionSucceeded && manager.SuccessSaved, "Reaching the arrow completes and saves the mission");
        Check(!trail.enabled && trail.positionCount == 0, "Successful extraction clears the trail");
    }
}
