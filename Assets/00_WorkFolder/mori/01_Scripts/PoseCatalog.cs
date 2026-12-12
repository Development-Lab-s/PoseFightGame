using System;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 펀치/피하기/스와이프 판정 모아서 이벤트로 알려줌
  public class PoseCatalog
  {
    public event Action<PoseAction> PoseRecognized;
    public event Action<int> MenuSwiped;   // -1 왼쪽, 1 오른쪽

    public PoseAction HeldPoses { get; private set; }   // 지금 하고 있는 피하기
    public bool IsCalibrated => _dodge.IsCalibrated;
    public Vector3 GuideLines => _dodge.GuideLines;

    PunchDetector _leftArm = new PunchDetector(true);
    PunchDetector _rightArm = new PunchDetector(false);
    DodgeDetector _dodge = new DodgeDetector();
    SwipeDetector _swipe = new SwipeDetector();

    // 한 팔로 치면 몸이 돌아서 반대 팔도 같이 움직임. 바로 뒤에 나온 반대 팔 펀치는 무시
    const float OtherArmLock = 0.15f;
    float _lastPunchTime = -1f;
    bool _lastPunchLeft;

    public void Evaluate(PoseFrame frame)
    {
      if (!frame.IsVisible(BodyJoint.LeftShoulder) || !frame.IsVisible(BodyJoint.RightShoulder)) return;
      float time = Time.unscaledTime;

      int swipe = _swipe.Detect(frame, time);
      if (swipe != 0) MenuSwiped?.Invoke(swipe);

      Punch(_leftArm.Detect(frame, time), true, time);
      Punch(_rightArm.Detect(frame, time), false, time);

      if (!_dodge.IsCalibrated)
      {
        _dodge.Calibrate(frame, time);
        return;
      }

      // 피하기는 자세 바뀐 순간에만 한 번
      PoseAction dodge = _dodge.Detect(frame, time);
      if (dodge != HeldPoses && dodge != PoseAction.None) Send(dodge);
      HeldPoses = dodge;
    }

    void Punch(PoseAction action, bool isLeft, float time)
    {
      if (action == PoseAction.None) return;
      if (isLeft != _lastPunchLeft && time - _lastPunchTime < OtherArmLock) return;
      _lastPunchTime = time;
      _lastPunchLeft = isLeft;
      Send(action);
    }

    void Send(PoseAction action)
    {
      Debug.Log("[Pose] " + action);   // Editor.log에서 [Pattern] 판정이랑 같이 보려고
      PoseRecognized?.Invoke(action);
    }
  }
}
