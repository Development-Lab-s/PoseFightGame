using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialCuePreview : MonoBehaviour
    {
        private const float ApproachScale = 2.6f;

        [SerializeField] private ComicCueRing _targetRing;
        [SerializeField] private ComicCueRing _approachRing;
        [SerializeField] private ComicCueArrow _arrow;
        [SerializeField] private Image _region;
        [SerializeField] private Image _meter;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private GameObject _nowStamp;

        private TutorialMoveSO _move;

        public void Setup(TutorialMoveSO move)
        {
            _move = move;
            _targetRing.gameObject.SetActive(move.cue == MoveCue.Ring);
            _arrow.gameObject.SetActive(move.cue == MoveCue.Arrow);
            _region.gameObject.SetActive(move.cue == MoveCue.Region);
            _label.text = move.title;
            _label.color = move.cueColor;
            _targetRing.color = move.cueColor;
            _approachRing.color = move.cueColor;

            if (move.cue != MoveCue.Region) return;
            Stretch(_region.rectTransform, move.cueFrom, move.cueTo);
        }

        public void Draw(float phase)
        {
            float progress = Mathf.Clamp01(phase / PoseDemoFigure.Beat);
            bool onBeat = phase >= PoseDemoFigure.Beat;
            _nowStamp.SetActive(onBeat);

            switch (_move.cue)
            {
                case MoveCue.Ring:
                    _approachRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(ApproachScale, 1f, progress);
                    _targetRing.SetOnBeat(onBeat);
                    break;
                case MoveCue.Arrow:
                    _arrow.Show(_move.cueFrom, _move.cueTo, progress, onBeat, _move.cueColor);
                    break;
                default:
                    Fill(progress);
                    break;
            }
        }

        private void Fill(float progress)
        {
            _meter.enabled = progress > 0f;
            if (_move.cueFrom.y > 0f) Stretch(_meter.rectTransform, new Vector2(0f, 1f - progress), Vector2.one);
            else if (_move.cueFrom.x > 0f) Stretch(_meter.rectTransform, new Vector2(1f - progress, 0f), Vector2.one);
            else Stretch(_meter.rectTransform, Vector2.zero, new Vector2(progress, 1f));
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
