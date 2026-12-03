using _00_WorkFolder.SUH.BroadcastHUD.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ShowOverlay : MonoBehaviour
    {
        private const float FlashAttack = .04f;
        private const float FlashHold = .05f;
        private const float FlashTail = .2f;
        private const float SkipIdleAlpha = .55f;

        [SerializeField] private RectTransform letterboxTop;
        [SerializeField] private RectTransform letterboxBottom;
        [SerializeField] private Image fade;
        [SerializeField] private Image flashWhite;
        [SerializeField] private Image flashImage;
        [SerializeField] private LowerThirdView lowerThird;
        [SerializeField] private CanvasGroup skipHint;
        [SerializeField] private RectTransform skipRing;
        [SerializeField] private Image skipFill;
        [SerializeField] private float letterboxHeight = 118f;

        private Canvas _canvas;
        private TMP_FontAsset _font;
        private float _letterbox;
        private float _letterboxTarget;
        private float _letterboxSpeed = 1f;
        private float _fadeFrom;
        private float _fadeTo;
        private float _fadeRate = 1f;
        private float _fadeDuration;
        private float _flashTime = float.MaxValue;
        private float _flashDuration = .6f;
        private float _skipAlpha;
        private float _skipTarget;
        private float _skipProgress;
        private float _skipFocus;

        public float FadeAlpha => fade.color.a;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _font = OsFont.Create();
            OsFont.Apply(_font, this);
            ApplyLetterbox();
        }

        private void Update()
        {
            if (!_canvas.enabled) return;
            float dt = Time.deltaTime;
            UpdateLetterbox(dt);
            UpdateFade(dt);
            UpdateFlash(dt);
            UpdateSkipHint(Time.unscaledDeltaTime);
        }

        private void OnDestroy() => OsFont.Release(_font);

        public void SetVisible(bool visible) => _canvas.enabled = visible;

        public void SetLetterbox(float amount)
        {
            _letterbox = _letterboxTarget = Mathf.Clamp01(amount);
            ApplyLetterbox();
        }

        public void AnimateLetterbox(bool show, float duration)
        {
            _letterboxTarget = show ? 1f : 0f;
            _letterboxSpeed = 1f / Mathf.Max(.01f, duration);
        }

        public void SetFade(float alpha)
        {
            _fadeFrom = _fadeTo = alpha;
            _fadeRate = 1f;
            SetAlpha(fade, alpha);
        }

        public void FadeTo(float alpha, float duration)
        {
            if (duration <= 0f)
            {
                SetFade(alpha);
                return;
            }

            _fadeFrom = FadeAlpha;
            _fadeTo = alpha;
            _fadeDuration = duration;
            _fadeRate = 0f;
        }

        public void Flash(float duration)
        {
            _flashTime = 0f;
            _flashDuration = Mathf.Max(.05f, duration);
            flashWhite.gameObject.SetActive(true);
            flashImage.gameObject.SetActive(true);
        }

        public void ShowLowerThird(LowerThird card) => lowerThird.Show(card);

        public void HideLowerThird(bool instant) => lowerThird.Hide(instant);

        public void ShowSkipHint(bool show) => _skipTarget = show ? SkipIdleAlpha : 0f;

        public void SetSkipProgress(float progress)
        {
            _skipProgress = Mathf.Clamp01(progress);
            skipFill.fillAmount = _skipProgress;
        }

        public void ClearAll()
        {
            SetFade(0f);
            StopFlash();
            lowerThird.Hide(true);
            _skipTarget = _skipAlpha = 0f;
            skipHint.alpha = 0f;
            SetSkipProgress(0f);
        }

        private void UpdateLetterbox(float dt)
        {
            if (Mathf.Approximately(_letterbox, _letterboxTarget)) return;
            _letterbox = Mathf.MoveTowards(_letterbox, _letterboxTarget, _letterboxSpeed * dt);
            ApplyLetterbox();
        }

        private void ApplyLetterbox()
        {
            Vector2 size = new(0f, letterboxHeight * Smooth(_letterbox));
            letterboxTop.sizeDelta = size;
            letterboxBottom.sizeDelta = size;
        }

        private void UpdateFade(float dt)
        {
            if (_fadeRate >= 1f) return;
            _fadeRate = Mathf.Min(1f, _fadeRate + dt / _fadeDuration);
            SetAlpha(fade, Mathf.Lerp(_fadeFrom, _fadeTo, Smooth(_fadeRate)));
        }

        private void UpdateFlash(float dt)
        {
            float end = _flashDuration + FlashTail;
            if (_flashTime > end) return;
            _flashTime += dt;
            float alpha = FlashIn(_flashTime) * FlashOut(_flashTime);
            float scale = Mathf.Lerp(.85f, 1.35f, Mathf.Clamp01(_flashTime / end));
            SetAlpha(flashWhite, alpha * .85f);
            SetAlpha(flashImage, Mathf.Clamp01(alpha * 1.3f));
            flashImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (_flashTime > end) StopFlash();
        }

        private float FlashIn(float time)
        {
            if (time < FlashAttack) return time / FlashAttack;
            if (time < FlashAttack + FlashHold) return 1f;
            return Mathf.Exp(-5f * (time - FlashAttack - FlashHold) / _flashDuration);
        }

        private float FlashOut(float time) => time < _flashDuration ? 1f : Mathf.Clamp01(1f - (time - _flashDuration) / FlashTail);

        private void StopFlash()
        {
            _flashTime = float.MaxValue;
            flashWhite.gameObject.SetActive(false);
            flashImage.gameObject.SetActive(false);
        }

        private void UpdateSkipHint(float dt)
        {
            bool holding = _skipProgress > .001f && _skipTarget > 0f;
            _skipAlpha = Mathf.MoveTowards(_skipAlpha, _skipTarget, dt * 1.5f);
            _skipFocus = Mathf.MoveTowards(_skipFocus, holding ? 1f : 0f, dt * 6f);
            skipHint.alpha = _skipTarget > 0f || _skipAlpha > 0f ? Mathf.Lerp(_skipAlpha, 1f, _skipFocus) : 0f;
            skipRing.localScale = Vector3.one * (1f + .12f * _skipFocus);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }

        private static float Smooth(float rate) => rate * rate * (3f - 2f * rate);
    }
}
