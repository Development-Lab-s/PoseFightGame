using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.BroadcastHUD.Scripts
{
    public sealed class BroadcastScoreboard : MonoBehaviour
    {
        public enum Position { TopCenter, TopRight, TopLeft }

        [SerializeField] private string leftFighter = "플레이어";
        [SerializeField] private string rightFighter = "보스";
        [SerializeField] private string subtitle = "헤비급";
        [SerializeField] private int round = 1;
        [SerializeField] private float roundSeconds = 300f;
        [SerializeField] private bool startClockOnPlay = true;
        [SerializeField] private Position scoreboardPosition = Position.TopCenter;
        [SerializeField] private float scoreboardScale = .64f;
        [SerializeField] private Vector2 screenMargin = new(36f, 34f);
        [SerializeField] private float logoHeight = 92f;
        [SerializeField] private float gapToLogo = 26f;
        [SerializeField] private bool showLogo = true;
        [SerializeField] private RectTransform scoreboardRoot;
        [SerializeField] private RectTransform logoRoot;
        [SerializeField] private TMP_Text leftNameText;
        [SerializeField] private TMP_Text rightNameText;
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text subtitleText;

        private TMP_FontAsset _font;
        private int _shownSecond = -1;

        public event Action TimeUp;

        public float TimeRemaining { get; private set; }
        public bool ClockRunning { get; private set; }

        private void Awake()
        {
            _font = OsFont.Create();
            TimeRemaining = roundSeconds;
            ApplyLayout();
            RefreshTexts();
            OsFont.Apply(_font, this);
        }

        private void Start()
        {
            if (startClockOnPlay) StartClock();
        }

        private void Update()
        {
            if (!ClockRunning) return;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            RefreshClock();
            if (TimeRemaining > 0f) return;
            ClockRunning = false;
            TimeUp?.Invoke();
        }

        private void OnDestroy() => OsFont.Release(_font);

        public void SetFighters(string left, string right)
        {
            leftFighter = left;
            rightFighter = right;
            RefreshTexts();
        }

        public void SetSubtitle(string text)
        {
            subtitle = text;
            RefreshTexts();
        }

        public void SetRound(int number)
        {
            round = Mathf.Max(1, number);
            RefreshTexts();
        }

        public void ResetClock() => ResetClock(roundSeconds);

        public void ResetClock(float seconds)
        {
            TimeRemaining = seconds;
            ClockRunning = false;
            RefreshClock();
        }

        public void StartClock() => ClockRunning = TimeRemaining > 0f;

        public void StopClock() => ClockRunning = false;

        public void NextRound()
        {
            SetRound(round + 1);
            ResetClock();
            StartClock();
        }

        private void RefreshTexts()
        {
            leftNameText.text = leftFighter;
            rightNameText.text = rightFighter;
            roundText.text = $"R{round}";
            subtitleText.text = subtitle;
            subtitleText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            RefreshClock();
        }

        private void RefreshClock()
        {
            int total = Mathf.CeilToInt(TimeRemaining);
            if (total == _shownSecond) return;
            _shownSecond = total;
            clockText.text = $"{total / 60}:{total % 60:00}";
        }

        private void ApplyLayout()
        {
            Rect logo = logoRoot.GetComponent<Image>().sprite.rect;
            logoRoot.gameObject.SetActive(showLogo);
            Place(logoRoot, Vector2.one, new Vector2(-screenMargin.x, -screenMargin.y));
            logoRoot.sizeDelta = new Vector2(logoHeight * logo.width / logo.height, logoHeight);

            float logoWidth = showLogo ? logoRoot.sizeDelta.x + gapToLogo : 0f;
            (Vector2 corner, float x) = scoreboardPosition switch
            {
                Position.TopCenter => (new Vector2(.5f, 1f), 0f),
                Position.TopRight => (Vector2.one, -screenMargin.x - logoWidth),
                _ => (Vector2.up, screenMargin.x)
            };
            scoreboardRoot.localScale = Vector3.one * scoreboardScale;
            Place(scoreboardRoot, corner, new Vector2(x, -screenMargin.y));
        }

        private static void Place(RectTransform rect, Vector2 corner, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
        }
    }
}
