using System;
using UnityEngine;

namespace Mori.PoseDetection
{
  [Flags]
  public enum PoseAction
  {
    None = 0,
    LeftPunch = 1 << 0,
    // Serialized pattern assets store these bit values.
    Duck = 1 << 3,
    LeftSlip = 1 << 4,
    RightSlip = 1 << 5,
    RightPunch = 1 << 6,
    LeftUppercut = 1 << 7,
    RightUppercut = 1 << 8,
    LeftHook = 1 << 9,
    RightHook = 1 << 10,
  }

  // 관절 움직임 → 동작 판정. 파일 3개로 나눠져 있다.
  //   PoseCatalog.cs              : 캘리브레이션 + 피하기(덕/슬립) + 전체 흐름
  //   PoseCatalog.Punches.cs      : 잽 / 훅 / 어퍼컷
  //   PoseCatalog.MenuGestures.cs : 선택 화면용 스와이프 / 주먹
  public sealed partial class PoseCatalog
  {
    private static readonly PoseAction[] Actions =
    {
      PoseAction.LeftPunch, PoseAction.RightPunch,
      PoseAction.LeftUppercut, PoseAction.RightUppercut,
      PoseAction.LeftHook, PoseAction.RightHook,
      PoseAction.Duck, PoseAction.LeftSlip, PoseAction.RightSlip,
    };

    private const long MaxFrameGapMs = 450;         // 결과가 이보다 오래 끊기면 지금까지 본 움직임을 버린다

    // 캘리브레이션: 두 주먹을 어깨보다 위로 들고 1초 가만히
    private const long CalibrationHoldMs = 1000;
    private const int CalibrationMinSamples = 8;
    private const float CalibrationMinWidth = 0.06f;   // 어깨너비가 화면 가로의 이 비율보다 작으면 너무 멀다

    // 피하기: 코가 기준 위치에서 벗어난 정도 (슬립 = 어깨너비 비율, 덕 = 코~어깨 높이 비율)
    // Exit 값이 더 작아서, 한 번 들어가면 조금 덜 돌아와도 유지된다 (경계에서 깜빡이지 않게)
    private const float SlipEnter = 0.14f;
    private const float SlipExit = 0.07f;
    private const float DuckEnter = 0.32f;
    private const float DuckExit = 0.20f;

    // 기준 자세 (웹캠 픽셀): 코 x, 코 y, 어깨너비, 코~어깨 높이
    private Vector4 _baseline;
    private Vector4 _calibrationMean;
    private long _calibrationStarted;
    private int _calibrationFrames;
    private long _lastTimestamp = -1;
    private Vector2 _frameSize = Vector2.one;

    // 몸 기준 좌표 (Body 함수): 어깨 중앙 = (0, 0), 어깨너비 = 1, x+ = 플레이어 오른쪽, y+ = 위
    private Vector2 _bodyCenter;
    private float _shoulderWidth;

    public event Action<PoseAction, long> PoseRecognized;
    public PoseAction HeldPoses { get; private set; }
    public bool IsCalibrated => _baseline.z > 0f;

    internal void Reset()
    {
      _calibrationFrames = 0;
      _baseline = default;
      _lastTimestamp = -1;
      ResetActionTracking();
    }

    private void ResetActionTracking()
    {
      _leftArm.Reset();
      _rightArm.Reset();
      HeldPoses = PoseAction.None;
      ResetMenuGestures();
    }

    internal void Evaluate(PoseFrame frame)
    {
      long timestamp = frame.Timestamp;
      if (_lastTimestamp >= 0 && (timestamp <= _lastTimestamp || timestamp - _lastTimestamp > MaxFrameGapMs))
      {
        ResetActionTracking();
        _calibrationFrames = 0;
      }
      _lastTimestamp = timestamp;
      _frameSize = new Vector2(frame.Width, frame.Height);

      if (!UpdateBody(frame)) return;

      EvaluateMenuGestures(frame, timestamp);   // 캘리브레이션 없이 동작

      bool wasCalibrated = IsCalibrated;
      if (!wasCalibrated)
      {
        UpdateCalibration(frame, timestamp);
        return;   // 캘리브레이션이 끝난 프레임은 게임 입력으로 치지 않는다
      }

      PoseAction held = GetDodge(frame);
      PoseAction entered = held & ~HeldPoses;
      HeldPoses = held;
      entered |= EvaluateArm(frame, _leftArm, true, timestamp);
      entered |= EvaluateArm(frame, _rightArm, false, timestamp);

      foreach (var action in Actions)
      {
        if ((entered & action) != 0) PoseRecognized?.Invoke(action, timestamp);
      }
    }

