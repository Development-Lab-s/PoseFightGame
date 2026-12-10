using System.Collections.Generic;
using DG.Tweening;
using Mediapipe.Tasks.Components.Containers;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // MediaPipe 포즈로 카메라 앞 1인칭 글러브가 내 손 위치·방향을 따라가게 한다.
    // 글러브 기준: 피벗 = 손목, +Z = 주먹 방향, +Y = 손등, -Y = 손바닥 (12cm 상자라 가운데가 손 중심에 온다)
    public sealed class FirstPersonGloves : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;

        private static readonly Vector3 ShoulderOffset = new Vector3(0f, -0.25f, 0.15f);   // 카메라(눈) 기준 어깨 중앙 위치 (m)
        private const float PositionScale = 1.6f;     // 좌우·위아래 이동 배율
        private const float DepthScale = 2.2f;        // 앞으로 찌르는 거리 과장 배율
        private const float UpperArmLength = 0.30f;   // 위팔 길이 (m)
        private const float ForearmLength = 0.27f;    // 아래팔 길이 (m)
        private const float MinVisibility = 0.2f;     // 손이 흐릿해도 계속 따라가게 낮게
        private const float FollowStretch = 1.5f;     // 다음 결과까지 걸린 시간의 몇 배로 트윈할지 (클수록 부드럽고 늦음)
        private const float MinFollowTime = 0.03f;
        private const float MaxFollowTime = 0.15f;
        private const float DepthBlend = 0.3f;        // 깊이 반영 비율 (낮을수록 안정적, 대신 늦음)
        private const float DepthDeadZone = 0.9f;     // 팔이 가장 길 때의 90% 이상 보이면 깊이 0
        private const float LengthDecay = 0.999f;     // 기억한 최대 팔 길이가 결과마다 줄어드는 비율

        private sealed class Hand
        {
            public Transform Glove;
            public bool IsRight;
            public bool Has;
            public Quaternion Rotation = Quaternion.identity;
            public float Depth;
            public float UpperSeen;   // 웹캠 화면에서 본 위팔의 가장 긴 길이 (어깨너비 기준)
            public float ForeSeen;    // 웹캠 화면에서 본 아래팔의 가장 긴 길이 (어깨너비 기준)
        }

        private Hand[] _hands;
        private long _lastTimestamp = -1;
        private float _lastResultTime;

        // 지금 읽는 인식 결과
        private List<Landmark> _world;
        private List<NormalizedLandmark> _screen;
        private Vector3 _center;
        private float _side;
        private float _aspect;
        private float _shoulderSeen;

        private void Awake()
        {
            _hands = new[] { new Hand { Glove = leftGlove }, new Hand { Glove = rightGlove, IsRight = true } };
        }

        // 인식 결과는 게임 프레임보다 드물게 온다. 결과가 올 때마다 다음 결과가 올 때쯤까지 DOTween으로 이어서 움직인다.
        private void LateUpdate()
        {
            if (runner == null || runner.LatestTimestamp == _lastTimestamp) return;
            float dt = Time.unscaledTime - _lastResultTime;   // 피하기 슬로우 모션과 상관없이 실제 시간
            _lastTimestamp = runner.LatestTimestamp;
            _lastResultTime = Time.unscaledTime;
            ReadResult(dt);
        }

        private static void Follow(Hand hand, Vector3 position, float dt)
        {
            if (hand.Glove == null) return;
            float time = Mathf.Clamp(dt * FollowStretch, MinFollowTime, MaxFollowTime);
            hand.Glove.DOKill();
            hand.Glove.DOLocalMove(position, time).SetEase(Ease.Linear).SetUpdate(true);
            hand.Glove.DOLocalRotateQuaternion(hand.Rotation, time).SetEase(Ease.Linear).SetUpdate(true);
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
                hand.Depth = hand.Has ? Mathf.Lerp(hand.Depth, depth, DepthBlend) : depth;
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

            Vector3 position = ShoulderOffset + new Vector3(wrist.x * PositionScale, wrist.y * PositionScale, hand.Depth * DepthScale);
            hand.Has = true;
            Follow(hand, position, dt);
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
