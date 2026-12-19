using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEngine;

public static class KairoKenjiHairSetup
{
    [MenuItem("Tools/Lt Ahmed/Secondary Motion/Set Up Kairo Model and Hair")]
    public static void SetupKairo() => Setup("Kairo");

    [MenuItem("Tools/Lt Ahmed/Secondary Motion/Set Up Kenji Model and Hair")]
    public static void SetupKenji() => Setup("Kenji");

    public static void Setup(string character)
    {
        if (character != "Kairo" && character != "Kenji") throw new ArgumentException("Expected Kairo or Kenji.");
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Set up replacement models outside Play mode.");
        string modelPath = $"Assets/Model/Ahmed New Models/{character}/{character.ToLowerInvariant()}.fbx";
        string prefabPath = $"Assets/Prefabs/PlayableCharacters/{character}.prefab";
        KeepHairOutsideAvatar(character, modelPath);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var animator = root.GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman || !animator.avatar.isValid)
                throw new InvalidOperationException(character + " requires a valid humanoid Animator.");
            // Retain the FBX instance identity used by the menu's Animator override,
            // and remove the previous model's evaluated bone/renderer overrides.
            var model = PrefabUtility.GetNearestPrefabInstanceRoot(animator.gameObject);
            if (model == null || model == root) throw new InvalidOperationException("Missing nested FBX instance.");
            PrefabUtility.RevertPrefabInstance(model, InteractionMode.AutomatedAction);
            animator = model.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/PlayableCharacters/{character}.mat");
            if (material == null) throw new InvalidOperationException("Missing " + character + " material.");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                renderer.renderingLayerMask = 257;
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer.optimizeGameObjects) throw new InvalidOperationException("Keep imported hair transforms accessible.");
            var rig = root.GetComponent<SpringBoneRig>();
            if (rig == null) rig = root.AddComponent<SpringBoneRig>();
            rig.animator = animator; rig.motionRoot = root.transform;
            var profile = SpringBoneAuthoring.Profile("RestrainedLocs");
            if (profile == null) throw new InvalidOperationException("Missing Locs physics profile.");
            var chains = new List<SpringBoneRig.Chain>();
            foreach (var strand in StrandRoots(character, animator)) AddBranch(strand, profile, chains);
            rig.chains = chains.ToArray();
            if (rig.chains.Length == 0) throw new InvalidOperationException("Missing hair chains for " + character);

            // Rebuild bounds from the source, making repeated setup stable.
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            animator.transform.localScale = source.transform.localScale;
            animator.transform.localPosition = source.transform.localPosition;
            var sourceSkins = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Bounds sourceBounds = sourceSkins[0].bounds;
            foreach (var skin in sourceSkins) sourceBounds.Encapsulate(skin.bounds);
            float normalizedScale = 2.2f / sourceBounds.size.y;
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var original = sourceSkins.Single(renderer => renderer.name == skin.name);
                Bounds bounds = original.localBounds;
                float scale = Mathf.Max(.001f, Mathf.Abs(original.transform.lossyScale.x) * normalizedScale);
                bounds.Expand(new Vector3(.2f / scale, 0, .2f / scale));
                skin.localBounds = bounds;
            }
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds visual = renderers[0].bounds;
            foreach (var renderer in renderers) visual.Encapsulate(renderer.bounds);
            animator.transform.localScale *= 2.2f / visual.size.y;
            visual = renderers[0].bounds;
            foreach (var renderer in renderers) visual.Encapsulate(renderer.bounds);
            animator.transform.localPosition -= Vector3.up * (visual.min.y - root.transform.position.y);
            SpringBoneAuthoring.FitVolumes(rig);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        PairedTakedownAlignmentSetup.EnsureCharacter(character);
        Debug.Log("Integrated " + character + " replacement, hair chains, collision volumes, and takedown contacts.");
    }

    static Transform[] StrandRoots(string character, Animator animator)
    {
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) throw new InvalidOperationException("Missing humanoid Head.");
        if (character == "Kairo")
            return head.Cast<Transform>().Where(t => t.name == "Bone" || t.name.StartsWith("Bone.", StringComparison.Ordinal)).ToArray();
        // Kenji's scalp remains rigid; shared plug branches are simulated once.
        var scalp = head.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Hair");
        return scalp.Cast<Transform>().ToArray();
    }

    static void AddBranch(Transform start, SpringBoneProfile profile, List<SpringBoneRig.Chain> chains)
    {
        if (start.name.EndsWith("_end", StringComparison.OrdinalIgnoreCase)) return;
        var bones = new List<Transform> { start };
        Transform tip = start;
        while (tip.childCount == 1 && !tip.GetChild(0).name.EndsWith("_end", StringComparison.OrdinalIgnoreCase))
        {
            tip = tip.GetChild(0); bones.Add(tip);
        }
        chains.Add(new SpringBoneRig.Chain { name = start.name, profile = profile, bones = bones.ToArray(),
            tipOffset = tip.childCount > 0 ? tip.GetChild(0).localPosition : new Vector3(0, .03f, 0) });
        if (tip.childCount > 1) foreach (Transform child in tip) AddBranch(child, profile, chains);
    }

    static void KeepHairOutsideAvatar(string character, string modelPath)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (source == null) throw new InvalidOperationException("Missing " + modelPath);
        var animator = source.GetComponentInChildren<Animator>(true);
        if (animator == null || !animator.isHuman) throw new InvalidOperationException("A humanoid Avatar is required.");
        var hairNames = StrandRoots(character, animator).SelectMany(t => t.GetComponentsInChildren<Transform>(true)).Select(t => t.name).ToHashSet();
        if (character == "Kenji") hairNames.Add("Hair");
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        var description = importer.humanDescription;
        description.human = description.human.Where(bone => !hairNames.Contains(bone.boneName)).ToArray();
        importer.humanDescription = description;
        importer.SaveAndReimport();
    }
}
