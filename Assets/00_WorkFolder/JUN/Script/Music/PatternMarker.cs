using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    public sealed class CueLeadTimeAttribute : PropertyAttribute { }

    public sealed class PatternMarker : Marker, INotification, INotificationOptionProvider
    {
        [SerializeField] private Pattern _pattern;
        [SerializeField, CueLeadTime, Tooltip("Beats before this note to show the cue, in half-beat steps. Set to -1 to use the Pattern default.")]
        private float _cueLeadBeats = -1f;

        // 박 단위로 바꾸기 전에 초로 적어 둔 값. _cueLeadBeats가 -1일 때만 읽고, 가까운 반박으로 바꿔서 쓴다.
        [SerializeField, HideInInspector] private float _minimumCueLeadSeconds = -1f;
        [SerializeField, HideInInspector] private float _cueStartAdvanceSeconds;

        public Pattern Pattern => _pattern;

        // 큐가 노트보다 몇 박 먼저 뜨는지.
        public float GetCueLeadBeats(double beatSeconds)
        {
            if (_cueLeadBeats >= 0f) return _cueLeadBeats;
            if (_minimumCueLeadSeconds >= 0f && beatSeconds > 0.0)
                return PoseCueTiming.RoundToHalfBeats((_minimumCueLeadSeconds + _cueStartAdvanceSeconds) / beatSeconds);
            return _pattern != null ? _pattern.DefaultCueLeadBeats : Pattern.StandardCueLeadBeats;
        }

        public PropertyName id => new(nameof(PatternMarker));
        // Allow the notification to fire again on each Timeline loop.
        public NotificationFlags flags => 0;
    }
}
