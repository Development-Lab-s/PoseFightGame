using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 전투 점수: 판정마다 플러스 점수 / 마이너스 점수를 따로 모은다. 총점 = 플러스 - 마이너스.
    // 정확도 = PERFECT 1, GOOD 0.5, MISS 0 으로 친 판정 평균 (%)
    public sealed class BattleScore : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;

        private const int PerfectPoints = 100;
        private const int GoodPoints = 50;
        private const int HitPenalty = 100;        // 못 피해서 맞음
        private const int PunchMissPenalty = 50;   // 펀치를 놓침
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
