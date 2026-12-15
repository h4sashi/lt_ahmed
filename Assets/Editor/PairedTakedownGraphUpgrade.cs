using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Run the graph migration inside Unity so existing loaded controllers and their
// subassets are updated together. Reimporting externally edited YAML alone could
// leave the editor holding an older state-machine graph and disconnected copies.
public static class PairedTakedownGraphUpgrade
{
    const string CompletionPath = "Library/PairedTakedownGraphUpgrade-v7.txt";

    [InitializeOnLoadMethod]
    static void ScheduleUpgrade()
    {
        if (!Application.isBatchMode && !File.Exists(CompletionPath))
            EditorApplication.update += UpgradeWhenReady;
    }

    static void UpgradeWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        EditorApplication.update -= UpgradeWhenReady;
        try { RepairProjectControllers(); }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    [MenuItem("Tools/Combat/Repair Paired Takedown Controllers")]
    public static void RepairProjectControllers()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Repair the takedown controllers outside Play Mode.");

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        PlayerScript player = prefab != null ? prefab.GetComponent<PlayerScript>() : null;
        if (player == null || player.takedowns == null)
            throw new InvalidOperationException("The Player prefab needs its paired takedown list.");

        var report = new StringBuilder();
        var options = player.takedowns.Concat(new[] { PairedTakedown.DefaultStab }).ToList();
        Repair("Assets/Animation/playerAnim.controller", options, true, report);
        Repair("Assets/Animation/enemyAnim.controller", options, false, report);
        foreach (PlayerScript scenePlayer in UnityEngine.Object.FindObjectsByType<PlayerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Animator animator = scenePlayer.GetComponent<Animator>();
            report.AppendLine("Scene Player: " + scenePlayer.name + "; controller=" +
                (animator != null ? AssetDatabase.GetAssetPath(animator.runtimeAnimatorController) : "missing") +
                "; enabled=" + scenePlayer.enablePairedTakedowns);
        }
        var enemyAssignments = UnityEngine.Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(enemy => enemy.GetComponent<Animator>())
            .Where(animator => animator != null)
            .GroupBy(animator => AssetDatabase.GetAssetPath(animator.runtimeAnimatorController));
        foreach (var assignment in enemyAssignments)
            report.AppendLine("Scene enemies: " + assignment.Count() + "; controller=" + assignment.Key);

        File.WriteAllText(CompletionPath, report.ToString());
        Debug.Log("Paired takedown graphs repaired and saved through Unity.\n" + report);
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    static void Repair(string path, List<PairedTakedown> options, bool attacker, StringBuilder report)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
            throw new InvalidOperationException("Missing Animator controller: " + path);
        EnsureBuiltInStates(controller, options, attacker);
        PairedTakedownSetupEditor.ConfigureController(controller, options, attacker);
        AssetDatabase.SaveAssetIfDirty(controller);
        // Confirm the saved graph, rather than merely the presence of subassets.
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (PairedTakedown option in options.Where(option => option != null))
        {
            string stateName = (attacker ? option.AttackerStatePath : option.VictimStatePath).Split('.').Last();
            AnimatorStateTransition route = machine.anyStateTransitions.SingleOrDefault(transition =>
                transition != null && transition.destinationState != null && transition.destinationState.name == stateName &&
                transition.conditions.Any(condition => condition.parameter == PairedTakedown.ActiveParameter && condition.mode == AnimatorConditionMode.If) &&
                transition.conditions.Any(condition => condition.parameter == PairedTakedown.SelectionParameter &&
                    condition.mode == AnimatorConditionMode.Equals && condition.threshold == option.animatorId));
            if (route == null || route.hasExitTime || route.duration != 0 || route.canTransitionToSelf)
                throw new InvalidOperationException("Saved graph is missing its immediate entry route: " + path + " / " + stateName);
            if (attacker && !route.destinationState.transitions.Any(transition => transition != null &&
                transition.destinationState == machine.defaultState && !transition.hasExitTime &&
                transition.conditions.Any(condition => condition.parameter == PairedTakedown.ActiveParameter && condition.mode == AnimatorConditionMode.IfNot)))
                throw new InvalidOperationException("Saved Player state is missing its return route: " + stateName);
            report.AppendLine(path + ": Any State -> " + stateName + " [Takedown=true, TakedownId=" + option.animatorId + "]" +
                (attacker ? "; -> " + machine.defaultState.name + " [Takedown=false]" : "; holds final victim pose"));
        }
    }

    // Built-in pairs can be installed directly from their matching imported clips.
    // Preserve existing states, their identities, and any custom animation settings.
    public static void EnsureBuiltInStates(AnimatorController controller, List<PairedTakedown> options, bool attacker)
    {
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        string prefix = controller.layers[0].name + ".";
        foreach (PairedTakedown option in options.Where(option => option != null))
        {
            string path = attacker ? option.AttackerStatePath : option.VictimStatePath;
            if (!path.StartsWith(prefix, StringComparison.Ordinal))
                continue;
            string name = path.Substring(prefix.Length);
            if (name.Contains(".") || machine.states.Any(child => child.state.name == name))
                continue;
            string folder = name.StartsWith("Paired_H2H_", StringComparison.Ordinal) ? "H2H_Stealth" : "Knife_Stealth";
            string clipPath = "Assets/StealthFinishers_Knife_and_Hand/Animations/" + folder + "/" + name + ".FBX";
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>().SingleOrDefault(candidate => candidate.name == name);
            if (clip == null)
                continue;
            AnimatorState state = machine.AddState(name, new Vector3(1000, 100 + option.animatorId * 60, 0));
            state.motion = clip;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
        }
    }
}
