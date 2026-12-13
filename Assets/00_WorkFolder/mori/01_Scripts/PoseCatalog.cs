using System;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 펀치/피하기/스와이프 판정 모아서 이벤트로 알려줌
  public class PoseCatalog
  {
    public event Action<PoseAction> PoseRecognized;
    public event Action<int> MenuSwiped;   // -1 왼쪽, 1 오른쪽
    public event Action MenuPunched;       // 메뉴 결정용: 팔을 카메라 쪽으로 확실히 뻗은 잽만 (애매한 건 안 보냄)

    public PoseAction HeldPoses { get; private set; }   // 지금 하고 있는 피하기
    public bool IsCalibrated => _dodge.IsCalibrated;
    public float CalibrateProgress => _dodge.Progress;   // 주먹 들고 버틴 정도 0~1
    public void LoadCalibration() => _dodge.Load();      // 저장된 보정값 (메인 메뉴에서 잡은 것)
    public void Recalibrate() => _dodge.Recalibrate();   // 메인 메뉴: 다시 잡기
    public Vector3 GuideLines => _dodge.GuideLines;

    PunchDetector _leftArm = new PunchDetector(true);
    PunchDetector _rightArm = new PunchDetector(false);
    DodgeDetector _dodge = new DodgeDetector();
    SwipeDetector _swipe = new SwipeDetector();

    public void Evaluate(PoseFrame frame)
    {
      if (!frame.IsVisible(BodyJoint.LeftShoulder) || !frame.IsVisible(BodyJoint.RightShoulder)) return;
      float time = Time.unscaledTime;

      int swipe = _swipe.Detect(frame, time);
      if (swipe != 0) MenuSwiped?.Invoke(swipe);

      // 반대 팔이 같이 움직여서 나온 펀치도 그냥 보냄 (막으면 진짜 펀치가 같이 막혔음. 노트가 종류로 걸러 줌)
      SendPunch(_leftArm.Detect(frame, time));
      SendPunch(_rightArm.Detect(frame, time));
      if (_leftArm.ClearJab || _rightArm.ClearJab) MenuPunched?.Invoke();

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

    // 잽인지 훅 / 어퍼인지 애매하면 PunchDetector가 둘 다 담아 줌 → 하나씩 따로 보냄 (메뉴는 잽 하나만 봐서)
    void SendPunch(PoseAction action)
    {
      PoseAction jab = action & (PoseAction.LeftPunch | PoseAction.RightPunch);
      PoseAction hook = action & (PoseAction.LeftHook | PoseAction.RightHook);
      PoseAction uppercut = action & (PoseAction.LeftUppercut | PoseAction.RightUppercut);
      if (jab != PoseAction.None) Send(jab);
      if (hook != PoseAction.None) Send(hook);
      if (uppercut != PoseAction.None) Send(uppercut);
    }

    void Send(PoseAction action)
    {
      Debug.Log("[Pose] " + action);   // Editor.log에서 [Pattern] 판정이랑 같이 보려고
      PoseRecognized?.Invoke(action);
    }
  }
}
