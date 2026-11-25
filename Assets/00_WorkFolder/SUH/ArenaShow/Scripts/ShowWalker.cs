using System;
using System.Collections.Generic;
using UnityEngine;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// 연출용 캐릭터 이동 (보스 입장). 경로(마커 목록)를 따라 일정한 속도로 걷는다.
    /// - Walk(n): n번 경로 시작점으로 순간이동한 뒤 걷기 시작. 끝나면 마지막 마커가 보는 방향으로 돌아서 멈춤.
    /// - Hide(): 입장 전에 숨김 (연출 시작 때). ReturnHome(): 원래(게임플레이) 자리로 (연출 끝/스킵 때).
    /// - Animator 에 walkState("WALK") 상태가 있으면 걷는 동안 그 상태를 재생하고,
    ///   없으면 idleState 를 유지한 채 몸을 위아래로 살짝 흔들어 걷는 느낌만 낸다.
    /// 높이(y)는 마커 높이를 그대로 따라간다 (계단 = 마커를 경사에 맞춰 배치).
    /// </summary>
    public class ShowWalker : MonoBehaviour
    {
        [Serializable]
        public class WalkPath
        {
            public string name = "Path";
            [Tooltip("지나갈 지점 (위치는 발 위치). 마지막 마커의 앞 방향(파란 축)으로 돌아서며 멈춘다")]
            public Transform[] points = Array.Empty<Transform>();
            [Min(0.05f)] public float speed = 1.3f;
        }

        public Animator animator;
        public List<WalkPath> paths = new List<WalkPath>();

        [Header("애니메이션")]
        [Tooltip("Animator 에 이 상태가 있으면 걷는 동안 재생 (없으면 idleState + 몸 흔들기)")]
        public string walkState = "WALK";
        public string idleState = "IDLE";
        [Min(0f)] public float crossFade = 0.25f;

        [Header("움직임")]
        [Tooltip("초당 회전 각도")]
        public float turnSpeed = 240f;
        [Tooltip("걷기 클립이 없을 때 몸 위아래 흔들림(m)")]
        public float bobHeight = 0.035f;
        public float stepsPerSecond = 1.8f;
        [Tooltip("걷기 클립이 없을 때 좌우 기울임(도)")]
        public float swayDegrees = 2f;

        [Header("카메라/조명이 따라갈 대상")]
        [Tooltip("캐릭터 가슴 높이를 따라다니는 빈 오브젝트 (샷의 lookAt, 조명 포커스용)")]
        public Transform lookTarget;
        public float lookHeight = 1.75f;

        public bool IsWalking => _path != null;

        Pose _home;
        bool _hasHome;
        Renderer[] _renderers = Array.Empty<Renderer>();
        bool[] _rendererWasOn = Array.Empty<bool>();
        bool _hidden;

        WalkPath _path;
        readonly List<Vector3> _pts = new List<Vector3>();
        readonly List<float> _cum = new List<float>();
        float _dist;
        float _yaw;
        float _walkTime;
        bool _arrived;
        float _finalYaw;
        bool _proceduralBob;

        void Reset() => animator = GetComponentInChildren<Animator>();

        void Awake()
        {
            CacheHome();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _rendererWasOn = new bool[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++) _rendererWasOn[i] = _renderers[i] != null && _renderers[i].enabled;
            UpdateLookTarget();
        }

        void CacheHome()
        {
            if (_hasHome) return;
            _home = new Pose(transform.position, transform.rotation);
            _hasHome = true;
        }

        // ---------------- 이벤트용 ----------------

        /// <summary>n번 경로 처음으로 옮기고 걷기 시작.</summary>
        public void Walk(int index)
        {
            CacheHome();
            if (index < 0 || index >= paths.Count || paths[index] == null) return;
            WalkPath p = paths[index];
            BuildPolyline(p);
            if (_pts.Count == 0) return;

            Show();
            _path = p;
            _dist = 0f;
            _walkTime = 0f;
            _arrived = _pts.Count < 2;

            Vector3 dir = _pts.Count > 1 ? _pts[1] - _pts[0] : transform.forward;
            dir.y = 0f;
            _yaw = dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir).eulerAngles.y : transform.eulerAngles.y;

            Transform last = LastPoint(p);
            _finalYaw = last != null ? last.eulerAngles.y : _yaw;

            _proceduralBob = !HasState(walkState);
            Play(_proceduralBob ? idleState : walkState);
            transform.SetPositionAndRotation(_pts[0], Quaternion.Euler(0f, _yaw, 0f));
            UpdateLookTarget();
        }

        /// <summary>n번 경로 시작점에 세워 보이게만 함 (걷지 않음). 등장 직전 실루엣용.</summary>
        public void PlaceAtStart(int index)
        {
            if (index < 0 || index >= paths.Count || paths[index] == null) return;
            WalkPath p = paths[index];
            Transform first = null;
            if (p.points != null)
                foreach (Transform t in p.points) if (t != null) { first = t; break; }
            if (first == null) return;
            Stop();
            Show();
            transform.SetPositionAndRotation(first.position, Quaternion.Euler(0f, first.eulerAngles.y, 0f));
            Play(idleState);
            UpdateLookTarget();
        }

        /// <summary>n번 경로의 끝 지점에 바로 세움 (걷지 않음).</summary>
        public void PlaceAtEnd(int index)
        {
            if (index < 0 || index >= paths.Count || paths[index] == null) return;
            Transform last = LastPoint(paths[index]);
            if (last == null) return;
            Stop();
            Show();
            transform.SetPositionAndRotation(last.position, Quaternion.Euler(0f, last.eulerAngles.y, 0f));
            Play(idleState);
            UpdateLookTarget();
        }

        /// <summary>렌더러를 모두 끔 (입장 전).</summary>
        public void Hide()
        {
            CacheHome();
            if (_hidden) return;
            _hidden = true;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _rendererWasOn[i] = _renderers[i].enabled;
                _renderers[i].enabled = false;
            }
        }

        public void Show()
        {
            if (!_hidden) return;
            _hidden = false;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].enabled = _rendererWasOn[i];
        }

        /// <summary>원래 자리(씬에 놓인 위치)로 돌아가 아이들. 연출 끝/스킵 때.</summary>
        public void ReturnHome()
        {
            Stop();
            Show();
            if (_hasHome) transform.SetPositionAndRotation(_home.position, _home.rotation);
            Play(idleState);
            UpdateLookTarget();
        }

        public void Stop() => _path = null;

        // ---------------- 이동 ----------------

        void Update()
        {
            if (_path != null) Step(Mathf.Min(Time.deltaTime, 0.05f));
            UpdateLookTarget();
        }

        void Step(float dt)
        {
            _walkTime += dt;
            float total = _cum.Count > 0 ? _cum[_cum.Count - 1] : 0f;

            if (!_arrived)
            {
                _dist = Mathf.Min(_dist + _path.speed * dt, total);
                Vector3 pos = PointAt(_dist, out Vector3 dir);
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-6f)
                    _yaw = Mathf.MoveTowardsAngle(_yaw, Quaternion.LookRotation(dir).eulerAngles.y, turnSpeed * dt);

                float roll = 0f;
                if (_proceduralBob)
                {
                    // 출발/도착 때 흔들림을 줄임
                    float k = Mathf.Clamp01(_walkTime / 0.4f) * Mathf.Clamp01((total - _dist) / 0.5f);
                    float ph = _walkTime * stepsPerSecond * Mathf.PI; // 걸음 하나 = 반 주기
                    pos.y += bobHeight * k * (0.5f - 0.5f * Mathf.Cos(2f * ph));
                    roll = swayDegrees * k * Mathf.Sin(ph);
                }

                transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, _yaw, roll));

                if (_dist >= total - 1e-4f)
                {
                    _arrived = true;
                    transform.position = _pts[_pts.Count - 1];
                    if (!_proceduralBob) Play(idleState);
                }
                return;
            }

            // 도착: 마지막 마커 방향으로 돌아섬
            _yaw = Mathf.MoveTowardsAngle(_yaw, _finalYaw, turnSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (Mathf.Abs(Mathf.DeltaAngle(_yaw, _finalYaw)) < 0.1f) _path = null;
        }

        void UpdateLookTarget()
        {
            if (lookTarget == null) return;
            Vector3 p = transform.position;
            if (_path != null && !_arrived && _pts.Count > 0) p = PointAt(_dist, out _); // 흔들림 없는 위치
            lookTarget.position = p + Vector3.up * lookHeight;
        }

        void BuildPolyline(WalkPath p)
        {
            _pts.Clear();
            _cum.Clear();
            if (p.points == null) return;
            foreach (Transform t in p.points)
                if (t != null) _pts.Add(t.position);
            float d = 0f;
            for (int i = 0; i < _pts.Count; i++)
            {
                if (i > 0) d += Vector3.Distance(_pts[i - 1], _pts[i]);
                _cum.Add(d);
            }
        }

        Vector3 PointAt(float dist, out Vector3 dir)
        {
            dir = transform.forward;
            if (_pts.Count == 1) return _pts[0];
            for (int i = 1; i < _pts.Count; i++)
            {
                if (dist > _cum[i] && i < _pts.Count - 1) continue;
                float seg = _cum[i] - _cum[i - 1];
                float t = seg > 1e-5f ? Mathf.Clamp01((dist - _cum[i - 1]) / seg) : 1f;
                dir = _pts[i] - _pts[i - 1];
                // 꺾이는 곳 근처에서 방향을 미리 돌림
                if (i < _pts.Count - 1 && _cum[i] - dist < 0.6f)
                    dir = Vector3.Lerp(dir.normalized, (_pts[i + 1] - _pts[i]).normalized, 1f - (_cum[i] - dist) / 0.6f);
                return Vector3.Lerp(_pts[i - 1], _pts[i], t);
            }
            return _pts[_pts.Count - 1];
        }

        static Transform LastPoint(WalkPath p)
        {
            if (p.points == null) return null;
            for (int i = p.points.Length - 1; i >= 0; i--)
                if (p.points[i] != null) return p.points[i];
            return null;
        }

        // ---------------- 애니메이터 ----------------

        bool HasState(string state)
        {
            if (string.IsNullOrEmpty(state) || animator == null || !animator.isActiveAndEnabled) return false;
            return animator.HasState(0, Animator.StringToHash(state));
        }

        void Play(string state)
        {
            if (!HasState(state)) return;
            if (animator.GetCurrentAnimatorStateInfo(0).IsName(state) && !animator.IsInTransition(0)) return;
            animator.CrossFadeInFixedTime(state, crossFade);
        }

        // ---------------- 에디터 ----------------

        void OnDrawGizmosSelected()
        {
            for (int i = 0; i < paths.Count; i++)
            {
                WalkPath p = paths[i];
                if (p == null || p.points == null) continue;
                Gizmos.color = Color.HSVToRGB((0.02f + i * 0.17f) % 1f, 0.8f, 1f);
                Transform prev = null;
                foreach (Transform t in p.points)
                {
                    if (t == null) continue;
                    Gizmos.DrawWireSphere(t.position, 0.25f);
                    if (prev != null) Gizmos.DrawLine(prev.position, t.position);
                    prev = t;
                }
                if (prev != null) Gizmos.DrawRay(prev.position + Vector3.up * 0.1f, prev.forward * 1.2f);
            }
        }
    }
}
