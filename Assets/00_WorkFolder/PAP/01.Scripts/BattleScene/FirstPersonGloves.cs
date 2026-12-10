using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // MediaPipe 포즈의 손(손목·검지·새끼 관절)으로 카메라 앞 1인칭 글러브가 손 중심을 따라가게 한다.
    // 글러브 기준: +Z = 주먹(손가락) 방향, +Y = 손등, -Y = 손바닥. 피벗 = 손목 쪽 끝, 글러브 가운데가 손 중심에 온다.
    public sealed class FirstPersonGloves : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;

        private static readonly Vector3 ShoulderOffset = new Vector3(0f, -0.25f, 0.15f);   // 카메라(눈) 기준 어깨 중앙 위치 (m)
        private const float PositionScale = 1.6f;    // 실제 손 이동(m) → 화면 속 글러브 좌우·위아래 이동 배율 (1)
        private const float MinVisibility = 0.2f;    // 손이 흐릿해도 최대한 계속 따라가게 낮게
        private const float Smooth = 22f;           // 클수록 손을 빨리 따라감 (떨림이 심하면 낮추기)
        private const float MaxPredictSeconds = 0.1f; // 인식 결과 사이 빈 시간을 속도로 이어주는 최대 시간
        private const float VelocityBlend = 0.6f;     // 새 속도를 얼마나 반영할지 (낮을수록 속도가 덜 튐)
        private const float PunchDepthScale = 2.2f;   // 앞으로 뻗는 거리 과장 배율 (찌르는 맛) (1.4)
        private const float LengthDecay = 0.999f;     // 팔 길이 기억이 결과마다 줄어드는 비율 (튄 값이 오래 안 남게) (0.995)
        private const float DepthBlend = 0.3f;        // 새 깊이를 얼마나 반영할지 (낮을수록 안정적, 대신 조금 늦음)
        private const float DepthDeadZone = 0.9f;     // 팔이 가장 길 때의 90% 이상 보이면 깊이 0으로 봄
        private const float HandCenterDistance = 0.06f;// 손목 → 손 중심 거리 (m)
        private const float GloveCenter = 0.06f;      // 글러브 피벗(손목 쪽 끝) → 글러브 가운데 거리 (상자 길이 12cm의 절반)

        // 인식 결과는 게임 프레임보다 드물게 온다(웹캠·모델 속도). 결과가 올 때만 목표를 갱신하고,
        // 사이 프레임은 속도로 예측해서 매 프레임 부드럽게 움직인다.
        private struct Hand
        {
            public bool Has;
            public Vector3 Position;
            public Vector3 Velocity;
            public Quaternion Rotation;
            public float UpperArm;    // 기억해 둔 위팔 길이 (m)
            public float Forearm;     // 기억해 둔 아래팔 길이 (m)
            public float Depth;       // 부드럽게 거른 앞뒤 깊이 (m)
            public float UpperSeen;   // 웹캠 화면에서 본 위팔의 가장 긴 길이 (어깨너비 기준)
            public float ForeSeen;    // 웹캠 화면에서 본 아래팔의 가장 긴 길이 (어깨너비 기준)
        }

        private Hand _left;
        private Hand _right;
        private long _lastTimestamp = -1;
        private float _lastResultTime;

        private void LateUpdate()
        {
            if (runner == null) return;
            if (runner.LatestTimestamp != _lastTimestamp)
            {
                float dt = Time.time - _lastResultTime;
                _lastTimestamp = runner.LatestTimestamp;
                _lastResultTime = Time.time;
                ReadResult(dt);
            }

            float ahead = Mathf.Min(Time.time - _lastResultTime, MaxPredictSeconds);
            float t = 1f - Mathf.Exp(-Smooth * Time.deltaTime);
            Apply(leftGlove, _left, ahead, t);
            Apply(rightGlove, _right, ahead, t);
        }

        private static void Apply(Transform glove, Hand hand, float ahead, float t)
        {
            if (glove == null || !hand.Has) return;
            Vector3 target = hand.Position + hand.Velocity * ahead;
            glove.localPosition = Vector3.Lerp(glove.localPosition, target, t);
            glove.localRotation = Quaternion.Slerp(glove.localRotation, hand.Rotation, t);
        }

        private void ReadResult(float dt)
        {
            var world = runner.LatestResult.poseWorldLandmarks;
            if (world == null || world.Count == 0) return;
            var joints = world[0].landmarks;
            if (joints == null || joints.Count < 23) return;

            // PoseCatalog와 같은 좌우 규칙
            bool mirrored = runner.Source != null && runner.Source.isFrontFacing;
            int left = mirrored ? 1 : 0;
            int right = 1 - left;
            if (!Visible(joints, 11 + left) || !Visible(joints, 11 + right)) return;

            Vector3 leftShoulder = Point(joints, 11 + left);
            Vector3 rightShoulder = Point(joints, 11 + right);
            Vector3 center = (leftShoulder + rightShoulder) * 0.5f;
            float side = Mathf.Sign(rightShoulder.x - leftShoulder.x);

            // 웹캠 화면 좌표 (팔이 카메라 쪽으로 향하면 화면에서 짧아 보이는 걸 그대로 잴 수 있다)
            var screenPoses = runner.LatestResult.poseLandmarks;
            var screen = screenPoses != null && screenPoses.Count > 0 ? screenPoses[0].landmarks : null;
            if (screen == null || screen.Count < 23) return;
            float aspect = runner.Source != null && runner.Source.textureWidth > 0
                ? runner.Source.textureHeight / (float)runner.Source.textureWidth : 9f / 16f;
            float shoulderSeen = ScreenLength(screen, 11, 12, aspect);
            if (shoulderSeen < 0.01f) return;

            Read(ref _left, joints, screen, aspect, shoulderSeen, left, center, side, false, dt);
            Read(ref _right, joints, screen, aspect, shoulderSeen, right, center, side, true, dt);
        }

        private static void Read(ref Hand hand, List<Landmark> joints, List<NormalizedLandmark> screen, float aspect,
            float shoulderSeen, int offset, Vector3 center, float side, bool isRight, float dt)
        {
            int shoulder = 11 + offset, elbow = 13 + offset, wrist = 15 + offset, pinky = 17 + offset, index = 19 + offset;
            if (!Visible(joints, wrist))
            {
                hand.Velocity = Vector3.zero;   // 손을 놓치면 예측도 멈춤 (튀어나가지 않게)
                return;
            }

            // 모든 점을 1인칭 좌표(어깨 중앙 기준)로
            Vector3 s = ToFirstPerson(Point(joints, shoulder) - center, side);
            Vector3 w = ToFirstPerson(Point(joints, wrist) - center, side);

            // 웹캠 쪽으로 뻗는 깊이는 MediaPipe 추정(z)이 약해서 펀치가 안 나간다.
            // → 웹캠 화면에서 팔이 가장 길게 보였던 길이를 기억해 두고, 지금 짧아 보이는 비율만큼 카메라 쪽으로 뻗었다고 계산
            //   (위팔 + 아래팔, 어깨너비로 나눠서 몸이 카메라에 가까워지거나 멀어져도 비율은 그대로)
            float depth = w.z - s.z;
            float tilt = -1f;   // 아래팔이 카메라 쪽으로 기운 정도 (0 = 화면과 나란히, 1 = 정면으로 찌름, -1 = 모름)
            if (Visible(joints, elbow))
            {
                Vector3 e = ToFirstPerson(Point(joints, elbow) - center, side);
                hand.UpperArm = Mathf.Max(hand.UpperArm * LengthDecay, Vector3.Distance(s, e));
                hand.Forearm = Mathf.Max(hand.Forearm * LengthDecay, Vector3.Distance(e, w));
                float upperSeen = ScreenLength(screen, shoulder, elbow, aspect) / shoulderSeen;
                float foreSeen = ScreenLength(screen, elbow, wrist, aspect) / shoulderSeen;
                hand.UpperSeen = Mathf.Max(hand.UpperSeen * LengthDecay, upperSeen);
                hand.ForeSeen = Mathf.Max(hand.ForeSeen * LengthDecay, foreSeen);
                float upperDepth = Hidden(upperSeen, hand.UpperSeen) * hand.UpperArm;
                float foreDepth = Hidden(foreSeen, hand.ForeSeen) * hand.Forearm;
                depth = upperDepth + foreDepth;
                if (hand.Forearm > 1e-4f) tilt = Mathf.Clamp01(foreDepth / hand.Forearm);
            }

            if (!hand.Has) hand.Rotation = Quaternion.identity;
            hand.Depth = hand.Has ? Mathf.Lerp(hand.Depth, depth, DepthBlend) : depth;   // 깊이만 한 번 더 걸러서 덜 튀게
            Vector3 wristPoint = new Vector3(w.x, w.y, hand.Depth * PunchDepthScale);   // 좌우·위아래는 그대로, 앞뒤는 복원한 깊이 × 과장
            Vector3 handCenter = wristPoint;

            // 손: 검지·새끼까지 보이면 회전과 손 중심을 갱신 (안 보이면 이전 회전 유지, 손 중심은 손목에서 앞으로 추정)
            // 앞 방향 = 내 손 방향(손목 → 주먹). 화면 위 방향은 손에서 그대로, 카메라 쪽으로 기운 정도는 아래팔에서
            //          (MediaPipe의 손 앞뒤 값은 부정확해서 안 씀)
            // 손등/손바닥 = 화면에서 새끼 → 검지가 놓인 방향으로 비틀림
            if (Visible(joints, pinky) && Visible(joints, index))
            {
                Vector3 i = ToFirstPerson(Point(joints, index) - center, side);
                Vector3 p = ToFirstPerson(Point(joints, pinky) - center, side);
                Vector3 knuckles = (i + p) * 0.5f - w;
                Vector3 forward = knuckles;
                if (tilt >= 0f)
                {
                    Vector2 flat = new Vector2(knuckles.x, knuckles.y);
                    flat = flat.sqrMagnitude > 1e-6f ? flat.normalized * Mathf.Sqrt(1f - tilt * tilt) : Vector2.zero;
                    forward = new Vector3(flat.x, flat.y, tilt);
                }
                Vector3 across = new Vector3(i.x - p.x, i.y - p.y, 0f);                     // 새끼 → 검지 (화면 기준)
                Vector3 palm = Vector3.Cross(forward, across) * (isRight ? 1f : -1f);       // 손바닥이 향하는 쪽
                if (forward.sqrMagnitude > 1e-6f && palm.sqrMagnitude > 1e-6f)
                    hand.Rotation = Quaternion.LookRotation(forward, -palm);

                // 손 중심 = 손목·검지·새끼의 가운데. 앞뒤는 화면에서 짧아 보이는 만큼 앞으로
                Vector3 toCenter = (w + i + p) / 3f - w;
                handCenter += new Vector3(toCenter.x, toCenter.y, HiddenDepth(HandCenterDistance, toCenter));
            }
            else
            {
                handCenter += hand.Rotation * Vector3.forward * HandCenterDistance;
            }

            // 글러브 피벗은 손목 쪽 끝이라, 글러브 가운데가 손 중심에 오도록 뒤로 당겨서 둔다
            // 좌우·위아래는 PositionScale, 앞뒤는 이미 PunchDepthScale이 들어가 있음
            Vector3 spread = new Vector3(handCenter.x * PositionScale, handCenter.y * PositionScale, handCenter.z);
            Vector3 position = ShoulderOffset + spread - hand.Rotation * Vector3.forward * GloveCenter;
            Vector3 velocity = hand.Has && dt > 0.001f ? (position - hand.Position) / dt : Vector3.zero;
            hand.Velocity = Vector3.Lerp(hand.Velocity, velocity, VelocityBlend);
            hand.Position = position;
            hand.Has = true;
        }

        // 가장 길게 보였던 길이 full 대비 지금 seen만큼 보이면, 뼈가 카메라 쪽으로 기운 비율 (0 = 옆으로, 1 = 정면으로 찌름)
        private static float Hidden(float seen, float full)
        {
            if (full < 1e-4f) return 0f;
            float ratio = Mathf.Clamp01(seen / (full * DepthDeadZone));   // 거의 다 보이면 0 (가만히 있을 때 떨림 제거)
            return Mathf.Sqrt(1f - ratio * ratio);
        }

        // 웹캠 화면에서 두 점 사이 길이 (세로는 화면 비율로 보정)
        private static float ScreenLength(List<NormalizedLandmark> screen, int a, int b, float aspect)
        {
            float dx = screen[a].x - screen[b].x;
            float dy = (screen[a].y - screen[b].y) * aspect;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        // 길이 length인 뼈가 화면(x, y)에서 segment만큼으로 보이면, 나머지는 카메라 쪽으로 숨은 깊이
        private static float HiddenDepth(float length, Vector3 segment)
            => Mathf.Sqrt(Mathf.Max(0f, length * length - (segment.x * segment.x + segment.y * segment.y)));

        // MediaPipe 월드 좌표(x 화면 오른쪽, y 아래, z 카메라에서 멀어짐) → 1인칭(x 플레이어 오른쪽, y 위, z 앞 = 적 쪽)
        private static Vector3 ToFirstPerson(Vector3 v, float side) => new Vector3(v.x * side, -v.y, -v.z);

        private static bool Visible(List<Landmark> joints, int index) => (joints[index].visibility ?? 0f) >= MinVisibility;

        private static Vector3 Point(List<Landmark> joints, int index) => new Vector3(joints[index].x, joints[index].y, joints[index].z);
    }
}
