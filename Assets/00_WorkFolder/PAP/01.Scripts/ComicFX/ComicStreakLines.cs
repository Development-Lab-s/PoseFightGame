using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Horizontal motion streaks sweeping across the whole screen for a heavy blow.
    // Graphic.color tints the dark streaks, Accent the light ones.
    public sealed class ComicStreakLines : ComicFxGraphic
    {
        public Color Accent { get; set; } = Color.white;
        // +1 sweeps right, -1 sweeps left.
        public float Direction { get; set; } = 1f;

        private const float Life = .3f;
        private const int MinLines = 14;
        private const int MaxLines = 30;
        private const float AccentShare = .5f;

        protected override float Duration => Life;

        protected override void Draw(VertexHelper mesh, Rect rect, float size, float t)
        {
            var rng = new System.Random(Seed);
            int lines = Mathf.RoundToInt(Mathf.Lerp(MinLines, MaxLines, Strength));
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.4f, 1f, t));
            Color32 ink = Fade(color, alpha * .85f);
            Color32 light = Fade(Accent, alpha * .8f);
            float sweep = EaseOut(t);

            for (int i = 0; i < lines; i++)
            {
                float y = Mathf.Lerp(rect.yMin, rect.yMax, (float)rng.NextDouble());
                float length = rect.width * Mathf.Lerp(.25f, .8f, (float)rng.NextDouble());
                float thickness = size * Mathf.Lerp(.0015f, .007f, (float)rng.NextDouble());
                float start = Mathf.Lerp(-.6f, .6f, (float)rng.NextDouble());
                float speed = Mathf.Lerp(.6f, 1.4f, (float)rng.NextDouble());
                // Each streak slides across while it fades.
                float x = rect.center.x + (start + sweep * speed * 1.2f) * rect.width * .5f * Direction;
                Color32 c = rng.NextDouble() < AccentShare ? light : ink;
                Vector2 head = new Vector2(x, y);
                Vector2 tail = new Vector2(x - length * Direction, y);
                Vector2 up = new Vector2(0f, thickness);
                AddTriangle(mesh, head, tail + up, tail - up, c);
            }
        }
    }
}
