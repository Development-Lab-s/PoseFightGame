using UnityEngine;
using UnityEngine.UI;

namespace Mori.PoseDetection
{
  // 웹캠 미리보기 위에 뼈대 선 그리기 (미리보기랑 같은 크기로 겹쳐 둠)
  public class PoseSkeletonDrawer : MaskableGraphic
  {
    [SerializeField] private PoseDetectionRunner _runner;

    const float LineWidth = 8f;     // 미리보기가 작아서 4면 게임 화면에서 1~2픽셀밖에 안 됨
    const float MinScore = 0.15f;   // 펀치 판정이랑 같은 값. 0.3이면 팔 움직일 때 선이 자꾸 사라짐

    // 두 개씩 짝지어서 선으로 이음
    static readonly int[] Bones =
    {
      BodyJoint.LeftShoulder, BodyJoint.RightShoulder,
      BodyJoint.LeftShoulder, BodyJoint.LeftElbow, BodyJoint.LeftElbow, BodyJoint.LeftWrist,
      BodyJoint.RightShoulder, BodyJoint.RightElbow, BodyJoint.RightElbow, BodyJoint.RightWrist,
      BodyJoint.LeftShoulder, BodyJoint.LeftHip, BodyJoint.RightShoulder, BodyJoint.RightHip,
      BodyJoint.LeftHip, BodyJoint.RightHip,
      BodyJoint.LeftHip, BodyJoint.LeftKnee, BodyJoint.LeftKnee, BodyJoint.LeftAnkle,
      BodyJoint.RightHip, BodyJoint.RightKnee, BodyJoint.RightKnee, BodyJoint.RightAnkle,
    };

    long _drawn = -1;

    void Update()
    {
      if (_runner.Latest.Timestamp == _drawn) return;
      _drawn = _runner.Latest.Timestamp;
      SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
      vh.Clear();
      PoseFrame frame = _runner.Latest;
      if (!frame.HasPerson) return;

      for (int i = 0; i < Bones.Length; i += 2)
      {
        int a = Bones[i], b = Bones[i + 1];
        if (frame.IsVisible(a, MinScore) && frame.IsVisible(b, MinScore))
          AddLine(vh, ToLocal(frame, a), ToLocal(frame, b));
      }
    }

    // 웹캠 픽셀 -> 이 UI 안 위치 (UI는 아래가 0)
    Vector2 ToLocal(PoseFrame frame, int joint)
    {
      Rect r = rectTransform.rect;
      Vector2 p = frame.Points[joint];
      return new Vector2(r.xMin + p.x / frame.Width * r.width, r.yMax - p.y / frame.Height * r.height);
    }

    void AddLine(VertexHelper vh, Vector2 from, Vector2 to)
    {
      Vector2 side = Vector2.Perpendicular((to - from).normalized) * (LineWidth / 2f);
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
