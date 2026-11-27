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

// Run in the isolated model fixture with -executeMethod RookSpringBoneValidation.Run.
public static class RookSpringBoneValidation
{
    const string Result = "/private/tmp/lt-ahmed-rook-hair-result.txt";
    static readonly List<string> results = new List<string>();
    static IEnumerator routine;
    static string runtimeError;
    static double deadline;
    static int checks;

    static void Check(bool valid, string message)
    {
        checks++;
        if (!valid) throw new Exception(message);
    }

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RookSpringBoneSetup.Setup();
            string first = File.ReadAllText(RookSpringBoneSetup.PrefabPath);
            RookSpringBoneSetup.Setup();
            Check(first == File.ReadAllText(RookSpringBoneSetup.PrefabPath), "Repeated setup must not accumulate bounds padding or change identities");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RookSpringBoneSetup.PrefabPath);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab, out string guid, out long rootId);
            Check(guid == "e077f2b89f7f44447b46e635bce42ed5" && rootId == 6921208913379647465,
                "Catalog/menu prefab identity must be retained");
            var instance = Object.Instantiate(prefab);
            try { Configuration(instance); Motion(instance); }
            finally { Object.DestroyImmediate(instance); }
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            routine = PlayChecks();
            deadline = EditorApplication.timeSinceStartup + 120;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception e) { Finish(e); }
    }

    static Transform[] HairBones(SpringBoneRig rig) => rig.chains.SelectMany(c => c.bones).ToArray();

    static void Configuration(GameObject instance)
    {
        var rig = instance.GetComponent<SpringBoneRig>();
        Check(rig != null && rig.enabled && rig.animator.isHuman, "Enabled humanoid hair rig");
        Check(rig.animator.runtimeAnimatorController == AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller"), "Existing gameplay controller retained");
        var bones = HairBones(rig);
        Check(bones.Length > 0 && bones.Distinct().Count() == bones.Length, "Nonempty nonoverlapping hair chains");
        Check(rig.chains.All(c => c.profile != null), "Every chain has its physics profile");
        var head = rig.animator.GetBoneTransform(HumanBodyBones.Head);
        var scalp = head.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Hair");
        Check(!bones.Contains(scalp) && bones.All(b => b.IsChildOf(scalp)), "Fixed scalp with only descendant strands simulated");
        var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
        var weightedHair = skin.bones.Where(b => b != null && b != scalp && b.IsChildOf(scalp) && !b.name.EndsWith("_end", StringComparison.OrdinalIgnoreCase)).Distinct().ToArray();
        Check(weightedHair.All(bones.Contains), "Every imported weighted hair strand is connected");
        Check(rig.collisionVolumes.Length == 2 && rig.collisionVolumes.All(v => v.anchor != null && v.radius > 0), "Head and shoulder collision volumes");
        Check(Mathf.Abs(skin.bounds.size.y - 2.2f) < .01f && Mathf.Abs(skin.bounds.min.y) < .01f, "Existing prefab height and floor retained");
        var imported = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(rig.animator.avatar)).GetComponentInChildren<SkinnedMeshRenderer>();
        Check(skin.localBounds.size.x > imported.localBounds.size.x && skin.localBounds.size.z > imported.localBounds.size.z, "Bounds include lateral hair movement");
        results.Add($"Configuration: {bones.Length} strand bones in {rig.chains.Length} chains; fixed scalp; all {weightedHair.Length} imported strand bones covered; Locs profile; head/shoulder collisions; 2.2-unit height and original floor.");
    }

    static void Motion(GameObject instance)
    {
        var rig = instance.GetComponent<SpringBoneRig>();
        rig.enabled = false; rig.reducedDistance = rig.sleepDistance = 0;
        var actor = rig.animator;
        actor.Rebind(); actor.Update(0f);
        rig.Rebuild();
        var bones = HairBones(rig);
        Check(rig.SimulatedBoneCount == bones.Length, "All configured bones initialize");
        var offsets = bones.Select(b => b.localPosition).ToArray();
        var rotations = bones.Select(b => b.localRotation).ToArray();
        var humans = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(i => actor.GetBoneTransform((HumanBodyBones)i)).Where(t => t != null).ToArray();
        float largest = 0;
        var states = new[] { "Idle", "Walk" }.Concat(PairedTakedownAlignmentSetup.Pairs.Select(p => p + "_Att")).ToArray();
        for (int state = 0; state < states.Length; state++)
        {
            string path = "Base Layer." + states[state];
            Check(actor.HasState(0, Animator.StringToHash(path)), "Missing animation " + path);
            PairedTakedown.SetAnimatorSelection(actor, state >= 2, state - 1);
            rig.ResetSimulation();
            for (int frame = 0; frame < 90; frame++)
            {
                instance.transform.SetPositionAndRotation(new Vector3(Mathf.Sin(frame * .08f) * .25f, 0, frame * .01f), Quaternion.Euler(0, Mathf.Sin(frame * .06f) * 30, 0));
                actor.Play(path, 0, frame / 90f); actor.Update(0f);
                var positions = humans.Select(t => t.localPosition).ToArray();
                var orientations = humans.Select(t => t.localRotation).ToArray();
                rig.Simulate(1f / 60);
                for (int i = 0; i < bones.Length; i++)
                {
                    float angle = Quaternion.Angle(bones[i].localRotation, rotations[i]);
                    Check(!float.IsNaN(angle) && angle <= 25.1f, "Hair remains within profile angle limit");
                    Check(Vector3.Distance(bones[i].localPosition, offsets[i]) < .00001f, "Hair segment rest offsets retained");
                    largest = Mathf.Max(largest, angle);
                }
                for (int i = 0; i < humans.Length; i++)
                    Check(Vector3.Distance(humans[i].localPosition, positions[i]) < .00001f && Quaternion.Angle(humans[i].localRotation, orientations[i]) < .06f,
                        "Spring pass must preserve humanoid/takedown pose");
            }
        }
        Check(largest > 1, "Hair must respond to movement");
        results.Add($"Motion: idle, walk, and all eight takedowns sampled with translation/turns; maximum strand deflection {largest:F2} degrees; segment offsets and humanoid poses preserved.");
    }

    static IEnumerator PlayChecks()
    {
        yield return null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RookSpringBoneSetup.PrefabPath);
        var instance = Object.Instantiate(prefab);
        yield return null; yield return null;
        var rig = instance.GetComponent<SpringBoneRig>();
        var bones = HairBones(rig);
        Check(rig.SimulatedBoneCount == bones.Length, "Play-mode startup initializes every strand");
        var actor = rig.animator;
        actor.Rebind(); actor.Update(0f);
        float movement = 0;
        var previous = bones.Select(b => b.localRotation).ToArray();
        for (int i = 0; i < 45; i++)
        {
            instance.transform.position += Vector3.right * .025f;
            yield return null;
            for (int b = 0; b < bones.Length; b++) movement = Mathf.Max(movement, Quaternion.Angle(bones[b].localRotation, previous[b]));
        }
        Check(movement > .1f, "Automatic LateUpdate produces strand movement after Animator.Rebind");
        instance.SetActive(false); instance.SetActive(true); yield return null; yield return null;
        Check(rig.SimulatedBoneCount == bones.Length && actor.enabled && !actor.applyRootMotion, "Menu/pooled reactivation retains configuration and Animator settings");
        Object.Destroy(instance); yield return null;
        instance = Object.Instantiate(prefab); yield return null; yield return null;
        Check(instance.GetComponent<SpringBoneRig>().SimulatedBoneCount == bones.Length, "Respawn gets a fresh working simulation");
        Object.Destroy(instance);
        results.Add("Play mode: automatic post-animation LateUpdate, Animator.Rebind, disable/enable, and respawn passed.");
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
        catch (Exception e) { Finish(e); }
    }

    static void Finish(Exception error)
    {
        string report = (error == null ? "PASS" : "FAIL") + $": {checks} checks\n" + string.Join("\n", results) + "\n" + error;
        File.WriteAllText(Result, report);
        Debug.Log(report);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
