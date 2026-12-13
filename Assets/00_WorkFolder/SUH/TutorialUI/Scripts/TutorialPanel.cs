using DG.Tweening;
using UnityEngine;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public class TutorialPanel : MonoBehaviour
    {
        private const float FadeTime = .2f;

        [SerializeField] private CanvasGroup _group;

        public virtual void Show()
        {
            gameObject.SetActive(true);
            _group.DOKill();
            _group.alpha = 0f;
            _group.DOFade(1f, FadeTime).SetUpdate(true).SetLink(gameObject);
        }

        public void Hide()
        {
            _group.DOKill();
            gameObject.SetActive(false);
        }
    }
}
