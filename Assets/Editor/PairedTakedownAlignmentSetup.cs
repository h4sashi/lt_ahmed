using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PairedTakedownAlignmentSetup
{
    public const string AssetPath = "Assets/Resources/PairedTakedownAlignment.asset";
    public static readonly string[] Pairs = TakedownContact.Pairs;
    // Contact intervals exclude anticipation, the airborne part of a throw and
    // the release. They keep the animation's original timing and limb arcs.
    public static Vector2 ContactWindow(int pair) => TakedownContact.ContactWindow(pair);

    public static Vector3 Contact(Animator animator, int pair, bool attacker)
    {
        Vector3 Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
        if (!attacker)
        {
            if (pair == 3) return Bone(HumanBodyBones.Chest);
            if (pair == 5 || pair == 6 || pair == 8) return Bone(HumanBodyBones.Neck);
            return Bone(HumanBodyBones.Head);
        }
        if (pair == 6) return TakedownContact.ChokeNeckPoint(animator,
            Vector3.Distance(Bone(HumanBodyBones.LeftUpperArm), Bone(HumanBodyBones.RightUpperArm)) * .22f);
        if (pair == 1) return Bone(HumanBodyBones.RightFoot);
        if (pair == 3 || pair == 5 || pair == 8) return Bone(HumanBodyBones.RightHand);
        if (pair == 4 || pair == 6) return (Bone(HumanBodyBones.LeftHand) + Bone(HumanBodyBones.RightHand)) * .5f;
        return Bone(HumanBodyBones.LeftHand);
    }

    [MenuItem("Tools/Combat/Calibrate Takedowns For Character Roster")]
    public static void Build()
    {
        // Refresh available avatars without deleting cached contacts for optional/missing models.
        Calibrate(new[] {"Ahmed", "Dial", "Lowtide", "Rook", "Switch", "Yaaz", "Kenji", "Papyrus", "Octane", "Taji", "Kairo", "Insurgent"}, true);
        EnsureEnemyModels();
    }

    public static void EnsureEnemyModels()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<EnemyModelCatalog>("Assets/Resources/EnemyModels.asset");
        if (catalog == null || catalog.models.Length == 0) return;
        Calibrate(catalog.models.Where(entry => entry.model != null).Select(entry => "Enemy:" + entry.model.name).ToArray(), true);
    }

    [MenuItem("Tools/Combat/Calibrate Ahmed Takedowns")]
    public static void CalibrateAhmed() => EnsureCharacter("Ahmed", true);

    public static void EnsureCharacter(string model, bool force = false)
    {
        var asset = AssetDatabase.LoadAssetAtPath<PairedTakedownAlignment>(AssetPath);
        if (asset == null) return;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + model + ".prefab");
        var avatar = prefab.GetComponentInChildren<Animator>(true).avatar;
        string hash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(avatar)).ToString();
        if (!force && asset.sources.Any(source => source.avatar == avatar && source.dependencyHash == hash) &&
            Pairs.All(pair => asset.poses.Any(pose => pose.avatar == avatar && pose.state == pair + "_Att"))) return;
        Calibrate(new[] {model}, true);
    }

    static void Calibrate(string[] models, bool append)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Calibrate takedown contacts outside Play mode.");
        var poses = new List<PairedTakedownAlignment.Pose>();
        var sources = new List<PairedTakedownAlignment.CalibrationSource>();
        var previewScene = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string model in models)
            {
                bool enemyModel = model.StartsWith("Enemy:", StringComparison.Ordinal);
                bool attacker = model != "Insurgent" && !enemyModel;
                string path = enemyModel ? "Assets/Prefabs/EnemyModels/" + model.Substring(6) + ".prefab" :
                    attacker ? "Assets/Prefabs/PlayableCharacters/" + model + ".prefab" : "Assets/Prefabs/Terrorist.prefab";
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), previewScene);
                try
                {
                    instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    instance.transform.localScale = Vector3.one;
                    var animator = instance.GetComponentInChildren<Animator>(true);
                    animator.enabled = true;
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                        "Assets/Animation/" + (attacker ? "player" : "enemy") + "Anim.controller");
                    sources.Add(new PairedTakedownAlignment.CalibrationSource { avatar = animator.avatar,
                        dependencyHash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(animator.avatar)).ToString() });
                    for (int pair = 0; pair < Pairs.Length; pair++)
                    {
                        string state = Pairs[pair] + (attacker ? "_Att" : "_Vic");
                        int hash = Animator.StringToHash("Base Layer." + state);
                        if (!animator.HasState(0, hash)) throw new InvalidOperationException("Missing state: " + state);
                        PairedTakedown.SetAnimatorSelection(animator, true, pair + 1);
                        animator.Play(hash, 0, 0f); animator.Update(0f);
                        Vector3 left = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                        Vector3 right = animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
                        Vector3 foot = animator.transform.InverseTransformPoint(left.y < right.y ? left : right);
                        Vector3 contact = Vector3.zero;
                        for (int sample = 0; sample < 9; sample++)
                        {
                            Vector2 window = ContactWindow(pair);
                            animator.Play(hash, 0, Mathf.Lerp(window.x, window.y, sample / 8f));
                            animator.Update(0f);
                            contact += animator.transform.InverseTransformPoint(Contact(animator, pair, attacker));
                        }
                        poses.Add(new PairedTakedownAlignment.Pose {avatar = animator.avatar, state = state,
                            contact = contact / 9f, openingFoot = foot});
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(previewScene); }
        var asset = AssetDatabase.LoadAssetAtPath<PairedTakedownAlignment>(AssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<PairedTakedownAlignment>();
            AssetDatabase.CreateAsset(asset, AssetPath);
        }
        asset.poses = append
            ? asset.poses.Select(pose => poses.FirstOrDefault(added => added.avatar == pose.avatar && added.state == pose.state) ?? pose)
                .Concat(poses.Where(added => !asset.poses.Any(pose => pose.avatar == added.avatar && pose.state == added.state))).ToArray()
            : poses.ToArray();
        asset.sources = append
            ? asset.sources.Where(source => !sources.Any(added => added.avatar == source.avatar)).Concat(sources).ToArray()
            : sources.ToArray();
        EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
        Debug.Log("Calibrated " + poses.Count + " humanoid contacts for " + string.Join(", ", models) + ".");
    }

    public static void BuildBatch()
    {
        try { Build(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
