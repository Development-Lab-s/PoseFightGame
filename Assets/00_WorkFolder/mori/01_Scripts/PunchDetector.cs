using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 팔 하나 잽 / 훅 / 어퍼 판정
  // 최근 0.35초 동안 팔 모습을 모아 두고 지금이랑 비교함
  // 아래팔(팔꿈치~손목)이 화면에 어떻게 보이는지로 구분
  //   잽: 카메라 쪽으로 뻗어서 짧아 보임
  //   훅: 옆으로 눕혀서 휘두름
  //   어퍼: 세워서 올려침
  // x는 몸 안쪽이 + 가 되게 바꿔서 왼팔 오른팔 같은 식으로 씀
  public class PunchDetector
  {
    const float Window = 0.35f;
    const float Cooldown = 0.25f;
    const float MinScore = 0.15f;   // 팔 뻗으면 점수가 떨어져서 낮게 잡음

    // 잽
    const float JabWait = 0.1f;            // 잽은 이만큼 기다렸다 확정 (그 사이 훅/어퍼 나오면 그걸로)
    const float JabShrink = 0.7f;          // 아래팔이 제일 길 때보다 이 비율 이하로 짧아지면
    const float JabElbowRise = 0.2f;       // 팔꿈치가 제일 낮을 때보다 이만큼 올라오면
    const float JabMaxForearm = 0.55f;     // 지금 아래팔 길이
    const float JabMaxMove = 0.8f;         // 손목은 많이 안 움직임
    const float JabMaxOutward = 0.4f;      // 손목이 바깥으로 빠지면 훅 준비
    const float JabMaxElbowOut = 0.3f;     // 팔꿈치가 옆으로 벌어지면 훅 준비
    const float JabMinElbowY = -0.6f;
    const float JabMinWristY = -0.6f;
    const float JabMaxWristY = 1f;

    // 훅
    const float HookMinElbowY = -0.7f;
    const float HookMinSide = 0.3f;        // 아래팔이 안쪽으로 이만큼 누워 있어야
    const float HookMaxTilt = 0.8f;        // 위아래 / 옆 비율. 작을수록 수평
    const float HookMinSweep = 0.3f;       // 제일 바깥이던 데서 안쪽으로 들어온 거리
    const float HookMaxRise = 0.5f;

    // 어퍼
    const float UpperMinRise = 0.5f;       // 제일 낮던 데서 올라온 거리
    const float UpperEndY = 0.1f;          // 끝에 손목이 어깨보다 위
    const float UpperForearmUp = 0.25f;    // 손목이 팔꿈치보다 이만큼 위
    const float UpperMaxSide = 0.5f;

    struct Shot
    {
      public float time;
      public Vector2 wrist;
      public Vector2 forearm;   // 팔꿈치 -> 손목
      public float elbowY;
      public float elbowOut;    // 팔꿈치가 어깨보다 바깥으로 나간 정도
    }

    bool _isLeft;
    Queue<Shot> _history = new Queue<Shot>();
    float _readyTime;
    float _jabTime = -1f;

    public PunchDetector(bool isLeft)
    {
      _isLeft = isLeft;
    }

    public PoseAction Detect(PoseFrame frame, float time)
    {
      int shoulder = _isLeft ? BodyJoint.LeftShoulder : BodyJoint.RightShoulder;
      int elbow = _isLeft ? BodyJoint.LeftElbow : BodyJoint.RightElbow;
      int wrist = _isLeft ? BodyJoint.LeftWrist : BodyJoint.RightWrist;
      if (!frame.IsVisible(elbow, MinScore) || !frame.IsVisible(wrist, MinScore)) return PoseAction.None;

      Vector2 s = frame.Body(shoulder);
      Vector2 e = frame.Body(elbow);
      Vector2 w = frame.Body(wrist);
      float inside = _isLeft ? 1f : -1f;

      Shot now = new Shot();
      now.time = time;
      now.wrist = new Vector2(w.x * inside, w.y);
      now.forearm = new Vector2((w.x - e.x) * inside, w.y - e.y);
      now.elbowY = e.y;
      now.elbowOut = (s.x - e.x) * inside;

      while (_history.Count > 0 && time - _history.Peek().time > Window)
        _history.Dequeue();

      PoseAction action = PoseAction.None;
      if (time >= _readyTime && _history.Count > 0)
        action = Compare(now);

      // 잽은 바로 안 내보내고 잠깐 기다림. 팔꿈치 벌어지면 훅 준비였던 거라 취소
      PoseAction jab = _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;
      if (action == jab)
      {
        if (_jabTime < 0f) _jabTime = time;
        action = PoseAction.None;
      }
      if (now.elbowOut > JabMaxElbowOut) _jabTime = -1f;
      if (action == PoseAction.None && _jabTime >= 0f && time - _jabTime >= JabWait) action = jab;

      if (action == PoseAction.None)
      {
        _history.Enqueue(now);
        return action;
      }

      _jabTime = -1f;
      _readyTime = time + Cooldown;
      _history.Clear();
      return action;
    }

    PoseAction Compare(Shot now)
    {
      // 최근 0.35초 중에 제일 낮고 / 바깥이고 / 안쪽이고 / 길던 값
      Shot first = _history.Peek();
      float lowestWrist = 999f, outerWrist = 999f, innerWrist = -999f;
      float longestForearm = 0f, lowestElbow = 999f;
      foreach (Shot p in _history)
      {
        lowestWrist = Mathf.Min(lowestWrist, p.wrist.y);
        outerWrist = Mathf.Min(outerWrist, p.wrist.x);
        innerWrist = Mathf.Max(innerWrist, p.wrist.x);
        longestForearm = Mathf.Max(longestForearm, p.forearm.magnitude);
        lowestElbow = Mathf.Min(lowestElbow, p.elbowY);
      }
      Vector2 move = now.wrist - first.wrist;
      float forearm = now.forearm.magnitude;

      if (now.wrist.y - lowestWrist >= UpperMinRise &&
          now.wrist.y >= UpperEndY &&
          now.forearm.y >= UpperForearmUp &&
          Mathf.Abs(move.x) <= UpperMaxSide)
        return _isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;

      if (now.elbowY >= HookMinElbowY &&
          now.forearm.x >= HookMinSide &&
          Mathf.Abs(now.forearm.y) <= now.forearm.x * HookMaxTilt &&
          now.wrist.x - outerWrist >= HookMinSweep &&
          Mathf.Abs(move.y) <= HookMaxRise)
        return _isLeft ? PoseAction.LeftHook : PoseAction.RightHook;

      bool shrink = forearm <= longestForearm * JabShrink;
      bool elbowUp = now.elbowY - lowestElbow >= JabElbowRise;
      if ((shrink || elbowUp) &&
          forearm <= JabMaxForearm &&
          move.magnitude <= JabMaxMove &&
          now.wrist.x - innerWrist >= -JabMaxOutward &&
          now.elbowOut <= JabMaxElbowOut &&
          now.elbowY >= JabMinElbowY &&
          now.wrist.y >= JabMinWristY && now.wrist.y <= JabMaxWristY)
        return _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;

      return PoseAction.None;
    }
  }
}
