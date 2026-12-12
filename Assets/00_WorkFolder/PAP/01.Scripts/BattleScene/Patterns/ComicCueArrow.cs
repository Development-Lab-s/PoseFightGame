using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 훅 · 어퍼 큐: 출발점에서 과녁까지 자라는 만화풍 화살표 (검은 테두리 + 색).
    // 타이밍이 되면 과녁이 화살표 색으로 꽉 찬다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ComicCueArrow : MaskableGraphic
    {
        private const float TargetSize = 0.06f;    // 과녁 반지름 (화면 짧은 변 비율)
        private const float BodyWidth = 0.5f;      // 화살표 몸통 두께 (과녁 반지름 비율)
        private const float HeadLength = 1.1f;     // 화살표 머리 길이
        private const float HeadWidth = 0.8f;      // 화살표 머리 반폭
        private const float InkWidth = 0.15f;      // 검은 테두리 두께
        private static readonly Color Ink = Color.black;
        private static readonly Color Track = new Color(0f, 0f, 0f, 0.35f);

        private Vector2 _start, _target;
        private float _progress;
        private bool _onBeat;
        private Color _tint;

        // start / target: 화면 비율 좌표 (0~1), progress: 0 출발 ~ 1 도착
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

            // 1. 지나갈 길
            CueMesh.Line(mesh, start, target, width * 0.3f, Track);

            // 2. 과녁: 검은 테두리 + 흰 원, 타이밍이 되면 색으로 꽉 참
            CueMesh.Disc(mesh, target, radius + ink, Ink);
            CueMesh.Disc(mesh, target, radius, _onBeat ? _tint : Color.white);
            if (!_onBeat) CueMesh.Ring(mesh, target, radius * 0.6f, ink, Ink);

            // 3. 화살표: 검은색을 크게 먼저, 그 위에 색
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
