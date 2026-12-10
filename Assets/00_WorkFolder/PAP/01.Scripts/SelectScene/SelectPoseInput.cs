using System;
using System.Collections.Generic;
using Mediapipe.Tasks.Components.Containers;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    // 선택씬 웹캠 입력: 팔을 옆으로 휘두르면 Swiped(-1 왼쪽 / +1 오른쪽), 주먹을 카메라 쪽으로 지르면 Punched.
    // 웹캠 화면 좌표만 쓴다. 좌우는 플레이어 몸 기준 (PoseCatalog와 같은 규칙). 길이는 전부 어깨너비 단위.
    public sealed class SelectPoseInput : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;

        public event Action<int> Swiped;
        public event Action Punched;

        private const float Window = 0.35f;            // 이 시간(초) 안의 움직임만 본다 (느린 움직임은 무시)
        private const float SwipeDistance = 0.9f;      // 손목이 옆으로 이만큼 움직이면 스와이프
        private const float SwipeFlatness = 1.5f;      // 옆 움직임이 위아래 움직임의 이 배 이상이어야 함 (손 들기 제외)
        private const float PunchShortRatio = 0.5f;    // 팔이 가장 길게 보였을 때의 이 비율보다 짧아 보이면 = 카메라 쪽으로 뻗음
        private const float PunchStartRatio = 0.8f;    // 직전엔 이만큼 길게 보였어야 함 (빠르게 짧아진 것만)
        private const float PunchMaxMove = 0.35f;      // 주먹 앞뒤로 두 손목이 화면에서 이보다 덜 움직였어야 함 (팔 들어 올리기·휘두르기 제외)
        private const float PunchMaxHeight = 0.8f;     // 주먹 낸 손목이 어깨 높이에서 이 안에 있어야 함
        private const float TwistLimit = 0.15f;        // 어깨너비가 이 비율 넘게 변하면 몸을 돌리는 중 (반대 팔이 카메라를 향해도 주먹 아님)
        private const float PunchConfirm = 0.25f;      // 주먹은 이 시간만큼 지켜보고 확정 (그 사이 손이 움직이거나 스와이프면 취소)
        private const float RepeatCooldown = 0.5f;     // 다음 동작 받기까지
        private const float ReturnCooldown = 1.0f;     // 반대 방향 스와이프 받기까지 (팔 되돌리는 동작 무시)
        private const float LengthDecay = 0.998f;      // 기억한 최대 팔 길이가 결과마다 줄어드는 비율
        private const float SwipeVisibility = 0.4f;    // 빠르게 휘두르면 흐려져서 조금 낮게
        private const float PunchVisibility = 0.3f;    // 카메라 쪽으로 뻗은 팔은 잘 안 보여서 낮게
        private const float MinShoulderWidth = 0.03f;

        private struct Arm { public bool Seen; public float X, Y, Length; }   // 손목 위치 (+X = 플레이어 왼쪽, +Y = 아래), 보이는 팔 길이 (0 = 안 보임)
        private struct Sample { public float Time, Width; public Arm Left, Right; }
        private readonly Queue<Sample> _history = new();
        private readonly float[] _longest = new float[2];
        private readonly bool[] _punching = new bool[2];
        private long _lastTimestamp = -1;
        private float _readyAt, _returnReadyAt;
        private int _lastSwipe;
        private int _punchArm = -1;   // 확정 기다리는 주먹 (0 왼팔, 1 오른팔, -1 없음)
        private float _punchAt;
        private Arm _punchLeft, _punchRight;   // 주먹 시작 때 두 손목

        private List<NormalizedLandmark> _joints;
        private float _aspect, _width, _centerX, _centerY, _toLeft;

        private void Update()
        {
            if (runner == null || runner.LatestTimestamp == _lastTimestamp) return;   // 새 인식 결과가 올 때만
            _lastTimestamp = runner.LatestTimestamp;
            var poses = runner.LatestResult.poseLandmarks;
            if (poses == null || poses.Count == 0 || poses[0].landmarks == null || poses[0].landmarks.Count < 17) return;
            _joints = poses[0].landmarks;

            int left = runner.Source != null && runner.Source.isFrontFacing ? 1 : 0;
            int leftShoulder = 11 + left, rightShoulder = 12 - left;
            _aspect = runner.Source != null && runner.Source.textureWidth > 0
                ? runner.Source.textureHeight / (float)runner.Source.textureWidth : 9f / 16f;
            _width = Distance(leftShoulder, rightShoulder);
            if (_width < MinShoulderWidth) return;
            _centerX = (_joints[leftShoulder].x + _joints[rightShoulder].x) * 0.5f;
            _centerY = (_joints[leftShoulder].y + _joints[rightShoulder].y) * 0.5f;
            _toLeft = Mathf.Sign(_joints[leftShoulder].x - _joints[rightShoulder].x);   // 화면에서 플레이어 왼쪽 방향

            float now = Time.unscaledTime;
            Arm leftArm = ReadArm(left, 0), rightArm = ReadArm(1 - left, 1);
            while (_history.Count > 0 && now - _history.Peek().Time > Window) _history.Dequeue();

            bool leftPunch = Punch(leftArm, 0, h => h.Left, h => h.Right, rightArm);
            bool rightPunch = Punch(rightArm, 1, h => h.Right, h => h.Left, leftArm);
            int swipe = Swipe(leftArm, h => h.Left);
            if (swipe == 0) swipe = Swipe(rightArm, h => h.Right);
            _history.Enqueue(new Sample { Time = now, Width = _width, Left = leftArm, Right = rightArm });

            // 주먹은 바로 확정하지 않고 지켜본다: 휘두르는 도중 팔이 잠깐 카메라를 향해도 짧아 보이기 때문
            if (_punchArm < 0 && (leftPunch || rightPunch))
            {
                _punchArm = leftPunch ? 0 : 1;
                _punchAt = now;
                _punchLeft = leftArm;
                _punchRight = rightArm;
            }
            if (_punchArm >= 0 && (swipe != 0 || Distance2D(leftArm, _punchLeft) > PunchMaxMove || Distance2D(rightArm, _punchRight) > PunchMaxMove))
                _punchArm = -1;   // 그 사이 어느 손이든 움직였으면 휘두르는 동작

            if (now < _readyAt) return;
            if (swipe != 0 && (swipe == _lastSwipe || now >= _returnReadyAt))   // 스와이프가 우선
            {
                Fired(now, swipe);
                Swiped?.Invoke(swipe);
            }
            else if (_punchArm >= 0 && now - _punchAt >= PunchConfirm)
            {
                Fired(now, 0);
                Punched?.Invoke();
            }
        }

        private void Fired(float now, int swipe)
        {
            _readyAt = now + RepeatCooldown;
            _returnReadyAt = now + ReturnCooldown;
            _lastSwipe = swipe;
            _punchArm = -1;
            _history.Clear();
        }

        private Arm ReadArm(int o, int index)
        {
            int shoulder = 11 + o, elbow = 13 + o, wrist = 15 + o;
            var arm = new Arm
            {
                Seen = Visible(wrist, SwipeVisibility),
                X = (_joints[wrist].x - _centerX) * _toLeft / _width,
                Y = (_joints[wrist].y - _centerY) * _aspect / _width,
            };
            if (Visible(shoulder, PunchVisibility) && Visible(elbow, PunchVisibility) && Visible(wrist, PunchVisibility))
            {
                arm.Length = (Distance(shoulder, elbow) + Distance(elbow, wrist)) / _width;
                _longest[index] = Mathf.Max(_longest[index] * LengthDecay, arm.Length);
            }
            return arm;
        }

        // 길게 보이던 팔이 손목은 화면에서 그 자리인 채(위아래도) 갑자기 짧아짐 = 카메라 쪽으로 지름.
        // 반대 손이 움직이는 중이거나 몸을 돌리는 중(어깨너비 변화)이면 스와이프 동작이라 제외. 짧아지는 순간 한 번 true.
        private bool Punch(Arm now, int index, Func<Sample, Arm> pick, Func<Sample, Arm> otherPick, Arm other)
        {
            bool punching = false;
            if (now.Length > 0f && now.Length < _longest[index] * PunchShortRatio && Mathf.Abs(now.Y) < PunchMaxHeight)
            {
                bool calm = true;
                foreach (var sample in _history)
                {
                    Arm before = pick(sample);
                    if (before.Length >= _longest[index] * PunchStartRatio && Distance2D(now, before) < PunchMaxMove)
                        punching = true;
                    if (Mathf.Abs(other.X - otherPick(sample).X) > PunchMaxMove || Mathf.Abs(_width / sample.Width - 1f) > TwistLimit)
                        calm = false;
                }
                punching &= calm;
            }
            bool started = punching && !_punching[index];
            _punching[index] = (punching || _punching[index]) && now.Length < _longest[index] * PunchStartRatio;   // 팔을 다시 펴야 다음 주먹
            return started;
        }

        // 최근에 손목이 옆으로 크게 (위아래보다 훨씬 더) 움직였으면 그 방향 (-1 왼쪽, +1 오른쪽)
        private int Swipe(Arm now, Func<Sample, Arm> pick)
        {
            if (!now.Seen) return 0;
            foreach (var sample in _history)
            {
                Arm before = pick(sample);
                if (!before.Seen) continue;
                float dx = now.X - before.X, dy = now.Y - before.Y;
                if (Mathf.Abs(dx) >= SwipeDistance && Mathf.Abs(dx) >= Mathf.Abs(dy) * SwipeFlatness)
                    return dx > 0f ? -1 : 1;   // 플레이어 왼쪽으로 움직이면 -1
            }
            return 0;
        }

        private static float Distance2D(Arm a, Arm b) => new Vector2(a.X - b.X, a.Y - b.Y).magnitude;

        // 웹캠 화면에서 두 관절 사이 길이 (세로는 화면 비율로 보정)
        private float Distance(int a, int b)
        {
            float dx = _joints[a].x - _joints[b].x;
            float dy = (_joints[a].y - _joints[b].y) * _aspect;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private bool Visible(int index, float min) => (_joints[index].visibility ?? 0f) >= min;
    }
}
