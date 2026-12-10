using UnityEngine;

namespace Mori.PoseDetection
{
  // 피하기 (덕 / 슬립) 판정.
  // 1. 캘리브레이션: 두 주먹을 어깨 위로 1초 들고 있으면, 그때의 코 위치를 "기준"으로 저장
  // 2. 판정: 코가 기준에서 아래로 내려가면 덕, 옆으로 가면 슬립
  // 좌표는 거울 화면 픽셀 (화면 왼쪽 = 플레이어 왼쪽, y는 아래로 +).
  public sealed class DodgeDetector
  {
    private const float CalibrationSeconds = 1f;   // 주먹을 이만큼 들고 있으면 캘리브레이션 완료
    private const float FistsUpHeight = 0.3f;      // 손목이 어깨보다 이만큼(어깨너비 비율) 위에 있어야 "주먹 듦"
    private const float SlipDistance = 0.14f;      // 코가 옆으로 어깨너비의 이 비율만큼 가면 슬립
    private const float DuckDistance = 0.32f;      // 코가 아래로 (코~어깨 높이)의 이 비율만큼 내려가면 덕

    public bool IsCalibrated { get; private set; }

    private float _fistsUpSince = -1f;
    private Vector2 _baseNose;
    private float _baseShoulderWidth;
    private float _baseHeadHeight;      // 코 ~ 어깨 높이
    private Vector2 _frameSize = Vector2.one;

    public void Calibrate(PoseFrame frame, float time)
    {
      bool fistsUp = frame.IsVisible(BodyJoint.Nose) &&
                     frame.IsVisible(BodyJoint.LeftWrist) && frame.IsVisible(BodyJoint.RightWrist) &&
                     frame.Body(BodyJoint.LeftWrist).y > FistsUpHeight &&
                     frame.Body(BodyJoint.RightWrist).y > FistsUpHeight;
      if (!fistsUp)
      {
        _fistsUpSince = -1f;
        return;
      }

      if (_fistsUpSince < 0f) _fistsUpSince = time;
      if (time - _fistsUpSince < CalibrationSeconds) return;

      _baseNose = frame.Points[BodyJoint.Nose];
      _baseShoulderWidth = frame.ShoulderWidth;
      _baseHeadHeight = frame.ShoulderCenter.y - _baseNose.y;
      _frameSize = new Vector2(frame.Width, frame.Height);
      IsCalibrated = true;
    }

    public PoseAction Detect(PoseFrame frame)
    {
      if (!frame.IsVisible(BodyJoint.Nose)) return PoseAction.None;

      Vector2 nose = frame.Points[BodyJoint.Nose];
      if (nose.y - _baseNose.y >= _baseHeadHeight * DuckDistance) return PoseAction.Duck;
      if (_baseNose.x - nose.x >= _baseShoulderWidth * SlipDistance) return PoseAction.LeftSlip;
      if (nose.x - _baseNose.x >= _baseShoulderWidth * SlipDistance) return PoseAction.RightSlip;
      return PoseAction.None;
    }

    // 웹캠 미리보기에 그릴 기준선 (화면 비율 0~1): x = 왼쪽 슬립 선, y = 오른쪽 슬립 선, z = 덕 선 (위에서부터)
    public Vector3 GuideLines => new Vector3(
      (_baseNose.x - _baseShoulderWidth * SlipDistance) / _frameSize.x,
      (_baseNose.x + _baseShoulderWidth * SlipDistance) / _frameSize.x,
      (_baseNose.y + _baseHeadHeight * DuckDistance) / _frameSize.y);
  }
}
