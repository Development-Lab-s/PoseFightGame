using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PunchTimingRing : MaskableGraphic
    {
        private bool _aligned;

        internal void SetAligned(bool aligned)
        {
            if (_aligned == aligned) return;
            _aligned = aligned;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            TimingCueMesh.AddRing(mesh, rect.center, radius, 4f, color, 96);
            if (_aligned) TimingCueMesh.AddDisc(mesh, rect.center, radius * 0.38f, color, 48);
        }
    }
}
