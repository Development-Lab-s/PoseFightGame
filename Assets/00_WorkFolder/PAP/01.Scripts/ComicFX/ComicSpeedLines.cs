using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Manga focus lines: thin wedges rushing in from the screen edge toward the impact point.
    // Ink for a strike and blood red for a hit are two objects with different Graphic.color.
    // The layout stays the same for the whole burst so the MMF spin / grow on the RectTransform reads as rotation.
    public sealed class ComicSpeedLines : ComicFxGraphic
    {
        private const float Life = .4f;
        private const float AccentShare = .35f;
        private const int MinLines = 34;
        private const int MaxLines = 58;
        private const float WideStretch = 1.55f;

        protected override float Duration => Life;

        protected override void Draw(VertexHelper mesh, Rect rect, float size, float t)
        {
            var rng = new System.Random(Seed);
            int lines = Mathf.RoundToInt(Mathf.Lerp(MinLines, MaxLines, Strength));
            float clear = size * Mathf.Lerp(.30f, .19f, Strength) * (1f + t * .55f);
            float reach = Mathf.Sqrt(rect.width * rect.width + rect.height * rect.height);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, 1f, t));
            Color32 ink = Fade(color, alpha);
            Color32 accent = Fade(Accent, alpha);

            for (int i = 0; i < lines; i++)
            {
                float angle = (i + (float)rng.NextDouble() * .8f) * Mathf.PI * 2f / lines;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 stretched = new Vector2(dir.x * WideStretch, dir.y);
                float inner = clear * Mathf.Lerp(1f, 1.9f, (float)(rng.NextDouble() * rng.NextDouble()));
                // Mostly thin lines with the odd heavy wedge, like inked manga focus lines.
                float r = (float)rng.NextDouble();
                float width = size * Mathf.Lerp(.004f, .042f, r * r * r) * Mathf.Lerp(.85f, 1.3f, Strength);
                Vector2 tip = Focus + stretched * inner;
                Vector2 baseCenter = Focus + dir * reach;
                Vector2 side = new Vector2(-dir.y, dir.x) * width;
                AddTriangle(mesh, tip, baseCenter + side, baseCenter - side, rng.NextDouble() < AccentShare ? accent : ink);
            }
        }
    }
}
