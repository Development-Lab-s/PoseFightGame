using DG.Tweening;
using _00_WorkFolder.SUH.ArenaShow.Scripts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public class CutsceneToBattle : MonoBehaviour
    {
        [SerializeField] private ArenaShowDirector cutscene;
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;
        [SerializeField] private AudioSource bell;   // 컷씬이 끝나면 울리는 경기 종

        private const string BattleSceneName = "BattleScene";
        private const float CloseTime = 0.45f;
        private const float HoldTime = 0.15f;

        private bool _isLoading;

        private void Awake()
        {
            SetBars(0f); 
        }

        private void OnEnable() => cutscene.Finished += OnCutsceneFinished;

        private void OnDisable() => cutscene.Finished -= OnCutsceneFinished;

        private void OnCutsceneFinished()
        {
            if (_isLoading) return;
            _isLoading = true;
            bell.Play();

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
