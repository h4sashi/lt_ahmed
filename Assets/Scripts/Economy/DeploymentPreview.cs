using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SleepySailor.Economy
{
    /// <summary>Isolated visual models and the same outpost used by the Shop; no gameplay behaviours.</summary>
    public sealed class DeploymentPreview : MonoBehaviour
    {
        const int Layer = 30;
        readonly Dictionary<Light, int> previousMasks = new Dictionary<Light, int>();
        GameObject stage, actor;
        Camera cameraView;
        RenderTexture texture;
        RawImage output;
        DeploymentCatalog catalog;
        GameObject shown;
        bool shownWeapon;
        float yaw;
        public void Initialize(DeploymentCatalog data, RawImage target) { catalog = data; output = target; }
        public void Show(GameObject model, bool weapon)
        {
            if (model == shown && weapon == shownWeapon && stage != null) return;
            shown = model; shownWeapon = weapon; yaw = 0;
            EnsureStage();
            if (actor != null) { actor.SetActive(false); Destroy(actor); }
            if (model == null) return;
            var holder = new GameObject("Visual Model"); holder.transform.SetParent(stage.transform, false); holder.SetActive(false);
            actor = holder;
            var visual = Instantiate(model, holder.transform, false);
            visual.SetActive(true); visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            foreach (var behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true)) { behaviour.enabled = false; Destroy(behaviour); }
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in visual.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
            foreach (var agent in visual.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
            foreach (var source in visual.GetComponentsInChildren<AudioSource>(true)) source.enabled = false;
            var animator = visual.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.fireEvents = false; animator.applyRootMotion = false;
                animator.runtimeAnimatorController = catalog.idle;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            SetLayer(holder);
            holder.SetActive(true);
            if (animator != null && animator.runtimeAnimatorController != null) { animator.Rebind(); animator.Update(0); }
            var renderers = visual.GetComponentsInChildren<Renderer>().FindAllVisible();
            if (renderers.Count > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                float size = weapon ? Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) : bounds.size.y;
                if (size > .0001f) holder.transform.localScale = Vector3.one * ((weapon ? 1.65f : 2.1f) / size);
                bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Vector3 focus = weapon ? bounds.center : new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                holder.transform.position += stage.transform.position - focus + (weapon ? Vector3.up * 1.05f : Vector3.zero);
            }
            holder.transform.RotateAround(stage.transform.position + Vector3.up * 1.05f, Vector3.up, 35);
            var rotation = Quaternion.Euler(7, 215, 0);
            var target = stage.transform.position + Vector3.up * 1.05f;
            cameraView.transform.SetPositionAndRotation(target - rotation * Vector3.forward * (weapon ? 3.7f : 4.8f), rotation);
        }
        public void Rotate()
        {
            if (actor != null) { yaw += 45; actor.transform.RotateAround(stage.transform.position + Vector3.up * 1.05f, Vector3.up, 45); }
        }
        void EnsureStage()
        {
            if (stage != null) return;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if ((light.cullingMask & (1 << Layer)) != 0) { previousMasks[light] = light.cullingMask; light.cullingMask &= ~(1 << Layer); }
            stage = new GameObject("Deployment Visual Stage"); DontDestroyOnLoad(stage);
            stage.transform.position = new Vector3(0, -1500, 0);
            if (catalog.environment != null) Instantiate(catalog.environment, stage.transform, false);
            SetLayer(stage);
            foreach (var light in stage.GetComponentsInChildren<Light>(true)) light.cullingMask = 1 << Layer;
            cameraView = new GameObject("Deployment Camera").AddComponent<Camera>(); cameraView.transform.SetParent(stage.transform, false);
            cameraView.cullingMask = 1 << Layer; cameraView.fieldOfView = 35; cameraView.nearClipPlane = .05f; cameraView.farClipPlane = 180;
            cameraView.clearFlags = catalog.sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cameraView.backgroundColor = new Color(.09f, .10f, .09f);
            if (catalog.sky != null) cameraView.gameObject.AddComponent<Skybox>().material = catalog.sky;
            texture = new RenderTexture(768, 768, 24) { name = "Deployment Model Preview", antiAliasing = 2 };
            texture.Create(); cameraView.targetTexture = texture; output.texture = texture;
        }
        void LateUpdate()
        {
            if (cameraView == null || output == null) return;
            var size = output.rectTransform.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            float aspect = size.x / size.y;
            int height = Mathf.Clamp(Mathf.RoundToInt(768 / aspect), 256, 1536);
            if (texture.height != height) { cameraView.targetTexture = null; texture.Release(); texture.height = height; texture.Create(); cameraView.targetTexture = texture; }
            cameraView.aspect = aspect;
        }
        static void SetLayer(GameObject root)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = Layer;
            var ambient = new SphericalHarmonicsL2(); ambient.AddAmbientLight(new Color(.26f, .27f, .30f));
            var properties = new MaterialPropertyBlock(); properties.CopySHCoefficientArraysFrom(new[] { ambient });
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) { renderer.lightProbeUsage = LightProbeUsage.CustomProvided; renderer.SetPropertyBlock(properties); }
        }
        void OnDestroy()
        {
            foreach (var item in previousMasks) if (item.Key != null && item.Key.cullingMask == (item.Value & ~(1 << Layer))) item.Key.cullingMask = item.Value;
            if (cameraView != null) cameraView.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (stage != null) Destroy(stage);
        }
    }
    static class DeploymentRendererExtensions
    {
        public static List<Renderer> FindAllVisible(this Renderer[] values)
        {
            var result = new List<Renderer>(); foreach (var renderer in values) if (renderer.enabled && renderer.gameObject.activeInHierarchy) result.Add(renderer); return result;
        }
    }
}
