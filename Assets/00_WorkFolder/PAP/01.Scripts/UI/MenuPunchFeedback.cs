using MoreMountains.Feedbacks;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.UI
{
    public sealed class MenuPunchFeedback : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private MMF_Player feedback;

        private void OnEnable() => runner.Catalog.MenuPunched += Play;

        private void OnDisable() => runner.Catalog.MenuPunched -= Play;

        private void Play() => feedback.PlayFeedbacks();
    }
}
