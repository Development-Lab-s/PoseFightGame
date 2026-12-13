using _00_WorkFolder.JUN.Script.Music;
using _00_WorkFolder.PAP._01.Scripts.SelectScene.Stage;
using _00_WorkFolder.SUH.ArenaFX.Scripts;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace _00_WorkFolder.SUH.StageSelect.Scripts
{
    [ExecuteAlways]
    public sealed class AlbumChoice : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private AlbumSelection selection;
        [SerializeField] private MapStage stage;
        [SerializeField] private CDCaseReveal album;
        [SerializeField] private Transform model;
        [SerializeField] private Light spotLight;
        [SerializeField] private ArenaLightBeam beam;
        [SerializeField] private Renderer floorShadow;
        [SerializeField] private bool initiallySelected;
        [SerializeField] private float spotPower = 135f;

        private static readonly int Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int Focus = Shader.PropertyToID("_Focus");
        private static readonly int BaseTint = Shader.PropertyToID("baseColorFactor");
        private MaterialPropertyBlock _block;
        private Renderer[] _parts;
        private BoxCollider _hitBox;
        private Renderer _beamRenderer;
        private float _focus = -1f;

        public CDCaseReveal Album => album;
        public StageDataSO StageData => stage.GetStageData();
        public string StageName => StageData != null ? StageData.stageName : stage.name;
        public MusicData Music => StageData != null ? StageData.music : null;

        private void OnEnable()
        {
            _focus = -1f;
            _hitBox = GetComponent<BoxCollider>();
            _beamRenderer = beam != null ? beam.GetComponent<Renderer>() : null;
            if (!Application.isPlaying && model != null && floorShadow != null)
                Tint(initiallySelected ? 1f : 0f);
        }

        public void OnPointerClick(PointerEventData eventData) => selection.Select(this);

        // Move around the arena without turning the cover away from the camera.
        public void Place(Vector3 position, float focus)
        {
            transform.localPosition = position;
            if (Mathf.Approximately(_focus, focus)) return;
            _focus = focus;
            model.localScale = Vector3.one * Mathf.Lerp(0.73f, 1f, focus);
            model.localPosition = Vector3.down * 0.04f;
            _hitBox.size = new Vector3(5.8f, 10.8f, 3.7f) * model.localScale.x;
            _hitBox.center = new Vector3(0.14f, _hitBox.size.y * 0.5f, 0f);
            floorShadow.transform.localScale = Vector3.one * (10.4f * model.localScale.x);
            spotLight.intensity = spotPower * focus;
            spotLight.enabled = focus > 0f;
            beam.Multiplier = focus;
            _beamRenderer.enabled = focus > 0f;
            Tint(focus);
        }

        private void Tint(float focus)
        {
            _parts ??= model.GetComponentsInChildren<Renderer>();
            _block ??= new MaterialPropertyBlock();
            float brightness = Mathf.Lerp(0.1f, 1f, focus);
            _block.SetFloat(Exposure, brightness);
            _block.SetFloat(Focus, focus);
            _block.SetVector(BaseTint, new Vector4(brightness, brightness, brightness, 1f));
            foreach (Renderer part in _parts) part.SetPropertyBlock(_block);
            floorShadow.SetPropertyBlock(_block);
        }

        public void BeginReveal(bool selected)
        {
            const float fadeTime = 0.4f;
            DOTween.To(() => beam.Multiplier, v => beam.Multiplier = v, 0f, fadeTime)
                .SetTarget(beam).SetUpdate(true);
            if (selected) return;
            model.DOScale(0f, fadeTime).SetEase(Ease.InQuad).SetUpdate(true);
            floorShadow.transform.DOScale(0f, fadeTime).SetEase(Ease.InQuad).SetUpdate(true);
        }
    }
}
