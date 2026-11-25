using System;
using TMPro;
using UnityEngine;

namespace PoseFight.BroadcastHUD
{
    /// <summary>
    /// UFC-broadcast style scoreboard (fighter names, corner colour bars, brand, round clock, round, subtitle tab)
    /// plus the channel corner bug (DevLab SPORTS logo).
    /// Layout: the logo sits in the top-right corner; the scoreboard sits at the top centre by default
    /// (or next to the logo / in the top-left corner).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class BroadcastScoreboard : MonoBehaviour
    {
        public enum Position { TopCenter, TopRight, TopLeft }

        [Header("Content")]
        [SerializeField] private string leftFighter = "플레이어";
        [SerializeField] private string rightFighter = "보스";
        [SerializeField] private string subtitle = "헤비급";
        [SerializeField, Min(1)] private int round = 1;

        [Header("Round Clock")]
        [SerializeField, Min(1f)] private float roundSeconds = 300f;
        [SerializeField] private bool startClockOnPlay = true;

        [Header("Layout")]
        [SerializeField] private Position scoreboardPosition = Position.TopCenter;
        [SerializeField, Range(0.4f, 1.2f)] private float scoreboardScale = 0.64f;
        [SerializeField] private Vector2 screenMargin = new Vector2(36f, 34f);
        [SerializeField] private float logoHeight = 92f;
        [SerializeField] private float gapToLogo = 26f;
        [SerializeField] private bool showLogo = true;

        [Header("Font")]
        [Tooltip("OS font used at runtime for Korean glyphs (not bundled with the project).")]
        [SerializeField] private string osFontFamily = "Malgun Gothic";
        [SerializeField] private string osFontStyle = "Bold";

        [Header("References (filled by the builder)")]
        [SerializeField] private RectTransform scoreboardRoot;
        [SerializeField] private RectTransform logoRoot;
        [SerializeField] private TMP_Text leftNameText;
        [SerializeField] private TMP_Text rightNameText;
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text subtitleText;

        public event Action OnTimeUp;

        public float TimeRemaining { get; private set; }
        public bool ClockRunning { get; private set; }

        private static TMP_FontAsset s_osFont;
        private static bool s_osFontTried;

        // ---------- Public API ----------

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

        public void SetRound(int roundNumber)
        {
            round = Mathf.Max(1, roundNumber);
            RefreshTexts();
        }

        /// <summary>Resets the clock to the full round time (or a custom time) without starting it.</summary>
        public void ResetClock(float seconds = -1f)
        {
            TimeRemaining = seconds > 0f ? seconds : roundSeconds;
            ClockRunning = false;
            RefreshClock();
        }

        public void StartClock() => ClockRunning = TimeRemaining > 0f;
        public void StopClock() => ClockRunning = false;

        /// <summary>Starts the next round: increments the round number and restarts the clock.</summary>
        public void NextRound()
        {
            SetRound(round + 1);
            ResetClock();
            StartClock();
        }

        // ---------- Unity ----------

        private void OnEnable()
        {
            ApplyFont();
            ApplyLayout();
            TimeRemaining = roundSeconds;
            RefreshTexts();
        }

        private void Start()
        {
            if (Application.isPlaying && startClockOnPlay) StartClock();
        }

        private void OnValidate()
        {
            if (!isActiveAndEnabled) return;
            if (!Application.isPlaying) TimeRemaining = roundSeconds;
#if UNITY_EDITOR
            // RectTransform changes inside OnValidate trigger "SendMessage cannot be called" warnings.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                ApplyLayout();
                RefreshTexts();
            };
#endif
        }

