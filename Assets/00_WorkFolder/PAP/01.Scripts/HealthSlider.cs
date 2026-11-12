using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class HealthSlider : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private Image damageTrail;
        [SerializeField] private Color damageTrailColor = new Color(.89f, .32f, .21f, .95f);
        [SerializeField, Min(0f)] private float damageTrailHold = .09f;
        [SerializeField, Min(.01f)] private float damageTrailDuration = .28f;

        private int maxHealth;
        private float current;
        private float trailEnd;
        private Tween fade;

        public void ChangeHealthPoint(int health, int maxHealth)
        {
            float next = maxHealth > 0 ? Mathf.Clamp01((float)health / maxHealth) : 0f;
            if (next >= current) ClearDamageTrail();

            this.maxHealth = maxHealth;
            current = next;
            slider.normalizedValue = current;
        }

        // The health change event has already moved the real fill when this runs.
        public void ShowDamageTrail(int damageTaken)
        {
            if (!isActiveAndEnabled || damageTrail == null || slider.fillRect == null || maxHealth <= 0 || damageTaken <= 0)
                return;

            float previous = Mathf.Clamp01(current + (float)damageTaken / maxHealth);
            trailEnd = fade == null ? previous : Mathf.Max(trailEnd, previous);
            fade?.Kill();
            PositionDamageTrail();
            damageTrail.color = damageTrailColor;
            fade = damageTrail.DOFade(0, damageTrailDuration).SetDelay(damageTrailHold)
                .SetEase(Ease.InQuad).OnKill(() => fade = null);
        }

        private void PositionDamageTrail()
        {
            RectTransform fill = slider.fillRect;
            RectTransform trail = damageTrail.rectTransform;
            Slider.Direction direction = slider.direction;
            int axis = direction == Slider.Direction.LeftToRight || direction == Slider.Direction.RightToLeft ? 0 : 1;
            bool reversed = direction == Slider.Direction.RightToLeft || direction == Slider.Direction.TopToBottom;

            Vector2 min = fill.anchorMin;
            Vector2 max = fill.anchorMax;
            min[axis] = reversed ? 1f - trailEnd : current;
            max[axis] = reversed ? 1f - current : trailEnd;
            trail.anchorMin = min;
            trail.anchorMax = max;

            // Match the moving edge of the existing fill, including its padding.
            Vector2 offsetMin = fill.offsetMin;
            Vector2 offsetMax = fill.offsetMax;
            float edgeOffset = reversed ? offsetMin[axis] : offsetMax[axis];
            offsetMin[axis] = edgeOffset;
            offsetMax[axis] = edgeOffset;
            trail.offsetMin = offsetMin;
            trail.offsetMax = offsetMax;
        }

        private void OnDisable() => ClearDamageTrail();

        private void ClearDamageTrail()
        {
            fade?.Kill();
            if (damageTrail == null) return;

            Color color = damageTrail.color;
            color.a = 0;
            damageTrail.color = color;
        }
    }
}
