using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PunchTimingRing : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            const int segments = 96;
            const float thickness = 4f;
            mesh.Clear();

            

            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            float innerRadius = Mathf.Max(0f, radius - thickness);
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + direction * radius, color, Vector2.zero);
                mesh.AddVert(rect.center + direction * innerRadius, color, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int vertex = i * 2;
                mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
                mesh.AddTriangle(vertex + 2, vertex + 1, vertex + 3);
            }
        }
    }
}
