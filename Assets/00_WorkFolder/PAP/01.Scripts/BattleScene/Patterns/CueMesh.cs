using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 큐 그래픽(ComicCueArrow, ComicCueRing)이 쓰는 도형 그리기 도우미.
    // 만화 느낌의 검은 테두리는 "검은 도형을 조금 크게 먼저 그리고, 그 위에 색 도형"으로 만든다.
    public static class CueMesh
    {
        private const int CircleSegments = 48;

        // 두께 width인 직선
        public static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 side = Vector2.Perpendicular((to - from).normalized) * (width * 0.5f);
            int first = mesh.currentVertCount;
            mesh.AddVert(from + side, color, Vector2.zero);
            mesh.AddVert(to + side, color, Vector2.zero);
            mesh.AddVert(to - side, color, Vector2.zero);
            mesh.AddVert(from - side, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        public static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        // 꽉 찬 원
        public static void Disc(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i < CircleSegments; i++)
                mesh.AddVert(center + Direction(i) * radius, color, Vector2.zero);
            for (int i = 0; i < CircleSegments; i++)
                mesh.AddTriangle(first, first + 1 + (i + 1) % CircleSegments, first + 1 + i);
        }

        // 가운데가 빈 원 (바깥 반지름 radius, 두께 thickness)
        public static void Ring(VertexHelper mesh, Vector2 center, float radius, float thickness, Color color)
        {
            int first = mesh.currentVertCount;
            float inner = Mathf.Max(0f, radius - thickness);
            for (int i = 0; i < CircleSegments; i++)
            {
                mesh.AddVert(center + Direction(i) * radius, color, Vector2.zero);
                mesh.AddVert(center + Direction(i) * inner, color, Vector2.zero);
            }
            for (int i = 0; i < CircleSegments; i++)
            {
                int vertex = first + i * 2;
                int next = first + (i + 1) % CircleSegments * 2;
                mesh.AddTriangle(vertex, vertex + 1, next);
                mesh.AddTriangle(next, vertex + 1, next + 1);
            }
        }

        private static Vector2 Direction(int index)
        {
            float angle = index * (2f * Mathf.PI / CircleSegments);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
