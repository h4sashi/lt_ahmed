using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Holds a strip that runs edge to edge level with this place on the page, at the page's size.</summary>
    [ExecuteAlways]
    public sealed class ColdBand : MonoBehaviour
    {
        public RectTransform follow;
        void LateUpdate() => Fit();
        public void Fit()
        {
            if (follow == null || follow.parent == null) return;
            var own = (RectTransform)transform; var parent = (RectTransform)follow.parent;
            Vector3 top = parent.InverseTransformPoint(own.TransformPoint(new Vector3(own.rect.center.x, own.rect.yMax))), bottom = parent.InverseTransformPoint(own.TransformPoint(new Vector3(own.rect.center.x, own.rect.yMin)));
            float tall = top.y - bottom.y, scale = own.rect.height > 0 ? tall / own.rect.height : 1; if (scale <= 0) return;
            var middle = new Vector2((top.x + bottom.x) * .5f - parent.rect.center.x, (top.y + bottom.y) * .5f - parent.rect.center.y);
            var size = new Vector2((parent.rect.width + Mathf.Abs(middle.x) * 2 + 800) / scale, own.rect.height);
            if (follow.anchorMin == Vector2.one * .5f && Vector2.Distance(follow.anchoredPosition, middle) < .1f && Vector2.Distance(follow.sizeDelta, size) < .1f && Mathf.Abs(follow.localScale.x - scale) < .001f) return;
            follow.anchorMin = follow.anchorMax = follow.pivot = Vector2.one * .5f; follow.anchoredPosition = middle; follow.sizeDelta = size; follow.localScale = new Vector3(scale, scale, 1);
        }
    }
}
