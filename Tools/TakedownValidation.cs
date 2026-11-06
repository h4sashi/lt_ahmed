using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using TMPro;
using Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Feature storage only: these checks run without shader resources or a GPU renderer.
public sealed class TakedownValidationRendererData : ScriptableRendererData
{
    protected override ScriptableRenderer Create() => null;
}

public static class TakedownValidation
{
    static readonly string[] pairs = {
        "Paired_Knife_Stealth_GrabFlipStab", "Paired_H2H_Stealth_GrabFlipHeadStomp",
        "Paired_H2H_Stealth_ReverseDDT", "Paired_Knife_Stealth_SpinStab", "Paired_H2H_Stealth_NeckBreak",
        "Paired_H2H_Stealth_KarateChopKO", "Paired_H2H_Stealth_SleeperChoke", "Paired_Knife_Stealth_ClavicleStabDown"
    };
    static IEnumerator routine;
    static double deadline;
    static int checks;
    static string runtimeError;
    static PlayerScript player;
    static NPCController enemy;
    static ScoreSystem score;
    static int missionCompletions;
    static Camera outputCamera;
    static CinemachineBrain cameraBrain;
    static CinemachineVirtualCamera gameplayCamera, pauseCamera;
    static UniversalRenderPipelineAsset silhouettePipeline;
    static TakedownValidationRendererData silhouetteRenderer;
    static RenderObjects playerHidden, enemyHidden, playerVisible, enemyVisible, hostageHidden;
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
        ValidateSavedGraphs();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
        routine = Tests();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void ValidateSavedGraphs()
    {
        // Inspect only states actually registered in the graph. Detached YAML
        // objects with the right name must never satisfy this regression check.
        foreach (string role in new[] { "player", "enemy" })
        {
            string path = "Assets/Animation/" + role + "Anim.controller";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
            var machine = controller.layers[0].stateMachine;
            Check(controller.parameters.Any(parameter => parameter.name == "TakedownId" && parameter.type == AnimatorControllerParameterType.Int),
                role + " saved controller declares its integer selector");
            for (int id = 1; id <= pairs.Length; id++)
            {
                string suffix = role == "player" ? "_Att" : "_Vic";
                string name = pairs[id - 1] + suffix;
                var state = machine.states.Single(child => child.state.name == name).state;
                Check(state.motion is AnimationClip clip && clip.name == name,
                    role + " visible state resolves the correct clip: " + name);
                Check(AssetDatabase.LoadAllAssetsAtPath(path).OfType<UnityEditor.Animations.AnimatorState>().Count(candidate => candidate.name == name) == 1,
                    role + " has no detached duplicate state: " + name);
                var entries = machine.anyStateTransitions.Where(transition => transition != null && transition.destinationState == state).ToArray();
                Check(entries.Length == 1 && entries[0].conditions.Length == 2 &&
                    entries[0].conditions.Any(condition => condition.parameter == "Takedown" && condition.mode == UnityEditor.Animations.AnimatorConditionMode.If) &&
                    entries[0].conditions.Any(condition => condition.parameter == "TakedownId" && condition.mode == UnityEditor.Animations.AnimatorConditionMode.Equals && condition.threshold == id) &&
                    !entries[0].hasExitTime && entries[0].duration == 0 && !entries[0].canTransitionToSelf,
                    role + " saved graph owns exactly one immediate route to " + name);
                if (role == "player")
                    Check(state.transitions.Any(transition => transition != null && transition.destinationState == machine.defaultState &&
                        !transition.hasExitTime && Mathf.Approximately(transition.duration, 0.1f) &&
                        transition.conditions.Any(condition => condition.parameter == "Takedown" && condition.mode == UnityEditor.Animations.AnimatorConditionMode.IfNot)),
                        "Player visible state owns its return-to-Idle route: " + name);
            }
        }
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
        GameObject p = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonMilitary/Models/Characters.fbx"));
        objects.Add(p); p.name = "Player"; p.tag = "Player"; p.SetActive(false);
        p.transform.position = new Vector3(0, 0, -1.2f);
        var pa = p.GetComponent<Animator>();
        if (pa == null) pa = p.AddComponent<Animator>();
        pa.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
        var agent = p.AddComponent<NavMeshAgent>(); agent.speed = 7; agent.radius = 0.3f;
        player = p.AddComponent<PlayerScript>(); player.enablePairedTakedowns = enabled;
        // Keep legacy regression scenarios deterministic; mixed selection is tested separately.
        foreach (PairedTakedown option in player.takedowns.Skip(1)) option.enabled = false;
        player.stabAnimationDuration = 0.15f;
        PlayerHealth health = p.AddComponent<PlayerHealth>(); health.enabled = false;
        health.healthBhv = New("Health bar").AddComponent<Minimalist.Bar.Quantity.QuantityBhv>();
        Set(player, "linePrefab", New("Unused trail"));
        p.SetActive(true);
        var e = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PolygonMilitary/Models/Characters.fbx"));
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
        // Make the real feature assets discoverable during BeginAttack without
        // activating URP rendering in the headless animation fixture.
        RenderPipelineAsset previous = GraphicsSettings.defaultRenderPipeline;
        try
        {
            GraphicsSettings.defaultRenderPipeline = silhouettePipeline;
            if (!player.TryBeginRearAttack(enemy))
                throw new Exception("A reachable rear attack was rejected");
            Check(!playerHidden.isActive && !enemyHidden.isActive,
                "Committed attacks disable both player and enemy see-through passes");
            Check(playerVisible.isActive && enemyVisible.isActive && hostageHidden.isActive,
                "Normal actor rendering and unrelated hostage passes stay enabled");
        }
        finally { GraphicsSettings.defaultRenderPipeline = previous; }
    }
    static RenderObjects Feature(string name)
    {
        var feature = ScriptableObject.CreateInstance<RenderObjects>();
        feature.name = name;
        feature.SetActive(true);
        silhouetteRenderer.rendererFeatures.Add(feature);
        return feature;
    }
    static void ValidateSilhouetteScopes()
    {
        silhouettePipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
        silhouetteRenderer = ScriptableObject.CreateInstance<TakedownValidationRendererData>();
        Set(silhouettePipeline, "m_RendererDataList", new ScriptableRendererData[] { silhouetteRenderer });
        playerHidden = Feature("PlayerHidden"); enemyHidden = Feature("EnemyHidden");
        playerVisible = Feature("PlayerVisible"); enemyVisible = Feature("EnemyVisible");
        hostageHidden = Feature("HostageHidden");
        RenderPipelineAsset previous = GraphicsSettings.defaultRenderPipeline;
        try
        {
            GraphicsSettings.defaultRenderPipeline = silhouettePipeline;
            enemyHidden.SetActive(false);
            var first = new TakedownSilhouettes();
            var second = new TakedownSilhouettes();
            first.Dispose();
            Check(!playerHidden.isActive && !enemyHidden.isActive,
                "Overlapping executions keep both overlays suppressed until the last one ends");
            second.Dispose(); second.Dispose();
            Check(playerHidden.isActive && !enemyHidden.isActive,
                "Cleanup restores original enabled/disabled states and tolerates repeated release");
            enemyHidden.SetActive(true);
        }
        finally { GraphicsSettings.defaultRenderPipeline = previous; }
    }
    static void CheckSilhouettesRestored() => Check(playerHidden.isActive && enemyHidden.isActive,
        "Ending or cancelling an attack restores both silhouette passes");
    static IEnumerator Tests()
    {
        yield return null;
        ValidateSilhouetteScopes();
        var settings = NavMesh.GetSettingsByID(0);
        var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(30, 0.2f, 30), transform = Matrix4x4.TRS(new Vector3(0,-0.1f,0), Quaternion.identity, Vector3.one), area = 0 } };
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Vector3.zero, new Vector3(40, 10, 40)), Vector3.zero, Quaternion.identity);
        NavMesh.AddNavMeshData(data);
        // Exercise the saved graphs using parameters alone, without Animator.Play.
        Setup(true, noWaypoints: true); yield return null; yield return null;
        var graphPlayer = player.GetComponent<Animator>();
        var graphVictim = enemy.GetComponent<Animator>();
        // There is no rendering camera in this graph-only headless fixture.
        graphPlayer.cullingMode = graphVictim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PairedTakedown.SetAnimatorSelection(graphPlayer, true, 2);
        PairedTakedown.SetAnimatorSelection(graphVictim, true, 2);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Vic"),
            "Saved Any State transitions enter the head-stomp pair using Takedown and TakedownId alone");
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        float graphProgress = graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime;
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime > graphProgress &&
            graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Vic"),
            "Head-stomp transitions advance without self-restarting or falling into the knife state");
        PairedTakedown.SetAnimatorSelection(graphPlayer, false);
        PairedTakedown.SetAnimatorSelection(graphVictim, false);
        graphPlayer.Update(0.2f); graphPlayer.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "Head-stomp has its own working return transition to Idle");
        PairedTakedown.SetAnimatorSelection(graphPlayer, true, 1);
        PairedTakedown.SetAnimatorSelection(graphVictim, true, 1);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Knife_Stealth_GrabFlipStab_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Knife_Stealth_GrabFlipStab_Vic"),
            "The knife selector routes both saved Animator graphs into its matching pair");
        PairedTakedown.SetAnimatorSelection(graphPlayer, false);
        PairedTakedown.SetAnimatorSelection(graphVictim, false);
        graphPlayer.Update(0.2f); graphPlayer.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "Clearing the takedown flag follows the attacker's return transition to Idle");
        PairedTakedown.SetAnimatorSelection(graphPlayer, true, 3);
        PairedTakedown.SetAnimatorSelection(graphVictim, true, 3);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_ReverseDDT_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_ReverseDDT_Vic"),
            "Selector 3 enters the saved Reverse DDT pair using parameters alone");
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        graphProgress = graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime;
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime > graphProgress &&
            graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_ReverseDDT_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_ReverseDDT_Vic"),
            "Reverse DDT advances without restarting or switching to another pair");
        PairedTakedown.SetAnimatorSelection(graphPlayer, false);
        PairedTakedown.SetAnimatorSelection(graphVictim, false);
        graphPlayer.Update(0.2f); graphPlayer.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "Reverse DDT returns the Player to Idle when its active flag clears");
        PairedTakedown.SetAnimatorSelection(graphPlayer, true, 4);
        PairedTakedown.SetAnimatorSelection(graphVictim, true, 4);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Knife_Stealth_SpinStab_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Knife_Stealth_SpinStab_Vic"),
            "Selector 4 enters the saved Spin Stab pair using parameters alone");
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        graphProgress = graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime;
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime > graphProgress &&
            graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Knife_Stealth_SpinStab_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Knife_Stealth_SpinStab_Vic"),
            "Spin Stab advances without restarting or switching to another pair");
        PairedTakedown.SetAnimatorSelection(graphPlayer, false);
        PairedTakedown.SetAnimatorSelection(graphVictim, false);
        graphPlayer.Update(0.2f); graphPlayer.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "Spin Stab returns the Player to Idle when its active flag clears");
        PairedTakedown.SetAnimatorSelection(graphPlayer, true, 5);
        PairedTakedown.SetAnimatorSelection(graphVictim, true, 5);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_NeckBreak_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_NeckBreak_Vic"),
            "Selector 5 enters the saved Neck Break pair using parameters alone");
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        graphProgress = graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime;
        graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime > graphProgress &&
            graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_NeckBreak_Att") &&
            graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_NeckBreak_Vic"),
            "Neck Break advances without restarting or switching to another pair");
        PairedTakedown.SetAnimatorSelection(graphPlayer, false);
        PairedTakedown.SetAnimatorSelection(graphVictim, false);
        graphPlayer.Update(0.2f); graphPlayer.Update(0.2f);
        Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "Neck Break returns the Player to Idle when its active flag clears");
        for (int id = 6; id <= pairs.Length; id++)
        {
            string pair = pairs[id - 1];
            PairedTakedown.SetAnimatorSelection(graphPlayer, true, id);
            PairedTakedown.SetAnimatorSelection(graphVictim, true, id);
            graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
            graphPlayer.Update(0.001f); graphVictim.Update(0.001f);
            Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + pair + "_Att") &&
                graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + pair + "_Vic"),
                "Selector " + id + " enters its saved pair using parameters alone: " + pair);
            graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
            graphProgress = graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime;
            graphPlayer.Update(0.2f); graphVictim.Update(0.2f);
            Check(graphPlayer.GetCurrentAnimatorStateInfo(0).normalizedTime > graphProgress &&
                graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + pair + "_Att") &&
                graphVictim.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + pair + "_Vic"),
                "Saved pair advances without restarting or switching: " + pair);
            PairedTakedown.SetAnimatorSelection(graphPlayer, false);
            PairedTakedown.SetAnimatorSelection(graphVictim, false);
            graphPlayer.Update(0.2f); graphPlayer.Update(0.2f);
            Check(graphPlayer.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
                "Saved pair returns the Player to Idle when its active flag clears: " + pair);
        }
        Cleanup();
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
            if (player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Paired_Knife_Stealth_GrabFlipStab_Att"))
                sawPairedAttack = true;
            yield return null;
        }
        Check(!player.IsAttacking && missionCompletions == 1, "Scaled actors with different root heights execute a rear takedown instead of following forever");
        Check(sawPairedAttack, "Different root heights still select the paired grab-flip-stab animation rather than falling back to stab");
        Cleanup();

        Setup(true); yield return null; yield return null;
        Check(player.GetComponent<NavMeshAgent>().isOnNavMesh && enemy.GetComponent<NavMeshAgent>().isOnNavMesh, "Both actors are on the baked NavMesh");
        enemy.GetComponent<Animator>().speed = 0.25f;
        StartAttack();
        Check(Mathf.Abs(enemy.GetComponent<Animator>().speed - player.GetComponent<Animator>().speed) < 0.001f, "Takedown synchronizes a previously slowed victim");
        Check(player.IsAttacking && enemy.IsBeingExecuted, "Enabled option reserves both participants");
        player.GetComponent<PlayerHealth>().TakeDamage(1000f);
        Check(player.GetComponent<PlayerHealth>().health == 100f && !player.GetComponent<PlayerHealth>().isDead, "Real PlayerHealth ignores lethal incoming damage during the execution");
        Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Paired_Knife_Stealth_GrabFlipStab_Att") && VictimState("Paired_Knife_Stealth_GrabFlipStab_Vic"), "Real paired animation states start together");
        var attackerClip = player.GetComponent<Animator>().GetCurrentAnimatorClipInfo(0)[0].clip;
        var victimClip = enemy.GetComponent<Animator>().GetCurrentAnimatorClipInfo(0)[0].clip;
        Check(attackerClip.name == "Paired_Knife_Stealth_GrabFlipStab_Att" && victimClip.name == "Paired_Knife_Stealth_GrabFlipStab_Vic", "Controllers play the requested grab-flip-stab clips");
        Check(!attackerClip.isLooping && !victimClip.isLooping, "Paired knife clips play once and hold their final pose");
        for (int frame = 0; frame < 5; frame++) yield return null;
        float attackerProgress = player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
        float victimProgress = enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
        Check(attackerProgress > 0f && Mathf.Abs(attackerProgress - victimProgress) < 0.01f, "Both knife clips advance in sync after starting together");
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
        Check(!playerHidden.isActive && !enemyHidden.isActive, "Pause keeps both silhouette passes suppressed");
        Time.timeScale = 8;
        var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && !enemy.IsBeingExecuted && !enemy.enabled, "Completed takedown commits death and disables AI");
        CheckSilhouettesRestored();
        Check(missionCompletions == 1 && score.textScore.text == "1/1", "Exactly one score and mission completion");
        Check(VictimState("Paired_Knife_Stealth_GrabFlipStab_Vic") && enemy.GetComponent<Animator>().speed == 0, "Victim holds the fallen pose without replaying Death");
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
        CheckSilhouettesRestored();
        Cleanup();

        Setup(true); yield return null; yield return null;
        StartAttack();
        player.enabled = false;
        CheckSilhouettesRestored();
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
        CheckSilhouettesRestored();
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
        Check(!playerHidden.isActive && !enemyHidden.isActive, "Pause-menu disable sequence keeps both overlays off");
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


        Setup(true); SetupCameras(true); yield return null; yield return null;
        Vector3 gameplayPosition = gameplayCamera.transform.position;
        StartAttack();
        var shot = player.GetComponent<TakedownCamera>();
        var personalCamera = shot.VirtualCamera;
        cameraBrain.ManualUpdate();
        Check(shot.IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, personalCamera), "Paired takedown automatically selects the Player's personal camera");
        Check(personalCamera.Priority > gameplayCamera.Priority && gameplayCamera.isActiveAndEnabled, "Cinematic camera outranks gameplay without disabling it");
        Check(cameraBrain.ActiveBlend != null && Mathf.Abs(cameraBrain.ActiveBlend.Duration - 0.25f) < 0.001f && cameraBrain.m_DefaultBlend.m_Time == 2f, "Takedown uses a quick cinematic transition while preserving normal camera blends");
        double viewDeadline = EditorApplication.timeSinceStartup + 0.5;
        while (EditorApplication.timeSinceStartup < viewDeadline) yield return null;
        cameraBrain.ManualUpdate();
        Check(ActorsInFrame() && outputCamera.fieldOfView < 50, "Close cinematic view keeps both animated bodies in frame");
        shot.Begin(player.GetComponent<Animator>(), enemy.GetComponent<Animator>(), true);
        Check(Mathf.Abs(CameraDownAngle(shot) - 38f) < 0.1f,
            "A reused personal camera can select the elevated view");
        shot.Begin(player.GetComponent<Animator>(), enemy.GetComponent<Animator>());
        Check(Mathf.Abs(CameraDownAngle(shot) - 13.276f) < 0.1f && shot.VirtualCamera == personalCamera,
            "The next standard shot restores the original knife angle on the same camera");
        float progressBeforePause = player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
        player.SetCombatPaused(true); player.enabled = false;
        gameplayCamera.gameObject.SetActive(false); pauseCamera.gameObject.SetActive(true);
        cameraBrain.ManualUpdate();
        Check(!shot.IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, pauseCamera) && player.IsAttacking, "Pause camera takes over without cancelling the takedown");
        double cameraPauseDeadline = EditorApplication.timeSinceStartup + 0.2;
        while (EditorApplication.timeSinceStartup < cameraPauseDeadline) yield return null;
        Check(Mathf.Abs(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime - progressBeforePause) < 0.001f, "Camera pause preserves animation progress");
        player.enabled = true;
        pauseCamera.gameObject.SetActive(false); gameplayCamera.gameObject.SetActive(true);
        player.SetCombatPaused(false); cameraBrain.ManualUpdate();
        Check(shot.IsActive && shot.VirtualCamera == personalCamera && ReferenceEquals(cameraBrain.ActiveVirtualCamera, personalCamera), "Resume restores the same personal takedown camera");
        outputCamera.aspect = 9f / 16f;
        double portraitDeadline = EditorApplication.timeSinceStartup + 0.6;
        while (EditorApplication.timeSinceStartup < portraitDeadline) yield return null;
        cameraBrain.ManualUpdate();
        Check(ActorsInFrame(), "Portrait framing also keeps both participants visible");
        Time.timeScale = 8;
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        cameraBrain.ManualUpdate();
        Check(!shot.IsActive && !personalCamera.gameObject.activeSelf && ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera), "Finishing a takedown returns control to the gameplay camera");
        Check(gameplayCamera.transform.position == gameplayPosition && gameplayCamera.m_Lens.FieldOfView == 65, "Gameplay camera position and zoom are preserved");
        Object.DestroyImmediate(player.gameObject);
        Check(cameraBrain.m_CustomBlends == null, "Destroying the Player releases its temporary blend settings");
        Cleanup();

        Setup(true); SetupCameras(); yield return null; yield return null;
        StartAttack();
        shot = player.GetComponent<TakedownCamera>(); personalCamera = shot.VirtualCamera;
        var bounds = (Bounds)Call(shot, "ActorBounds");
        var wall = New("Wall beside the preferred camera angle");
        var wallCollider = wall.AddComponent<BoxCollider>();
        wall.transform.position = bounds.center + new Vector3(1.2f, 0, -0.5f);
        wallCollider.size = new Vector3(0.2f, 8f, 8f);
        Physics.SyncTransforms();
        player.enabled = false; cameraBrain.ManualUpdate();
        Check(!shot.IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera) && !enemy.IsBeingExecuted, "Cancelling an execution releases its camera and victim");
        player.enabled = true; StartAttack(); cameraBrain.ManualUpdate();
        Check(shot.VirtualCamera == personalCamera && personalCamera.transform.position.x < bounds.center.x, "Repeated takedowns reuse their camera and choose the unobstructed side of a wall");
        enemy.gameObject.SetActive(false); yield return null; yield return null;
        cameraBrain.ManualUpdate();
        Check(!shot.IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera) && !player.IsAttacking, "Removing the target restores the gameplay camera");
        Cleanup();

        Setup(false); SetupCameras(); yield return null; yield return null;
        StartAttack(); cameraBrain.ManualUpdate();
        Check(!player.GetComponent<TakedownCamera>().IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera), "Original stabbing keeps its gameplay camera");
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Cleanup();


        // Each per-type checkbox must select only its matching attacker/victim pair.
        for (int optionIndex = 0; optionIndex < pairs.Length; optionIndex++)
        {
            Setup(true); SetupCameras(); yield return null; yield return null;
            for (int index = 0; index < player.takedowns.Count; index++)
                player.takedowns[index].enabled = index == optionIndex;
            PairedTakedown option = player.takedowns[optionIndex];
            string expectedAttacker = option.AttackerStatePath;
            string expectedVictim = option.VictimStatePath;
            enemy.GetComponent<Animator>().speed = 0.25f;
            StartAttack();
            var attackerAnimator = player.GetComponent<Animator>();
            var victimAnimator = enemy.GetComponent<Animator>();
            Check(attackerAnimator.GetCurrentAnimatorStateInfo(0).IsName(expectedAttacker) &&
                victimAnimator.GetCurrentAnimatorStateInfo(0).IsName(expectedVictim), "Single enabled type starts its matching states: " + option.displayName);
            Check(attackerAnimator.GetInteger(PairedTakedown.SelectionParameter) == option.animatorId &&
                victimAnimator.GetInteger(PairedTakedown.SelectionParameter) == option.animatorId,
                "Both Animator selectors match the chosen list entry: " + option.displayName);
            Check(!attackerAnimator.GetCurrentAnimatorClipInfo(0)[0].clip.isLooping &&
                !victimAnimator.GetCurrentAnimatorClipInfo(0)[0].clip.isLooping,
                "Selected pair plays once: " + option.displayName);
            double pairedViewDeadline = EditorApplication.timeSinceStartup + 0.4;
            while (EditorApplication.timeSinceStartup < pairedViewDeadline) yield return null;
            cameraBrain.ManualUpdate();
            Check(attackerAnimator.GetCurrentAnimatorStateInfo(0).IsName(expectedAttacker) &&
                victimAnimator.GetCurrentAnimatorStateInfo(0).IsName(expectedVictim) &&
                Mathf.Abs(attackerAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime - victimAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime) < 0.01f,
                "Selected pair stays synchronized and is not redirected to another type: " + option.displayName);
            Check(player.GetComponent<TakedownCamera>().IsActive && ActorsInFrame(), "Selected type uses a framed cinematic view: " + option.displayName);
            float expectedDownAngle = optionIndex == 1 ? 38f : 13.276f;
            Check(Mathf.Abs(CameraDownAngle(player.GetComponent<TakedownCamera>()) - expectedDownAngle) < 0.1f,
                "Automatic camera angle matches the chosen type: " + option.displayName);
            player.SetCombatPaused(true); player.enabled = false;
            float heldTime = attackerAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            double pairedPauseDeadline = EditorApplication.timeSinceStartup + 0.1;
            while (EditorApplication.timeSinceStartup < pairedPauseDeadline) yield return null;
            Check(Mathf.Abs(attackerAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime - heldTime) < 0.001f,
                "Selected pair freezes during pause: " + option.displayName);
            player.enabled = true; player.SetCombatPaused(false);
            // Changes apply to later attacks; an in-flight pair must retain its snapshot.
            option.enabled = false;
            option.attackerState = option.victimState = "Edited while attacking";
            Time.timeScale = 8;
            wait = UntilComplete(); while (wait.MoveNext()) yield return null;
            Check(enemy.isDead && VictimState(expectedVictim) && victimAnimator.speed == 0 && missionCompletions == 1,
                "Selected victim holds its own final pose and scores once after list edits: " + option.displayName);
            Check(!player.GetComponent<TakedownCamera>().IsActive, "Selected type releases the cinematic camera: " + option.displayName);
            Cleanup();
        }

        Setup(true); yield return null; yield return null;
        foreach (PairedTakedown option in player.takedowns) option.enabled = true;
        int validOptionCount = player.takedowns.Count;
        player.takedowns.Add(null);
        player.takedowns.Add(new PairedTakedown { displayName = "Missing victim", attackerState = player.takedowns[0].attackerState, victimState = "MissingVictim" });
        player.takedowns.Add(new PairedTakedown { displayName = "Missing attacker", attackerState = "MissingAttacker", victimState = player.takedowns[0].victimState });
        player.takedowns.Add(new PairedTakedown { displayName = "Empty entry" });
        UnityEngine.Random.State savedRandom = UnityEngine.Random.state;
        UnityEngine.Random.InitState(928);
        int[] selections = new int[validOptionCount];
        int selectionAttempts = validOptionCount * 10;
        for (int attempt = 0; attempt < selectionAttempts; attempt++)
        {
            StartAttack();
            int selectedIndex = player.takedowns.FindIndex(option => option != null &&
                player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName(option.AttackerStatePath) &&
                VictimState(option.VictimStatePath));
            if (selectedIndex < 0 || selectedIndex >= selections.Length)
                throw new Exception("Random selection mismatched the pair or selected an invalid entry");
            selections[selectedIndex]++;
            player.enabled = false; player.enabled = true;
        }
        UnityEngine.Random.state = savedRandom;
        Check(selections.All(count => count > 0) && selections.Sum() == selectionAttempts,
            "Random selection uses every enabled type with matching victims and ignores incomplete entries");
        Check(!enemy.isDead && !enemy.IsBeingExecuted && missionCompletions == 0, "Cancelled randomized takedowns never award kills");
        foreach (PairedTakedown option in player.takedowns.Take(validOptionCount)) option.enabled = false;
        StartAttack();
        Check(player.GetComponent<Animator>().GetBool("Stab") && !player.GetComponent<Animator>().GetBool("Takedown"),
            "All per-type toggles disabled, with invalid entries remaining, safely falls back to stabbing");
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Cleanup();

        // A future list entry works without changing the combat code, including
        // different state names, clip durations, state speeds, and alignment.
        Setup(true); SetupCameras(); yield return null; yield return null;
        AnimationClip futureAttackerClip = AssetDatabase.LoadAllAssetsAtPath("Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/Paired_H2H_Stealth_GrabFlipHeadStomp_Att.FBX").OfType<AnimationClip>().First(clip => !clip.name.StartsWith("__preview__"));
        AnimationClip futureVictimClip = AssetDatabase.LoadAllAssetsAtPath("Assets/StealthFinishers_Knife_and_Hand/Animations/Knife_Stealth/Paired_Knife_Stealth_GrabFlipStab_Vic.FBX").OfType<AnimationClip>().First(clip => !clip.name.StartsWith("__preview__"));
        var futurePlayerController = FutureController("Idle", "FutureAttacker", futureAttackerClip, 1.5f);
        var futureEnemyController = FutureController("Locomotion", "FutureVictim", futureVictimClip, 0.5f);
        foreach (var oldController in new[] { futurePlayerController, futureEnemyController })
        {
            var oldMachine = oldController.layers[0].stateMachine;
            var staleRoute = oldMachine.AddAnyStateTransition(oldMachine.defaultState);
            staleRoute.name = "Paired Takedown 999";
            staleRoute.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, PairedTakedown.ActiveParameter);
        }
        player.GetComponent<Animator>().runtimeAnimatorController = futurePlayerController;
        enemy.GetComponent<Animator>().runtimeAnimatorController = futureEnemyController;
        player.takedowns = new List<PairedTakedown> {
            new PairedTakedown { displayName = "Future pair", attackerState = "Base Layer.FutureAttacker", victimState = "FutureVictim",
                overrideAlignment = true, attackerOffset = new Vector3(0, 0, -0.9f) }
        };
        Check(PairedTakedownSetupEditor.Synchronize(player, new[] { futureEnemyController }) == 2 && player.takedowns[0].animatorId > 0,
            "Sync tool assigns a future entry its own ID and connects attacker and victim graphs");
        Check(PairedTakedownSetupEditor.Synchronize(player, new[] { futureEnemyController }) == 2 &&
            futurePlayerController.layers[0].stateMachine.anyStateTransitions.Length == 1 &&
            futureEnemyController.layers[0].stateMachine.anyStateTransitions.Length == 1,
            "Sync removes stale routes and preserves exactly one entry transition per future state");
        player.GetComponent<Animator>().Rebind(); enemy.GetComponent<Animator>().Rebind();
        player.GetComponent<Animator>().Update(0f); enemy.GetComponent<Animator>().Update(0f);
        StartAttack();
        Check(Mathf.Abs(player.transform.position.z + 0.9f) < 0.05f, "Future entries use their own alignment override");
        for (int frame = 0; frame < 6; frame++) yield return null;
        Check(Mathf.Abs(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime -
            enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime) < 0.01f && player.IsAttacking,
            "Future pairs with different clip durations and state speeds remain synchronized");
        Time.timeScale = 8;
        wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        Check(enemy.isDead && VictimState("Base Layer.FutureVictim") && missionCompletions == 1 && !player.GetComponent<TakedownCamera>().IsActive,
            "Future pair completes with its own victim pose, camera cleanup, and one kill");
        Cleanup(); Object.DestroyImmediate(futurePlayerController); Object.DestroyImmediate(futureEnemyController);


        Setup(true, noWaypoints: true); yield return null; yield return null;
        player.takedowns[0].enabled = false; player.takedowns[1].enabled = true;
        var chaseAgent = player.GetComponent<NavMeshAgent>();
        chaseAgent.Warp(new Vector3(0, 0, -6));
        player.StartCoroutine((IEnumerator)Call(player, "FollowEnemy", enemy));
        yield return null;
        chaseAgent.isStopped = true; // CameraZoom.ExecuteZoom does this during gameplay.
        double interruptedChaseDeadline = EditorApplication.timeSinceStartup + 8;
        bool interruptedChasePlayedStomp = false;
        while (!enemy.isDead)
        {
            CheckNoTimeout(interruptedChaseDeadline);
            if (player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Att"))
                interruptedChasePlayedStomp = true;
            yield return null;
        }
        Check(interruptedChasePlayedStomp && missionCompletions == 1,
            "Head-stomp chase resumes after camera zoom stops navigation and completes once");
        Cleanup();

        // Exact geometry and target placement that previously left the Player
        // at a completed path behind furniture without ever reaching melee contact.
        var officeData = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Scenes/PAPER TRAIL PROTOCOL/NavMesh-Office.asset");
        var officeInstance = NavMesh.AddNavMeshData(officeData, new Vector3(73.75f, 0, -172.75f), Quaternion.identity);
        foreach (Vector3 sceneVictimPosition in new[] { new Vector3(74.1f, 0, -135.12f), new Vector3(34.7f, 0, -95.17f), new Vector3(-1.16f, 0, -79.61f) })
        {
            Setup(true, noWaypoints: true); yield return null; yield return null;
            player.takedowns[0].enabled = false; player.takedowns[1].enabled = true;
            player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
            chaseAgent = player.GetComponent<NavMeshAgent>();
            var sceneVictimAgent = enemy.GetComponent<NavMeshAgent>();
            chaseAgent.radius = sceneVictimAgent.radius = 0.5f;
            chaseAgent.baseOffset = -0.13f;
            sceneVictimAgent.baseOffset = 0;
            NavMeshHit sceneStart;
            Check(NavMesh.SamplePosition(sceneVictimPosition - Vector3.forward * 4, out sceneStart, 5f, NavMesh.AllAreas) &&
                chaseAgent.Warp(sceneStart.position) && sceneVictimAgent.Warp(sceneVictimPosition),
                "Regression actors are on PAPER TRAIL PROTOCOL's real baked navigation mesh");
            yield return null; yield return null;
            player.StartCoroutine((IEnumerator)Call(player, "FollowEnemy", enemy));
            double sceneChaseDeadline = EditorApplication.timeSinceStartup + 10;
            bool scenePlayedStomp = false;
            while (!enemy.isDead)
            {
                if (EditorApplication.timeSinceStartup > sceneChaseDeadline)
                    throw new Exception("Scene head-stomp chase stalled at " + sceneVictimPosition + ": player=" + player.transform.position +
                        " victim=" + enemy.transform.position + " attacking=" + player.IsAttacking + " stopped=" + chaseAgent.isStopped +
                        " remaining=" + chaseAgent.remainingDistance + " path=" + chaseAgent.pathStatus);
                if (player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Att"))
                    scenePlayedStomp = true;
                yield return null;
            }
            Check(scenePlayedStomp && missionCompletions == 1 && VictimState("Base Layer.Paired_H2H_Stealth_GrabFlipHeadStomp_Vic"),
                "Blocked fixed rear approach is rerouted into a synchronized head stomp on the real level");
            Cleanup();
        }
        NavMesh.RemoveNavMeshData(officeInstance);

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

    static UnityEditor.Animations.AnimatorController FutureController(string idle, string paired, AnimationClip clip, float speed)
    {
        var controller = new UnityEditor.Animations.AnimatorController();
        controller.AddLayer("Base Layer");
        foreach (string parameter in new[] { "Takedown", "Run", "Stab", "Death" })
            controller.AddParameter(parameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Action", AnimatorControllerParameterType.Float);
        var machine = controller.layers[0].stateMachine;
        machine.AddState(idle); machine.AddState("Stabbing"); machine.AddState("Death");
        var state = machine.AddState(paired); state.motion = clip; state.speed = speed;
        return controller;
    }

    static void SetupCameras(bool assignPersonalCamera = false)
    {
        outputCamera = New("Main camera").AddComponent<Camera>();
        outputCamera.tag = "MainCamera";
        outputCamera.aspect = 16f / 9f;
        cameraBrain = outputCamera.gameObject.AddComponent<CinemachineBrain>();
        cameraBrain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 2f);
        gameplayCamera = New("Gameplay camera").AddComponent<CinemachineVirtualCamera>();
        gameplayCamera.Priority = 11;
        gameplayCamera.transform.position = new Vector3(0, 12, -12);
        gameplayCamera.transform.LookAt(Vector3.zero);
        gameplayCamera.m_Lens.FieldOfView = 65;
        var pauseObject = New("Pause camera");
        pauseObject.SetActive(false);
        pauseCamera = pauseObject.AddComponent<CinemachineVirtualCamera>();
        pauseCamera.Priority = 10;
        if (assignPersonalCamera)
        {
            var personal = New("Assigned Player Takedown Camera");
            personal.transform.SetParent(player.transform, false);
            personal.SetActive(false);
            Set(player.GetComponent<TakedownCamera>(), "virtualCamera", personal.AddComponent<CinemachineVirtualCamera>());
        }
        cameraBrain.ManualUpdate();
    }

    static float CameraDownAngle(TakedownCamera shot) =>
        Mathf.Asin(Mathf.Clamp(-shot.VirtualCamera.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

    static bool ActorsInFrame()
    {
        foreach (Animator actor in new[] { player.GetComponent<Animator>(), enemy.GetComponent<Animator>() })
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftHand,
                HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                Vector3 screen = outputCamera.WorldToViewportPoint(actor.GetBoneTransform(bone).position);
                if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1)
                    return false;
            }
        return true;
    }
}
