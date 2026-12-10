using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 팔 하나의 잽 / 훅 / 어퍼컷 판정.
  // 방법: "0.35초 전 팔 모습"과 "지금 팔 모습"을 비교한다.
  // 위치는 몸 기준 좌표 (PoseFrame.Body): 어깨 가운데 = 0, 어깨너비 = 1, 위 = +.
  // 손목 x는 "몸 안쪽이 +"로 바꿔서 왼팔·오른팔을 같은 식으로 판정한다.
  public sealed class PunchDetector
  {
    private const float WindowSeconds = 0.35f;     // 이만큼 전 모습과 비교 (느린 움직임은 무시)
    private const float CooldownSeconds = 0.25f;   // 동작 하나 뒤 다음 동작을 받기까지
    private const float MinScore = 0.15f;          // 팔을 카메라 쪽으로 뻗으면 관절 점수가 떨어져서 낮게 받아 준다

    // 잽: 웹캠으론 앞뒤가 잘 안 보여서, 아래 신호 중 2개 이상 나오면 잽
    //   - 팔이 화면에서 짧아 보임 (카메라 쪽으로 뻗음)
    //   - 팔꿈치가 올라옴
    //   - 주먹이 앞으로 나옴 (깊이 모델이 있을 때)
    private const int JabMinSignals = 2;
    private const float JabShrink = 0.65f;          // 팔 길이가 전보다 이 비율 이하로 짧아 보이면
    private const float JabElbowRise = 0.3f;        // 팔꿈치가 이만큼 넘게 올라오면
    private const float JabDepthGain = 0.1f;        // 주먹이 어깨보다 가까운 정도가 이만큼 늘면 (0.1 = 10%)
    private const float JabMinForward = 0.05f;      // 깊이 모델이 있으면 주먹이 어깨보다 이만큼 앞에 있어야 함
    private const float JabMaxWristMove = 0.6f;     // 손목은 화면에서 조금만 움직여야 함 (훅·어퍼와 구분)
    private const float JabMinElbowHeight = -0.45f; // 팔꿈치가 너무 처져 있으면 아님
    private const float JabMinWristHeight = -0.6f;  // 손목이 어깨 근처 높이에 있어야 함
    private const float JabMaxWristHeight = 1.0f;

    // 훅: 손목이 옆에서 몸 안쪽으로 휘어 들어온다
    private const float HookMinSweep = 0.6f;        // 손목이 안쪽으로 이만큼 넘게 이동
    private const float HookEndInward = -0.3f;      // 끝에 손목이 몸 가운데 근처
    private const float HookMaxRise = 0.5f;         // 위아래로는 조금만 (어퍼와 구분)
    private const float HookMinElbowHeight = -0.4f; // 팔꿈치가 들려 있어야

    // 어퍼컷: 손목이 아래에서 위로 올라온다
    private const float UppercutMinRise = 0.5f;     // 손목이 위로 이만큼 넘게 이동
    private const float UppercutEndHeight = 0.1f;   // 끝에 손목이 어깨보다 위
    private const float UppercutForearmUp = 0.25f;  // 손목이 팔꿈치보다 이만큼 위 (아래팔이 세워짐)
    private const float UppercutMaxSideMove = 0.5f; // 옆으로는 조금만 (훅과 구분)

    // 한 순간의 팔 모습
    private struct ArmShot
    {
      public float Time;
      public Vector2 Wrist;       // x: 몸 안쪽 +, y: 위 +
      public float ElbowHeight;
      public float Length;        // 화면에 보이는 팔 길이 (위팔 + 아래팔)
      public float Forward;       // 주먹이 어깨보다 카메라에 가까운 정도 (깊이 모델 없으면 0)
    }

    private readonly bool _isLeft;
    private readonly Queue<ArmShot> _history = new Queue<ArmShot>();
    private float _readyTime;

    public PunchDetector(bool isLeft) => _isLeft = isLeft;

    public PoseAction Detect(PoseFrame frame, float time)
    {
      int shoulder = _isLeft ? BodyJoint.LeftShoulder : BodyJoint.RightShoulder;
      int elbow = _isLeft ? BodyJoint.LeftElbow : BodyJoint.RightElbow;
      int wrist = _isLeft ? BodyJoint.LeftWrist : BodyJoint.RightWrist;
      if (!frame.IsVisible(elbow, MinScore) || !frame.IsVisible(wrist, MinScore)) return PoseAction.None;

      // 지금 팔 모습 재기
      Vector2 shoulderPos = frame.Body(shoulder);
      Vector2 elbowPos = frame.Body(elbow);
      Vector2 wristPos = frame.Body(wrist);
      var now = new ArmShot
      {
        Time = time,
        Wrist = new Vector2(_isLeft ? wristPos.x : -wristPos.x, wristPos.y),
        ElbowHeight = elbowPos.y,
        Length = Vector2.Distance(shoulderPos, elbowPos) + Vector2.Distance(elbowPos, wristPos),
        Forward = frame.Depth[shoulder] > 0f ? frame.Depth[wrist] / frame.Depth[shoulder] - 1f : 0f,
      };

      // 0.35초보다 오래된 기록은 버린다 → 맨 앞 기록이 "0.35초 전 모습"
      while (_history.Count > 0 && time - _history.Peek().Time > WindowSeconds)
        _history.Dequeue();

      PoseAction action = PoseAction.None;
      if (time >= _readyTime && _history.Count > 0)
        action = Compare(_history.Peek(), now, frame.Depth[shoulder] > 0f);

      if (action != PoseAction.None)
      {
        _readyTime = time + CooldownSeconds;
        _history.Clear();
      }
      else
      {
        _history.Enqueue(now);
      }
      return action;
    }

    // 전 모습과 지금 모습을 비교해서 어퍼 → 훅 → 잽 순서로 확인
    private PoseAction Compare(ArmShot before, ArmShot now, bool hasDepth)
    {
      Vector2 move = now.Wrist - before.Wrist;

      bool uppercut = move.y >= UppercutMinRise &&
                      now.Wrist.y >= UppercutEndHeight &&
                      now.Wrist.y - now.ElbowHeight >= UppercutForearmUp &&
                      Mathf.Abs(move.x) <= UppercutMaxSideMove;
      if (uppercut) return _isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;

      bool hook = move.x >= HookMinSweep &&
                  now.Wrist.x >= HookEndInward &&
                  Mathf.Abs(move.y) <= HookMaxRise &&
                  now.ElbowHeight >= HookMinElbowHeight;
      if (hook) return _isLeft ? PoseAction.LeftHook : PoseAction.RightHook;

      int signals = 0;
      if (now.Length <= before.Length * JabShrink) signals++;
      if (now.ElbowHeight - before.ElbowHeight >= JabElbowRise) signals++;
      if (now.Forward - before.Forward >= JabDepthGain) signals++;

      bool jab = signals >= JabMinSignals &&
                 (!hasDepth || now.Forward >= JabMinForward) &&
                 move.magnitude <= JabMaxWristMove &&
                 now.ElbowHeight >= JabMinElbowHeight &&
                 now.Wrist.y >= JabMinWristHeight && now.Wrist.y <= JabMaxWristHeight;
      if (jab) return _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;

      return PoseAction.None;
    }
  }
}
