using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace _00_WorkFolder.PAP._01.Scripts
{
    // 화면 RGB 분리(색수차). 항상 살짝 켜두고 상황에 따라 세기를 바꾼다.
    // 세기 = 기본(체력이 낮을수록 강해짐) + 박자 펄스 + 긴장(적 공격 준비) + 충격(맞음 / 때림 / 전투 시작)
    public class RgbSplitDirector : MonoBehaviour
    {
        [SerializeField] private Volume volume;
        [SerializeField] private HealthSystem health;

        private const float Bpm = 120f;
        private const float Beat = 60f / Bpm;

        // 기본 세기: 시작 체력(최대치의 절반)에서 바닥으로 갈수록 Calm → Danger
        private const float CalmBase = 0.18f;
        private const float DangerBase = 0.45f;
        private const float BaseSettleTime = 0.5f;

        // 박자마다 살짝 튀었다가 빠진다
        private const float BeatPulse = 0.1f;
        private const float BeatSharpness = 6f;   // 클수록 짧게 튄다

        // 적이 공격을 준비하는 동안
        private const float TensionLevel = 0.35f;
        private const float TensionTime = 0.2f;

        // 충격: 세게 튀었다가 시간 동안 빠진다
        private const float IntroKick = 1f;
        private const float IntroTime = 1.6f;
        private const float HitKick = 1f;         // 내가 맞았을 때
        private const float HitTime = 0.45f;
        private const float PunchKickMin = 0.35f; // 내가 때렸을 때 (Bad ~ Perfect)
        private const float PunchKick = 1f;
        private const float PunchTimeMin = 0.25f;
        private const float PunchTime = 0.45f;

        private ChromaticAberration _rgb;
        private float _base = CalmBase;
        private float _tension;
        private float _impact;
        private int _lastHealth = -1;
        private Tween _baseTween;
        private Tween _tensionTween;
        private Tween _impactTween;

        private void Awake()
        {
            VolumeProfile profile = volume.profile;   // 실행 중에만 쓰는 복사본 (에셋은 안 바뀐다)
            if (!profile.TryGet(out _rgb)) _rgb = profile.Add<ChromaticAberration>();
            _rgb.active = true;
            _rgb.intensity.overrideState = true;
        }

        private void OnEnable() => health.OnHealthBarChanged.AddListener(OnHealthChanged);

        private void OnDisable() => health.OnHealthBarChanged.RemoveListener(OnHealthChanged);

        private void Start() => Kick(IntroKick, IntroTime);

        private void Update()
        {
            float beatPhase = Mathf.Repeat(Time.time, Beat) / Beat;
            float beat = Mathf.Exp(-BeatSharpness * beatPhase) * BeatPulse;
            _rgb.intensity.value = Mathf.Clamp01(_base + beat + _tension + _impact);
        }

        // ---------- Enemy에서 호출 ----------

        public void Tension() => TweenTension(TensionLevel);

        public void Release() => TweenTension(0f);

        // ---------- 충격 (체력 변화 / 테스트 키) ----------

        public void Punch(int amount)
        {
            float s = Mathf.InverseLerp(1, 7, amount);
            Kick(Mathf.Lerp(PunchKickMin, PunchKick, s), Mathf.Lerp(PunchTimeMin, PunchTime, s));
        }

        public void Hit() => Kick(HitKick, HitTime);

        // ---------- 상황 ----------

        private void OnHealthChanged(int current, int max)
        {
            if (_lastHealth >= 0)
            {
                if (current < _lastHealth) Hit();
                else if (current > _lastHealth) Punch(current - _lastHealth);
            }
            _lastHealth = current;

            float danger = 1f - Mathf.Clamp01(current / (max * 0.5f));
            _baseTween?.Kill();
            _baseTween = DOTween.To(() => _base, x => _base = x, Mathf.Lerp(CalmBase, DangerBase, danger), BaseSettleTime)
                .SetLink(gameObject);
        }

        private void Kick(float strength, float time)
        {
            _impactTween?.Kill();
            _impact = Mathf.Max(_impact, strength);
            _impactTween = DOTween.To(() => _impact, x => _impact = x, 0f, time)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        private void TweenTension(float to)
        {
            _tensionTween?.Kill();
            _tensionTween = DOTween.To(() => _tension, x => _tension = x, to, TensionTime)
                .SetLink(gameObject);
        }
    }
}
