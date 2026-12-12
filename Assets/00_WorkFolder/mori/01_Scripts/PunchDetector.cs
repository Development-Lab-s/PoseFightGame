using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 팔 하나의 잽 / 훅 / 어퍼컷 판정.
  // 방법: 최근 0.35초 동안의 팔 모습을 모아 두고, "그동안 가장 낮았던 / 가장 바깥이던 / 가장 길던 순간"과 지금을 비교한다.
  // 위치는 몸 기준 좌표 (PoseFrame.Body): 어깨 가운데 = 0, 어깨너비 = 1, 위 = +.
  // x는 "몸 안쪽이 +"로 바꿔서 왼팔·오른팔을 같은 식으로 판정한다.
  //
  // 세 펀치는 "아래팔(팔꿈치 → 손목)"이 화면에서 어떻게 보이는지로 구분된다.
  //   잽   : 주먹을 카메라 쪽으로 뻗음 → 아래팔이 짧아 보임
  //   훅   : 팔꿈치를 어깨 높이로 들고 옆에서 휘둘러 들어옴 → 아래팔이 옆으로 길게 누움
  //   어퍼 : 아래에서 위로 올려침 → 아래팔이 세워짐
  public sealed class PunchDetector
  {
    private const float WindowSeconds = 0.35f;     // 이만큼 전까지의 모습과 비교 (느린 움직임은 무시)
    private const float CooldownSeconds = 0.25f;   // 동작 하나 뒤 다음 동작을 받기까지
    private const float MinScore = 0.15f;          // 팔을 카메라 쪽으로 뻗으면 관절 점수가 떨어져서 낮게 받아 준다

    // 잽: 아래 신호 중 2개 이상 + 지금 아래팔이 짧게 보이고 팔꿈치가 옆으로 안 벌어져야 잽
    //   - 아래팔이 전보다 짧아 보임
    //   - 팔꿈치가 올라옴
    //   - 주먹이 앞으로 나옴 (깊이 모델이 있을 때)
    private const int JabMinSignals = 2;
    private const float JabForearmShrink = 0.6f;    // 아래팔이 가장 길던 때의 이 비율 이하로 짧아 보이면
    private const float JabMaxForearm = 0.4f;       // 지금 아래팔 길이가 이 이하 (훅 · 어퍼는 이보다 길다)
    private const float JabElbowRise = 0.2f;        // 팔꿈치가 가장 낮던 때보다 이만큼 넘게 올라오면
    private const float JabDepthGain = 0.1f;        // 주먹이 어깨보다 가까운 정도가 이만큼 늘면 (0.1 = 10%)
    private const float JabMinForward = 0.05f;      // 깊이 모델이 있으면 주먹이 어깨보다 이만큼 앞에 있어야 함
    private const float JabMaxWristMove = 0.7f;     // 손목은 화면에서 조금만 움직여야 함
    private const float JabMaxOutwardMove = 0.4f;   // 손목이 바깥으로 크게 빠지면 훅 준비 동작
    private const float JabMaxElbowOut = 0.2f;      // 팔꿈치가 어깨보다 바깥으로 벌어지면 훅 준비 동작
    private const float JabMinElbowHeight = -0.5f;  // 팔꿈치가 너무 처져 있으면 아님
    private const float JabMinWristHeight = -0.6f;  // 손목이 어깨 근처 높이에 있어야 함
    private const float JabMaxWristHeight = 1.0f;

    // 훅: 팔꿈치가 어깨 높이 + 아래팔이 몸 안쪽으로 길게 누움 + 손목이 안쪽으로 들어오는 중
    private const float HookMinElbowHeight = -0.25f; // 팔꿈치가 어깨 근처까지 들려 있어야
    private const float HookMinForearmSide = 0.45f;  // 아래팔이 몸 안쪽으로 이만큼 넘게 누워 있어야
    private const float HookMaxForearmTilt = 0.6f;   // 아래팔 기울기 (위아래 / 옆) 가 이 이하 = 거의 수평
    private const float HookMinSweep = 0.15f;        // 손목이 가장 바깥이던 때보다 안쪽으로 이만큼 들어옴
    private const float HookMaxRise = 0.5f;          // 위아래로는 조금만 (어퍼와 구분)

    // 어퍼컷: 손목이 아래에서 위로 올라온다
    private const float UppercutMinRise = 0.5f;     // 손목이 가장 낮던 때보다 이만큼 넘게 올라옴
    private const float UppercutEndHeight = 0.1f;   // 끝에 손목이 어깨보다 위
    private const float UppercutForearmUp = 0.25f;  // 손목이 팔꿈치보다 이만큼 위 (아래팔이 세워짐)
    private const float UppercutMaxSideMove = 0.5f; // 옆으로는 조금만 (훅과 구분)

    // 한 순간의 팔 모습
    private struct ArmShot
    {
      public float Time;
      public Vector2 Wrist;       // x: 몸 안쪽 +, y: 위 +
      public Vector2 Forearm;     // 팔꿈치 → 손목 (x: 몸 안쪽 +)
      public float ElbowHeight;
      public float ElbowOut;      // 팔꿈치가 자기 어깨보다 바깥으로 나간 정도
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
      float inward = _isLeft ? 1f : -1f;   // 왼팔은 +x가 몸 안쪽, 오른팔은 -x가 몸 안쪽
      var now = new ArmShot
      {
        Time = time,
        Wrist = new Vector2(wristPos.x * inward, wristPos.y),
        Forearm = new Vector2((wristPos.x - elbowPos.x) * inward, wristPos.y - elbowPos.y),
        ElbowHeight = elbowPos.y,
        ElbowOut = (shoulderPos.x - elbowPos.x) * inward,
        Forward = frame.Depth[shoulder] > 0f ? frame.Depth[wrist] / frame.Depth[shoulder] - 1f : 0f,
      };

      // 0.35초보다 오래된 기록은 버린다
      while (_history.Count > 0 && time - _history.Peek().Time > WindowSeconds)
        _history.Dequeue();

      PoseAction action = PoseAction.None;
      if (time >= _readyTime && _history.Count > 0)
        action = Compare(now, frame.Depth[shoulder] > 0f);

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

    // 최근 기록과 지금 모습을 비교해서 어퍼 → 훅 → 잽 순서로 확인
    private PoseAction Compare(ArmShot now, bool hasDepth)
    {
      // 최근 0.35초 동안의 기준값들
      ArmShot first = _history.Peek();
      float lowestWrist = float.MaxValue, outermostWrist = float.MaxValue, innermostWrist = float.MinValue;
      float longestForearm = 0f, lowestElbow = float.MaxValue, leastForward = float.MaxValue;
      foreach (ArmShot past in _history)
      {
        lowestWrist = Mathf.Min(lowestWrist, past.Wrist.y);
        outermostWrist = Mathf.Min(outermostWrist, past.Wrist.x);
        innermostWrist = Mathf.Max(innermostWrist, past.Wrist.x);
        longestForearm = Mathf.Max(longestForearm, past.Forearm.magnitude);
        lowestElbow = Mathf.Min(lowestElbow, past.ElbowHeight);
        leastForward = Mathf.Min(leastForward, past.Forward);
      }
      Vector2 move = now.Wrist - first.Wrist;
      float forearm = now.Forearm.magnitude;

      bool uppercut = now.Wrist.y - lowestWrist >= UppercutMinRise &&
                      now.Wrist.y >= UppercutEndHeight &&
                      now.Forearm.y >= UppercutForearmUp &&
                      Mathf.Abs(move.x) <= UppercutMaxSideMove;
      if (uppercut) return _isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;

      bool hook = now.ElbowHeight >= HookMinElbowHeight &&
                  now.Forearm.x >= HookMinForearmSide &&
                  Mathf.Abs(now.Forearm.y) <= now.Forearm.x * HookMaxForearmTilt &&
                  now.Wrist.x - outermostWrist >= HookMinSweep &&
                  Mathf.Abs(move.y) <= HookMaxRise;
      if (hook) return _isLeft ? PoseAction.LeftHook : PoseAction.RightHook;

      int signals = 0;
      if (forearm <= longestForearm * JabForearmShrink) signals++;
      if (now.ElbowHeight - lowestElbow >= JabElbowRise) signals++;
      if (now.Forward - leastForward >= JabDepthGain) signals++;

      bool jab = signals >= JabMinSignals &&
                 forearm <= JabMaxForearm &&
                 (!hasDepth || now.Forward >= JabMinForward) &&
                 move.magnitude <= JabMaxWristMove &&
                 now.Wrist.x - innermostWrist >= -JabMaxOutwardMove &&
                 now.ElbowOut <= JabMaxElbowOut &&
                 now.ElbowHeight >= JabMinElbowHeight &&
                 now.Wrist.y >= JabMinWristHeight && now.Wrist.y <= JabMaxWristHeight;
      if (jab) return _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;

      return PoseAction.None;
    }
  }
}
