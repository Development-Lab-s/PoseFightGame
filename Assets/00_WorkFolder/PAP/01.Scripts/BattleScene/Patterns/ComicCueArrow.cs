using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ComicCueArrow : MaskableGraphic
    {
        private const float TargetSize = 0.06f;
        private const float BodyWidth = 0.5f;
        private const float HeadLength = 1.1f;
        private const float HeadWidth = 0.8f;
        private const float InkWidth = 0.15f;
        private static readonly Color Ink = Color.black;
        private static readonly Color Track = new Color(0f, 0f, 0f, 0.35f);

        private Vector2 _start, _target;
        private float _progress;
        private bool _onBeat;
        private Color _tint;

        public void Show(Vector2 start, Vector2 target, float progress, bool onBeat, Color tint)
        {
            _start = start;
            _target = target;
            _progress = progress;
            _onBeat = onBeat;
            _tint = tint;
            enabled = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || _start == _target) return;

            Vector2 start = Rect.NormalizedToPoint(rect, _start);
            Vector2 target = Rect.NormalizedToPoint(rect, _target);
            Vector2 forward = (target - start).normalized;
            Vector2 side = Vector2.Perpendicular(forward);
            float radius = Mathf.Min(rect.width, rect.height) * TargetSize;
            float ink = radius * InkWidth;
            float width = radius * BodyWidth;

            CueMesh.Line(mesh, start, target, width * 0.3f, Track);

            CueMesh.Disc(mesh, target, radius + ink, Ink);
            CueMesh.Disc(mesh, target, radius, _onBeat ? _tint : Color.white);
            if (!_onBeat) CueMesh.Ring(mesh, target, radius * 0.6f, ink, Ink);

            Vector2 tip = Vector2.Lerp(start, target, _progress);
            Vector2 headBase = tip - forward * (radius * HeadLength);
            float head = radius * HeadWidth;
            bool hasBody = Vector2.Dot(headBase - start, forward) > 0f;

            if (hasBody) CueMesh.Line(mesh, start, headBase, width + ink * 2f, Ink);
            CueMesh.Triangle(mesh, tip + forward * ink * 2f,
                headBase - forward * ink - side * (head + ink * 2f),
                headBase - forward * ink + side * (head + ink * 2f), Ink);

            if (hasBody) CueMesh.Line(mesh, start, headBase, width, _tint);
            CueMesh.Triangle(mesh, tip, headBase - side * head, headBase + side * head, _tint);
        }
    }
}
