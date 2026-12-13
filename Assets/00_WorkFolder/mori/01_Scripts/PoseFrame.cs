using UnityEngine;

namespace Mori.PoseDetection
{
  // RTMPose 관절 번호 (COCO 순서)
  public static class BodyJoint
  {
    public const int Nose = 0;
    public const int LeftShoulder = 5, RightShoulder = 6;
    public const int LeftElbow = 7, RightElbow = 8;
    public const int LeftWrist = 9, RightWrist = 10;
    public const int LeftHip = 11, RightHip = 12;
    public const int LeftKnee = 13, RightKnee = 14;
    public const int LeftAnkle = 15, RightAnkle = 16;
    public const int Count = 17;
  }

  // 한 프레임 인식 결과. 좌표는 거울 화면 픽셀 (y는 아래로 +)
  public class PoseFrame
  {
    public Vector2[] Points = new Vector2[BodyJoint.Count];
    public float[] Scores = new float[BodyJoint.Count];
    public int Width, Height;
    public long Timestamp = -1;   // ms
    public bool HasPerson;
    public float Scale = 1f;   // 몸 크기 기준 (픽셀). Runner가 최근에 제일 넓던 어깨너비로 채움

    public bool IsVisible(int joint, float minScore = 0.3f) => HasPerson && Scores[joint] >= minScore;

    public float Distance(int a, int b) => Vector2.Distance(Points[a], Points[b]);

    public Vector2 ShoulderCenter => (Points[BodyJoint.LeftShoulder] + Points[BodyJoint.RightShoulder]) / 2f;
    public float ShoulderWidth => Distance(BodyJoint.LeftShoulder, BodyJoint.RightShoulder);

    // 어깨 가운데가 0, 어깨너비(Scale)가 1, 위가 + 인 좌표
    // 카메라랑 멀든 가깝든 같은 동작이면 비슷한 값이 나옴
    public Vector2 Body(int joint)
    {
      Vector2 p = Points[joint] - ShoulderCenter;
      return new Vector2(p.x, -p.y) / Scale;
    }
  }
}
