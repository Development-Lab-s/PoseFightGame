using System.Collections;
using System.Linq;
using _00_WorkFolder.JUN.Script.Music;
using DG.Tweening;
using Mori.PoseDetection;
using TMPro;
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
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private GameObject calibrationPrompt;
        [SerializeField] private ComicFX.ComicImpactFX comic;
        [SerializeField] private TMP_Text countdownText;

        private const float ImpactLead = 0.4f;
        private const float CountStep = 0.8f;
        private const float CountPopScale = 1.6f;
        private const float CountPopTime = 0.25f;
        private const PoseAction Dodges = PoseAction.Duck | PoseAction.LeftSlip | PoseAction.RightSlip;

        private PatternMarker[] _attacks = System.Array.Empty<PatternMarker>();
        private TimelineAsset _timeline;
        private int _next;
        private double _lastTime;
        private bool _started;

        private void OnEnable() => music.PatternJudged += OnJudged;

        private void OnDisable() => music.PatternJudged -= OnJudged;

        public void StartBattle()
        {
            _started = true;
            _next = 0;
            _lastTime = 0.0;
            StartCoroutine(CountdownThenPlay());
        }

        private IEnumerator CountdownThenPlay()
        {
            while (!runner.Catalog.IsCalibrated) yield return null;

            foreach (string count in new[] { "3", "2", "1", "GO!" })
            {
                if (count == "GO!") music.Play();
                countdownText.text = count;
                countdownText.gameObject.SetActive(true);
                countdownText.transform.localScale = Vector3.one * CountPopScale;
                countdownText.transform.DOScale(1f, CountPopTime).SetEase(Ease.OutBack).SetLink(gameObject);
                yield return new WaitForSeconds(CountStep);
            }
            countdownText.gameObject.SetActive(false);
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
            if (grade == MusicPlayer.TimingGrade.Miss)
            {
                comic.PlayMiss();
                return;
            }
            comic.PlayStrike(grade == MusicPlayer.TimingGrade.Perfect, action);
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
