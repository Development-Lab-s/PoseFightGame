using _00_WorkFolder.SUH.BroadcastHUD.Scripts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class LowerThirdView : MonoBehaviour
    {
        private const float BarHeight = 58f;
        private const float BarMinWidth = 260f;
        private const float NameLeft = 40f;
        private const float NameRight = 32f;
        private const float NameSlack = 4f;
        private const float BoxMinWidth = 44f;
        private const float BoxPadding = 26f;
        private const float BoxHeight = 30f;
        private const float BoxRight = 12f;
        private const float SeparatorWidth = 3f;
        private const float SeparatorGap = 16f;
        private const float TabHeight = 32f;
        private const float TabMinWidth = 120f;
        private const float TabPadding = 40f;
        private const float TabGap = 8f;
        private const float TabIndent = 26f;
        private const float WipeTime = .3f;
        private const float FadeInTime = .1f;
        private const float TabDelay = .22f;
        private const float TabTime = .26f;
        private const float HideTime = .25f;
        private const float MinHold = .5f;

        [SerializeField] private RectTransform bar;
        [SerializeField] private RectTransform tab;
        [SerializeField] private RectTransform labelBox;
        [SerializeField] private RectTransform separator;
        [SerializeField] private UIVerticalGradient corner;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text subtitleText;

        private RectTransform _rect;
        private CanvasGroup _group;
        private CanvasGroup _tabGroup;
        private RectMask2D _mask;
        private float _width;
        private float _hold;
        private float _time;
        private float _hideTime;
        private bool _hiding;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _mask = GetComponent<RectMask2D>();
            _tabGroup = tab.GetComponent<CanvasGroup>();
        }

        private void Update() => Animate(Time.deltaTime);

        public void Show(LowerThird card)
        {
            gameObject.SetActive(true);
            nameText.text = card.title;
            labelText.text = card.label;
            subtitleText.text = card.subtitle;
            Color accent = card.accent;
            accent.a = 1f;
            corner.Set(accent, Color.Lerp(accent, Color.black, .3f));

            _width = Mathf.Max(LayoutBar(card.title, card.label), TabIndent + LayoutTab(card.subtitle));
            _rect.sizeDelta = new Vector2(_width, BarHeight + TabGap + TabHeight);
            _hold = Mathf.Max(MinHold, card.hold);
            _time = 0f;
            _hideTime = 0f;
            _hiding = false;
            Animate(0f);
        }

        public void Hide(bool instant)
        {
            _hiding = true;
            if (instant) gameObject.SetActive(false);
        }

        private void Animate(float dt)
        {
            _time += dt;
            _hiding |= _time > _hold;
            if (_hiding) _hideTime += dt;

            float fadeOut = Mathf.Clamp01(_hideTime / HideTime);
            float drop = EaseOut((_time - TabDelay) / TabTime);
            _mask.padding = new Vector4(0f, 0f, _width * (1f - EaseOut(_time / WipeTime)), 0f);
            tab.anchoredPosition = new Vector2(TabIndent, Mathf.Lerp(TabHeight - BarHeight, -(BarHeight + TabGap), drop));
            _tabGroup.alpha = drop;
            _group.alpha = Mathf.Clamp01(_time / FadeInTime) * (1f - fadeOut);
            if (fadeOut >= 1f) gameObject.SetActive(false);
        }

        private float LayoutBar(string title, string label)
        {
            float nameWidth = Mathf.Ceil(nameText.GetPreferredValues(title).x) + NameSlack;
            nameText.rectTransform.sizeDelta = new Vector2(nameWidth, BarHeight);

            bool labeled = !string.IsNullOrEmpty(label);
            float boxWidth = labeled ? Mathf.Max(BoxMinWidth, Mathf.Ceil(labelText.GetPreferredValues(label).x) + BoxPadding) : 0f;
            labelBox.gameObject.SetActive(labeled);
            separator.gameObject.SetActive(labeled);
            labelBox.sizeDelta = new Vector2(boxWidth, BoxHeight);
            separator.anchoredPosition = new Vector2(-BoxRight - boxWidth - SeparatorGap, 0f);

            float labelWidth = labeled ? SeparatorWidth + SeparatorGap + boxWidth + BoxRight : 0f;
            float width = Mathf.Max(BarMinWidth, NameLeft + nameWidth + NameRight + labelWidth);
            bar.sizeDelta = new Vector2(width, BarHeight);
            return width;
        }

        private float LayoutTab(string subtitle)
        {
            bool shown = !string.IsNullOrEmpty(subtitle);
            float width = shown ? Mathf.Max(TabMinWidth, Mathf.Ceil(subtitleText.GetPreferredValues(subtitle).x) + TabPadding) : 0f;
            tab.gameObject.SetActive(shown);
            tab.sizeDelta = new Vector2(width, TabHeight);
            return width;
        }

        private static float EaseOut(float rate)
        {
            float rest = 1f - Mathf.Clamp01(rate);
            return 1f - rest * rest * rest;
        }
    }
}
