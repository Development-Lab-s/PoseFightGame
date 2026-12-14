using TMPro;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public sealed class SelectRecordView : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageNameText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private TMP_Text clearText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text stageNumberText;

        private const string NoRecord = "-";

        public void Show(string stage, int number)
        {
            BattleRecords.Record record = BattleRecords.Load(stage);
            stageNameText.text = stage;
            stageNumberText.text = $"1-{number}";
            bestScoreText.text = record.Exists ? Dots(record.Score) : NoRecord;
            accuracyText.text = record.Exists ? $"{record.Accuracy:0.0}%" : NoRecord;
            clearText.text = record.Exists ? "CRUSHED!" : "NOT PLAYED";
            gradeText.text = record.Exists ? record.Grade : NoRecord;
        }

        private static string Dots(int value) => value.ToString("N0").Replace(',', '.');
    }
}
