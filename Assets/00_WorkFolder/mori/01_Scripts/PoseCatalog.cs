using System;
using UnityEngine;

namespace Mori.PoseDetection
{
  public class PoseCatalog
  {
    public event Action<PoseAction> PoseRecognized;
    public event Action<int> MenuSwiped;
    public event Action MenuPunched;

    public PoseAction HeldPoses { get; private set; }
    public bool IsCalibrated => _dodge.IsCalibrated;
    public float CalibrateProgress => _dodge.Progress;
    public void LoadCalibration() => _dodge.Load();
    public void Recalibrate() => _dodge.Recalibrate();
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

      SendPunch(_leftArm.Detect(frame, time));
      SendPunch(_rightArm.Detect(frame, time));
      if (_leftArm.ClearJab || _rightArm.ClearJab) MenuPunched?.Invoke();

      if (!_dodge.IsCalibrated)
      {
        _dodge.Calibrate(frame, time);
        return;
      }

      PoseAction dodge = _dodge.Detect(frame, time);
      if (dodge != HeldPoses && dodge != PoseAction.None) Send(dodge);
      HeldPoses = dodge;
    }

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
      Debug.Log("[Pose] " + action);
      PoseRecognized?.Invoke(action);
    }
  }
}
