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
        [SerializeField] private MMF_Player miss;       // Strike Miss
        [SerializeField, FormerlySerializedAs("hitFeedback")] private MMF_Player hit;   // Player Hit
        [SerializeField] private MMF_Player duck;       // Dodge Duck
        [SerializeField] private MMF_Player slipLeft;   // Dodge Slip Left
        [SerializeField] private MMF_Player slipRight;  // Dodge Slip Right

        [Header("Hit Point")]
        [SerializeField] private Transform leftGlove;   // 1인칭 글러브 (화면에 보이는 내 주먹)
        [SerializeField] private Transform rightGlove;
        [SerializeField] private Transform chest;       // 적 가슴 뼈 (이펙트가 뜨는 깊이)
        [SerializeField] private Transform hitPoint;    // 이펙트가 날아갈 자리 (Strike 피드백의 "move to chest" 목적지)

        private const float MaxFromChest = 1.2f;   // 가슴에서 이만큼(m)까지만 벗어나게 (머리~배, 양 어깨 정도. 화면 밖으로 튀는 것만 막음)
        private const float PeakMemory = 0.3f;     // 최근 이 시간(초) 동안 글러브가 제일 멀리 뻗은 자리를 기억
        private const PoseAction LeftHand = PoseAction.LeftPunch | PoseAction.LeftHook | PoseAction.LeftUppercut;

        // 글러브가 제일 앞으로 뻗었던 자리 (판정은 펀치 도중에 나서, 그때 글러브가 아직 덜 뻗었을 수 있음)
        private Vector3 _leftPeak, _rightPeak;
        private float _leftPeakTime = -1f, _rightPeakTime = -1f;

        private void LateUpdate()
        {
            Remember(leftGlove, ref _leftPeak, ref _leftPeakTime);
            Remember(rightGlove, ref _rightPeak, ref _rightPeakTime);
        }

        // 글러브는 카메라 밑에 있어서 localPosition.z 가 클수록 앞으로 뻗은 것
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

        // 내 펀치가 맞았을 때: 때린 손 글러브가 적 몸에 닿는 자리에 이펙트
        public void PlayStrike(bool isPerfect, PoseAction punch)
        {
            bool left = (punch & LeftHand) != 0;
            Transform glove = left ? leftGlove : rightGlove;
            MoveHitPoint(glove.parent.TransformPoint(left ? _leftPeak : _rightPeak));
            if (isPerfect) perfect.PlayFeedbacks();
            else good.PlayFeedbacks();
        }

        // 카메라에서 글러브 쪽으로 쏜 선이 적 가슴 깊이의 면과 만나는 곳 = 화면에서 글러브가 겹쳐 보이는 적 몸 위치
        private void MoveHitPoint(Vector3 glove)
        {
            Transform eye = Camera.main.transform;
            Plane body = new Plane(-eye.forward, chest.position);
            Ray ray = new Ray(eye.position, glove - eye.position);
            Vector3 point = body.Raycast(ray, out float distance) ? ray.GetPoint(distance) : chest.position;
            hitPoint.position = chest.position + Vector3.ClampMagnitude(point - chest.position, MaxFromChest);
        }

        // 펀치를 놓쳤을 때 MISS 글자
        public void PlayMiss() => miss.PlayFeedbacks();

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
