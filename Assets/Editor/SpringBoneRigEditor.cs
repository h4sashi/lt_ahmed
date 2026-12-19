using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpringBoneRig))]
public sealed class SpringBoneRigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var rig = (SpringBoneRig)target;
        EditorGUILayout.HelpBox("Configure only extra weighted bones. Each chain is ordered root to tip; shared branch joints belong to one chain. Listed bones use their cached original pose as the spring target.", MessageType.Info);
        if (!Application.isPlaying)
        {
            if (GUILayout.Button("Discover Hair Chains Under Head"))
            {
                Undo.RecordObject(rig, "Discover spring chains");
                SpringBoneAuthoring.DiscoverHair(rig, SpringBoneAuthoring.Profile("RestrainedLocs"));
                EditorUtility.SetDirty(rig);
            }
            if (GUILayout.Button("Fit Optional Head / Shoulder Volumes"))
            {
                Undo.RecordObject(rig, "Fit spring collision volumes");
                SpringBoneAuthoring.FitVolumes(rig);
                EditorUtility.SetDirty(rig);
            }
        }
        else
        {
            EditorGUILayout.LabelField("Simulated bones", rig.SimulatedBoneCount.ToString());
            EditorGUILayout.LabelField("LOD", rig.IsSleeping ? "Sleeping" : "Active");
            if (GUILayout.Button("Reset Simulation")) rig.ResetSimulation();
            if (GUILayout.Button("Rebuild After Configuration Changes")) rig.Rebuild();
        }
        var seen = new HashSet<Transform>();
        if (rig.chains == null) return;
        foreach (var chain in rig.chains)
        {
            if (chain == null) continue;
            if (chain.profile == null) EditorGUILayout.HelpBox(chain.name + ": assign a physics profile.", MessageType.Warning);
            if (chain.bones == null) continue;
            for (int i = 0; i < chain.bones.Length; i++)
            {
                var bone = chain.bones[i];
                if (bone == null || !seen.Add(bone) || (i > 0 && bone.parent != chain.bones[i - 1]))
                    EditorGUILayout.HelpBox(chain.name + ": missing, shared or nonconsecutive bone at index " + i + ".", MessageType.Warning);
            }
        }
    }
}

public static class SpringBoneAuthoring
{
    public const string ProfileDirectory = "Assets/SecondaryMotion/Profiles";

    public static SpringBoneProfile Profile(string name)
    {
        return AssetDatabase.LoadAssetAtPath<SpringBoneProfile>(ProfileDirectory + "/" + name + ".asset");
    }

    public static void DiscoverHair(SpringBoneRig rig, SpringBoneProfile profile)
    {
        if (rig.animator == null) rig.animator = rig.GetComponentInChildren<Animator>(true);
        if (rig.animator == null || !rig.animator.isHuman) throw new InvalidOperationException("Assign a valid humanoid Animator first.");
        Transform head = rig.animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) throw new InvalidOperationException("The Avatar has no Head mapping.");
        var roots = head.GetComponentsInChildren<Transform>(true).Where(t => t != head && IsHair(t.name)).ToArray();
        var chains = new List<SpringBoneRig.Chain>();
        foreach (Transform root in roots)
        {
            if (roots.Any(other => other != root && root.IsChildOf(other))) continue;
            // The shared scalp stays rigid while its separate strands move.
            if (root.name.Equals("hair", StringComparison.OrdinalIgnoreCase))
                foreach (Transform strand in root) AddBranch(strand, profile, chains);
            else AddBranch(root, profile, chains);
        }
        rig.chains = chains.ToArray();
        if (rig.chains.Length == 0) Debug.LogWarning("No Hair*, Ponytail* or Locs* roots found below Head. Assign the chain bones manually.", rig);
    }

    static bool IsHair(string name)
    {
        int separator = name.LastIndexOf(':');
        if (separator >= 0) name = name.Substring(separator + 1);
        return name.StartsWith("Hair", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("Ponytail", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("Locs", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsEnd(Transform bone) => bone.name.EndsWith("_end", StringComparison.OrdinalIgnoreCase);

    static void AddBranch(Transform start, SpringBoneProfile profile, List<SpringBoneRig.Chain> chains)
    {
        if (IsEnd(start)) return;
        var bones = new List<Transform> { start };
        Transform tip = start;
        while (tip.childCount == 1 && !IsEnd(tip.GetChild(0)))
        {
            tip = tip.GetChild(0); bones.Add(tip);
        }
        chains.Add(new SpringBoneRig.Chain { name = start.name, profile = profile, bones = bones.ToArray(),
            tipOffset = tip.childCount > 0 ? tip.GetChild(0).localPosition : new Vector3(0, .03f, 0) });
        if (tip.childCount > 1) foreach (Transform child in tip) AddBranch(child, profile, chains);
    }

    public static void FitVolumes(SpringBoneRig rig)
    {
        if (rig.animator == null) rig.animator = rig.GetComponentInChildren<Animator>(true);
        if (rig.animator == null || !rig.animator.isHuman) throw new InvalidOperationException("Assign a valid humanoid Animator first.");
        var animator = rig.animator;
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head), neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (chest == null) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var volumes = new List<SpringBoneRig.CollisionVolume>();
        float Scale(Transform t) => Mathf.Max(.0001f, Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y), Mathf.Abs(t.lossyScale.z));
        if (head != null && neck != null)
        {
            // Bone-local axes vary between imports, so fit in world space and convert.
            float size = Vector3.Distance(head.position, neck.position);
            Vector3 center = head.position + (head.position - neck.position) * .35f;
            volumes.Add(new SpringBoneRig.CollisionVolume { name = "Head", anchor = head,
                start = head.InverseTransformPoint(center), end = head.InverseTransformPoint(center), radius = size * .72f / Scale(head) });
        }
        if (chest != null && left != null && right != null)
        {
            float width = Vector3.Distance(left.position, right.position);
            Vector3 center = (left.position + right.position) * .5f;
            volumes.Add(new SpringBoneRig.CollisionVolume { name = "Shoulders", anchor = chest,
                start = chest.InverseTransformPoint(Vector3.Lerp(center, left.position, .75f)),
                end = chest.InverseTransformPoint(Vector3.Lerp(center, right.position, .75f)), radius = width * .18f / Scale(chest) });
        }
        rig.collisionVolumes = volumes.ToArray();
    }
}
