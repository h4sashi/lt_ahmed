using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Fills its rect with the picture and crops the rest, on any screen shape.</summary>
    [ExecuteAlways, RequireComponent(typeof(RawImage))]
    public sealed class ColdCover : MonoBehaviour
    {
        RawImage image;
        void OnEnable() { image = GetComponent<RawImage>(); Fit(); }
        void OnRectTransformDimensionsChange() { if (image != null) Fit(); }
        public void Fit()
        {
            var texture = image.texture; Rect r = image.rectTransform.rect;
            if (texture == null || r.width <= 0 || r.height <= 0) return;
            float own = texture.width / (float)texture.height, wanted = r.width / r.height;
            float w = Mathf.Min(1, wanted / own), h = Mathf.Min(1, own / wanted);
            image.uvRect = new Rect((1 - w) * .5f, (1 - h) * .5f, w, h);
        }
    }
}
