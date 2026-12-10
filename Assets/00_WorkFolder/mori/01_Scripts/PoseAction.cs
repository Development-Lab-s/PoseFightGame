using System;

namespace Mori.PoseDetection
{
  // 게임에서 쓰는 동작. Pattern 에셋에 이 숫자 값이 저장돼 있어서 값은 바꾸면 안 된다.
  [Flags]
  public enum PoseAction
  {
    None = 0,
    LeftPunch = 1 << 0,      // 왼손 잽
    Duck = 1 << 3,           // 숙이기
    LeftSlip = 1 << 4,       // 왼쪽으로 피하기
    RightSlip = 1 << 5,      // 오른쪽으로 피하기
    RightPunch = 1 << 6,     // 오른손 잽
    LeftUppercut = 1 << 7,
    RightUppercut = 1 << 8,
    LeftHook = 1 << 9,
    RightHook = 1 << 10,
  }
}
