using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class DamageOverlayUI : MonoBehaviour
    {
        [SerializeField] private Image overlayImage;
        [SerializeField, Range(0f, 1f)] private float lightHitOpacity = .58f;
        [SerializeField, Range(0f, 1f)] private float heavyHitOpacity = .95f;
        [SerializeField, Min(.01f)] private float lightHitDuration = .19f;
        [SerializeField, Min(.01f)] private float heavyHitDuration = .31f;

        private Tween fade;

        public void PlayPlayerHit(int damageTaken)
        {
            if (damageTaken <= 0) return;

            float strength = Mathf.InverseLerp(1, 7, damageTaken);
            FadeOverlay(Mathf.Lerp(lightHitOpacity, heavyHitOpacity, strength),
                Mathf.Lerp(lightHitDuration, heavyHitDuration, strength));
        }

        public void StartOverlay(float duration = .2f) => FadeOverlay(lightHitOpacity, duration);

        private void FadeOverlay(float opacity, float duration)
        {
            if (!isActiveAndEnabled || overlayImage == null) return;

            fade?.Kill();
            Color color = overlayImage.color;
            color.a = Mathf.Max(opacity, color.a);
            overlayImage.color = color;
            fade = overlayImage.DOFade(0, duration).SetEase(Ease.OutQuad).OnKill(() => fade = null);
        }

        private void OnDisable()
        {
            fade?.Kill();
            if (overlayImage == null) return;

            Color color = overlayImage.color;
            color.a = 0;
            overlayImage.color = color;
        }
    }
}
