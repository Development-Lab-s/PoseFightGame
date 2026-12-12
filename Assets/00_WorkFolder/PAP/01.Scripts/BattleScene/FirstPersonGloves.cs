using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public sealed class FirstPersonGloves : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;

        private static readonly Vector3 ShoulderOffset = new Vector3(0f, -0.25f, 0.15f);   // 카메라(눈) 기준 어깨 중앙 위치 (m)
        private const float PositionScale = 1.5f;   // 웹캠 화면에서 손이 어깨너비 1만큼 움직이면 글러브는 이만큼(m) 움직임 (이전 월드 좌표 ×4와 비슷한 크기)
        private const float DepthScale = 2.2f;
        private const float UpperArmLength = 0.3f;
        private const float ForearmLength = 0.3f;
        private const float FistAhead = 0.2f;       // 주먹 중심 = 손목에서 아래팔 길이의 이 비율만큼 앞
        private const float MinVisibility = 0.2f;
        private const float DepthDeadZone = 1f;
        private const float LengthDecay = 0.999f;

        // One Euro 필터: 손이 느리면 강하게 다듬어 떨림을 없애고, 빠르면 거의 그대로 따라가 지연을 줄인다
        private const float MinCutoff = 1f;          // 가만히 있을 때 다듬는 정도 (Hz, 낮을수록 덜 떨리고 더 늦음)
        private const float Beta = 4f;               // 빠르게 움직일수록 덜 다듬는 정도 (높을수록 빠른 동작에 더 바로 반응)
        private const float RotationBeta = 0.5f;     // 회전도 같은 방식 (빠르게 돌릴수록 덜 다듬음)
        private const float DerivativeCutoff = 1f;   // 속도 계산을 다듬는 정도 (Hz)
        private const float MaxPredict = 0.05f;      // 다음 인식 결과가 오기 전까지 속도대로 미리 움직이는 최대 시간 (초)

        private sealed class Hand
        {
            public Transform Glove;
            public bool Has;
            public Quaternion Rotation = Quaternion.identity;   // 이번 결과에서 읽은 방향
            public Quaternion Shown = Quaternion.identity;      // 필터를 거친 방향
            public Vector3 Position;                            // 필터를 거친 위치
            public Vector3 Velocity;                            // 필터를 거친 속도 (m/s)
            public float Depth;
            public float UpperSeen;   // 웹캠 화면에서 본 위팔의 가장 긴 길이 (어깨너비 기준)
            public float ForeSeen;    // 웹캠 화면에서 본 아래팔의 가장 긴 길이 (어깨너비 기준)
        }

        private Hand[] _hands;
        private long _lastTimestamp = -1;
        private float _lastResultTime;

        private PoseFrame _frame;        // 거울 화면 기준 픽셀 (x 플레이어 오른쪽, y 아래)
        private Vector2 _screenCenter;   // 웹캠 화면에서 어깨 중앙
        private float _shoulderSeen;

        private void Awake()
        {
            _hands = new[] { new Hand { Glove = leftGlove }, new Hand { Glove = rightGlove } };
        }

        private void LateUpdate()
        {
            if (runner == null) return;
            if (runner.Latest.Timestamp != _lastTimestamp)
            {
                // 결과 사이 시간은 웹캠 프레임 타임스탬프로 (피하기 슬로우 모션과 상관없는 실제 시간)
                float dt = _lastTimestamp < 0 ? 1f / 30f : (runner.Latest.Timestamp - _lastTimestamp) / 1000f;
                _lastTimestamp = runner.Latest.Timestamp;
                _lastResultTime = Time.unscaledTime;
                ReadResult(dt);
            }

            // 매 프레임: 필터 위치 + 다음 결과가 올 때까지 속도대로 조금 앞서 움직여서 끊김 없이
            float ahead = Mathf.Min(Time.unscaledTime - _lastResultTime, MaxPredict);
            foreach (var hand in _hands)
            {
                if (!hand.Has || hand.Glove == null) continue;
                hand.Glove.localPosition = hand.Position + hand.Velocity * ahead;
                hand.Glove.localRotation = hand.Shown;
            }
        }

        // One Euro 필터 한 단계
        private static void Filter(Hand hand, Vector3 position, float dt)
        {
            if (!hand.Has)
            {
                hand.Position = position;
                hand.Velocity = Vector3.zero;
                hand.Shown = hand.Rotation;
                hand.Has = true;
                return;
            }
            dt = Mathf.Max(dt, 0.001f);
            hand.Velocity = Vector3.Lerp(hand.Velocity, (position - hand.Position) / dt, Alpha(DerivativeCutoff, dt));
            hand.Position = Vector3.Lerp(hand.Position, position, Alpha(MinCutoff + Beta * hand.Velocity.magnitude, dt));
            float turnSpeed = Quaternion.Angle(hand.Shown, hand.Rotation) * Mathf.Deg2Rad / dt;
            hand.Shown = Quaternion.Slerp(hand.Shown, hand.Rotation, Alpha(MinCutoff + RotationBeta * turnSpeed, dt));
        }

        // 차단 주파수(Hz)와 시간 간격으로 섞는 비율 (주파수가 높을수록 새 값 쪽으로)
        private static float Alpha(float cutoff, float dt)
        {
            float tau = 1f / (2f * Mathf.PI * cutoff);
            return 1f / (1f + tau / dt);
        }

        private void ReadResult(float dt)
        {
            _frame = runner.Latest;
            if (!Visible(BodyJoint.LeftShoulder) || !Visible(BodyJoint.RightShoulder)) return;
            _shoulderSeen = _frame.Distance(BodyJoint.LeftShoulder, BodyJoint.RightShoulder);
            if (_shoulderSeen < 1f) return;
            _screenCenter = (_frame.Points[BodyJoint.LeftShoulder] + _frame.Points[BodyJoint.RightShoulder]) * 0.5f;

            Read(_hands[0], BodyJoint.LeftShoulder, BodyJoint.LeftElbow, BodyJoint.LeftWrist, dt);
            Read(_hands[1], BodyJoint.RightShoulder, BodyJoint.RightElbow, BodyJoint.RightWrist, dt);
        }

        private void Read(Hand hand, int shoulder, int elbow, int wrist, float dt)
        {
            if (!Visible(wrist)) return;   // 손을 놓치면 그 자리에 멈춤
            bool hasElbow = Visible(elbow);

            // 깊이: 웹캠은 앞뒤를 못 잰다.
            // → 팔이 가장 길게 보였던 길이 대비 지금 짧아 보이는 만큼 카메라 쪽으로 뻗었다고 계산
            float tilt = -1f;   // 아래팔이 카메라 쪽으로 기운 정도 (0 = 화면과 나란히, 1 = 정면으로 찌름, -1 = 모름)
            if (hasElbow)
            {
                float upper = _frame.Distance(shoulder, elbow) / _shoulderSeen;
                float fore = _frame.Distance(elbow, wrist) / _shoulderSeen;
                hand.UpperSeen = Mathf.Max(hand.UpperSeen * LengthDecay, upper);
                hand.ForeSeen = Mathf.Max(hand.ForeSeen * LengthDecay, fore);
                tilt = Hidden(fore, hand.ForeSeen);
                hand.Depth = Hidden(upper, hand.UpperSeen) * UpperArmLength + tilt * ForearmLength;   // 다듬기는 아래 One Euro 필터가 한 번만

                // 방향: 화면에서 팔꿈치 → 손목 방향, 카메라 쪽으로 찌른 만큼 정면 쪽으로 눕힘
                Vector2 onScreen = (OnCamera(wrist) - OnCamera(elbow)).normalized;
                Vector3 forward = Vector3.Lerp(new Vector3(onScreen.x, onScreen.y, 0f), Vector3.forward, tilt);
                Vector3 up = Mathf.Abs(forward.normalized.y) > 0.9f ? Vector3.back : Vector3.up;   // 위로 찌를 땐 기준 위쪽을 바꿈
                if (forward.sqrMagnitude > 1e-6f) hand.Rotation = Quaternion.LookRotation(forward, up);
            }

            // 위치: 위아래·좌우는 웹캠 화면에 찍힌 주먹 위치, 앞뒤는 위에서 계산한 깊이
            Vector2 fist = OnCamera(wrist);
            if (hasElbow) fist += (fist - OnCamera(elbow)) * FistAhead;
            Vector3 position = ShoulderOffset + new Vector3(fist.x * PositionScale, fist.y * PositionScale, hand.Depth * DepthScale);
            Filter(hand, position, dt);
        }

        // 웹캠 화면의 관절 위치 → 어깨 중앙 기준, 어깨너비 단위 (x 플레이어 오른쪽, y 위)
        private Vector2 OnCamera(int joint)
        {
            Vector2 offset = _frame.Points[joint] - _screenCenter;
            return new Vector2(offset.x, -offset.y) / _shoulderSeen;
        }

        // 가장 길게 보였던 길이 대비 지금 보이는 길이 → 카메라 쪽으로 기운 비율 (거의 다 보이면 0이라 가만히 있을 때 안 떨림)
        private static float Hidden(float seen, float full)
        {
            if (full < 1e-4f) return 0f;
            float ratio = Mathf.Clamp01(seen / (full * DepthDeadZone));
            return Mathf.Sqrt(1f - ratio * ratio);
        }

        private bool Visible(int joint) => _frame.IsVisible(joint, MinVisibility);
    }
}
