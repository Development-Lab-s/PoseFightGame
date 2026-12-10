using System;
using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using UnityEngine;

namespace Mori.PoseDetection
{
  [Flags]
  public enum PoseAction
  {
    None = 0,
    LeftPunch = 1 << 0,
    // Serialized pattern assets store these bit values.
    Duck = 1 << 3,
    LeftSlip = 1 << 4,
    RightSlip = 1 << 5,
    RightPunch = 1 << 6,
    LeftUppercut = 1 << 7,
    RightUppercut = 1 << 8,
    LeftHook = 1 << 9,
    RightHook = 1 << 10,
  }

  public sealed class PoseCatalog
  {
    private static readonly PoseAction[] Actions =
    {
      PoseAction.LeftPunch, PoseAction.RightPunch,
      PoseAction.LeftUppercut, PoseAction.RightUppercut,
      PoseAction.LeftHook, PoseAction.RightHook,
      PoseAction.Duck, PoseAction.LeftSlip, PoseAction.RightSlip,
    };

    // 판정 완화: 원래보다 작은 움직임도 인정 (괄호 안이 원래 값)
    // 펀치는 가만히 있어도 잡히는 일이 있어서 원래 값 쪽으로 절반쯤 되돌림 (흐릿한 손목 떨림이 펀치로 잡히던 것 방지)
    internal const float MinVisibility = 0.5f;               // (0.5) 원래대로
    internal const float PunchMinWristVisibility = 0.30f;    // (0.30) 원래대로
    internal const float PunchMinForwardReach = 0.22f;       // (0.25)
    internal const float PunchMinForwardChange = 0.09f;      // (0.10)
    internal const float PunchMinReachChange = 0.19f;        // (0.22)
    internal const float PunchMinArmExtension = 0.80f;       // (0.85)
    private const float PunchFallbackReach = 1.08f;          // (1.15)
    private const float PunchReturnRatio = 0.5f;             // 연타: 다음 펀치 전에 팔을 절반만 당겨도 됨 (원래: 시작 위치 + 0.08까지)
    internal const long PunchWindowMs = 450;                 // (350)
    private const long PunchCooldownMs = 120;                // (180)
    private const long ArmGestureWindowMs = 450;             // (330)
    private const long ArmGestureMinDurationMs = 60;
    private const float UppercutStartHeight = -0.18f;        // (-0.24)
    private const float UppercutEndHeight = -0.12f;          // (-0.05)
    private const float UppercutMinRise = 0.30f;             // (0.35)
    private const float UppercutMinForearmRise = 0.10f;      // (0.12)
    private const float UppercutMinForwardReach = 0.10f;     // (0.12)
    private const float HookStartLateral = 0.10f;            // (0.08)
    private const float HookEndLateral = 0.26f;              // (0.30)
    private const float HookMinSweep = 0.27f;                // (0.32)
    private const float HookMaxHeightChange = 0.26f;         // (0.22)
    private const float HookMinForwardReach = 0.10f;         // (0.12)
    private const float HookMaxElbowAngle = 145f;            // (140)
    private const long SettingsPoseHoldMs = 1000;
    private const long SettingsPoseReleaseMs = 200;
    private const float RaisedHandMinHeight = 0.20f;
    private const float RaisedHandMinReach = -0.10f;
    private const float RaisedHandMaxReach = 0.95f;
    private const long PoseDropoutToleranceMs = 150;
    private const long CalibrationHoldMs = 1000;
    private const int CalibrationMinSamples = 8;
    private const float MinArmSegment = 0.18f;
    private const float MaxTPoseArmSlope = 0.45f;
    private const float SlipEnter = 0.14f;                   // (0.20)
    private const float SlipExit = 0.07f;                    // (0.10)
    private const float DuckEnter = 0.32f;                   // (0.45)
    private const float DuckExit = 0.20f;                    // (0.28)

    private sealed class ArmState
    {
      public readonly Queue<(long Timestamp, float Depth, float Reach)> WristSamples =
        new Queue<(long Timestamp, float Depth, float Reach)>();
      public readonly Queue<(long Timestamp, float Height, float Lateral)> GestureSamples =
        new Queue<(long Timestamp, float Height, float Lateral)>();
      public float? ReturnDepth;
      public float? ArmLength;
      public long LastPunchTimestamp = -1;

      public void ClearSamples()
      {
        WristSamples.Clear();
        GestureSamples.Clear();
      }

      public void Reset()
      {
        ClearSamples();
        ReturnDepth = null;
        ArmLength = null;
        LastPunchTimestamp = -1;
      }
    }

