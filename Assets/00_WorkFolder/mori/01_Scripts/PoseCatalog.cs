using System;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 관절 위치(PoseFrame) → 동작 판정. 판정은 아래 세 클래스가 나눠서 하고, 여기서는 모아서 이벤트로 알려 준다.
  //   PunchDetector : 잽 / 훅 / 어퍼컷 (팔마다 하나씩)
  //   DodgeDetector : 덕 / 슬립 + 기준 자세 잡기(캘리브레이션)
  //   SwipeDetector : 선택 화면용 팔 휘두르기
  public sealed class PoseCatalog
  {
    public event Action<PoseAction> PoseRecognized;   // 동작을 시작한 순간 한 번
    public event Action<int> MenuSwiped;              // -1 왼쪽 / +1 오른쪽

    public PoseAction HeldPoses { get; private set; }   // 지금 하고 있는 피하기 (덕 / 슬립)
    public bool IsCalibrated => _dodge.IsCalibrated;
    public Vector3 GuideLines => _dodge.GuideLines;     // 웹캠 미리보기에 그릴 피하기 기준선

    private PunchDetector _leftArm = new PunchDetector(true);
    private PunchDetector _rightArm = new PunchDetector(false);
    private DodgeDetector _dodge = new DodgeDetector();
    private SwipeDetector _swipe = new SwipeDetector();

    // 한 팔로 펀치하면 몸이 돌면서 반대 팔도 움직인다 → 거의 동시에 나온 반대 팔 펀치는 무시
    private const float OtherArmLockSeconds = 0.15f;
    private float _lastPunchTime = -1f;
    private bool _lastPunchLeft;

    // 처음 상태로 (캘리브레이션도 다시)
    internal void Reset()
    {
      _leftArm = new PunchDetector(true);
      _rightArm = new PunchDetector(false);
      _dodge = new DodgeDetector();
      _swipe = new SwipeDetector();
      HeldPoses = PoseAction.None;
    }

    // 새 인식 결과가 올 때마다 PoseDetectionRunner가 부른다
    internal void Evaluate(PoseFrame frame)
    {
      if (!frame.ShouldersVisible) return;   // 어깨가 안 보이면 몸 기준을 못 잡는다
      float time = Time.unscaledTime;

      int swipe = _swipe.Detect(frame, time);
      if (swipe != 0) MenuSwiped?.Invoke(swipe);

      // 펀치는 캘리브레이션 없이도 판정 (선택 화면에서도 잽으로 고른다)
      RecognizePunch(_leftArm.Detect(frame, time), true, time);
      RecognizePunch(_rightArm.Detect(frame, time), false, time);

      if (!_dodge.IsCalibrated)
      {
        _dodge.Calibrate(frame, time);
        return;
      }

      PoseAction dodge = _dodge.Detect(frame);
      if (dodge != HeldPoses) Recognize(dodge);   // 피하기는 자세가 바뀐 순간 한 번만
      HeldPoses = dodge;
    }

    private void RecognizePunch(PoseAction action, bool isLeft, float time)
    {
      if (action == PoseAction.None) return;
      bool otherArmJustPunched = isLeft != _lastPunchLeft && time - _lastPunchTime < OtherArmLockSeconds;
      if (otherArmJustPunched) return;
      _lastPunchTime = time;
      _lastPunchLeft = isLeft;
      Recognize(action);
    }

    private void Recognize(PoseAction action)
    {
      if (action != PoseAction.None) PoseRecognized?.Invoke(action);
    }
  }
}
