using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Comic "pow" balloon without a word: a jagged star with an ink outline that pops out from the rect centre and fades.
    // Graphic.color fills the star; the outline is always ink black.
    public sealed class ComicBurstStar : ComicFxGraphic
    {
        private const float Life = .4f;
        private const int Spikes = 14;
        private const float InnerRatio = .55f;     // inner corner radius / spike radius
        private const float OutlineScale = 1.12f;
        private static readonly Color32 Ink = new Color32(15, 15, 20, 255);

        protected override float Duration => Life;

        protected override void Draw(VertexHelper mesh, Rect rect, float size, float t)
        {
            var rng = new System.Random(Seed);
            float radius = size * .5f * Mathf.Lerp(.25f, 1f, EaseOut(Mathf.Clamp01(t / .45f)));
            float alpha = 1f - Mathf.InverseLerp(.6f, 1f, t);
            float[] jitter = new float[Spikes * 2];
            for (int i = 0; i < jitter.Length; i++) jitter[i] = Mathf.Lerp(.82f, 1.12f, (float)rng.NextDouble());

            DrawStar(mesh, radius * OutlineScale, jitter, Fade(Ink, alpha));
            DrawStar(mesh, radius, jitter, Fade(color, alpha));
        }

        private void DrawStar(VertexHelper mesh, float radius, float[] jitter, Color32 color)
        {
            int corners = Spikes * 2;
            Vector2 Corner(int i)
            {
                float angle = i * Mathf.PI * 2f / corners;
                float r = radius * (i % 2 == 0 ? 1f : InnerRatio) * jitter[i % corners];
                return Focus + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            }
            for (int i = 0; i < corners; i++)
                AddTriangle(mesh, Focus, Corner(i), Corner(i + 1), color);
        }
    }
}
