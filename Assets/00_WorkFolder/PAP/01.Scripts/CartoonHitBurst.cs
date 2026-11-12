using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CartoonHitBurst : MaskableGraphic
    {
        [SerializeField, Min(.05f)] private float duration = .39f;
        [FormerlySerializedAs("burstRadius")]
        [SerializeField, Range(.12f, .35f)] private float startRadius = .24f;
        [SerializeField] private Color32 waveColor = new Color32(210, 48, 31, 255);
        [SerializeField] private Color32 outlineColor = new Color32(31, 15, 16, 255);

        // Each pair gives the start angle and sweep of one piece of the same wave.
        private static readonly Vector2[] Arcs =
        {
            new Vector2(.02f, 1.12f), new Vector2(1.30f, .84f), new Vector2(2.33f, 1.27f),
            new Vector2(3.82f, 1.00f), new Vector2(5.03f, 1.06f)
        };

        private float hitTime;
        private float strength;
        private float side = -1f;
        private bool playing;

        public void PlayPlayerHit(int damageTaken)
        {
            if (!isActiveAndEnabled || damageTaken <= 0) return;

            strength = Mathf.InverseLerp(1, 7, damageTaken);
            side = -side;
            hitTime = Time.time;
            playing = true;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!playing) return;

            playing = Time.time - hitTime < duration;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            playing = false;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!playing) return;

            Rect rect = GetPixelAdjustedRect();
            float size = Mathf.Min(rect.width, rect.height);
            if (size <= 0f) return;

            float t = Mathf.Clamp01((Time.time - hitTime) / duration);
            float expansion = 1f - (1f - t) * (1f - t);
            float radius = size * Mathf.Lerp(startRadius, Mathf.Lerp(.57f, .68f, strength), expansion);
            float width = size * Mathf.Lerp(.017f, .023f, strength) * Mathf.Lerp(1f, .40f, t);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1f, t));
            Vector2 center = rect.center + new Vector2(rect.width * side * .026f, size * .038f);
            Color32 ink = Fade(outlineColor, alpha);
            Color32 red = Fade(waveColor, alpha);
            foreach (Vector2 arc in Arcs)
                DrawArc(mesh, center, radius, width, arc.x + side * .20f, arc.y, ink, red);
        }

        private static void DrawArc(VertexHelper mesh, Vector2 center, float radius, float width,
            float angle, float span, Color32 ink, Color32 red)
        {
            const int segments = 18;
            AddCrossSection(mesh, center, radius, width, angle, 0f, ink, red);
            for (int i = 1; i <= segments; i++)
            {
                float progress = (float)i / segments;
                int previous = mesh.currentVertCount - 6;
                AddCrossSection(mesh, center, radius, width, angle + span * progress, progress, ink, red);
                for (int band = 0; band < 6; band += 2)
                {
                    int a = previous + band;
                    mesh.AddTriangle(a, a + 1, a + 7);
                    mesh.AddTriangle(a, a + 7, a + 6);
                }
            }
        }

        private static void AddCrossSection(VertexHelper mesh, Vector2 center, float radius, float width,
            float angle, float progress, Color32 ink, Color32 red)
        {
            Vector2 direction = new Vector2(1.19f * Mathf.Cos(angle), .89f * Mathf.Sin(angle));
            float contour = radius * (1f + .034f * Mathf.Sin(angle * 5f) + .012f * Mathf.Sin(angle * 11f));
            float taper = Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * 6f);
            float halfWidth = width * taper * (.80f + .20f * Mathf.Sin(angle * 4f + .7f));
            Vector2 inner = center + direction * (contour - halfWidth);
            Vector2 innerEdge = center + direction * (contour - halfWidth * .70f);
            Vector2 outerEdge = center + direction * (contour + halfWidth * .70f);
            Vector2 outer = center + direction * (contour + halfWidth);
            // Separate the three solid bands so their opacity does not stack as the wave fades.
            mesh.AddVert(inner, ink, Vector2.zero);
            mesh.AddVert(innerEdge, ink, Vector2.zero);
            mesh.AddVert(innerEdge, red, Vector2.zero);
            mesh.AddVert(outerEdge, red, Vector2.zero);
            mesh.AddVert(outerEdge, ink, Vector2.zero);
            mesh.AddVert(outer, ink, Vector2.zero);
        }

        private static Color32 Fade(Color32 color, float alpha)
        {
            color.a = (byte)Mathf.RoundToInt(color.a * alpha);
            return color;
        }
    }
}
