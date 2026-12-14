using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    [CreateAssetMenu(fileName = "StageDataSO", menuName = "Scriptable Objects/StageDataSO")]
    public class StageDataSO : ScriptableObject
    {
        public string stageName;
        public MusicData music;
        public AudioClip previewClip;
        [Min(0f)] public float previewStart;
    }
}
