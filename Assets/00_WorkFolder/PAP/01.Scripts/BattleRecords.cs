using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public static class BattleRecords
    {
        public static string CurrentStage = "The Gym";
        public static MusicData CurrentMusic;

        public struct Record
        {
            public bool Exists;
            public int Score;
            public float Accuracy;
            public string Grade;
        }

        public static string GradeFor(float accuracy) =>
            accuracy >= 95f ? "S" : accuracy >= 85f ? "A" : accuracy >= 70f ? "B" : accuracy >= 50f ? "C" : "D";

        public static Color GradeColor(string grade) => grade switch
        {
            "S" => new Color(1f, 0.84f, 0.25f),
            "A" => new Color(1f, 0.42f, 0.25f),
            "B" => new Color(0.3f, 0.85f, 1f),
            "C" => new Color(0.45f, 1f, 0.45f),
            _ => new Color(0.7f, 0.7f, 0.7f),
        };

        public static Record Load(string stage) => new Record
        {
            Exists = PlayerPrefs.HasKey(Key(stage, "Score")),
            Score = PlayerPrefs.GetInt(Key(stage, "Score")),
            Accuracy = PlayerPrefs.GetFloat(Key(stage, "Accuracy")),
            Grade = PlayerPrefs.GetString(Key(stage, "Grade"), "-"),
        };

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