    private bool UpdateBody(PoseFrame frame)
    {
      if (!frame.IsVisible(BodyJoint.LeftShoulder) || !frame.IsVisible(BodyJoint.RightShoulder)) return false;
      _bodyCenter = (frame.Points[BodyJoint.LeftShoulder] + frame.Points[BodyJoint.RightShoulder]) * 0.5f;
      _shoulderWidth = frame.Distance(BodyJoint.LeftShoulder, BodyJoint.RightShoulder);
      return _shoulderWidth > 1f;
    }

    // 관절 위치 → 몸 기준 좌표
    private Vector2 Body(PoseFrame frame, int joint)
    {
      Vector2 p = frame.Points[joint];
      return new Vector2(p.x - _bodyCenter.x, _bodyCenter.y - p.y) / _shoulderWidth;
    }

    // ---------- 캘리브레이션 ----------

    private void UpdateCalibration(PoseFrame frame, long timestamp)
    {
      if (!frame.IsVisible(BodyJoint.Nose) || !frame.IsVisible(BodyJoint.LeftWrist) || !frame.IsVisible(BodyJoint.RightWrist))
      {
        _calibrationFrames = 0;
        return;
      }

      Vector2 nose = frame.Points[BodyJoint.Nose];
      float headHeight = _bodyCenter.y - nose.y;
      bool fistsUp = frame.Points[BodyJoint.LeftWrist].y < _bodyCenter.y - headHeight * 0.2f &&
                     frame.Points[BodyJoint.RightWrist].y < _bodyCenter.y - headHeight * 0.2f;
      if (_shoulderWidth < frame.Width * CalibrationMinWidth || headHeight <= 0f || !fistsUp)
      {
        _calibrationFrames = 0;
        return;
      }

      var sample = new Vector4(nose.x, nose.y, _shoulderWidth, headHeight);
      var mean = _calibrationMean;
      bool moved = Mathf.Abs(sample.x - mean.x) > _shoulderWidth * 0.12f ||
                   Mathf.Abs(sample.y - mean.y) > headHeight * 0.20f ||
                   Mathf.Abs(sample.z - mean.z) > _shoulderWidth * 0.15f;
      if (_calibrationFrames == 0 || moved)
      {
        _calibrationStarted = timestamp;
        _calibrationFrames = 1;
        _calibrationMean = sample;
        return;
      }

      _calibrationFrames++;
      _calibrationMean = Vector4.Lerp(mean, sample, 1f / _calibrationFrames);
      if (_calibrationFrames >= CalibrationMinSamples && timestamp - _calibrationStarted >= CalibrationHoldMs)
        _baseline = _calibrationMean;
    }

    // ---------- 피하기 (덕 / 슬립) ----------

    // 웹캠 미리보기에 그릴 기준선 (화면 비율 0~1): x = 왼쪽 슬립 선, y = 오른쪽 슬립 선, z = 덕 선 (위에서부터)
    internal Vector3 GuideLines => GetLines(SlipEnter, DuckEnter);

    private Vector3 GetLines(float slip, float duck)
    {
      float slipDistance = _baseline.z * slip;
      return new Vector3(
        (_baseline.x - slipDistance) / _frameSize.x,
        (_baseline.x + slipDistance) / _frameSize.x,
        (_baseline.y + _baseline.w * duck) / _frameSize.y);
    }

    private PoseAction GetDodge(PoseFrame frame)
    {
      if (!frame.IsVisible(BodyJoint.Nose)) return PoseAction.None;

      Vector2 nose = frame.Normalized(BodyJoint.Nose);
      Vector3 enter = GetLines(SlipEnter, DuckEnter);
      Vector3 exit = GetLines(SlipExit, DuckExit);
      bool Held(PoseAction pose) => (HeldPoses & pose) != 0;

      // 거울 화면이라 화면 왼쪽 = 플레이어 왼쪽
      if (nose.y >= (Held(PoseAction.Duck) ? exit.z : enter.z)) return PoseAction.Duck;
      if (nose.x <= (Held(PoseAction.LeftSlip) ? exit.x : enter.x)) return PoseAction.LeftSlip;
      if (nose.x >= (Held(PoseAction.RightSlip) ? exit.y : enter.y)) return PoseAction.RightSlip;
      return PoseAction.None;
    }
  }
}
