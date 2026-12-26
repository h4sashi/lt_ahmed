using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>The picture behind a menu page. The still shows first; the live scene fades in over it once
    /// it has drawn. The still stays with Reduced Motion, or if the scene cannot be loaded.</summary>
    public sealed class ColdBackdrop : MonoBehaviour
    {
        public RawImage still, live;
        public ColdFade edge;
        public ColdShape shade;
        public string stage = ColdStage.Campfire;
        ColdStage scene; Coroutine loading;
        public bool ReducedMotion { get; set; }

        public static ColdBackdrop Build(Transform parent, Texture picture, string stageName)
        {
            var root = ColdUI.Fill(parent, "Cold State Backdrop"); var view = root.gameObject.AddComponent<ColdBackdrop>(); view.stage = stageName;
            view.still = Layer(root, "Still"); view.still.texture = picture; view.still.gameObject.AddComponent<ColdCover>();
            view.live = Layer(root, "Live"); view.live.enabled = false;
            var side = ColdUI.Fill(root, "Dark Edge"); side.anchorMax = new Vector2(.55f, 1);
            view.edge = side.gameObject.AddComponent<ColdFade>(); view.edge.color = new Color(.04f, .04f, .05f, .82f); view.edge.raycastTarget = false;
            view.shade = ColdUI.Shape(ColdUI.Fill(root, "Shade"), ColdShape.Kind.Box, 0, Color.clear); return view;
        }
        static RawImage Layer(Transform parent, string name)
        {
            var image = ColdUI.Fill(parent, name).gameObject.AddComponent<RawImage>(); image.raycastTarget = false; return image;
        }

        /// <summary>Shows the scene, darkened by this much. Hiding it also frees the 3D scene.</summary>
        public void Show(bool visible, float dark = 0)
        {
            gameObject.SetActive(visible);
            if (!visible) { Clear(); return; }
            shade.color = new Color(.06f, .055f, .05f, dark); edge.enabled = dark < .5f;
            if (scene == null && loading == null && !ReducedMotion) loading = StartCoroutine(Load());
        }
        IEnumerator Load()
        {
            var request = Resources.LoadAsync<GameObject>(stage); yield return request;
            if (request.asset is GameObject prefab)
            {
                live.color = Color.clear; live.enabled = true; scene = ColdStage.Create(prefab, live); if (QualitySettings.GetQualityLevel() == 0) scene.sharpness = Mathf.Min(scene.sharpness, .8f);
                while (scene != null && !scene.Drawn) yield return null;
                for (float seen = 0; seen < 1; seen += Time.unscaledDeltaTime / .5f) { yield return null; live.color = new Color(1, 1, 1, Mathf.Clamp01(seen)); }
                live.color = Color.white; still.enabled = false;
            }
            loading = null;
        }
        void Clear()
        {
            if (loading != null) { StopCoroutine(loading); loading = null; }
            ColdStage.End(ref scene); live.enabled = false; still.enabled = true;
        }
        void Update() { if (scene != null && ReducedMotion) Clear(); }
        void OnDisable() => Clear();
    }
}
