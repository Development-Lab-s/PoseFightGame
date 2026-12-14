using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public sealed class BattleScore : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;

        private const int PerfectPoints = 100;
        private const int GoodPoints = 50;
        private const int HitPenalty = 100;
        private const int PunchMissPenalty = 50;
        private const PoseAction Dodges = PoseAction.Duck | PoseAction.LeftSlip | PoseAction.RightSlip;

        private int _judged;
        private float _accuracySum;

        public int Plus { get; private set; }
        public int Minus { get; private set; }
        public int Total => Plus - Minus;
        public float Accuracy => _judged == 0 ? 100f : _accuracySum / _judged * 100f;

        private void OnEnable() => music.PatternJudged += OnJudged;

        private void OnDisable() => music.PatternJudged -= OnJudged;

        private void OnJudged(Pattern pattern, PoseAction action, MusicPlayer.TimingGrade grade, double? delta)
        {
            _judged++;
            switch (grade)
            {
                case MusicPlayer.TimingGrade.Perfect:
                    Plus += PerfectPoints;
                    _accuracySum += 1f;
                    break;
                case MusicPlayer.TimingGrade.Good:
                    Plus += GoodPoints;
                    _accuracySum += 0.5f;
                    break;
                default:
                    Minus += (pattern.RequiredPoses & Dodges) != 0 ? HitPenalty : PunchMissPenalty;
                    break;
            }
        }
    }
}
