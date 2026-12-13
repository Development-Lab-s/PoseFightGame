using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace _00_WorkFolder.PAP._01.Scripts
{
    // 화면 RGB 분리(색수차). 항상 살짝 켜두고 상황에 따라 세기를 바꾼다.
    // 세기 = 기본 + 박자 펄스 + 긴장(적 공격 준비) + 전투 시작 충격
    // 맞음·때림 이펙트는 여기서 안 한다 (MMF_Player에서만)
    public class RgbSplitDirector : MonoBehaviour
    {
        [SerializeField] private Volume volume;

        private const float Bpm = 120f;
        private const float Beat = 60f / Bpm;

        private const float BaseLevel = 0.18f;    // 항상 켜두는 기본 세기

        // 박자마다 살짝 튀었다가 빠진다
        private const float BeatPulse = 0.1f;
        private const float BeatSharpness = 6f;   // 클수록 짧게 튄다

        // 적이 공격을 준비하는 동안
        private const float TensionLevel = 0.35f;
        private const float TensionTime = 0.2f;

        // 전투 시작 충격: 세게 튀었다가 시간 동안 빠진다
        private const float IntroKick = 1f;
        private const float IntroTime = 1.6f;

        private ChromaticAberration _rgb;
        private float _tension;
        private float _impact;
        private Tween _tensionTween;

        private void Awake()
        {
            VolumeProfile profile = volume.profile;   // 실행 중에만 쓰는 복사본 (에셋은 안 바뀐다)
            if (!profile.TryGet(out _rgb)) _rgb = profile.Add<ChromaticAberration>();
            _rgb.active = true;
            _rgb.intensity.overrideState = true;
        }

        private void Start()
        {
            _impact = IntroKick;
            DOTween.To(() => _impact, x => _impact = x, 0f, IntroTime)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        private void Update()
        {
            float beatPhase = Mathf.Repeat(Time.time, Beat) / Beat;
            float beat = Mathf.Exp(-BeatSharpness * beatPhase) * BeatPulse;
            _rgb.intensity.value = Mathf.Clamp01(BaseLevel + beat + _tension + _impact);
        }

        // ---------- Enemy에서 호출 ----------

        public void Tension() => TweenTension(TensionLevel);

        public void Release() => TweenTension(0f);

        private void TweenTension(float to)
        {
            _tensionTween?.Kill();
            _tensionTween = DOTween.To(() => _tension, x => _tension = x, to, TensionTime)
                .SetLink(gameObject);
        }
    }
}
