using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CreateAssetMenu(fileName = "MusicData", menuName = "SO/MusicDataSO", order = 0)]
    public class MusicData : ScriptableObject
    {
        public AudioClip Clip { get; }
        public float BPM { get; }
        public float songTime { get; }
        public float firstBeatOffset { get; }
    }
}