using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Base for the procedural comic lines. Drawing lines has no MMF feedback, so this only renders:
    // an MMF_SetActive turning the object on starts one timed burst around the screen centre (where the enemy is).
    // Graphic.color tints the lines; a share of them use a light accent of that colour.
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class ComicFxGraphic : MaskableGraphic
    {
        protected const float Strength = .7f;   // 0 = sparse, thin lines, 1 = dense, heavy lines

        private float _startTime;
        private bool _playing;

        protected Vector2 Focus { get; private set; }
        protected int Seed { get; private set; }
        protected Color Accent => Color.Lerp(color, Color.white, .88f);
        protected float Elapsed => Time.unscaledTime - _startTime;
        protected abstract float Duration { get; }

        protected override void OnEnable()
        {
            base.OnEnable();
            Focus = rectTransform.rect.center;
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
