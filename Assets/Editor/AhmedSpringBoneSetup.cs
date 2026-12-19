using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Targeted refresh: keeps the shared prefab GUID/root and catalog/menu references.</summary>
public static class AhmedSpringBoneSetup
{
    public const string ModelPath = "Assets/Model/Ahmed New Models/Ahmed/Ahmed.fbx";
    public const string PrefabPath = "Assets/Prefabs/PlayableCharacters/Ahmed.prefab";

    [MenuItem("Tools/Lt Ahmed/Secondary Motion/Refresh Ahmed Model and Hair")]
    public static void RefreshAhmed()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Refresh Ahmed outside Play mode.");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (source == null) throw new InvalidOperationException("Missing " + ModelPath);
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        if (importer.optimizeGameObjects) throw new InvalidOperationException("Disable Optimize Game Objects on Ahmed so the secondary transforms remain accessible.");
        EnsureMixamoMapping(importer, source);
        source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Reinstantiate the FBX to discard old imported file-ID and evaluated-pose overrides.
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, root.scene);
            model.transform.SetParent(root.transform, false);
            var animator = model.GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman) throw new InvalidOperationException("Ahmed requires a valid humanoid Avatar.");
            // Use the existing controller as-is. Do not sample it into serialized bone overrides.
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PlayableCharacters/Ahmed.mat");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("Ahmed has no renderer.");
            foreach (Renderer renderer in renderers)
            {
                if (material != null) renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                renderer.renderingLayerMask = 257;
            }
            Normalize(model.transform, renderers);

            var rig = root.GetComponent<SpringBoneRig>();
            if (rig == null) rig = root.AddComponent<SpringBoneRig>();
            rig.animator = animator; rig.motionRoot = root.transform;
            SpringBoneAuthoring.DiscoverHair(rig, SpringBoneAuthoring.Profile("AhmedLocs"));
            SpringBoneAuthoring.FitVolumes(rig);
            if (rig.chains.Length == 0 || rig.chains.Any(c => c.profile == null))
                throw new InvalidOperationException("Ahmed's hair bones or Locs physics profile are missing.");
            // The combined skin must allow the simulated tips outside the imported bounds.
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Bounds local = skin.localBounds;
                float padding = .2f / Mathf.Max(.001f, Mathf.Abs(skin.transform.lossyScale.x));
                // CharacterActivator sizes the visual from renderer height; keep
                // that height while allowing strands to swing sideways.
                local.Expand(new Vector3(padding, 0, padding));
                skin.localBounds = local;
            }
            // Imported renderer axes can be slightly tilted, so horizontal local
            // padding may add a little world-space height. Normalize the final bounds.
            Normalize(model.transform, renderers);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        PairedTakedownAlignmentSetup.EnsureCharacter("Ahmed");
        Debug.Log("Refreshed Ahmed's shared model prefab and secondary hair chains. Catalog, menu instances and gameplay use the same prefab reference.");
    }

    static void Normalize(Transform model, Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        model.localScale *= 2.2f / Mathf.Max(.001f, bounds.size.y);
        bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        model.localPosition -= Vector3.up * bounds.min.y;
    }

    static void EnsureMixamoMapping(ModelImporter importer, GameObject source)
    {
        // Automatic mapping can guess hair branches as optional eyes/jaw. Map only
        // named Mixamo humanoid joints, leaving every extra weighted bone untouched.
        var names = new HashSet<string>(source.GetComponentsInChildren<Transform>(true).Select(t => t.name));
        var human = new List<HumanBone>();
        for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
        {
            string name = ((HumanBodyBones)i).ToString();
            string mixamo = name == "Chest" ? "Spine1" : name == "UpperChest" ? "Spine2" : name;
            foreach (string side in new[] { "Left", "Right" }) if (name.StartsWith(side, StringComparison.Ordinal))
            {
                string part = name.Substring(side.Length);
                if (part == "UpperLeg") mixamo = side + "UpLeg";
                else if (part == "LowerLeg") mixamo = side + "Leg";
                else if (part == "UpperArm") mixamo = side + "Arm";
                else if (part == "LowerArm") mixamo = side + "ForeArm";
                else if (part == "Toes") mixamo = side + "ToeBase";
                foreach (string finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                    if (part.StartsWith(finger, StringComparison.Ordinal))
                    {
                        string segment = part.Substring(finger.Length);
                        int number = segment == "Proximal" ? 1 : segment == "Intermediate" ? 2 : 3;
                        mixamo = side + "Hand" + (finger == "Little" ? "Pinky" : finger) + number;
                    }
            }
            string candidate = "mixamorig:" + mixamo;
            if (names.Contains(candidate)) human.Add(new HumanBone { boneName = candidate,
                humanName = HumanTrait.BoneName[i], limit = new HumanLimit { useDefaultValues = true } });
        }
        var description = importer.humanDescription;
        if (description.human.Length == human.Count && description.human.All(b => human.Any(h => h.boneName == b.boneName && h.humanName == b.humanName))) return;
        description.human = human.ToArray();
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription = description;
        importer.SaveAndReimport();
    }
}
