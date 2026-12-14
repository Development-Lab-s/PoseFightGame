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

        [SerializeField, HideInInspector] private float _minimumCueLeadSeconds = -1f;
        [SerializeField, HideInInspector] private float _cueStartAdvanceSeconds;

        public Pattern Pattern => _pattern;

        public float GetCueLeadBeats(double beatSeconds)
        {
            if (_cueLeadBeats >= 0f) return _cueLeadBeats;
            if (_minimumCueLeadSeconds >= 0f && beatSeconds > 0.0)
                return PoseCueTiming.RoundToHalfBeats((_minimumCueLeadSeconds + _cueStartAdvanceSeconds) / beatSeconds);
            return _pattern != null ? _pattern.DefaultCueLeadBeats : Pattern.StandardCueLeadBeats;
        }

        public PropertyName id => new(nameof(PatternMarker));
        public NotificationFlags flags => 0;
    }
}
