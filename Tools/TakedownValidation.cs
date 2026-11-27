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

    public static void RunCameraRegression()
    {
        Run();
        routine = CameraRegressions();
    }

    public static void RunWeaponDrop()
    {
        Run();
        routine = WeaponDropTests();
    }

    static Transform EquipTestRifle()
    {
        var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objects.Add(gun); gun.name = "Execution test rifle"; gun.layer = 8;
        gun.transform.SetParent(enemy.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand), false);
        gun.transform.localPosition = new Vector3(.04f, .08f, .1f);
        gun.transform.localRotation = Quaternion.Euler(0, 30, 15);
        gun.transform.localScale = new Vector3(.12f, .15f, .75f);
        gun.GetComponent<Collider>().enabled = false;
        var muzzle = new GameObject("Origin"); muzzle.transform.SetParent(gun.transform, false); muzzle.layer = 9;
        var flash = muzzle.AddComponent<ParticleSystem>();
        var weapon = enemy.GetComponent<Weapon>(); weapon.origin = muzzle.transform;
        weapon.muzzleFlash = new[] { flash }; flash.Play(); weapon.isFiring = true;
        return gun.transform;
    }

    static IEnumerator WeaponDropTests()
    {
        ValidateSilhouetteScopes();
        SetupNavigation();
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); objects.Add(floor);
        floor.transform.position = new Vector3(0, -.1f, 0); floor.transform.localScale = new Vector3(50, .2f, 50);
        foreach (bool paired in new[] { true, false })
        {
            Setup(paired); Set(player, "enableTakedownCamera", false);
            player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
            yield return null; yield return null;
            var gun = EquipTestRifle();
            Vector3 beforeDrop = gun.position, beforeScale = gun.lossyScale;
            StartAttack();
            var drop = gun.GetComponentInParent<Rigidbody>();
            Check(player.IsAttacking && enemy.IsBeingExecuted && drop != null && !gun.IsChildOf(enemy.transform),
                "Execution immediately detaches the rifle into an independent physics prop (paired=" + paired + ")");
            Check(Vector3.Distance(gun.position, beforeDrop) < .001f && Vector3.Distance(gun.lossyScale, beforeScale) < .001f,
                "Detaching the scaled rifle preserves its world position and size");
            Check(drop.useGravity && drop.GetComponent<BoxCollider>().enabled && gun.gameObject.layer == 0 &&
                !enemy.GetComponent<Weapon>().isFiring && !enemy.GetComponent<Weapon>().muzzleFlash[0].isPlaying,
                "Dropped rifle has gravity and collision, stops muzzle effects and leaves the enemy silhouette layer");
            enemy.GetComponent<Weapon>().Shoot(null); enemy.GetComponent<Weapon>().AlignWithEnemy(null);
            Check(!enemy.TryBeginExecution() && gun.GetComponentInParent<Rigidbody>() == drop,
                "Dropped weapons cannot fire or aim, and duplicate execution cannot create another prop");
            Time.timeScale = 0f; Vector3 paused = drop.position;
            double resumeAt = EditorApplication.timeSinceStartup + .15;
            while (EditorApplication.timeSinceStartup < resumeAt) yield return null;
            Check(Vector3.Distance(drop.position, paused) < .001f, "Pause freezes the falling rifle");
            Time.timeScale = 4f;
            var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
            float settledAt = Time.time + 2f;
            while (Time.time < settledAt) yield return null;
            var groundContact = drop.GetComponent<BoxCollider>();
            Check(enemy.isDead && drop.gameObject.activeInHierarchy && groundContact.enabled &&
                groundContact.bounds.min.y >= -.03f && groundContact.bounds.min.y < .06f,
                "The rifle lands on the floor and retains its collider after enemy death");
            Vector3 landed = drop.position;
            enemy.transform.position += Vector3.right * 5;
            Check(Vector3.Distance(drop.position, landed) < .001f, "Moving the corpse leaves the rifle on the floor");
            Object.DestroyImmediate(enemy.gameObject);
            Check(drop != null && drop.gameObject.activeInHierarchy, "Removing the corpse preserves the dropped rifle");
            Object.DestroyImmediate(drop.gameObject);
            Cleanup();
            // Cleanup removes the shared floor, so recreate it for the next scenario.
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); objects.Add(floor);
            floor.transform.position = new Vector3(0, -.1f, 0); floor.transform.localScale = new Vector3(50, .2f, 50);
        }
        Setup(true); Set(player, "enableTakedownCamera", false);
        yield return null; yield return null;
        var restoredGun = EquipTestRifle(); var parent = restoredGun.parent;
        Vector3 position = restoredGun.localPosition, scale = restoredGun.localScale;
        Quaternion rotation = restoredGun.localRotation;
        StartAttack(); var oldDrop = restoredGun.GetComponentInParent<Rigidbody>();
        player.enabled = false;
        Check(!enemy.isDead && !enemy.IsBeingExecuted && restoredGun.parent == parent &&
            Vector3.Distance(restoredGun.localPosition, position) < .001f &&
            Vector3.Distance(restoredGun.localScale, scale) < .001f && Quaternion.Angle(restoredGun.localRotation, rotation) < .01f,
            "Cancellation restores the living enemy's original gun attachment and local pose");
        Check(!oldDrop.gameObject.activeSelf && !restoredGun.GetComponent<Collider>().enabled &&
            restoredGun.gameObject.layer == 8 && enemy.GetComponent<Weapon>().origin.gameObject.layer == 9,
            "Cancellation removes drop physics and restores the original collider and layer settings");
        player.enabled = true; StartAttack();
        Check(restoredGun.GetComponentInParent<Rigidbody>() != null && !restoredGun.IsChildOf(enemy.transform),
            "A retry in the same frame drops the gun cleanly again");
        player.enabled = false; yield return null;
        Cleanup(); NavMesh.RemoveAllNavMeshData();
    }

    public static void RunRosterAlignmentRegression()
    {
        Run();
        routine = RosterAlignmentRegressions();
        deadline = EditorApplication.timeSinceStartup + 240;
    }

    static bool ahmedReplacementRegression;
    public static void RunAhmedReplacementRegression()
    {
        RunRosterAlignmentRegression();
        ahmedReplacementRegression = true;
    }

    static IEnumerator RosterAlignmentRegressions()
    {
        yield return null;
        ValidateSilhouetteScopes();
        SetupNavigation();
        foreach (string model in ahmedReplacementRegression ? new[] {"Ahmed"} : new[] {"Ahmed", "Dial", "Lowtide", "Rook", "Switch", "Yaaz"})
        for (int index = 0; index < pairs.Length; index++)
        {
            Setup(true); yield return null;
            player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
            player.GetComponent<NavMeshAgent>().baseOffset = -.13f;
            yield return null;
            var capsule = player.gameObject.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true; capsule.height = 2.2811103f; capsule.center = Vector3.up * 1.1449516f;
            var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
            catalog.characters = new[] {new PlayableCharacterCatalog.Entry {displayName = model,
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + model + ".prefab")}};
            var activator = player.GetComponent<CharacterActivator>(); activator.catalog = catalog; activator.ApplyCatalogCharacter(0);
            var newEnemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx"));
            var sourceAnimator = newEnemy.GetComponent<Animator>();
            enemy.GetComponent<Animator>().avatar = sourceAnimator.avatar;
            Object.DestroyImmediate(sourceAnimator);
            while (newEnemy.transform.childCount > 0) newEnemy.transform.GetChild(0).SetParent(enemy.transform, false);
            var sourceLod = newEnemy.GetComponent<LODGroup>();
            if (sourceLod != null)
            {
                UnityEditorInternal.ComponentUtility.CopyComponent(sourceLod);
                UnityEditorInternal.ComponentUtility.PasteComponentAsNew(enemy.gameObject);
                enemy.GetComponent<LODGroup>().ForceLOD(index % 3);
                Check(enemy.GetComponent<LODGroup>().GetLODs().Length == 3, "Optimized enemy has all LOD tiers");
            }
            Object.DestroyImmediate(newEnemy);
            enemy.GetComponent<Animator>().Rebind(); enemy.GetComponent<Animator>().Update(0f);
            foreach (PairedTakedown pair in player.takedowns) pair.enabled = pair.animatorId == index + 1;
            Check(player.SelectTakedown(index + 1), "Select " + model + " / " + pairs[index]);
            Animator a = player.CharacterAnimator, v = enemy.GetComponent<Animator>();
            NavMesh.SamplePosition(player.transform.position, out NavMeshHit floor, 1f, NavMesh.AllAreas);
            Check(CharacterActivator.TryGetVisibleBounds(activator.ActiveModel.GetComponentsInChildren<Renderer>(), out Bounds bounds) &&
                Mathf.Abs(bounds.min.y - floor.position.y) < .025f, "Visible player feet meet the navigation floor: " + model);
            Vector3 visualPosition = a.transform.localPosition;
            if (ahmedReplacementRegression)
            {
                // Exercise the real click chase with an explicit selected pair,
                // rather than starting the animation directly at contact range.
                Set(player, "enableTakedownCamera", false);
                player.SetClickToMove(true);
                if (index == 0)
                {
                    // At the walkable boundary, the old cached contact places the
                    // attacker off-mesh even though the rear approach is reachable.
                    // This reproduces waiting behind the enemy without committing.
                    enemy.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -12.7f));
                    player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -14));
                }
                else player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -5));
                player.StartCoroutine((IEnumerator)Call(player, "FollowEnemy", enemy));
                double approachDeadline = EditorApplication.timeSinceStartup + 8;
                while (!player.IsAttacking)
                {
                    if (EditorApplication.timeSinceStartup > approachDeadline)
                        throw new Exception("Ahmed click chase never starts pair " + (index + 1) + "; position=" + player.transform.position);
                    yield return null;
                }
                Check(enemy.IsBeingExecuted, "Click chase commits selected Ahmed pair " + (index + 1));
            }
            else StartAttack();
            if (index == 0)
            {
                player.enabled = false;
                Check(!enemy.IsBeingExecuted && !enemy.isDead && !player.IsAttacking &&
                    Vector3.Distance(a.transform.localPosition, visualPosition) < .001f,
                    "Cancelling restores the new visual and releases the enemy: " + model);
                player.enabled = true;
                if (ahmedReplacementRegression) enemy.GetComponent<NavMeshAgent>().Warp(Vector3.zero);
                player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, -1.2f));
                StartAttack();
            }
            Check(PairedTakedownAlignment.TryGetOffset(a, v, player.takedowns[index], player.transform, enemy.transform, out _),
                "Current avatars have calibrated contacts: " + model);
            Check(a.GetCurrentAnimatorStateInfo(0).IsName(pairs[index] + "_Att"), "Nested model plays the chosen attack");
            Time.timeScale = 1;
            for (int frame = 0; frame < 4; frame++) yield return null;
            // Inject a phase error independent of speed. The runtime must recover
            // on the next LateUpdate, not merely give both animators equal speeds.
            float phase = a.GetCurrentAnimatorStateInfo(0).normalizedTime;
            v.Play(pairs[index] + "_Vic", 0, phase + .12f); v.Update(0f);
            yield return null; yield return null;
            Check(Mathf.Abs(a.GetCurrentAnimatorStateInfo(0).normalizedTime - v.GetCurrentAnimatorStateInfo(0).normalizedTime) < .005f,
                "Phase drift recovers: " + model + " / " + pairs[index]);
            player.SetCombatPaused(true);
            float paused = a.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return null; yield return null;
            Check(Mathf.Abs(a.GetCurrentAnimatorStateInfo(0).normalizedTime - paused) < .001f && v.speed == 0,
                "Pausing preserves the selected pair");
            // Inspect the actual animated contact interval, after the real
            // navigation alignment and visual grounding have been applied.
            Vector2 window = PairedTakedownAlignmentSetup.ContactWindow(index);
            Vector3 originalOffset = new Vector3(0, 0, -.7f) - (player.transform.position - enemy.transform.position);
            originalOffset.y = 0;
            float alignedError = 0, previousError = 0, verticalError = 0;
            for (int sample = 0; sample < 9; sample++)
            {
                float time = Mathf.Lerp(window.x, window.y, sample / 8f);
                a.Play(pairs[index] + "_Att", 0, time); v.Play(pairs[index] + "_Vic", 0, time);
                a.Update(0f); v.Update(0f);
                Vector3 delta = PairedTakedownAlignmentSetup.Contact(a, index, true) - PairedTakedownAlignmentSetup.Contact(v, index, false);
                verticalError += delta.y * delta.y;
                delta.y = 0;
                alignedError += delta.sqrMagnitude;
                previousError += (delta + originalOffset).sqrMagnitude;
            }
            Debug.Log("CONTACT " + model + " / " + pairs[index] + " rms=" + Mathf.Sqrt(alignedError / 9f) +
                " vertical=" + Mathf.Sqrt(verticalError / 9f) + " previous=" + Mathf.Sqrt(previousError / 9f) + " roots=" + (player.transform.position - enemy.transform.position));
            Check(Mathf.Sqrt(alignedError / 9f) < .25f && alignedError < previousError,
                "Contact error improves over fixed spacing: " + model + " / " + pairs[index]);
            a.Play(pairs[index] + "_Att", 0, paused); v.Play(pairs[index] + "_Vic", 0, paused);
            a.Update(0f); v.Update(0f);
            player.SetCombatPaused(false); Time.timeScale = 20;
            var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
            Check(enemy.isDead && missionCompletions == 1 && !player.IsAttacking, "New rigs complete one kill and score once");
            Check(Vector3.Distance(a.transform.localPosition, visualPosition) < .001f, "Player visual offset is restored");
            Cleanup(); Object.DestroyImmediate(catalog);
        }
        NavMesh.RemoveAllNavMeshData();
    }

    static IEnumerator CameraRegressions()
    {
        yield return null;
        ValidateSilhouetteScopes();
        SetupNavigation();
        var grounded = GroundedCameraTests();
        while (grounded.MoveNext()) yield return null;
        var motion = CinematicMotionTests();
        while (motion.MoveNext()) yield return null;
        var eventVolumes = EventVolumeCameraTests();
        while (eventVolumes.MoveNext()) yield return null;
        var overhead = OverheadFallbackTests();
        while (overhead.MoveNext()) yield return null;
        var confined = ConfinedCameraTests();
        while (confined.MoveNext()) yield return null;
        NavMesh.RemoveAllNavMeshData();
    }

    static void SetupNavigation()
    {
        var settings = NavMesh.GetSettingsByID(0);
        var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(30, 0.2f, 30), transform = Matrix4x4.TRS(new Vector3(0,-0.1f,0), Quaternion.identity, Vector3.one), area = 0 } };
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Vector3.zero, new Vector3(40, 10, 40)), Vector3.zero, Quaternion.identity);
        NavMesh.AddNavMeshData(data);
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
        SetupNavigation();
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


        var groundedViews = GroundedCameraTests();
        while (groundedViews.MoveNext()) yield return null;
        var cinematicMotion = CinematicMotionTests();
        while (cinematicMotion.MoveNext()) yield return null;
        var eventVolumeViews = EventVolumeCameraTests();
        while (eventVolumeViews.MoveNext()) yield return null;
        var overheadViews = OverheadFallbackTests();
        while (overheadViews.MoveNext()) yield return null;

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

        var gameplayViews = GameplayCameraViewTests();
        while (gameplayViews.MoveNext()) yield return null;

        var confinedViews = ConfinedCameraTests();
        while (confinedViews.MoveNext()) yield return null;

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

    static IEnumerator GroundedCameraTests()
    {
        foreach (float scale in new[] { 1f, 1.8f })
        for (int optionIndex = 0; optionIndex < pairs.Length; optionIndex++)
        {
            Setup(true); SetupCameras(); yield return null; yield return null;
            player.transform.localScale = enemy.transform.localScale = Vector3.one * scale;
            foreach (var actor in new[] { player.gameObject, enemy.gameObject })
            {
                var agent = actor.GetComponent<NavMeshAgent>();
                agent.baseOffset = -0.13f;
                agent.Warp(new Vector3(actor.transform.position.x, 0, actor.transform.position.z));
            }
            CameraObstacle("Solid walkable floor", new Vector3(0, -0.1f, 0), new Vector3(30, 0.2f, 30));
            Physics.SyncTransforms();
            foreach (PairedTakedown option in player.takedowns) option.enabled = false;
            player.takedowns[optionIndex].enabled = true;
            StartAttack(); cameraBrain.ManualUpdate();
            var shot = player.GetComponent<TakedownCamera>();
            Check(shot.IsActive && CameraDownAngle(shot) < 45f,
                "A real floor retains a grounded " + pairs[optionIndex] + " opening at scale " + scale);
            var attacker = player.GetComponent<Animator>();
            var victim = enemy.GetComponent<Animator>();
            int attackerState = attacker.GetCurrentAnimatorStateInfo(0).fullPathHash;
            int victimState = victim.GetCurrentAnimatorStateInfo(0).fullPathHash;
            for (int sample = 1; sample < 30; sample++)
            {
                attacker.Play(attackerState, 0, sample / 30f);
                victim.Play(victimState, 0, sample / 30f);
                attacker.Update(0f); victim.Update(0f);
                Call(shot, "UpdateShot", true);
                if (!shot.IsActive || CameraDownAngle(shot) >= 50f)
                    foreach (var actor in new[] { attacker, victim })
                        foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand,
                            HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                            Debug.Log("Grounded failure active=" + shot.IsActive + "; pitch=" + CameraDownAngle(shot) +
                                "; " + actor.name + " " + bone + "=" + actor.GetBoneTransform(bone).position.ToString("F3"));
                Check(shot.IsActive && CameraDownAngle(shot) < 50f,
                    "Solid-floor cinematic stays grounded: " + pairs[optionIndex] + "; scale=" + scale + "; progress=" + sample + "/30");
            }
            Time.timeScale = 8;
            var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
            Cleanup();
        }
    }

    static IEnumerator CinematicMotionTests()
    {
        foreach (bool blockReturn in new[] { false, true })
        {
            Setup(true); SetupCameras(); yield return null; yield return null;
            foreach (PairedTakedown option in player.takedowns) option.enabled = false;
            player.takedowns[6].enabled = true;
            var shot = player.GetComponent<TakedownCamera>();
            Set(shot, "orbitDegrees", 0f);
            StartAttack();
            Bounds envelope = SampleComboEnvelope(shot);
            Set(shot, "framingEnvelope", (Bounds)Call(shot, "CinematicBounds", envelope));
            Set(shot, "focus", envelope.center);
            var attacker = player.GetComponent<Animator>();
            var victim = enemy.GetComponent<Animator>();
            int attackerState = attacker.GetCurrentAnimatorStateInfo(0).fullPathHash;
            int victimState = victim.GetCurrentAnimatorStateInfo(0).fullPathHash;
            var distances = new List<float>();
            foreach (float progress in new[] { 0.01f, 0.45f, 0.99f })
            {
                attacker.Play(attackerState, 0, progress); victim.Play(victimState, 0, progress);
                attacker.Update(0f); victim.Update(0f);
                Call(shot, "UpdateShot", true);
                distances.Add(Vector3.Distance(shot.VirtualCamera.transform.position, envelope.center));
                Check(shot.IsActive && !shot.IsConfined && CameraOutsideObstacles(shot.VirtualCamera.transform.position),
                    "Open-space cinematic remains active and clear through its dolly at progress " + progress);
            }
            Check(distances[0] > distances[1] * 1.12f && distances[2] > distances[1] * 1.08f,
                "The cinematic visibly pushes in, then pulls back while retaining the full animation envelope");
            attacker.Play(attackerState, 0, 0.45f); victim.Play(victimState, 0, 0.45f);
            attacker.Update(0f); victim.Update(0f);
            attacker.speed = victim.speed = 0f;
            Call(shot, "UpdateShot", true);
            double settle = EditorApplication.timeSinceStartup + 0.35;
            while (EditorApplication.timeSinceStartup < settle) yield return null;
            cameraBrain.ManualUpdate();
            Check(ActorsInFrame() && Vector3.Distance(outputCamera.transform.position, gameplayCamera.transform.position) > 5f,
                "The rendered camera leaves the overhead gameplay view and frames the pair");
            if (blockReturn)
            {
                CameraObstacle("Wall across the return blend", Vector3.Lerp(outputCamera.transform.position,
                    gameplayCamera.State.FinalPosition, 0.5f), Vector3.one);
                Physics.SyncTransforms();
            }
            shot.End(); cameraBrain.ManualUpdate();
            Check(ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera), "Ending the cinematic selects the live gameplay camera");
            Check(blockReturn ? cameraBrain.ActiveBlend == null || cameraBrain.ActiveBlend.IsComplete :
                cameraBrain.ActiveBlend != null && Mathf.Abs(cameraBrain.ActiveBlend.Duration - 0.4f) < 0.001f,
                blockReturn ? "An obstructed return cuts safely instead of traversing a wall" :
                "An open return smoothly blends out over the configured duration");
            attacker.speed = victim.speed = 1f;
            Time.timeScale = 8;
            var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
            Cleanup();
        }
    }

    static IEnumerator EventVolumeCameraTests()
    {
        Setup(true); SetupCameras(); yield return null; yield return null;
        var volumeObject = New("Aortic warehouse camera and lighting event volume");
        volumeObject.transform.position = new Vector3(0, 10, 0);
        var volume = volumeObject.AddComponent<BoxCollider>(); volume.size = new Vector3(76, 23, 61);
        var trigger = volumeObject.AddComponent<TriggerEvent>();
        var renderer = volumeObject.AddComponent<MeshRenderer>(); renderer.enabled = false;
        Physics.SyncTransforms();
        var geometry = new TakedownCameraPlacement(player.transform, enemy.transform, new Transform[0], ~0, 0.18f, 0.05f);
        Check(geometry.CanMove(new Vector3(0, 2, 0), new Vector3(1, 2, 0)),
            "An invisible solid event volume does not occupy the warehouse camera space");
        renderer.enabled = true;
        Check(!geometry.CanMove(new Vector3(0, 2, 0), new Vector3(1, 2, 0)),
            "Visible geometry with TriggerEvent still obstructs the camera, including after a renderer becomes visible");
        renderer.enabled = false;
        var invisibleWall = CameraObstacle("Separate invisible wall collision", new Vector3(0.5f, 2, 0), new Vector3(0.2f, 1, 1));
        Physics.SyncTransforms();
        Check(!geometry.CanMove(new Vector3(0, 2, 0), new Vector3(1, 2, 0)),
            "An ordinary wall collider remains solid even without a renderer");
        invisibleWall.enabled = false;
        Physics.SyncTransforms();
        StartAttack(); cameraBrain.ManualUpdate();
        var shot = player.GetComponent<TakedownCamera>();
        Check(shot.IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, shot.VirtualCamera),
            "A takedown inside a building-sized solid event box selects the cinematic camera");
        Check(volume.enabled && !volume.isTrigger && trigger.enabled && !renderer.enabled,
            "Camera filtering preserves the event volume's collider, renderer, and gameplay event settings");
        Time.timeScale = 8;
        var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
        cameraBrain.ManualUpdate();
        Check(enemy.isDead && missionCompletions == 1 && !shot.IsActive &&
            ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera),
            "An execution in a solid event volume completes once and returns to gameplay");
        Cleanup();
    }

    static IEnumerator OverheadFallbackTests()
    {
        foreach (bool blockedAtStart in new[] { false, true })
        foreach (float aspect in new[] { 16f / 9f, 9f / 16f })
        {
            Setup(true); SetupCameras(); yield return null; yield return null;
            outputCamera.aspect = aspect;
            foreach (var option in player.takedowns) option.enabled = false;
            player.takedowns[6].enabled = true;
            StartAttack();
            var shot = player.GetComponent<TakedownCamera>();
            var attacker = player.GetComponent<Animator>();
            var victim = enemy.GetComponent<Animator>();
            var envelope = SampleComboEnvelope(shot);
            attacker.speed = victim.speed = 0;
            Check(shot.IsActive && !shot.IsOverheadFallback && CameraDownAngle(shot) < 45f,
                "A clear opening retains its grounded cinematic before an obstruction");
            double settle = EditorApplication.timeSinceStartup + 0.3;
            while (EditorApplication.timeSinceStartup < settle) yield return null;
            if (blockedAtStart) { player.enabled = false; player.enabled = true; }
            float floor = Mathf.Min(envelope.min.y, 0f) - 0.25f;
            float wallTop = envelope.max.y + 4f;
            float halfX = envelope.extents.x + 0.5f, halfZ = envelope.extents.z + 0.5f;
            foreach (float side in new[] { -1f, 1f })
            {
                CameraObstacle("Side wall around the animation", new Vector3(envelope.center.x + side * (halfX + 0.1f),
                    (floor + wallTop) * 0.5f, envelope.center.z), new Vector3(0.2f, wallTop - floor, halfZ * 2 + 0.4f));
                CameraObstacle("End wall around the animation", new Vector3(envelope.center.x,
                    (floor + wallTop) * 0.5f, envelope.center.z + side * (halfZ + 0.1f)),
                    new Vector3(halfX * 2 + 0.4f, wallTop - floor, 0.2f));
            }
            CameraObstacle("Solid floor under the overhead shot", new Vector3(envelope.center.x, floor - 0.1f,
                envelope.center.z), new Vector3(halfX * 2 + 0.4f, 0.2f, halfZ * 2 + 0.4f));
            Physics.SyncTransforms();
            if (blockedAtStart) StartAttack();
            else Call(shot, "UpdateShot", false);
            cameraBrain.ManualUpdate();
            Check(shot.IsActive && shot.IsOverheadFallback && CameraDownAngle(shot) >= 70f,
                blockedAtStart ? "An obstructed opening chooses an overhead cinematic" :
                "A blocked grounded shot switches overhead during the same execution");
            Check(CameraOutsideObstacles(shot.VirtualCamera.transform.position) && ActorsInFrame() && ActorsUnobstructed(),
                "The overhead shot clears the floor and surrounding walls and reveals both actors");
            Check(cameraBrain.ActiveBlend == null || cameraBrain.ActiveBlend.IsComplete,
                "An overhead relocation does not blend through the surrounding walls");
            player.SetCombatPaused(true); player.SetCombatPaused(false);
            Check(shot.IsActive && shot.IsOverheadFallback, "Pause and resume preserve the overhead fallback");
            Vector3 heldPosition = shot.VirtualCamera.transform.position;
            Quaternion heldRotation = shot.VirtualCamera.transform.rotation;
            for (int frame = 0; frame < 8; frame++) yield return null;
            Check(Vector3.Distance(heldPosition, shot.VirtualCamera.transform.position) < 0.05f &&
                Quaternion.Angle(heldRotation, shot.VirtualCamera.transform.rotation) < 1f,
                "A held overhead pose remains stable without switching back to the blocked side");
            attacker.speed = victim.speed = 1;
            Time.timeScale = 8;
            bool stayedOverhead = true;
            var wait = UntilComplete();
            while (wait.MoveNext()) { stayedOverhead &= shot.IsActive && shot.IsOverheadFallback; yield return null; }
            Check(stayedOverhead, "The moving takedown retains a safe overhead view through completion");
            cameraBrain.ManualUpdate();
            Check(enemy.isDead && missionCompletions == 1 && !shot.IsActive && !shot.IsOverheadFallback &&
                ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera),
                "The overhead execution finishes once and restores the live gameplay camera");
            Cleanup();
        }

        Setup(true); SetupCameras(); yield return null; yield return null;
        var covered = new Bounds(new Vector3(0, 1, 0), new Vector3(2, 2, 2));
        CameraObstacle("Roof immediately over the actor bounds", new Vector3(0, 2.35f, 0), new Vector3(20, 0.5f, 20));
        Physics.SyncTransforms();
        var placement = new TakedownCameraPlacement(player.transform, enemy.transform, new Transform[0], ~0, 0.18f, 0.05f);
        Check(!placement.FindOverhead(covered, 42f, 95f, 16f / 9f, out _),
            "The overhead fallback rejects a roof with insufficient physical lens clearance");
        Cleanup();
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

    static IEnumerator GameplayCameraViewTests()
    {
        Check((int)TakedownCameraAngle.Automatic == 0 && (int)TakedownCameraAngle.Standard == 1 &&
            (int)TakedownCameraAngle.Elevated == 2,
            "New camera choices preserve the serialized values of existing views");
        foreach (var configuration in new[] {
            (angle: TakedownCameraAngle.PlayerTop, orthographic: false),
            (angle: TakedownCameraAngle.PlayerFront, orthographic: false),
            (angle: TakedownCameraAngle.PlayerTop, orthographic: true)
        })
        {
            Setup(true); SetupCameras(true);
            Quaternion rotation = Quaternion.Euler(configuration.orthographic ? 90f : 57f, 123f, 0f);
            gameplayCamera.transform.SetPositionAndRotation(new Vector3(0, 1, -0.35f) + rotation * Vector3.back * 18f, rotation);
            gameplayCamera.m_Lens.FieldOfView = 57f;
            gameplayCamera.m_Lens.ModeOverride = configuration.orthographic
                ? LensSettings.OverrideModes.Orthographic : LensSettings.OverrideModes.Perspective;
            gameplayCamera.m_Lens.OrthographicSize = 10f;
            player.takedowns[0].cameraAngle = configuration.angle;
            yield return null; yield return null;
            cameraBrain.ManualUpdate();
            CameraState original = gameplayCamera.State;
            Vector3 originalPosition = gameplayCamera.transform.position;
            Quaternion originalRotation = gameplayCamera.transform.rotation;
            StartAttack();
            var shot = player.GetComponent<TakedownCamera>();
            var personal = shot.VirtualCamera;
            var bounds = (Bounds)Call(shot, "ActorBounds");
            Check(shot.ActiveAngle == configuration.angle && shot.IsActive,
                "The selected takedown uses its gameplay-based camera choice: " + configuration.angle);
            Check(Mathf.Abs(personal.m_Lens.FieldOfView - original.Lens.FieldOfView) < 0.001f &&
                personal.m_Lens.Orthographic == configuration.orthographic,
                "Gameplay-based views copy the active gameplay lens and projection");
            if (configuration.angle == TakedownCameraAngle.PlayerTop)
            {
                Check(Quaternion.Angle(personal.transform.rotation, original.FinalOrientation) < 0.01f,
                    "Player Top preserves the gameplay heading and tilt, including straight-down views");
                Check(Mathf.Abs(Vector3.Distance(personal.transform.position, bounds.center) -
                    Vector3.Distance(original.FinalPosition, bounds.center) * 0.85f) < 0.01f,
                    "Player Top brings the gameplay view 15 percent closer");
                if (configuration.orthographic)
                    Check(Mathf.Abs(personal.m_Lens.OrthographicSize - 8.5f) < 0.01f,
                        "Orthographic Player Top also applies the modest zoom to the lens");
            }
            else
            {
                Vector3 front = Vector3.ProjectOnPlane(personal.transform.position - bounds.center, Vector3.up).normalized;
                Check(Vector3.Dot(front, player.transform.forward) > 0.999f && Mathf.Abs(CameraDownAngle(shot) - 10f) < 0.01f,
                    "Player Front faces both actors from ahead with a gentle downward angle");
            }
            double deadline = EditorApplication.timeSinceStartup + 0.4;
            while (EditorApplication.timeSinceStartup < deadline) yield return null;
            cameraBrain.ManualUpdate();
            Check(ActorsInFrame(), "Gameplay-based view frames both animated actors: " + configuration.angle);
            outputCamera.aspect = 9f / 16f;
            Call(shot, "UpdateShot", true);
            yield return null;
            cameraBrain.ManualUpdate();
            Check(ActorsInFrame(), "Gameplay-based view also frames both actors in portrait: " + configuration.angle);
            player.SetCombatPaused(true); player.enabled = false;
            Check(!shot.IsActive, "Pausing suspends the selected gameplay-based camera view");
            player.enabled = true; player.SetCombatPaused(false);
            Check(shot.IsActive && shot.VirtualCamera == personal && shot.ActiveAngle == configuration.angle,
                "Resume keeps the same camera and gameplay-based angle");
            // The live attack retains its selected view even when the next attack's option changes.
            player.takedowns[0].cameraAngle = TakedownCameraAngle.Standard;
            yield return null;
            Check(shot.ActiveAngle == configuration.angle, "An in-flight shot retains its camera choice after list edits");
            Check(gameplayCamera.transform.position == originalPosition && gameplayCamera.transform.rotation == originalRotation &&
                gameplayCamera.m_Lens.FieldOfView == 57f && gameplayCamera.m_Lens.OrthographicSize == 10f,
                "Takedown views preserve the gameplay camera's transform and lens settings");
            // Re-entering while the Brain still owns the takedown must read the gameplay camera.
            shot.Begin(player.GetComponent<Animator>(), enemy.GetComponent<Animator>(), TakedownCameraAngle.PlayerFront);
            cameraBrain.ManualUpdate();
            shot.Begin(player.GetComponent<Animator>(), enemy.GetComponent<Animator>(), TakedownCameraAngle.PlayerTop);
            Check(Quaternion.Angle(shot.VirtualCamera.transform.rotation, original.FinalOrientation) < 0.01f &&
                shot.VirtualCamera == personal && shot.VirtualCamera.m_Lens.FieldOfView == 57f,
                "Switching front to top reuses the personal camera and captures the gameplay view");
            shot.Begin(player.GetComponent<Animator>(), enemy.GetComponent<Animator>(), TakedownCameraAngle.Standard);
            Check(!personal.m_Lens.Orthographic && Mathf.Abs(personal.m_Lens.FieldOfView - 42f) < 0.01f &&
                Mathf.Abs(CameraDownAngle(shot) - 13.276f) < 0.1f,
                "Returning to Standard resets copied lens and viewing angle settings");
            Time.timeScale = 8;
            var wait = UntilComplete(); while (wait.MoveNext()) yield return null;
            cameraBrain.ManualUpdate();
            Check(!shot.IsActive && ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera) && enemy.isDead,
                "The gameplay-based takedown finishes and returns camera control to gameplay");
            Cleanup();
        }
    }

    static float CameraDownAngle(TakedownCamera shot) =>
        Mathf.Asin(Mathf.Clamp(-shot.VirtualCamera.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

    static BoxCollider CameraObstacle(string name, Vector3 position, Vector3 size)
    {
        var obstacle = New(name);
        obstacle.transform.position = position;
        var collider = obstacle.AddComponent<BoxCollider>();
        collider.size = size;
        return collider;
    }

    static bool ActorsUnobstructed(bool report = false)
    {
        foreach (Animator actor in new[] { player.GetComponent<Animator>(), enemy.GetComponent<Animator>() })
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips,
                HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                Vector3 target = actor.GetBoneTransform(bone).position;
                Vector3 ray = target - outputCamera.transform.position;
                foreach (RaycastHit hit in Physics.RaycastAll(outputCamera.transform.position, ray.normalized,
                    Mathf.Max(0, ray.magnitude - 0.04f), ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(player.transform) && !hit.collider.transform.IsChildOf(enemy.transform))
                    {
                        if (report)
                            Debug.Log("Occluded " + actor.name + " / " + bone + " by " + hit.collider.name +
                                "; output camera=" + outputCamera.transform.position + "; virtual camera=" +
                                player.GetComponent<TakedownCamera>().VirtualCamera.transform.position);
                        return false;
                    }
            }
        return true;
    }

    static bool CameraOutsideObstacles(Vector3 position)
    {
        return !Physics.OverlapSphere(position, 0.17f, ~0, QueryTriggerInteraction.Ignore).Any(collider =>
            !collider.transform.IsChildOf(player.transform) && !collider.transform.IsChildOf(enemy.transform));
    }

    static Bounds SampleComboEnvelope(TakedownCamera shot)
    {
        Animator attacker = player.GetComponent<Animator>(), victim = enemy.GetComponent<Animator>();
        int attackerState = attacker.GetCurrentAnimatorStateInfo(0).fullPathHash;
        int victimState = victim.GetCurrentAnimatorStateInfo(0).fullPathHash;
        Bounds envelope = (Bounds)Call(shot, "ActorBounds");
        // Test geometry must leave physical room for the actual animation. Walls
        // around only the initial choke pose can put later hands through concrete,
        // making a complete unobstructed view physically impossible.
        for (int sample = 0; sample <= 30; sample++)
        {
            attacker.Play(attackerState, 0, sample / 30f);
            victim.Play(victimState, 0, sample / 30f);
            attacker.Update(0f); victim.Update(0f);
            Bounds pose = (Bounds)Call(shot, "ActorBounds");
            envelope.Encapsulate(pose.min); envelope.Encapsulate(pose.max);
        }
        attacker.Play(attackerState, 0, 0f); victim.Play(victimState, 0, 0f);
        attacker.Update(0f); victim.Update(0f);
        return envelope;
    }

    static IEnumerator ConfinedCameraTests()
    {
        foreach (float aspect in new[] { 16f / 9f, 9f / 16f })
            foreach (float pitch in new[] { 13.276f, 38f, 75f })
            {
                Quaternion rotation = Quaternion.Euler(pitch, 109f, 0f);
                Bounds bounds = new Bounds(Vector3.zero, new Vector3(2f, 3f, 1.4f));
                float distance = TakedownCameraPlacement.RequiredDistance(bounds, rotation, 42f, aspect, 0.05f);
                Vector3 position = bounds.center - rotation * Vector3.forward * distance;
                bool allInside = true;
                for (int index = 0; index < 8; index++)
                {
                    Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                        (index & 1) == 0 ? -1 : 1, (index & 2) == 0 ? -1 : 1, (index & 4) == 0 ? -1 : 1));
                    Vector3 projected = Quaternion.Inverse(rotation) * (corner - position);
                    float halfHeight = projected.z * Mathf.Tan(21f * Mathf.Deg2Rad);
                    allInside &= projected.z >= 0.05f && Mathf.Abs(projected.y) <= halfHeight + 0.001f &&
                        Mathf.Abs(projected.x) <= halfHeight * aspect + 0.001f;
                }
                Check(allInside, "Framing calculation contains every bounds corner at pitch " + pitch + " and aspect " + aspect);
            }

        foreach (var configuration in new[] {
            (angle: TakedownCameraAngle.Standard, aspect: 16f / 9f, room: false),
            (angle: TakedownCameraAngle.Elevated, aspect: 16f / 9f, room: false),
            (angle: TakedownCameraAngle.Standard, aspect: 9f / 16f, room: false),
            (angle: TakedownCameraAngle.Elevated, aspect: 9f / 16f, room: false),
            (angle: TakedownCameraAngle.Standard, aspect: 16f / 9f, room: true),
            (angle: TakedownCameraAngle.Elevated, aspect: 16f / 9f, room: true)
        })
        {
            Setup(true); SetupCameras(true); yield return null; yield return null;
            foreach (PairedTakedown option in player.takedowns) option.enabled = false;
            player.takedowns[6].enabled = true; // The full-length choke leaves time to observe the shot.
            player.takedowns[6].cameraAngle = configuration.angle;
            outputCamera.aspect = configuration.aspect;
            StartAttack();
            var shot = player.GetComponent<TakedownCamera>();
            var bounds = SampleComboEnvelope(shot);
            player.enabled = false;
            float halfWidth = bounds.extents.x + (configuration.room ? 0.7f : 0.4f);
            float halfLength = bounds.extents.z + (configuration.room ? 1.5f : 6f);
            float ceiling = bounds.max.y + (configuration.room ? 0.9f : 0.5f);
            float floor = Mathf.Min(0f, bounds.min.y) - 0.2f;
            float height = ceiling - floor;
            float centerY = (floor + ceiling) * 0.5f;
            CameraObstacle("Left corridor wall", new Vector3(bounds.center.x - halfWidth - 0.1f, centerY, bounds.center.z),
                new Vector3(0.2f, height, halfLength * 2 + 0.4f));
            CameraObstacle("Right corridor wall", new Vector3(bounds.center.x + halfWidth + 0.1f, centerY, bounds.center.z),
                new Vector3(0.2f, height, halfLength * 2 + 0.4f));
            CameraObstacle("Low ceiling", new Vector3(bounds.center.x, ceiling + 0.1f, bounds.center.z),
                new Vector3(halfWidth * 2 + 0.4f, 0.2f, halfLength * 2 + 0.4f));
            CameraObstacle("Floor", new Vector3(bounds.center.x, floor - 0.1f, bounds.center.z),
                new Vector3(halfWidth * 2 + 0.4f, 0.2f, halfLength * 2 + 0.4f));
            if (configuration.room)
            {
                CameraObstacle("Room front wall", new Vector3(bounds.center.x, centerY, bounds.center.z + halfLength + 0.1f),
                    new Vector3(halfWidth * 2, height, 0.2f));
                CameraObstacle("Room back wall", new Vector3(bounds.center.x, centerY, bounds.center.z - halfLength - 0.1f),
                    new Vector3(halfWidth * 2, height, 0.2f));
            }
            Physics.SyncTransforms();
            player.enabled = true;
            StartAttack();
            cameraBrain.ManualUpdate();
            Check(shot.IsActive && shot.IsConfined, "A confined " + configuration.angle + " shot selects a viable alternate view");
            Check(CameraOutsideObstacles(shot.VirtualCamera.transform.position), "Confined camera and near-plane clearance stay outside walls and ceilings");
            Check(ActorsInFrame() && ActorsUnobstructed(), "Confined view frames and reveals both actors at aspect " + configuration.aspect);
            Check(cameraBrain.ActiveBlend == null || cameraBrain.ActiveBlend.IsComplete,
                "Entry cuts directly to the safe shot when a blend would cross a room wall or ceiling");
            Check(cameraBrain.m_DefaultBlend.m_Time == 2f, "Obstacle-safe entry preserves the normal gameplay blend settings");

            // First observe the actual animation, then hold its pose to expose camera jitter.
            for (int frame = 0; frame < 12; frame++) yield return null;
            var attackerAnimator = player.GetComponent<Animator>();
            var victimAnimator = enemy.GetComponent<Animator>();
            float speed = attackerAnimator.speed;
            float victimSpeed = victimAnimator.speed;
            attackerAnimator.speed = victimAnimator.speed = 0f;
            for (int frame = 0; frame < 12; frame++) yield return null;
            cameraBrain.ManualUpdate();
            Check(shot.IsActive && ActorsInFrame() && ActorsUnobstructed(), "Confined view retains the animated pair as the pose changes");
            Vector3 stablePosition = shot.VirtualCamera.transform.position;
            Quaternion stableRotation = shot.VirtualCamera.transform.rotation;
            float stableFov = shot.VirtualCamera.m_Lens.FieldOfView;
            float maximumMotion = 0f, maximumRotation = 0f, maximumZoom = 0f;
            for (int frame = 0; frame < 12; frame++)
            {
                yield return null;
                maximumMotion = Mathf.Max(maximumMotion, Vector3.Distance(stablePosition, shot.VirtualCamera.transform.position));
                maximumRotation = Mathf.Max(maximumRotation, Quaternion.Angle(stableRotation, shot.VirtualCamera.transform.rotation));
                maximumZoom = Mathf.Max(maximumZoom, Mathf.Abs(stableFov - shot.VirtualCamera.m_Lens.FieldOfView));
            }
            Check(maximumMotion < 0.05f && maximumRotation < 1f && maximumZoom < 0.1f,
                "Holding a pose in confined space does not fidget, swap sides, or pump the zoom");

            // A new physical obstruction must trigger one safe relocation, without
            // interpolating through its solid interior or changing the selected animation.
            CameraObstacle("New obstruction at the current camera", shot.VirtualCamera.transform.position, Vector3.one * 0.5f);
            Physics.SyncTransforms();
            for (int frame = 0; frame < 12; frame++) yield return null;
            cameraBrain.ManualUpdate();
            Check(shot.IsActive && CameraOutsideObstacles(shot.VirtualCamera.transform.position) &&
                ActorsInFrame() && ActorsUnobstructed(), "A newly blocked camera relocates to another clear, fully framed shot");
            Check(player.IsAttacking && enemy.IsBeingExecuted && !playerHidden.isActive && !enemyHidden.isActive,
                "Camera replanning preserves the execution and keeps both silhouettes disabled");
            attackerAnimator.speed = speed;
            victimAnimator.speed = victimSpeed;
            Time.timeScale = 8;
            bool stayedActive = true, stayedFramed = true, stayedVisible = true, stayedClear = true;
            double animationDeadline = EditorApplication.timeSinceStartup + 8;
            while (player.IsAttacking)
            {
                CheckNoTimeout(animationDeadline);
                stayedActive &= shot.IsActive;
                cameraBrain.ManualUpdate();
                stayedFramed &= ActorsInFrame();
                bool visible = ActorsUnobstructed();
                if (!visible && stayedVisible)
                    ActorsUnobstructed(true);
                stayedVisible &= visible;
                stayedClear &= CameraOutsideObstacles(shot.VirtualCamera.transform.position);
                yield return null;
            }
            Check(stayedActive && stayedFramed && stayedVisible && stayedClear,
                "The remaining confined combo stays cinematic, framed, visible, and clear of geometry: " +
                configuration.angle + "; active=" + stayedActive + ", framed=" + stayedFramed +
                ", visible=" + stayedVisible + ", clear=" + stayedClear);
            cameraBrain.ManualUpdate();
            Check(enemy.isDead && missionCompletions == 1 && !shot.IsActive &&
                ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera),
                "Confined takedown completes once and restores the gameplay camera");
            Cleanup();
        }

        Setup(true); SetupCameras(); yield return null; yield return null;
        CameraObstacle("No physically available cinematic space", new Vector3(0, 1, 0), Vector3.one * 12f);
        Physics.SyncTransforms();
        StartAttack(); cameraBrain.ManualUpdate();
        Check(!player.GetComponent<TakedownCamera>().IsActive && player.IsAttacking && enemy.IsBeingExecuted &&
            ReferenceEquals(cameraBrain.ActiveVirtualCamera, gameplayCamera),
            "When no full-body view can fit, gameplay retains control instead of forcing a camera into solid geometry");
        Time.timeScale = 8;
        var fallbackWait = UntilComplete(); while (fallbackWait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "An unavailable cinematic view never cancels or duplicates the takedown");
        Cleanup();

        Setup(true); SetupCameras(); yield return null; yield return null;
        StartAttack();
        var resumedShot = player.GetComponent<TakedownCamera>();
        player.SetCombatPaused(true);
        CameraObstacle("Space becomes unavailable while paused", new Vector3(0, 1, 0), Vector3.one * 12f);
        Physics.SyncTransforms();
        player.SetCombatPaused(false); cameraBrain.ManualUpdate();
        Check(!resumedShot.IsActive && !resumedShot.VirtualCamera.gameObject.activeSelf && player.IsAttacking,
            "Resuming into unavailable space keeps the unsafe cinematic disabled without cancelling the attack");
        Time.timeScale = 8;
        fallbackWait = UntilComplete(); while (fallbackWait.MoveNext()) yield return null;
        Check(enemy.isDead && missionCompletions == 1, "A camera fallback after pause still completes the original attack once");
        Cleanup();
    }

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
