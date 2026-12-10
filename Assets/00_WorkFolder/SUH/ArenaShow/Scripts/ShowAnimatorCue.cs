using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ShowAnimatorCue : MonoBehaviour, IShowResettable
    {
        [SerializeField] private float crossFade = .15f;
        [SerializeField] private string idleState = "IDLE";

        private Animator _animator;

        private void Awake() => _animator = GetComponent<Animator>();

        public void CrossFade(string state)
        {
            int hash = Animator.StringToHash(state);
            if (!_animator.HasState(0, hash))
            {
                Debug.LogWarning($"{state} 없음", this);
                return;
            }

            _animator.CrossFadeInFixedTime(hash, crossFade);
        }

        public void ResetShow() => CrossFade(idleState);

        private void AnimationEvent() { }

        private void AnimationEnd() { }
    }
}
