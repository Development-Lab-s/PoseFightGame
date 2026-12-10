using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Events;

namespace _00_WorkFolder.JUN.Script.Music
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MusicPlayer))]
    public sealed class PoseJudgmentEvents : MonoBehaviour
    {
        [SerializeField] private UnityEvent<Pattern> _onPerfect = new();
        [SerializeField] private UnityEvent<Pattern> _onGood = new();
        [SerializeField] private UnityEvent<Pattern> _onMiss = new();

        private MusicPlayer _player;

        private void Awake() => _player = GetComponent<MusicPlayer>();

        private void OnEnable() => _player.PatternJudged += RelayJudgment;

        private void OnDisable() => _player.PatternJudged -= RelayJudgment;

        private void RelayJudgment(Pattern pattern, PoseAction action, MusicPlayer.TimingGrade grade, double? delta)
        {
            switch (grade)
            {
                case MusicPlayer.TimingGrade.Perfect:
                    _onPerfect.Invoke(pattern);
                    break;
                case MusicPlayer.TimingGrade.Good:
                    _onGood.Invoke(pattern);
                    break;
                case MusicPlayer.TimingGrade.Miss:
                    _onMiss.Invoke(pattern);
                    break;
            }
        }
    }
}