    private readonly ArmState _leftArm = new ArmState();
    private readonly ArmState _rightArm = new ArmState();
    private long _settingsPoseStarted = -1;
    private long _lastSettingsPoseTimestamp = -1;
    private bool _settingsPoseLatched;
    private long _calibrationStarted;
    private long _lastCalibrationPoseTimestamp;
    private int _calibrationFrames;
    // Screen-space nose X/Y, shoulder width, and nose-to-shoulder height.
    private Vector4 _calibrationMean;
    private Vector4 _pendingBaseline;
    private Vector4 _baseline;
    private long _lastTimestamp = -1;

    public event Action<PoseAction, long> PoseRecognized;
    internal event Action SettingsPoseRecognized;
    public PoseAction HeldPoses { get; private set; }
    public bool IsCalibrated => _baseline.z > 0f;
    internal bool IsSettingsOpen { get; private set; }
    internal bool HasPendingCalibration => _pendingBaseline.z > 0f;

    internal void Reset()
    {
      CompleteCalibration(apply: false);
      _settingsPoseStarted = -1;
      _lastSettingsPoseTimestamp = -1;
      _settingsPoseLatched = false;
      _baseline = default;
      _lastTimestamp = -1;
      ResetActionTracking();
    }

    private void ResetActionTracking()
    {
      _leftArm.Reset();
      _rightArm.Reset();
      HeldPoses = PoseAction.None;
    }

    internal void CompleteCalibration(bool apply)
    {
      if (apply && HasPendingCalibration)
      {
        _baseline = _pendingBaseline;
        ResetActionTracking();
      }
      _pendingBaseline = default;
      _calibrationFrames = 0;
      IsSettingsOpen = false;
    }

    internal void Evaluate(PoseLandmarkerResult result, long timestamp, bool mirrored, float imageAspectRatio)
    {
      long frameGap = _lastTimestamp < 0 ? 0 : timestamp - _lastTimestamp;
      if (_lastTimestamp >= 0 && (frameGap <= 0 || frameGap > PunchWindowMs))
      {
        ResetActionTracking();
        _calibrationFrames = 0;
        _settingsPoseStarted = -1;
      }
      _lastTimestamp = timestamp;

      var poses = result.poseLandmarks;
      var screenJoints = poses != null && poses.Count > 0 ? poses[0].landmarks : null;
      var openSettings = SettingsPoseRecognized;
      bool isSettingsPose = openSettings != null && UpdateSettingsPose(screenJoints, timestamp);
      if (IsSettingsOpen || (openSettings == null && !IsCalibrated))
      {
        UpdateCalibrationPose(screenJoints, timestamp, imageAspectRatio);
        if (openSettings == null && HasPendingCalibration) CompleteCalibration(apply: true);
        return;
      }
      if (!IsCalibrated || isSettingsPose)
      {
        HeldPoses = PoseAction.None;
        _leftArm.ClearSamples();
        _rightArm.ClearSamples();
        return;
      }

      var held = GetScreenPose(screenJoints, mirrored);
      var world = result.poseWorldLandmarks;
      var joints = world != null && world.Count > 0 ? world[0].landmarks : null;
      PoseAction armActions = PoseAction.None;
      int leftOffset = mirrored ? 1 : 0;
      int rightOffset = 1 - leftOffset;
      if (TryGetPoint(joints, 11 + leftOffset, out var leftShoulder) &&
          TryGetPoint(joints, 11 + rightOffset, out var rightShoulder))
      {
        float shoulderWidth = Vector3.Distance(leftShoulder, rightShoulder);
        if (shoulderWidth > 0.001f)
        {
          float leftInward = Mathf.Sign(rightShoulder.x - leftShoulder.x);
          armActions = EvaluateArm(joints, leftOffset, leftShoulder, shoulderWidth,
            leftInward, timestamp, _leftArm, true);
          armActions |= EvaluateArm(joints, rightOffset, rightShoulder, shoulderWidth,
            -leftInward, timestamp, _rightArm, false);
        }
        else
        {
          _leftArm.ClearSamples();
          _rightArm.ClearSamples();
        }
      }
      else
      {
        _leftArm.ClearSamples();
        _rightArm.ClearSamples();
      }

      var entered = held & ~HeldPoses;
      HeldPoses = held;
      entered |= armActions;
      foreach (var action in Actions)
      {
        if ((entered & action) == 0) continue;
        PoseRecognized?.Invoke(action, timestamp);
      }
    }

