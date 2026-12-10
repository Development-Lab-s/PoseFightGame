using UnityEngine;
using UnityEngine.UI;

namespace Mori.PoseDetection
{
  // 웹캠 미리보기 위에 관절 선(뼈대)을 그린다. 미리보기 RawImage와 같은 크기로 겹쳐 둔다.
  // UI 오브젝트를 만들지 않고 선 모양 메쉬를 직접 그리는 Graphic이다.
  public class PoseSkeletonDrawer : MaskableGraphic
  {
    [SerializeField] private PoseDetectionRunner _runner;

    private const float LineWidth = 4f;

    // 이어서 그릴 관절 쌍
    private static readonly int[] Bones =
    {
      BodyJoint.LeftShoulder, BodyJoint.RightShoulder,
      BodyJoint.LeftShoulder, BodyJoint.LeftElbow,   BodyJoint.LeftElbow, BodyJoint.LeftWrist,
      BodyJoint.RightShoulder, BodyJoint.RightElbow, BodyJoint.RightElbow, BodyJoint.RightWrist,
      BodyJoint.LeftShoulder, BodyJoint.LeftHip,     BodyJoint.RightShoulder, BodyJoint.RightHip,
      BodyJoint.LeftHip, BodyJoint.RightHip,
      BodyJoint.LeftHip, BodyJoint.LeftKnee,         BodyJoint.LeftKnee, BodyJoint.LeftAnkle,
      BodyJoint.RightHip, BodyJoint.RightKnee,       BodyJoint.RightKnee, BodyJoint.RightAnkle,
    };

    private long _drawnTimestamp = -1;

    private void Update()
    {
      if (_runner == null || _runner.LatestTimestamp == _drawnTimestamp) return;
      _drawnTimestamp = _runner.LatestTimestamp;
      SetVerticesDirty();   // 새 결과가 오면 다시 그리기
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
      vh.Clear();
      if (_runner == null || !Application.isPlaying) return;
      PoseFrame frame = _runner.Latest;
      if (!frame.HasPerson) return;

      for (int i = 0; i < Bones.Length; i += 2)
      {
        int a = Bones[i], b = Bones[i + 1];
        if (frame.IsVisible(a) && frame.IsVisible(b))
          AddLine(vh, ToLocal(frame, a), ToLocal(frame, b));
      }
    }

    // 관절 → 이 UI 안의 위치 (UI는 아래가 0이라 y를 뒤집음)
    private Vector2 ToLocal(PoseFrame frame, int joint)
    {
      Rect area = rectTransform.rect;
      Vector2 n = frame.Normalized(joint);
      return new Vector2(area.xMin + n.x * area.width, area.yMax - n.y * area.height);
    }

    // 두 점 사이에 두께 있는 사각형 하나
    private void AddLine(VertexHelper vh, Vector2 from, Vector2 to)
    {
      Vector2 side = Vector2.Perpendicular((to - from).normalized) * (LineWidth * 0.5f);
      int start = vh.currentVertCount;
      vh.AddVert(from - side, color, Vector2.zero);
      vh.AddVert(from + side, color, Vector2.zero);
      vh.AddVert(to + side, color, Vector2.zero);
      vh.AddVert(to - side, color, Vector2.zero);
      vh.AddTriangle(start, start + 1, start + 2);
      vh.AddTriangle(start + 2, start + 3, start);
    }
  }
}
