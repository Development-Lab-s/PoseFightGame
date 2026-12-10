using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // MediaPipe 포즈의 손(손목·검지·새끼 관절)으로 카메라 앞 1인칭 글러브의 위치와 회전을 따라가게 한다.
    // 글러브 기준: +Z = 주먹(손가락) 방향, +Y = 손등, -Y = 손바닥. 피벗 = 손목.
    public sealed class FirstPersonGloves : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;

        private static readonly Vector3 ShoulderOffset = new Vector3(0f, -0.25f, 0.15f);   // 카메라(눈) 기준 어깨 중앙 위치 (m)
        private const float PositionScale = 1f;      // 실제 손 이동(m) → 화면 속 글러브 이동 배율
        private const float MinVisibility = 0.4f;
        private const float Smooth = 20f;            // 클수록 손을 빨리 따라감 (떨림이 심하면 낮추기)

        private void LateUpdate()
        {
            if (runner == null) return;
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

            Follow(leftGlove, joints, left, center, side, false);
            Follow(rightGlove, joints, right, center, side, true);
        }

        private void Follow(Transform glove, List<Landmark> joints, int offset, Vector3 center, float side, bool isRight)
        {
            if (glove == null) return;
            int wrist = 15 + offset, pinky = 17 + offset, index = 19 + offset;
            if (!Visible(joints, wrist) || !Visible(joints, pinky) || !Visible(joints, index)) return;

            Vector3 w = Point(joints, wrist);
            Vector3 i = Point(joints, index);
            Vector3 p = Point(joints, pinky);
            Vector3 forward = ToFirstPerson((i + p) * 0.5f - w, side);                  // 손목 → 주먹
            Vector3 across = ToFirstPerson(i - p, side);                                 // 새끼 → 검지
            Vector3 palm = Vector3.Cross(forward, across) * (isRight ? 1f : -1f);       // 손바닥이 향하는 쪽
            if (forward.sqrMagnitude < 1e-6f || palm.sqrMagnitude < 1e-6f) return;

            Vector3 position = ShoulderOffset + ToFirstPerson(w - center, side) * PositionScale;
            Quaternion rotation = Quaternion.LookRotation(forward, -palm);
            float t = 1f - Mathf.Exp(-Smooth * Time.deltaTime);
            glove.localPosition = Vector3.Lerp(glove.localPosition, position, t);
            glove.localRotation = Quaternion.Slerp(glove.localRotation, rotation, t);
        }

        // MediaPipe 월드 좌표(x 화면 오른쪽, y 아래, z 카메라에서 멀어짐) → 1인칭(x 플레이어 오른쪽, y 위, z 앞 = 적 쪽)
        private static Vector3 ToFirstPerson(Vector3 v, float side) => new Vector3(v.x * side, -v.y, -v.z);

        private static bool Visible(List<Landmark> joints, int index) => (joints[index].visibility ?? 0f) >= MinVisibility;

        private static Vector3 Point(List<Landmark> joints, int index) => new Vector3(joints[index].x, joints[index].y, joints[index].z);
    }
}
