using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialMoveCardView : TutorialPanel
    {
        private const float PopTime = .3f;
        private const float PopFrom = .88f;

        private static readonly Color Yellow = new(1f, .902f, .051f);
        private static readonly Color Red = new(.929f, .122f, .2f);
        private static readonly Color Ink = new(.039f, .039f, .051f);

        [SerializeField] private RectTransform _card;
        [SerializeField] private Image _categoryPlate;
        [SerializeField] private TMP_Text _category;
        [SerializeField] private TMP_Text _index;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _koreanName;
        [SerializeField] private TMP_Text _howTo;
        [SerializeField] private TMP_Text _tip;
        [SerializeField] private PoseDemoFigure _figure;
        [SerializeField] private TutorialCuePreview _cue;

        private TutorialMoveSO _move;
        private float _openedAt;

        private void Update()
        {
            float phase = PoseDemoFigure.Phase(Time.unscaledTime - _openedAt);
            if (_figure.enabled) _figure.SetPose(_move.pose, phase);
            _cue.Draw(phase);
        }

        public void Open(TutorialMoveSO move, int number, int total)
        {
            _move = move;
            _openedAt = Time.unscaledTime;

            bool attack = move.category == MoveCategory.Attack;
            _categoryPlate.color = attack ? Ink : Red;
            _category.color = attack ? Yellow : Color.white;
            _category.text = attack ? "ATTACK" : "DEFENSE";
            _index.text = $"{number:00} / {total:00}";
            _title.text = move.title;
            _koreanName.text = move.koreanName;
            _howTo.text = move.howTo;
            _tip.text = move.tip;
            _cue.Setup(move);
            Show();

            _card.DOKill();
            _card.localScale = Vector3.one * PopFrom;
            _card.DOScale(1f, PopTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }
}
