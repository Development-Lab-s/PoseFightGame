using DG.Tweening;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 컷씬(입장 쇼)이 끝나면(스킵 포함) 화면을 위아래에서 닫고 배틀신을 불러온다.
    // 배틀신은 닫힌 화면에서 시작해 위아래로 열린다 (BattleIntroTransition).
    public class CutsceneToBattle : MonoBehaviour
    {
        [SerializeField] private ArenaShowDirector cutscene;
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;

        private const string BattleSceneName = "BattleScene";
        private const float CloseTime = 0.45f;
        private const float HoldTime = 0.15f;

        private bool _isLoading;

        private void Awake()
        {
            SetBars(0f);   // 컷씬 동안은 열어둔다
        }

        private void OnEnable() => cutscene.Finished += OnCutsceneFinished;

        private void OnDisable() => cutscene.Finished -= OnCutsceneFinished;

        private void OnCutsceneFinished()
        {
            if (_isLoading) return;
            _isLoading = true;

            DOTween.Sequence()
                .Append(topBar.DOScaleY(1f, CloseTime).SetEase(Ease.InCubic))
                .Join(bottomBar.DOScaleY(1f, CloseTime).SetEase(Ease.InCubic))
                .AppendInterval(HoldTime)
                .AppendCallback(() => SceneManager.LoadScene(BattleSceneName))
                .SetLink(gameObject);
        }

        private void SetBars(float scaleY)
        {
            topBar.localScale = new Vector3(1f, scaleY, 1f);
            bottomBar.localScale = new Vector3(1f, scaleY, 1f);
        }
    }
}
