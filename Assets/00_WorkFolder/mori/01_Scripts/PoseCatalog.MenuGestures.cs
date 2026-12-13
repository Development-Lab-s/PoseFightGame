using System;
using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 메뉴(선택씬)용 제스처. 캘리브레이션 없이 바로 동작한다.
  // - 팔을 옆으로 휘두르면 MenuSwiped(-1 왼쪽 / +1 오른쪽)
  // - 주먹을 카메라 쪽으로 지르면 MenuPunched
  // 웹캠 화면 좌표만 쓴다. 좌우는 플레이어 몸 기준. 길이는 전부 어깨너비 단위.
  public sealed partial class PoseCatalog
  {
    private const long MenuWindowMs = 350;              // 이 시간 안의 움직임만 본다 (느린 움직임은 무시)
    private const float MenuSwipeDistance = 0.9f;       // 손목이 옆으로 이만큼 움직이면 스와이프
    private const float MenuSwipeFlatness = 1.5f;       // 옆 움직임이 위아래 움직임의 이 배 이상이어야 함 (손 들기 제외)
    private const float MenuPunchShortRatio = 0.5f;     // 팔이 가장 길게 보였을 때의 이 비율보다 짧아 보이면 = 카메라 쪽으로 뻗음
    private const float MenuPunchStartRatio = 0.8f;     // 직전엔 이만큼 길게 보였어야 함 (빠르게 짧아진 것만)
    private const float MenuPunchMaxMove = 0.35f;       // 주먹 앞뒤로 두 손목이 화면에서 이보다 덜 움직였어야 함 (팔 들어 올리기·휘두르기 제외)
    private const float MenuPunchMaxHeight = 0.8f;      // 주먹 낸 손목이 어깨 높이에서 이 안에 있어야 함
    private const float MenuTwistLimit = 0.15f;         // 어깨너비가 이 비율 넘게 변하면 몸을 돌리는 중 (반대 팔이 카메라를 향해도 주먹 아님)
    private const long MenuPunchConfirmMs = 250;        // 주먹은 이만큼 지켜보고 확정 (그 사이 손이 움직이거나 스와이프면 취소)
    private const long MenuRepeatCooldownMs = 500;      // 다음 동작 받기까지
    private const long MenuReturnCooldownMs = 1000;     // 반대 방향 스와이프 받기까지 (팔 되돌리는 동작 무시)
    private const float MenuLengthDecay = 0.998f;       // 기억한 최대 팔 길이가 결과마다 줄어드는 비율
    private const float MenuSwipeVisibility = 0.4f;     // 빠르게 휘두르면 흐려져서 조금 낮게
    private const float MenuPunchVisibility = 0.3f;     // 카메라 쪽으로 뻗은 팔은 잘 안 보여서 낮게
    private const float MenuMinShoulderWidth = 0.03f;

    public event Action<int, long> MenuSwiped;
    public event Action<long> MenuPunched;

    // 웹캠 화면 세로/가로 비율 (PoseDetectionRunner가 넣어 준다)
    internal float ScreenAspect { get; set; } = 9f / 16f;

    private struct MenuArm { public bool Seen; public float X, Y, Length; }   // 손목 위치 (+X = 플레이어 왼쪽, +Y = 아래), 보이는 팔 길이 (0 = 안 보임)
    private struct MenuSample { public long Timestamp; public float Width; public MenuArm Left, Right; }

    private readonly Queue<MenuSample> _menuHistory = new Queue<MenuSample>();
    private readonly float[] _menuLongest = new float[2];
    private readonly bool[] _menuPunching = new bool[2];
    private long _menuReadyAt, _menuReturnReadyAt;
    private int _menuLastSwipe;
    private int _menuPunchArm = -1;   // 확정 기다리는 주먹 (0 왼팔, 1 오른팔, -1 없음)
    private long _menuPunchAt;
    private MenuArm _menuPunchLeft, _menuPunchRight;   // 주먹 시작 때 두 손목

    private List<NormalizedLandmark> _menuJoints;
    private float _menuWidth, _menuCenterX, _menuCenterY, _menuToLeft;

    private void ResetMenuGestures()
    {
      _menuHistory.Clear();
      _menuPunchArm = -1;
      _menuPunching[0] = _menuPunching[1] = false;
    }

    private void EvaluateMenuGestures(List<NormalizedLandmark> joints, long timestamp, bool mirrored)
    {
      if (joints == null || joints.Count < 17) return;
      _menuJoints = joints;

      int left = mirrored ? 1 : 0;
      int leftShoulder = 11 + left, rightShoulder = 12 - left;
      _menuWidth = MenuDistance(leftShoulder, rightShoulder);
      if (_menuWidth < MenuMinShoulderWidth) return;
      _menuCenterX = (joints[leftShoulder].x + joints[rightShoulder].x) * 0.5f;
      _menuCenterY = (joints[leftShoulder].y + joints[rightShoulder].y) * 0.5f;
      _menuToLeft = Mathf.Sign(joints[leftShoulder].x - joints[rightShoulder].x);   // 화면에서 플레이어 왼쪽 방향

      MenuArm leftArm = ReadMenuArm(left, 0), rightArm = ReadMenuArm(1 - left, 1);
      while (_menuHistory.Count > 0 && timestamp - _menuHistory.Peek().Timestamp > MenuWindowMs) _menuHistory.Dequeue();

      bool leftPunch = MenuPunch(leftArm, 0, h => h.Left, h => h.Right, rightArm);
      bool rightPunch = MenuPunch(rightArm, 1, h => h.Right, h => h.Left, leftArm);
      int swipe = MenuSwipe(leftArm, h => h.Left);
      if (swipe == 0) swipe = MenuSwipe(rightArm, h => h.Right);
      _menuHistory.Enqueue(new MenuSample { Timestamp = timestamp, Width = _menuWidth, Left = leftArm, Right = rightArm });

      // 주먹은 바로 확정하지 않고 지켜본다: 휘두르는 도중 팔이 잠깐 카메라를 향해도 짧아 보이기 때문
      if (_menuPunchArm < 0 && (leftPunch || rightPunch))
      {
        _menuPunchArm = leftPunch ? 0 : 1;
        _menuPunchAt = timestamp;
        _menuPunchLeft = leftArm;
        _menuPunchRight = rightArm;
      }
      if (_menuPunchArm >= 0 && (swipe != 0 || MenuDistance2D(leftArm, _menuPunchLeft) > MenuPunchMaxMove ||
                                 MenuDistance2D(rightArm, _menuPunchRight) > MenuPunchMaxMove))
        _menuPunchArm = -1;   // 그 사이 어느 손이든 움직였으면 휘두르는 동작

      if (timestamp < _menuReadyAt) return;
      if (swipe != 0 && (swipe == _menuLastSwipe || timestamp >= _menuReturnReadyAt))   // 스와이프가 우선
      {
        MenuFired(timestamp, swipe);
        MenuSwiped?.Invoke(swipe, timestamp);
      }
      else if (_menuPunchArm >= 0 && timestamp - _menuPunchAt >= MenuPunchConfirmMs)
      {
        MenuFired(timestamp, 0);
        MenuPunched?.Invoke(timestamp);
      }
    }

    private void MenuFired(long timestamp, int swipe)
    {
      _menuReadyAt = timestamp + MenuRepeatCooldownMs;
      _menuReturnReadyAt = timestamp + MenuReturnCooldownMs;
      _menuLastSwipe = swipe;
      _menuPunchArm = -1;
      _menuHistory.Clear();
    }

    private MenuArm ReadMenuArm(int o, int index)
    {
      int shoulder = 11 + o, elbow = 13 + o, wrist = 15 + o;
      var arm = new MenuArm
      {
        Seen = MenuVisible(wrist, MenuSwipeVisibility),
        X = (_menuJoints[wrist].x - _menuCenterX) * _menuToLeft / _menuWidth,
        Y = (_menuJoints[wrist].y - _menuCenterY) * ScreenAspect / _menuWidth,
      };
      if (MenuVisible(shoulder, MenuPunchVisibility) && MenuVisible(elbow, MenuPunchVisibility) &&
          MenuVisible(wrist, MenuPunchVisibility))
      {
        arm.Length = (MenuDistance(shoulder, elbow) + MenuDistance(elbow, wrist)) / _menuWidth;
        _menuLongest[index] = Mathf.Max(_menuLongest[index] * MenuLengthDecay, arm.Length);
      }
      return arm;
    }

    // 길게 보이던 팔이 손목은 화면에서 그 자리인 채(위아래도) 갑자기 짧아짐 = 카메라 쪽으로 지름.
    // 반대 손이 움직이는 중이거나 몸을 돌리는 중(어깨너비 변화)이면 스와이프 동작이라 제외. 짧아지는 순간 한 번 true.
    private bool MenuPunch(MenuArm now, int index, Func<MenuSample, MenuArm> pick, Func<MenuSample, MenuArm> otherPick, MenuArm other)
    {
      bool punching = false;
      float longest = _menuLongest[index];
      if (now.Length > 0f && now.Length < longest * MenuPunchShortRatio && Mathf.Abs(now.Y) < MenuPunchMaxHeight)
      {
        bool calm = true;
        foreach (var sample in _menuHistory)
        {
          MenuArm before = pick(sample);
          if (before.Length >= longest * MenuPunchStartRatio && MenuDistance2D(now, before) < MenuPunchMaxMove)
            punching = true;
          if (Mathf.Abs(other.X - otherPick(sample).X) > MenuPunchMaxMove || Mathf.Abs(_menuWidth / sample.Width - 1f) > MenuTwistLimit)
            calm = false;
        }
        punching &= calm;
      }
      bool started = punching && !_menuPunching[index];
      _menuPunching[index] = (punching || _menuPunching[index]) && now.Length < longest * MenuPunchStartRatio;   // 팔을 다시 펴야 다음 주먹
      return started;
    }

    // 최근에 손목이 옆으로 크게 (위아래보다 훨씬 더) 움직였으면 그 방향 (-1 왼쪽, +1 오른쪽)
    private int MenuSwipe(MenuArm now, Func<MenuSample, MenuArm> pick)
    {
      if (!now.Seen) return 0;
      foreach (var sample in _menuHistory)
      {
        MenuArm before = pick(sample);
        if (!before.Seen) continue;
        float dx = now.X - before.X, dy = now.Y - before.Y;
        if (Mathf.Abs(dx) >= MenuSwipeDistance && Mathf.Abs(dx) >= Mathf.Abs(dy) * MenuSwipeFlatness)
          return dx > 0f ? -1 : 1;   // 플레이어 왼쪽으로 움직이면 -1
      }
      return 0;
    }

    private static float MenuDistance2D(MenuArm a, MenuArm b) => new Vector2(a.X - b.X, a.Y - b.Y).magnitude;

    // 웹캠 화면에서 두 관절 사이 길이 (세로는 화면 비율로 보정)
    private float MenuDistance(int a, int b)
    {
      float dx = _menuJoints[a].x - _menuJoints[b].x;
      float dy = (_menuJoints[a].y - _menuJoints[b].y) * ScreenAspect;
      return Mathf.Sqrt(dx * dx + dy * dy);
    }

    private bool MenuVisible(int index, float min) => (_menuJoints[index].visibility ?? 0f) >= min;
  }
}
