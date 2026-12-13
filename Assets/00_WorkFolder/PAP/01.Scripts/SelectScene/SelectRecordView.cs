using TMPro;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    // 선택 화면 HUD: 지금 고른 스테이지 이름과 베스트 기록(점수 · 정확도 · 등급)을 보여준다.
    public sealed class SelectRecordView : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageNameText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private TMP_Text clearText;   // 깬 적 있으면 CRUSHED!
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text stageNumberText;   // 1-1, 1-2 ...
        [SerializeField] private TMP_Text totalText;         // 모든 스테이지 베스트 점수 합

        private const string NoRecord = "-";

        public void Show(string stage, int number, int total)
        {
            BattleRecords.Record record = BattleRecords.Load(stage);
            stageNameText.text = stage;
            stageNumberText.text = $"1-{number}";
            totalText.text = Dots(total);
            bestScoreText.text = record.Exists ? Dots(record.Score) : NoRecord;
            accuracyText.text = record.Exists ? $"{record.Accuracy:0.0}%" : NoRecord;
            clearText.text = record.Exists ? "CRUSHED!" : "NOT PLAYED";
            gradeText.text = record.Exists ? record.Grade : NoRecord;
        }

        // 116130 → 116.130
        private static string Dots(int value) => value.ToString("N0").Replace(',', '.');
    }
}
