using System.Collections.Generic;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 선택 화면용: 팔을 옆으로 크게 휘두르면 -1(왼쪽) / +1(오른쪽).
  // PunchDetector처럼 "0.35초 전 손목"과 "지금 손목"을 비교한다. 좌표는 몸 기준 (오른쪽 +, 위 +).
  public sealed class SwipeDetector
  {
    private const float WindowSeconds = 0.35f;
    private const float SwipeDistance = 0.9f;          // 손목이 옆으로 어깨너비의 이만큼 움직이면 스와이프
    private const float SwipeFlatness = 1.5f;          // 옆 움직임이 위아래 움직임의 이 배 이상 (손 들기 제외)
    private const float CooldownSeconds = 0.5f;        // 다음 스와이프 받기까지
    private const float ReturnCooldownSeconds = 1f;    // 반대 방향은 이만큼 뒤에 받음 (팔 되돌리는 동작 무시)

    private struct WristShot
    {
      public float Time;
      public Vector2 Left, Right;
    }

    private readonly Queue<WristShot> _history = new Queue<WristShot>();
    private float _readyTime, _returnReadyTime;
    private int _lastSwipe;

    public int Detect(PoseFrame frame, float time)
    {
      if (!frame.IsVisible(BodyJoint.LeftWrist) || !frame.IsVisible(BodyJoint.RightWrist))
      {
        _history.Clear();
        return 0;
      }

      var now = new WristShot { Time = time, Left = frame.Body(BodyJoint.LeftWrist), Right = frame.Body(BodyJoint.RightWrist) };
      while (_history.Count > 0 && time - _history.Peek().Time > WindowSeconds)
        _history.Dequeue();

      int swipe = 0;
      if (time >= _readyTime && _history.Count > 0)
      {
        WristShot before = _history.Peek();
        swipe = Direction(now.Left - before.Left);
        if (swipe == 0) swipe = Direction(now.Right - before.Right);
        if (swipe == -_lastSwipe && time < _returnReadyTime) swipe = 0;   // 방금 휘두른 팔을 되돌리는 중
      }

      if (swipe != 0)
      {
        _readyTime = time + CooldownSeconds;
        _returnReadyTime = time + ReturnCooldownSeconds;
        _lastSwipe = swipe;
        _history.Clear();
      }
      else
      {
        _history.Enqueue(now);
      }
      return swipe;
    }

    // 손목이 옆으로 크게 움직였으면 그 방향
    private static int Direction(Vector2 move)
    {
      bool sideways = Mathf.Abs(move.x) >= SwipeDistance && Mathf.Abs(move.x) >= Mathf.Abs(move.y) * SwipeFlatness;
      if (!sideways) return 0;
      return move.x > 0f ? 1 : -1;
    }
  }
}
