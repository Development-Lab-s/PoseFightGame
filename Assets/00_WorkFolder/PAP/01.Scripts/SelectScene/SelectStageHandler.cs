using _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public class SelectStageHandler : MonoBehaviour
    {
        public static SelectStageHandler Instance;

        private MapStage currentStage;


        private void Awake() => Instance = this;
        
        public void MoveStage(MapStage targetStage)
        {
            currentStage?.IsSelectObject(false);
            currentStage = targetStage;
            currentStage?.IsSelectObject(true);
        }
    }
}
