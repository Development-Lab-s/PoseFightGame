using DG.Tweening;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialCutsceneView : TutorialPanel
    {
        private const float BarTime = .45f;
        private const float CardTime = .35f;
        private const float CardFrom = -2400f;
        private const float CharsPerSecond = 34f;

        [SerializeField] private RectTransform _topBar;
        [SerializeField] private RectTransform _bottomBar;
        [SerializeField] private RectTransform _titleCard;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _subtitle;
        [SerializeField] private GameObject _dialogue;
        [SerializeField] private TMP_Text _speaker;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private GameObject _nextHint;

        private Tween _typing;

        public bool IsTyping => _typing.IsActive();

        public override void Show()
        {
            base.Show();
            _titleCard.gameObject.SetActive(false);
            _dialogue.SetActive(false);
            SlideBar(_topBar);
            SlideBar(_bottomBar);
        }

        public void ShowTitle(string title, string subtitle)
        {
            _dialogue.SetActive(false);
            _title.text = title;
            _subtitle.text = subtitle;
            _titleCard.gameObject.SetActive(true);
            _titleCard.DOKill();
            _titleCard.anchoredPosition = new Vector2(CardFrom, 0f);
            _titleCard.DOAnchorPosX(0f, CardTime).SetEase(Ease.OutBack, 1f).SetUpdate(true).SetLink(gameObject);
        }

        public void Say(string speaker, string line)
        {
            _titleCard.gameObject.SetActive(false);
            _dialogue.SetActive(true);
            _nextHint.SetActive(false);
            _speaker.text = speaker;
            _line.text = line;
            _line.maxVisibleCharacters = 0;
            _line.ForceMeshUpdate();
            int length = _line.textInfo.characterCount;

            _typing?.Kill();
            _typing = DOTween.To(() => _line.maxVisibleCharacters, count => _line.maxVisibleCharacters = count,
                    length, length / CharsPerSecond)
                .SetEase(Ease.Linear).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => _nextHint.SetActive(true));
        }

        public void CompleteLine() => _typing.Complete(true);

        private void SlideBar(RectTransform bar)
        {
            bar.DOKill();
            bar.localScale = new Vector3(1f, 0f, 1f);
            bar.DOScaleY(1f, BarTime).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }
    }
}
