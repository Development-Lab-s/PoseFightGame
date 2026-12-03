using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.Boss
{
    // 복서 서클링.
    // 카메라(플레이어)는 이 오브젝트 뒤에 붙어 같이 돌기 때문에,
    // 적과 플레이어 사이 "가운데 점"을 축으로 이 오브젝트를 돌리면 둘이 서로 마주 보며 원을 그리며 돈다.
    // 이동·회전·몸 흔들림은 Update에서 끊김 없이 계산하고, 방향 전환·위빙·거리 조절만 DOTween으로 부드럽게 바꾼다.
    public class BoxerFootwork : MonoBehaviour
    {
        [SerializeField] private Transform body;
        [SerializeField] private EnemyMovePositions ringPoints;

        private const float Bpm = 120f;
        private const float Beat = 60f / Bpm;

        // 서클링
        private const float HalfGap = 1.1f;          // 적 ~ 가운데 점 거리 (카메라 거리 2.2의 절반)
        private const float CircleSpeed = 30f;       // 도는 속도 (도/초)
        private const float SpeedSharpness = 2.5f;   // 속도가 바뀌는 빠르기 (작을수록 묵직하게)
        private const float BeatPush = 0.35f;        // 박자마다 발로 밀어내는 느낌 (0이면 일정 속도)
        private const int TurnEveryMin = 4;          // 몇 박자마다 방향을 바꿀지 (최소~최대)
        private const int TurnEveryMax = 8;

        // 링 위 자리 옮기기: 링 포인트(모서리·가장자리)를 차례로 돌아다닌다
        private const float SpotJitter = 0.4f;       // 포인트 근처 어디쯤 설지 (매번 조금씩 다르게)
        private const float WanderSmoothTime = 1.5f;
        private const float WanderMaxSpeed = 1.2f;
        private const int WanderEvery = 6;

        // 몸
        private const float HopHeight = 0.05f;       // 박자마다 통통
        private const float SwayRange = 0.1f;        // 2박에 한 번 좌우로 흔들기
        private const float DepthRange = 0.15f;      // 앞뒤로 거리 재기
        private const float TwistAngle = 12f;        // 도는 쪽으로 몸통 틀기
        private const float MoveLean = 6f;           // 도는 쪽으로 기울기

        // 위빙
        private const int WeaveEvery = 4;
        private const float WeaveSide = 0.22f;
        private const float WeaveDip = 0.15f;
        private const float WeaveLean = 14f;

        // 공격: 뒤로 당겼다가(윈드업) → 앞으로 들어가고(런지) → 제자리로
        private const float WindUpDistance = 0.15f;
        private const float WindUpTime = 0.2f;
        private const float LungeDistance = 0.6f;
        private const float LungeTime = 0.12f;
        private const float RecoverTime = 0.35f;

        private Transform _view;
        private Vector3 _center;
        private Vector3 _pivot;
        private Vector3 _pivotTarget;
        private Vector3 _pivotVelocity;
        private float _angle;
        private float _speed;
        private float _targetSpeed;
        private int _beat;
        private int _nextTurnBeat;
        private bool _isAttacking;

        private Vector3 _bodyHome;
        private Quaternion _bodyHomeRotation;
        private float _depth;
        private float _weave;
        private float _weaveSide = 1f;
        private float _attackDepth;
        private Tween _depthTween;
        private Tween _weaveTween;
        private Tween _attackTween;

        private void Awake()
        {
            _bodyHome = body.localPosition;
            _bodyHomeRotation = body.localRotation;

            _angle = transform.eulerAngles.y;
            _pivot = transform.position - Forward(_angle) * HalfGap;
            _center = RingCenter();
            _pivotTarget = _pivot;
        }

        private void Start()
        {
            _view = Camera.main != null ? Camera.main.transform : null;
            PickNewDirection();
            PickNewSpot();

            DOTween.Sequence()
                .AppendInterval(Beat)
                .AppendCallback(OnBeat)
                .SetLoops(-1)
                .SetLink(gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // 1) 도는 속도: 목표 속도로 부드럽게 따라가고, 박자마다 살짝 밀어낸다
            _speed = Mathf.Lerp(_speed, _targetSpeed, dt * SpeedSharpness);
            float push = 1f - BeatPush + BeatPush * BeatWave();
            _angle += _speed * push * dt;

            // 2) 가운데 점은 링 안에서 천천히 옮겨 다닌다
            _pivot = Vector3.SmoothDamp(_pivot, _pivotTarget, ref _pivotVelocity, WanderSmoothTime, WanderMaxSpeed);

            // 3) 가운데 점 기준으로 위치·회전을 같이 정한다 → 플레이어를 계속 마주 본 채로 돈다
            transform.SetPositionAndRotation(_pivot + Forward(_angle) * HalfGap, Quaternion.Euler(0f, _angle, 0f));

            // 4) 몸 (바운스·흔들기·틀기·기울기·위빙·공격)
            UpdateBody();
        }

        private void OnBeat()
        {
            _beat++;
            if (_isAttacking) return;

            if (_beat >= _nextTurnBeat) PickNewDirection();
            if (_beat % WanderEvery == 0) PickNewSpot();

            if (_beat % WeaveEvery == 0) Weave();
            else if (_beat % 2 == 0) ChangeDistance();
        }

        // ---------- 박자마다 고르는 것들 ----------

        private void PickNewDirection()
        {
            float dir = Random.value < 0.5f ? -1f : 1f;
            _targetSpeed = CircleSpeed * dir * Random.Range(0.6f, 1f);
            _nextTurnBeat = _beat + Random.Range(TurnEveryMin, TurnEveryMax + 1);
        }

        private void PickNewSpot()
        {
            Vector3 spot = ringPoints != null ? ringPoints.GetNextPoint().position : _center;
            Vector2 jitter = Random.insideUnitCircle * SpotJitter;
            _pivotTarget = new Vector3(spot.x + jitter.x, _pivot.y, spot.z + jitter.y);
        }

        private void ChangeDistance()
        {
            _depthTween?.Kill();
            _depthTween = DOTween.To(() => _depth, x => _depth = x, Random.Range(-DepthRange, DepthRange), Beat * 1.5f)
                .SetEase(Ease.InOutSine)
                .SetLink(gameObject);
        }

        private void Weave()
        {
            _weaveSide = Random.value < 0.5f ? -1f : 1f;
            _weaveTween?.Kill();
            _weaveTween = DOTween.Sequence()
                .Append(DOTween.To(() => _weave, x => _weave = x, 1f, Beat * 0.4f).SetEase(Ease.OutQuad))
                .Append(DOTween.To(() => _weave, x => _weave = x, 0f, Beat * 0.6f).SetEase(Ease.InOutQuad))
                .SetLink(gameObject);
        }

        // ---------- 몸 ----------

        private void UpdateBody()
        {
            Vector3 toward = TowardView();
            Vector3 right = Vector3.Cross(toward, Vector3.up);   // 플레이어가 볼 때 오른쪽 = 양수 속도로 도는 쪽
            float move = _speed / CircleSpeed;                    // -1 ~ 1, 어느 쪽으로 도는 중인지

            float hop = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI / Beat)) * HopHeight;
            float sway = Mathf.Sin(Time.time * Mathf.PI / (Beat * 2f)) * SwayRange;
            float weaveSide = _weave * _weaveSide;

            body.localPosition = _bodyHome
                                 + right * (sway + weaveSide * WeaveSide)
                                 + toward * (_depth + _attackDepth)
                                 + Vector3.up * (hop - _weave * WeaveDip);

            float twist = -move * TwistAngle;
            float lean = move * MoveLean + weaveSide * WeaveLean;
            body.localRotation = Quaternion.AngleAxis(twist, Vector3.up)
                                 * Quaternion.AngleAxis(lean, toward)
                                 * _bodyHomeRotation;
        }

        // ---------- 공격 (Enemy에서 호출) ----------

        public void WindUp()
        {
            _isAttacking = true;
            _targetSpeed = 0f;
            _depthTween?.Kill();
            _depthTween = DOTween.To(() => _depth, x => _depth = x, 0f, WindUpTime).SetLink(gameObject);
            TweenAttackDepth(-WindUpDistance, WindUpTime, Ease.OutQuad);
        }

        public void Lunge()
        {
            TweenAttackDepth(LungeDistance, LungeTime, Ease.OutQuad);
        }

        public void Recover()
        {
            TweenAttackDepth(0f, RecoverTime, Ease.OutBack).OnComplete(() =>
            {
                _isAttacking = false;
                PickNewDirection();
            });
        }

        private Tween TweenAttackDepth(float to, float time, Ease ease)
        {
            _attackTween?.Kill();
            _attackTween = DOTween.To(() => _attackDepth, x => _attackDepth = x, to, time)
                .SetEase(ease)
                .SetLink(gameObject);
            return _attackTween;
        }

        // ---------- 도우미 ----------

        // 0~1, 박자 순간에 1 (발로 밀어내는 순간)
        private static float BeatWave() => 0.5f + 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / Beat);

        private static Vector3 Forward(float angle) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

        // 플레이어(카메라) 쪽, 이 오브젝트 기준 로컬 방향
        private Vector3 TowardView()
        {
            if (_view == null) return Vector3.back;

            Vector3 dir = _view.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return Vector3.back;
            return transform.InverseTransformDirection(dir.normalized);
        }

        private Vector3 RingCenter()
        {
            if (ringPoints == null || ringPoints.transform.childCount == 0) return _pivot;

            Vector3 sum = Vector3.zero;
            foreach (Transform point in ringPoints.transform) sum += point.position;
            Vector3 center = sum / ringPoints.transform.childCount;
            center.y = _pivot.y;
            return center;
        }
    }
}
