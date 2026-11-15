using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class BodyCarrySetup
{
    [MenuItem("Tools/Combat/Rebuild Carry Controllers")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Build carry controllers outside Play mode.");
        foreach (string role in new[] { "Player", "Enemy" })
        {
            string suffix = role == "Player" ? "Att" : "Vic";
            string path = "Assets/Resources/CarryBody" + role + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            if (controller.layers.Length == 0) controller.AddLayer("Base Layer");
            var machine = controller.layers[0].stateMachine;
            var layer = controller.layers;
            layer[0].defaultWeight = 1;
            controller.layers = layer;
            foreach (var child in machine.states) machine.RemoveState(child.state);
            controller.parameters = new[] { "Run", "Stab", "Death", "Takedown" }.Select(name =>
                new AnimatorControllerParameter { name = name, type = AnimatorControllerParameterType.Bool }).ToArray();
            int index = 0;
            foreach (string phase in new[] { "Start", "WalkForward", "IdleLoop", "End" })
            {
                string name = "Paired_Stealth_CarryBody_" + phase + "_" + suffix;
                string clipPath = "Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/" + name + ".fbx";
                AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>().Single(item => item.name == name);
                var state = machine.AddState(name, new Vector3(330, 80 + index++ * 90, 0));
                state.motion = clip;
                state.iKOnFeet = false;
                if (phase == "Start") machine.defaultState = state;
                EditorUtility.SetDirty(state);
            }
            // Remove detached subassets too, so repeated rebuilds leave one
            // visible state per clip and no stale state-machine copies.
            var states = machine.states.Select(child => child.state).ToArray();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if ((asset is AnimatorState state && !states.Contains(state)) ||
                    (asset is AnimatorStateMachine other && other != machine) || asset is AnimatorStateTransition)
                    UnityEngine.Object.DestroyImmediate(asset, true);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }

    public static void BuildBatch()
    {
        try { Build(); EditorApplication.Exit(0); }
        catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
    }
}
