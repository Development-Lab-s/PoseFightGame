using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    public sealed class PatternViews
    {
        private readonly Transform _punch;
        private readonly Transform _jump;
        private readonly Transform _crunch;
        private readonly Transform _fade;
        private readonly Transform _guard;
        private readonly Image[] _fadeImages;
        private readonly Image[] _guardImages;
        private readonly RectTransform _declineCircle;
        private readonly Vector2 _circleStartSize;
        private GameObject _visibleImage;

        public PatternViews(Transform patternImages)
        {
            _punch = patternImages?.Find("PunchTarget");
            _jump = patternImages?.Find("Jump Warning");
            _crunch = patternImages?.Find("Crunch Warning");
            _fade = patternImages?.Find("Fade Warning");
            _guard = patternImages?.Find("Guard Warning");
            _fadeImages = FindWarningImages(_fade);
            _guardImages = FindWarningImages(_guard);
            _declineCircle = _punch?.Find("DeclineCircle") as RectTransform;

            if (_declineCircle != null) _circleStartSize = _declineCircle.sizeDelta;
            if (_punch != null) _punch.gameObject.SetActive(false);
            if (_jump != null) _jump.gameObject.SetActive(false);
            if (_crunch != null) _crunch.gameObject.SetActive(false);
            if (_fade != null) _fade.gameObject.SetActive(false);
            if (_guard != null) _guard.gameObject.SetActive(false);
        }

        public bool ShowPunch(Sequence sequence, float duration)
        {
            if (!Show(_punch, sequence, duration)) return false;

            if (_declineCircle != null && _punch is RectTransform target)
            {
                _declineCircle.sizeDelta = _circleStartSize;
                sequence.Insert(0f, _declineCircle.DOSizeDelta(target.rect.size, duration).SetEase(Ease.Linear));
            }
            return true;
        }

        public bool ShowJump(Sequence sequence, float duration) => Show(_jump, sequence, duration);

        public bool ShowCrunch(Sequence sequence, float duration) => Show(_crunch, sequence, duration);

        public bool ShowFade(Sequence sequence, float duration) =>
            ShowRandomWarning(_fade, _fadeImages, sequence, duration);

        public bool ShowGuard(Sequence sequence, float duration) =>
            ShowRandomWarning(_guard, _guardImages, sequence, duration);

        private bool ShowRandomWarning(Transform warning, Image[] images, Sequence sequence, float duration)
        {
            if (images.Length == 0) return false;

            int selectedIndex = Random.Range(0, images.Length);
            for (int i = 0; i < images.Length; i++)
            {
                images[i].gameObject.SetActive(i == selectedIndex);
            }

            return Show(warning, sequence, duration);
        }

        private static Image[] FindWarningImages(Transform warning)
        {
            if (warning == null) return System.Array.Empty<Image>();

            return System.Array.FindAll(warning.GetComponentsInChildren<Image>(true),
                image => image.transform.parent == warning);
        }

        private bool Show(Transform image, Sequence sequence, float duration)
        {
            if (image == null) return false;

            var timer = image.Find("Jump Time")?.GetComponent<TMP_Text>();
            if (timer == null) return false;

            _visibleImage = image.gameObject;
            timer.text = Mathf.CeilToInt(duration).ToString();
            timer.gameObject.SetActive(true);
            _visibleImage.SetActive(true);

            sequence.AppendInterval(duration);
            sequence.OnUpdate(() =>
            {
                if (!image.gameObject.activeSelf) return;

                float remaining = Mathf.Max(0f, duration - sequence.Elapsed());
                timer.text = Mathf.CeilToInt(remaining).ToString();
            });
            return true;
        }

        public void Hide()
        {
            if (_visibleImage != null) _visibleImage.SetActive(false);
            _visibleImage = null;
        }
    }
}
