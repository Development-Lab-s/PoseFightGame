using _00_WorkFolder.SUH.ArenaShow.Scripts;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    // 컷씬: 두 팔을 머리 위로 들고 있으면 건너뛰기 게이지가 참 (키를 길게 누른 것과 같음)
    public class CutsceneArmsUpSkip : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private ArenaShowDirector cutscene;

        private const float ArmsUpHeight = 0.9f;   // 손목이 어깨보다 이만큼 위 (어깨너비 기준, 머리 위쯤)

        private void Update()
        {
            PoseFrame frame = runner.Latest;
            cutscene.HoldSkip = frame.IsVisible(BodyJoint.LeftWrist) && frame.IsVisible(BodyJoint.RightWrist) &&
                                frame.IsVisible(BodyJoint.LeftShoulder) && frame.IsVisible(BodyJoint.RightShoulder) &&
                                frame.Body(BodyJoint.LeftWrist).y > ArmsUpHeight &&
                                frame.Body(BodyJoint.RightWrist).y > ArmsUpHeight;
        }
    }
}
