using UnityEngine;

namespace Mori.PoseDetection
{
  // RTMPose가 찾는 몸 관절 17개의 번호 (COCO 순서). Left/Right는 플레이어 몸 기준.
  public static class BodyJoint
  {
    public const int Nose = 0;
    public const int LeftEye = 1, RightEye = 2, LeftEar = 3, RightEar = 4;
    public const int LeftShoulder = 5, RightShoulder = 6;
    public const int LeftElbow = 7, RightElbow = 8;
    public const int LeftWrist = 9, RightWrist = 10;
    public const int LeftHip = 11, RightHip = 12;
    public const int LeftKnee = 13, RightKnee = 14;
    public const int LeftAnkle = 15, RightAnkle = 16;
    public const int Count = 17;
  }

  // 웹캠 한 프레임의 인식 결과.
  // 좌표는 "거울로 보는 화면" 기준 픽셀이다: x는 오른쪽으로, y는 아래로 커진다.
  // (플레이어가 왼손을 들면 화면 왼쪽에 보인다)
  public sealed class PoseFrame
  {
    public const float MinScore = 0.3f;   // 관절 점수가 이보다 낮으면 "안 보임"

    public readonly Vector2[] Points = new Vector2[BodyJoint.Count];
    public readonly float[] Scores = new float[BodyJoint.Count];
    public readonly float[] Depth = new float[BodyJoint.Count];   // 클수록 카메라에 가까움 (단위 없음, 깊이 모델 없으면 0)
    public int Width, Height;         // 웹캠 해상도
    public long Timestamp = -1;       // 웹캠 프레임을 받은 시각 (ms)
    public bool HasPerson;            // 사람을 찾았는지

    public bool IsVisible(int joint, float minScore = MinScore) => HasPerson && Scores[joint] >= minScore;

    public float Distance(int a, int b) => Vector2.Distance(Points[a], Points[b]);

    public bool ShouldersVisible => IsVisible(BodyJoint.LeftShoulder) && IsVisible(BodyJoint.RightShoulder);
    public Vector2 ShoulderCenter => (Points[BodyJoint.LeftShoulder] + Points[BodyJoint.RightShoulder]) * 0.5f;
    public float ShoulderWidth => Distance(BodyJoint.LeftShoulder, BodyJoint.RightShoulder);

    // 몸 기준 좌표: 어깨 가운데 = (0, 0), 어깨너비 = 1, 오른쪽 +x, 위 +y.
    // 카메라에서 멀든 가깝든 같은 동작이면 같은 숫자가 나와서 판정에 쓰기 좋다.
    public Vector2 Body(int joint)
    {
      Vector2 center = ShoulderCenter;
      Vector2 p = Points[joint];
      return new Vector2(p.x - center.x, center.y - p.y) / Mathf.Max(ShoulderWidth, 1f);
    }

    // 화면 비율 좌표 (0~1, y는 위에서부터)
    public Vector2 Normalized(int joint) => new Vector2(Points[joint].x / Width, Points[joint].y / Height);
  }
}
