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
        [SerializeField] private TMP_Text countdownText;   // 3, 2, 1, GO!

        private const float ImpactLead = 0.4f;
        private const float CountStep = 0.8f;      // 숫자 하나 보여주는 시간
        private const float CountPopScale = 1.6f;  // 숫자가 크게 나왔다가 줄어듦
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

        // 3 → 2 → 1 → GO! 와 함께 음악 시작.
        // 보정은 메인 메뉴에서 저장해 둠. 메인 메뉴를 안 거치고 바로 켰을 때만 주먹 들기를 기다림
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
