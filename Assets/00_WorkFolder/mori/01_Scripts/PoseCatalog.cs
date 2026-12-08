using System;
using System.Collections.Generic;
#if MEDIAPIPE_PRESENT
using Mediapipe.Tasks.Components.Containers;
using Mediapipe.Tasks.Vision.PoseLandmarker;
#endif
using UnityEngine;

namespace Mori.PoseDetection
{
  [Flags]
  public enum PoseAction
  {
    None = 0,
    LeftPunch = 1 << 0,
    LeftGuard = 1 << 1,
    RightGuard = 1 << 2,
    Duck = 1 << 3,
    LeftSlip = 1 << 4,
    RightSlip = 1 << 5,
    RightPunch = 1 << 6,
  }

#if MEDIAPIPE_PRESENT
  public sealed class PoseCatalog
  {
    private static readonly PoseAction[] Actions =
    {
      PoseAction.LeftPunch, PoseAction.RightPunch,
      PoseAction.LeftGuard, PoseAction.RightGuard, PoseAction.Duck,
      PoseAction.LeftSlip, PoseAction.RightSlip,
    };

    internal const float MinVisibility = 0.5f;
    internal const float GuardEnterAngle = 110f;
    internal const float GuardExitAngle = 125f;
    internal const float GuardEnterDistance = 0.95f;
    internal const float GuardExitDistance = 1.05f;
    private const float GuardEnterMaxFaceDepth = 0.50f;
    private const float GuardExitMaxFaceDepth = 0.60f;
    internal const float PunchMinWristVisibility = 0.30f;
    internal const float PunchMinForwardReach = 0.25f;
    internal const float PunchMinForwardChange = 0.10f;
    internal const float PunchMinReachChange = 0.22f;
    internal const float PunchMinArmExtension = 0.85f;
    private const float PunchFallbackReach = 1.15f;
    private const float PunchReturnMargin = 0.08f;
    internal const long PunchWindowMs = 350;
    private const long PunchCooldownMs = 180;
    private const long CalibrationHoldMs = 1000;
    private const int CalibrationMinSamples = 8;
    private const float SlipEnter = 0.40f;
    private const float SlipExit = 0.22f;
    private const float DuckEnter = 0.45f;
    private const float DuckExit = 0.28f;

    private sealed class ArmState
    {
      public readonly Queue<(long Timestamp, float Depth, float Reach)> WristSamples =
        new Queue<(long Timestamp, float Depth, float Reach)>();
      public float? ReturnDepth;
      public float? ArmLength;
      public long LastPunchTimestamp = -1;

      public void Reset()
      {
        WristSamples.Clear();
        ReturnDepth = null;
        ArmLength = null;
        LastPunchTimestamp = -1;
      }
    }

    private readonly ArmState _leftArm = new ArmState();
    private readonly ArmState _rightArm = new ArmState();
    private long _calibrationStarted;
    private int _calibrationFrames;
    // Screen-space nose X/Y, shoulder width, and nose-to-shoulder height.
    private Vector4 _calibrationMean;
    private Vector4 _baseline;
    private long _lastTimestamp = -1;

    public event Action<PoseAction, long> PoseRecognized;
    public PoseAction HeldPoses { get; private set; }
    public bool IsCalibrated => _baseline.z > 0f;

