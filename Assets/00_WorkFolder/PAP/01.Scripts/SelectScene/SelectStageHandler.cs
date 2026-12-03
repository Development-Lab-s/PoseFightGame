using System.Collections.Generic;
using _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public class SelectStageHandler : MonoBehaviour
    {
        public static SelectStageHandler Instance;
        public List<MapStage> mapStages;

        [SerializeField] private DragAndDropMove moveDrag;

        private MapStage currentStage;
        private int currentIndex;

        private void Awake() => Instance = this;

        private void Start()
        {
            if (mapStages.Count > 0)
                MoveStage(mapStages[0]);
        }

        public void MoveStage(MapStage targetStage)
        {
            int index = mapStages.IndexOf(targetStage);
            if (index >= 0)
                currentIndex = index;

            currentStage?.IsSelectObject(false);
            currentStage = targetStage;
            currentStage?.IsSelectObject(true);
            
            moveDrag.MoveCameraInstance(targetStage.transform.position);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || mapStages.Count == 0)
                return;

            int right = keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0;
            int left = keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0;
            if (right != left)
                MoveStage(mapStages[(currentIndex + right - left + mapStages.Count) % mapStages.Count]);
        }
    }
}
