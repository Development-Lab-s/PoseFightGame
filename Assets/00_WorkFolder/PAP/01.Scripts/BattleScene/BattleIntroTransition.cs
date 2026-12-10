using _00_WorkFolder.PAP._01.Scripts.Boss;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 컷씬 → 화면이 위아래로 열리며 전투 화면으로 → 적을 따라 도는 카메라 시작.
    // 위/아래 검은 막(topBar, bottomBar)의 세로 크기를 1 → 0으로 줄이면 가운데부터 화면이 열린다.
    // 열리는 순간 적 풋워크를 켜서, 카메라(적에 붙어 있음)가 적과 같이 돌기 시작한다.
    public class BattleIntroTransition : MonoBehaviour
    {
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;
        [SerializeField] private CinemachineCamera battleCamera;
        [SerializeField] private BoxerFootwork footwork;
        [SerializeField] private PlayableDirector cutscene;   // 비워두면 씬 시작하자마자 열린다
        [SerializeField] private PosePatternBattle patterns;  // 화면이 열리면 포즈 패턴 시작

        private const float CloseTime = 0.35f;   // 컷씬 끝 → 위아래에서 닫히는 시간
        private const float HoldTime = 0.3f;     // 닫힌 채로 잠깐 멈춤
        private const float OpenTime = 1.1f;     // 위아래로 열리는 시간
        private const float FovSettleTime = 1.6f;
        private const float ZoomInFov = 12f;     // 열릴 때 이만큼 당겨져 있다가 원래 화각으로 풀린다

        private float _battleFov;

        private void Awake()
        {
            footwork.enabled = false;   // 전환이 끝나기 전까지 적은 제자리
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

            SetBars(0f);   // 컷씬은 가리지 않는다
            cutscene.stopped += OnCutsceneStopped;
        }

        private void OnDestroy()
        {
            if (cutscene != null) cutscene.stopped -= OnCutsceneStopped;
        }

        private void OnCutsceneStopped(PlayableDirector _)
        {
            cutscene.stopped -= OnCutsceneStopped;

            // 컷씬 마지막 장면 → 위아래로 닫고 → 그 사이 전투 카메라로 바뀐 화면을 연다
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
