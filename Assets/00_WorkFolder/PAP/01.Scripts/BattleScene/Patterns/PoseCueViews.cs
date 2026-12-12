using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // KJS의 PatternViews와 같은 모양: ShowXXX(sequence, duration)로 패턴 큐를 화면에 띄운다.
    // 패턴이 겹치면 먼저 칠 패턴이 화면을 쓰고, 그 패턴이 타이밍을 지나거나 끝나면 다음 패턴이 이어서 보인다.
    public sealed class PoseCueViews : MonoBehaviour
    {
        [SerializeField] private RectTransform _punch;           // 잽 과녁 링
        [SerializeField] private RectTransform _declineCircle;   // 과녁으로 줄어드는 링
        [SerializeField] private ComicCueArrow _arrow;           // 훅 · 어퍼 화살표
        [SerializeField] private Image _region;                  // 피하기 영역
        [SerializeField] private Image _meter;                   // 피하기 영역이 차오르는 부분
        [SerializeField] private RectTransform _labelFrame;      // 글자 뒤 검은 리본 프레임
        [SerializeField] private TMP_Text _label;                // HOOK LEFT 같은 글자 (프레임 안)

        private const float LabelPopTime = 0.24f;
        private const float PulseSeconds = 0.14f;
        private const float ArrowLabelHeight = 0.22f;                       // 화살표 글자 높이 (화면 높이 비율)
        private static readonly Vector2 DodgeLabelPosition = new Vector2(0f, 42f);

        // 게임 색 (결과창 · HUD와 같은 계열)
        private static readonly Color HookOrange = new Color(1f, 0.55f, 0.2f);
        private static readonly Color UppercutCyan = new Color(0.3f, 0.85f, 1f);
        private static readonly Color DodgeRed = new Color(1f, 0.36f, 0.32f);
        private static readonly Color DodgeShade = new Color(0f, 0f, 0f, 0.35f);   // 피해야 하는 쪽을 어둡게

        private Vector3 _circleStartScale;
        private ComicCueRing _circleRing;
        private Sequence _visible;   // 지금 화면에 보이는 패턴
        private bool _visibleLate;   // 보이는 패턴이 타이밍을 이미 지났는지

        private void Awake()
        {
            _circleStartScale = _declineCircle.localScale;
            _circleRing = _declineCircle.GetComponent<ComicCueRing>();
            HideAll();
        }

        public bool ShowPunch(Sequence sequence, float duration)
        {
            return Show(sequence, duration, null, Color.white, (progress, onBeat) =>
            {
                _punch.gameObject.SetActive(true);
                _declineCircle.localScale = Vector3.Lerp(_circleStartScale, Vector3.one, progress);
                if (_circleRing != null) _circleRing.SetOnBeat(onBeat);
            });
        }

        public bool ShowHook(Sequence sequence, float duration, bool isLeft)
        {
            Vector2 start = isLeft ? new Vector2(0.21f, 0.43f) : new Vector2(0.79f, 0.43f);
            Vector2 target = isLeft ? new Vector2(0.72f, 0.43f) : new Vector2(0.28f, 0.43f);
            return ShowArrow(sequence, duration, isLeft ? "HOOK LEFT" : "HOOK RIGHT", start, target, HookOrange);
        }

        public bool ShowUppercut(Sequence sequence, float duration, bool isLeft)
        {
            float x = isLeft ? 0.28f : 0.72f;
            return ShowArrow(sequence, duration, isLeft ? "UPPER LEFT" : "UPPER RIGHT",
                new Vector2(x, 0.13f), new Vector2(x, 0.67f), UppercutCyan);
        }

        public bool ShowDuck(Sequence sequence, float duration)
        {
            return ShowDodge(sequence, duration, "DUCK", new Vector2(0f, 0.62f), Vector2.one,
                fill => (new Vector2(0f, 1f - fill), Vector2.one));
        }

        public bool ShowSlip(Sequence sequence, float duration, bool isLeft)
        {
            // 왼쪽으로 피하라 = 오른쪽에서 공격이 온다 → 오른쪽 영역이 찬다
            if (isLeft)
                return ShowDodge(sequence, duration, "SLIP LEFT", new Vector2(0.56f, 0f), Vector2.one,
                    fill => (new Vector2(1f - fill, 0f), Vector2.one));
            return ShowDodge(sequence, duration, "SLIP RIGHT", Vector2.zero, new Vector2(0.44f, 1f),
                fill => (Vector2.zero, new Vector2(fill, 1f)));
        }

        // 패턴이 끝났을 때 (맞췄거나 시간이 지남). 화면에 보이던 패턴이면 숨긴다.
        public void Hide(Sequence sequence)
        {
            if (_visible != sequence) return;
            _visible = null;
            HideAll();
        }

        private bool ShowArrow(Sequence sequence, float duration, string label, Vector2 start, Vector2 target, Color tint)
        {
            return Show(sequence, duration, label, tint, (progress, onBeat) =>
            {
                _labelFrame.anchoredPosition = Vector2.up * (_arrow.rectTransform.rect.height * ArrowLabelHeight);
                _arrow.Show(start, target, progress, onBeat, tint);
            });
        }

        private bool ShowDodge(Sequence sequence, float duration, string label, Vector2 min, Vector2 max,
            System.Func<float, (Vector2 Min, Vector2 Max)> fillArea)
        {
            return Show(sequence, duration, label, DodgeRed, (progress, onBeat) =>
            {
                _labelFrame.anchoredPosition = DodgeLabelPosition;
                Stretch(_region.rectTransform, min, max);
                var (fillMin, fillMax) = fillArea(progress);
                Stretch(_meter.rectTransform, fillMin, fillMax);
                float late = sequence.Elapsed() - duration;
                float pulse = onBeat ? Mathf.Clamp01(1f - late / PulseSeconds) : 0f;
                _region.color = DodgeShade;
                _meter.color = new Color(DodgeRed.r, DodgeRed.g, DodgeRed.b, 0.35f + pulse * 0.3f);
                _region.enabled = true;
                _meter.enabled = progress > 0f;
            });
        }

        // KJS PatternViews.Show와 같은 역할: duration만큼 기다리는 동안 매 프레임 draw(진행도 0~1, 타이밍 지남)
        private bool Show(Sequence sequence, float duration, string label, Color labelColor, System.Action<float, bool> draw)
        {
            if (sequence == null || duration <= 0f) return false;

            sequence.AppendInterval(duration);
            sequence.OnUpdate(() =>
            {
                float elapsed = sequence.Elapsed();
                bool late = elapsed >= duration;
                // 화면이 비었거나, 보이던 패턴이 타이밍을 지났으면 아직 안 지난 이 패턴이 화면을 가져간다
                if (_visible != sequence && (_visible == null || (_visibleLate && !late)))
                {
                    HideAll();
                    _visible = sequence;
                }
                if (_visible != sequence) return;
                _visibleLate = late;
                draw(Mathf.Clamp01(elapsed / duration), late);
                if (label != null) ShowLabel(label, labelColor, elapsed);
            });
            return true;
        }

        // 검은 리본 프레임에 색 글자가 "뿅" 하고 커지며 나타남
        private void ShowLabel(string label, Color color, float elapsed)
        {
            float pop = Mathf.Clamp01(elapsed / LabelPopTime);
            _label.text = label;
            _label.color = color;
            _labelFrame.localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, pop) + Mathf.Sin(Mathf.PI * pop) * 0.3f);
            _labelFrame.gameObject.SetActive(true);
        }

        private void HideAll()
        {
            if (_punch != null) _punch.gameObject.SetActive(false);
            if (_arrow != null) _arrow.enabled = false;
            if (_region != null) _region.enabled = false;
            if (_meter != null) _meter.enabled = false;
            if (_labelFrame != null) _labelFrame.gameObject.SetActive(false);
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
