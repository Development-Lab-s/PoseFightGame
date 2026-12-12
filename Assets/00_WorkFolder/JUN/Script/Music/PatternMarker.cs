using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    public sealed class CueLeadTimeAttribute : PropertyAttribute { }

    public sealed class PatternMarker : Marker, INotification, INotificationOptionProvider
    {
        [SerializeField] private Pattern _pattern;
        [SerializeField, CueLeadTime, Tooltip("Seconds before this marker to show the cue. Set to -1 to use the Pattern default.")]
        private float _minimumCueLeadSeconds = -1f;
        [SerializeField, Min(0f), Tooltip("Advance this cue's display without moving its target time.")]
        private float _cueStartAdvanceSeconds;

        public Pattern Pattern => _pattern;
        internal float CueStartAdvanceSeconds => _cueStartAdvanceSeconds;
        public float MinimumCueLeadSeconds => _minimumCueLeadSeconds >= 0f
            ? _minimumCueLeadSeconds
            : (_pattern != null ? _pattern.DefaultCueLeadSeconds : Pattern.StandardCueLeadSeconds);
        
        public PropertyName id => new(nameof(PatternMarker));
        // Allow the notification to fire again on each Timeline loop.
        public NotificationFlags flags => 0;
    }
}
