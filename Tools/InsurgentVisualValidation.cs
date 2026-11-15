// Run from an isolated Unity 6000.2 project containing the real models, prefab,
// and enemy controller. BuildSource exports a rig for replace_enemy_visuals.py.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class InsurgentVisualValidation
{
    const string Model = "Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx";
    const string Enemy = "Assets/Prefabs/Terrorist.prefab";
    const string Output = "/private/tmp/lt-ahmed-insurgent";

    [Serializable] public class Attachment
    {
        public string hand;
        public Vector3 position;
        public Quaternion rotation;
    }

    public static void BuildSource()
    {
        Run(() => {
            var old = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Enemy));
            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            old.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            old.transform.localScale = Vector3.one;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.transform.localScale = Vector3.one;
            var oldAnimator = old.GetComponent<Animator>();
            var animator = model.GetComponent<Animator>();
            Require(animator.isHuman && animator.avatar.isValid, "New model must have a valid humanoid avatar");
            // Compare both hands in the same humanoid pose: their imported rest
            // poses and bone axes differ (the insurgent is supplied in an A pose).
            foreach (var a in new[] {oldAnimator, animator})
            {
                var handler = new HumanPoseHandler(a.avatar, a.transform);
                var pose = new HumanPose {bodyRotation = Quaternion.identity,
                    bodyPosition = Vector3.zero, muscles = new float[HumanTrait.MuscleCount]};
                handler.SetHumanPose(ref pose);
                handler.Dispose();
            }
            var gun = old.GetComponentsInChildren<Transform>(true)
                .Single(t => t.name == "SM_Wep_Preset_A_Rifle_01");
            var oldHand = oldAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var attachment = new Attachment {hand = hand.name,
                position = hand.InverseTransformVector(gun.position - oldHand.position),
                rotation = Quaternion.Inverse(hand.rotation) * gun.rotation};
            File.WriteAllText(Output + "/attachment.json", JsonUtility.ToJson(attachment, true));
            UnityEngine.Object.DestroyImmediate(model);
            model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 6;
            PrefabUtility.SaveAsPrefabAsset(model, "Assets/InsurgentVisual.prefab");
            UnityEngine.Object.DestroyImmediate(model);
            UnityEngine.Object.DestroyImmediate(old);
            File.WriteAllText(Output + "/source-result.txt", "PASS: humanoid rig exported with calibrated rifle attachment\n");
        });
    }

    public static void Validate()
    {
        Run(() => {
            int clips = 0;
            foreach (string path in new[] { Enemy, "Assets/StandaloneInsurgent.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Require(prefab != null, "Missing migrated prefab: " + path);
                var instance = UnityEngine.Object.Instantiate(prefab);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = instance.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Require(animator.isHuman && animator.avatar.isValid, "Invalid avatar: " + path);
                Require(AssetDatabase.GetAssetPath(animator.avatar) == Model, "Old avatar: " + path);
                Require(instance.GetComponent<UnityEngine.AI.NavMeshAgent>() != null, "Agent missing");
                Require(instance.GetComponent<Collider>() != null, "Collider missing");
                var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Require(skins.Length == 9, "Expected three Body/Hat/Mask LOD tiers");
                var lodGroup = instance.GetComponent<LODGroup>();
                Require(lodGroup != null && lodGroup.GetLODs().Length == 3, "Missing LOD group");
                var levels = lodGroup.GetLODs();
                float[] heights = {.16f, .055f, .003f};
                int[] triangles = {6160, 3079, 1816};
                for (int level = 0; level < 3; level++)
                {
                    Require(Mathf.Abs(levels[level].screenRelativeTransitionHeight - heights[level]) < .00001f, "Incorrect LOD transition");
                    var tier = levels[level].renderers.OfType<SkinnedMeshRenderer>().ToArray();
                    Require(tier.Length == 3 && tier.All(r => r.name.EndsWith("_LOD" + level)), "Mixed LOD tier");
                    Require(tier.Sum(r => r.sharedMesh.triangles.Length / 3) == triangles[level], "LOD triangle budget changed");
                    Require(levels[level].renderers.OfType<MeshRenderer>().Count() == 7, "Rifle must share every LOD");
                }
                Require(lodGroup.fadeMode == LODFadeMode.None && !lodGroup.animateCrossFading, "Avoid double skin draws on mobile");
                Require(skins.All(s => s.gameObject.layer == 6 && s.enabled && s.sharedMesh != null &&
                    s.rootBone != null && s.sharedMaterials.All(m => m != null) && s.bones.All(b => b != null)), "Invalid skin bindings");
                var gun = instance.GetComponentsInChildren<Transform>(true)
                    .Single(t => t.name == "SM_Wep_Preset_A_Rifle_01");
                Require(gun.parent == animator.GetBoneTransform(HumanBodyBones.RightHand), "Rifle not attached to new hand");
                Require(gun.Find("Origin") != null, "Weapon origin missing");
                Require(instance.transform.Find("Root") == null && instance.transform.Find("Mesh") == null,
                    "Legacy visual hierarchy remains");
                foreach (var clip in animator.runtimeAnimatorController.animationClips.Distinct())
                {
                    Require(clip.isHumanMotion, "Clip cannot retarget: " + clip.name);
                    var graph = PlayableGraph.Create("Insurgent animation validation");
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(playable);
                    graph.Play();
                    Vector3 first = Vector3.zero;
                    float displacement = 0;
                    for (int frame = 0; frame < 5; frame++)
                    {
                        playable.SetTime(clip.length * frame / 5.0);
                        graph.Evaluate(0);
                        var head = animator.GetBoneTransform(HumanBodyBones.Head).position;
                        Require(float.IsFinite(head.x) && float.IsFinite(head.y) && float.IsFinite(head.z), "Invalid pose: " + clip.name);
                        if (frame == 0) first = head;
                        displacement = Mathf.Max(displacement, Vector3.Distance(first, head));
                        foreach (var skin in skins)
                        {
                            var mesh = new Mesh();
                            skin.BakeMesh(mesh);
                            Require(mesh.vertexCount > 0 && mesh.bounds.size.magnitude > .01f && mesh.bounds.size.magnitude < 20,
                                "Invalid deformed mesh: " + clip.name);
                            UnityEngine.Object.DestroyImmediate(mesh);
                        }
                    }
                    Require(displacement > .00001f, "Rig did not animate: " + clip.name);
                    Debug.Log("PASS " + path + " / " + clip.name + " head displacement=" + displacement);
                    graph.Destroy();
                    clips++;
                }
                UnityEngine.Object.DestroyImmediate(instance);
            }
            File.WriteAllText(Output + "/validation-result.txt", "PASS: both migrated enemies, " + clips +
                " humanoid animation checks across all 3 LOD tiers; all skins, rifle, colliders and agents intact\n");
        });
    }

    public static void Preview()
    {
        Run(() => {
            var instance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Enemy));
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (string name in new[] {"Canvas", "AlertCanvas", "View", "MinimapIcon", "IdentifierIcon", "DamageTextPos"})
                instance.transform.Find(name).gameObject.SetActive(false);
            // Use the same textures with a built-in preview shader so the isolated
            // fixture does not need the project's full URP renderer configuration.
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer) continue;
                renderer.sharedMaterials = renderer.sharedMaterials.Select(original => {
                    var material = new Material(Shader.Find("Standard"));
                    material.mainTexture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                    material.color = Color.white;
                    return material;
                }).ToArray();
            }
            var animator = instance.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var clip = animator.runtimeAnimatorController.animationClips.First(c => c.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0);
            var graph = PlayableGraph.Create("Insurgent preview");
            var playable = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(playable);
            graph.Play(); playable.SetTime(.4); graph.Evaluate(0);
            RenderSettings.ambientLight = new Color(.6f, .6f, .6f);
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.4f;
            light.transform.rotation = Quaternion.Euler(40,-30,0);
            var camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(4,3,6);
            camera.transform.LookAt(new Vector3(0,1.6f,0));
            camera.orthographic = true; camera.orthographicSize = 2.1f;
            camera.backgroundColor = new Color(.11f,.13f,.15f); camera.clearFlags = CameraClearFlags.SolidColor;
            var target = new RenderTexture(900,900,24);
            camera.targetTexture = target;
            var image = new Texture2D(900,900,TextureFormat.RGB24,false);
            byte[] Render()
            {
                camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,900,900),0,0); image.Apply();
                return image.EncodeToPNG();
            }
            var lod = instance.GetComponent<LODGroup>();
            for (int level = 0; level < 3; level++)
            {
                lod.ForceLOD(level);
                File.WriteAllBytes(Output + "/insurgent-lod" + level + ".png", Render());
            }
            QualitySettings.lodBias = .4f;
            float[] sizes = {2.1f, 9f, 25f};
            for (int level = 0; level < 3; level++)
            {
                camera.orthographicSize = sizes[level]; lod.ForceLOD(-1);
                byte[] automatic = Render();
                lod.ForceLOD(level);
                Require(automatic.SequenceEqual(Render()), "Automatic camera selection did not match LOD " + level);
            }
            camera.orthographicSize = 350; lod.ForceLOD(-1); Render();
            Color background = image.GetPixel(0, 0);
            Require(image.GetPixels().All(p => Mathf.Abs(p.r - background.r) + Mathf.Abs(p.g - background.g) +
                Mathf.Abs(p.b - background.b) < .01f), "Distant body/rifle did not cull together");
            File.WriteAllText(Output + "/lod-camera-result.txt", "PASS: near/medium/far cameras select LOD0/1/2 at lodBias 0.4; distant body and rifle cull together\n");
            graph.Destroy();
        });
    }

    static void Require(bool valid, string message) { if (!valid) throw new Exception(message); }
    static void Run(Action action)
    {
        try { action(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
