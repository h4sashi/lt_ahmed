using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using TMPro;
using Object = UnityEngine.Object;

public static class TakedownValidation
{
    static IEnumerator routine;
    static double deadline;
    static int checks;
    static string runtimeError;
    static PlayerScript player;
    static NPCController enemy;
    static ScoreSystem score;
    static int missionCompletions;
    static readonly List<GameObject> objects = new List<GameObject>();
    static AnimatorControllerParameter Param(string name, AnimatorControllerParameterType type) => new AnimatorControllerParameter { name = name, type = type };
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAILED: " + message);
        checks++;
        Debug.Log("PASS: " + message);
    }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert || message.Contains("has reached inf"))
            { runtimeError = message; System.IO.File.AppendAllText("/private/tmp/lt-ahmed-takedown-errors.txt", message + "\n" + stack + "\n"); }
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
        routine = Tests();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        try {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Validation timed out");
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runtimeError != null) throw new Exception("Runtime log: " + runtimeError);
            if (routine.MoveNext()) return;
            Debug.Log("TAKEDOWN VALIDATION PASSED: " + checks + " checks");
            System.IO.File.WriteAllText("/private/tmp/lt-ahmed-takedown-result.txt", "PASS: " + checks + " checks\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        } catch (Exception e) {
            Debug.LogException(e);
            System.IO.File.WriteAllText("/private/tmp/lt-ahmed-takedown-result.txt", e.ToString());
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }
    static GameObject New(string name)
    {
        var go = new GameObject(name); objects.Add(go); return go;
    }
    static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
    static object Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, args);
    static void Setup(bool enabled, bool moving = false, bool noWaypoints = false)
    {
        Time.timeScale = 1;
        GameObject p = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ultimate_Ninja_Anims/Animations/Ninja_Sneak_Attack_BreakNeck_Attacker.fbx"));
        objects.Add(p); p.name = "Player"; p.tag = "Player"; p.SetActive(false);
        p.transform.position = new Vector3(0, 0, -1.2f);
        var pa = p.GetComponent<Animator>();
        if (pa == null) pa = p.AddComponent<Animator>();
        pa.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
        var agent = p.AddComponent<NavMeshAgent>(); agent.speed = 7; agent.radius = 0.3f;
        player = p.AddComponent<PlayerScript>(); player.enableBreakNeckTakedown = enabled; player.stabAnimationDuration = 0.15f;
        PlayerHealth health = p.AddComponent<PlayerHealth>(); health.enabled = false;
        health.healthBhv = New("Health bar").AddComponent<Minimalist.Bar.Quantity.QuantityBhv>();
        Set(player, "linePrefab", New("Unused trail"));
        p.SetActive(true);
        var e = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ultimate_Ninja_Anims/Animations/Ninja_Sneak_Attack_BreakNeck_Victim.fbx"));
        objects.Add(e); e.name = "Terrorist (31)"; e.SetActive(false); e.transform.position = Vector3.zero;
        var ea = e.GetComponent<Animator>(); if (ea == null) ea = e.AddComponent<Animator>();
        ea.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
        ea.cullingMode = AnimatorCullingMode.CullCompletely;
        var nav = e.AddComponent<NavMeshAgent>(); nav.speed = moving ? 3.5f : 0; nav.radius = 0.3f;
        var weapon = e.AddComponent<Weapon>(); weapon.muzzleFlash = new ParticleSystem[0];
        var collider = e.AddComponent<SphereCollider>(); collider.radius = 0.3f;
        enemy = e.AddComponent<NPCController>();
        enemy.minimapIcon = New("Minimap").AddComponent<SpriteRenderer>();
        enemy.fovMesh = New("Fov"); enemy.alertIcon = New("Alert"); enemy.chaseTargetIcon = New("Chase"); enemy.deathCanvas = New("Death canvas");
        var wp = New("Waypoint").AddComponent<Waypoint>(); wp.transform.position = moving ? new Vector3(0, 0, 8) : Vector3.zero; wp.idleDuration = 100;
        enemy.waypoints = noWaypoints ? new Waypoint[0] : new [] {wp};
        e.SetActive(true);
        score = New("Score").AddComponent<ScoreSystem>(); score.enabled = false;
        var text = New("Score text"); text.SetActive(false);
        score.textScore = text.AddComponent<TextMeshProUGUI>(); score.totalKills = 1;
        var objective = New("Objective").AddComponent<MissionObjective>(); objective.enabled = false;
        objective.onComplete = new UnityEvent(); missionCompletions = 0;
        objective.onComplete.AddListener(() => missionCompletions++);
        score.missionObjective = objective;
    }
    static void Cleanup()
    {
        foreach (var go in objects) if (go != null) Object.DestroyImmediate(go);
        objects.Clear();
        Time.timeScale = 1;
    }
    static bool VictimState(string name) => enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName(name);
    static IEnumerator UntilComplete()
    {
        double timeout = EditorApplication.timeSinceStartup + 8;
        while (player.IsAttacking) {
            CheckNoTimeout(timeout);
            CheckPlayerSurvives();
            yield return null;
        }
    }
    static void CheckNoTimeout(double timeout) { if (EditorApplication.timeSinceStartup > timeout) throw new Exception("Attack did not finish"); }
    static void StartAttack()
    {
        if (!player.TryBeginRearAttack(enemy))
            throw new Exception("A reachable rear attack was rejected");
    }
    static IEnumerator Tests()
    {
        yield return null;
        var settings = NavMesh.GetSettingsByID(0);
        var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(30, 0.2f, 30), transform = Matrix4x4.TRS(new Vector3(0,-0.1f,0), Quaternion.identity, Vector3.one), area = 0 } };
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Vector3.zero, new Vector3(40, 10, 40)), Vector3.zero, Quaternion.identity);
        NavMesh.AddNavMeshData(data);
        // Match the scene's scaled actors and different root heights, rather than testing only coincident roots.
        Setup(true); yield return null; yield return null;
        player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
        player.GetComponent<NavMeshAgent>().radius = enemy.GetComponent<NavMeshAgent>().radius = 0.5f;
        player.GetComponent<NavMeshAgent>().baseOffset = -0.13f;
        enemy.GetComponent<NavMeshAgent>().baseOffset = 0.65f;
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -4));
        player.StartCoroutine((IEnumerator)Call(player, "FollowEnemy", enemy));
        double rearDeadline = EditorApplication.timeSinceStartup + 5;
        bool sawPairedAttack = false;
        while (!enemy.isDead)
        {
            if (EditorApplication.timeSinceStartup > rearDeadline)
                throw new Exception("Rear approach never attacked: player=" + player.transform.position + " victim=" + enemy.transform.position + " attacking=" + player.IsAttacking);
            CheckPlayerSurvives();
            if (player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Ninja_Sneak_Attack_BreakNeck_Attacker"))
                sawPairedAttack = true;
            yield return null;
        }
        Check(!player.IsAttacking && missionCompletions == 1, "Scaled actors with different root heights execute a rear takedown instead of following forever");
        Check(sawPairedAttack, "Different root heights still select the paired break-neck animation rather than falling back to stab");
        Cleanup();

        Setup(true); yield return null; yield return null;
        Check(player.GetComponent<NavMeshAgent>().isOnNavMesh && enemy.GetComponent<NavMeshAgent>().isOnNavMesh, "Both actors are on the baked NavMesh");
        enemy.GetComponent<Animator>().speed = 0.25f;
        StartAttack();
        Check(Mathf.Abs(enemy.GetComponent<Animator>().speed - player.GetComponent<Animator>().speed) < 0.001f, "Takedown synchronizes a previously slowed victim");
        Check(player.IsAttacking && enemy.IsBeingExecuted, "Enabled option reserves both participants");
        player.GetComponent<PlayerHealth>().TakeDamage(1000f);
        Check(player.GetComponent<PlayerHealth>().health == 100f && !player.GetComponent<PlayerHealth>().isDead, "Real PlayerHealth ignores lethal incoming damage during the execution");
        Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Ninja_Sneak_Attack_BreakNeck_Attacker") && VictimState("Ninja_Sneak_Attack_BreakNeck_Victim"), "Real paired animation states start together");
        Check(Vector3.Distance(player.transform.position, new Vector3(0, 0, -0.7f)) < 0.05f, "Player aligns behind victim");
        Debug.Log("LOCK FLAGS player=" + player.GetComponent<NavMeshAgent>().isStopped + " victim=" + enemy.GetComponent<NavMeshAgent>().isStopped);
        Check(player.GetComponent<NavMeshAgent>().isStopped && enemy.GetComponent<NavMeshAgent>().isStopped, "Both movement agents remain stopped");
        Check(!enemy.TryBeginExecution(), "Victim rejects duplicate reservation");
        Check(!player.TryBeginRearAttack(enemy), "Player rejects a duplicate rear attack");
        enemy.RespondToSound(new Sound(new Vector3(5,0,5), 20, Sound.SoundType.Interesting));
        Check(enemy.enemyState != EnemyState.SoundDetected, "Hearing cannot interrupt a reserved victim");
        Time.timeScale = 0;
        float t = player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
        double pausedUntil = EditorApplication.timeSinceStartup + 0.2;
        while (EditorApplication.timeSinceStartup < pausedUntil) yield return null;
        Check(!enemy.isDead && player.IsAttacking && Mathf.Abs(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime - t) < 0.001f, "Pause freezes the takedown and defers death/score");
        Time.timeScale = 8;
        var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && !enemy.IsBeingExecuted && !enemy.enabled, "Completed takedown commits death and disables AI");
        Check(missionCompletions == 1 && score.textScore.text == "1/1", "Exactly one score and mission completion");
        Check(VictimState("Ninja_Sneak_Attack_BreakNeck_Victim") && enemy.GetComponent<Animator>().speed == 0, "Victim holds the fallen pose without replaying Death");
        Check(!enemy.GetComponent<NavMeshAgent>().enabled && !enemy.GetComponent<SphereCollider>().enabled && !enemy.fovMesh.activeSelf, "Death disables navigation, hitboxes, and FOV");
        Check(!enemy.CompleteExecution(true) && missionCompletions == 1, "Duplicate death cannot award another kill");
        Check(!player.GetComponent<NavMeshAgent>().isStopped && !player.GetComponent<Animator>().GetBool("Takedown"), "Player movement and animation flags reset");
        player.GetComponent<PlayerHealth>().TakeDamage(10f);
        Check(player.GetComponent<PlayerHealth>().health == 90f, "Normal damage resumes after the attack completes");
        Cleanup();

        Setup(false); yield return null; yield return null;
        StartAttack();
        Check(player.IsAttacking && player.GetComponent<Animator>().GetBool("Stab") && !player.GetComponent<Animator>().GetBool("Takedown"), "Disabled option selects original stab");
        Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Stabbing"), "Stab starts immediately from Idle on the Player animator");
        player.GetComponent<PlayerHealth>().TakeDamage(1000f);
        Check(player.GetComponent<PlayerHealth>().health == 100f && !player.GetComponent<Animator>().GetBool("Death"), "Stabbing also keeps the Player alive");
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        enemy.GetComponent<Animator>().Update(0f);
        Debug.Log("STAB RESULT dead=" + enemy.isDead + " deathState=" + VictimState("Death") + " score=" + score.textScore.text + " completions=" + missionCompletions);
        Check(enemy.isDead && VictimState("Death") && missionCompletions == 1, "Stab completes with original Death and one score");
        Cleanup();

        Setup(true); yield return null; yield return null;
        StartAttack();
        player.enabled = false;
        Check(!player.IsAttacking && !enemy.IsBeingExecuted && !enemy.isDead && missionCompletions == 0, "Disabling Player cancels execution without a kill");
        Check(!enemy.GetComponent<NavMeshAgent>().isStopped && enemy.GetComponent<Animator>().speed == 1, "Cancellation restores victim movement and animation speed");
        Check(!player.GetComponent<Animator>().GetBool("Takedown") && !enemy.GetComponent<Animator>().GetBool("Takedown"), "Cancellation clears both animator booleans");
        player.enabled = true; StartAttack();
        Time.timeScale = 8; wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "A fresh attack succeeds after cancellation");
        Cleanup();

        Setup(true); yield return null; yield return null;
        StartAttack();
        enemy.gameObject.SetActive(false);
        yield return null; yield return null;
        Check(!player.IsAttacking && !enemy.IsBeingExecuted && missionCompletions == 0, "Removed target releases both participants without scoring");
        Cleanup();

        Setup(true); yield return null; yield return null;
        var fallback = new UnityEditor.Animations.AnimatorController();
        fallback.AddLayer("Base Layer"); fallback.AddParameter("Speed", AnimatorControllerParameterType.Float);
        fallback.layers[0].stateMachine.AddState("Locomotion"); fallback.layers[0].stateMachine.AddState("Death");
        enemy.GetComponent<Animator>().runtimeAnimatorController = fallback;
        StartAttack();
        Check(player.GetComponent<Animator>().GetBool("Stab") && !player.GetComponent<Animator>().GetBool("Takedown"), "Missing victim state safely falls back to stab");
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "Fallback still completes death and score");
        Cleanup();

        Setup(true); yield return null; yield return null;
        StartAttack();
        player.SetCombatPaused(true);
        player.enabled = false;
        player.GetComponent<NavMeshAgent>().enabled = false;
        enemy.GetComponent<NavMeshAgent>().enabled = false;
        enemy.enabled = false;
        double menuUntil = EditorApplication.timeSinceStartup + 0.3;
        while (EditorApplication.timeSinceStartup < menuUntil) yield return null;
        Check(player.IsAttacking && enemy.IsBeingExecuted && !enemy.isDead && missionCompletions == 0, "Pause-menu disable sequence preserves the execution without scoring during its camera transition");
        player.enabled = true;
        player.GetComponent<NavMeshAgent>().enabled = true;
        enemy.GetComponent<NavMeshAgent>().enabled = true;
        enemy.enabled = true;
        player.SetCombatPaused(false);
        Check(!float.IsInfinity(enemy.GetComponent<Animator>().speed) && !float.IsNaN(enemy.GetComponent<Animator>().speed) && enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime < 1f, "Resume preserves finite animation speed and unfinished progress");
        Time.timeScale = 8; wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "Pause-menu resume finishes the same takedown once");
        Cleanup();

        Setup(false); yield return null; yield return null;
        StartAttack();
        player.SetCombatPaused(true);
        double stabPauseUntil = EditorApplication.timeSinceStartup + 0.3;
        while (EditorApplication.timeSinceStartup < stabPauseUntil) yield return null;
        Check(player.IsAttacking && !enemy.isDead && missionCompletions == 0, "Stab timer also respects the pause-menu camera transition");
        player.SetCombatPaused(false);
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "Paused stab resumes and scores once");
        Cleanup();

        Setup(true, noWaypoints: true); yield return null; yield return null;
        Check(enemy.enemyState == EnemyState.Idle, "A scene enemy with no waypoints remains a valid stationary target");
        player.StartCoroutine((IEnumerator)Call(player, "FollowEnemy", enemy));
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "Stationary enemy without waypoints completes a rear execution");
        Cleanup();

        Setup(true); yield return null; yield return null;
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, 1.2f));
        Check(!player.TryBeginRearAttack(enemy), "A front approach cannot trigger a rear takedown");
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(1.2f, 0, 0));
        Check(!player.TryBeginRearAttack(enemy), "A side approach cannot trigger a rear takedown");
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -8));
        Check(!player.TryBeginRearAttack(enemy), "A distant enemy cannot be executed");
        Cleanup();

        Setup(true); yield return null; yield return null;
        var child = New("Untagged enemy hitbox"); child.transform.SetParent(enemy.transform, false);
        child.transform.localPosition = Vector3.up;
        var childHitbox = child.AddComponent<BoxCollider>(); childHitbox.size = Vector3.one * 0.4f;
        enemy.GetComponent<SphereCollider>().enabled = false;
        var camera = New("Main camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 4, -6); camera.transform.LookAt(child.transform.position);
        Set(player, "clickableLayers", (LayerMask)~0);
        Physics.SyncTransforms();
        Vector3 screen = camera.WorldToScreenPoint(child.transform.position);
        Call(player, "ClickToMove", new Vector2(screen.x, screen.y));
        Check(player.IsAttacking && enemy.IsBeingExecuted, "Clicking an untagged child hitbox resolves the enemy and starts a rear attack");
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && !childHitbox.enabled, "Enemy death disables child hitboxes as well as root hitboxes");
        Cleanup();

        foreach (bool takedown in new [] {false, true})
        {
            Setup(takedown, moving: true); yield return null; yield return null;
            player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
            player.GetComponent<NavMeshAgent>().radius = enemy.GetComponent<NavMeshAgent>().radius = 0.5f;
            player.GetComponent<NavMeshAgent>().baseOffset = -0.13f;
            player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -4));
            player.StartCoroutine((IEnumerator)Call(player, "FollowEnemy", enemy));
            double approachTimeout = EditorApplication.timeSinceStartup + 10;
            while (!enemy.isDead) { CheckNoTimeout(approachTimeout); CheckPlayerSurvives(); yield return null; }
            Check(enemy.transform.position.z > 0.1f, "The regression target actually patrols while being approached");
            Check(!player.IsAttacking && missionCompletions == 1, takedown
                ? "Rear approach catches a moving scaled enemy and completes the paired takedown"
                : "Rear approach catches a moving scaled enemy and completes a stab");
            Cleanup();
        }

    }

    static void CheckPlayerSurvives()
    {
        Animator attacker = player.GetComponent<Animator>();
        if (attacker.GetBool("Death") || attacker.GetCurrentAnimatorStateInfo(0).IsName("Death"))
            throw new Exception("Attacking must never enter the Player death animation");
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health.isDead || health.health <= 0f)
            throw new Exception("Only the victim may die during a melee execution");
    }
}
