using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    public class MapStage : MonoBehaviour
    {
        [SerializeField] private GameObject selectedObject;
        [SerializeField] private GameObject unselectedObject;
        [SerializeField] private StageDataSO stageData;

        [Header("Selection pin")]
        [SerializeField] private Image pinFrame;
        [SerializeField] private Image pinLabel;
        [SerializeField] private TMP_Text pinText;
        [SerializeField] private Sprite selectedPin;
        [SerializeField] private Sprite unselectedPin;

        public void IsSelectObject(bool isSelected)
        {
            selectedObject.SetActive(isSelected);
            unselectedObject.SetActive(!isSelected);

            if (pinFrame == null)
                return;

            Color foreground = isSelected ? Color.black : Color.white;
            pinFrame.sprite = isSelected ? selectedPin : unselectedPin;
            pinLabel.color = isSelected ? Color.white : Color.black;
            pinText.color = foreground;
        }

        public void Select() => SelectStageHandler.Instance?.MoveStage(this);

        public StageDataSO GetStageData() => stageData;
    }
}
