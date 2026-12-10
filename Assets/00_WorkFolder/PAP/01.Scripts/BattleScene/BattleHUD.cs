using DG.Tweening;
using TMPro;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 전투 화면 HUD (선택씬 검은 리본 프레임 스타일, "Battle HUD Canvas")
    // 위: 남은 시간 · 음악 진행도 · 정확도 / 아래: 플러스 점수 · 총점 · 마이너스 점수
    public sealed class BattleHUD : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;
        [SerializeField] private BattleScore score;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private RectTransform progressFill;   // 오른쪽 끝(anchorMax.x)을 진행도만큼 늘린다
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private TMP_Text plusText;
        [SerializeField] private TMP_Text totalText;
        [SerializeField] private TMP_Text minusText;

        private const float PopScale = 0.25f;   // 점수가 바뀔 때 글자가 튀는 크기
        private const float PopTime = 0.25f;

        private const int NotShown = int.MinValue;
        private int _plus = NotShown, _minus = NotShown, _total = NotShown;

        private void Update()
        {
            double duration = music.Data != null && music.Data.Timeline != null ? music.Data.Timeline.duration : 0.0;
            double time = duration > 0.0 ? System.Math.Clamp(music.PlaybackTime, 0.0, duration) : 0.0;
            progressFill.anchorMax = new Vector2(duration > 0.0 ? (float)(time / duration) : 0f, 1f);
            int remaining = Mathf.CeilToInt((float)(duration - time));
            timerText.text = $"{remaining / 60}:{remaining % 60:00}";
            accuracyText.text = $"{score.Accuracy:0.0}%";

            Show(plusText, ref _plus, score.Plus, "+{0:N0}");
            Show(minusText, ref _minus, score.Minus, "-{0:N0}");
            Show(totalText, ref _total, score.Total, "{0:N0}");
        }

        // 값이 바뀌었을 때만 글자를 바꾸고 톡 튀게
        private static void Show(TMP_Text text, ref int shown, int value, string format)
        {
            if (shown == value) return;
            bool first = shown == NotShown;
            shown = value;
            text.text = string.Format(format, value);
            if (first) return;
            text.transform.DOKill(true);
            text.transform.DOPunchScale(Vector3.one * PopScale, PopTime, 6).SetUpdate(true);
        }
    }
}
