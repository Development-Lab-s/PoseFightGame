using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Base for the procedural comic effects: one Play() starts a timed burst that redraws its mesh each frame.
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class ComicFxGraphic : MaskableGraphic
    {
        private const int MaxRing = 64;
        private static readonly Vector2[] Ring = new Vector2[MaxRing];

        private float _startTime;
        private bool _playing;

        protected Vector2 Focus { get; private set; }
        protected float Strength { get; private set; }
        protected int Seed { get; private set; }
        protected float Elapsed => Time.unscaledTime - _startTime;
        protected abstract float Duration { get; }

        public void Play(Vector2 screenPoint, float strength)
        {
            if (!isActiveAndEnabled) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, null, out Vector2 local);
            Focus = local;
            Strength = Mathf.Clamp01(strength);
            Seed = Random.Range(1, int.MaxValue);
            _startTime = Time.unscaledTime;
            _playing = true;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!_playing) return;

            _playing = Elapsed < Duration;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            _playing = false;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_playing) return;

            Rect rect = GetPixelAdjustedRect();
            float size = Mathf.Min(rect.width, rect.height);
            if (size <= 0f) return;

            Draw(mesh, rect, size, Mathf.Clamp01(Elapsed / Duration));
        }

        protected abstract void Draw(VertexHelper mesh, Rect rect, float size, float t);

        // ---------- shared drawing helpers ----------

        protected static Color32 Fade(Color32 c, float alpha)
        {
            c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(alpha));
            return c;
        }

        protected static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        // Overshoots past 1 then settles, for the comic "pop".
        protected static float BackOut(float t)
        {
            const float s = 2.2f;
            t -= 1f;
            return 1f + t * t * ((s + 1f) * t + s);
        }

        // Filled polygon as a triangle fan; centre and rim colours allow soft glows.
        protected static void AddFan(VertexHelper mesh, Vector2 center, int count, Color32 centerColor, Color32 rimColor)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, centerColor, Vector2.zero);
            for (int i = 0; i < count; i++)
                mesh.AddVert(Ring[i], rimColor, Vector2.zero);
            for (int i = 0; i < count; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % count);
        }

        protected static void AddCircle(VertexHelper mesh, Vector2 center, float radius, Color32 centerColor, Color32 rimColor)
        {
            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Ring[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            AddFan(mesh, center, segments, centerColor, rimColor);
        }

        // Star with alternating outer/inner radii. Inner radius as a fraction of outer.
        protected static void AddStar(VertexHelper mesh, Vector2 center, int points, float radius, float innerRatio,
            float rotation, Color32 centerColor, Color32 rimColor)
        {
            int count = Mathf.Min(points * 2, MaxRing);
            for (int i = 0; i < count; i++)
            {
                float a = rotation + i * Mathf.PI / points;
                float r = (i & 1) == 0 ? radius : radius * innerRatio;
                Ring[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            AddFan(mesh, center, count, centerColor, rimColor);
        }

        // Jagged burst: spikes with random lengths from a seeded generator, scaled by `scale`.
        protected static void AddJagged(VertexHelper mesh, Vector2 center, int spikes, float radius, float scale,
            float rotation, int seed, Color32 centerColor, Color32 rimColor)
        {
            var rng = new System.Random(seed);
            int count = Mathf.Min(spikes * 2, MaxRing);
            for (int i = 0; i < count; i++)
            {
                float jitter = (float)rng.NextDouble();
                float a = rotation + (i + (jitter - .5f) * .35f) * Mathf.PI / spikes;
                float r = (i & 1) == 0 ? radius * Mathf.Lerp(.78f, 1.08f, jitter) : radius * Mathf.Lerp(.52f, .64f, jitter);
                Ring[i] = center + new Vector2(Mathf.Cos(a) * 1.18f, Mathf.Sin(a)) * (r * scale);
            }
            AddFan(mesh, center, count, centerColor, rimColor);
        }

        protected static void AddTriangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }
    }
}