        private void Update()
        {
            if (!Application.isPlaying || !ClockRunning) return;

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                ClockRunning = false;
                RefreshClock();
                OnTimeUp?.Invoke();
                return;
            }
            RefreshClock();
        }

        // ---------- Internals ----------

        private void RefreshTexts()
        {
            Prewarm(leftFighter + rightFighter + subtitle);
            if (leftNameText) leftNameText.text = leftFighter;
            if (rightNameText) rightNameText.text = rightFighter;
            if (roundText) roundText.text = "R" + round;
            if (subtitleText)
            {
                subtitleText.text = subtitle;
                subtitleText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            }
            RefreshClock();
        }

        private int _lastShownSecond = -1;

        private void RefreshClock()
        {
            if (!clockText) return;
            // Broadcast clocks round up: 0:09.4 shows "0:10" until it really hits 0:09.
            int total = Mathf.CeilToInt(Mathf.Max(0f, TimeRemaining));
            if (total == _lastShownSecond && Application.isPlaying) return;
            _lastShownSecond = total;
            clockText.text = $"{total / 60}:{total % 60:00}";
        }

        private void ApplyLayout()
        {
            if (logoRoot)
            {
                logoRoot.gameObject.SetActive(showLogo);
                logoRoot.anchorMin = logoRoot.anchorMax = logoRoot.pivot = new Vector2(1f, 1f);
                logoRoot.anchoredPosition = new Vector2(-screenMargin.x, -screenMargin.y);
                var img = logoRoot.GetComponent<UnityEngine.UI.Image>();
                if (img && img.sprite)
                {
                    float aspect = img.sprite.rect.width / img.sprite.rect.height;
                    logoRoot.sizeDelta = new Vector2(logoHeight * aspect, logoHeight);
                }
            }

            if (!scoreboardRoot) return;

            scoreboardRoot.localScale = Vector3.one * scoreboardScale;
            float y = -screenMargin.y;

            switch (scoreboardPosition)
            {
                case Position.TopCenter:
                    scoreboardRoot.anchorMin = scoreboardRoot.anchorMax = scoreboardRoot.pivot = new Vector2(0.5f, 1f);
                    scoreboardRoot.anchoredPosition = new Vector2(0f, y);
                    break;
                case Position.TopRight:
                    float logoWidth = showLogo && logoRoot ? logoRoot.sizeDelta.x + gapToLogo : 0f;
                    scoreboardRoot.anchorMin = scoreboardRoot.anchorMax = scoreboardRoot.pivot = new Vector2(1f, 1f);
                    scoreboardRoot.anchoredPosition = new Vector2(-screenMargin.x - logoWidth, y);
                    break;
                default:
                    scoreboardRoot.anchorMin = scoreboardRoot.anchorMax = scoreboardRoot.pivot = new Vector2(0f, 1f);
                    scoreboardRoot.anchoredPosition = new Vector2(screenMargin.x, y);
                    break;
            }
        }

        // Every glyph the clock / round box can ever show. Baked into the atlas up front so the
        // ticking clock never depends on adding glyphs to the dynamic atlas mid-game.
        private const string PrewarmChars = "0123456789:R- ";

        // The project runs with domain reload disabled, so statics survive edit→play. A font asset created in
        // edit mode must not be reused in play mode (its atlas loses newly added glyphs → digits vanish).
        private static bool s_osFontIsPlayMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => DropOsFont();

        private static void DropOsFont()
        {
            if (s_osFont != null)
            {
                if (Application.isPlaying) Destroy(s_osFont);
                else DestroyImmediate(s_osFont);
            }
            s_osFont = null;
            s_osFontTried = false;
        }

        /// <summary>
        /// Shared runtime OS font (Malgun Gothic Bold by default) so other broadcast graphics
        /// (e.g. the arena intro name strap) use exactly the same typeface as the scoreboard.
        /// </summary>
        public static TMP_FontAsset GetOsFont(string family = "Malgun Gothic", string style = "Bold")
        {
            if (s_osFontTried && s_osFont != null &&
                (s_osFontIsPlayMode != Application.isPlaying || s_osFont.atlasTexture == null))
                DropOsFont();

            if (!s_osFontTried)
            {
                s_osFontTried = true;
                s_osFontIsPlayMode = Application.isPlaying;
                try
                {
                    s_osFont = TMP_FontAsset.CreateFontAsset(family, style, 90);
                    if (s_osFont != null)
                    {
                        s_osFont.name = $"{family} {style} (OS, runtime)";
                        s_osFont.hideFlags = HideFlags.DontSave;
                        s_osFont.TryAddCharacters(PrewarmChars);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[BroadcastScoreboard] Could not load OS font '{family} {style}': {e.Message}");
                }
            }
            return s_osFont;
        }

        private void ApplyFont()
        {
            GetOsFont(osFontFamily, osFontStyle);
            if (s_osFont == null) return;

            Prewarm(leftFighter + rightFighter + subtitle);

            // The OS font asset is DontSave, so the scene keeps no reference to it (saved as the TMP default)
            // and it is simply re-applied every time this component is enabled, in edit mode and in play mode.
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.font == s_osFont) continue;
                t.font = s_osFont;
                t.SetAllDirty();
            }
        }

        private static void Prewarm(string text)
        {
            if (s_osFont != null && !string.IsNullOrEmpty(text)) s_osFont.TryAddCharacters(text);
        }
    }
}
