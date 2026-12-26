using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>A picture cut to one of the plate shapes. It fills the shape and crops the rest.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ColdArt : MaskableGraphic
    {
        [SerializeField] Texture picture;
        [SerializeField] Rect source = new Rect(0, 0, 1, 1);
        [SerializeField] ColdShape.Kind kind = ColdShape.Kind.Box;
        [SerializeField, Min(0)] float inset;
        [SerializeField, Tooltip("Shows the whole picture instead of filling the shape.")] bool whole;
        [SerializeField, Range(0, 1), Tooltip("Which part to keep when the picture is too tall: 1 is the top.")] float keep = .7f;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;
        public Texture Picture => picture;

        public void Set(Texture value) { picture = value; source = new Rect(0, 0, 1, 1); Changed(); }
        public void Set(Sprite value)
        {
            picture = value != null ? value.texture : null;
            Vector4 uv = value != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(value) : new Vector4(0, 0, 1, 1);
            source = Rect.MinMaxRect(uv.x, uv.y, uv.z, uv.w); Changed();
        }
        public void Shape(ColdShape.Kind value, float amount, bool showWhole = false) { kind = value; inset = amount; whole = showWhole; Changed(); }
        void Changed() { SetVerticesDirty(); SetMaterialDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (picture == null || r.width <= 0 || r.height <= 0) return;
            float own = picture.width * source.width / Mathf.Max(1, picture.height * source.height), wanted = r.width / r.height;
            var uv = source;
            if (whole)
            {
                var size = own > wanted ? new Vector2(r.width, r.width / own) : new Vector2(r.height * own, r.height);
                r = new Rect(r.center - size * .5f, size);
            }
            else if (own > wanted) { float w = source.width * wanted / own; uv = new Rect(source.x + (source.width - w) * .5f, source.y, w, source.height); }
            else { float h = source.height * own / wanted; uv = new Rect(source.x, source.y + (source.height - h) * keep, source.width, h); }
            var points = ColdShape.Outline(kind, inset, r);
            foreach (var point in points)
                mesh.AddVert(point, color, new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, (point.x - r.xMin) / r.width), Mathf.Lerp(uv.yMin, uv.yMax, (point.y - r.yMin) / r.height)));
            for (int i = 1; i < points.Length - 1; i++) mesh.AddTriangle(0, i, i + 1);
        }
    }
}
