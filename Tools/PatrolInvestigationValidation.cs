using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Runs only in the disposable fixture prepared by prepare_patrol_investigation_validation.py.
public static class PatrolInvestigationValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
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
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message + "; state=" + guard.enemyState + ", stopped=" + agent.isStopped + ", velocity=" + agent.velocity + ", delta=" + Time.deltaTime);
        results.Add("PASS: " + message);
        Debug.Log(results[results.Count - 1]);
    }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
        routines.Push(Tests());
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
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
        File.WriteAllText("/private/tmp/lt-ahmed-patrol-investigation-result.txt",
            (status == 0 ? "PASS" : "FAIL") + ": " + results.Count + " checks\n" + string.Join("\n", results) + "\n");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(status);
    }
    static IEnumerator Wait(float duration)
    {
        float until = Time.time + duration;
        while (Time.time < until) yield return null;
    }
    static IEnumerator Until(Func<bool> condition, float timeout = 12f)
    {
        float until = Time.time + timeout;
        while (!condition())
        {
            if (Time.time > until) throw new Exception("Condition timed out; state=" + guard.enemyState +
                ", position=" + agent.transform.position + ", destination=" + agent.destination +
                ", distance=" + agent.remainingDistance + ", hasPath=" + agent.hasPath);
            yield return null;
        }
    }
    static IEnumerator Setup(bool stationary = false)
    {
        foreach (var coordinator in Object.FindObjectsByType<GuardAlertCoordinator>(FindObjectsSortMode.None))
            Object.DestroyImmediate(coordinator.gameObject);
        Fixture("Cleanup");
        Fixture("Setup", true, true, stationary);
        guard = Field<NPCController>("enemy"); agent = guard.GetComponent<NavMeshAgent>();
        player = Field<PlayerScript>("player");
        yield return null;
        var policy = GuardAlertCoordinator.For(guard);
        Set(policy, "escalation", GuardEscalation.LocalInvestigation);
        Set(policy, "postSearchBehaviour", GuardPostSearchBehaviour.NormalPatrol);
        Set(policy, "searchDuration", 30f);
        player.enabled = false;
        Set(guard, "reactionDuration", 0f); // Prior flow regression; new perception/timing have a separate suite.
        Set(guard, "bodyViewDistance", 0f);
        Set(guard, "investigationSpeed", 4.1f);
        Set(guard, "inspectionDuration", 2f);
        agent.stoppingDistance = .2f;
        Time.timeScale = 4;
    }
    static void Hear(Vector3 position) => guard.RespondToSound(new Sound(position, 10, Sound.SoundType.Interesting));
    static IEnumerator Tests()
    {
        yield return null;
        Fixture("SetupNavigation");
        yield return Setup();
        var originalWaypoint = Get<Waypoint>(guard, "currentWaypoint");
        int originalIndex = Get<int>(guard, "currentWaypointIndex");
        var corpse = new GameObject("Dead enemy sound emitter");
        corpse.transform.position = new Vector3(4, 0, 0);
        var audio = corpse.AddComponent<AudioSource>();
        audio.clip = AudioClip.Create("Fixture death sound", 4410, 1, 44100, false);
        var emitter = corpse.AddComponent<TriggerSound>();
        Set(emitter, "source", audio); Set(emitter, "soundType", Sound.SoundType.Interesting);
        emitter.soundRange = 5;
        var otherObject = Object.Instantiate(guard.gameObject, new Vector3(11, 0, 0), Quaternion.identity);
        var other = otherObject.GetComponent<NPCController>();
        var otherWaypoint = new GameObject("Other original route").AddComponent<Waypoint>();
        otherWaypoint.transform.position = new Vector3(11, 0, 8);
        other.waypoints = new[] {otherWaypoint};
        yield return null;
        Physics.SyncTransforms();
        emitter.PlaySound();
        Check(guard.enemyState == EnemyState.SoundDetected && other.enemyState == EnemyState.Patrol,
            "Existing death audio and overlap-sphere range reach only the nearby guard");
        Vector3 originalSound = corpse.transform.position;
        corpse.transform.position = new Vector3(-8, 0, 0);
        yield return Wait(.15f);
        Check(Get<Vector3>(guard, "investigationPosition") == originalSound &&
            Vector3.Distance(agent.destination, originalSound) < .1f,
            "Moving the corpse leaves both the recorded sound and approach destination unchanged");
        guard.PatrolToDestination();
        yield return Wait(.15f);
        Check(guard.enemyState == EnemyState.SoundDetected && Vector3.Distance(agent.destination, originalSound) < .1f &&
            Get<int>(guard, "currentWaypointIndex") == originalIndex,
            "Patrol updates and public patrol commands cannot override investigation or advance its waypoint");
        yield return Until(() => guard.enemyState == EnemyState.Inspecting);
        yield return Wait(.08f);
        Check(agent.isStopped && agent.velocity.magnitude < .2f, "The guard stops and inspects the sound location");
        yield return Until(() => guard.enemyState == EnemyState.ReturningToPatrol);
        Check(Get<Waypoint>(guard, "currentWaypoint") == originalWaypoint, "Return prefers the interrupted waypoint");
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(Vector3.Distance(guard.transform.position, originalWaypoint.transform.position) < .5f && !guard.heardSomething,
            "The guard physically rejoins its original route and clears hearing state");
        Check(other.enemyState == EnemyState.Patrol, "Finishing an investigation does not reset another guard");
        Object.DestroyImmediate(otherObject); Object.DestroyImmediate(otherWaypoint.gameObject);
        Object.DestroyImmediate(audio.clip); Object.DestroyImmediate(corpse);

        // Test both sides of the existing collider-based hearing boundary with a real guard.
        yield return Setup();
        agent.Warp(Vector3.zero);
        Physics.SyncTransforms();
        Sounds.MakeSound(new Sound(new Vector3(5.6f, 0, 0), 5, Sound.SoundType.Interesting));
        Check(guard.enemyState == EnemyState.Patrol, "A guard collider beyond hearing range does not react");
        Sounds.MakeSound(new Sound(new Vector3(4.4f, 0, 0), 5, Sound.SoundType.Danger));
        Check(guard.enemyState == EnemyState.SoundDetected, "A guard inside hearing range investigates legacy Danger audio too");

        // Investigation during waypoint idle preserves elapsed dwell time.
        yield return Setup();
        agent.Warp(guard.waypoints[0].transform.position);
        yield return Until(() => Get<bool>(guard, "isIdling"));
        Set(guard, "idleTimer", 1.25f);
        Hear(new Vector3(4, 0, 4));
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(Get<bool>(guard, "isIdling") && Get<float>(guard, "idleTimer") >= 1.25f &&
            Get<float>(guard, "idleTimer") < 2f, "Interrupted waypoint idle progress resumes after returning");

        // Reject an island even though SamplePosition succeeds there.
        yield return Setup();
        var islandData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
            new List<NavMeshBuildSource> {new NavMeshBuildSource {shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(10, .2f, 10), transform = Matrix4x4.TRS(new Vector3(30, -.1f, 0), Quaternion.identity, Vector3.one)}},
            new Bounds(new Vector3(30, 0, 0), new Vector3(12, 10, 12)), Vector3.zero, Quaternion.identity);
        var island = NavMesh.AddNavMeshData(islandData);
        Hear(new Vector3(30, 0, 0));
        Check(guard.enemyState == EnemyState.ReturningToPatrol && !guard.heardSomething,
            "An unreachable sound on another NavMesh island immediately returns to the route");
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        var fallback = new GameObject("Reachable route fallback").AddComponent<Waypoint>();
        fallback.transform.position = new Vector3(0, 0, -4); fallback.idleDuration = 100;
        var first = guard.waypoints[0];
        guard.waypoints = new[] {first, fallback};
        Hear(new Vector3(3, 0, 0)); first.transform.position = new Vector3(30, 0, 0);
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(Get<Waypoint>(guard, "currentWaypoint") == fallback, "An unreachable saved waypoint falls back within the original route array");
        Object.DestroyImmediate(fallback.gameObject);
        NavMesh.RemoveNavMeshData(island);

        yield return Setup();
        var blocker = new GameObject("Other waypoint owner");
        guard.waypoints[0].OnNPCDeath(guard);
        guard.waypoints[0].Occupy(blocker);
        Hear(new Vector3(3, 0, 0));
        yield return Until(() => guard.enemyState == EnemyState.ReturningToPatrol);
        yield return Wait(.3f);
        Check(agent.isStopped && guard.waypoints[0].GetVisitingNPC() == blocker,
            "No reachable free route point makes the guard wait without releasing another guard's reservation");
        guard.waypoints[0].Release();
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(guard.waypoints[0].GetVisitingNPC() == guard.gameObject, "A waiting guard retries and rejoins when its route becomes available");
        Object.DestroyImmediate(blocker);

        yield return Setup();
        Set(guard, "investigationTravelTimeout", .3f);
        Hear(new Vector3(10, 0, 0)); agent.speed = 0;
        yield return Wait(.5f);
        Check(guard.enemyState == EnemyState.ReturningToPatrol, "A stalled investigation is bounded by the travel timeout");

        yield return Setup();
        Hear(new Vector3(7, 0, 0));
        Vector3 soundBeforePause = Get<Vector3>(guard, "investigationPosition");
        agent.enabled = false; guard.enabled = false;
        yield return Wait(.1f);
        agent.enabled = true; guard.enabled = true;
        yield return Wait(.2f);
        Check(guard.enemyState == EnemyState.SoundDetected && agent.hasPath && !agent.isStopped &&
            Vector3.Distance(agent.destination, soundBeforePause) < .1f, "Agent disable/re-enable rebuilds the original investigation path");

        yield return Setup();
        Hear(new Vector3(7, 0, 0));
        guard.DetectedPlayer(true);
        yield return null;
        Check(guard.enemyState == EnemyState.Alert && agent.isStopped, "Existing visible-player detection interrupts an investigation");
        guard.DetectedPlayer(false);
        Hear(new Vector3(-7, 0, 0));
        Check(guard.enemyState == EnemyState.Alert, "Noise cannot reset an active alert countdown");
        Call(guard, "StartChasing");
        Hear(new Vector3(-7, 0, 0));
        Check(guard.enemyState == EnemyState.Chase, "Noise cannot interrupt an active chase");
        Call(guard, "SwitchToShooting");
        Hear(new Vector3(-7, 0, 0));
        Check(guard.enemyState == EnemyState.ShootAtSight && guard.isFiring, "Noise cannot interrupt active firing");
        Set(guard, "nextTimeToFire", Time.time + 100);
        guard.PatrolToDestination();
        yield return Wait(.5f);
        Check(guard.IsRespondingToPlayerAlert && !guard.isFiring &&
            Get<Vector3>(guard, "investigationPosition") == Get<Vector3>(guard, "lastKnownPosition"),
            "Patrol commands and ordinary noise cannot divert the last-observed search after sight is lost");

        // Exercise actual FOV angle/range/occlusion before consulting the real action flags.
        yield return Setup();
        var targetCollider = player.gameObject.AddComponent<SphereCollider>();
        player.gameObject.layer = LayerMask.NameToLayer("Player");
        player.transform.position = new Vector3(0, 0, 2);
        var fov = guard.gameObject.AddComponent<FieldOfView>(); fov.enabled = false;
        fov.fovMesh = guard.gameObject.AddComponent<MeshFilter>();
        fov.targetMask = 1 << player.gameObject.layer; fov.obstacleMask = 1 << 0;
        fov.viewRadius = 5; fov.viewAngle = 110;
        agent.Warp(Vector3.zero); guard.transform.rotation = Quaternion.identity;
        Set(player, "<IsAttacking>k__BackingField", true);
        Hear(new Vector3(7, 0, 0));
        var cover = GameObject.CreatePrimitive(PrimitiveType.Cube); cover.transform.position = new Vector3(0, 0, 1);
        cover.transform.localScale = new Vector3(3, 3, .2f);
        Physics.SyncTransforms(); Call(fov, "FindPlayer");
        yield return null;
        Check(guard.enemyState == EnemyState.SoundDetected, "A hostile action behind cover does not bypass FOV perception");
        Object.DestroyImmediate(cover);
        guard.transform.rotation = Quaternion.identity;
        Physics.SyncTransforms(); Call(fov, "FindPlayer");
        // Avoid firing fixture-only weapons: verify the transition through Update with a distant cooldown.
        Set(guard, "nextTimeToFire", Time.time + 100);
        yield return null;
        Check(guard.enemyState == EnemyState.ShootAtSight && guard.isFiring && agent.isStopped,
            "Seeing an actual takedown flag overrides investigation and skips the uncertain alert delay");
        Set(player, "<IsAttacking>k__BackingField", false);
        player.Carry.enabled = false;
        foreach (BodyCarry.CarryPhase phase in new[] {BodyCarry.CarryPhase.PickingUp, BodyCarry.CarryPhase.Carrying, BodyCarry.CarryPhase.Dropping})
        {
            guard.DetectedPlayer(false);
            Call(guard, "ReturnToPatrol");
            Hear(new Vector3(7, 0, 0));
            Set(player.Carry, "<Phase>k__BackingField", phase);
            guard.transform.rotation = Quaternion.identity;
            Physics.SyncTransforms(); Call(fov, "FindPlayer");
            yield return null;
            Check(guard.enemyState == EnemyState.ShootAtSight && agent.isStopped,
                "Visible " + phase + " takes priority using the existing carry-phase flag");
        }
        Set(player.Carry, "<Phase>k__BackingField", BodyCarry.CarryPhase.None);
        Object.DestroyImmediate(fov); Object.DestroyImmediate(targetCollider);

        yield return Setup(true);
        Hear(new Vector3(3, 0, 0));
        yield return Until(() => guard.enemyState == EnemyState.Idle);
        Check(guard.transform.position.magnitude < .5f && agent.isStopped, "A stationary guard investigates then returns to its original anchor");

        foreach (float offset in new[] {-.13f, .75f})
        {
            yield return Setup();
            guard.transform.localScale = Vector3.one * 1.8f;
            agent.baseOffset = offset;
            Hear(new Vector3(4, 0, 0));
            yield return Until(() => guard.enemyState == EnemyState.Inspecting);
            yield return Until(() => guard.enemyState == EnemyState.Patrol);
            Check(Vector3.Distance(guard.transform.position - Vector3.up * offset * 1.8f,
                guard.waypoints[0].transform.position) < .5f,
                "Scaled guards with base offset " + offset + " inspect and rejoin the original route");
        }

        yield return Setup();
        Hear(new Vector3(7, 0, 0));
        Check(guard.TryBeginExecution(), "An investigating guard can still be reserved for the existing takedown");
        guard.CancelExecution();
        yield return null;
        Check(!guard.IsBeingExecuted && guard.enemyState == EnemyState.ReturningToPatrol,
            "Cancelling a takedown restores route movement without reviving an old sound coroutine");
        Hear(new Vector3(-7, 0, 0));
        guard.isDead = true;
        yield return null;
        Vector3 deadPosition = guard.transform.position;
        Hear(new Vector3(7, 0, 0));
        yield return Wait(.5f);
        Check(!guard.enabled && !agent.enabled && !guard.heardSomething &&
            Vector3.Distance(guard.transform.position, deadPosition) < .01f && NPCController.DeadBodies.Contains(guard),
            "Death cancels investigation, stops navigation, ignores new sounds and retains the carryable corpse");
        Fixture("Cleanup");
    }
}
