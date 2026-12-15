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
        // The existing Renderer layer is included in every project URP quality preset.
        const int Layer = 30, ModelLayer = 14;
        const int PreviewMask = (1 << Layer) | (1 << ModelLayer);
        const float CharacterHeight = CharacterVisualScale.PreviewHeight * .9f;
        readonly Dictionary<Light, int> previousMasks = new Dictionary<Light, int>();
        readonly Vector3[] regionCorners = new Vector3[4];
        GameObject stage, actor;
        Camera cameraView;
        RenderTexture texture;
        VolumeProfile grading;
        RawImage output;
        RectTransform modelRegion;
        float framingWidth;
        DeploymentCatalog catalog;
        GameObject shown;
        bool shownWeapon;
        public void Initialize(DeploymentCatalog data, RawImage target, RectTransform region) { catalog = data; output = target; modelRegion = region; }
        public void Show(GameObject model, bool weapon)
        {
            if (model == shown && weapon == shownWeapon && stage != null) return;
            shown = model; shownWeapon = weapon;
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
            SetLayer(holder, ModelLayer);
            holder.SetActive(true);
            if (animator != null && animator.runtimeAnimatorController != null) { animator.Rebind(); animator.Update(0); }
            var renderers = visual.GetComponentsInChildren<Renderer>().FindAllVisible();
            if (!weapon && animator != null && animator.isHuman)
                CharacterVisualScale.FitStanding(holder.transform, animator, renderers.ToArray(), CharacterHeight, stage.transform.position.y);
            else if (renderers.Count > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                float size = weapon ? Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) : bounds.size.y;
                if (size > .0001f) holder.transform.localScale = Vector3.one * ((weapon ? 1.65f : CharacterHeight) / size);
                bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Vector3 focus = weapon ? bounds.center : new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                holder.transform.position += stage.transform.position - focus + (weapon ? Vector3.up * 1.05f : Vector3.zero);
            }
            holder.transform.RotateAround(stage.transform.position + Vector3.up * 1.05f, Vector3.up, 35);
            if (!weapon)
            {
                // Use the Shop's posed mesh measurement so the soles meet the shadow receiver.
                float sole = SixPathStudios.BundlesUI.BundleShopPreview.LowestVertex(holder);
                if (!float.IsInfinity(sole)) holder.transform.position += Vector3.up * (stage.transform.position.y + .005f - sole);
            }
            framingWidth = weapon ? 1.65f : 1.1f;
        }
        public void Rotate(float degrees)
        {
            if (actor != null) { actor.transform.RotateAround(stage.transform.position + Vector3.up * 1.05f, Vector3.up, degrees); }
        }
        void EnsureStage()
        {
            if (stage != null) return;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if ((light.cullingMask & PreviewMask) != 0) { previousMasks[light] = light.cullingMask; light.cullingMask &= ~PreviewMask; }
            stage = new GameObject("Deployment Visual Stage"); DontDestroyOnLoad(stage);
            stage.transform.position = new Vector3(0, -1500, 0);
            if (catalog.environment != null) Instantiate(catalog.environment, stage.transform, false);
            SetLayer(stage);
            foreach (var light in stage.GetComponentsInChildren<Light>(true)) light.cullingMask = PreviewMask;
            cameraView = new GameObject("Deployment Camera").AddComponent<Camera>(); cameraView.transform.SetParent(stage.transform, false);
            cameraView.cullingMask = PreviewMask; cameraView.fieldOfView = 35; cameraView.nearClipPlane = .05f; cameraView.farClipPlane = 180;
            cameraView.clearFlags = catalog.sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cameraView.backgroundColor = new Color(.09f, .10f, .09f);
            if (catalog.sky != null) cameraView.gameObject.AddComponent<Skybox>().material = catalog.sky;
            texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.DefaultHDR) { name = "Deployment Model Preview", antiAliasing = 2 };
            texture.Create(); cameraView.targetTexture = texture; output.texture = texture;
            grading = MenuPreviewLighting.Apply(stage, cameraView, PreviewMask);
        }
        void LateUpdate()
        {
            if (cameraView == null || output == null || modelRegion == null) return;
            var size = output.rectTransform.rect.size;
            if (size.x <= 0 || size.y <= 0 || Screen.width <= 0 || Screen.height <= 0) return;
            float aspect = size.x / size.y;
            int width = aspect < 1 ? 900 : 1600;
            int height = Mathf.Clamp(Mathf.RoundToInt(width / aspect), 256, 1800);
            if (texture.width != width || texture.height != height)
            {
                cameraView.targetTexture = null; texture.Release(); texture.width = width; texture.height = height; texture.Create(); cameraView.targetTexture = texture;
            }
            cameraView.aspect = aspect;
            // Frame the subject inside its safe-area region while rendering one uninterrupted outpost.
            modelRegion.GetWorldCorners(regionCorners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(null, regionCorners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(null, regionCorners[2]);
            var region = new Rect(min.x / Screen.width, min.y / Screen.height, (max.x - min.x) / Screen.width, (max.y - min.y) / Screen.height);
            if (region.width <= 0 || region.height <= 0) return;
            float tangent = Mathf.Tan(cameraView.fieldOfView * .5f * Mathf.Deg2Rad);
            // Keep the original camera framing so the smaller character leaves headroom below the header.
            float modelHeight = shownWeapon ? 1.65f : CharacterVisualScale.PreviewHeight;
            float distance = Mathf.Max(modelHeight / (2 * tangent * region.height * .98f), framingWidth / (2 * tangent * aspect * region.width * .9f));
            float viewHeight = 2 * distance * tangent;
            var rotation = Quaternion.Euler(5, 215, 0);
            var focus = stage.transform.position + Vector3.up * 1.05f;
            var position = focus - rotation * Vector3.forward * distance
                + rotation * Vector3.right * ((.5f - region.center.x) * viewHeight * aspect)
                + rotation * Vector3.up * ((.5f - region.center.y) * viewHeight);
            cameraView.transform.SetPositionAndRotation(position, rotation);
        }
        static void SetLayer(GameObject root, int layer = Layer)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = layer;
            MenuPreviewLighting.Ambient(root);
        }
        void OnDestroy()
        {
            foreach (var item in previousMasks) if (item.Key != null && item.Key.cullingMask == (item.Value & ~PreviewMask)) item.Key.cullingMask = item.Value;
            if (cameraView != null) cameraView.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
            MenuPreviewLighting.Release(grading);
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
