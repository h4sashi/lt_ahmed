using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SixPathStudios.BundlesUI
{
    // The character and outpost share one camera, lighting rig and depth buffer.
    public sealed class BundleShopPreview : MonoBehaviour
    {
        const int PreviewLayer = 30;
        const float StandingHeight = 2.1f;
        public GameObject environmentPrefab;
        public Material skyMaterial;
        public RawImage output;
        readonly Dictionary<Light, int> sceneLightMasks = new Dictionary<Light, int>();
        GameObject stage;
        readonly List<GameObject> actors = new List<GameObject>();
        readonly List<Grounding> grounded = new List<Grounding>();
        sealed class Grounding { public GameObject actor; public Animator animator; public float soleOffset; }
        public IReadOnlyList<GameObject> Actors => actors;
        Camera previewCamera;
        RenderTexture texture;
        VolumeProfile grading;
        float yaw;
        public Camera PreviewCamera => previewCamera;
        public GameObject Stage => stage;
        public GameObject Actor => actors.Count > 0 ? actors[0] : null;
        public bool Available => actors.Count > 0;

        public void Show(GameObject prefab, params GameObject[] additional)
        {
            EnsureStage();
            foreach (var previous in actors) { previous.SetActive(false); Destroy(previous); }
            actors.Clear(); grounded.Clear(); yaw = 0;
            var prefabs = new List<GameObject>();
            if (prefab != null) prefabs.Add(prefab);
            if (additional != null) foreach (var item in additional) if (item != null) prefabs.Add(item);
            for (int i = 0; i < prefabs.Count; i++)
            {
                var actor = Instantiate(prefabs[i], stage.transform, false);
                actors.Add(actor); actor.SetActive(true);
                Vector3 right = Quaternion.Euler(0, 215, 0) * Vector3.right;
                actor.transform.SetLocalPositionAndRotation(right * ((i - (prefabs.Count - 1) * .5f) * 1.05f), Quaternion.Euler(0, 35, 0));
                SetLayer(actor);
                var animator = actor.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    animator.fireEvents = false; animator.applyRootMotion = false;
                    animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Rebind(); animator.Update(0);
                    NormalizeAndGround(actor, animator);
                }
                SetAmbient(actor);
            }
        }
        public void Rotate()
        {
            yaw = Mathf.Repeat(yaw + 45, 360);
            foreach (var actor in actors) actor.transform.localRotation = Quaternion.Euler(0, 35 + yaw, 0);
        }
        void LateUpdate()
        {
            if (previewCamera != null) UpdateProjection();
            // Track the idle's foot height using a sole thickness measured from its actual skinned mesh.
            foreach (var item in grounded)
            {
                if (item.actor == null || item.animator == null) continue;
                float feet = Mathf.Min(item.animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
                    item.animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
                item.actor.transform.position += Vector3.up * (stage.transform.position.y + .005f + item.soleOffset - feet);
            }
        }
        void UpdateProjection()
        {
            var projection = Matrix4x4.Perspective(35, SixPathStudios.MainMenuUI.ShopScreenLayout.ReferenceAspect, .1f, 180);
            projection[0, 2] = 1 - 2 * .45f;
            projection[1, 2] = 1 - 2 * .53f;
            SixPathStudios.MainMenuUI.ShopScreenLayout.Project(previewCamera, output, projection);
        }
        void EnsureStage()
        {
            if (stage != null) return;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if ((light.cullingMask & (1 << PreviewLayer)) == 0) continue;
                sceneLightMasks.Add(light, light.cullingMask);
                light.cullingMask &= ~(1 << PreviewLayer);
            }
            stage = new GameObject("Bundle Shop Preview Stage");
            stage.transform.position = new Vector3(0, -1000, 0);
            Instantiate(environmentPrefab, stage.transform, false);
            SetLayer(stage); SetAmbient(stage);
            previewCamera = new GameObject("Bundle Outpost Preview Camera").AddComponent<Camera>();
            previewCamera.transform.SetParent(stage.transform, false);
            previewCamera.clearFlags = CameraClearFlags.Skybox;
            previewCamera.gameObject.AddComponent<Skybox>().material = skyMaterial;
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.nearClipPlane = .1f; previewCamera.farClipPlane = 180;
            previewCamera.fieldOfView = 35;
            previewCamera.allowHDR = true; previewCamera.allowMSAA = true;
            previewCamera.allowDynamicResolution = false;
            const float aspect = 1672f / 941;
            texture = new RenderTexture(1920, Mathf.RoundToInt(1920 / aspect), 24, RenderTextureFormat.DefaultHDR) {
                name = "Bundle outpost cinema", antiAliasing = 2, filterMode = FilterMode.Bilinear
            };
            texture.Create(); previewCamera.targetTexture = texture; previewCamera.aspect = aspect;
            Quaternion rotation = Quaternion.Euler(7, 215, 0);
            const float distance = 5.4f;
            Vector3 focus = stage.transform.position + Vector3.up * 1.05f;
            previewCamera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
            UpdateProjection();
            var data = previewCamera.GetUniversalAdditionalCameraData();
            data.volumeLayerMask = 1 << PreviewLayer;
            data.renderPostProcessing = true; data.requiresDepthTexture = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing; data.renderShadows = true;
            var volume = stage.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 100;
            grading = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = grading;
            var color = grading.Add<ColorAdjustments>(true);
            color.postExposure.value = .15f; color.contrast.value = 8; color.saturation.value = -5;
            grading.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var bloom = grading.Add<Bloom>(true); bloom.intensity.value = .12f; bloom.threshold.value = 1.2f;
            var depth = grading.Add<DepthOfField>(true); depth.mode.value = DepthOfFieldMode.Gaussian;
            depth.gaussianMaxRadius.value = .7f; depth.gaussianStart.value = distance + 5; depth.gaussianEnd.value = distance + 28;
            output.texture = texture; output.enabled = true;
        }
        void NormalizeAndGround(GameObject actor, Animator animator)
        {
            if (!animator.isHuman) return;
            HumanBodyBones[] chain = { HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips, HumanBodyBones.Spine,
                HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head };
            float height = 0; Transform previous = null;
            foreach (var bone in chain)
            {
                var joint = animator.GetBoneTransform(bone);
                if (joint == null) continue;
                if (previous != null) height += Vector3.Distance(previous.position, joint.position);
                previous = joint;
            }
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            if (head != null && neck != null) height += Vector3.Distance(head.position, neck.position) * 1.25f;
            if (height > .01f) actor.transform.localScale *= StandingHeight / height;
            animator.Update(0);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (left == null || right == null) return;
            float lowest = LowestVertex(actor);
            float footHeight = Mathf.Min(left.position.y, right.position.y);
            float sole = float.IsInfinity(lowest) ? StandingHeight * .06f : footHeight - lowest;
            grounded.Add(new Grounding { actor = actor, animator = animator, soleOffset = sole });
            actor.transform.position += Vector3.up * (stage.transform.position.y + .005f + sole - footHeight);
        }
        public static float LowestVertex(GameObject actor)
        {
            float lowest = float.PositiveInfinity;
            var pose = new Mesh(); var vertices = new List<Vector3>();
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!renderer.enabled) continue;
                // Compensate the imported renderer scale before transforming the baked vertices to world space.
                renderer.BakeMesh(pose, true); pose.GetVertices(vertices);
                foreach (var vertex in vertices) lowest = Mathf.Min(lowest, renderer.transform.TransformPoint(vertex).y);
                pose.Clear();
            }
            Destroy(pose); return lowest;
        }
        static void SetLayer(GameObject root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = PreviewLayer;
        }
        static void SetAmbient(GameObject root)
        {
            var ambient = new SphericalHarmonicsL2(); ambient.AddAmbientLight(new Color(.23f, .25f, .30f));
            var properties = new MaterialPropertyBlock(); properties.CopySHCoefficientArraysFrom(new[] { ambient });
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
                renderer.SetPropertyBlock(properties);
            }
        }
        public void Clear()
        {
            if (output != null) { output.texture = null; output.enabled = false; }
            if (previewCamera != null) { previewCamera.enabled = false; previewCamera.targetTexture = null; }
            if (stage != null) { stage.SetActive(false); Destroy(stage); }
            foreach (var entry in sceneLightMasks)
                if (entry.Key != null && entry.Key.cullingMask == (entry.Value & ~(1 << PreviewLayer))) entry.Key.cullingMask = entry.Value;
            sceneLightMasks.Clear();
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (grading != null)
            {
                foreach (var component in grading.components) Destroy(component);
                Destroy(grading);
            }
            actors.Clear(); grounded.Clear();
            stage = null; previewCamera = null; texture = null; grading = null;
        }
        void OnDisable() => Clear();
        void OnDestroy() => Clear();
    }
}
