using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 팔 하나 펀치 판정
  // 1) 팔이 짧은 시간에 크게 움직였나 (손목, 팔꿈치 위치랑 팔 길이가 바뀐 양을 다 더해서 봄)
  // 2) 움직이기 시작하면 동작이 끝날 때까지 (SettleTime) 지켜보고 종류 구분 (Classify)
  //    (시작하자마자 정하면 손을 아래에서 올려 치는 잽 / 훅이 다 어퍼로 잡혔음)
  //   훅: 손목이 바깥으로 크게 휘둘러지거나, 팔꿈치가 어깨 바깥으로 벌어짐
  //   잽: 팔을 카메라 쪽으로 뻗어서 아래팔이 짧아 보임 (가운데로 찌르는 잽도)
  //   어퍼: 손목이 위로 크게
  //   나머지는 잽
  // 거리는 어깨너비 기준이라 카메라랑 멀든 가깝든 같은 값
  public class PunchDetector
  {
    const float Window = 0.2f;        // 이 시간 안에
    const float MinChange = 1.0f;     // 팔이 이만큼 바뀌면 펀치 (로그상 가만히 있을 때 흔들림이 0.7~0.9까지 나와서 올림)
    const float MaxChange = 4f;       // 이보다 크면 인식이 튄 거라 무시 (시작할 때 185 같은 값이 나옴)
    const float ElbowWeight = 0.5f;   // 팔꿈치 움직임은 반만 셈 (몸 돌릴 때도 같이 움직여서)
    const float MaxDrop = 0.25f;      // 손목이 이 이상 내려간 건 팔 내리는 거라 펀치 아님
    const float Cooldown = 0.2f;      // 펀치 한 번 뒤 팔 되돌리는 동작은 무시
    const float MinScore = 0.15f;     // 팔 뻗으면 점수가 떨어져서 낮게 잡음
    const float SettleTime = 0.15f;   // 움직이기 시작하고 이만큼 더 지켜본 뒤 종류를 정함
    const float UpperMinRise = 0.55f;    // 손목이 이만큼 올라가면 어퍼 (로그: 어퍼 0.8~2.3)
    const float HookMinElbowOut = 0.3f;  // 팔꿈치가 어깨보다 이만큼 바깥이면 훅
    const float HookMinOutward = 0.45f;  // 손목이 바깥으로 이만큼 가면 훅일 수도 있음
    const float HookSureOutward = 0.8f;  // 이만큼 가면 확실히 훅 (로그: 훅 대부분 0.8~1.7, 옆으로 샌 잽이 0.51~0.70 → 그 사이는 잽이랑 훅 둘 다)
    const float JabShrink = 0.8f;        // 올려 친 펀치인데 아래팔이 제일 길 때의 이 비율보다 짧아 보이면 잽일 수도 있음
                                         // (로그: 아래에서 올려 친 잽 0.16~0.76, 어퍼 0.16~1.0 → 0.8 아래는 구분 못 함)
    const float ForearmForget = 0.2f;    // 제일 길던 아래팔 길이를 1초에 이 비율만큼 잊음 (자세 바뀌어도 따라가게)
    const float ClearJabShrink = 0.6f;   // 메뉴 결정은 아래팔이 이 비율보다 짧아 보이는 확실한 잽만 (손만 살짝 올려도 잽이 돼서 선택씬이 넘어갔음)

    public bool ClearJab { get; private set; }   // 이번 프레임에 확실한 잽이 나왔나

    struct Shot
    {
      public float time;
      public Vector2 shoulder, elbow, wrist;
    }

    bool _isLeft;
    Queue<Shot> _raw = new Queue<Shot>();       // 최근 3프레임 원래 값 (한 프레임만 튀는 점 걸러내려고)
    Queue<Shot> _history = new Queue<Shot>();   // 걸러낸 값
    float _readyTime;
    float _longestForearm;   // 최근에 제일 길게 보인 아래팔 길이
    float _lastTime;

    // 지금 움직이는 중인 펀치 (시작한 순간부터 제일 멀리 간 값들)
    bool _moving;
    Shot _start;
    float _moveTime;
    float _rise, _outward, _elbowOut;

    public PunchDetector(bool isLeft)
    {
      _isLeft = isLeft;
    }

    public PoseAction Detect(PoseFrame frame, float time)
    {
      int shoulder = _isLeft ? BodyJoint.LeftShoulder : BodyJoint.RightShoulder;
      int elbow = _isLeft ? BodyJoint.LeftElbow : BodyJoint.RightElbow;
      int wrist = _isLeft ? BodyJoint.LeftWrist : BodyJoint.RightWrist;
      ClearJab = false;

      // 팔이 안 보이거나 방금 쳤으면 기록 안 함 (되돌리는 동작이 다음 펀치로 잡히지 않게)
      if (time < _readyTime || !frame.IsVisible(elbow, MinScore) || !frame.IsVisible(wrist, MinScore))
      {
        _raw.Clear();
        _history.Clear();
        // 치는 중에 팔이 안 보이게 됨 = 카메라 쪽으로 뻗어서 가려진 것. 잽으로 봄
        if (_moving && time >= _readyTime) return Finish(time, _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch);
        _moving = false;
        return PoseAction.None;
      }

      Shot raw = new Shot();
      raw.time = time;
      raw.shoulder = frame.Body(shoulder);
      raw.elbow = frame.Body(elbow);
      raw.wrist = frame.Body(wrist);
      _raw.Enqueue(raw);
      if (_raw.Count > 3) _raw.Dequeue();
      if (_raw.Count < 3) return PoseAction.None;

      // 최근 3프레임의 가운데 값만 씀. 한 프레임만 휙 튄 점은 무시됨
      Shot[] r = _raw.ToArray();
      Shot now = new Shot();
      now.time = time;
      now.shoulder = Middle(r[0].shoulder, r[1].shoulder, r[2].shoulder);
      now.elbow = Middle(r[0].elbow, r[1].elbow, r[2].elbow);
      now.wrist = Middle(r[0].wrist, r[1].wrist, r[2].wrist);

      // 아래팔이 제일 길게 보인 길이 (잽은 이것보다 확 짧아 보임)
      _longestForearm = Mathf.Max(Forearm(now), _longestForearm - _longestForearm * ForearmForget * (time - _lastTime));
      _lastTime = time;

      // 치는 중: 끝날 때까지 제일 멀리 간 값을 모았다가 종류 정함
      if (_moving)
      {
        Track(now);
        if (time - _moveTime < SettleTime) return PoseAction.None;
        return Finish(time, Classify(now));
      }

      while (_history.Count > 0 && time - _history.Peek().time > Window)
        _history.Dequeue();

      // 최근 0.2초 중 지금이랑 제일 많이 다른 순간
      float change = 0f;
      Shot from = now;   // 움직이기 시작한 순간
      foreach (Shot p in _history)
      {
        if (now.wrist.y < p.wrist.y - MaxDrop) continue;
        float c = (now.wrist - p.wrist).magnitude
                + (now.elbow - p.elbow).magnitude * ElbowWeight
                + Mathf.Abs(Forearm(now) - Forearm(p))
                + Mathf.Abs(UpperArm(now) - UpperArm(p));
        if (c > change)
        {
          change = c;
          from = p;
        }
      }

      if (change < MinChange || change > MaxChange)
      {
        _history.Enqueue(now);
        return PoseAction.None;
      }

      // 움직이기 시작함. 바로 정하지 않고 SettleTime 동안 더 봄
      _moving = true;
      _start = from;
      _moveTime = time;
      _rise = _outward = _elbowOut = float.MinValue;
      Track(now);
      return PoseAction.None;
    }

    // 화면 좌표에서 왼팔은 + 쪽, 오른팔은 - 쪽에 있음 (로그로 확인). 몸 바깥쪽이 + 가 되게 곱하는 값
    float Outside => _isLeft ? 1f : -1f;

    // 시작한 순간부터 손목이 제일 높이 / 제일 바깥으로 간 거리, 팔꿈치가 제일 벌어진 거리
    void Track(Shot now)
    {
      _rise = Mathf.Max(_rise, now.wrist.y - _start.wrist.y);
      _outward = Mathf.Max(_outward, (now.wrist.x - _start.wrist.x) * Outside);
      _elbowOut = Mathf.Max(_elbowOut, (now.elbow.x - now.shoulder.x) * Outside);
    }

    PoseAction Classify(Shot now)
    {
      float shrink = _longestForearm > 0f ? Forearm(now) / _longestForearm : 1f;   // 1 다 보임 ~ 0 카메라 쪽으로 다 뻗음

      PoseAction jab = _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;
      PoseAction hook = _isLeft ? PoseAction.LeftHook : PoseAction.RightHook;
      PoseAction uppercut = _isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;

      PoseAction punch;
      if (_outward >= HookSureOutward || _elbowOut >= HookMinElbowOut) punch = hook;
      else if (_outward >= HookMinOutward) punch = jab | hook;   // 옆으로 조금 샌 잽이랑 작은 훅은 똑같이 보여서 둘 다
      else if (_rise < UpperMinRise) punch = jab;
      else if (shrink <= JabShrink) punch = jab | uppercut;   // 아래에서 올려 친 잽이랑 어퍼는 웹캠에서 똑같이 보여서 둘 다 (노트가 맞는 쪽만 받음)
      else punch = uppercut;
      ClearJab = punch == jab && shrink <= ClearJabShrink;

      // 기준값 맞출 때 보려고: 종류 / 바깥 / 위 / 팔꿈치 바깥 / 아래팔 보이는 비율 / 시간
      Debug.Log($"[Punch] {(_isLeft ? "L" : "R")} {punch} out={_outward:0.00} up={_rise:0.00} elbowOut={_elbowOut:0.00} shrink={shrink:0.00} t={Time.unscaledTime:0.00}");
      return punch;
    }

    PoseAction Finish(float time, PoseAction punch)
    {
      _moving = false;
      _readyTime = time + Cooldown;
      _history.Clear();
      return punch;
    }

    // 화면에 보이는 아래팔 / 윗팔 길이 (잽은 카메라 쪽으로 뻗어서 짧아 보임)
    static float Forearm(Shot s) => (s.wrist - s.elbow).magnitude;
    static float UpperArm(Shot s) => (s.elbow - s.shoulder).magnitude;

    // 세 값 중 가운데
    static Vector2 Middle(Vector2 a, Vector2 b, Vector2 c) => new Vector2(Middle(a.x, b.x, c.x), Middle(a.y, b.y, c.y));
    static float Middle(float a, float b, float c) => Mathf.Max(Mathf.Min(a, b), Mathf.Min(Mathf.Max(a, b), c));
  }
}
