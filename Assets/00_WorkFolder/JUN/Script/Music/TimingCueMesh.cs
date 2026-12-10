using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    internal static class TimingCueMesh
    {
        internal static void AddRing(UnityEngine.UI.VertexHelper mesh, Vector2 center, float radius,
            float thickness, Color tint, int segments)
        {
            int first = mesh.currentVertCount;
            float innerRadius = Mathf.Max(0f, radius - thickness);
            for (int i = 0; i < segments; i++)
            {
                Vector2 direction = CircleDirection(i, segments);
                mesh.AddVert(center + direction * radius, tint, Vector2.zero);
                mesh.AddVert(center + direction * innerRadius, tint, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int vertex = first + i * 2;
                int next = first + ((i + 1) % segments) * 2;
                mesh.AddTriangle(vertex, vertex + 1, next);
                mesh.AddTriangle(next, vertex + 1, next + 1);
            }
        }

        internal static void AddDisc(UnityEngine.UI.VertexHelper mesh, Vector2 center, float radius,
            Color tint, int segments)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < segments; i++)
                mesh.AddVert(center + CircleDirection(i, segments) * radius, tint, Vector2.zero);

            for (int i = 0; i < segments; i++)
                mesh.AddTriangle(first, first + 1 + (i + 1) % segments, first + 1 + i);
        }

        private static Vector2 CircleDirection(int index, int segments)
        {
            float angle = index * (2f * Mathf.PI / segments);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
