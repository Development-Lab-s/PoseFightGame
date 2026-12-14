using _00_WorkFolder.SUH.ArenaShow.Scripts;
using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene
{
    public class CutsceneArmsUpSkip : MonoBehaviour
    {
        [SerializeField] private PoseDetectionRunner runner;
        [SerializeField] private ArenaShowDirector cutscene;

        private const float ArmsUpHeight = 0.9f;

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
