using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.BroadcastHUD.Scripts
{
    public sealed class UIVerticalGradient : BaseMeshEffect
    {
        [SerializeField] private Color top = Color.white;
        [SerializeField] private Color bottom = Color.black;

        public void Set(Color topColor, Color bottomColor)
        {
            top = topColor;
            bottom = bottomColor;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper helper)
        {
            if (!IsActive()) return;
            Rect rect = graphic.rectTransform.rect;
            UIVertex vertex = default;
            for (int i = 0; i < helper.currentVertCount; i++)
            {
                helper.PopulateUIVertex(ref vertex, i);
                float height = Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y);
                vertex.color = (Color)vertex.color * Color.Lerp(bottom, top, height);
                helper.SetUIVertex(vertex, i);
            }
        }
    }
}
