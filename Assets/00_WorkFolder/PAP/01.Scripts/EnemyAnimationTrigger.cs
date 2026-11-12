using System;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class EnemyAnimationTrigger : MonoBehaviour
    {
        public Action AnimationEventTrigger;
        public Action AnimationEndTrigger;

        private void AnimationEnd()
        {
            AnimationEndTrigger?.Invoke();
        }

        private void AnimationEvent()
        {
            AnimationEventTrigger?.Invoke();
        }
    }
}