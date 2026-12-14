using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class RgbSplitDirector : MonoBehaviour
    {
        [SerializeField] private Volume volume;

        private const float Bpm = 120f;
        private const float Beat = 60f / Bpm;

        private const float BaseLevel = 0.18f;

        private const float BeatPulse = 0.1f;
        private const float BeatSharpness = 6f;

        private const float TensionLevel = 0.35f;
        private const float TensionTime = 0.2f;

        private const float IntroKick = 1f;
        private const float IntroTime = 1.6f;

        private ChromaticAberration _rgb;
        private float _tension;
        private float _impact;
        private Tween _tensionTween;

        private void Awake()
        {
            VolumeProfile profile = volume.profile;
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
