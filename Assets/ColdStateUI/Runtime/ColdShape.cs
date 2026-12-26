using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>The game's two plate shapes, plus a circle and a ring, drawn without sprites so they stay sharp at any size.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ColdShape : MaskableGraphic
    {
        public enum Kind { Box, Slant, CutCorner, Circle, Ring }
        [SerializeField] Kind kind = Kind.Slant;
        [SerializeField, Min(0)] float inset = 24;
        [SerializeField, Range(0, 1), Tooltip("Rings only: how much of the circle is drawn, clockwise from the top.")] float amount = 1;

        public void Set(Kind value, float size) { kind = value; inset = size; SetVerticesDirty(); }
        public float Amount { get => amount; set { value = Mathf.Clamp01(value); if (!Mathf.Approximately(value, amount)) { amount = value; SetVerticesDirty(); } } }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect(); Color paint = Blend(color);
            if (kind == Kind.Ring) { Ring(mesh, r, paint); return; }
            var points = Outline(kind, inset, r);
            foreach (var point in points) mesh.AddVert(point, paint, Vector2.zero);
            for (int i = 1; i < points.Length - 1; i++) mesh.AddTriangle(0, i, i + 1);
        }

        /// <summary>The design's see-through values were picked for ordinary (gamma) blending. In a linear project the
        /// same numbers make dark plates too thin and pale ones too bright, so this finds the matching amount.</summary>
        public static Color Blend(Color value)
        {
            if (value.a <= 0 || value.a >= 1 || QualitySettings.activeColorSpace != ColorSpace.Linear) return value;
            const float behind = .2f; // The menus sit on dark pictures.
            float over = value.grayscale, seen = Mathf.Lerp(behind, over, value.a);
            float from = Mathf.GammaToLinearSpace(behind), to = Mathf.GammaToLinearSpace(over);
            if (Mathf.Abs(to - from) > .004f) value.a = Mathf.Clamp01((Mathf.GammaToLinearSpace(seen) - from) / (to - from));
            return value;
        }

        internal static Vector2[] Outline(Kind kind, float inset, Rect r)
        {
            float n = Mathf.Min(inset, r.width);
            switch (kind)
            {
                case Kind.Slant: // leans right, like the Continue button
                    return new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin + n, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - n, r.yMin) };
                case Kind.CutCorner: // bottom right corner cut off, like the cards
                    n = Mathf.Min(n, r.height);
                    return new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin + n), new Vector2(r.xMax - n, r.yMin) };
                case Kind.Circle:
                    const int steps = 48;
                    var points = new Vector2[steps];
                    for (int i = 0; i < steps; i++)
                    {
                        float a = -Mathf.PI * 2 * i / steps;
                        points[i] = r.center + new Vector2(Mathf.Cos(a) * r.width, Mathf.Sin(a) * r.height) * .5f;
                    }
                    return points;
                default:
                    return new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) };
            }
        }

        void Ring(VertexHelper mesh, Rect r, Color paint)
        {
            int steps = Mathf.CeilToInt(72 * amount); if (steps < 1) return;
            float outer = Mathf.Min(r.width, r.height) * .5f, inner = Mathf.Max(0, outer - inset);
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * .5f - Mathf.PI * 2 * amount * i / steps; var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                mesh.AddVert(r.center + way * outer, paint, Vector2.zero); mesh.AddVert(r.center + way * inner, paint, Vector2.zero);
                if (i > 0) { int v = i * 2; mesh.AddTriangle(v - 2, v, v + 1); mesh.AddTriangle(v - 2, v + 1, v - 1); }
            }
        }
    }
}
