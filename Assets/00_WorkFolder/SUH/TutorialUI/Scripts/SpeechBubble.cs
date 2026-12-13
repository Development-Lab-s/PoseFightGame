using DG.Tweening;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class SpeechBubble : MonoBehaviour
    {
        private const float PopTime = .28f;
        private const float CharsPerSecond = 24f;
        private const float BobHeight = 7f;
        private const float BobSpeed = 2.4f;
        private const int SortingOrder = 10;

        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _body;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private float _size = .65f;

        private Camera _view;
        private Vector2 _rest;

        public bool IsTyping => _line.maxVisibleCharacters < _line.textInfo.characterCount;

        public void CompleteLine()
        {
            _line.DOKill();
            _line.maxVisibleCharacters = int.MaxValue;
        }

        private void Awake()
        {
            _rest = _body.anchoredPosition;
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;
        }

        private void OnEnable()
        {
            _view = Camera.main;
            Play();
        }

        private void LateUpdate()
        {
            Vector3 point = _view.WorldToScreenPoint(transform.position);
            _canvas.enabled = point.z > 0f;
            Vector2 lift = _rest * _size + Vector2.up * (Mathf.Sin(Time.unscaledTime * BobSpeed) * BobHeight);
            Vector3 position = point + (Vector3)(lift * _canvas.scaleFactor);
            float scale = _canvas.scaleFactor * _size;
            float half = Mathf.Min(Screen.width * .5f, (_body.rect.width * .5f + 24f) * scale);
            position.x = Mathf.Clamp(position.x, half, Screen.width - half);
            position.y = Mathf.Min(position.y, Screen.height - (_body.rect.height + 52f) * scale);
            _body.position = position;
        }

        public void Say(string line)
        {
            _line.text = line;
            if (gameObject.activeSelf) Play();
            else gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        private void Play()
        {
            _body.DOKill();
            _body.localScale = Vector3.zero;
            _body.DOScale(_size, PopTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);

            _line.ForceMeshUpdate();
            int length = _line.textInfo.characterCount;
            _line.DOKill();
            _line.maxVisibleCharacters = 0;
            DOTween.To(() => _line.maxVisibleCharacters, count => _line.maxVisibleCharacters = count,
                    length, length / CharsPerSecond)
                .SetDelay(PopTime * .5f).SetEase(Ease.Linear).SetUpdate(true).SetTarget(_line).SetLink(gameObject);
        }
    }
}
