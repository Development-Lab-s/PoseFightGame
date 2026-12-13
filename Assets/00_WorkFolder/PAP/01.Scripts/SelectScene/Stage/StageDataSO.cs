using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    [CreateAssetMenu(fileName = "StageDataSO", menuName = "Scriptable Objects/StageDataSO")]
    public class StageDataSO : ScriptableObject
    {
        public string stageName;   // 선택 화면에 뜨는 노래 이름 (기록도 이 이름으로 저장)
        public MusicData music;    // 전투에서 틀 노래 (타임라인 + 패턴)
        public AudioClip previewClip;  // 선택 화면 전용. 비워 두면 미리듣기 없음
        [Min(0f)] public float previewStart;
    }
}
