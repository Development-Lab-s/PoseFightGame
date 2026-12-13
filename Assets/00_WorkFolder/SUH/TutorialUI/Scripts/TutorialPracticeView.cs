using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialPracticeView : TutorialPanel
    {
        private const float PipSpacing = 108f;
        private const float StampFrom = 2.2f;
        private const float StampTime = .18f;
        private const float StampHold = .55f;

        private static readonly Color Yellow = new(1f, .902f, .051f);
        private static readonly Color Pink = new(1f, .2f, .42f);
        private static readonly Color Empty = new(1f, 1f, 1f, .32f);

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _instruction;
        [SerializeField] private TMP_Text _progress;
        [SerializeField] private TMP_Text _stamp;
        [SerializeField] private Image[] _pips;
        [SerializeField] private PoseDemoFigure _figure;

        private TutorialMoveSO _move;
        private float _openedAt;
        private int _count;
        private int _goal;

        public bool IsDone => _count >= _goal;

        private void Update()
        {
            if (_figure.enabled) _figure.SetPose(_move.pose, PoseDemoFigure.Phase(Time.unscaledTime - _openedAt));
        }

        public void Begin(TutorialMoveSO move, int goal)
        {
            _move = move;
            _openedAt = Time.unscaledTime;
            _goal = Mathf.Clamp(goal, 1, _pips.Length);
            _count = 0;
            _title.text = move.title;
            _instruction.text = move.howTo.Replace('\n', ' ');
            _stamp.gameObject.SetActive(false);

            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].gameObject.SetActive(i < _goal);
                _pips[i].color = Empty;
                _pips[i].rectTransform.anchoredPosition =
                    new Vector2((i - (_goal - 1) * .5f) * PipSpacing, _pips[i].rectTransform.anchoredPosition.y);
            }

            Refresh();
            Show();
        }

        public void SetDemo()
        {
            _progress.text = "DEMO";
            foreach (var pip in _pips) pip.gameObject.SetActive(false);
        }

        public void Report(bool success)
        {
            if (IsDone) return;
            if (success) Fill();
            Stamp(success);
        }

        private void Fill()
        {
            Image pip = _pips[_count++];
            pip.color = Yellow;
            pip.transform.DOKill(true);
            pip.transform.DOPunchScale(Vector3.one * .45f, .3f, 6).SetUpdate(true).SetLink(gameObject);
            Refresh();
        }

        private void Refresh() => _progress.text = $"{_count} / {_goal}";

        private void Stamp(bool success)
        {
            _stamp.text = !success ? "AGAIN!" : IsDone ? "CLEAR!" : "NICE!";
            _stamp.color = success ? Yellow : Pink;
            _stamp.gameObject.SetActive(true);
            _stamp.transform.DOKill();
            _stamp.transform.localScale = Vector3.one * StampFrom;
            DOTween.Sequence().SetUpdate(true).SetLink(gameObject).SetTarget(_stamp.transform)
                .Append(_stamp.transform.DOScale(1f, StampTime).SetEase(Ease.InQuad))
                .AppendInterval(StampHold)
                .OnComplete(() => _stamp.gameObject.SetActive(false));
        }
    }
}
