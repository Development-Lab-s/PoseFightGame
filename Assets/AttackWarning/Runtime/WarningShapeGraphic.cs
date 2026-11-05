using UnityEngine;
using UnityEngine.UI;

namespace PoseFightGame.Feedbacks
{
    /// <summary>Resolution-independent warning shapes; no textures or font glyphs required for the icon.</summary>
    [AddComponentMenu("Pose Fight/Warning Shape")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WarningShapeGraphic : MaskableGraphic
    {
        public enum Shape { Plate, TriangleOutline, Chevron, TagPlate }
        [SerializeField] private Shape shape;
        [SerializeField, Min(1f)] private float thickness = 5f;

        public void Configure(Shape value, float lineWidth = 5f)
        {
            shape = value;
            thickness = lineWidth;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (shape == Shape.Plate)
            {
                float cut = Mathf.Min(20f, r.width * 0.08f);
                Polygon(vh, new[] {
                    new Vector2(r.xMin + cut, r.yMin), new Vector2(r.xMax, r.yMin),
                    new Vector2(r.xMax - cut, r.yMax), new Vector2(r.xMin, r.yMax) });
            }
            else if (shape == Shape.TagPlate)
            {
                Polygon(vh, new[] {
                    new Vector2(r.xMin + 24, r.yMin), new Vector2(r.xMax - 12, r.yMin),
                    new Vector2(r.xMax, r.yMin + 12), new Vector2(r.xMax, r.yMax),
                    new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin + 24) });
            }
            else if (shape == Shape.TriangleOutline)
            {
                Vector2 a = new Vector2(r.center.x, r.yMax);
                Vector2 b = new Vector2(r.xMax, r.yMin);
                Vector2 c = new Vector2(r.xMin, r.yMin);
                // Inset each edge by a consistent fraction, preserving a clean triangular opening.
                float inset = Mathf.Clamp(thickness / Mathf.Min(r.width, r.height) * 3f, 0.02f, 0.45f);
                Vector2 center = new Vector2(r.center.x, r.yMin + r.height / 3f);
                Vector2 ia = Vector2.Lerp(a, center, inset);
                Vector2 ib = Vector2.Lerp(b, center, inset);
                Vector2 ic = Vector2.Lerp(c, center, inset);
                Polygon(vh, new[] { a, b, ib, ia });
                Polygon(vh, new[] { b, c, ic, ib });
                Polygon(vh, new[] { c, a, ia, ic });
            }
            else
            {
                float mid = r.center.y;
                Polygon(vh, new[] {
                    new Vector2(r.xMin, r.yMax), new Vector2(r.xMin + thickness, r.yMax),
                    new Vector2(r.xMax, mid), new Vector2(r.xMax - thickness, mid) });
                Polygon(vh, new[] {
                    new Vector2(r.xMax - thickness, mid), new Vector2(r.xMax, mid),
                    new Vector2(r.xMin + thickness, r.yMin), new Vector2(r.xMin, r.yMin) });
            }
        }

        private void Polygon(VertexHelper vh, Vector2[] points)
        {
            int start = vh.currentVertCount;
            foreach (Vector2 p in points) vh.AddVert(p, color, Vector2.zero);
            for (int i = 1; i < points.Length - 1; i++) vh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}
