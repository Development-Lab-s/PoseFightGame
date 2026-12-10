using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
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
            public bool IsRight;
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

        private List<Landmark> _world;
        private List<NormalizedLandmark> _screen;
        private Vector3 _center;
        private float _side;
        private Vector2 _screenCenter;   // 웹캠 화면에서 어깨 중앙
        private float _screenRight;      // 웹캠 화면에서 플레이어 오른쪽 방향 (+1 / -1)
        private float _aspect;
        private float _shoulderSeen;

        private void Awake()
        {
            _hands = new[] { new Hand { Glove = leftGlove }, new Hand { Glove = rightGlove, IsRight = true } };
        }

        private void LateUpdate()
        {
            if (runner == null) return;
            if (runner.LatestTimestamp != _lastTimestamp)
            {
                // 결과 사이 시간은 웹캠 프레임 타임스탬프로 (피하기 슬로우 모션과 상관없는 실제 시간)
                float dt = _lastTimestamp < 0 ? 1f / 30f : (runner.LatestTimestamp - _lastTimestamp) / 1000f;
                _lastTimestamp = runner.LatestTimestamp;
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
            var result = runner.LatestResult;
            if (result.poseWorldLandmarks == null || result.poseWorldLandmarks.Count == 0) return;
            if (result.poseLandmarks == null || result.poseLandmarks.Count == 0) return;
            _world = result.poseWorldLandmarks[0].landmarks;
            _screen = result.poseLandmarks[0].landmarks;
            if (_world == null || _screen == null || _world.Count < 23 || _screen.Count < 23) return;
            if (!Visible(11) || !Visible(12)) return;

            int left = runner.Source != null && runner.Source.isFrontFacing ? 1 : 0;   // PoseCatalog와 같은 좌우 규칙
            _center = (World(11) + World(12)) * 0.5f;
            _side = Mathf.Sign(World(12 - left).x - World(11 + left).x);
            _aspect = runner.Source != null && runner.Source.textureWidth > 0
                ? runner.Source.textureHeight / (float)runner.Source.textureWidth : 9f / 16f;
            _shoulderSeen = ScreenLength(11, 12);
            if (_shoulderSeen < 0.01f) return;
            _screenCenter = new Vector2(_screen[11].x + _screen[12].x, _screen[11].y + _screen[12].y) * 0.5f;
            _screenRight = Mathf.Sign(_screen[12 - left].x - _screen[11 + left].x);

            Read(_hands[0], left, dt);
            Read(_hands[1], 1 - left, dt);
        }

        private void Read(Hand hand, int o, float dt)
        {
            if (!Visible(15 + o)) return;   // 손을 놓치면 그 자리에 멈춤
            Vector3 wrist = FirstPerson(15 + o);

            // 깊이: MediaPipe의 앞뒤 값은 부정확하다.
            // → 웹캠 화면에서 팔이 가장 길게 보였던 길이 대비 지금 짧아 보이는 만큼 카메라 쪽으로 뻗었다고 계산
            float tilt = -1f;   // 아래팔이 카메라 쪽으로 기운 정도 (0 = 화면과 나란히, 1 = 정면으로 찌름, -1 = 모름)
            if (Visible(13 + o))
            {
                float upper = ScreenLength(11 + o, 13 + o) / _shoulderSeen;
                float fore = ScreenLength(13 + o, 15 + o) / _shoulderSeen;
                hand.UpperSeen = Mathf.Max(hand.UpperSeen * LengthDecay, upper);
                hand.ForeSeen = Mathf.Max(hand.ForeSeen * LengthDecay, fore);
                tilt = Hidden(fore, hand.ForeSeen);
                float depth = Hidden(upper, hand.UpperSeen) * UpperArmLength + tilt * ForearmLength;
                hand.Depth = depth;   // 다듬기는 아래 One Euro 필터가 위치 전체에 한 번만
            }

            // 방향: 앞 = 손목 → 주먹 (화면 방향은 손에서, 카메라 쪽 기울기는 아래팔에서)
            //       손등/손바닥 = 화면에서 새끼 → 검지가 놓인 방향
            if (Visible(17 + o) && Visible(19 + o))
            {
                Vector3 index = FirstPerson(19 + o);
                Vector3 pinky = FirstPerson(17 + o);
                Vector3 forward = (index + pinky) * 0.5f - wrist;
                Vector3 onScreen = new Vector3(forward.x, forward.y, 0f).normalized;   // 화면에서 손이 가리키는 방향
                if (tilt >= 0f) forward = Vector3.Lerp(onScreen, Vector3.forward, tilt); // 찌른 만큼 정면 쪽으로 눕힘
                Vector3 across = new Vector3(index.x - pinky.x, index.y - pinky.y, 0f);
                Vector3 palm = Vector3.Cross(forward, across) * (hand.IsRight ? 1f : -1f);
                if (forward.sqrMagnitude > 1e-6f && palm.sqrMagnitude > 1e-6f)
                    hand.Rotation = Quaternion.LookRotation(forward, -palm);
            }

            // 위치: 위아래·좌우는 웹캠 화면에 실제로 찍힌 손 위치 (월드 좌표보다 정확하고 덜 떨림), 앞뒤는 위에서 계산한 깊이
            Vector2 onCamera = ScreenHand(o);
            Vector3 position = ShoulderOffset + new Vector3(onCamera.x * PositionScale, onCamera.y * PositionScale, hand.Depth * DepthScale);
            Filter(hand, position, dt);
        }

        // 웹캠 화면에서 손 위치 (손목·검지·새끼 평균, 안 보이면 손목만) → 어깨 중앙 기준, 어깨너비 단위 (x 플레이어 오른쪽, y 위)
        private Vector2 ScreenHand(int o)
        {
            int wrist = 15 + o, pinky = 17 + o, index = 19 + o;
            Vector2 point = new Vector2(_screen[wrist].x, _screen[wrist].y);
            if (Visible(pinky) && Visible(index))
                point = (point + new Vector2(_screen[pinky].x, _screen[pinky].y) + new Vector2(_screen[index].x, _screen[index].y)) / 3f;
            Vector2 offset = point - _screenCenter;
            return new Vector2(offset.x * _screenRight, -offset.y * _aspect) / _shoulderSeen;
        }

        // 가장 길게 보였던 길이 대비 지금 보이는 길이 → 카메라 쪽으로 기운 비율 (거의 다 보이면 0이라 가만히 있을 때 안 떨림)
        private static float Hidden(float seen, float full)
        {
            if (full < 1e-4f) return 0f;
            float ratio = Mathf.Clamp01(seen / (full * DepthDeadZone));
            return Mathf.Sqrt(1f - ratio * ratio);
        }

        // 웹캠 화면에서 두 점 사이 길이 (세로는 화면 비율로 보정)
        private float ScreenLength(int a, int b)
        {
            float dx = _screen[a].x - _screen[b].x;
            float dy = (_screen[a].y - _screen[b].y) * _aspect;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        // MediaPipe 월드 좌표(x 화면 오른쪽, y 아래, z 멀어짐) → 1인칭(x 플레이어 오른쪽, y 위, z 앞), 어깨 중앙 기준
        private Vector3 FirstPerson(int index)
        {
            Vector3 v = World(index) - _center;
            return new Vector3(v.x * _side, -v.y, -v.z);
        }

        private Vector3 World(int index) => new Vector3(_world[index].x, _world[index].y, _world[index].z);

        private bool Visible(int index) => (_world[index].visibility ?? 0f) >= MinVisibility;
    }
}
