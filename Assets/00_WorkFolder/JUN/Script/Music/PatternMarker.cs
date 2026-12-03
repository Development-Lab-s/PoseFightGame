using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    public sealed class PatternMarker : Marker, INotification, INotificationOptionProvider
    {
        [SerializeField] private Pattern _pattern;
        public Pattern Pattern => _pattern;
        
        public PropertyName id => new(nameof(PatternMarker));
        public NotificationFlags flags => NotificationFlags.TriggerOnce;
    }
}