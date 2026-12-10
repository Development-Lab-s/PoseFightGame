using System.Linq;
using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 포즈 패턴을 배틀에 연결한다.
    // - 피하기(덕/슬립) 마커: 타격 시점보다 조금 먼저 적 공격 모션 재생, 못 피하면(Miss) 플레이어가 맞음
    // - 펀치 마커: PERFECT/GOOD이면 적에게 데미지
    public sealed class PosePatternBattle : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;
        [SerializeField] private PlayableDirector director;
        [SerializeField] private Boss.Enemy enemy;
        [SerializeField] private HealthSystem health;
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private GameObject calibrationPrompt;
        [SerializeField] private ComicFX.ComicImpactFX comic;

        private const float ImpactLead = 0.4f;  
        private const int PerfectGain = 7;
        private const int GoodGain = 3;
        private const int MissDamage = 3;
        private const PoseAction Dodges = PoseAction.Duck | PoseAction.LeftSlip | PoseAction.RightSlip;

        private PatternMarker[] _attacks = new PatternMarker[0];   
        private int _next;
        private bool _started;

        private void OnEnable() => music.PatternJudged += OnJudged;

        private void OnDisable() => music.PatternJudged -= OnJudged;

        public void StartBattle()
        {
            _started = true;
            _next = 0;
            var markers = music.Data != null && music.Data.Timeline != null ? music.Data.Timeline.markerTrack : null;
            if (markers != null)
                _attacks = markers.GetMarkers().OfType<PatternMarker>()
                    .Where(marker => marker.Pattern != null && IsDodge(marker.Pattern))
                    .OrderBy(marker => marker.time)
                    .ToArray();
            music.Play();   
        }

        private void Update()
        {
            bool waiting = _started && !runner.Catalog.IsCalibrated;
            if (calibrationPrompt.activeSelf != waiting) calibrationPrompt.SetActive(waiting);

            if (director.state != PlayState.Playing) return;
            while (_next < _attacks.Length && director.time >= _attacks[_next].time - ImpactLead)
            {
                enemy.PlayPatternAttack(AttackFor(_attacks[_next].Pattern.RequiredPoses));
                _next++;
            }
        }

        private void OnJudged(Pattern pattern, PoseAction action, MusicPlayer.TimingGrade grade, double? delta)
        {
            if (IsDodge(pattern))
            {
                if (grade == MusicPlayer.TimingGrade.Miss)
                {
                    enemy.PlayPatternAttack("JAB");
                    health.TakeEnemyDamage(MissDamage);
                }
                else comic.PlayDodge(action);
                return;
            }
            if (grade == MusicPlayer.TimingGrade.Perfect) health.TakeDamage(PerfectGain);
            else if (grade == MusicPlayer.TimingGrade.Good) health.TakeDamage(GoodGain);
        }

        private static bool IsDodge(Pattern pattern) => (pattern.RequiredPoses & Dodges) != 0;

        private static string AttackFor(PoseAction pose) => pose switch
        {
            PoseAction.Duck => "HOOK_R",
            PoseAction.LeftSlip => "CROSS",
            _ => "JAB",
        };
    }
}
