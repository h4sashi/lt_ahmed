using System.Collections.Generic;
using SixPathStudios.BundlesUI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>The spotlit container lane behind Deploy, Character and the shop. Shows operatives, a weapon, or
    /// anything a page adds itself, and frees the 3D scene when the page closes.</summary>
    public sealed class ColdLane : MonoBehaviour
    {
        public const float OperativeHeight = 1.75f, WeaponSize = 1.25f, WeaponHeight = .9f, WeaponSpin = 12, Gap = .92f;
        public RawImage output;
        /// <summary>Space the page's controls take from the left and right edges. The shot keeps out of it.</summary>
        public Vector2 room;
        /// <summary>The largest the subject is drawn, and the lowest place on the page it may stand (0 for anywhere).</summary>
        public float most = 1, floor;
        ColdStage stage;
        readonly List<GameObject> models = new List<GameObject>();
        readonly List<Object> shown = new List<Object>();
        string heading, line; bool weapon, touched;
        public IReadOnlyList<GameObject> Models => models;
        public ColdStage Stage => stage;
        public bool ReducedMotion { get; set; }

        /// <summary>Adds the full-screen picture behind a page.</summary>
        public static ColdLane Build(Transform parent)
        {
            var back = ColdUI.Fill(parent, "Lane Backdrop"); back.gameObject.AddComponent<ColdBleed>();
            ColdUI.Shape(ColdUI.Fill(back, "Night"), ColdShape.Kind.Box, 0, ColdTheme.Hex("#090B12")).raycastTarget = true;
            var picture = ColdUI.Fill(back, "Lane View").gameObject.AddComponent<RawImage>(); picture.color = Color.clear; picture.raycastTarget = true;
            var lane = back.gameObject.AddComponent<ColdLane>(); lane.output = picture; return lane;
        }

        public ColdStage Open()
        {
            if (stage != null) return stage;
            output.color = Color.clear; stage = ColdStage.Create(ColdStage.Lane, output);
            if (stage == null)
            {
                // The lane has not been built: a plain dark stage still shows the model.
                stage = new GameObject("Plain Stage").AddComponent<ColdStage>(); stage.transform.position = Vector3.down * 1000;
                var light = new GameObject("Light").AddComponent<Light>(); light.transform.SetParent(stage.transform, false);
                light.type = LightType.Directional; light.transform.localRotation = Quaternion.Euler(35, 160, 0); light.cullingMask = ColdStage.Mask;
                stage.sky = stage.fog = ColdTheme.Hex("#090B12"); stage.Begin(output);
            }
            // The weakest phones draw a smaller picture instead of losing the preview.
            stage.sharpness = QualitySettings.GetQualityLevel() == 0 ? .8f : 1; Settle(stage.reach); stage.Compose();
            return stage;
        }

        /// <summary>Tells the shot how far the subject reaches to each side, in metres.</summary>
        public void Settle(Vector2 reach) { if (stage == null) return; stage.reach = reach; stage.room = room; stage.most = most; stage.floor = floor; }

        public void Title(string name, string detail) { heading = name; line = detail; if (stage != null) stage.SetTitle(name, detail); }

        public void ShowOperatives(RuntimeAnimatorController idle, params GameObject[] prefabs)
        {
            if (!Changed(false, prefabs)) return; Settle(Vector2.one * ((prefabs.Length - 1) * .5f * Gap + .42f));
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] == null) continue;
                var model = Add(prefabs[i]); var animator = model.GetComponentInChildren<Animator>(true);
                if (animator != null)
                {
                    animator.enabled = true; animator.fireEvents = false; animator.applyRootMotion = false; animator.updateMode = AnimatorUpdateMode.UnscaledTime; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    if (idle != null) animator.runtimeAnimatorController = idle;
                }
                model.SetActive(true);
                if (animator != null && animator.isHuman) CharacterVisualScale.FitStanding(model.transform, animator, model.GetComponentsInChildren<Renderer>(), OperativeHeight, stage.transform.position.y);
                // Different proportions still put every sole on the ground.
                float sole = BundleShopPreview.LowestVertex(model);
                if (!float.IsInfinity(sole)) model.transform.position += Vector3.up * (stage.transform.position.y + .005f - sole);
                model.transform.localPosition += Vector3.left * ((i - (prefabs.Length - 1) * .5f) * Gap);
                if (animator != null && i > 0) animator.Update(1.3f * i); // Nobody moves in step.
            }
        }

        public void ShowWeapon(GameObject prefab)
        {
            if (!Changed(true, prefab)) return; Settle(Vector2.one * .72f);
            if (prefab == null) return;
            var model = Add(prefab); model.SetActive(true);
            if (!Bounds(model, out var bounds)) return;
            model.transform.localScale *= WeaponSize / Mathf.Max(.001f, Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z));
            // The longest side lies across the view.
            if (bounds.size.y > bounds.size.x && bounds.size.y > bounds.size.z) model.transform.localRotation = Quaternion.Euler(0, 0, 78) * model.transform.localRotation;
            else if (bounds.size.z > bounds.size.x) model.transform.localRotation = Quaternion.Euler(0, 90, 0) * model.transform.localRotation;
            Bounds(model, out bounds); model.transform.position += stage.transform.TransformPoint(Vector3.up * WeaponHeight) - bounds.center;
        }

        bool Changed(bool isWeapon, params GameObject[] prefabs)
        {
            bool same = stage != null && weapon == isWeapon && shown.Count == prefabs.Length;
            for (int i = 0; same && i < prefabs.Length; i++) same = shown[i] == prefabs[i];
            if (same) return false;
            Open(); Empty(); weapon = isWeapon; shown.AddRange(prefabs); touched = false;
            stage.Subject.localRotation = Quaternion.identity; if (stage.crate != null) stage.crate.SetActive(isWeapon);
            stage.SetTitle(heading, line); return true;
        }

        /// <summary>Removes the current model so a page can add its own.</summary>
        public void Empty()
        {
            foreach (var model in models) if (model != null) { model.SetActive(false); Destroy(model); }
            models.Clear(); shown.Clear(); if (stage != null && stage.crate != null) stage.crate.SetActive(false);
        }

        GameObject Add(GameObject prefab)
        {
            // Built inactive, so no gameplay script on the prefab ever wakes up.
            var holder = new GameObject("Visual Model"); holder.SetActive(false); holder.transform.SetParent(stage.Subject, false);
            var model = Instantiate(prefab, holder.transform, false); model.SetActive(true); model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) { behaviour.enabled = false; Destroy(behaviour); }
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
            foreach (var agent in model.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
            foreach (var sound in model.GetComponentsInChildren<AudioSource>(true)) sound.enabled = false;
            models.Add(holder); stage.Adopt(holder); return holder;
        }

        static bool Bounds(GameObject model, out Bounds bounds)
        {
            bounds = default; bool any = false;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                if (any) bounds.Encapsulate(renderer.bounds); else { bounds = renderer.bounds; any = true; }
            }
            return any && bounds.size.sqrMagnitude > 0;
        }

        /// <summary>Dragging turns whatever stands in the light.</summary>
        public void Rotate(float degrees) { if (stage == null) return; touched = true; stage.Subject.Rotate(0, degrees, 0, Space.Self); }

        void LateUpdate()
        {
            if (stage == null) return;
            stage.Hold = ReducedMotion; if (output.color.a < 1 && stage.Drawn) output.color = Color.white;
            if (weapon && !touched && !ReducedMotion) stage.Subject.Rotate(0, WeaponSpin * Time.unscaledDeltaTime, 0, Space.Self);
        }

        public void Clear() { Empty(); ColdStage.End(ref stage); if (output != null) output.color = Color.clear; }
        void OnDisable() => Clear();
    }
}
