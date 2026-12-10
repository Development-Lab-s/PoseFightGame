using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    public sealed class PatternMarker : Marker, INotification, INotificationOptionProvider
    {
        [SerializeField] private Pattern _pattern;
        [SerializeField, Min(0f), Tooltip("Seconds before this marker when its cue can appear.")]
        private float _minimumCueLeadSeconds = 1.6f;

        public Pattern Pattern => _pattern;
        public float MinimumCueLeadSeconds => _minimumCueLeadSeconds;
        
        public PropertyName id => new(nameof(PatternMarker));
        // Allow the notification to fire again on each Timeline loop.
        public NotificationFlags flags => 0;
    }
}
