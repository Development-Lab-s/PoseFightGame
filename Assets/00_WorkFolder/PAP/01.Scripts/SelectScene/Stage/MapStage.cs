using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    public class MapStage : MonoBehaviour
    {
        [SerializeField] private Transform model;   
        [SerializeField] private StageDataSO stageData;

        private const float ClosedScale = 0.75f;   
        private const float OpenLift = 0.4f;        
        private const float OpenTime = 0.45f;
        private const float CloseTime = 0.3f;

        private float _baseHeight;

        [Header("Selection pin")]
        [SerializeField] private Image pinFrame;
        [SerializeField] private Image pinLabel;
        [SerializeField] private TMP_Text pinText;
        [SerializeField] private Sprite selectedPin;
        [SerializeField] private Sprite unselectedPin;

        private void Awake()
        {
            _baseHeight = model.localPosition.y;
            model.localScale = Vector3.one * ClosedScale;
        }

        public void IsSelectObject(bool isSelected)
        {
            model.DOKill();
            if (isSelected)
            {
                model.DOScale(1f, OpenTime).SetEase(Ease.OutBack);
                model.DOLocalMoveY(_baseHeight + OpenLift, OpenTime).SetEase(Ease.OutBack);
            }
            else
            {
                model.DOScale(ClosedScale, CloseTime).SetEase(Ease.InOutQuad);
                model.DOLocalMoveY(_baseHeight, CloseTime).SetEase(Ease.InOutQuad);
            }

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
