using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _00_WorkFolder.PAP._01.Scripts.UI
{
    public sealed class SceneFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup cover;

        private const float FadeTime = 0.4f;

        private static SceneFader _current;
        private bool _loading;

        private void Awake()
        {
            _current = this;
            cover.alpha = 1f;
        }

        private void Start()
        {
            cover.DOFade(0f, FadeTime).SetUpdate(true).SetLink(gameObject);
            AudioListener.volume = 1f;
        }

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
            DOTween.To(() => AudioListener.volume, value => AudioListener.volume = value, 0f, FadeTime).SetUpdate(true).SetLink(gameObject);
            cover.DOFade(1f, FadeTime).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => SceneManager.LoadScene(sceneName));
        }
    }
}
