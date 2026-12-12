using System.Linq;
using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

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
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private GameObject calibrationPrompt;
        [SerializeField] private ComicFX.ComicImpactFX comic;

        private const float ImpactLead = 0.4f;  
        private const int PerfectStrike = 7;   // 타격 이펙트 세기 (ComicImpactFX.PlayStrike: 7 이상 PERFECT, 그 아래 GOOD)
        private const int GoodStrike = 3;
        private const PoseAction Dodges = PoseAction.Duck | PoseAction.LeftSlip | PoseAction.RightSlip;

        private PatternMarker[] _attacks = System.Array.Empty<PatternMarker>();
        private TimelineAsset _timeline;
        private int _next;
        private double _lastTime;
        private bool _started;

        private void OnEnable()
        {
            music.PatternJudged += OnJudged;
            music.PunchWhiffed += OnWhiffed;
        }

        private void OnDisable()
        {
            music.PatternJudged -= OnJudged;
            music.PunchWhiffed -= OnWhiffed;
        }

        // 패턴 없이 지른 펀치: 판정 글자 없이 화면만 살짝 친다
        private void OnWhiffed(PoseAction punch) => comic.PlayWhiff();

        public void StartBattle()
        {
            _started = true;
            _next = 0;
            _lastTime = 0.0;
            music.Play();
        }

        private void Update()
        {
            bool waiting = _started && !runner.Catalog.IsCalibrated;
            if (calibrationPrompt.activeSelf != waiting) calibrationPrompt.SetActive(waiting);

            if (director.state != PlayState.Playing) return;
            var timeline = director.playableAsset as TimelineAsset;
            if (timeline != _timeline) LoadAttacks(timeline);

            double time = music.PlaybackTime;
            if (time < _lastTime) _next = 0;
            _lastTime = time;

            while (_next < _attacks.Length && time >= _attacks[_next].time - ImpactLead)
            {
                enemy.PlayPatternAttack(AttackFor(_attacks[_next].Pattern.RequiredPoses));
                _next++;
            }
        }

        private void LoadAttacks(TimelineAsset timeline)
        {
            _timeline = timeline;
            _next = 0;
            var track = timeline == null ? null : timeline.markerTrack;
            _attacks = track == null || track.muted
                ? System.Array.Empty<PatternMarker>()
                : track.GetMarkers().OfType<PatternMarker>()
                    .Where(marker => marker.Pattern != null && IsDodge(marker.Pattern))
                    .OrderBy(marker => marker.time)
                    .ToArray();
        }

        private void OnJudged(Pattern pattern, PoseAction action, MusicPlayer.TimingGrade grade, double? delta)
        {
            if (IsDodge(pattern))
            {
                if (grade == MusicPlayer.TimingGrade.Miss)
                {
                    enemy.PlayPatternAttack("JAB");
                    comic.PlayHit();
                }
                else comic.PlayDodge(action);
                return;
            }
            if (grade == MusicPlayer.TimingGrade.Miss) return;
            comic.PlayStrike(grade == MusicPlayer.TimingGrade.Perfect ? PerfectStrike : GoodStrike);
        }   // 점수는 BattleScore가 같은 판정 이벤트를 받아서 계산

        private static bool IsDodge(Pattern pattern) => (pattern.RequiredPoses & Dodges) != 0;

        private static string AttackFor(PoseAction pose) => pose switch
        {
            PoseAction.Duck => "HOOK_R",
            PoseAction.LeftSlip => "CROSS",
            _ => "JAB",
        };
    }
}
