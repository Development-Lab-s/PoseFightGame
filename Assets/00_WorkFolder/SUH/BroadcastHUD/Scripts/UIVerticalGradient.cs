using UnityEngine;
using UnityEngine.UI;

namespace PoseFight.BroadcastHUD
{
    /// <summary>
    /// Multiplies a Graphic's vertex colours by a top→bottom gradient.
    /// Works with Sliced images (rounded corners) because the gradient is evaluated per vertex
    /// against the whole rect, so the 9-slice vertices interpolate it linearly.
    /// </summary>
    [AddComponentMenu("UI/Effects/Vertical Gradient")]
    [RequireComponent(typeof(Graphic))]
    public class UIVerticalGradient : BaseMeshEffect
    {
        [SerializeField] private Color top = Color.white;
        [SerializeField] private Color bottom = Color.black;

        public Color Top { get => top; set { top = value; Refresh(); } }
        public Color Bottom { get => bottom; set { bottom = value; Refresh(); } }

        public void Set(Color topColor, Color bottomColor)
        {
            top = topColor;
            bottom = bottomColor;
            Refresh();
        }

        private void Refresh()
        {
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            Rect rect = graphic.rectTransform.rect;
            UIVertex v = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float t = Mathf.InverseLerp(rect.yMin, rect.yMax, v.position.y);
                v.color = (Color)v.color * Color.Lerp(bottom, top, t);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
