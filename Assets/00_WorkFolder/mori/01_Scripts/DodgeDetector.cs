using UnityEngine;

namespace Mori.PoseDetection
{
  // 덕 / 슬립
  // 두 주먹을 어깨 위로 1초 들고 있으면 그때 코 위치를 기준으로 잡고
  // 코가 기준보다 내려가면 덕, 옆으로 가면 슬립
  // 게임하다 보면 사람이 조금씩 움직여서 기준 위치는 천천히 따라감
  public class DodgeDetector
  {
    const float CalibrateTime = 1f;
    const float FistsUpHeight = 0.3f;   // 손목이 어깨보다 이만큼 위 (어깨너비 기준)
    const float SlipDistance = 0.14f;   // 어깨너비 * 이 값만큼 옆으로 가면 슬립
    const float DuckDistance = 0.25f;   // 코~어깨 높이 * 이 값만큼 내려가면 덕 (0.32는 다 숙여야 잡혀서 늘 0.3~0.7초 늦었음)
    const float DuckOverSlip = 0.5f;    // 덕은 내려간 거리가 옆으로 간 거리 * 이 값보다 커야 함
    const float FollowTime = 2f;        // 가만히 있을 때 기준 위치가 따라오는 시간
    const float FollowTimeDodging = 8f; // 피하는 중엔 천천히 (너무 빨리 따라오면 피하기가 풀림)

    public bool IsCalibrated { get; private set; }

    float _fistsUpTime = -1f;
    Vector2 _nose;        // 기준 코 위치 (픽셀)
    float _headHeight;    // 코~어깨 높이 (어깨너비 기준). 앞뒤로 움직여도 같은 값
    float _slip;          // 슬립 거리 (픽셀)
    float _duck;          // 덕 거리 (픽셀)
    float _width = 1f, _height = 1f;
    float _lastTime;

    public void Calibrate(PoseFrame frame, float time)
    {
      bool fistsUp = frame.IsVisible(BodyJoint.Nose) &&
                     frame.IsVisible(BodyJoint.LeftWrist) && frame.IsVisible(BodyJoint.RightWrist) &&
                     frame.Body(BodyJoint.LeftWrist).y > FistsUpHeight &&
                     frame.Body(BodyJoint.RightWrist).y > FistsUpHeight;
      if (!fistsUp)
      {
        _fistsUpTime = -1f;
        return;
      }

      if (_fistsUpTime < 0f) _fistsUpTime = time;
      if (time - _fistsUpTime < CalibrateTime) return;

      _nose = frame.Points[BodyJoint.Nose];
      _headHeight = (frame.ShoulderCenter.y - _nose.y) / frame.Scale;
      _slip = frame.Scale * SlipDistance;
      _duck = frame.Scale * _headHeight * DuckDistance;
      _width = frame.Width;
      _height = frame.Height;
      _lastTime = time;
      IsCalibrated = true;
    }

    public PoseAction Detect(PoseFrame frame, float time)
    {
      if (!frame.IsVisible(BodyJoint.Nose)) return PoseAction.None;

      // 앞뒤로 움직이면 몸 크기가 바뀌니까 거리도 지금 몸 크기로 다시 계산
      _slip = frame.Scale * SlipDistance;
      _duck = frame.Scale * _headHeight * DuckDistance;

      Vector2 nose = frame.Points[BodyJoint.Nose];
      float side = nose.x - _nose.x;   // 픽셀. - 왼쪽, + 오른쪽
      float down = nose.y - _nose.y;   // 픽셀. + 아래

      // 숙일 때도 머리가 옆으로 조금 가고, 옆으로 기울일 때도 머리가 조금 내려감
      // 내려간 거리가 옆으로 간 거리의 절반은 넘어야 덕 (깊은 슬립은 옆으로 훨씬 많이 감)
      PoseAction action = PoseAction.None;
      if (down >= _duck && down >= Mathf.Abs(side) * DuckOverSlip) action = PoseAction.Duck;
      else if (side <= -_slip) action = PoseAction.LeftSlip;
      else if (side >= _slip) action = PoseAction.RightSlip;

      float follow = action == PoseAction.None ? FollowTime : FollowTimeDodging;
      _nose = Vector2.Lerp(_nose, nose, (time - _lastTime) / follow);
      _lastTime = time;
      return action;
    }

    // 웹캠 미리보기 기준선 (0~1). x 왼쪽 슬립, y 오른쪽 슬립, z 덕 (위에서부터)
    public Vector3 GuideLines => new Vector3((_nose.x - _slip) / _width, (_nose.x + _slip) / _width, (_nose.y + _duck) / _height);
  }
}
