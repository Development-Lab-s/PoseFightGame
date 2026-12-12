using System;
using UnityEngine;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CreateAssetMenu(fileName = "MusicData", menuName = "SO/MusicDataSO")]
    public class MusicData : ScriptableObject
    {
        [SerializeField] private TimelineAsset _timeline;
        [SerializeField, Min(1f)] private double _bpm = 100.0;
        [SerializeField, Min(0f)] private double _firstBeatOffset;
        [SerializeField] private bool _loop;

        public TimelineAsset Timeline => _timeline;
        public double BPM => _bpm;
        public double BeatSeconds => 60.0 / _bpm;
        public bool Loop => _loop;

        public double SnapToHalfBeat(double time)
        {
            double halfBeatSeconds = 60.0 / _bpm / 2.0;
            double halfBeats = (time - _firstBeatOffset) / halfBeatSeconds;
            double nearestHalfBeat = Math.Round(halfBeats, MidpointRounding.AwayFromZero);
            double snappedTime = _firstBeatOffset + nearestHalfBeat * halfBeatSeconds;

            // Timeline markers start at zero, so use the next grid point if needed.
            if (snappedTime < 0.0) snappedTime += halfBeatSeconds;
            return snappedTime;
        }
    }
}
