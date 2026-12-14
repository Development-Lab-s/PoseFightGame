using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.Serialization;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    public sealed class ComicImpactFX : MonoBehaviour
    {
        [SerializeField] private MMF_Player perfect;
        [SerializeField] private MMF_Player good;
        [SerializeField] private MMF_Player miss;
        [SerializeField, FormerlySerializedAs("hitFeedback")] private MMF_Player hit;
        [SerializeField] private MMF_Player duck;
        [SerializeField] private MMF_Player slipLeft;
        [SerializeField] private MMF_Player slipRight;

        [Header("Hit Point")]
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform hitPoint;

        private const float MaxFromChest = 1.2f;
        private const float PeakMemory = 0.3f;
        private const PoseAction LeftHand = PoseAction.LeftPunch | PoseAction.LeftHook | PoseAction.LeftUppercut;

        private Vector3 _leftPeak, _rightPeak;
        private float _leftPeakTime = -1f, _rightPeakTime = -1f;

        private void LateUpdate()
        {
            Remember(leftGlove, ref _leftPeak, ref _leftPeakTime);
            Remember(rightGlove, ref _rightPeak, ref _rightPeakTime);
        }

        private static void Remember(Transform glove, ref Vector3 peak, ref float peakTime)
        {
            Vector3 now = glove.localPosition;
            bool tooOld = Time.unscaledTime - peakTime > PeakMemory;
            if (tooOld || now.z >= peak.z)
            {
                peak = now;
                peakTime = Time.unscaledTime;
            }
        }

        public void PlayStrike(bool isPerfect, PoseAction punch)
        {
            bool left = (punch & LeftHand) != 0;
            Transform glove = left ? leftGlove : rightGlove;
            MoveHitPoint(glove.parent.TransformPoint(left ? _leftPeak : _rightPeak));
            if (isPerfect) perfect.PlayFeedbacks();
            else good.PlayFeedbacks();
        }

        private void MoveHitPoint(Vector3 glove)
        {
            Transform eye = Camera.main.transform;
            Plane body = new Plane(-eye.forward, chest.position);
            Ray ray = new Ray(eye.position, glove - eye.position);
            Vector3 point = body.Raycast(ray, out float distance) ? ray.GetPoint(distance) : chest.position;
            hitPoint.position = chest.position + Vector3.ClampMagnitude(point - chest.position, MaxFromChest);
        }

        public void PlayMiss() => miss.PlayFeedbacks();

        public void PlayHit() => hit.PlayFeedbacks();

        public void PlayDodge(PoseAction dodge)
        {
            if (dodge == PoseAction.LeftSlip) slipLeft.PlayFeedbacks();
            else if (dodge == PoseAction.RightSlip) slipRight.PlayFeedbacks();
            else duck.PlayFeedbacks();
        }
    }
}
