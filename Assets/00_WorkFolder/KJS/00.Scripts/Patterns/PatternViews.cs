using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.KJS._00.Scripts.Patterns
{
    [System.Serializable]
    public sealed class PatternViews : MonoBehaviour
    {
        [SerializeField] private Transform _punch;
        [SerializeField] private Transform _jump;
        [SerializeField] private Transform _crunch;
        [SerializeField] private Transform _fade;
        [SerializeField] private Transform _guard;
        [SerializeField] private Image[] _fadeImages;
        [SerializeField] private Image[] _guardImages;
        [SerializeField] private RectTransform _declineCircle;

        private Vector2 _circleStartSize;
        private GameObject _visibleImage;

        private void Awake()
        {
            if (_declineCircle != null) _circleStartSize = _declineCircle.sizeDelta;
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
            if (images == null || images.Length == 0) return false;

            int selectedIndex = Random.Range(0, images.Length);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null) images[i].gameObject.SetActive(i == selectedIndex);
            }
            if (images[selectedIndex] == null) return false;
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
            if (image == null)
                return false;

            TMP_Text timer = image.Find("Jump Time")?.GetComponent<TMP_Text>();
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
            if (_visibleImage != null) 
                _visibleImage.SetActive(false);
            _visibleImage = null;
        }
    }
}