    internal void Reset()
    {
      _calibrationFrames = 0;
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

    internal void Evaluate(PoseLandmarkerResult result, long timestamp, bool mirrored)
    {
      long frameGap = _lastTimestamp < 0 ? 0 : timestamp - _lastTimestamp;
      if (_lastTimestamp >= 0 && (frameGap <= 0 || frameGap > PunchWindowMs))
      {
        ResetActionTracking();
        _calibrationFrames = 0;
      }
      _lastTimestamp = timestamp;

      var poses = result.poseLandmarks;
      var screenJoints = poses != null && poses.Count > 0 ? poses[0].landmarks : null;
      bool wasCalibrated = IsCalibrated;
      if (!wasCalibrated)
      {
        UpdateCalibration(screenJoints, timestamp);
        if (!IsCalibrated) return;
      }

      var held = GetScreenPose(screenJoints, mirrored);
      var world = result.poseWorldLandmarks;
      var joints = world != null && world.Count > 0 ? world[0].landmarks : null;
      bool leftPunch = false;
      bool rightPunch = false;
      int leftOffset = mirrored ? 1 : 0;
      int rightOffset = 1 - leftOffset;
      if (TryGetPoint(joints, 11 + leftOffset, out var leftShoulder) &&
          TryGetPoint(joints, 11 + rightOffset, out var rightShoulder))
      {
        float shoulderWidth = Vector3.Distance(leftShoulder, rightShoulder);
        if (shoulderWidth > 0.001f)
        {
          Vector3? nose = TryGetPoint(joints, 0, out var head) ? head : (Vector3?)null;
          leftPunch = EvaluateArm(joints, 13 + leftOffset, 15 + leftOffset, leftShoulder, nose, shoulderWidth,
            timestamp, _leftArm, PoseAction.LeftGuard, ref held);
          rightPunch = EvaluateArm(joints, 13 + rightOffset, 15 + rightOffset, rightShoulder, nose, shoulderWidth,
            timestamp, _rightArm, PoseAction.RightGuard, ref held);
        }
        else
        {
          _leftArm.WristSamples.Clear();
          _rightArm.WristSamples.Clear();
        }
      }
      else
      {
        _leftArm.WristSamples.Clear();
        _rightArm.WristSamples.Clear();
      }

      var entered = held & ~HeldPoses;
      HeldPoses = held;
      // Record the starting pose without treating calibration as a game input.
      if (!wasCalibrated) return;
      if (leftPunch) entered |= PoseAction.LeftPunch;
      if (rightPunch) entered |= PoseAction.RightPunch;
      foreach (var action in Actions)
      {
        if ((entered & action) == 0) continue;
        Debug.Log($"[Pose] {action} ({timestamp} ms)");
        PoseRecognized?.Invoke(action, timestamp);
      }
    }

    private static bool IsVisible(List<NormalizedLandmark> joints, int index)
      => joints != null && joints.Count > index && (joints[index].visibility ?? 0f) >= MinVisibility;

    private void UpdateCalibration(List<NormalizedLandmark> joints, long timestamp)
    {
      if (!IsVisible(joints, 0) || !IsVisible(joints, 11) || !IsVisible(joints, 12) ||
          !IsVisible(joints, 15) || !IsVisible(joints, 16))
      {
        _calibrationFrames = 0;
        return;
      }

      var nose = joints[0];
      var leftShoulder = joints[11];
      var rightShoulder = joints[12];
      float width = Mathf.Abs(leftShoulder.x - rightShoulder.x);
      float headHeight = (leftShoulder.y + rightShoulder.y) * 0.5f - nose.y;
      if (width < 0.06f || headHeight < 0.025f ||
          leftShoulder.y - joints[15].y < headHeight * 0.2f ||
          rightShoulder.y - joints[16].y < headHeight * 0.2f)
      {
        _calibrationFrames = 0;
        return;
      }

      var sample = new Vector4(nose.x, nose.y, width, headHeight);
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

      _baseline = _calibrationMean;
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

    private bool EvaluateArm(List<Landmark> joints, int elbowIndex, int wristIndex, Vector3 shoulder,
      Vector3? nose, float shoulderWidth, long timestamp, ArmState arm,
      PoseAction guardAction, ref PoseAction held)
    {
      if (!TryGetPoint(joints, wristIndex, out var wrist, PunchMinWristVisibility))
      {
        arm.WristSamples.Clear();
        return false;
      }

      float forwardReach = (shoulder.z - wrist.z) / shoulderWidth;
      float reach = Vector3.Distance(shoulder, wrist) / shoulderWidth;
      bool hasElbow = TryGetPoint(joints, elbowIndex, out var elbow);
      bool hasClearWrist = (joints[wristIndex].visibility ?? 0f) >= MinVisibility;
      bool punch = EvaluatePunch(arm, forwardReach, reach, timestamp);
      if (!hasElbow || !hasClearWrist) return punch;

      var upperArm = shoulder - elbow;
      var forearm = wrist - elbow;
      if (upperArm.sqrMagnitude < 0.000001f || forearm.sqrMagnitude < 0.000001f)
        return punch;

      float armLength = (upperArm.magnitude + forearm.magnitude) / shoulderWidth;
      arm.ArmLength = arm.ArmLength.HasValue ? Mathf.Lerp(arm.ArmLength.Value, armLength, 0.15f) : armLength;
      if (punch || !nose.HasValue) return punch;

      bool wasGuarding = (HeldPoses & guardAction) != 0;
      float guardMaxFaceDepth = wasGuarding ? GuardExitMaxFaceDepth : GuardEnterMaxFaceDepth;
      if (nose.Value.z - wrist.z > guardMaxFaceDepth * shoulderWidth) return false;

      float angle = Vector3.Angle(upperArm, forearm);
      float guardAngle = wasGuarding ? GuardExitAngle : GuardEnterAngle;
      float guardDistance = wasGuarding ? GuardExitDistance : GuardEnterDistance;
      if (angle <= guardAngle &&
          Vector3.Distance(wrist, nose.Value) <= guardDistance * shoulderWidth)
        held |= guardAction;

      return punch;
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

      arm.ReturnDepth = startDepth + PunchReturnMargin;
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
#else
  public sealed class PoseCatalog
  {
    public event System.Action<PoseAction, long> PoseRecognized { add { } remove { } }
    public bool IsCalibrated => true;
  }
#endif
}
