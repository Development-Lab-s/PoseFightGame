using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    [CreateAssetMenu(fileName = "StageDataSO", menuName = "Scriptable Objects/StageDataSO")]
    public class StageDataSO : ScriptableObject
    {
        public string stageName;
        public string stageDescription;
    }
}
