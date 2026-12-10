using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Dodge whoosh: long parallel streaks rushing across the whole screen along local -X (the punch zipping past).
    // Slip left / right / duck are separate objects flipped or rotated in the scene, so one shape covers all three.
    public sealed class ComicWhooshLines : ComicFxGraphic
    {
        private const float Life = .45f;
        private const int Lines = 30;
        private const float Passes = 1.6f;   // how many times a streak crosses the screen during the burst

        protected override float Duration => Life;

        protected override void Draw(VertexHelper mesh, Rect rect, float size, float t)
        {
            var rng = new System.Random(Seed);
            // A square as big as the longest side, so the streaks still fill the screen when the object is rotated 90°.
            float extent = Mathf.Max(rect.width, rect.height);
            float alpha = Mathf.InverseLerp(0f, .08f, t) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1f, t)));
            Color32 ink = Fade(color, alpha);
            Color32 accent = Fade(Accent, alpha);

            for (int i = 0; i < Lines; i++)
            {
                float y = Focus.y + ((float)rng.NextDouble() - .5f) * extent;
                float length = extent * Mathf.Lerp(.18f, .5f, (float)rng.NextDouble());
                float r = (float)rng.NextDouble();
                float thickness = size * Mathf.Lerp(.003f, .022f, r * r);
                float travel = Mathf.Repeat((float)rng.NextDouble() + t * Passes, 1f);
                float head = Focus.x + extent * .5f + length - travel * (extent + length * 2f);   // moves toward -X
                Vector2 headTop = new Vector2(head, y + thickness);
                Vector2 headBottom = new Vector2(head, y - thickness);
                Vector2 tail = new Vector2(head + length, y);
                AddTriangle(mesh, tail, headTop, headBottom, rng.NextDouble() < .35 ? accent : ink);
            }
        }
    }
}
