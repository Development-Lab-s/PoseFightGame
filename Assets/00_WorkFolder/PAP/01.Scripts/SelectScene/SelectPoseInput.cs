using System;
using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    // 선택씬 웹캠 입력: 팔을 옆으로 휘두르면 Swiped(-1 왼쪽 / +1 오른쪽), 주먹을 카메라 쪽으로 지르면 Punched.
    // 웹캠 화면 좌표만 쓴다 (MediaPipe 앞뒤 값은 부정확). 좌우는 플레이어 몸 기준 (PoseCatalog와 같은 규칙).
    public sealed class SelectPoseInput : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;

        public event Action<int> Swiped;
        public event Action Punched;

        private const float SwipeDistance = 1.0f;     // 손목이 옆으로 이만큼(어깨너비 단위) 휘둘러져야 스와이프
        private const float SwipeWindow = 0.35f;      // 그 거리를 이 시간(초) 안에 움직여야 함
        private const float PunchShortRatio = 0.5f;   // 팔이 가장 길게 보였을 때의 절반보다 짧아 보이면 = 카메라 쪽으로 뻗음
        private const float PunchNearShoulder = 0.9f; // 그때 손목이 어깨 앞(어깨너비 단위 안쪽)에 있어야 함 (옆으로 뻗은 건 제외)
        private const float Cooldown = 0.6f;          // 한 번 인식 후 쉬는 시간 (팔 되돌리는 동작 무시)
        private const float LengthDecay = 0.999f;     // 기억한 최대 팔 길이가 결과마다 줄어드는 비율
        private const float MinVisibility = 0.5f;
        private const float MinShoulderWidth = 0.03f;

        private long _lastTimestamp = -1;
        private float _cooldownUntil;
        private readonly Queue<(float Time, float Left, float Right)> _samples = new();   // 손목 옆 위치 (+ = 플레이어 왼쪽)
        private readonly float[] _armSeen = new float[2];       // 팔이 가장 길게 보였던 길이 (왼팔, 오른팔)
        private readonly bool[] _punching = new bool[2];

        private List<NormalizedLandmark> _joints;
        private float _aspect;
        private float _width;

        private void Update()
        {
            if (runner == null || runner.LatestTimestamp == _lastTimestamp) return;   // 새 인식 결과가 올 때만
            _lastTimestamp = runner.LatestTimestamp;
            var poses = runner.LatestResult.poseLandmarks;
            if (poses == null || poses.Count == 0 || poses[0].landmarks == null || poses[0].landmarks.Count < 17) return;
            _joints = poses[0].landmarks;

            int leftOffset = runner.Source != null && runner.Source.isFrontFacing ? 1 : 0;
            int leftShoulder = 11 + leftOffset, rightShoulder = 12 - leftOffset;
            _aspect = runner.Source != null && runner.Source.textureWidth > 0
                ? runner.Source.textureHeight / (float)runner.Source.textureWidth : 9f / 16f;
            _width = Distance(leftShoulder, rightShoulder);
            if (_width < MinShoulderWidth) return;

            bool punch = ReadPunch(0, leftOffset) | ReadPunch(1, 1 - leftOffset);
            int swipe = ReadSwipe(leftShoulder, rightShoulder, leftOffset);
            float now = Time.unscaledTime;
            if (now < _cooldownUntil || (!punch && swipe == 0)) return;

            _cooldownUntil = now + Cooldown;
            _samples.Clear();
            if (punch) Punched?.Invoke();   // 주먹이 우선 (지를 때 손이 옆으로 조금 움직여도 스와이프 아님)
            else Swiped?.Invoke(swipe);
        }

        // 카메라 쪽으로 뻗은 팔은 화면에서 짧아 보인다. 짧아지는 순간 한 번 true.
        private bool ReadPunch(int arm, int o)
        {
            int shoulder = 11 + o, elbow = 13 + o, wrist = 15 + o;
            if (!Visible(shoulder) || !Visible(elbow) || !Visible(wrist)) return false;

            float seen = (Distance(shoulder, elbow) + Distance(elbow, wrist)) / _width;
            _armSeen[arm] = Mathf.Max(_armSeen[arm] * LengthDecay, seen);
            bool inFront = Mathf.Abs(_joints[wrist].x - _joints[shoulder].x) / _width < PunchNearShoulder
                           && Mathf.Abs(_joints[wrist].y - _joints[shoulder].y) * _aspect / _width < PunchNearShoulder;
            bool punching = seen < _armSeen[arm] * PunchShortRatio && inFront;
            bool started = punching && !_punching[arm];
            _punching[arm] = punching;
            return started;
        }

        // 최근 SwipeWindow초 안에 손목이 옆으로 SwipeDistance 이상 움직였으면 그 방향 (-1 왼쪽, +1 오른쪽)
        private int ReadSwipe(int leftShoulder, int rightShoulder, int leftOffset)
        {
            float center = (_joints[leftShoulder].x + _joints[rightShoulder].x) * 0.5f;
            float toLeft = Mathf.Sign(_joints[leftShoulder].x - _joints[rightShoulder].x);   // 화면에서 플레이어 왼쪽 방향
            float Side(int wrist) => Visible(wrist) ? (_joints[wrist].x - center) * toLeft / _width : float.NaN;
            float left = Side(15 + leftOffset), right = Side(16 - leftOffset);

            float now = Time.unscaledTime;
            while (_samples.Count > 0 && now - _samples.Peek().Time > SwipeWindow) _samples.Dequeue();
            float swing = 0f;
            foreach (var sample in _samples)
            {
                float moved = Bigger(left - sample.Left, right - sample.Right);
                if (Mathf.Abs(moved) > Mathf.Abs(swing)) swing = moved;
            }
            _samples.Enqueue((now, left, right));
            return Mathf.Abs(swing) < SwipeDistance ? 0 : swing > 0f ? -1 : 1;
        }

        // 둘 중 더 크게 움직인 값 (안 보여서 NaN이면 무시)
        private static float Bigger(float a, float b)
        {
            if (float.IsNaN(a)) return float.IsNaN(b) ? 0f : b;
            if (float.IsNaN(b)) return a;
            return Mathf.Abs(a) >= Mathf.Abs(b) ? a : b;
        }

        // 웹캠 화면에서 두 관절 사이 길이 (세로는 화면 비율로 보정)
        private float Distance(int a, int b)
        {
            float dx = _joints[a].x - _joints[b].x;
            float dy = (_joints[a].y - _joints[b].y) * _aspect;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private bool Visible(int index) => (_joints[index].visibility ?? 0f) >= MinVisibility;
    }
}
