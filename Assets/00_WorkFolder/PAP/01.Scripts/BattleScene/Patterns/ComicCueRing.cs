using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ComicCueRing : MaskableGraphic
    {
        private const float Thickness = 10f;
        private const float InkWidth = 4f;
        private const float DotSize = 0.4f;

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
