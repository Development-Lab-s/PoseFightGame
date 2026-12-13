using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 전투 화면 HUD (덴샤어택 스타일, "Battle HUD Canvas")
    // 왼쪽 위: 시계 + 남은 시간 / 가운데 위: 정확도 / 오른쪽 위: 총점 + 플러스 · 마이너스
    public sealed class BattleHUD : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;
        [SerializeField] private BattleScore score;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private RectTransform progressFill;   // 오른쪽 끝(anchorMax.x)을 진행도만큼 늘린다
        [SerializeField] private Image clockPie;                // 시계 아이콘 안의 부채꼴 (진행도만큼 참)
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
            float progress = duration > 0.0 ? (float)(time / duration) : 0f;
            progressFill.anchorMax = new Vector2(progress, 1f);
            if (clockPie != null) clockPie.fillAmount = progress;
            int remaining = Mathf.CeilToInt((float)(duration - time));
            timerText.text = $"{remaining / 60:00}:{remaining % 60:00}";
            accuracyText.text = $"{score.Accuracy:0.0}%";

            Show(plusText, ref _plus, score.Plus, $"+{score.Plus:N0}");
            Show(minusText, ref _minus, score.Minus, $"-{score.Minus:N0}");
            Show(totalText, ref _total, score.Total, ScoreBoard(score.Total));
        }

        // 041 781 처럼 6자리, 앞에 채운 0은 흐리게 (덴샤어택 점수판)
        private static string ScoreBoard(int value)
        {
            string digits = Mathf.Clamp(value, 0, 999999).ToString("000000");
            int zeros = 0;
            while (zeros < 5 && digits[zeros] == '0') zeros++;
            string spaced = digits.Substring(0, 3) + " " + digits.Substring(3);
            int dim = zeros < 3 ? zeros : zeros + 1;   // 가운데 띄어쓰기까지 흐리게
            return $"<color=#6E6E6E>{spaced.Substring(0, dim)}</color>{spaced.Substring(dim)}";
        }

        // 값이 바뀌었을 때만 글자를 바꾸고 톡 튀게
        private static void Show(TMP_Text text, ref int shown, int value, string shownText)
        {
            if (shown == value) return;
            bool first = shown == NotShown;
            shown = value;
            text.text = shownText;
            if (first) return;
            text.transform.DOKill(true);
            text.transform.DOPunchScale(Vector3.one * PopScale, PopTime, 6).SetUpdate(true);
        }
    }
}
