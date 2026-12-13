using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.UI
{
    // 씬을 바꿀 때: 화면이 검게 어두워졌다가 → 다음 씬을 열고 → 새 씬에서 다시 밝아진다.
    // 씬마다 "Scene Fader" 프리팹을 하나씩 둔다. 씬 이동은 SceneFader.Load("씬 이름") 으로.
    public sealed class SceneFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup cover;   // 화면 전체를 덮는 검은 그림

        private const float FadeTime = 0.4f;

        private static SceneFader _current;   // 지금 씬의 페이더
        private bool _loading;

        private void Awake()
        {
            _current = this;
            cover.alpha = 1f;   // 검은 화면으로 시작해서
        }

        private void Start()
        {
            cover.DOFade(0f, FadeTime).SetUpdate(true).SetLink(gameObject);   // 밝아짐
            AudioListener.volume = 1f;   // 앞 씬에서 줄인 소리 다시 켜기
        }

        // 검게 어두워진 뒤 씬 이동 (페이더가 없는 씬이면 바로 이동)
        public static void Load(string sceneName)
        {
            if (_current == null)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }
            _current.FadeAndLoad(sceneName);
        }

        private void FadeAndLoad(string sceneName)
        {
            if (_loading) return;
            _loading = true;
            cover.DOKill();
            DOTween.To(() => AudioListener.volume, value => AudioListener.volume = value, 0f, FadeTime).SetUpdate(true).SetLink(gameObject);   // 소리도 같이 줄어듦
            cover.DOFade(1f, FadeTime).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => SceneManager.LoadScene(sceneName));
        }
    }
}
