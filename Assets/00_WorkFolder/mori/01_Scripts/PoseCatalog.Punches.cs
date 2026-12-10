using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 잽 / 훅 / 어퍼컷 판정. 팔 하나씩, 최근 0.35초 동안의 손목 움직임을 보고 정한다.
  // 길이·위치는 전부 몸 기준 좌표 (어깨 중앙 = 0, 어깨너비 = 1, y+ = 위).
  // 손목 x는 "몸 안쪽이 +"로 바꿔서 쓴다 (왼팔·오른팔을 같은 식으로 판정하려고).
  public sealed partial class PoseCatalog
  {
    private const long PunchWindowMs = 350;         // 이 시간 안의 움직임만 본다 (느린 움직임은 무시)
    private const long PunchCooldownMs = 250;       // 한 팔로 다음 동작을 받기까지
    private const float PunchMinScore = 0.15f;      // 팔을 카메라 쪽으로 뻗으면 관절이 겹쳐 점수가 떨어져서 낮게 받아 줌

    // 잽: 팔을 카메라 쪽으로 뻗는다. 웹캠에선 앞뒤가 안 보여서 아래 신호 중 하나라도 나오면 잽
    //  - 깊이: 주먹이 어깨보다 가까워짐 (Depth Anything)
    //  - 팔 길이: 화면에서 팔이 갑자기 짧아 보임
    //  - 팔꿈치: 내려가 있던 팔꿈치가 어깨 높이로 올라옴
    private const float JabDepthGain = 0.1f;        // 주먹의 "어깨보다 가까운 정도"가 이만큼 늘면 (0.1 = 10%)
    private const float JabShrink = 0.65f;          // 최근 기록보다 이 비율 이하로 짧아 보이면
    private const float JabElbowRise = 0.3f;        // 팔꿈치가 이만큼 넘게 올라오면
    private const float JabMaxWristMove = 0.6f;     // 공통: 손목이 화면에서 이만큼까지만 움직임 (훅·어퍼처럼 크게 휘두르는 것 제외)
    private const float JabMinElbowHeight = -0.45f; // 공통: 팔꿈치가 어깨보다 이만큼 넘게 처져 있으면 아님 (팔 내리기 제외)
    private const float JabMinWristHeight = -0.6f;  // 공통: 손목이 어깨 근처 높이
    private const float JabMaxWristHeight = 1.0f;

    // 훅: 팔꿈치를 들고, 손목이 옆에서 몸 안쪽으로 휘어 들어온다
    private const float HookMinSweep = 0.6f;        // 손목이 안쪽으로 이만큼 넘게 이동
    private const float HookEndInward = -0.3f;      // 끝에 손목이 몸 가운데 근처 (-0.5 = 자기 어깨 앞)
    private const float HookMaxRise = 0.5f;         // 위아래로는 이만큼까지만 (어퍼와 구분)
    private const float HookMinElbowHeight = -0.4f; // 팔꿈치가 어깨 높이 근처로 들려 있어야

    // 어퍼컷: 손목이 아래에서 위로 빠르게 올라온다
    private const float UppercutMinRise = 0.5f;     // 손목이 위로 이만큼 넘게 이동
    private const float UppercutEndHeight = 0.1f;   // 끝에 손목이 어깨보다 이만큼 위
    private const float UppercutForearmUp = 0.25f;  // 손목이 팔꿈치보다 이만큼 위 (아래팔이 세워짐)
    private const float UppercutMaxSideMove = 0.5f; // 옆으로는 이만큼까지만 (훅과 구분)

    private struct ArmSample
    {
      public long Timestamp;
      public Vector2 Wrist;       // x: 몸 안쪽 +, y: 위 +
      public float Length;        // 화면에 보이는 팔 길이 (위팔 + 아래팔)
      public float ElbowHeight;   // 자기 어깨 기준 팔꿈치 높이
      public float Forward;       // 주먹이 어깨보다 카메라에 가까운 정도 (깊이 모델 없으면 0)
    }

    private sealed class Arm
    {
      public readonly Queue<ArmSample> History = new Queue<ArmSample>();
      public long LastActionAt = -1;

      public void Reset()
      {
        History.Clear();
        LastActionAt = -1;
      }
    }

    private readonly Arm _leftArm = new Arm();
    private readonly Arm _rightArm = new Arm();

    private PoseAction EvaluateArm(PoseFrame frame, Arm arm, bool isLeft, long timestamp)
    {
      int shoulderJoint = isLeft ? BodyJoint.LeftShoulder : BodyJoint.RightShoulder;
      int elbowJoint = isLeft ? BodyJoint.LeftElbow : BodyJoint.RightElbow;
      int wristJoint = isLeft ? BodyJoint.LeftWrist : BodyJoint.RightWrist;
      // 잠깐 안 보여도 기록은 지우지 않는다 (오래된 기록은 아래에서 시간이 지나면 빠짐)
      if (!frame.IsVisible(elbowJoint, PunchMinScore) || !frame.IsVisible(wristJoint, PunchMinScore))
        return PoseAction.None;

      Vector2 shoulder = Body(frame, shoulderJoint);
      Vector2 elbow = Body(frame, elbowJoint);
      Vector2 wrist = Body(frame, wristJoint);
      float shoulderDepth = frame.Depth[shoulderJoint];

      var now = new ArmSample
      {
        Timestamp = timestamp,
        Wrist = new Vector2(isLeft ? wrist.x : -wrist.x, wrist.y),   // 왼팔은 오른쪽(+x)이 몸 안쪽
        Length = Vector2.Distance(shoulder, elbow) + Vector2.Distance(elbow, wrist),
        ElbowHeight = elbow.y - shoulder.y,
        Forward = shoulderDepth > 0f ? frame.Depth[wristJoint] / shoulderDepth - 1f : 0f,
      };
      float wristHeight = wrist.y - shoulder.y;

      while (arm.History.Count > 0 && timestamp - arm.History.Peek().Timestamp > PunchWindowMs)
        arm.History.Dequeue();

      PoseAction action = PoseAction.None;
      bool ready = arm.LastActionAt < 0 || timestamp - arm.LastActionAt >= PunchCooldownMs;
      if (ready) action = Detect(arm, now, wristHeight, isLeft);

      if (action != PoseAction.None)
      {
        arm.LastActionAt = timestamp;
        arm.History.Clear();
      }
      else
      {
        arm.History.Enqueue(now);
      }
      return action;
    }

    // 최근 기록과 지금을 비교해서 어퍼 → 훅 → 잽 순서로 확인
    private static PoseAction Detect(Arm arm, ArmSample now, float wristHeight, bool isLeft)
    {
      float elbowHeight = now.ElbowHeight;
      foreach (var before in arm.History)
      {
        Vector2 move = now.Wrist - before.Wrist;   // x: 안쪽으로 이동, y: 위로 이동

        bool uppercut = move.y >= UppercutMinRise && wristHeight >= UppercutEndHeight &&
                        wristHeight - elbowHeight >= UppercutForearmUp && Mathf.Abs(move.x) <= UppercutMaxSideMove;
        if (uppercut) return isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;

        bool hook = move.x >= HookMinSweep && now.Wrist.x >= HookEndInward &&
                    Mathf.Abs(move.y) <= HookMaxRise && elbowHeight >= HookMinElbowHeight;
        if (hook) return isLeft ? PoseAction.LeftHook : PoseAction.RightHook;

        bool forward = now.Forward - before.Forward >= JabDepthGain ||
                       now.Length <= before.Length * JabShrink ||
                       elbowHeight - before.ElbowHeight >= JabElbowRise;
        bool jab = forward && move.magnitude <= JabMaxWristMove && elbowHeight >= JabMinElbowHeight &&
                   wristHeight >= JabMinWristHeight && wristHeight <= JabMaxWristHeight;
        if (jab) return isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;
      }
      return PoseAction.None;
    }
  }
}
