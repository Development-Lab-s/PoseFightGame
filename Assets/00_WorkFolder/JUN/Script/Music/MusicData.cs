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

        public TimelineAsset Timeline => _timeline;
        public double BPM => _bpm;
        private double SecondsPerBeat => 60.0 / _bpm;

        public double SongTimeToBeat(double songTime)
        {
            return (songTime - _firstBeatOffset) / SecondsPerBeat;
        }

        public double BeatToSongTime(double beat)
        {
            return _firstBeatOffset + beat * SecondsPerBeat;
        }
    }
}
