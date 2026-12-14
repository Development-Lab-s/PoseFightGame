using UnityEngine;
using UnityEngine.UI;

namespace Mori.PoseDetection
{
  public class PoseSkeletonDrawer : MaskableGraphic
  {
    [SerializeField] private PoseDetectionRunner _runner;

    const float LineWidth = 8f;
    const float MinScore = 0.15f;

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
