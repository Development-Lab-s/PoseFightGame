using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.Boss
{
    public class BoxerFootwork : MonoBehaviour
    {
        [SerializeField] private Transform body;
        [SerializeField] private EnemyMovePositions ringPoints;

        private const float Bpm = 120f;
        private const float Beat = 60f / Bpm;

        private const float HalfGap = 1.1f;         
        private const float CircleSpeed = 30f;      
        private const float SpeedSharpness = 2.5f;   
        private const float BeatPush = 0.35f;        
        private const int TurnEveryMin = 4;          
        private const int TurnEveryMax = 8;

        private const float SpotJitter = 0.4f;      
        private const float WanderSmoothTime = 1.5f;
        private const float WanderMaxSpeed = 1.2f;
        private const int WanderEvery = 6;

        private const float HopHeight = 0.05f;       
        private const float SwayRange = 0.1f;        
        private const float DepthRange = 0.15f;     
        private const float TwistAngle = 12f;       
        private const float MoveLean = 6f;           

        private const int WeaveEvery = 4;
        private const float WeaveSide = 0.22f;
        private const float WeaveDip = 0.15f;
        private const float WeaveLean = 14f;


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

            _speed = Mathf.Lerp(_speed, _targetSpeed, dt * SpeedSharpness);
            float push = 1f - BeatPush + BeatPush * BeatWave();
            _angle += _speed * push * dt;

            _pivot = Vector3.SmoothDamp(_pivot, _pivotTarget, ref _pivotVelocity, WanderSmoothTime, WanderMaxSpeed);

            transform.SetPositionAndRotation(_pivot + Forward(_angle) * HalfGap, Quaternion.Euler(0f, _angle, 0f));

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

        private void UpdateBody()
        {
            Vector3 toward = TowardView();
            Vector3 right = Vector3.Cross(toward, Vector3.up);
            float move = _speed / CircleSpeed; 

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


        private static float BeatWave() => 0.5f + 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / Beat);

        private static Vector3 Forward(float angle) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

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
