using System.Collections.Generic;
using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public enum BubbleStyle
    {
        Talk,
        Shout
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpeechBubbleShape : MaskableGraphic
    {
        private const int CornerSegments = 8;
        private const int Spikes = 18;
        private const float TailOverlap = 14f;

        [SerializeField] private BubbleStyle _style;
        [SerializeField] private Color _rim = new(.039f, .039f, .051f);
        [SerializeField] private float _rimWidth = 11f;
        [SerializeField] private float _radius = 52f;
        [SerializeField] private float _spike = 40f;
        [SerializeField] private float _tailWidth = 74f;
        [SerializeField] private Vector2 _tail = new(-46f, -86f);

        private readonly List<Vector2> _outline = new();

        public Vector2 Tail => _tail;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            _outline.Clear();
            if (_style == BubbleStyle.Talk) Rounded(rect);
            else Burst(rect);

            float baseY = rect.yMin + TailOverlap;
            Vector2 left = new(rect.center.x - _tailWidth * .5f, baseY);
            Vector2 right = new(rect.center.x + _tailWidth * .5f, baseY);
            Vector2 tip = new(rect.center.x + _tail.x, rect.yMin + _tail.y);

            for (int i = 0; i < _outline.Count; i++)
            {
                CueMesh.Line(mesh, _outline[i], _outline[(i + 1) % _outline.Count], _rimWidth * 2f, _rim);
                CueMesh.Disc(mesh, _outline[i], _rimWidth, _rim);
            }

            CueMesh.Line(mesh, left, tip, _rimWidth * 2f, _rim);
            CueMesh.Line(mesh, right, tip, _rimWidth * 2f, _rim);
            CueMesh.Disc(mesh, tip, _rimWidth, _rim);

            for (int i = 0; i < _outline.Count; i++)
                CueMesh.Triangle(mesh, rect.center, _outline[i], _outline[(i + 1) % _outline.Count], color);

            CueMesh.Triangle(mesh, left, right, tip, color);
        }

        private void Rounded(Rect rect)
        {
            float radius = Mathf.Min(_radius, Mathf.Min(rect.width, rect.height) * .5f);
            Corner(new Vector2(rect.xMax - radius, rect.yMax - radius), radius, 0f);
            Corner(new Vector2(rect.xMin + radius, rect.yMax - radius), radius, 90f);
            Corner(new Vector2(rect.xMin + radius, rect.yMin + radius), radius, 180f);
            Corner(new Vector2(rect.xMax - radius, rect.yMin + radius), radius, 270f);
        }

        private void Corner(Vector2 center, float radius, float from)
        {
            for (int i = 0; i <= CornerSegments; i++)
            {
                float angle = (from + 90f * i / CornerSegments) * Mathf.Deg2Rad;
                _outline.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        private void Burst(Rect rect)
        {
            for (int i = 0; i < Spikes * 2; i++)
            {
                float angle = i * Mathf.PI / Spikes;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                Vector2 edge = new(Mathf.Sign(cos) * Mathf.Sqrt(Mathf.Abs(cos)) * rect.width * .5f,
                    Mathf.Sign(sin) * Mathf.Sqrt(Mathf.Abs(sin)) * rect.height * .5f);
                float length = i % 2 == 0 ? _spike * (.55f + .45f * Mathf.Repeat(i * .309f, 1f)) : 0f;
                _outline.Add(rect.center + edge + edge.normalized * length);
            }
        }
    }
}
