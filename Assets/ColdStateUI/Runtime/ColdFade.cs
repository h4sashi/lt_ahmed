using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>The dark edge that keeps text readable over a bright picture. Solid at one side, clear at the other.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ColdFade : MaskableGraphic
    {
        public enum From { Left, Right, Bottom }
        [SerializeField] From from = From.Left;
        public void Set(From side) { from = side; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color solid = ColdShape.Blend(color), clear = solid; clear.a = 0;
            mesh.AddVert(new Vector2(r.xMin, r.yMin), from == From.Right ? clear : solid, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMax), from == From.Left ? solid : clear, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMax), from == From.Right ? solid : clear, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMin), from == From.Left ? clear : solid, Vector2.zero);
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
        }
    }
}
