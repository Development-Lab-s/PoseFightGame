using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 잽 큐 링 (검은 테두리 + 색). 가운데 과녁 링과 줄어드는 링 둘 다 이걸 쓴다.
    // 타이밍이 되면 가운데에 점이 찍힌다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ComicCueRing : MaskableGraphic
    {
        private const float Thickness = 10f;   // 링 두께 (픽셀)
        private const float InkWidth = 4f;     // 검은 테두리 두께
        private const float DotSize = 0.4f;    // 타이밍 점 크기 (반지름 비율)

        private bool _onBeat;

        public void SetOnBeat(bool onBeat)
        {
            if (_onBeat == onBeat) return;
            _onBeat = onBeat;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;

            CueMesh.Ring(mesh, rect.center, radius, Thickness + InkWidth * 2f, Color.black);
            CueMesh.Ring(mesh, rect.center, radius - InkWidth, Thickness, color);
            if (!_onBeat) return;

            CueMesh.Disc(mesh, rect.center, radius * DotSize + InkWidth, Color.black);
            CueMesh.Disc(mesh, rect.center, radius * DotSize, color);
        }
    }
}