    private static bool IsVisible(List<NormalizedLandmark> joints, int index)
      => joints != null && joints.Count > index && (joints[index].visibility ?? 0f) >= MinVisibility;

    private bool UpdateSettingsPose(List<NormalizedLandmark> joints, long timestamp)
    {
      if (!IsRaisedHandsPose(joints))
      {
        long sinceLastMatch = timestamp - _lastSettingsPoseTimestamp;
        if (sinceLastMatch > PoseDropoutToleranceMs) _settingsPoseStarted = -1;
        if (sinceLastMatch >= SettingsPoseReleaseMs) _settingsPoseLatched = false;
        return false;
      }

      _lastSettingsPoseTimestamp = timestamp;
      if (_settingsPoseLatched || IsSettingsOpen) return true;

      if (_settingsPoseStarted < 0) _settingsPoseStarted = timestamp;
      if (timestamp - _settingsPoseStarted >= SettingsPoseHoldMs)
      {
        _settingsPoseLatched = true;
        IsSettingsOpen = true;
        _settingsPoseStarted = -1;
        _calibrationFrames = 0;
        ResetActionTracking();
        SettingsPoseRecognized?.Invoke();
      }
      return true;
    }

    private static bool IsRaisedHandsPose(List<NormalizedLandmark> joints)
    {
      if (!IsVisible(joints, 0) || !IsVisible(joints, 11) || !IsVisible(joints, 12) ||
          !IsVisible(joints, 15) || !IsVisible(joints, 16)) return false;

      var nose = joints[0];
      var leftShoulder = joints[11];
      var rightShoulder = joints[12];
      float width = Mathf.Abs(leftShoulder.x - rightShoulder.x);
      float headHeight = (leftShoulder.y + rightShoulder.y) * 0.5f - nose.y;
      if (width < 0.06f || headHeight < 0.025f) return false;

      float minHeight = headHeight * RaisedHandMinHeight;
      float leftOutward = Mathf.Sign(leftShoulder.x - rightShoulder.x);
      return IsRaisedArm(joints, 11, leftOutward, minHeight, width) &&
        IsRaisedArm(joints, 12, -leftOutward, minHeight, width);
    }

    private static bool IsRaisedArm(List<NormalizedLandmark> joints, int shoulderIndex,
      float outward, float minHeight, float shoulderWidth)
    {
      var shoulder = joints[shoulderIndex];
      var wrist = joints[shoulderIndex + 4];
      float reach = (wrist.x - shoulder.x) * outward / shoulderWidth;
      if (shoulder.y - wrist.y < minHeight || reach < RaisedHandMinReach || reach > RaisedHandMaxReach) return false;

      int elbowIndex = shoulderIndex + 2;
      if (!IsVisible(joints, elbowIndex)) return true;

      var elbow = joints[elbowIndex];
      return (elbow.x - shoulder.x) * outward >= shoulderWidth * MinArmSegment && elbow.y - wrist.y >= minHeight;
    }

    private void UpdateCalibrationPose(List<NormalizedLandmark> joints, long timestamp, float imageAspectRatio)
    {
      if (HasPendingCalibration) return;
      if (!TryGetTPoseSample(joints, imageAspectRatio, out var sample))
      {
        if (timestamp - _lastCalibrationPoseTimestamp > PoseDropoutToleranceMs) _calibrationFrames = 0;
        return;
      }
      _lastCalibrationPoseTimestamp = timestamp;

      float width = sample.z;
      float headHeight = sample.w;
      var mean = _calibrationMean;
      bool moved = Mathf.Abs(sample.x - mean.x) > width * 0.12f ||
        Mathf.Abs(sample.y - mean.y) > headHeight * 0.20f || Mathf.Abs(width - mean.z) > width * 0.15f;
      if (_calibrationFrames == 0 || moved)
      {
        _calibrationStarted = timestamp;
        _calibrationFrames = 1;
        _calibrationMean = sample;
        return;
      }

      _calibrationFrames++;
      _calibrationMean = Vector4.Lerp(mean, sample, 1f / _calibrationFrames);
      if (_calibrationFrames < CalibrationMinSamples || timestamp - _calibrationStarted < CalibrationHoldMs)
        return;

      _pendingBaseline = _calibrationMean;
    }

    private static bool AreArmsVisible(List<NormalizedLandmark> joints)
      => IsVisible(joints, 11) && IsVisible(joints, 12) && IsVisible(joints, 13) &&
        IsVisible(joints, 14) && IsVisible(joints, 15) && IsVisible(joints, 16);

