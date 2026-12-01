using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Native Unity integration and numerical checks. Prepared by prepare_spring_bone_validation.py.
public static class SpringBoneValidation
{
    const string Result = "/private/tmp/lt-ahmed-spring-result.txt";
    static readonly List<string> results = new List<string>();
    static IEnumerator routine;
    static double deadline;
    static string runtimeError;
    static int assertions;

    static void Check(bool value, string message)
    {
        assertions++;
        if (!value) throw new Exception(message);
    }

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AhmedSpringBoneSetup.RefreshAhmed();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AhmedSpringBoneSetup.PrefabPath);
            var rig = prefab.GetComponent<SpringBoneRig>();
            Check(rig != null && rig.animator.isHuman, "Shared Ahmed prefab has a humanoid spring rig");
            Check(rig.chains.Sum(c => c.bones.Length) == 21, "Ahmed has all 21 weighted strands");
            Check(rig.chains.SelectMany(c => c.bones).Distinct().Count() == 21, "No shared branch joints");
            Check(rig.collisionVolumes.Length == 2, "Head sphere and shoulder capsule connected");
            Check(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 1, "Combined body/hair skin retained");
            var boundsInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var skin = boundsInstance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Check(Mathf.Abs(skin.bounds.size.y - 2.2f) < .01f, "Normalized height stays compatible with existing gameplay sizing; bounds=" + skin.bounds);
                Check(Mathf.Abs(skin.bounds.min.y) < .01f, "Normalized model rests at prefab floor; bounds=" + skin.bounds);
            }
            finally { Object.DestroyImmediate(boundsInstance); }
            Check(rig.chains.All(c => c.profile != null), "Every chain has its physics profile");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab, out string guid, out long id);
            Check(guid == "96daedb585196497ba0794d8fa6054c5" && id == 9119394183299588612, "Catalog/menu prefab GUID and root fileID retained");
            Check(rig.animator.runtimeAnimatorController == AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller"), "Existing Animator Controller connected");
            results.Add("Prefab: 21 weighted secondary bones, " + rig.chains.Length + " nonoverlapping chains, combined skin, shared GUID/root, existing controller, head/shoulder volumes.");
            NumericalChecks();
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            routine = PlayChecks(); deadline = EditorApplication.timeSinceStartup + 120;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception error) { Finish(error); }
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (runtimeError != null) throw new Exception(runtimeError);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Play checks timed out");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }

    static void Finish(Exception error)
    {
        string report = (error == null ? "PASS: " : "FAIL: ") + assertions + " assertions\n" + string.Join("\n", results) + "\n" + error;
        File.WriteAllText(Result, report);
        Debug.Log(report);
        EditorApplication.Exit(error == null ? 0 : 1);
    }

    static SpringBoneRig Fixture(out Transform first, out Transform second, out SpringBoneProfile profile)
    {
        var root = new GameObject("Spring numerical fixture");
        first = new GameObject("Hair_L_01").transform; first.SetParent(root.transform, false);
        second = new GameObject("Hair_L_02").transform; second.SetParent(first, false); second.localPosition = Vector3.down;
        first.localRotation = Quaternion.Euler(0, 0, 12);
        profile = ScriptableObject.CreateInstance<SpringBoneProfile>();
        profile.gravity = Vector3.zero; profile.inertia = 1; profile.maxAngle = 35;
        var rig = root.AddComponent<SpringBoneRig>(); rig.enabled = false;
        rig.reducedDistance = rig.sleepDistance = 0;
        rig.chains = new[] { new SpringBoneRig.Chain { name = "Test", profile = profile, bones = new[] { first, second }, tipOffset = Vector3.down * .5f } };
        rig.Rebuild(); rig.Simulate(1f / 60);
        return rig;
    }

    static void NumericalChecks()
    {
        var rig = Fixture(out var first, out var second, out var profile);
        Quaternion rest = first.localRotation, secondRest = second.localRotation;
        Vector3 restPosition = second.localPosition;
        float largest = 0;
        for (int i = 0; i < 240; i++)
        {
            rig.transform.position = new Vector3(Mathf.Sin(i * .1f) * .3f, 0, 0);
            rig.Simulate(1f / 60);
            largest = Mathf.Max(largest, Quaternion.Angle(first.localRotation, rest));
            Check(Quaternion.Angle(first.localRotation, rest) <= profile.maxAngle + .02f, "First bone cone limit");
            Check(Quaternion.Angle(second.localRotation, secondRest) <= profile.maxAngle + .02f, "Second bone cone limit");
            Check(second.localPosition == restPosition && Mathf.Abs(Vector3.Distance(first.position, second.position) - 1) < .0001f, "Rest offsets and segment length preserved");
        }
        Check(largest > 1, "Translation produces inertial follow-through");
        for (int i = 0; i < 900; i++) rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) < .1f, "Damping/stiffness settle to original pose");
        profile.gravity = new Vector3(5, -2, 0);
        for (int i = 0; i < 120; i++) rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) > .1f, "Gravity affects the chain; angle=" + Quaternion.Angle(first.localRotation, rest) + " nodes=" + rig.SimulatedBoneCount + " pose=" + first.localRotation.eulerAngles);
        rig.transform.position += Vector3.right * 20; rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "Teleport resets immediately");
        rig.transform.rotation = Quaternion.Euler(0, 160, 0); rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "Abrupt rotation resets");
        rig.transform.localScale = Vector3.one * 2; rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "Scale change resets");
        for (int i = 0; i < 60; i++) rig.Simulate(1f / 60);
        rig.Simulate(.5f);
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "Frame hitch resets");
        rig.ResetSimulation(); rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "Explicit respawn reset");
        var observer = new GameObject("LOD observer").transform;
        rig.lodObserver = observer; rig.reducedDistance = 10; rig.sleepDistance = 20;
        observer.position = rig.transform.position + Vector3.forward * 100;
        rig.Simulate(1f / 60); Check(rig.IsSleeping, "Far LOD sleeps");
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "Sleep restores rest pose");
        observer.position = rig.transform.position + Vector3.forward * 15;
        rig.Simulate(1f / 60); Check(!rig.IsSleeping, "Reduced LOD wakes");
        for (int i = 0; i < 60; i++) rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) > .1f, "Reduced LOD simulates");
        observer.position = rig.transform.position;
        rig.Simulate(1f / 60);
        Check(Quaternion.Angle(first.localRotation, rest) < .01f, "LOD transition clears old velocity");
        for (int i = 0; i < 20; i++) rig.Simulate(1f / 60);
        rig.Simulate(0); Quaternion paused = first.localRotation;
        rig.Simulate(0); Check(Quaternion.Angle(first.localRotation, paused) < .01f, "Paused pose is held");
        rig.reducedDistance = rig.sleepDistance = 0;
        for (int i = 0; i < 20; i++) rig.Simulate(1f / 60);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) rig.Simulate(1f / 60);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(allocated == 0, "Steady simulation allocated " + allocated + " managed bytes");
        results.Add("Numerical: movement inertia, settling, gravity, cone/length/rest constraints, teleport/turn/scale/hitch/reset, sleep/reduced/full LOD, pause; 1,000 warmed ticks allocated " + allocated + " bytes.");
        Object.DestroyImmediate(observer.gameObject); Object.DestroyImmediate(rig.gameObject); Object.DestroyImmediate(profile);
        CollisionChecks(false); CollisionChecks(true);
        FrameRateChecks();
        SlowFrameChecks();
    }

    static void CollisionChecks(bool capsule)
    {
        var rig = Fixture(out var first, out var second, out var profile);
        rig.chains[0].bones = new[] { first }; rig.chains[0].tipOffset = Vector3.right;
        Object.DestroyImmediate(second.gameObject);
        first.localRotation = Quaternion.identity;
        rig.Rebuild();
        profile.gravity = Vector3.down * 20; profile.stiffness = 30; profile.maxAngle = 75; profile.radius = .02f;
        rig.collisionIterations = 8;
        rig.collisionVolumes = new[] {new SpringBoneRig.CollisionVolume { anchor = rig.transform, radius = .15f,
            start = new Vector3(.7f, -.23f, capsule ? -.3f : 0), end = new Vector3(.7f, -.23f, capsule ? .3f : 0) }};
        rig.ResetSimulation(); rig.Simulate(1f / 60);
        for (int i = 0; i < 240; i++)
        {
            rig.Simulate(1f / 60);
            Vector3 tip = first.TransformPoint(Vector3.right);
            Vector3 origin = first.position, center = new Vector3(.7f, -.23f, 0);
            Vector3 segment = tip - origin;
            Vector3 closest = origin + segment * Mathf.Clamp01(Vector3.Dot(center - origin, segment) / segment.sqrMagnitude);
            Check(Vector3.Distance(closest, center) >= .17f - .003f, "Segment excluded from " + (capsule ? "capsule" : "sphere"));
            Check(Mathf.Abs(segment.magnitude - 1) < .0001f, "Collision preserves length");
        }
        results.Add("Collision: " + (capsule ? "capsule" : "sphere") + " excludes whole segment while maintaining length.");
        Object.DestroyImmediate(rig.gameObject); Object.DestroyImmediate(profile);
    }

    static void FrameRateChecks()
    {
        Quaternion reference = Quaternion.identity;
        foreach (int hz in new[] {30, 60, 120})
        {
            var rig = Fixture(out var first, out var second, out var profile);
            profile.gravity = new Vector3(5, -2, 0);
            rig.ResetSimulation(); rig.Simulate(0);
            for (int i = 0; i < hz * 2; i++) rig.Simulate(1f / hz);
            if (hz == 30) reference = first.localRotation;
            else Check(Quaternion.Angle(first.localRotation, reference) < .05f, "Fixed substeps agree at " + hz + " FPS");
            Object.DestroyImmediate(rig.gameObject); Object.DestroyImmediate(profile);
        }
        results.Add("Frame rates: matching 30/60/120 FPS under constant acceleration.");
    }

    static void SlowFrameChecks()
    {
        foreach (int hz in new[] { 6, 8, 10, 12 })
        {
            var rig = Fixture(out var first, out var second, out var profile);
            Quaternion rest = first.localRotation;
            profile.gravity = new Vector3(5, -2, 0);
            for (int i = 0; i < 120; i++)
            {
                rig.Simulate(1f / hz);
                Check(Quaternion.Angle(first.localRotation, rest) <= profile.maxAngle + .02f,
                    "Slow-frame motion stays within the angle limit");
            }
            Check(Quaternion.Angle(first.localRotation, rest) > 1,
                "Hair keeps simulating during sustained " + hz + " FPS instead of resetting");
            Object.DestroyImmediate(rig.gameObject); Object.DestroyImmediate(profile);
        }

        var slow = Fixture(out var slowBone, out var slowTip, out var slowProfile);
        var reference = Fixture(out var referenceBone, out var referenceTip, out var referenceProfile);
        slowProfile.gravity = referenceProfile.gravity = new Vector3(5, -2, 0);
        for (int frame = 0; frame < 30; frame++)
        {
            slow.transform.position = reference.transform.position = Vector3.right * (Mathf.Sin(frame * .2f) * .3f);
            slow.Simulate(.1f);
            for (int substep = 0; substep < reference.maxSubsteps; substep++)
                reference.Simulate(1f / reference.simulationHz);
            Check(Quaternion.Angle(slowBone.localRotation, referenceBone.localRotation) < .02f &&
                Quaternion.Angle(slowTip.localRotation, referenceTip.localRotation) < .02f,
                "Slow frames run exactly the configured budget of fixed steps");
            Quaternion solved = slowBone.localRotation;
            slow.Simulate(0);
            Check(Quaternion.Angle(solved, slowBone.localRotation) < .02f,
                "Excess whole steps are discarded without leaving a catch-up backlog");
        }
        Object.DestroyImmediate(slow.gameObject); Object.DestroyImmediate(slowProfile);
        Object.DestroyImmediate(reference.gameObject); Object.DestroyImmediate(referenceProfile);
        results.Add("Slow frames: sustained 6/8/10/12 FPS retains motion and angle limits; bounded fixed steps match an explicit reference without a backlog.");
    }

    static IEnumerator PlayChecks()
    {
        yield return null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AhmedSpringBoneSetup.PrefabPath);
        var instance = Object.Instantiate(prefab);
        var rig = instance.GetComponent<SpringBoneRig>();
        rig.sleepDistance = rig.reducedDistance = 0;
        yield return null; yield return null;
        Check(rig.SimulatedBoneCount == 21, "Real prefab initializes after Instantiate/Animator.Rebind path");
        var actor = rig.animator;
        Check(actor.HasState(0, Animator.StringToHash("Base Layer.Idle")), "Locomotion controller states retained");
        var bones = rig.chains.SelectMany(c => c.bones).ToArray();
        Vector3[] offsets = bones.Select(b => b.localPosition).ToArray();
        actor.Play("Idle", 0, 0); actor.Update(0);
        // The rig must run AFTER this earlier LateUpdate probe, as well as the Animator.
        var probe = instance.AddComponent<SpringBoneAnimationProbe>(); probe.bone = bones[0];
        for (int i = 0; i < 30; i++)
        {
            instance.transform.position += Vector3.right * .02f;
            yield return null;
        }
        Check(Quaternion.Angle(bones[0].localRotation, Quaternion.Euler(89, 0, 0)) > 1, "Late spring pass follows earlier animation/procedural writes");
        Object.Destroy(probe);
        for (int i = 0; i < bones.Length; i++) Check(Vector3.Distance(bones[i].localPosition, offsets[i]) < .00001f, "Real weighted bone offset retained");
        instance.SetActive(false); instance.SetActive(true); yield return null;
        Check(rig.SimulatedBoneCount == 21, "Pooled/menu character re-enable resets without losing configuration");
        rig.ResetSimulation(); yield return null;
        Check(rig.animator == actor && actor.enabled && !actor.applyRootMotion, "Animator ownership/settings retained");
        Object.Destroy(instance); yield return null;
        instance = Object.Instantiate(prefab); yield return null; yield return null;
        Check(instance.GetComponent<SpringBoneRig>().SimulatedBoneCount == 21, "Respawn/character replacement gets fresh particles");
        Object.Destroy(instance);
        results.Add("Play mode: real Ahmed skin/avatar/controller, post-animation LateUpdate, unchanged bone offsets, disable/enable pooling and character replacement.");
    }
}

[DefaultExecutionOrder(500)]
public sealed class SpringBoneAnimationProbe : MonoBehaviour
{
    public Transform bone;
    void LateUpdate() { bone.localRotation = Quaternion.Euler(89, 0, 0); }
}
