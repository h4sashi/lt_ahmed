using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class InsurgentLodValidation
{
    const string Model = "Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx";
    [Serializable] public class Attachment { public Vector3 position; public Quaternion rotation; }

    public static void Export()
    {
        try
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            // Rebuild the exported skeleton/TPose, preserving explicit human bone
            // names. Blender added Group and changed several local bone axes.
            var description = importer.humanDescription;
            description.skeleton = Array.Empty<SkeletonBone>();
            importer.humanDescription = description;
            importer.SaveAndReimport();
            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            var old = UnityEngine.Object.Instantiate((AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PreviousInsurgent.prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab")));
            foreach (var obj in new[] {old, model})
            {
                obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                obj.transform.localScale = Vector3.one;
                var animator = obj.GetComponent<Animator>();
                if (!animator.isHuman || !animator.avatar.isValid) throw new Exception("Invalid humanoid rig");
                var handler = new HumanPoseHandler(animator.avatar, obj.transform);
                var pose = new HumanPose {bodyRotation = Quaternion.identity, muscles = new float[HumanTrait.MuscleCount]};
                handler.SetHumanPose(ref pose); handler.Dispose();
            }
            var gun = old.GetComponentsInChildren<Transform>(true).Single(t => t.name == "SM_Wep_Preset_A_Rifle_01");
            var oldHand = old.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            var hand = model.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            File.WriteAllText("/private/tmp/lt-ahmed-insurgent/lod-attachment.json", JsonUtility.ToJson(new Attachment {
                position = hand.InverseTransformVector(gun.position - oldHand.position),
                rotation = Quaternion.Inverse(hand.rotation) * gun.rotation}, true));
            UnityEngine.Object.DestroyImmediate(old); UnityEngine.Object.DestroyImmediate(model);
            model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 6;
            PrefabUtility.SaveAsPrefabAsset(model, "Assets/OptimizedInsurgentVisual.prefab");
            UnityEngine.Object.DestroyImmediate(model);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
