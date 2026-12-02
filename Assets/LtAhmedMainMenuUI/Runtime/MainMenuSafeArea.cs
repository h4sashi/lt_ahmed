using UnityEngine;

namespace SixPathStudios.MainMenuUI
{
    /// <summary>Fits a fixed landscape composition inside the device safe area.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MainMenuSafeArea : MonoBehaviour
    {
        public RectTransform designRoot;
        public Vector2 referenceSize = new Vector2(1686f, 933f);
        public bool useScreenSafeArea = true;

        private Rect lastSafe;
        private Vector2 lastParentSize;
        private Vector2Int lastScreen;

        private void OnEnable()
        {
            Canvas.preWillRenderCanvases += FitBeforeRender;
            Apply(true);
        }
        private void OnDisable() { Canvas.preWillRenderCanvases -= FitBeforeRender; }
        private void FitBeforeRender() { Apply(false); }
        private void Update() { Apply(false); }

        private void Apply(bool force)
        {
            RectTransform rect = (RectTransform)transform;
            RectTransform parent = transform.parent as RectTransform;
            if (parent == null || designRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = useScreenSafeArea ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
            if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
            Vector2 size = parent.rect.size;
            Vector2Int screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == lastSafe && size == lastParentSize && screen == lastScreen) return;
            lastSafe = safe; lastParentSize = size; lastScreen = screen;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            float width = size.x * safe.width / Screen.width;
            float height = size.y * safe.height / Screen.height;
            float scale = Mathf.Min(width / Mathf.Max(1f, referenceSize.x), height / Mathf.Max(1f, referenceSize.y));
            designRoot.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
