using System;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEngine;

public static class OctaneSpringBoneSetup
{
    public const string PrefabPath = "Assets/Prefabs/PlayableCharacters/Octane.prefab";
    public const string ModelPath = "Assets/Model/Ahmed New Models/Octane/Octane.fbx";

    [MenuItem("Tools/Lt Ahmed/Secondary Motion/Set Up Octane Model and Hair")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Set up Octane's hair outside Play mode.");
        KeepHairOutsideAvatar();
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var animator = root.GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman || !animator.avatar.isValid)
                throw new InvalidOperationException("Octane requires a valid humanoid Animator.");
            // Clear the previous FBX's evaluated bone poses without replacing
            // the nested instance: menu Animator overrides keep their identity.
            var model = PrefabUtility.GetNearestPrefabInstanceRoot(animator.gameObject);
            if (model == null || model == root)
                throw new InvalidOperationException("Octane requires its nested FBX instance.");
            PrefabUtility.RevertPrefabInstance(model, InteractionMode.AutomatedAction);
            animator = model.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PlayableCharacters/Octane.mat");
            if (material == null) throw new InvalidOperationException("Missing Octane material.");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                renderer.renderingLayerMask = 257;
            }
            string sourcePath = AssetDatabase.GetAssetPath(animator.avatar);
            var importer = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if (importer == null || importer.optimizeGameObjects)
                throw new InvalidOperationException("Keep Octane's imported bone transforms accessible.");

            var rig = root.GetComponent<SpringBoneRig>();
            if (rig == null) rig = root.AddComponent<SpringBoneRig>();
            rig.animator = animator;
            rig.motionRoot = root.transform;
            SpringBoneAuthoring.DiscoverHair(rig, SpringBoneAuthoring.Profile("RestrainedLocs"));
            if (rig.chains.Length == 0 || rig.chains.Any(chain => chain.profile == null))
                throw new InvalidOperationException("Octane's hair chains or Locs profile are missing.");

            // Start with imported bounds on every run so padding never accumulates.
            // Keep the existing FBX instance and all inherited menu references.
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            animator.transform.localScale = source.transform.localScale;
            animator.transform.localPosition = source.transform.localPosition;
            var sourceSkins = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Bounds sourceBounds = sourceSkins[0].bounds;
            foreach (var skin in sourceSkins) sourceBounds.Encapsulate(skin.bounds);
            float normalizedScale = 2.2f / sourceBounds.size.y;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var original = sourceSkins.Single(renderer => renderer.name == skin.name);
                Bounds bounds = original.localBounds;
                float scale = Mathf.Max(.001f, Mathf.Abs(original.transform.lossyScale.x) * normalizedScale);
                bounds.Expand(new Vector3(.2f / scale, 0, .2f / scale));
                skin.localBounds = bounds;
            }
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds visual = renderers[0].bounds;
            foreach (var renderer in renderers) visual.Encapsulate(renderer.bounds);
            animator.transform.localScale *= 2.2f / visual.size.y;
            visual = renderers[0].bounds;
            foreach (var renderer in renderers) visual.Encapsulate(renderer.bounds);
            animator.transform.localPosition -= Vector3.up * (visual.min.y - root.transform.position.y);
            SpringBoneAuthoring.FitVolumes(rig);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        PairedTakedownAlignmentSetup.EnsureCharacter("Octane");
        Debug.Log("Connected Octane's hair spring chains, Locs profile, and head/shoulder collision volumes.");
    }

    static void KeepHairOutsideAvatar()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (source == null) throw new InvalidOperationException("Missing " + ModelPath);
        var animator = source.GetComponentInChildren<Animator>(true);
        if (animator == null || !animator.isHuman)
            throw new InvalidOperationException("Octane requires a humanoid Avatar.");
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        var scalp = head.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Hair");
        var hairNames = scalp.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        var description = importer.humanDescription;
        // Preserve the body mapping and keep the scalp and strands outside
        // humanoid ownership. Store an explicit mapping for the replacement rig.
        description.human = description.human.Where(bone => !hairNames.Contains(bone.boneName)).ToArray();
        importer.humanDescription = description;
        importer.SaveAndReimport();
    }
}
