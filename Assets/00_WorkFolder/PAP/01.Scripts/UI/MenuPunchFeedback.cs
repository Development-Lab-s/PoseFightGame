using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.UI
{
    // 메뉴 화면(메인 · 선택 · 결과창)에서 확실한 잽이 인식되면 MMF_Player를 튼다 (화면 번쩍 + 버튼 튕김)
    // 이펙트 내용은 같은 오브젝트의 MMF_Player에서 고친다
    public sealed class MenuPunchFeedback : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private MMF_Player feedback;

        private void OnEnable() => runner.Catalog.MenuPunched += Play;

        private void OnDisable() => runner.Catalog.MenuPunched -= Play;

        private void Play() => feedback.PlayFeedbacks();
    }
}
