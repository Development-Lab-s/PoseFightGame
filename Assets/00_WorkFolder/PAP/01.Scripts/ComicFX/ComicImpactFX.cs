using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Serialization;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // 판정에 맞는 MMF_Player 하나를 틀어 주기만 한다.
    // 연기, 흔들림, 글자 같은 이펙트 내용은 코드가 아니라 BattleScene "Comic Feedbacks" 아래 MMF_Player에서 고친다.
    public sealed class ComicImpactFX : MonoBehaviour
    {
        [SerializeField] private MMF_Player perfect;    // Strike Perfect
        [SerializeField] private MMF_Player good;       // Strike Good
        [SerializeField, FormerlySerializedAs("hitFeedback")] private MMF_Player hit;   // Player Hit
        [SerializeField] private MMF_Player duck;       // Dodge Duck
        [SerializeField] private MMF_Player slipLeft;   // Dodge Slip Left
        [SerializeField] private MMF_Player slipRight;  // Dodge Slip Right

        // 내 펀치가 맞았을 때
        public void PlayStrike(bool isPerfect)
        {
            if (isPerfect) perfect.PlayFeedbacks();
            else good.PlayFeedbacks();
        }

        // 피하기를 놓쳐서 내가 맞았을 때
        public void PlayHit() => hit.PlayFeedbacks();

        // 피하기 성공
        public void PlayDodge(PoseAction dodge)
        {
            if (dodge == PoseAction.LeftSlip) slipLeft.PlayFeedbacks();
            else if (dodge == PoseAction.RightSlip) slipRight.PlayFeedbacks();
            else duck.PlayFeedbacks();
        }
    }
}