    private static bool TryGetTPoseSample(List<NormalizedLandmark> joints, float imageAspectRatio, out Vector4 sample)
    {
      sample = default;
      if (!IsVisible(joints, 0) || !AreArmsVisible(joints)) return false;

      var nose = joints[0];
      var leftShoulder = joints[11];
      var rightShoulder = joints[12];
      float width = Mathf.Abs(leftShoulder.x - rightShoulder.x);
      float headHeight = (leftShoulder.y + rightShoulder.y) * 0.5f - nose.y;
      if (width < 0.06f || headHeight < 0.025f) return false;

      float leftOutward = Mathf.Sign(leftShoulder.x - rightShoulder.x);
      float minSegment = width * MinArmSegment;
      if (!IsHorizontalArmSegment(leftShoulder, joints[13], leftOutward, minSegment, imageAspectRatio) ||
          !IsHorizontalArmSegment(joints[13], joints[15], leftOutward, minSegment, imageAspectRatio) ||
          !IsHorizontalArmSegment(rightShoulder, joints[14], -leftOutward, minSegment, imageAspectRatio) ||
          !IsHorizontalArmSegment(joints[14], joints[16], -leftOutward, minSegment, imageAspectRatio)) return false;

      sample = new Vector4(nose.x, nose.y, width, headHeight);
      return true;
    }

    private static bool IsHorizontalArmSegment(NormalizedLandmark start, NormalizedLandmark end,
      float outward, float minSegment, float imageAspectRatio)
    {
      float horizontal = (end.x - start.x) * outward;
      return horizontal >= minSegment &&
        Mathf.Abs(end.y - start.y) <= horizontal * imageAspectRatio * MaxTPoseArmSlope;
    }

    internal Vector3 GuideLines => GetGuideLines(SlipEnter, DuckEnter);

    private Vector3 GetGuideLines(float slip, float duck)
    {
      float slipDistance = _baseline.z * slip;
      return new Vector3(_baseline.x - slipDistance, _baseline.x + slipDistance,
        _baseline.y + _baseline.w * duck);
    }

    private PoseAction GetScreenPose(List<NormalizedLandmark> joints, bool mirrored)
    {
      if (!IsVisible(joints, 0))
        return PoseAction.None;

      var nose = joints[0];
      var enter = GuideLines;
      var exit = GetGuideLines(SlipExit, DuckExit);
      float duckLine = (HeldPoses & PoseAction.Duck) != 0 ? exit.z : enter.z;
      if (nose.y >= duckLine) return PoseAction.Duck;
      if (!IsVisible(joints, 11) || !IsVisible(joints, 12)) return PoseAction.None;

      var leftShoulder = joints[11];
      var rightShoulder = joints[12];
      bool playerLeftIsScreenLeft = (leftShoulder.x < rightShoulder.x) ^ mirrored;
      var screenLeft = playerLeftIsScreenLeft ? PoseAction.LeftSlip : PoseAction.RightSlip;
      var screenRight = playerLeftIsScreenLeft ? PoseAction.RightSlip : PoseAction.LeftSlip;
      float leftLine = (HeldPoses & screenLeft) != 0 ? exit.x : enter.x;
      float rightLine = (HeldPoses & screenRight) != 0 ? exit.y : enter.y;
      if (nose.x <= leftLine) return screenLeft;
      if (nose.x >= rightLine) return screenRight;
      return PoseAction.None;
    }

