using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class TakedownSetupValidation
{
    [Serializable] public class Pair { public int id, angle; public bool enabled; public string attacker, victim; }
    [Serializable] public class Profile { public string scene; public bool direct_orbit, cinematic_enabled, paired_takedowns; public Pair[] pairs; }
    [Serializable] public class Manifest { public Profile[] profiles; public int enemy_instances; }
    const string Result = "/private/tmp/lt-ahmed-takedown-setup-result.txt";
    const string Folder = "Assets/Fixtures/TakedownSetup/";
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static string error;
    static int checks, samples;
    static double deadline;
    static PlayerScript player;
    static NPCController enemy;
    static Camera output;
    static CinemachineBrain brain;
    static PlayerCameraOrbit orbit;
    static TakedownCamera shot;
    static GameObject rig;
    static Manifest manifest;
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static T FixtureField<T>(string name) => (T)typeof(TakedownValidation).GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; Debug.Log("PASS: " + message); }
    static IEnumerator Wait(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }

    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack; };
        manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder + "manifest.json"));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
        routines.Push(Tests()); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timed out");
            while (routines.Count > 0)
            {
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            File.WriteAllText(Result, $"PASS: {checks} checks; {manifest.profiles.Length} gameplay scene contracts; {manifest.enemy_instances} enemy contracts; {samples} camera entries\n");
            EditorApplication.update -= Tick; EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Result, "FAIL: " + e + "\n");
            EditorApplication.update -= Tick; EditorApplication.Exit(1);
        }
    }
    static void Graphs()
    {
        foreach (string role in new[] { "player", "enemy" })
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/" + role + "Anim.controller");
            Check(controller != null && controller.parameters.Any(p => p.name == "Takedown" && p.type == AnimatorControllerParameterType.Bool) &&
                controller.parameters.Any(p => p.name == "TakedownId" && p.type == AnimatorControllerParameterType.Int), role + " controller has the paired animation selectors");
            var machine = controller.layers[0].stateMachine;
            foreach (Pair option in manifest.profiles.First(p => p.scene == "PAPER TRAIL PROTOCOL").pairs)
            {
                string name = (role == "player" ? option.attacker : option.victim).Split('.').Last();
                var state = machine.states.Single(c => c.state.name == name).state;
                var route = machine.anyStateTransitions.Single(t => t.destinationState == state && t.conditions.Any(c => c.parameter == "TakedownId" && c.threshold == option.id));
                Check(state.motion is AnimationClip clip && !clip.isLooping && !route.hasExitTime && route.duration == 0f && !route.canTransitionToSelf &&
                    route.conditions.Any(c => c.parameter == "Takedown" && c.mode == AnimatorConditionMode.If), role + " connected non-looping pair: " + name);
            }
        }
    }
    static void SetupActors()
    {
        Fixture("Setup", true, false, false);
        player = FixtureField<PlayerScript>("player"); enemy = FixtureField<NPCController>("enemy");
        enemy.enabled = false; enemy.GetComponent<NavMeshAgent>().isStopped = true;
        player.GetComponent<Animator>().applyRootMotion = false;
        var dynamicCamera = player.GetComponent<TakedownCamera>();
        if (dynamicCamera != null) Object.DestroyImmediate(dynamicCamera);
        rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "CameraRig.prefab"), player.transform, false);
        shot = rig.GetComponent<TakedownCamera>(); Set(player, "takedownCamera", shot);
        rig.SetActive(true);
    }
    static IEnumerator Tests()
    {
        yield return null;
        Graphs();
        var serialized = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "SerializedPlayer.prefab");
        Check(serialized != null && serialized.GetComponent<PlayerScript>() != null, "Authored Player camera serialization imports through Unity");
        var configured = serialized.GetComponent<TakedownCamera>();
        Check(configured != null && Get<TakedownCamera>(serialized.GetComponent<PlayerScript>(), "takedownCamera") == configured && Get<bool>(serialized.GetComponent<PlayerScript>(), "enableTakedownCamera"),
            "Player's serialized camera field resolves its authored camera component");
        Check(configured.VirtualCamera != null && !configured.VirtualCamera.gameObject.activeSelf, "Serialized Cinemachine shot is assigned and inactive before use");
        Check(serialized.GetComponents<TakedownCamera>().Length == 1, "Inherited Player has one camera helper");
        Fixture("SetupNavigation"); SetupActors();
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(CinemachineBrain)); cameraObject.tag = "MainCamera";
        output = cameraObject.GetComponent<Camera>(); output.aspect = 16f / 9f; output.fieldOfView = 62f;
        brain = cameraObject.GetComponent<CinemachineBrain>();
        orbit = cameraObject.AddComponent<PlayerCameraOrbit>(); Set(orbit, "player", player);
        Set(orbit, "cameraDriversToSuspend", new Behaviour[] { brain }); Set(orbit, "distance", 15f);
        var gameplay = new GameObject("Gameplay Camera").AddComponent<CinemachineVirtualCamera>(); gameplay.Priority = 10;
        gameplay.transform.position = new Vector3(0, 16, -12); gameplay.transform.LookAt(Vector3.zero);
        foreach (Profile profile in manifest.profiles)
        {
            player.enableClickToMove = !profile.direct_orbit;
            yield return Wait(.04f);
            Check(profile.paired_takedowns && profile.cinematic_enabled && shot.VirtualCamera != null, profile.scene + ": required scene camera flags and authored shot exist");
            if (!profile.direct_orbit) brain.ManualUpdate();
            var attacker = player.GetComponent<Animator>(); var victim = enemy.GetComponent<Animator>();
            foreach (Pair option in profile.pairs.Where(p => p.enabled))
            {
                string a = option.attacker.Contains(".") ? option.attacker : "Base Layer." + option.attacker;
                string v = option.victim.Contains(".") ? option.victim : "Base Layer." + option.victim;
                Check(attacker.HasState(0, Animator.StringToHash(a)) && victim.HasState(0, Animator.StringToHash(v)), profile.scene + ": both enabled animation states resolve for ID " + option.id);
                PairedTakedown.SetAnimatorSelection(attacker, true, option.id); PairedTakedown.SetAnimatorSelection(victim, true, option.id);
                attacker.Play(a, 0, 0f); attacker.Update(0f); victim.Play(v, 0, 0f); victim.Update(0f);
                var angle = option.angle == 0 && option.attacker.Contains("GrabFlipHeadStomp") ? TakedownCameraAngle.Elevated : (TakedownCameraAngle)option.angle;
                shot.Begin(attacker, victim, angle); brain.ManualUpdate();
                Check(shot.IsActive && brain.enabled && !orbit.IsControlling, profile.scene + ": camera enters ID " + option.id + " and releases direct gameplay control");
                attacker.Play(a, 0, .5f); attacker.Update(0f); victim.Play(v, 0, .5f); victim.Update(0f);
                typeof(TakedownCamera).GetMethod("UpdateShot", Private).Invoke(shot, new object[] { true });
                Check(shot.IsActive, profile.scene + ": shot frames the animated midpoint for ID " + option.id);
                shot.End();
                Check(!shot.IsActive && (!profile.direct_orbit || orbit.IsControlling), profile.scene + ": camera returns gameplay control for ID " + option.id);
                samples++;
            }
        }
        // Actual attack/score/camera integration with PAPER TRAIL's repaired setup.
        Object.DestroyImmediate(rig); Fixture("Cleanup"); SetupActors();
        Set(orbit, "player", player); player.enableClickToMove = false;
        foreach (var option in player.takedowns) option.enabled = true;
        Set(player, "movementCamera", output.transform);
        yield return Wait(.1f);
        // Camera sampling keeps AI disabled. Real combat requires an enabled NPC.
        enemy.enabled = true;
        yield return Wait(.04f);
        enemy.GetComponent<NavMeshAgent>().Warp(Vector3.zero);
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(0f, 0f, -1.2f));
        enemy.transform.rotation = Quaternion.identity;
        Check(player.SelectTakedown(5), "PAPER TRAIL setup selects a real manual takedown");
        player.GetComponent<Animator>().speed = 8f;
        Check(player.TryBeginRearAttack(enemy) && player.IsAttacking && shot.IsActive, "PAPER TRAIL setup commits synchronized combat and the authored shot together");
        float end = Time.time + 8f;
        while (player.IsAttacking && Time.time < end) yield return null;
        Check(!player.IsAttacking && enemy.isDead && !shot.IsActive && orbit.IsControlling, "Actual takedown completes, kills the victim, and restores the gameplay camera");
        Check(FixtureField<int>("missionCompletions") == 1, "Actual takedown reports mission completion exactly once");
        Object.DestroyImmediate(rig); Fixture("Cleanup"); Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(gameplay.gameObject);
    }
}
