using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.UI
{
    [RequireComponent(typeof(Graphic))]
    public sealed class UISlant : BaseMeshEffect
    {
        private const float Slant = 0.22f;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;

            float centerY = graphic.rectTransform.rect.center.y;
            UIVertex vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.position.x += (vertex.position.y - centerY) * Slant;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
