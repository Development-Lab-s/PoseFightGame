using _00_WorkFolder.PAP._01.Scripts.Boss;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public class BattleIntroTransition : MonoBehaviour
    {
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;
        [SerializeField] private CinemachineCamera battleCamera;
        [SerializeField] private BoxerFootwork footwork;
        [SerializeField] private PlayableDirector cutscene;
        [SerializeField] private PosePatternBattle patterns;

        private const float CloseTime = 0.35f;
        private const float HoldTime = 0.3f;
        private const float OpenTime = 1.1f;
        private const float FovSettleTime = 1.6f;
        private const float ZoomInFov = 12f;

        private float _battleFov;

        private void Awake()
        {
            footwork.enabled = false;
            _battleFov = battleCamera.Lens.FieldOfView;
        }

        private void Start()
        {
            if (cutscene == null)
            {
                SetBars(1f);
                Open();
                return;
            }

            SetBars(0f);
            cutscene.stopped += OnCutsceneStopped;
        }

        private void OnDestroy()
        {
            if (cutscene != null) cutscene.stopped -= OnCutsceneStopped;
        }

        private void OnCutsceneStopped(PlayableDirector _)
        {
            cutscene.stopped -= OnCutsceneStopped;

            DOTween.Sequence()
                .Append(topBar.DOScaleY(1f, CloseTime).SetEase(Ease.InQuad))
                .Join(bottomBar.DOScaleY(1f, CloseTime).SetEase(Ease.InQuad))
                .AppendCallback(Open)
                .SetLink(gameObject);
        }

        private void Open()
        {
            SetFov(_battleFov - ZoomInFov);

            DOTween.Sequence()
                .AppendInterval(HoldTime)
                .AppendCallback(() =>
                {
                    footwork.enabled = true;
                    if (patterns != null) patterns.StartBattle();
                })
                .Append(topBar.DOScaleY(0f, OpenTime).SetEase(Ease.InOutCubic))
                .Join(bottomBar.DOScaleY(0f, OpenTime).SetEase(Ease.InOutCubic))
                .Join(DOTween.To(() => battleCamera.Lens.FieldOfView, SetFov, _battleFov, FovSettleTime).SetEase(Ease.OutCubic))
                .SetLink(gameObject);
        }

        private void SetBars(float scaleY)
        {
            topBar.localScale = new Vector3(1f, scaleY, 1f);
            bottomBar.localScale = new Vector3(1f, scaleY, 1f);
        }

        private void SetFov(float fov) => battleCamera.Lens.FieldOfView = fov;
    }
}
