using System.Linq;
using _00_WorkFolder.JUN.Script.Music;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public sealed class PosePatternBattle : MonoBehaviour
    {
        [SerializeField] private MusicPlayer music;
        [SerializeField] private PlayableDirector director;
        [SerializeField] private Boss.Enemy enemy; 
        [SerializeField] private HealthSystem health;
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private GameObject calibrationPrompt;  

        private const float ImpactLead = 0.4f; 
        private const int PerfectGain = 7;
        private const int GoodGain = 3;
        private const int MissDamage = 3;
        private const PoseAction Dodges = PoseAction.Duck | PoseAction.LeftSlip | PoseAction.RightSlip;

        private PatternMarker[] _attacks = new PatternMarker[0];
        private TimelineAsset _timeline;
        private int _next;
        private double _lastTime;
        private bool _started;

        private void OnEnable() => music.PatternJudged += OnJudged;

        private void OnDisable() => music.PatternJudged -= OnJudged;

        public void StartBattle()
        {
            _started = true;
            music.Play();
        }

        private void Update()
        {
            bool waiting = _started && !runner.Catalog.IsCalibrated;
            if (calibrationPrompt.activeSelf != waiting) calibrationPrompt.SetActive(waiting);

            if (director.state != PlayState.Playing) return;
            var timeline = director.playableAsset as TimelineAsset;
            if (timeline != _timeline) Load(timeline);
            double time = music.PlaybackTime;
            if (time < _lastTime) _next = 0;
            _lastTime = time;

            while (_next < _attacks.Length && time >= _attacks[_next].time - ImpactLead)
            {
                enemy.PlayPatternAttack(AttackFor(_attacks[_next].Pattern.RequiredPoses));
                _next++;
            }
        }

        private void Load(TimelineAsset timeline)
        {
            _timeline = timeline;
            _next = 0;
            var track = timeline == null ? null : timeline.markerTrack;
            _attacks = track == null || track.muted
                ? new PatternMarker[0]
                : track.GetMarkers().OfType<PatternMarker>()
                    .Where(marker => marker.Pattern != null && IsDodge(marker.Pattern))
                    .OrderBy(marker => marker.time)
                    .ToArray();
        }

        private void OnJudged(Pattern pattern, PoseAction action, MusicPlayer.TimingGrade grade, double? delta)
        {
            if (IsDodge(pattern))
            {
                if (grade == MusicPlayer.TimingGrade.Miss) health.TakeEnemyDamage(MissDamage);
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
