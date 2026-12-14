using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Events;

namespace PoseFightGame.Feedbacks
{
    [DisallowMultipleComponent]
    public sealed class AttackWarning : MonoBehaviour
    {
        [SerializeField] private MMF_Player warningFeedback;
        [SerializeField] private CanvasGroup visual;
        [SerializeField, Min(0.15f)] private float warningDuration = 1.05f;
        [SerializeField] private UnityEvent onAttackReady = new UnityEvent();
        [SerializeField] private UnityEvent onCancelled = new UnityEvent();

        public bool IsWarning { get; private set; }
        public float WarningDuration => warningDuration;
        public UnityEvent OnAttackReady => onAttackReady;
        public UnityEvent OnCancelled => onCancelled;

        private void Awake() => Hide();

        public bool TryPlayWarning()
        {
            if (!isActiveAndEnabled || IsWarning || visual == null || warningFeedback == null ||
                !warningFeedback.gameObject.activeInHierarchy || !warningFeedback.CanPlay)
                return false;

            warningFeedback.DurationMultiplier = Mathf.Max(0.15f, warningDuration);
            warningFeedback.Initialization();
            warningFeedback.RefreshCache();
            warningFeedback.ResetFeedbacks();
            warningFeedback.ResetAllCooldowns();
            IsWarning = true;
            visual.alpha = 1f;
            warningFeedback.PlayFeedbacks();
            return true;
        }

        [ContextMenu("Play Warning")]
        public void PlayWarning() => TryPlayWarning();

        public void CompleteWarning()
        {
            if (!IsWarning) return;
            IsWarning = false;
            Hide();
            onAttackReady.Invoke();
        }

        [ContextMenu("Cancel Warning")]
        public void CancelWarning()
        {
            if (!IsWarning) return;
            IsWarning = false;
            warningFeedback.StopFeedbacks();
            Hide();
            onCancelled.Invoke();
        }

        public void HandleFeedbackStopped()
        {
            if (!IsWarning) return;
            IsWarning = false;
            Hide();
            onCancelled.Invoke();
        }

        private void OnDisable() => CancelWarning();

        private void Hide()
        {
            if (visual == null) return;
            visual.alpha = 0f;
            visual.interactable = false;
            visual.blocksRaycasts = false;
        }
    }
}
