using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  public class PunchDetector
  {
    const float Window = 0.2f;
    const float MinChange = 1.0f;
    const float MaxChange = 4f;
    const float ElbowWeight = 0.5f;
    const float MaxDrop = 0.25f;
    const float Cooldown = 0.2f;
    const float MinScore = 0.15f;
    const float SettleTime = 0.15f;
    const float UpperMinRise = 0.55f;
    const float HookMinElbowOut = 0.3f;
    const float HookMinOutward = 0.45f;
    const float HookSureOutward = 0.8f;
    const float JabShrink = 0.8f;
    const float ForearmForget = 0.2f;
    const float ClearJabShrink = 0.6f;

    public bool ClearJab { get; private set; }

    struct Shot
    {
      public float time;
      public Vector2 shoulder, elbow, wrist;
    }

    bool _isLeft;
    Queue<Shot> _raw = new Queue<Shot>();
    Queue<Shot> _history = new Queue<Shot>();
    float _readyTime;
    float _longestForearm;
    float _lastTime;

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

      if (time < _readyTime || !frame.IsVisible(elbow, MinScore) || !frame.IsVisible(wrist, MinScore))
      {
        _raw.Clear();
        _history.Clear();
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

      Shot[] r = _raw.ToArray();
      Shot now = new Shot();
      now.time = time;
      now.shoulder = Middle(r[0].shoulder, r[1].shoulder, r[2].shoulder);
      now.elbow = Middle(r[0].elbow, r[1].elbow, r[2].elbow);
      now.wrist = Middle(r[0].wrist, r[1].wrist, r[2].wrist);

      _longestForearm = Mathf.Max(Forearm(now), _longestForearm - _longestForearm * ForearmForget * (time - _lastTime));
      _lastTime = time;

      if (_moving)
      {
        Track(now);
        if (time - _moveTime < SettleTime) return PoseAction.None;
        return Finish(time, Classify(now));
      }

      while (_history.Count > 0 && time - _history.Peek().time > Window)
        _history.Dequeue();

      float change = 0f;
      Shot from = now;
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

      _moving = true;
      _start = from;
      _moveTime = time;
      _rise = _outward = _elbowOut = float.MinValue;
      Track(now);
      return PoseAction.None;
    }

    float Outside => _isLeft ? 1f : -1f;

    void Track(Shot now)
    {
      _rise = Mathf.Max(_rise, now.wrist.y - _start.wrist.y);
      _outward = Mathf.Max(_outward, (now.wrist.x - _start.wrist.x) * Outside);
      _elbowOut = Mathf.Max(_elbowOut, (now.elbow.x - now.shoulder.x) * Outside);
    }

    PoseAction Classify(Shot now)
    {
      float shrink = _longestForearm > 0f ? Forearm(now) / _longestForearm : 1f;

      PoseAction jab = _isLeft ? PoseAction.LeftPunch : PoseAction.RightPunch;
      PoseAction hook = _isLeft ? PoseAction.LeftHook : PoseAction.RightHook;
      PoseAction uppercut = _isLeft ? PoseAction.LeftUppercut : PoseAction.RightUppercut;

      PoseAction punch;
      if (_outward >= HookSureOutward || _elbowOut >= HookMinElbowOut) punch = hook;
      else if (_outward >= HookMinOutward) punch = jab | hook;
      else if (_rise < UpperMinRise) punch = jab;
      else if (shrink <= JabShrink) punch = jab | uppercut;
      else punch = uppercut;
      ClearJab = punch == jab && shrink <= ClearJabShrink;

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

    static float Forearm(Shot s) => (s.wrist - s.elbow).magnitude;
    static float UpperArm(Shot s) => (s.elbow - s.shoulder).magnitude;

    static Vector2 Middle(Vector2 a, Vector2 b, Vector2 c) => new Vector2(Middle(a.x, b.x, c.x), Middle(a.y, b.y, c.y));
    static float Middle(float a, float b, float c) => Mathf.Max(Mathf.Min(a, b), Mathf.Min(Mathf.Max(a, b), c));
  }
}
