using Mori.PoseDetection;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    // 판정마다 화면 가운데에 성공(HIT) / 실패(MISS)만 잠깐 띄운다. 타격 이펙트를 꺼 둔 상태에서 판정 확인용.
    // 글자를 따로 안 넣으면 실행할 때 화면 위에 직접 만든다.
    public sealed class JudgmentLabel : MonoBehaviour
    {
        [SerializeField] private MusicPlayer _music;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private string _hitText = "HIT";
        [SerializeField] private string _missText = "MISS";
        [SerializeField] private Color _hitColor = new(0.3f, 1f, 0.45f);
        [SerializeField] private Color _missColor = new(1f, 0.3f, 0.3f);
        [SerializeField, Min(0.05f)] private float _showSeconds = 0.4f;

        private float _hideAt;

        private void Awake()
        {
            if (_music == null) _music = FindAnyObjectByType<MusicPlayer>();
            if (_text == null) _text = CreateText();
            _text.text = "";
        }

        private void OnEnable()
        {
            if (_music != null) _music.PatternJudged += Show;
        }

        private void OnDisable()
        {
            if (_music != null) _music.PatternJudged -= Show;
        }

        private void Update()
        {
            if (_text.text.Length > 0 && Time.unscaledTime >= _hideAt) _text.text = "";
        }

        private void Show(Pattern pattern, PoseAction action, MusicPlayer.TimingGrade grade, double? delta)
        {
            bool hit = grade != MusicPlayer.TimingGrade.Miss;
            _text.text = hit ? _hitText : _missText;
            _text.color = hit ? _hitColor : _missColor;
            _hideAt = Time.unscaledTime + _showSeconds;
        }

        private TMP_Text CreateText()
        {
            var canvasObject = new GameObject("Judgment Label Canvas", typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var textObject = new GameObject("Judgment Label", typeof(RectTransform));
            textObject.transform.SetParent(canvasObject.transform, false);
            var rect = (RectTransform)textObject.transform;
            rect.anchorMin = new Vector2(0f, 0.55f);
            rect.anchorMax = new Vector2(1f, 0.75f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 120f;
            text.fontStyle = FontStyles.Bold;
            text.raycastTarget = false;
            return text;
        }
    }
}
