using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Stretches a background over the whole screen, even inside a page that keeps clear of the notch.</summary>
    [ExecuteAlways]
    public sealed class ColdBleed : MonoBehaviour
    {
        static readonly Vector3[] corners = new Vector3[4];
        void OnEnable() => Fit();
        void LateUpdate() => Fit();
        public void Fit()
        {
            var own = (RectTransform)transform; var parent = own.parent as RectTransform; var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null) return;
            ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(corners);
            Vector2 low = parent.InverseTransformPoint(corners[0]), high = parent.InverseTransformPoint(corners[2]), middle = (low + high) * .5f - parent.rect.center;
            if (!(high.x > low.x) || !(high.y > low.y)) return;
            if (own.anchorMin == Vector2.one * .5f && Vector2.Distance(own.sizeDelta, high - low) < .1f && Vector2.Distance(own.anchoredPosition, middle) < .1f) return;
            own.anchorMin = own.anchorMax = own.pivot = Vector2.one * .5f; own.sizeDelta = high - low; own.anchoredPosition = middle;
        }
    }
}
