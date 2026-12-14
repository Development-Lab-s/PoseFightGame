using _00_WorkFolder.SUH.ArenaFX.Scripts;
using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage
{
    public class MapStage : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private StageDataSO stageData;
        [SerializeField] private Light spotLight;
        [SerializeField] private ArenaLightBeam beam;

        private const float ClosedScale = 0.75f;
        private const float OpenLift = 0.4f;
        private const float OpenTime = 0.45f;
        private const float CloseTime = 0.3f;
        private const float LightOn = 1f;
        private const float LightOff = 0.15f;

        private float _baseHeight;
        private float _spotIntensity;

        private void Awake()
        {
            _baseHeight = model.localPosition.y;
            model.localScale = Vector3.one * ClosedScale;
            _spotIntensity = spotLight.intensity;
            SetLight(LightOff);
        }

        public void IsSelectObject(bool isSelected)
        {
            model.DOKill();
            float from = beam.Multiplier;
            DOTween.To(() => from, SetLight, isSelected ? LightOn : LightOff, OpenTime).SetTarget(model);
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
        }

        private void SetLight(float amount)
        {
            spotLight.intensity = _spotIntensity * amount;
            beam.Multiplier = amount;
        }

        public void Select() => SelectStageHandler.Instance?.MoveStage(this);

        public StageDataSO GetStageData() => stageData;
    }
}
