using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 선택 화면용. 팔을 옆으로 크게 휘두르면 -1(왼쪽) / 1(오른쪽)
  // 0.35초 전 손목이랑 지금 손목을 비교
  public class SwipeDetector
  {
    const float Window = 0.35f;
    const float SwipeDistance = 0.9f;   // 어깨너비 기준
    const float Flatness = 1.5f;        // 옆으로 움직인 게 위아래보다 이 배 이상
    const float Cooldown = 0.5f;
    const float BackCooldown = 1f;      // 휘두른 팔 되돌리는 건 무시하려고 반대 방향은 더 기다림

    Queue<(float time, Vector2 left, Vector2 right)> _history = new Queue<(float, Vector2, Vector2)>();
    float _readyTime, _backReadyTime;
    int _last;

    public int Detect(PoseFrame frame, float time)
    {
      if (!frame.IsVisible(BodyJoint.LeftWrist) || !frame.IsVisible(BodyJoint.RightWrist))
      {
        _history.Clear();
        return 0;
      }

      Vector2 left = frame.Body(BodyJoint.LeftWrist);
      Vector2 right = frame.Body(BodyJoint.RightWrist);
      while (_history.Count > 0 && time - _history.Peek().time > Window)
        _history.Dequeue();

      int swipe = 0;
      if (time >= _readyTime && _history.Count > 0)
      {
        var before = _history.Peek();
        swipe = Direction(left - before.left);
        if (swipe == 0) swipe = Direction(right - before.right);
        if (swipe == -_last && time < _backReadyTime) swipe = 0;
      }

      if (swipe == 0)
      {
        _history.Enqueue((time, left, right));
        return 0;
      }

      _readyTime = time + Cooldown;
      _backReadyTime = time + BackCooldown;
      _last = swipe;
      _history.Clear();
      return swipe;
    }

    static int Direction(Vector2 move)
    {
      if (Mathf.Abs(move.x) < SwipeDistance || Mathf.Abs(move.x) < Mathf.Abs(move.y) * Flatness) return 0;
      return move.x > 0f ? 1 : -1;
    }
  }
}
