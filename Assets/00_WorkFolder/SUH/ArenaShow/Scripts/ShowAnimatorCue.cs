using UnityEngine;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// UnityEvent 에서 인자 하나로 Animator 상태를 크로스페이드하기 위한 도우미 (보스 잽 → 아이들 등).
    /// </summary>
    public class ShowAnimatorCue : MonoBehaviour
    {
        public Animator animator;
        [Min(0f)] public float crossFade = 0.15f;

        void Reset() => animator = GetComponent<Animator>();

        public void CrossFade(string state)
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.CrossFadeInFixedTime(state, crossFade);
        }

        // 보스 잽 클립(Armature_Boxing_Jab)에 들어 있는 애니메이션 이벤트.
        // 게임플레이 스크립트가 없는 씬에서 연출로 잽을 재생할 때 "no receiver" 경고가 나지 않게 받기만 한다.
        void AnimationEvent() { }
        void AnimationEnd() { }
    }
}
