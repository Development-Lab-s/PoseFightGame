using UnityEngine;

namespace Mori.PoseDetection
{
  // 덕 / 슬립
  // 두 주먹을 어깨 위로 1초 들고 있으면 그때 코 위치를 기준으로 잡고
  // 코가 기준보다 내려가면 덕, 옆으로 가면 슬립
  public class DodgeDetector
  {
    const float CalibrateTime = 1f;
    const float FistsUpHeight = 0.3f;   // 손목이 어깨보다 이만큼 위 (어깨너비 기준)
    const float SlipDistance = 0.14f;   // 어깨너비 * 이 값만큼 옆으로 가면 슬립
    const float DuckDistance = 0.32f;   // 코~어깨 높이 * 이 값만큼 내려가면 덕

    public bool IsCalibrated { get; private set; }

    float _fistsUpTime = -1f;
    Vector2 _nose;
    float _slip;   // 슬립 거리 (픽셀)
    float _duck;   // 덕 거리 (픽셀)
    float _width = 1f, _height = 1f;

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
      _slip = frame.ShoulderWidth * SlipDistance;
      _duck = (frame.ShoulderCenter.y - _nose.y) * DuckDistance;
      _width = frame.Width;
      _height = frame.Height;
      IsCalibrated = true;
    }

    public PoseAction Detect(PoseFrame frame)
    {
      if (!frame.IsVisible(BodyJoint.Nose)) return PoseAction.None;

      Vector2 nose = frame.Points[BodyJoint.Nose];
      if (nose.y - _nose.y >= _duck) return PoseAction.Duck;
      if (_nose.x - nose.x >= _slip) return PoseAction.LeftSlip;
      if (nose.x - _nose.x >= _slip) return PoseAction.RightSlip;
      return PoseAction.None;
    }

    // 웹캠 미리보기 기준선 (0~1). x 왼쪽 슬립, y 오른쪽 슬립, z 덕 (위에서부터)
    public Vector3 GuideLines => new Vector3((_nose.x - _slip) / _width, (_nose.x + _slip) / _width, (_nose.y + _duck) / _height);
  }
}
