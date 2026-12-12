using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Picks the MMF_Player for the judgement and plays it. Everything the effect does - the swirl ring, the word
    // wrapped round the enemy, smoke / fire / shards, speed lines, camera shake, flash, the stamp - is authored
    // as feedbacks in those MMF_Players (see "Comic Feedbacks" in BattleScene).
    // PosePatternBattle calls these per judgement - Strike: the player lands a punch. Hit: the enemy lands a punch.
    public sealed class ComicImpactFX : MonoBehaviour
    {
        [SerializeField, Tooltip("끄면 타격/피격/회피 이펙트와 RGB 충격을 재생하지 않는다 (판정은 그대로).")]
        private bool playEffects = false;
        [SerializeField] private RgbSplitDirector rgbSplit;
        [SerializeField] private MMF_Player[] strikeFeedbacks; // bad, good, perfect
        [SerializeField] private MMF_Player hitFeedback;
        [SerializeField] private MMF_Player[] dodgeFeedbacks; // duck, slip left, slip right

        private const int WeakAmount = 1;
        private const int PerfectAmount = 7;

        private int _testStep;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.fKey.wasPressedThisFrame)
                PlayStrike(new[] { 1, 3, 7 }[_testStep++ % 3]);
            if (keyboard.hKey.wasPressedThisFrame)
                PlayHit();
            if (keyboard.jKey.wasPressedThisFrame)
                PlayDodge(new[] { PoseAction.Duck, PoseAction.LeftSlip, PoseAction.RightSlip }[_testStep++ % 3]);
        }

        public void PlayStrike(int amount)
        {
            if (!playEffects) return;
            int grade = amount >= PerfectAmount ? 2 : amount > WeakAmount ? 1 : 0;
            strikeFeedbacks[grade].PlayFeedbacks();
            rgbSplit.Punch(amount);
        }

        // 판정 없는 펀치: 판정 글자 없이 화면만 살짝
        public void PlayWhiff() => rgbSplit.Punch(WeakAmount);

        public void PlayHit()
        {
            if (!playEffects) return;
            hitFeedback.PlayFeedbacks();
            rgbSplit.Hit();
        }

        public void PlayDodge(PoseAction dodge)
        {
            if (!playEffects) return;
            int index = dodge == PoseAction.LeftSlip ? 1 : dodge == PoseAction.RightSlip ? 2 : 0;
            dodgeFeedbacks[index].PlayFeedbacks();
        }
    }
}
