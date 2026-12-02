using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SixPathStudios.TakedownsUI
{
    // An isolated product stage: no navigation, gameplay controllers or animation events.
    public sealed class TakedownShopPreview : MonoBehaviour
    {
        const int PreviewLayer = 30;
        static readonly HumanBodyBones[] FramingBones = {
            HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.Chest,
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm
        };
        public GameObject attackerPrefab, victimPrefab, environmentPrefab;
        public Material skyMaterial;
        public RawImage output;
        [Header("Cinematic composition")]
        [Range(25, 50)] public float fieldOfView = 35;
        [Range(0, 15)] public float orbitDegrees = 7;
        public Vector2 compositionCenter = new Vector2(.435f, .56f);
        [Min(.5f)] public float standingHeight = 2.1f;
        readonly Dictionary<Light, int> sceneLightMasks = new Dictionary<Light, int>();
        GameObject stage;
        Transform attackerRoot, victimRoot, environment;
        Animator attacker, victim;
        Camera previewCamera;
        RenderTexture texture;
        PlayableGraph graph;
        AnimationClipPlayable attackerMotion, victimMotion;
        VolumeProfile grading;
        DepthOfField depthOfField;
        bool ready, normalized;
        TakedownShopMove move;
        float seconds, shotYaw, shotPitch, loopAt = -1;
        public bool loopPreview = true;
        AnimationCurve focusX, focusY, focusZ, distanceCurve;
        public bool Playing { get; private set; }
        public float Progress => !ready ? 0 : seconds / Duration;
        float Duration => Mathf.Max(.01f, move.attackerClip.length);
        public bool Available => attackerPrefab != null && victimPrefab != null && environmentPrefab != null;
        public Camera PreviewCamera => previewCamera;
        public Vector3 GroundAnchor { get; private set; }

        public void Show(TakedownShopMove selected)
        {
            if (!Available || selected == null || selected.attackerClip == null || selected.victimClip == null) return;
            EnsureStage();
            if (graph.IsValid()) graph.Destroy();
            move = selected; ready = false; seconds = 0; loopAt = -1;
            attackerRoot.localPosition = victimRoot.localPosition = Vector3.zero;
            attackerRoot.localRotation = victimRoot.localRotation = Quaternion.identity;
            foreach (var actor in new[] { attacker, victim })
            {
                actor.runtimeAnimatorController = null;
                actor.applyRootMotion = false;
                actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                actor.fireEvents = false;
                actor.Rebind();
            }
            // One graph owns both clocks. Normal playback advances the graph, rather
            // than repeatedly entering controller states and their transitions.
            graph = PlayableGraph.Create("Takedown product preview");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            attackerMotion = Connect(attacker, move.attackerClip);
            victimMotion = Connect(victim, move.victimClip);
            victimMotion.SetSpeed(move.victimClip.length / Duration);
            graph.Play(); SampleAt(0);
            if (!normalized)
            {
                NormalizeHeight(attackerRoot, attacker); NormalizeHeight(victimRoot, victim); normalized = true;
                SampleAt(0);
            }
            GroundActor(attackerRoot, attacker); GroundActor(victimRoot, victim);
            var pair = new PairedTakedown { attackerState = move.attackerState, victimState = move.victimState };
            Vector3 offset = new Vector3(0, 0, -.7f);
            if (PairedTakedownAlignment.TryGetOffset(attacker, victim, pair, attackerRoot, victimRoot, out var calibrated)) offset = calibrated;
            attackerRoot.localPosition += new Vector3(offset.x, 0, offset.z);
            GroundAnchor = (attackerRoot.position + victimRoot.position) * .5f;
            GroundAnchor = new Vector3(GroundAnchor.x, stage.transform.position.y, GroundAnchor.z);
            ComposeShot();
            ready = true; Playing = true;
            SampleAt(0); PlaceCamera();
        }

        AnimationClipPlayable Connect(Animator actor, AnimationClip clip)
        {
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false);
            var animationOutput = AnimationPlayableOutput.Create(graph, actor.name, actor);
            animationOutput.SetSourcePlayable(playable);
            return playable;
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
            stage = new GameObject("Takedown Shop Preview Stage");
            stage.transform.position = new Vector3(0, -1000, 0);
            environment = Instantiate(environmentPrefab, stage.transform).transform;
            attackerRoot = Instantiate(attackerPrefab, stage.transform).transform;
            victimRoot = Instantiate(victimPrefab, stage.transform).transform;
            attacker = attackerRoot.GetComponentInChildren<Animator>();
            victim = victimRoot.GetComponentInChildren<Animator>();
            foreach (Transform child in stage.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = PreviewLayer;
            // Supply stage ambient light without changing the live menu's RenderSettings.
            var ambient = new SphericalHarmonicsL2(); ambient.AddAmbientLight(new Color(.23f, .25f, .30f));
            var properties = new MaterialPropertyBlock(); properties.CopySHCoefficientArraysFrom(new[] { ambient });
            foreach (var renderer in stage.GetComponentsInChildren<Renderer>())
            {
                renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
                renderer.SetPropertyBlock(properties);
            }
            previewCamera = new GameObject("Preview Camera").AddComponent<Camera>();
            previewCamera.transform.SetParent(stage.transform, false);
            previewCamera.clearFlags = CameraClearFlags.Skybox;
            previewCamera.backgroundColor = new Color(.38f, .25f, .28f);
            previewCamera.gameObject.AddComponent<Skybox>().material = skyMaterial;
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.nearClipPlane = .1f; previewCamera.farClipPlane = 180;
            previewCamera.fieldOfView = fieldOfView;
            previewCamera.allowHDR = true; previewCamera.allowMSAA = true;
            previewCamera.allowDynamicResolution = false;
            float aspect = 1672f / 941;
            texture = new RenderTexture(1920, Mathf.RoundToInt(1920 / aspect), 24, RenderTextureFormat.DefaultHDR) {
                name = "Takedown outpost cinema", antiAliasing = 2, filterMode = FilterMode.Bilinear
            };
            texture.Create(); previewCamera.targetTexture = texture; previewCamera.aspect = aspect;
            var data = previewCamera.GetUniversalAdditionalCameraData();
            data.volumeLayerMask = 1 << PreviewLayer;
            data.renderPostProcessing = true;
            data.requiresDepthTexture = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;
            var volume = stage.AddComponent<Volume>(); stage.layer = PreviewLayer;
            volume.isGlobal = true; volume.priority = 100;
            grading = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = grading;
            var color = grading.Add<ColorAdjustments>(true);
            color.postExposure.value = .15f; color.contrast.value = 8; color.saturation.value = -5;
            var tone = grading.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
            var bloom = grading.Add<Bloom>(true); bloom.intensity.value = .12f; bloom.threshold.value = 1.2f;
            depthOfField = grading.Add<DepthOfField>(true);
            depthOfField.mode.value = DepthOfFieldMode.Gaussian;
            depthOfField.gaussianMaxRadius.value = .7f;
            output.texture = texture; output.enabled = true;
        }
        void NormalizeHeight(Transform root, Animator actor)
        {
            // Standing stature comes from bone lengths, independent of a crouched
            // opening pose or stale skinned-renderer bounds after retargeting.
            HumanBodyBones[] chain = { HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips, HumanBodyBones.Spine,
                HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head };
            float height = 0; Transform previous = null;
            foreach (var bone in chain)
            {
                Transform joint = actor.GetBoneTransform(bone);
                if (joint == null) continue;
                if (previous != null) height += Vector3.Distance(previous.position, joint.position);
                previous = joint;
            }
            height += Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.Head).position,
                actor.GetBoneTransform(HumanBodyBones.Neck).position) * 1.25f;
            if (height > .01f) root.localScale *= standingHeight / height;
        }
        void GroundActor(Transform root, Animator actor)
        {
            Vector3 left = actor.GetBoneTransform(HumanBodyBones.LeftFoot).position;
            Vector3 right = actor.GetBoneTransform(HumanBodyBones.RightFoot).position;
            var toe = actor.GetBoneTransform(HumanBodyBones.LeftToes);
            float sole = toe != null ? Vector3.Distance(left, toe.position) * .3f : standingHeight * .03f;
            root.position += Vector3.up * (stage.transform.position.y + sole - Mathf.Min(left.y, right.y));
        }
        void ComposeShot()
        {
            shotYaw = move.animatorId == 1 ? 85 : move.animatorId == 2 ? 80 : move.animatorId == 3 ? 95 :
                move.animatorId == 4 ? 75 : move.animatorId == 5 ? 95 : move.animatorId == 6 ? 100 : move.animatorId == 7 ? 105 : 85;
            environment.localRotation = Quaternion.Euler(0, shotYaw - 35, 0);
            shotPitch = move.animatorId == 2 ? 23 : move.animatorId == 1 ? 16 : 8;
            const int segments = 24;
            var samples = new List<Vector3>[segments + 1];
            for (int sample = 0; sample <= segments; sample++)
            {
                SampleAt(sample / (float)segments);
                samples[sample] = new List<Vector3>(FramingBones.Length * 2);
                foreach (var actor in new[] { attacker, victim })
                    foreach (var bone in FramingBones)
                    {
                        var joint = actor.GetBoneTransform(bone);
                        if (joint != null) samples[sample].Add(joint.position);
                    }
            }
            focusX = new AnimationCurve(); focusY = new AnimationCurve(); focusZ = new AnimationCurve(); distanceCurve = new AnimationCurve();
            float tangent = Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad);
            for (int sample = 0; sample <= segments; sample++)
            {
                // Look ahead and behind in the authored action. These cached curves
                // anticipate throws while avoiding live bone tracking and zoom jitter.
                int first = Mathf.Max(0, sample - 2), last = Mathf.Min(segments, sample + 2);
                Bounds bounds = new Bounds(samples[sample][0], Vector3.zero);
                for (int neighbour = first; neighbour <= last; neighbour++)
                    foreach (Vector3 point in samples[neighbour]) bounds.Encapsulate(point);
                Vector3 focus = bounds.center;
                focus.y = Mathf.Max(GroundAnchor.y + .8f, focus.y);
                float distance = 4.6f;
                foreach (float yaw in new[] { shotYaw - orbitDegrees * .5f, shotYaw + orbitDegrees * .5f })
                {
                    Quaternion inverse = Quaternion.Inverse(Quaternion.Euler(shotPitch, yaw + 180, 0));
                    for (int neighbour = first; neighbour <= last; neighbour++)
                        foreach (Vector3 point in samples[neighbour])
                        {
                            Vector3 p = inverse * (point - focus);
                            distance = Mathf.Max(distance,
                                (Mathf.Abs(p.x) + .2f) / (tangent * SixPathStudios.MainMenuUI.ShopScreenLayout.ReferenceAspect * .46f) - p.z,
                                (Mathf.Abs(p.y) + .2f) / (tangent * .65f) - p.z);
                        }
                }
                float phase = sample / (float)segments;
                focusX.AddKey(phase, focus.x); focusY.AddKey(phase, focus.y); focusZ.AddKey(phase, focus.z);
                distanceCurve.AddKey(phase, distance * 1.08f);
            }
            foreach (var curve in new[] { focusX, focusY, focusZ, distanceCurve })
                for (int key = 0; key < curve.length; key++) curve.SmoothTangents(key, 0);
        }
        void PlaceCamera()
        {
            float phase = Progress;
            float eased = Mathf.SmoothStep(0, 1, phase);
            float yaw = shotYaw + (eased - .5f) * orbitDegrees;
            Quaternion rotation = Quaternion.Euler(shotPitch, yaw + 180, 0);
            float distance = distanceCurve.Evaluate(phase) * (1 - .02f * Mathf.Sin(eased * Mathf.PI));
            Vector3 focus = new Vector3(focusX.Evaluate(phase), focusY.Evaluate(phase), focusZ.Evaluate(phase));
            previewCamera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
            UpdateProjection();
            depthOfField.gaussianStart.value = distance + 5;
            depthOfField.gaussianEnd.value = distance + 28;
        }
        void UpdateProjection()
        {
            var projection = Matrix4x4.Perspective(fieldOfView, SixPathStudios.MainMenuUI.ShopScreenLayout.ReferenceAspect, previewCamera.nearClipPlane, previewCamera.farClipPlane);
            projection[0, 2] = 1 - 2 * compositionCenter.x;
            projection[1, 2] = 1 - 2 * compositionCenter.y;
            SixPathStudios.MainMenuUI.ShopScreenLayout.Project(previewCamera, output, projection);
        }
        void LateUpdate()
        {
            if (!ready) return;
            if (!Playing)
            {
                UpdateProjection();
                if (loopAt >= 0 && Time.unscaledTime >= loopAt) Replay();
                return;
            }
            float step = Mathf.Min(Time.unscaledDeltaTime, Duration - seconds);
            seconds += step;
            // Advance both clips exactly once, in LateUpdate, even when the menu pauses time.
            graph.Evaluate(Mathf.Min(step, Mathf.Max(0, Duration - .0001f - (seconds - step))));
            PlaceCamera();
            if (seconds >= Duration) { Playing = false; loopAt = loopPreview ? Time.unscaledTime + .8f : -1; }
        }
        void SampleAt(float phase)
        {
            phase = Mathf.Clamp(phase, 0, .9999f);
            attackerMotion.SetTime(phase * move.attackerClip.length);
            victimMotion.SetTime(phase * move.victimClip.length);
            graph.Evaluate(0);
        }
        public void Toggle() { loopAt = -1; if (!ready) return; if (Progress >= 1) Replay(); else Playing = !Playing; }
        public void Replay() { if (!ready) return; seconds = 0; loopAt = -1; Playing = true; SampleAt(0); PlaceCamera(); }
        public void Seek(float normalizedTime) { if (!ready) return; loopAt = -1; seconds = Mathf.Clamp01(normalizedTime) * Duration; SampleAt(Progress); PlaceCamera(); }
        public void Clear()
        {
            Playing = ready = normalized = false; loopAt = -1;
            if (graph.IsValid()) graph.Destroy();
            foreach (var entry in sceneLightMasks)
                if (entry.Key != null && entry.Key.cullingMask == (entry.Value & ~(1 << PreviewLayer))) entry.Key.cullingMask = entry.Value;
            sceneLightMasks.Clear();
            if (output != null) { output.texture = null; output.enabled = false; }
            if (previewCamera != null) { previewCamera.enabled = false; previewCamera.targetTexture = null; }
            if (stage != null) { stage.SetActive(false); Destroy(stage); }
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (grading != null)
            {
                foreach (var component in grading.components) Destroy(component);
                Destroy(grading);
            }
            previewCamera = null; stage = null; texture = null; move = null; grading = null;
        }
        void OnDisable() => Clear();
    }
}
