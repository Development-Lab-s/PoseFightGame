using PoseFight.BroadcastHUD;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// 연출용 화면 오버레이 (런타임에 UI를 직접 만든다: 프리팹 필요 없음).
    /// - 시네마 레터박스(위/아래 검은 띠)
    /// - 검은 화면 페이드
    /// - 섬광(화이트 플래시 + ScreenFlash 이미지)
    /// - 선수 이름 하단 자막(로워서드): BroadcastHUD 스코어보드와 같은 디자인
    ///   (차콜 그라데이션 라운드 바 + 코너 색 블록 + 회색 라벨 박스 + 아래 탭, 맑은 고딕 Bold)
    /// - 스킵 안내 문구
    /// </summary>
    public class ShowOverlay : MonoBehaviour
    {
        [Header("리소스")]
        [Tooltip("섬광 이미지 (ArenaShow/Textures/ScreenFlash.png)")]
        public Sprite screenFlashSprite;
        [Tooltip("비우면 스코어보드와 같은 OS 폰트(맑은 고딕 Bold)")]
        public TMP_FontAsset font;
        [Tooltip("모서리 둥근 바 (BroadcastHUD/Textures/UI_RoundedRect.png). 비우면 런타임에 생성")]
        public Sprite roundedSprite;

        [Header("레이아웃 (1920x1080 기준)")]
        public int sortingOrder = 200;
        public float letterboxHeight = 118f;
        public string skipHint = "길게 눌러 건너뛰기";
        [Tooltip("스킵 게이지 원 지름(px)")]
        public float skipRingSize = 44f;
        [Tooltip("스킵 게이지 원 이미지 (Radial 360 으로 채워짐). 비우면 런타임에 흰색 링 생성")]
        public Sprite skipRingSprite;

        [Header("로워서드")]
        [Tooltip("왼쪽 여백 / 레터박스 위 여백")]
        public Vector2 lowerThirdMargin = new Vector2(96f, 44f);
        [Range(0.5f, 1.5f)] public float lowerThirdScale = 1f;

        // BroadcastHUDBuilder 와 같은 색 (스코어보드와 톤을 맞춤)
        static readonly Color BarTop = C(52, 55, 54, 0.94f);
        static readonly Color BarBottom = C(27, 30, 29, 0.94f);
        static readonly Color Highlight = C(92, 97, 99, 0.85f);
        static readonly Color SeparatorCol = C(128, 130, 130);
        static readonly Color RoundBoxTop = C(176, 178, 178);
        static readonly Color RoundBoxBottom = C(138, 140, 140);
        static readonly Color RoundTextCol = C(34, 36, 36);
        static readonly Color TextCol = C(246, 246, 246);
        const float Radius = 4f, BarH = 58f, TabH = 32f, TabGap = 8f, TabIndent = 26f;

        Canvas _canvas;
        RectTransform _barTop, _barBottom;
        Image _fade, _flashWhite, _flashSprite;
        RectTransform _lt, _ltBar, _ltTab, _ltBox;
        CanvasGroup _ltGroup, _ltTabGroup;
        RectMask2D _ltMask;
        Image _ltSep;
        UIVerticalGradient _ltCorner;
        TextMeshProUGUI _ltLabel, _ltTitle, _ltSub, _skip;
        TMP_FontAsset _font;
        float _ltW;

        float _letterbox, _letterboxTarget, _letterboxSpeed = 1f;
        float _fadeFrom, _fadeTo, _fadeT = 1f, _fadeDur;
        float _flashT = 99f, _flashDur = 0.6f, _flashStrength = 1f;
        float _ltT = -1f, _ltHold;
        bool _ltHiding;
        float _ltHideT;
        float _skipAlpha, _skipTarget;
        CanvasGroup _skipGroup;
        Image _skipTrack, _skipFill;
        RectTransform _skipRing;
        float _skipProgress, _skipShown;

        public bool Built => _canvas != null;

        void Awake() => Build();

        public void Build()
        {
            if (_canvas != null) return;
            _font = font != null ? font : BroadcastScoreboard.GetOsFont();
            if (roundedSprite == null) roundedSprite = MakeRoundedSprite();

            var root = new GameObject("ShowOverlayCanvas", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = sortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform rt = (RectTransform)root.transform;

            // 아래부터 그려지는 순서: 섬광 → 레터박스 → 로워서드 → 페이드(맨 위) → 스킵
            _flashWhite = NewImage("FlashWhite", rt, null, new Color(1, 1, 1, 0));
            Stretch(_flashWhite.rectTransform);
            _flashSprite = NewImage("FlashImage", rt, screenFlashSprite, new Color(1, 1, 1, 0));
            Center(_flashSprite.rectTransform, new Vector2(3000, 1500));
            _flashWhite.gameObject.SetActive(false);
            _flashSprite.gameObject.SetActive(false);

            _barTop = NewImage("LetterboxTop", rt, null, Color.black).rectTransform;
            _barTop.anchorMin = new Vector2(0, 1); _barTop.anchorMax = new Vector2(1, 1); _barTop.pivot = new Vector2(0.5f, 1);
            _barBottom = NewImage("LetterboxBottom", rt, null, Color.black).rectTransform;
            _barBottom.anchorMin = new Vector2(0, 0); _barBottom.anchorMax = new Vector2(1, 0); _barBottom.pivot = new Vector2(0.5f, 0);

            BuildLowerThird(rt);

            _fade = NewImage("Fade", rt, null, new Color(0, 0, 0, 0));
            Stretch(_fade.rectTransform);

            BuildSkipHint(rt);

            ApplyLetterbox();
            _canvas.gameObject.SetActive(false);
        }

        /// <summary>오른쪽 아래: [원형 게이지] 길게 눌러 건너뛰기. 키를 누르고 있으면 원이 시계 방향으로 채워짐.</summary>
        void BuildSkipHint(RectTransform parent)
        {
            var go = new GameObject("SkipHint", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var grt = (RectTransform)go.transform;
            grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(1, 0);
            grt.sizeDelta = new Vector2(600, skipRingSize);
            grt.anchoredPosition = new Vector2(-56, 30);
            _skipGroup = go.AddComponent<CanvasGroup>();
            _skipGroup.alpha = 0f;
            _skipGroup.blocksRaycasts = _skipGroup.interactable = false;

            Sprite ring = skipRingSprite != null ? skipRingSprite : MakeRingSprite();
            _skipRing = new GameObject("Ring", typeof(RectTransform)).GetComponent<RectTransform>();
            _skipRing.SetParent(grt, false);
            _skipRing.anchorMin = _skipRing.anchorMax = _skipRing.pivot = new Vector2(1, 0.5f);
            _skipRing.sizeDelta = new Vector2(skipRingSize, skipRingSize);
            _skipRing.anchoredPosition = Vector2.zero;

            _skipTrack = NewImage("Track", _skipRing, ring, new Color(1f, 1f, 1f, 0.28f));
            Stretch(_skipTrack.rectTransform);
            _skipFill = NewImage("Fill", _skipRing, ring, TextCol);
            Stretch(_skipFill.rectTransform);
            _skipFill.type = Image.Type.Filled;
            _skipFill.fillMethod = Image.FillMethod.Radial360;
            _skipFill.fillOrigin = (int)Image.Origin360.Top;
            _skipFill.fillClockwise = true;
            _skipFill.fillAmount = 0f;

            Prewarm(skipHint);
            _skip = NewText("Label", grt, skipHint, 20f, TextCol);
            _skip.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform srt = _skip.rectTransform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(600 - skipRingSize - 14f, skipRingSize);
            srt.anchoredPosition = new Vector2(-skipRingSize - 14f, 0f);
        }

        /// <summary>스킵 게이지 진행도 (0~1). 0 보다 크면 힌트를 밝게 표시.</summary>
        public void SetSkipProgress(float progress01)
        {
            _skipProgress = Mathf.Clamp01(progress01);
            if (_skipFill != null) _skipFill.fillAmount = _skipProgress;
        }

        void BuildLowerThird(RectTransform parent)
        {
            _lt = new GameObject("LowerThird", typeof(RectTransform)).GetComponent<RectTransform>();
            _lt.SetParent(parent, false);
            _lt.anchorMin = _lt.anchorMax = _lt.pivot = new Vector2(0, 0);
            _ltGroup = _lt.gameObject.AddComponent<CanvasGroup>();
            _ltGroup.alpha = 0;
            _ltMask = _lt.gameObject.AddComponent<RectMask2D>(); // 왼쪽 → 오른쪽 와이프

            // 아래 탭: 바 뒤에서 내려오므로 바보다 먼저 생성(뒤에 그려짐)
            Image tab = NewImage("SubtitleTab", _lt, roundedSprite, Color.white);
            Rounded(tab);
            Gradient(tab, BarTop, BarBottom);
            _ltTab = tab.rectTransform;
            _ltTab.anchorMin = _ltTab.anchorMax = _ltTab.pivot = new Vector2(0, 1);
            _ltTabGroup = tab.gameObject.AddComponent<CanvasGroup>();
            TopHighlight(_ltTab);
            _ltSub = NewText("SubtitleText", _ltTab, "", 21f, TextCol);
            _ltSub.alignment = TextAlignmentOptions.Center;
            Stretch(_ltSub.rectTransform);

            // 메인 바: [코너색] 이름  |  [라벨]
            Image bar = NewImage("Bar", _lt, roundedSprite, Color.white);
            Rounded(bar);
            Gradient(bar, BarTop, BarBottom);
            _ltBar = bar.rectTransform;
            _ltBar.anchorMin = _ltBar.anchorMax = _ltBar.pivot = new Vector2(0, 1);
            _ltBar.anchoredPosition = Vector2.zero;
            TopHighlight(_ltBar);

            Image corner = NewImage("Corner", _ltBar, null, Color.white);
            PlaceMid(corner.rectTransform, 0f, new Vector2(12f, 0f), new Vector2(14f, 40f));
            _ltCorner = Gradient(corner, Color.white, Color.white);

            _ltTitle = NewText("Name", _ltBar, "", 38f, TextCol);
            _ltTitle.alignment = TextAlignmentOptions.MidlineLeft;
            PlaceMid(_ltTitle.rectTransform, 0f, new Vector2(40f, 1f), new Vector2(300f, BarH));

            _ltSep = NewImage("Separator", _ltBar, null, SeparatorCol);
            PlaceMid(_ltSep.rectTransform, 1f, Vector2.zero, new Vector2(3f, 25f));

            Image box = NewImage("LabelBox", _ltBar, roundedSprite, Color.white);
            Rounded(box);
            Gradient(box, RoundBoxTop, RoundBoxBottom);
            _ltBox = box.rectTransform;
            PlaceMid(_ltBox, 1f, new Vector2(-12f, 0f), new Vector2(60f, 30f));
            _ltLabel = NewText("Label", _ltBox, "", 20f, RoundTextCol);
            _ltLabel.alignment = TextAlignmentOptions.Center;
            Stretch(_ltLabel.rectTransform);

            _lt.gameObject.SetActive(false);
        }

        // ---------- API ----------

        public void SetVisible(bool visible)
        {
            Build();
            _canvas.gameObject.SetActive(visible);
        }

        public void SetLetterbox(float amount01)
        {
            _letterbox = _letterboxTarget = Mathf.Clamp01(amount01);
            ApplyLetterbox();
        }

        public void AnimateLetterbox(bool show, float duration)
        {
            _letterboxTarget = show ? 1f : 0f;
            _letterboxSpeed = 1f / Mathf.Max(0.01f, duration);
        }

        public float FadeAlpha => _fade != null ? _fade.color.a : 0f;

        public void SetFade(float alpha)
        {
            _fadeFrom = _fadeTo = alpha;
            _fadeT = 1f;
            SetAlpha(_fade, alpha);
        }

        public void FadeTo(float alpha, float duration)
        {
            if (duration <= 0f) { SetFade(alpha); return; }
            _fadeFrom = FadeAlpha;
            _fadeTo = alpha;
            _fadeDur = duration;
            _fadeT = 0f;
        }

        /// <summary>섬광: 하얗게 번쩍인 뒤 duration 동안 사라짐.</summary>
        public void Flash(float duration, float strength = 1f)
        {
            _flashT = 0f;
            _flashDur = Mathf.Max(0.05f, duration);
            _flashStrength = Mathf.Clamp01(strength);
            _flashWhite.gameObject.SetActive(true);
            _flashSprite.gameObject.SetActive(screenFlashSprite != null);
            if (_flashSprite.sprite != screenFlashSprite) _flashSprite.sprite = screenFlashSprite;
        }

        /// <param name="label">바 오른쪽 회색 박스 (예: 도전자 / 챔피언). 비우면 박스 없음</param>
        /// <param name="title">선수 이름</param>
        /// <param name="subtitle">아래 탭 (예: 전적). 비우면 탭 없음</param>
        /// <param name="accent">왼쪽 코너 블록 색 (스코어보드: 플레이어 레드 / 보스 블랙)</param>
        public void ShowLowerThird(string label, string title, string subtitle, Color accent, float hold)
        {
            Build();
            Prewarm(label + title + subtitle);
            _ltLabel.text = label;
            _ltTitle.text = title;
            _ltSub.text = subtitle;
            accent.a = 1f;
            _ltCorner.Set(accent, Color.Lerp(accent, Color.black, 0.3f));

            float nameW = Mathf.Ceil(_ltTitle.GetPreferredValues(title).x) + 4f;
            _ltTitle.rectTransform.sizeDelta = new Vector2(nameW, BarH);

            bool hasLabel = !string.IsNullOrEmpty(label);
            float boxW = hasLabel ? Mathf.Max(44f, Mathf.Ceil(_ltLabel.GetPreferredValues(label).x) + 26f) : 0f;
            _ltBox.gameObject.SetActive(hasLabel);
            _ltSep.gameObject.SetActive(hasLabel);
            _ltBox.sizeDelta = new Vector2(boxW, 30f);
            _ltSep.rectTransform.anchoredPosition = new Vector2(-12f - boxW - 16f, 0f);

            // 왼쪽 여백 40 + 이름 + 32 + (구분선 3 + 16 + 박스 + 12)
            float barW = Mathf.Max(260f, 40f + nameW + 32f + (hasLabel ? 3f + 16f + boxW + 12f : 0f));
            _ltBar.sizeDelta = new Vector2(barW, BarH);

            bool hasSub = !string.IsNullOrEmpty(subtitle);
            float tabW = hasSub ? Mathf.Max(120f, Mathf.Ceil(_ltSub.GetPreferredValues(subtitle).x) + 40f) : 0f;
            _ltTab.gameObject.SetActive(hasSub);
            _ltTab.sizeDelta = new Vector2(tabW, TabH);

            _ltW = Mathf.Max(barW, TabIndent + tabW);
            _lt.sizeDelta = new Vector2(_ltW, BarH + TabGap + TabH);
            _lt.localScale = Vector3.one * lowerThirdScale;

            _ltHold = Mathf.Max(0.5f, hold);
            _ltT = 0f;
            _ltHiding = false;
            _lt.gameObject.SetActive(true);
            UpdateLowerThird(0f);
        }

        public void HideLowerThird(bool instant = false)
        {
            if (_ltT < 0f) return;
            if (instant) { _ltT = -1f; _ltGroup.alpha = 0; _lt.gameObject.SetActive(false); return; }
            if (!_ltHiding) { _ltHiding = true; _ltHideT = 0f; }
        }

        public void ShowSkipHint(bool show) => _skipTarget = show ? 0.55f : 0f;

        /// <summary>스킵 등으로 즉시 모든 효과를 끔.</summary>
        public void ClearAll()
        {
            SetFade(0f);
            _flashT = 99f;
            _flashWhite.gameObject.SetActive(false);
            _flashSprite.gameObject.SetActive(false);
            HideLowerThird(true);
            _skipTarget = _skipAlpha = 0f;
            if (_skipGroup != null) _skipGroup.alpha = 0f;
            SetSkipProgress(0f);
        }

        // ---------- 애니메이션 ----------

        void Update()
        {
            if (_canvas == null || !_canvas.gameObject.activeSelf) return;
            float dt = Time.unscaledDeltaTime;

            if (!Mathf.Approximately(_letterbox, _letterboxTarget))
            {
                _letterbox = Mathf.MoveTowards(_letterbox, _letterboxTarget, _letterboxSpeed * dt);
                ApplyLetterbox();
            }

            if (_fadeT < 1f)
            {
                _fadeT = Mathf.Min(1f, _fadeT + dt / Mathf.Max(0.001f, _fadeDur));
                SetAlpha(_fade, Mathf.Lerp(_fadeFrom, _fadeTo, Smooth(_fadeT)));
            }

            UpdateFlash(dt);
            UpdateLowerThird(dt);

            // 평소엔 반투명, 누르고 있는 동안은 또렷하게 + 원이 살짝 커짐
            _skipAlpha = Mathf.MoveTowards(_skipAlpha, _skipTarget, dt * 1.5f);
            _skipShown = Mathf.MoveTowards(_skipShown, _skipProgress > 0.001f && _skipTarget > 0f ? 1f : 0f, dt * 6f);
            if (_skipGroup != null)
            {
                _skipGroup.alpha = _skipTarget > 0f || _skipAlpha > 0f ? Mathf.Lerp(_skipAlpha, 1f, _skipShown) : 0f;
                _skipRing.localScale = Vector3.one * (1f + 0.12f * _skipShown);
            }
        }

        void UpdateFlash(float dt)
        {
            if (_flashT > _flashDur + 0.2f) return;
            _flashT += dt;
            // 0.04초 만에 최대 → 짧게 유지 → 지수적으로 사라짐
            const float attack = 0.04f, hold = 0.05f;
            float a;
            if (_flashT < attack) a = _flashT / attack;
            else if (_flashT < attack + hold) a = 1f;
            else a = Mathf.Exp(-5f * (_flashT - attack - hold) / _flashDur);
            float done = _flashT >= _flashDur ? Mathf.Clamp01(1f - (_flashT - _flashDur) / 0.2f) : 1f;
            a *= done * _flashStrength;

            SetAlpha(_flashWhite, a * 0.85f);
            SetAlpha(_flashSprite, Mathf.Clamp01(a * 1.3f));
            float s = Mathf.Lerp(0.85f, 1.35f, Mathf.Clamp01(_flashT / (_flashDur + 0.2f)));
            _flashSprite.rectTransform.localScale = new Vector3(s, s, 1);

            if (_flashT > _flashDur + 0.2f)
            {
                _flashWhite.gameObject.SetActive(false);
                _flashSprite.gameObject.SetActive(false);
            }
        }

        void UpdateLowerThird(float dt)
        {
            if (_ltT < 0f) return;
            _ltT += dt;

            // 등장: 바가 왼쪽부터 짧게 와이프 → 아래 탭이 바 뒤에서 내려옴 (방송 그래픽처럼 빠르고 담백하게)
            float reveal = EaseOutCubic(Mathf.Clamp01(_ltT / 0.3f));
            _ltMask.padding = new Vector4(0f, 0f, _ltW * (1f - reveal), 0f);
            float alpha = Mathf.Clamp01(_ltT / 0.1f);
            float tabK = EaseOutCubic(Mathf.Clamp01((_ltT - 0.22f) / 0.26f));
            _ltTab.anchoredPosition = new Vector2(TabIndent, Mathf.Lerp(-(BarH - TabH), -(BarH + TabGap), tabK));
            _ltTabGroup.alpha = tabK;

            if (!_ltHiding && _ltT > _ltHold) { _ltHiding = true; _ltHideT = 0f; }
            if (_ltHiding)
            {
                _ltHideT += dt;
                float k = Mathf.Clamp01(_ltHideT / 0.25f);
                alpha *= 1f - k;
                if (k >= 1f) { _ltT = -1f; _lt.gameObject.SetActive(false); }
            }

            _ltGroup.alpha = alpha;
            _lt.anchoredPosition = new Vector2(lowerThirdMargin.x, letterboxHeight * _letterbox + lowerThirdMargin.y);
        }

        void ApplyLetterbox()
        {
            if (_barTop == null) return;
            float h = letterboxHeight * Smooth(_letterbox);
            _barTop.sizeDelta = new Vector2(0, h);
            _barBottom.sizeDelta = new Vector2(0, h);
        }

        // ---------- helpers ----------

        static Color C(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);

        void Prewarm(string text)
        {
            if (_font != null && !string.IsNullOrEmpty(text)) _font.TryAddCharacters(text);
        }

        static void Rounded(Image img)
        {
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = 8f / Radius; // 스프라이트 8px 라운드 → 캔버스 4px
        }

        static UIVerticalGradient Gradient(Graphic g, Color top, Color bottom)
        {
            var grad = g.gameObject.AddComponent<UIVerticalGradient>();
            grad.Set(top, bottom);
            return grad;
        }

        static void TopHighlight(RectTransform parent)
        {
            Image hl = NewImage("TopHighlight", parent, null, Highlight);
            RectTransform r = hl.rectTransform;
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f);
            r.offsetMin = new Vector2(Radius, -1f); r.offsetMax = new Vector2(-Radius, 0f);
        }

        static void PlaceMid(RectTransform r, float anchorX, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(anchorX, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        /// <summary>UI_RoundedRect.png 와 같은 32x32 / 8px 라운드 스프라이트.</summary>
        static Sprite MakeRoundedSprite()
        {
            const int size = 32; const float rad = 8f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, rad, size - rad), cy = Mathf.Clamp(py, rad, size - rad);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - rad;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
        }

        /// <summary>안티앨리어싱된 원형 링 (스킵 게이지용, Radial360 채우기).</summary>
        static Sprite MakeRingSprite()
        {
            const int size = 128; const float outer = 62f, thick = 9f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - (outer - thick) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);
        static float EaseOutCubic(float t) { t = 1f - t; return 1f - t * t * t; }

        static void SetAlpha(Graphic g, float a)
        {
            if (g == null) return;
            Color c = g.color;
            c.a = a;
            g.color = c;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        static void Place(TextMeshProUGUI t, Vector2 topLeft, Vector2 size)
        {
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = topLeft;
            r.sizeDelta = size;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        static void Center(RectTransform r, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
        }
    }
}
