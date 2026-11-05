using System;
using MoreMountains.Feedbacks;
using PoseFightGame.Feedbacks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts
{
    public class TestDamageLogic : MonoBehaviour
    {
        [SerializeField] private RhythmDataSO rhythmData;
        [SerializeField] private HealthSystem healthCompo;
        [SerializeField] private MMF_Player feedbackPlayer;
        [SerializeField] private AttackWarning attackWarning;

        private void OnEnable()
        {
            if (attackWarning != null)
                attackWarning.OnAttackReady.AddListener(ExecuteAttack);
        }

        private void OnDisable()
        {
            if (attackWarning == null) return;
            attackWarning.OnAttackReady.RemoveListener(ExecuteAttack);
            attackWarning.CancelWarning();
        }

        [ContextMenu("TestDamage")]
        public void TestDamageCharacter()
        {
            if (attackWarning != null)
                attackWarning.PlayWarning();
        }

        private void ExecuteAttack()
        {
            if (!isActiveAndEnabled) return;
            if (feedbackPlayer != null) feedbackPlayer.PlayFeedbacks();
            if (BattleSystem.Instance != null && rhythmData != null && healthCompo != null)
                BattleSystem.Instance.Submit(rhythmData, healthCompo);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                TestDamageCharacter();
        }
    }
}
