using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PoseTimingArrow : UnityEngine.UI.MaskableGraphic
    {
        private const float TargetRadiusRatio = 0.060f;
        private static readonly Color WaitingRingColor = new Color(1f, 1f, 1f, 0.56f);

        private Vector2 _start;
        private Vector2 _target;
        private float _progress;
        private bool _aligned;
        private Color _tint;

        internal void Show(Vector2 start, Vector2 target, float progress, bool aligned, Color tint)
        {
            _start = start;
            _target = target;
            _progress = progress;
            _aligned = aligned;
            _tint = tint;
            enabled = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f || _start == _target) return;

            Vector2 start = Rect.NormalizedToPoint(rect, _start);
            Vector2 target = Rect.NormalizedToPoint(rect, _target);
            Vector2 forward = (target - start).normalized;
            Vector2 side = new(-forward.y, forward.x);
            float radius = Mathf.Min(rect.width, rect.height) * TargetRadiusRatio;
            float stemWidth = radius * 0.30f;
            float ringThickness = radius * (_aligned ? 0.23f : 0.08f);
            Vector2 rim = target - forward * (radius * 0.94f);
            Vector2 tip = Vector2.Lerp(start, target, _progress);

            Color guideTint = new(_tint.r, _tint.g, _tint.b, 0.28f);
            AddLine(mesh, start, rim, side * (stemWidth * 0.18f), guideTint);
            Vector2 stemEnd = _aligned ? rim : tip - forward * radius * 1.3f;
            if (Vector2.Dot(stemEnd - start, forward) > 0f)
            {
                AddLine(mesh, start, stemEnd, side * (stemWidth * 0.5f), _tint);
                TimingCueMesh.AddDisc(mesh, start, stemWidth * 0.5f, _tint, 16);
            }
            if (!_aligned)
            {
                int head = mesh.currentVertCount;
                mesh.AddVert(tip, _tint, Vector2.zero);
                mesh.AddVert(stemEnd - side * radius * 0.45f, _tint, Vector2.zero);
                mesh.AddVert(stemEnd + side * radius * 0.45f, _tint, Vector2.zero);
                mesh.AddTriangle(head, head + 1, head + 2);
            }

            TimingCueMesh.AddRing(mesh, target, radius, ringThickness, _aligned ? _tint : WaitingRingColor, 48);
            if (_aligned) TimingCueMesh.AddDisc(mesh, target, radius * 0.38f, _tint, 32);
        }

        private static void AddLine(UnityEngine.UI.VertexHelper mesh, Vector2 from, Vector2 to, Vector2 edge, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(from + edge, tint, Vector2.zero);
            mesh.AddVert(to + edge, tint, Vector2.zero);
            mesh.AddVert(to - edge, tint, Vector2.zero);
            mesh.AddVert(from - edge, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
