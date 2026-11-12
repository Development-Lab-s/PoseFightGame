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
    Punch = 1 << 0,
    LeftGuard = 1 << 1,
    RightGuard = 1 << 2,
    Duck = 1 << 3,
    LeftSlip = 1 << 4,
    RightSlip = 1 << 5,
  }

  public sealed class PoseCatalog
  {
    private static readonly PoseAction[] Actions =
    {
      PoseAction.Punch, PoseAction.LeftGuard, PoseAction.RightGuard, PoseAction.Duck,
      PoseAction.LeftSlip, PoseAction.RightSlip,
    };

    internal const float MinVisibility = 0.5f;
    internal const float GuardEnterAngle = 110f;
    internal const float GuardExitAngle = 125f;
    internal const float GuardEnterDistance = 0.85f;
    internal const float GuardExitDistance = 1.05f;
    internal const float PunchMinWristVisibility = 0.30f;
    internal const float PunchMinForwardReach = 0.25f;
    internal const float PunchMinForwardChange = 0.18f;
    internal const float PunchMinReachChange = 0.22f;
    internal const float PunchMinArmExtension = 0.88f;
    private const float PunchFallbackReach = 1.15f;
    private const float PunchReturnMargin = 0.08f;
    internal const long PunchWindowMs = 350;
    private const long PunchCooldownMs = 180;
    internal const float ScreenLeftSlipX = 0.40f;
    internal const float ScreenRightSlipX = 0.60f;
    internal const float DuckY = 0.60f;
    private const float ScreenReturnMargin = 0.03f;

    private sealed class ArmState
    {
      public readonly Queue<(long Timestamp, float Depth, float Reach)> WristSamples =
        new Queue<(long Timestamp, float Depth, float Reach)>();
      public float? ReturnDepth;
      public float? ArmLength;

      public void Reset()
      {
        WristSamples.Clear();
        ReturnDepth = null;
        ArmLength = null;
      }
    }

    private readonly ArmState _leftArm = new ArmState();
    private readonly ArmState _rightArm = new ArmState();
    private long _lastTimestamp = -1;
    private long _lastPunchTimestamp = -1;

    public event Action<PoseAction, long> PoseRecognized;
    public PoseAction HeldPoses { get; private set; }

    internal void Reset()
    {
      _leftArm.Reset();
      _rightArm.Reset();
      _lastTimestamp = -1;
      _lastPunchTimestamp = -1;
      HeldPoses = PoseAction.None;
    }

    internal void Evaluate(PoseLandmarkerResult result, long timestamp, bool mirrored)
    {
      if (_lastTimestamp >= 0 && (timestamp <= _lastTimestamp || timestamp - _lastTimestamp > PunchWindowMs))
        Reset();
      _lastTimestamp = timestamp;

      var held = GetScreenPose(result, mirrored);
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
            PoseAction.LeftGuard, timestamp, _leftArm, ref held);
          rightPunch = EvaluateArm(joints, 13 + rightOffset, 15 + rightOffset, rightShoulder, nose, shoulderWidth,
            PoseAction.RightGuard, timestamp, _rightArm, ref held);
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
      if ((leftPunch || rightPunch) &&
          (_lastPunchTimestamp < 0 || timestamp - _lastPunchTimestamp >= PunchCooldownMs))
      {
        _lastPunchTimestamp = timestamp;
        entered |= PoseAction.Punch;
      }
      foreach (var action in Actions)
      {
        if ((entered & action) == 0) continue;
        if (action == PoseAction.Punch)
        {
          string side = leftPunch && rightPunch ? "Both" : leftPunch ? "Left" : "Right";
          Debug.Log($"[Pose] Punch {side} ({timestamp} ms)");
        }
        else
        {
          Debug.Log($"[Pose] {action} ({timestamp} ms)");
        }
        PoseRecognized?.Invoke(action, timestamp);
      }
    }

    private PoseAction GetScreenPose(PoseLandmarkerResult result, bool mirrored)
    {
      var poses = result.poseLandmarks;
      var joints = poses != null && poses.Count > 0 ? poses[0].landmarks : null;
      if (joints == null || joints.Count <= 12 || (joints[0].visibility ?? 0f) < MinVisibility)
        return PoseAction.None;

      var nose = joints[0];
      float duckLine = (HeldPoses & PoseAction.Duck) != 0 ? DuckY - ScreenReturnMargin : DuckY;
      if (nose.y >= duckLine) return PoseAction.Duck;

      var leftShoulder = joints[11];
      var rightShoulder = joints[12];
      if ((leftShoulder.visibility ?? 0f) < MinVisibility || (rightShoulder.visibility ?? 0f) < MinVisibility)
        return PoseAction.None;

      bool playerLeftIsScreenLeft = (leftShoulder.x < rightShoulder.x) ^ mirrored;
      var screenLeft = playerLeftIsScreenLeft ? PoseAction.LeftSlip : PoseAction.RightSlip;
      var screenRight = playerLeftIsScreenLeft ? PoseAction.RightSlip : PoseAction.LeftSlip;
      float leftLine = ScreenLeftSlipX + ((HeldPoses & screenLeft) != 0 ? ScreenReturnMargin : 0f);
      float rightLine = ScreenRightSlipX - ((HeldPoses & screenRight) != 0 ? ScreenReturnMargin : 0f);
      if (nose.x <= leftLine) return screenLeft;
      if (nose.x >= rightLine) return screenRight;
      return PoseAction.None;
    }

    private bool EvaluateArm(List<Landmark> joints, int elbowIndex, int wristIndex, Vector3 shoulder,
      Vector3? nose, float shoulderWidth, PoseAction guard, long timestamp, ArmState arm,
      ref PoseAction held)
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
      if (!nose.HasValue) return punch;

      float angle = Vector3.Angle(upperArm, forearm);
      bool wasGuarding = (HeldPoses & guard) != 0;
      float guardAngle = wasGuarding ? GuardExitAngle : GuardEnterAngle;
      float guardDistance = wasGuarding ? GuardExitDistance : GuardEnterDistance;
      if (angle <= guardAngle &&
          Vector3.Distance(wrist, nose.Value) <= guardDistance * shoulderWidth)
        held |= guard;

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
