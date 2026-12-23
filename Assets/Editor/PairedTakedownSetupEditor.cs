using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[CustomEditor(typeof(PlayerScript))]
public class PairedTakedownSetupEditor : Editor
{
    const string UndoLabel = "Sync Takedown Animator Transitions";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("After adding or renaming paired states, sync their Animator transitions here. Each Enabled checkbox controls random selection.", MessageType.Info);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
            if (GUILayout.Button(UndoLabel))
                SyncSelected((PlayerScript)target);
    }

    [MenuItem("CONTEXT/PlayerScript/Sync Takedown Animator Transitions")]
    static void SyncContext(MenuCommand command) => SyncSelected((PlayerScript)command.context);

    static void SyncSelected(PlayerScript player)
    {
        var controllers = new HashSet<AnimatorController>();
        foreach (NPCController enemy in FindObjectsByType<NPCController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            AnimatorController controller = Controller(enemy.GetComponent<Animator>());
            if (controller != null)
                controllers.Add(controller);
        }
        if (controllers.Count == 0)
        {
            var sharedEnemy = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/enemyAnim.controller");
            if (sharedEnemy != null)
                controllers.Add(sharedEnemy);
        }
        int routes = Synchronize(player, controllers);
        AssetDatabase.SaveAssets();
        Debug.Log("Configured " + routes + " paired takedown Animator routes.", player);
    }

    public static int Synchronize(PlayerScript player, IEnumerable<AnimatorController> enemyControllers)
    {
        AnimatorController attacker = Controller(player.GetComponent<Animator>());
        if (attacker == null || player.takedowns == null)
            throw new InvalidOperationException("The Player needs an Animator Controller and a takedown list.");

        Undo.RecordObject(player, UndoLabel);
        var usedIds = new HashSet<int>();
        foreach (PairedTakedown option in player.takedowns)
        {
            if (option == null)
                continue;
            // Integer transition thresholds are serialized as floats, so keep IDs exactly representable.
            if (option.animatorId <= 0 || option.animatorId > 16000000 || !usedIds.Add(option.animatorId))
            {
                int next = 1;
                while (usedIds.Contains(next)) next++;
                option.animatorId = next;
                usedIds.Add(next);
            }
        }

        int routes = ConfigureController(attacker, player.takedowns, true);
        foreach (AnimatorController enemy in enemyControllers.Where(controller => controller != null).Distinct())
            routes += ConfigureController(enemy, player.takedowns, false);
        EditorUtility.SetDirty(player);
        return routes;
    }

    static AnimatorController Controller(Animator animator)
    {
        RuntimeAnimatorController controller = animator != null ? animator.runtimeAnimatorController : null;
        while (controller is AnimatorOverrideController overrides)
            controller = overrides.runtimeAnimatorController;
        return controller as AnimatorController;
    }

    public static int ConfigureController(AnimatorController controller, List<PairedTakedown> options, bool attacker)
    {
        if (controller.layers.Length == 0)
            return 0;
        Undo.RecordObject(controller, UndoLabel);
        EnsureParameter(controller, PairedTakedown.ActiveParameter, AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, PairedTakedown.SelectionParameter, AnimatorControllerParameterType.Int);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        var defaultStab = PairedTakedown.DefaultStab;
        if (!options.Any(option => option != null && option.animatorId == defaultStab.animatorId) &&
            FindState(controller, attacker ? defaultStab.AttackerStatePath : defaultStab.VictimStatePath) != null)
            options = options.Concat(new[] { defaultStab }).ToList();
        // Secondary takedowns live in a shared asset rather than on the Player. Keep their routes.
        var secondary = AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>("Assets/Resources/SecondaryTakedowns.asset");
        if (secondary != null)
        {
            var known = new HashSet<int>(options.Where(option => option != null).Select(option => option.animatorId));
            options = options.Concat(secondary.Pairs.Where(pair => pair.animatorId > 0 && known.Add(pair.animatorId) &&
                FindState(controller, attacker ? pair.AttackerStatePath : pair.VictimStatePath) != null)).ToList();
        }
        Undo.RecordObject(machine, UndoLabel);
        // Remove generated routes for deleted/renamed entries as well: their old
        // IDs could otherwise redirect a newly added takedown into another state.
        foreach (AnimatorStateTransition previous in machine.anyStateTransitions.ToArray())
            if (previous.name.StartsWith("Paired Takedown ", StringComparison.Ordinal))
                machine.RemoveAnyStateTransition(previous);
        int count = 0;
        foreach (PairedTakedown option in options)
            if (option != null && AddRoute(controller, option, attacker))
                count++;
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
        if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(controller)))
            RemoveDetachedTakedownObjects(controller, options);
        return count;
    }

    // Connect one paired state without touching the routes of any other takedown.
    public static bool AddRoute(AnimatorController controller, PairedTakedown option, bool attacker)
    {
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        string path = attacker ? option.AttackerStatePath : option.VictimStatePath;
        AnimatorState state = FindState(controller, path);
        if (state == null)
        {
            Debug.LogWarning("Cannot connect " + controller.name + ": missing state '" + path + "'. Add the state and its clip, then sync again.", controller);
            return false;
        }
        foreach (AnimatorStateTransition previous in machine.anyStateTransitions.ToArray())
            if (previous.destinationState == state && previous.conditions.Any(condition => condition.parameter == PairedTakedown.ActiveParameter))
                machine.RemoveAnyStateTransition(previous);

        AnimatorStateTransition transition = machine.AddAnyStateTransition(state);
        Undo.RegisterCreatedObjectUndo(transition, UndoLabel);
        transition.name = "Paired Takedown " + option.animatorId;
        transition.AddCondition(AnimatorConditionMode.If, 0, PairedTakedown.ActiveParameter);
        transition.AddCondition(AnimatorConditionMode.Equals, option.animatorId, PairedTakedown.SelectionParameter);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0;
        transition.offset = 0;
        transition.canTransitionToSelf = false;
        transition.interruptionSource = TransitionInterruptionSource.None;
        EditorUtility.SetDirty(transition);

        if (attacker && machine.defaultState != null && machine.defaultState != state)
        {
            AnimatorStateTransition exit = state.transitions.FirstOrDefault(candidate =>
                candidate.destinationState == machine.defaultState && candidate.conditions.Any(condition =>
                    condition.parameter == PairedTakedown.ActiveParameter && condition.mode == AnimatorConditionMode.IfNot));
            if (exit == null)
            {
                Undo.RecordObject(state, UndoLabel);
                exit = state.AddTransition(machine.defaultState);
                Undo.RegisterCreatedObjectUndo(exit, UndoLabel);
                exit.AddCondition(AnimatorConditionMode.IfNot, 0, PairedTakedown.ActiveParameter);
            }
            else
                Undo.RecordObject(exit, UndoLabel);
            exit.hasExitTime = false;
            exit.hasFixedDuration = true;
            exit.duration = 0.1f;
            exit.offset = 0;
            exit.canTransitionToSelf = false;
            exit.interruptionSource = TransitionInterruptionSource.None;
            EditorUtility.SetDirty(exit);
            EditorUtility.SetDirty(state);
        }
        return true;
    }

    // A state/transition subasset can exist in the controller file without being
    // connected to its state machine. Keep the visible graph's state identity and
    // remove only detached duplicates left by the old serialized setup.
    public static void RemoveDetachedTakedownObjects(AnimatorController controller, List<PairedTakedown> options)
    {
        var states = new HashSet<AnimatorState>();
        var transitions = new HashSet<AnimatorStateTransition>();
        foreach (AnimatorControllerLayer layer in controller.layers)
            CollectGraph(layer.stateMachine, states, transitions);
        var names = new HashSet<string>(options.Where(option => option != null)
            .SelectMany(option => new[] { option.AttackerStatePath, option.VictimStatePath })
            .Select(path => path.Split('.').Last()));
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)))
        {
            if (asset is AnimatorState state && names.Contains(state.name) && !states.Contains(state))
                Undo.DestroyObjectImmediate(state);
            else if (asset is AnimatorStateTransition transition &&
                transition.name.StartsWith("Paired Takedown ", StringComparison.Ordinal) && !transitions.Contains(transition))
                Undo.DestroyObjectImmediate(transition);
        }
    }

    static void CollectGraph(AnimatorStateMachine machine, HashSet<AnimatorState> states, HashSet<AnimatorStateTransition> transitions)
    {
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            if (transition != null) transitions.Add(transition);
        foreach (ChildAnimatorState child in machine.states)
        {
            states.Add(child.state);
            foreach (AnimatorStateTransition transition in child.state.transitions)
                if (transition != null) transitions.Add(transition);
        }
        foreach (ChildAnimatorStateMachine child in machine.stateMachines)
            CollectGraph(child.stateMachine, states, transitions);
    }

    static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        AnimatorControllerParameter existing = controller.parameters.FirstOrDefault(parameter => parameter.name == name);
        if (existing == null)
            controller.AddParameter(name, type);
        else if (existing.type != type)
            throw new InvalidOperationException(controller.name + ": " + name + " must be a " + type + " parameter.");
    }

    static AnimatorState FindState(AnimatorController controller, string path)
    {
        string prefix = controller.layers[0].name + ".";
        if (string.IsNullOrEmpty(path) || !path.StartsWith(prefix, StringComparison.Ordinal))
            return null;
        string[] segments = path.Substring(prefix.Length).Split('.');
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        for (int index = 0; index < segments.Length - 1; index++)
        {
            machine = machine.stateMachines.Select(child => child.stateMachine).FirstOrDefault(child => child.name == segments[index]);
            if (machine == null)
                return null;
        }
        return machine.states.Select(child => child.state).FirstOrDefault(state => state.name == segments[segments.Length - 1]);
    }
}
