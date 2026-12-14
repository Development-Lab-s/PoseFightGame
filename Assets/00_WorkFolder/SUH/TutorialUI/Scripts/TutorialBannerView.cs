using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialBannerView : TutorialPanel
    {
        private const float SlideTime = .35f;
        private const float HoldTime = 1.3f;
        private const float Offscreen = 2400f;

        private static readonly Color Yellow = new(1f, .902f, .051f);
        private static readonly Color Red = new(.929f, .122f, .2f);
        private static readonly Color Ink = new(.039f, .039f, .051f);

        [SerializeField] private RectTransform _band;
        [SerializeField] private Image _plate;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _subtitle;

        public void Play(MoveCategory category)
        {
            bool attack = category == MoveCategory.Attack;
            _plate.color = attack ? Yellow : Red;
            _title.color = attack ? Ink : Color.white;
            _subtitle.color = _title.color;
            _title.text = attack ? "ATTACK" : "DEFENSE";
            _subtitle.text = attack ? "타이밍에 맞춰 주먹을 꽂아라" : "맞기 전에 몸을 빼라";
            Show();

            _band.DOKill();
            _band.anchoredPosition = new Vector2(-Offscreen, 0f);
            DOTween.Sequence().SetUpdate(true).SetLink(gameObject).SetTarget(_band)
                .Append(_band.DOAnchorPosX(0f, SlideTime).SetEase(Ease.OutCubic))
                .AppendInterval(HoldTime)
                .Append(_band.DOAnchorPosX(Offscreen, SlideTime).SetEase(Ease.InCubic))
                .OnComplete(Hide);
        }
    }
}
