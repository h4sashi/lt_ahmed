using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Builds the four visual assets without resaving gameplay scenes.</summary>
public static class EnemyModelSetup
{
    const string Sources = "Assets/Model/Ahmed New Models/Enemies";
    const string Generated = "Assets/Prefabs/EnemyModels";
    const string CatalogPath = "Assets/Resources/EnemyModels.asset";
    static readonly string[] Folders = {"Asawanaa", "Aswana_Taliban", "Aswana_FaceOff", "Aswana_Bigman"};
    static readonly string[] Names = {"Asawana", "Taliban", "FaceOff", "Bigman"};

    [MenuItem("Tools/Lt Ahmed/Build Enemy Model Roster")]
    public static void BuildAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Build the enemy roster outside Play mode.");
        Directory.CreateDirectory(Generated);
        Directory.CreateDirectory("Assets/Materials/EnemyModels");
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();
        var baseline = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"));
        try
        {
            baseline.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            baseline.transform.localScale = Vector3.one;
            var oldAnimator = baseline.GetComponent<Animator>();
            oldAnimator.Rebind();
            EnemyModelReplacement.SetNeutralPose(oldAnimator);
            var oldHand = oldAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            var weapon = baseline.GetComponent<Weapon>();
            Transform rifle = weapon.origin.parent;
            var entries = new EnemyModelCatalog.Entry[Names.Length];
            for (int i = 0; i < Names.Length; i++)
            {
                string folder = Sources + "/" + Folders[i];
                string path = Directory.GetFiles(folder, "*.fbx").Single();
                ConfigureRig(path);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var material = BuildMaterial(folder, Names[i]);
                var model = Object.Instantiate(source);
                try
                {
                    model.name = Names[i];
                    model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var animator = model.GetComponent<Animator>();
                    if (animator == null) animator = model.AddComponent<Animator>();
                    NormalizeRig(model, animator, oldAnimator, Names[i], path);
                    animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 6;
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.gameObject.layer = LayerMask.NameToLayer("Enemy");
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                        renderer.renderingLayerMask = 257;
                    }
                    // Save imported rest transforms. Calibration poses must not
                    // become the prefab's new skeleton rest pose.
                    var prefab = PrefabUtility.SaveAsPrefabAsset(model, Generated + "/" + Names[i] + ".prefab");
                    animator.Rebind();
                    EnemyModelReplacement.SetNeutralPose(animator);
                    var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    entries[i] = new EnemyModelCatalog.Entry {
                        id = Names[i].ToLowerInvariant(), model = prefab,
                        riflePosition = hand.InverseTransformVector(rifle.position - oldHand.position),
                        rifleRotation = Quaternion.Inverse(hand.rotation) * rifle.rotation,
                        rifleScale = Divide(rifle.lossyScale, hand.lossyScale)
                    };
                }
                finally { Object.DestroyImmediate(model); }
            }
            var catalog = AssetDatabase.LoadAssetAtPath<EnemyModelCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<EnemyModelCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.models = entries;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            PairedTakedownAlignmentSetup.EnsureEnemyModels();
            Debug.Log("Built four humanoid enemy models, rifle grips and victim takedown contacts.");
        }
        finally { Object.DestroyImmediate(baseline); }
    }

    static void ConfigureRig(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var names = new HashSet<string>(source.GetComponentsInChildren<Transform>(true).Select(t => t.name));
        var mapping = new List<HumanBone>();
        foreach (HumanBodyBones bone in Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone == HumanBodyBones.LastBone) continue;
            string candidate = BoneName(bone, names);
            if (candidate != null) mapping.Add(new HumanBone {
                boneName = candidate, humanName = HumanTrait.BoneName[(int)bone],
                limit = new HumanLimit {useDefaultValues = true}
            });
        }
        var description = importer.humanDescription;
        description.human = mapping.ToArray();
        description.skeleton = Array.Empty<SkeletonBone>();
        importer.globalScale = 1f;
        // Keep the imported bind pose intact. These FBXs need an Avatar built
        // from their explicit rest skeleton, rather than importer auto posing.
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        importer.humanDescription = description;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.optimizeGameObjects = false;
        importer.SaveAndReimport();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<SkinnedMeshRenderer>().Any(s => s.bones.Any(b => b == null)))
            throw new InvalidOperationException("Invalid enemy skin bindings: " + path);
    }

    static void NormalizeRig(GameObject model, Animator animator, Animator baseline, string name, string sourcePath)
    {
        float LegLength(Animator rig)
        {
            var hip = rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var knee = rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            var foot = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            return Vector3.Distance(hip.position, knee.position) + Vector3.Distance(knee.position, foot.position);
        }
        // Humanoid animation overwrites scale on animated bones. Bake unit
        // conversion into bone positions and mesh/bind poses, leaving every
        // transform at unit scale before creating the runtime Avatar.
        Transform Bone(string bone) => model.GetComponentsInChildren<Transform>(true).Single(t => t.name == "mixamorig:" + bone);
        float sourceLeg = Vector3.Distance(Bone("LeftUpLeg").position, Bone("LeftLeg").position) +
            Vector3.Distance(Bone("LeftLeg").position, Bone("LeftFoot").position);
        model.transform.localScale *= LegLength(baseline) / sourceLeg;
        float footHeight = baseline.GetBoneTransform(HumanBodyBones.LeftFoot).position.y;
        float offset = footHeight - Bone("LeftFoot").position.y;
        foreach (Transform child in model.transform) child.position += Vector3.up * offset;
        var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        // The imported vertices already describe the bind pose. BakeMesh also
        // applies inherited scale, which would apply unit conversion twice.
        var baked = skins.Select(skin => (skin, mesh: skin.sharedMesh,
            matrix: Matrix4x4.TRS(model.transform.position, model.transform.rotation, Vector3.one).inverse * skin.transform.localToWorldMatrix)).ToArray();
        var transforms = model.GetComponentsInChildren<Transform>(true).Skip(1)
            .Select(t => (transform: t, position: t.position, rotation: t.rotation)).ToArray();
        model.transform.localScale = Vector3.one;
        foreach (var rest in transforms)
        {
            rest.transform.localScale = Vector3.one;
            rest.transform.SetPositionAndRotation(rest.position, rest.rotation);
        }
        for (int index = 0; index < baked.Length; index++)
        {
            var item = baked[index];
            var mesh = Object.Instantiate(item.skin.sharedMesh);
            mesh.name = name + "Body" + index;
            mesh.vertices = item.mesh.vertices.Select(item.matrix.MultiplyPoint3x4).ToArray();
            var normalMatrix = item.matrix.inverse.transpose;
            mesh.normals = item.mesh.normals.Select(n => normalMatrix.MultiplyVector(n).normalized).ToArray();
            mesh.tangents = item.mesh.tangents.Select(t => {
                Vector3 direction = item.matrix.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
                return new Vector4(direction.x, direction.y, direction.z, t.w);
            }).ToArray();
            item.skin.transform.SetParent(model.transform, false);
            item.skin.transform.localPosition = Vector3.zero;
            item.skin.transform.localRotation = Quaternion.identity;
            item.skin.transform.localScale = Vector3.one;
            mesh.bindposes = item.skin.bones.Select(bone => bone.worldToLocalMatrix * item.skin.transform.localToWorldMatrix).ToArray();
            if (name == "FaceOff") EnemyModelRepair.Repair(mesh); // his source model has inside-out clothing
            mesh.RecalculateBounds();
            string meshPath = Generated + "/" + name + "Body" + index + ".asset";
            var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existingMesh == null) AssetDatabase.CreateAsset(mesh, meshPath);
            else
            {
                EditorUtility.CopySerialized(mesh, existingMesh);
                Object.DestroyImmediate(mesh);
                mesh = existingMesh;
            }
            item.skin.sharedMesh = mesh;
            item.skin.localBounds = mesh.bounds;
            EditorUtility.SetDirty(mesh);
        }
        var importer = (ModelImporter)AssetImporter.GetAtPath(sourcePath);
        var description = importer.humanDescription;
        var names = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
        description.human = Enum.GetValues(typeof(HumanBodyBones)).Cast<HumanBodyBones>()
            .Where(bone => bone != HumanBodyBones.LastBone && BoneName(bone, names) != null)
            .Select(bone => new HumanBone {boneName = BoneName(bone, names), humanName = HumanTrait.BoneName[(int)bone],
                limit = new HumanLimit {useDefaultValues = true}}).ToArray();
        description.skeleton = model.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone {
            name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
        }).ToArray();
        var avatar = AvatarBuilder.BuildHumanAvatar(model, description);
        if (!avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Invalid normalized avatar: " + name);
        avatar.name = name + "Avatar";
        string path = Generated + "/" + name + "Avatar.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);
        if (existing == null) AssetDatabase.CreateAsset(avatar, path);
        else
        {
            EditorUtility.CopySerialized(avatar, existing);
            Object.DestroyImmediate(avatar);
            avatar = existing;
        }
        animator.avatar = avatar;
        EditorUtility.SetDirty(avatar);
        animator.Rebind();
        Debug.Log(name + " normalized humanoid scale=" + animator.humanScale + " root=" + model.transform.localScale);
    }

    static string BoneName(HumanBodyBones bone, HashSet<string> names)
    {
        string name = bone.ToString(), underscored = name, mixamo = name;
        foreach (string side in new[] {"Left", "Right"})
        {
            if (!name.StartsWith(side, StringComparison.Ordinal)) continue;
            string rest = name.Substring(side.Length);
            underscored = side + "_" + rest;
            if (rest == "UpperLeg") mixamo = side + "UpLeg";
            else if (rest == "LowerLeg") mixamo = side + "Leg";
            else if (rest == "UpperArm") mixamo = side + "Arm";
            else if (rest == "LowerArm") mixamo = side + "ForeArm";
            else if (rest == "Toes") mixamo = side + "ToeBase";
            foreach (string finger in new[] {"Thumb", "Index", "Middle", "Ring", "Little"})
                if (rest.StartsWith(finger, StringComparison.Ordinal))
                {
                    string segment = rest.Substring(finger.Length);
                    int number = segment == "Proximal" ? 1 : segment == "Intermediate" ? 2 : 3;
                    mixamo = side + "Hand" + (finger == "Little" ? "Pinky" : finger) + number;
                    underscored = side + "_" + (finger == "Little" ? "Pinky" : finger) + segment;
                }
        }
        if (name == "Chest") mixamo = "Spine1";
        else if (name == "UpperChest") mixamo = "Spine2";
        return new[] {name, underscored, "mixamorig:" + mixamo, mixamo}.FirstOrDefault(names.Contains);
    }

    static Material BuildMaterial(string folder, string name)
    {
        string path = "Assets/Materials/EnemyModels/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        var textures = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
        string color = textures.Single(p => Path.GetFileNameWithoutExtension(p).EndsWith("basecolor", StringComparison.OrdinalIgnoreCase));
        string normal = textures.Single(p => Path.GetFileNameWithoutExtension(p).EndsWith("normal", StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileNameWithoutExtension(p).EndsWith("normal_bake", StringComparison.OrdinalIgnoreCase));
        var importer = (TextureImporter)AssetImporter.GetAtPath(normal);
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", .25f);
        material.SetFloat("_Metallic", 0f);
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
}