    private PoseAction EvaluateArm(List<Landmark> joints, int offset, Vector3 shoulder,
      float shoulderWidth, float inward, long timestamp, ArmState arm, bool isLeft)
    {
      int elbowIndex = 13 + offset;
      int wristIndex = 15 + offset;
      PoseAction punchAction = isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;
      PoseAction uppercutAction = isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;
      PoseAction hookAction = isLeft ? PoseAction.LeftHook : PoseAction.RightHook;
      if (!TryGetPoint(joints, wristIndex, out var wrist, PunchMinWristVisibility))
      {
        arm.ClearSamples();
        return PoseAction.None;
      }

      float forwardReach = (shoulder.z - wrist.z) / shoulderWidth;
      float reach = Vector3.Distance(shoulder, wrist) / shoulderWidth;
      bool hasElbow = TryGetPoint(joints, elbowIndex, out var elbow);
      bool hasClearWrist = (joints[wristIndex].visibility ?? 0f) >= MinVisibility;
      if (hasElbow && hasClearWrist)
      {
        float wristHeight = (shoulder.y - wrist.y) / shoulderWidth;
        float forearmRise = (elbow.y - wrist.y) / shoulderWidth;
        float lateral = (wrist.x - shoulder.x) * inward / shoulderWidth;
        float elbowAngle = Vector3.Angle(shoulder - elbow, wrist - elbow);
        PoseAction gesture = EvaluateArmGesture(arm, wristHeight, forearmRise, forwardReach, lateral,
          elbowAngle, timestamp, uppercutAction, hookAction);
        if (gesture != PoseAction.None)
        {
          arm.WristSamples.Clear();
          return gesture;
        }
      }
      else
      {
        arm.GestureSamples.Clear();
      }

      bool punch = EvaluatePunch(arm, forwardReach, reach, timestamp);
      if (punch) arm.GestureSamples.Clear();
      PoseAction action = punch ? punchAction : PoseAction.None;
      if (!hasElbow || !hasClearWrist) return action;

      var upperArm = shoulder - elbow;
      var forearm = wrist - elbow;
      if (upperArm.sqrMagnitude < 0.000001f || forearm.sqrMagnitude < 0.000001f)
        return action;

      float armLength = (upperArm.magnitude + forearm.magnitude) / shoulderWidth;
      arm.ArmLength = arm.ArmLength.HasValue ? Mathf.Lerp(arm.ArmLength.Value, armLength, 0.15f) : armLength;
      return action;
    }

    private static PoseAction EvaluateArmGesture(ArmState arm, float height, float forearmRise,
      float forwardReach, float lateral, float elbowAngle, long timestamp, PoseAction uppercut, PoseAction hook)
    {
      var samples = arm.GestureSamples;
      while (samples.Count > 0 && timestamp - samples.Peek().Timestamp > ArmGestureWindowMs)
        samples.Dequeue();

      bool canBeUppercut = height >= UppercutEndHeight && forearmRise >= UppercutMinForearmRise &&
        forwardReach >= UppercutMinForwardReach;
      bool canBeHook = lateral >= HookEndLateral && forwardReach >= HookMinForwardReach &&
        elbowAngle > 0f && elbowAngle < HookMaxElbowAngle;
      PoseAction gesture = PoseAction.None;
      foreach (var sample in samples)
      {
        if (timestamp - sample.Timestamp < ArmGestureMinDurationMs) break;
        if (canBeUppercut && sample.Height <= UppercutStartHeight && height - sample.Height >= UppercutMinRise)
        {
          gesture = uppercut;
          break;
        }
        if (canBeHook && sample.Lateral <= HookStartLateral && lateral - sample.Lateral >= HookMinSweep &&
            Mathf.Abs(height - sample.Height) <= HookMaxHeightChange)
          gesture = hook;
      }

      if (gesture != PoseAction.None) samples.Clear();
      else samples.Enqueue((timestamp, height, lateral));
      return gesture;
    }

    private static bool EvaluatePunch(ArmState arm, float forwardReach, float reach, long timestamp)
    {
      if (arm.ReturnDepth.HasValue)
      {
        if (forwardReach > arm.ReturnDepth.Value) return false;
        arm.ReturnDepth = null;
      }

      var samples = arm.WristSamples;
      while (samples.Count > 0 && timestamp - samples.Peek().Timestamp > PunchWindowMs)
        samples.Dequeue();

      float startDepth = forwardReach;
      foreach (var sample in samples)
      {
        if (reach - sample.Reach >= PunchMinReachChange)
          startDepth = Mathf.Min(startDepth, sample.Depth);
      }
      samples.Enqueue((timestamp, forwardReach, reach));

      float minReach = arm.ArmLength * PunchMinArmExtension ?? PunchFallbackReach;
      if (reach < minReach || forwardReach < PunchMinForwardReach ||
          forwardReach - startDepth < PunchMinForwardChange)
        return false;

      arm.ReturnDepth = Mathf.Lerp(forwardReach, startDepth, PunchReturnRatio);
      samples.Clear();
      if (arm.LastPunchTimestamp >= 0 && timestamp - arm.LastPunchTimestamp < PunchCooldownMs)
        return false;

      arm.LastPunchTimestamp = timestamp;
      return true;
    }

    internal static bool TryGetPoint(List<Landmark> joints, int index, out Vector3 point,
      float minVisibility = MinVisibility)
    {
      point = default;
      if (joints == null || joints.Count <= index || (joints[index].visibility ?? 0f) < minVisibility)
        return false;

      var joint = joints[index];
      point = new Vector3(joint.x, joint.y, joint.z);
      return true;
    }
  }
}
