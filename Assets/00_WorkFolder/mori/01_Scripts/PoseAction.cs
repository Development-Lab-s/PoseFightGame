using System;

namespace Mori.PoseDetection
{
  // 패턴 에셋에 숫자로 저장돼 있어서 값 바꾸면 안 됨
  [Flags]
  public enum PoseAction
  {
    None = 0,
    LeftPunch = 1 << 0,
    Duck = 1 << 3,
    LeftSlip = 1 << 4,
    RightSlip = 1 << 5,
    RightPunch = 1 << 6,
    LeftUppercut = 1 << 7,
    RightUppercut = 1 << 8,
    LeftHook = 1 << 9,
    RightHook = 1 << 10,
  }
}
