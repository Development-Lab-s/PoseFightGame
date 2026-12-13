using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.UI
{
    // 이미지 / 글자를 오른쪽으로 기울인 평행사변형으로 만든다 (덴샤어택 스타일 패널)
    // 위쪽은 오른쪽으로, 아래쪽은 왼쪽으로 밀어서 기울임
    [RequireComponent(typeof(Graphic))]
    public sealed class UISlant : BaseMeshEffect
    {
        private const float Slant = 0.22f;   // 높이 1 올라갈 때 오른쪽으로 밀리는 양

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
