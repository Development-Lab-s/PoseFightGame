using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class JumpWarningGraphic : MaskableGraphic
    {
        [SerializeField] private bool topWarning;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f) return;

            Color tint = color;
            Color fill = new Color(tint.r, tint.g, tint.b, tint.a * 0.16f);
            AddQuad(mesh, rect.xMin, rect.xMax, rect.yMin, rect.xMin, rect.xMax, rect.yMax, fill);

            const float spacing = 34f;
            const float stroke = 2.5f;
            float slant = rect.height * 0.65f;
            for (float x = rect.xMin - slant; x < rect.xMax; x += spacing)
            {
                float bottom = topWarning ? x : x + slant;
                float top = topWarning ? x + slant : x;
                AddQuad(mesh, Mathf.Clamp(bottom, rect.xMin, rect.xMax),
                    Mathf.Clamp(bottom + stroke, rect.xMin, rect.xMax), rect.yMin,
                    Mathf.Clamp(top, rect.xMin, rect.xMax),
                    Mathf.Clamp(top + stroke, rect.xMin, rect.xMax), rect.yMax, tint);
            }

            float edgeBottom = topWarning ? rect.yMin : Mathf.Max(rect.yMin, rect.yMax - stroke);
            float edgeTop = topWarning ? Mathf.Min(rect.yMax, rect.yMin + stroke) : rect.yMax;
            AddQuad(mesh, rect.xMin, rect.xMax, edgeBottom, rect.xMin, rect.xMax, edgeTop, tint);
        }

        private static void AddQuad(VertexHelper mesh, float bottomLeft, float bottomRight, float bottom,
            float topLeft, float topRight, float top, Color color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(new Vector2(bottomLeft, bottom), color, Vector2.zero);
            mesh.AddVert(new Vector2(topLeft, top), color, Vector2.zero);
            mesh.AddVert(new Vector2(topRight, top), color, Vector2.zero);
            mesh.AddVert(new Vector2(bottomRight, bottom), color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
