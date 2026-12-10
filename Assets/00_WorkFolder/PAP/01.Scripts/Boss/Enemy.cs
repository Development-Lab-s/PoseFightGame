using MoreMountains.Feedbacks;
using PoseFightGame.Feedbacks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.Boss
{
    public class Enemy : MonoBehaviour
    {
        [SerializeField] private RhythmDataSO rhythmData;
        [SerializeField] private HealthSystem healthCompo;
        [SerializeField] private MMF_Player feedbackPlayer;
        [SerializeField] private AttackWarning attackWarning;

        [Header("Settings")]
        [SerializeField] private BoxerFootwork footwork;
        [SerializeField] private RgbSplitDirector rgbSplit;

        private Animator _animator;
        private EnemyAnimationTrigger _enemyAnimation;
        private bool _patternAttack;   // 포즈 패턴 공격은 판정(MusicPlayer)이 데미지를 정한다

        private void OnDisable()
        {
            attackWarning.CancelWarning();
        }

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _enemyAnimation = GetComponentInChildren<EnemyAnimationTrigger>();
        }

        [ContextMenu("TestDamage")]
        public void TestDamageCharacter()
        {
            if (attackWarning != null)
            {
                attackWarning.PlayWarning();
                _patternAttack = false;
                ExecuteAttack(rhythmData.AnimationHash);
            }
        }

        // 포즈 패턴 공격: 모션만 재생. 피했는지는 판정이 정하고, 맞으면 체력 이벤트로 피격 이펙트가 나온다
        public void PlayPatternAttack(string stateName)
        {
            _patternAttack = true;
            ExecuteAttack(Animator.StringToHash(stateName));
        }

        private void ExecuteAttack(int stateHash)
        {
            if (!isActiveAndEnabled) return;
            footwork.WindUp();
            rgbSplit.Tension();
            _animator.CrossFade(stateHash,0.2f,0,0f);
            _enemyAnimation.AnimationEventTrigger -= HandleOnTriggerEvent;
            _enemyAnimation.AnimationEndTrigger -= HandleOnTriggerEnd;
            _enemyAnimation.AnimationEventTrigger += HandleOnTriggerEvent;
            _enemyAnimation.AnimationEndTrigger += HandleOnTriggerEnd;
        }

        private void HandleOnTriggerEnd()
        {
            _enemyAnimation.AnimationEventTrigger -= HandleOnTriggerEvent;
            _enemyAnimation.AnimationEndTrigger -= HandleOnTriggerEnd;
            _animator.CrossFade("IDLE",0.2f,0,0f);
            footwork.Recover();
            rgbSplit.Release();
        }

        private void HandleOnTriggerEvent()
        {
            footwork.Lunge();
            if (_patternAttack) return;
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