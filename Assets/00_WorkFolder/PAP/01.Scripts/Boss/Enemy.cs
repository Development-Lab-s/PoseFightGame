using System;
using DG.Tweening;
using MoreMountains.Feedbacks;
using PoseFightGame.Feedbacks;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace _00_WorkFolder.PAP._01.Scripts.Boss
{
    public class Enemy : MonoBehaviour
    {
        [SerializeField] private RhythmDataSO rhythmData;
        [SerializeField] private HealthSystem healthCompo;
        [SerializeField] private MMF_Player feedbackPlayer;
        [SerializeField] private AttackWarning attackWarning;

        [Header("Settings")] 
        [SerializeField] private EnemyMovePositions enemyPositionHandler;

        private Animator _animator;
        private EnemyAnimationTrigger _enemyAnimation;

        private void OnDisable()
        {
            attackWarning.CancelWarning();
        }

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _enemyAnimation = GetComponentInChildren<EnemyAnimationTrigger>();
        }

        private void Start()
        {
            Patrol();
        }

        [ContextMenu("TestDamage")]
        public void TestDamageCharacter()
        {
            if (attackWarning != null)
            {
                attackWarning.PlayWarning();
                ExecuteAttack();
            }
        }

        private void ExecuteAttack()
        {
            if (!isActiveAndEnabled) return;
            _animator.CrossFade(rhythmData.AnimationHash,0.2f,0,0f);
            _enemyAnimation.AnimationEventTrigger += HandleOnTriggerEvent;
            _enemyAnimation.AnimationEndTrigger += HandleOnTriggerEnd;

        }

        private void HandleOnTriggerEnd()
        {
            _enemyAnimation.AnimationEventTrigger -= HandleOnTriggerEvent;
            _enemyAnimation.AnimationEndTrigger -= HandleOnTriggerEnd;
            _animator.CrossFade("IDLE",0.2f,0,0f);
        }

        private void HandleOnTriggerEvent()
        {
            if (feedbackPlayer != null) feedbackPlayer.PlayFeedbacks();
            if (BattleSystem.Instance != null && rhythmData != null && healthCompo != null)
                BattleSystem.Instance.Submit(rhythmData, healthCompo);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                TestDamageCharacter();
        }

        private void Patrol()
        {
            Vector3 targetPos = enemyPositionHandler.GetNextPoint().position;
            Vector3 dir = (targetPos - transform.position);
            transform.DORotate(Quaternion.LookRotation(dir).eulerAngles, 0.7f);
            transform.DOMove(targetPos, (targetPos - transform.position).magnitude).OnComplete(Patrol).SetEase(Ease.Linear);
        }
    }
}