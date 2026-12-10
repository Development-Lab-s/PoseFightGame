using System;
using System.Collections.Generic;
using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ShowWalker : MonoBehaviour, IShowResettable
    {
        [Serializable]
        public sealed class WalkPath
        {
            public string name = "Path";
            public Transform[] points = Array.Empty<Transform>();
            public float speed = 1.3f;
        }

        private const float MaxStep = .05f;
        private const float CornerLead = .6f;
        private const float StartEase = .4f;
        private const float StopEase = .5f;
        private const float SettleAngle = .1f;

        [SerializeField] private List<WalkPath> paths = new();
        [SerializeField] private string walkState = "WALK";
        [SerializeField] private string idleState = "IDLE";
        [SerializeField] private float crossFade = .25f;
        [SerializeField] private float turnSpeed = 240f;
        [SerializeField] private float bobHeight = .035f;
        [SerializeField] private float stepsPerSecond = 1.8f;
        [SerializeField] private float swayDegrees = 2f;
        [SerializeField] private Transform lookTarget;
        [SerializeField] private float lookHeight = 1.75f;

        private readonly List<Vector3> _points = new();
        private readonly List<float> _lengths = new();
        private Animator _animator;
        private Renderer[] _renderers;
        private bool[] _visible;
        private Pose _home;
        private WalkPath _path;
        private int _walkHash;
        private int _idleHash;
        private float _distance;
        private float _walkTime;
        private float _yaw;
        private float _finalYaw;
        private bool _arrived;
        private bool _bobbing;
        private bool _hidden;

        public List<WalkPath> Paths => paths;
        public Transform LookTarget => lookTarget;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _visible = Array.ConvertAll(_renderers, part => part.enabled);
            _home = new Pose(transform.position, transform.rotation);
            _walkHash = Animator.StringToHash(walkState);
            _idleHash = Animator.StringToHash(idleState);
            UpdateLookTarget();
        }

        private void Update()
        {
            if (_path != null) Step(Mathf.Min(Time.deltaTime, MaxStep));
            UpdateLookTarget();
        }

        public void Walk(int index)
        {
            WalkPath path = paths[index];
            Transform[] points = path.points;
            BuildPolyline(points);
            Show();
            _path = path;
            _distance = 0f;
            _walkTime = 0f;
            _arrived = _points.Count < 2;
            _yaw = _arrived ? transform.eulerAngles.y : Yaw(_points[1] - _points[0], transform.eulerAngles.y);
            _finalYaw = points[points.Length - 1].eulerAngles.y;
            _bobbing = !_animator.HasState(0, _walkHash);
            Play(_bobbing ? _idleHash : _walkHash);
            transform.SetPositionAndRotation(_points[0], Quaternion.Euler(0f, _yaw, 0f));
            UpdateLookTarget();
        }

        public void PlaceAtStart(int index) => Place(paths[index].points[0]);

        public void PlaceAtEnd(int index)
        {
            Transform[] points = paths[index].points;
            Place(points[points.Length - 1]);
        }

        public void Hide()
        {
            if (_hidden) return;
            _hidden = true;
            for (int i = 0; i < _renderers.Length; i++)
            {
                _visible[i] = _renderers[i].enabled;
                _renderers[i].enabled = false;
            }
        }

        public void ReturnHome()
        {
            _path = null;
            Show();
            transform.SetPositionAndRotation(_home.position, _home.rotation);
            Play(_idleHash);
            UpdateLookTarget();
        }

        public void ResetShow() => ReturnHome();

        private void Place(Transform marker)
        {
            _path = null;
            Show();
            transform.SetPositionAndRotation(marker.position, Quaternion.Euler(0f, marker.eulerAngles.y, 0f));
            Play(_idleHash);
            UpdateLookTarget();
        }

        private void Show()
        {
            if (!_hidden) return;
            _hidden = false;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = _visible[i];
        }

        private void Step(float dt)
        {
            _walkTime += dt;
            if (_arrived)
            {
                Settle(dt);
                return;
            }

            float total = _lengths[_lengths.Count - 1];
            _distance = Mathf.Min(_distance + _path.speed * dt, total);
            Vector3 position = PointAt(_distance, out Vector3 direction);
            _yaw = Mathf.MoveTowardsAngle(_yaw, Yaw(direction, _yaw), turnSpeed * dt);
            float roll = _bobbing ? Bob(total, ref position) : 0f;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, _yaw, roll));
            if (_distance < total - 1e-4f) return;

            _arrived = true;
            transform.position = _points[_points.Count - 1];
            if (!_bobbing) Play(_idleHash);
        }

        private float Bob(float total, ref Vector3 position)
        {
            float ease = Mathf.Clamp01(_walkTime / StartEase) * Mathf.Clamp01((total - _distance) / StopEase);
            float phase = _walkTime * stepsPerSecond * Mathf.PI;
            position.y += bobHeight * ease * (.5f - .5f * Mathf.Cos(2f * phase));
            return swayDegrees * ease * Mathf.Sin(phase);
        }

        private void Settle(float dt)
        {
            _yaw = Mathf.MoveTowardsAngle(_yaw, _finalYaw, turnSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (Mathf.Abs(Mathf.DeltaAngle(_yaw, _finalYaw)) < SettleAngle) _path = null;
        }

        private void UpdateLookTarget()
        {
            Vector3 position = _path != null && !_arrived ? PointAt(_distance, out _) : transform.position;
            lookTarget.position = position + Vector3.up * lookHeight;
        }

        private void BuildPolyline(Transform[] points)
        {
            _points.Clear();
            _lengths.Clear();
            float length = 0f;
            foreach (Transform point in points)
            {
                if (_points.Count > 0) length += Vector3.Distance(_points[_points.Count - 1], point.position);
                _points.Add(point.position);
                _lengths.Add(length);
            }
        }

        private Vector3 PointAt(float distance, out Vector3 direction)
        {
            direction = transform.forward;
            if (_points.Count == 1) return _points[0];

            int segment = 1;
            while (segment < _points.Count - 1 && distance > _lengths[segment]) segment++;
            float span = _lengths[segment] - _lengths[segment - 1];
            float rate = span > 1e-5f ? Mathf.Clamp01((distance - _lengths[segment - 1]) / span) : 1f;
            float ahead = _lengths[segment] - distance;
            direction = _points[segment] - _points[segment - 1];
            if (segment < _points.Count - 1 && ahead < CornerLead)
                direction = Vector3.Lerp(direction.normalized, (_points[segment + 1] - _points[segment]).normalized, 1f - ahead / CornerLead);
            return Vector3.Lerp(_points[segment - 1], _points[segment], rate);
        }

        private void Play(int state)
        {
            if (!_animator.HasState(0, state)) return;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == state && !_animator.IsInTransition(0)) return;
            _animator.CrossFadeInFixedTime(state, crossFade);
        }

        private static float Yaw(Vector3 direction, float fallback)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction).eulerAngles.y : fallback;
        }

        private void OnDrawGizmosSelected()
        {
            for (int i = 0; i < paths.Count; i++)
            {
                Gizmos.color = Color.HSVToRGB((.02f + i * .17f) % 1f, .8f, 1f);
                DrawPath(paths[i].points);
            }
        }

        private static void DrawPath(Transform[] points)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Gizmos.DrawWireSphere(points[i].position, .25f);
                if (i > 0) Gizmos.DrawLine(points[i - 1].position, points[i].position);
            }

            Transform last = points[points.Length - 1];
            Gizmos.DrawRay(last.position + Vector3.up * .1f, last.forward * 1.2f);
        }
    }
}
