using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public sealed class FirstPersonGloves : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;

        private static readonly Vector3 ShoulderOffset = new Vector3(0f, -0.25f, 0.15f);
        private const float PositionScale = 1.5f;
        private const float DepthScale = 2.2f;
        private const float UpperArmLength = 0.3f;
        private const float ForearmLength = 0.3f;
        private const float FistAhead = 0.2f;
        private const float MinVisibility = 0.2f;
        private const float DepthDeadZone = 1f;
        private const float LengthDecay = 0.999f;

        private const float MinCutoff = 1f;
        private const float Beta = 4f;
        private const float RotationBeta = 0.5f;
        private const float DerivativeCutoff = 1f;
        private const float MaxPredict = 0.05f;

        private sealed class Hand
        {
            public Transform Glove;
            public bool Has;
            public Quaternion Rotation = Quaternion.identity;
            public Quaternion Shown = Quaternion.identity;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Depth;
            public float UpperSeen;
            public float ForeSeen;
        }

        private Hand[] _hands;
        private long _lastTimestamp = -1;
        private float _lastResultTime;

        private PoseFrame _frame;
        private Vector2 _screenCenter;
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
                float dt = _lastTimestamp < 0 ? 1f / 30f : (runner.Latest.Timestamp - _lastTimestamp) / 1000f;
                _lastTimestamp = runner.Latest.Timestamp;
                _lastResultTime = Time.unscaledTime;
                ReadResult(dt);
            }

            float ahead = Mathf.Min(Time.unscaledTime - _lastResultTime, MaxPredict);
            foreach (var hand in _hands)
            {
                if (!hand.Has || hand.Glove == null) continue;
                hand.Glove.localPosition = hand.Position + hand.Velocity * ahead;
                hand.Glove.localRotation = hand.Shown;
            }
        }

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
            if (!Visible(wrist)) return;
            bool hasElbow = Visible(elbow);

            float tilt = -1f;
            if (hasElbow)
            {
                float upper = _frame.Distance(shoulder, elbow) / _shoulderSeen;
                float fore = _frame.Distance(elbow, wrist) / _shoulderSeen;
                hand.UpperSeen = Mathf.Max(hand.UpperSeen * LengthDecay, upper);
                hand.ForeSeen = Mathf.Max(hand.ForeSeen * LengthDecay, fore);
                tilt = Hidden(fore, hand.ForeSeen);
                hand.Depth = Hidden(upper, hand.UpperSeen) * UpperArmLength + tilt * ForearmLength;

                Vector2 onScreen = (OnCamera(wrist) - OnCamera(elbow)).normalized;
                Vector3 forward = Vector3.Lerp(new Vector3(onScreen.x, onScreen.y, 0f), Vector3.forward, tilt);
                Vector3 up = Mathf.Abs(forward.normalized.y) > 0.9f ? Vector3.back : Vector3.up;
                if (forward.sqrMagnitude > 1e-6f) hand.Rotation = Quaternion.LookRotation(forward, up);
            }

            Vector2 fist = OnCamera(wrist);
            if (hasElbow) fist += (fist - OnCamera(elbow)) * FistAhead;
            Vector3 position = ShoulderOffset + new Vector3(fist.x * PositionScale, fist.y * PositionScale, hand.Depth * DepthScale);
            Filter(hand, position, dt);
        }

        private Vector2 OnCamera(int joint)
        {
            Vector2 offset = _frame.Points[joint] - _screenCenter;
            return new Vector2(offset.x, -offset.y) / _shoulderSeen;
        }

        private static float Hidden(float seen, float full)
        {
            if (full < 1e-4f) return 0f;
            float ratio = Mathf.Clamp01(seen / (full * DepthDeadZone));
            return Mathf.Sqrt(1f - ratio * ratio);
        }

        private bool Visible(int joint) => _frame.IsVisible(joint, MinVisibility);
    }
}
