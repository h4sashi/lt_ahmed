using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.MainMenuUI
{
    // Keep authored control sizes while filling the viewport around the safe design.
    [DefaultExecutionOrder(-50)]
    public sealed class ShopScreenLayout : MonoBehaviour
    {
        public const float ReferenceAspect = 1672f / 941f;
        RectTransform design, purchase;
        RectTransform[] elements;
        Vector2[] alignment;
        readonly Vector3[] corners = new Vector3[4];
        Rect lastScreen, lastSafe;
        bool fitted;

        public static void Install(GameObject owner, RectTransform design)
        {
            var layout = owner.GetComponent<ShopScreenLayout>();
            if (layout != null) return;
            layout = owner.AddComponent<ShopScreenLayout>();
            layout.design = design;
            layout.purchase = design.Find("PurchasePanel") as RectTransform;
            var nodes = new System.Collections.Generic.List<RectTransform>();
            var anchors = new System.Collections.Generic.List<Vector2>();
            foreach (RectTransform child in design)
            {
                if (child == layout.purchase || child.name == "Scene Backdrop" || child.name == "Scene Shade") continue;
                float x = child.anchoredPosition.x, y = -child.anchoredPosition.y;
                // Right column, left column, and the centered tab strip.
                float horizontal = x >= 1138 ? 1 : x < 500 || y >= 710 ? -1 : 0;
                float vertical = y >= 710 ? -1 : 1;
                nodes.Add(child); anchors.Add(new Vector2(horizontal, vertical));
                // Convert bottom items once; selection indicators can still copy their peers' positions.
                if (vertical < 0) child.anchoredPosition += Vector2.up * design.rect.height;
            }
            layout.elements = nodes.ToArray(); layout.alignment = anchors.ToArray();
            var backdrop = owner.transform.Find("Backdrop");
            var fitter = backdrop != null ? backdrop.GetComponent<AspectRatioFitter>() : null;
            if (fitter != null) fitter.enabled = false;
            layout.Fit();
        }

        void LateUpdate() => Fit();

        void Fit()
        {
            if (design == null || elements == null) return;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null || Mathf.Abs(design.lossyScale.x) < .0001f) return;
            var screen = BoundsIn((RectTransform)canvas.rootCanvas.transform, design);
            var safe = BoundsIn((RectTransform)design.parent, design);
            if (fitted && screen == lastScreen && safe == lastSafe) return;
            fitted = true; lastScreen = screen; lastSafe = safe;
            var reference = design.rect;
            float left = (safe.xMin - reference.xMin) / reference.width;
            float right = (safe.xMax - reference.xMax) / reference.width;
            float top = (safe.yMax - reference.yMax) / reference.height;
            float bottom = (safe.yMin - reference.yMin) / reference.height;
            for (int i = 0; i < elements.Length; i++)
            {
                var anchor = new Vector2(alignment[i].x < 0 ? left : alignment[i].x > 0 ? right : 0,
                    alignment[i].y < 0 ? bottom : 1 + top);
                elements[i].anchorMin = elements[i].anchorMax = anchor;
            }
            SetBounds(design.Find("Scene Backdrop") as RectTransform, screen);
            SetBounds(design.Find("Scene Shade") as RectTransform, screen);
            SetBounds(purchase, Rect.MinMaxRect(reference.xMin + 1138 + right * reference.width,
                screen.yMin, screen.xMax, safe.yMax - 64));
            foreach (string name in new[] { "Backdrop", "Input Blocker" })
            {
                var rect = transform.Find(name) as RectTransform;
                SetBounds(rect, BoundsIn((RectTransform)canvas.rootCanvas.transform, (RectTransform)transform));
            }
        }

        Rect BoundsIn(RectTransform source, RectTransform target)
        {
            source.GetWorldCorners(corners);
            Vector2 min = target.InverseTransformPoint(corners[0]);
            Vector2 max = target.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        static void SetBounds(RectTransform rect, Rect bounds)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = bounds.center;
            rect.sizeDelta = bounds.size;
        }

        public static void Project(Camera camera, RawImage output, Matrix4x4 projection)
        {
            var viewport = output.rectTransform.rect;
            var reference = ((RectTransform)output.transform.parent).rect;
            if (viewport.width <= 0 || viewport.height <= 0) return;
            // Extend the camera's view into the margins, preserving the original actor framing.
            Vector2 center = output.rectTransform.localPosition;
            projection.SetRow(0, projection.GetRow(0) * (reference.width / viewport.width) +
                projection.GetRow(3) * (-2 * center.x / viewport.width));
            projection.SetRow(1, projection.GetRow(1) * (reference.height / viewport.height) +
                projection.GetRow(3) * (-2 * center.y / viewport.height));
            float aspect = viewport.width / viewport.height;
            var texture = camera.targetTexture;
            int width = Mathf.Clamp(Screen.width, 1280, 3840);
            int height = Mathf.Max(1, Mathf.RoundToInt(width / aspect));
            if (texture != null && (texture.width != width || texture.height != height))
            {
                camera.targetTexture = null;
                texture.Release(); texture.width = width; texture.height = height; texture.Create();
                camera.targetTexture = texture;
                output.texture = texture;
            }
            camera.aspect = aspect;
            camera.projectionMatrix = projection;
        }
    }
}
