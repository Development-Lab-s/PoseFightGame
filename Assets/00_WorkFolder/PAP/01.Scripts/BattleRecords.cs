using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    // 스테이지별 베스트 기록 (PlayerPrefs에 저장) + 등급 계산.
    // 선택 화면이 CurrentStage를 정하고 → 배틀 결과창이 저장 → 선택 화면이 다시 읽어서 보여준다.
    public static class BattleRecords
    {
        public static string CurrentStage = "The Gym";   // 선택 화면에서 고른 스테이지 이름 (SelectStageHandler가 넣음)
        public static MusicData CurrentMusic;            // 선택 화면에서 고른 노래 (비어 있으면 전투 씬에 넣어 둔 노래)

        public struct Record
        {
            public bool Exists;
            public int Score;
            public float Accuracy;
            public string Grade;
        }

        // 등급: 정확도(%) 기준
        public static string GradeFor(float accuracy) =>
            accuracy >= 95f ? "S" : accuracy >= 85f ? "A" : accuracy >= 70f ? "B" : accuracy >= 50f ? "C" : "D";

        public static Color GradeColor(string grade) => grade switch
        {
            "S" => new Color(1f, 0.84f, 0.25f),    // 금색
            "A" => new Color(1f, 0.42f, 0.25f),    // 주황
            "B" => new Color(0.3f, 0.85f, 1f),     // 하늘
            "C" => new Color(0.45f, 1f, 0.45f),    // 초록
            _ => new Color(0.7f, 0.7f, 0.7f),      // 회색
        };

        public static Record Load(string stage) => new Record
        {
            Exists = PlayerPrefs.HasKey(Key(stage, "Score")),
            Score = PlayerPrefs.GetInt(Key(stage, "Score")),
            Accuracy = PlayerPrefs.GetFloat(Key(stage, "Accuracy")),
            Grade = PlayerPrefs.GetString(Key(stage, "Grade"), "-"),
        };

        // 점수가 기존 베스트보다 높으면 저장하고 true
        public static bool SaveIfBest(string stage, int score, float accuracy)
        {
            Record best = Load(stage);
            if (best.Exists && score <= best.Score) return false;
            PlayerPrefs.SetInt(Key(stage, "Score"), score);
            PlayerPrefs.SetFloat(Key(stage, "Accuracy"), accuracy);
            PlayerPrefs.SetString(Key(stage, "Grade"), GradeFor(accuracy));
            PlayerPrefs.Save();
            return true;
        }

        private static string Key(string stage, string field) => $"Best.{stage}.{field}";
    }
}
