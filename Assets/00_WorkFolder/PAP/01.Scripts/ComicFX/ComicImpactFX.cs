using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Picks the MMF_Player for the judgement and plays it. Everything the effect does - the swirl ring, the word
    // wrapped round the enemy, smoke / fire / shards, speed lines, camera shake, flash, the stamp - is authored
    // as feedbacks in those MMF_Players (see "Comic Feedbacks" in BattleScene).
    // Strike: the player lands a punch (health goes up). Hit: the enemy lands a punch (OnPlayerHit).
    public sealed class ComicImpactFX : MonoBehaviour
    {
        [SerializeField] private HealthSystem health;
        [SerializeField] private RgbSplitDirector rgbSplit;
        [SerializeField] private MMF_Player[] strikeFeedbacks; // bad, good, perfect
        [SerializeField] private MMF_Player hitFeedback;
        [SerializeField] private MMF_Player[] dodgeFeedbacks; // duck, slip left, slip right

        private const int WeakAmount = 1;
        private const int PerfectAmount = 7;

        private int _lastHealth = -1;
        private int _testStep;

        private void OnEnable()
        {
            health.OnHealthBarChanged.AddListener(OnHealthChanged);
            health.OnPlayerHit.AddListener(PlayHit);
        }

        private void OnDisable()
        {
            health.OnHealthBarChanged.RemoveListener(OnHealthChanged);
            health.OnPlayerHit.RemoveListener(PlayHit);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            // Test keys do not touch health, so they kick the RGB split themselves.
            if (keyboard.fKey.wasPressedThisFrame)
            {
                int amount = new[] { 1, 3, 7 }[_testStep++ % 3];
                rgbSplit.Punch(amount);
                PlayStrike(amount);
            }
            if (keyboard.hKey.wasPressedThisFrame)
            {
                rgbSplit.Hit();
                PlayHit(3);
            }
            if (keyboard.jKey.wasPressedThisFrame)
                PlayDodge(new[] { PoseAction.Duck, PoseAction.LeftSlip, PoseAction.RightSlip }[_testStep++ % 3]);
        }

        private void OnHealthChanged(int current, int max)
        {
            int gained = _lastHealth < 0 ? 0 : current - _lastHealth;
            _lastHealth = current;
            if (gained > 0) PlayStrike(gained);
        }

        public void PlayStrike(int amount)
        {
            int grade = amount >= PerfectAmount ? 2 : amount > WeakAmount ? 1 : 0;
            strikeFeedbacks[grade].PlayFeedbacks();
        }

        public void PlayHit(int damageTaken) => hitFeedback.PlayFeedbacks();

        public void PlayDodge(PoseAction dodge)
        {
            int index = dodge == PoseAction.LeftSlip ? 1 : dodge == PoseAction.RightSlip ? 2 : 0;
            dodgeFeedbacks[index].PlayFeedbacks();
        }
    }
}
