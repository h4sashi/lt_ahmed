using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>A 780-unit-tall page inside the safe area. Its width follows the phone, so left and right controls
    /// keep their distance from the edges. Works under any Canvas Scaler, nested or not.</summary>
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public sealed class ColdFrame : MonoBehaviour
    {
        [Tooltip("Turn off when a parent already keeps clear of the notch.")]
        public bool useScreenSafeArea = true;
        [Tooltip("Narrower screens than this shrink the page instead of letting its two sides collide.")]
        public float minWidth = 1360;

        void OnEnable() { Canvas.preWillRenderCanvases += Fit; Fit(); }
        void OnDisable() { Canvas.preWillRenderCanvases -= Fit; }

        public void Fit()
        {
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform parent)) return;
            Rect space = parent.rect;
            if (space.width <= 0 || space.height <= 0) return;
            Rect area = space;
            if (useScreenSafeArea && Screen.width > 0 && Screen.height > 0)
            {
                Rect safe = Screen.safeArea;
                area = new Rect(space.xMin + space.width * safe.xMin / Screen.width, space.yMin + space.height * safe.yMin / Screen.height,
                    space.width * safe.width / Screen.width, space.height * safe.height / Screen.height);
            }
            float scale = Mathf.Max(.001f, Mathf.Min(area.height / ColdTheme.Reference.y, area.width / Mathf.Max(1, minWidth)));
            var middle = Vector2.one * .5f;
            var size = new Vector2(area.width / scale, ColdTheme.Reference.y);
            Vector2 position = area.center - space.center;
            if (rect.anchorMin != middle) rect.anchorMin = middle;
            if (rect.anchorMax != middle) rect.anchorMax = middle;
            if (rect.pivot != middle) rect.pivot = middle;
            if (rect.sizeDelta != size) rect.sizeDelta = size;
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
            if (!Mathf.Approximately(rect.localScale.x, scale)) rect.localScale = new Vector3(scale, scale, 1);
        }
    }
}
