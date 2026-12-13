using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class HandWeaponGripSetup
{
    const string AssetPath = "Assets/Resources/HandWeaponGrips.asset";
    static readonly Vector3[] Handles = {
        new Vector3(.006f, -.041f, 0f), new Vector3(0f, .00005f, -.0032f),
        new Vector3(0f, .00112f, -.00195f), new Vector3(-.068f, 0f, .018f),
        new Vector3(-.001f, .025f, 0f), new Vector3(.17f, .30f, 0f),
        new Vector3(-.00155f, .00125f, 0f), new Vector3(-.105f, -.015f, -.0376f),
        new Vector3(0f, -.015f, 0f)
    };
    static readonly Vector3[] Blades = {
        Vector3.up, Vector3.forward, Vector3.forward, Vector3.right, Vector3.up,
        Vector3.left, Vector3.right, Vector3.down, Vector3.up
    };
    static readonly Vector3[] Normals = {
        Vector3.forward, Vector3.right, Vector3.right, Vector3.up, Vector3.forward,
        Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward
    };
    static readonly string[] Names = {
        "Swiss Army Nomad", "Stornguard Axe", "Razorclaw Kukri", "Blazeheart Knife", "Celestial Dagger",
        "Karambit Emberfang", "Karambit Bloodthorn", "Karambit Stormfang", "Nato's Kunai"
    };

    [MenuItem("Tools/Lt Ahmed/Calibrate Hand Weapon Grips")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Calibrate hand grips outside Play mode.");
        // Keep calibration actors out of the user's open scene.
        var scene = EditorSceneManager.NewPreviewScene();
        GameObject player = null, reference = null, knife = null;
        try
        {
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(player, scene);
            var entries = new List<HandWeaponGripCatalog.Grip>();
            var weapons = player.GetComponent<WeaponActivator>().weapons;
            if (weapons.Length != Names.Length) throw new InvalidOperationException("Review grip calibration for the changed weapon roster.");
            for (int i = 0; i < Names.Length; i++)
            {
                var weapon = weapons.Single(w => w.name == Names[i]);
                var root = weapon.weapon.transform;
                var mesh = root.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null)
                    .OrderByDescending(m => m.sharedMesh.vertexCount).First();
                entries.Add(new HandWeaponGripCatalog.Grip {
                    weaponName = weapon.name, mesh = mesh.sharedMesh,
                    handle = mesh.transform.InverseTransformPoint(root.TransformPoint(Handles[i])),
                    bladeDirection = mesh.transform.InverseTransformVector(root.TransformVector(Blades[i])).normalized,
                    bladeNormal = mesh.transform.InverseTransformVector(root.TransformVector(Normals[i])).normalized
                });
            }

            reference = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/StealthFinishers_Knife_and_Hand/Models/Android_SkeletalMesh.fbx"));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(reference, scene);
            var animator = reference.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            animator.Rebind();
            EnemyModelReplacement.SetNeutralPose(animator);
            if (!HandWeaponGrip.TryGetPalm(animator, out var hand, out var palm, out float length))
                throw new InvalidOperationException("The animation reference needs its mapped right hand and fingers.");
            knife = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/StealthFinishers_Knife_and_Hand/Models/KnifeMesh_HandPivot.FBX"));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(knife, scene);
            knife.transform.SetParent(hand, false);
            // The pack's demo attaches this hand-pivot knife with zero position
            // and rotation for every knife takedown. Retain its imported scale.
            knife.transform.localPosition = Vector3.zero;
            knife.transform.localRotation = Quaternion.identity;
            Vector3 referenceHandle = knife.transform.TransformPoint(new Vector3(.04949f, -.04233f, .0164f));
            Quaternion referenceRotation = Quaternion.LookRotation(
                knife.transform.TransformVector(new Vector3(0f, -.03919f, -.13952f)),
                knife.transform.TransformVector(Vector3.right));
            var catalog = AssetDatabase.LoadAssetAtPath<HandWeaponGripCatalog>(AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<HandWeaponGripCatalog>();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }
            catalog.palmOffset = Quaternion.Inverse(palm) * (referenceHandle - hand.position) / length;
            catalog.palmRotation = Quaternion.Inverse(palm) * referenceRotation;
            catalog.grips = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("Calibrated all nine weapons against the animation pack's reference hand grip.");
        }
        finally
        {
            if (player != null) Object.DestroyImmediate(player);
            if (reference != null) Object.DestroyImmediate(reference);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    public static void BuildBatch()
    {
        try { Build(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
