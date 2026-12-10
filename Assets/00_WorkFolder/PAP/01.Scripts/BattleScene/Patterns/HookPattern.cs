using DG.Tweening;
using Mori.PoseDetection;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 훅: 옆으로 지나가는 화살표
    public sealed class HookPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowHook(sequence, DurationSecond, RequiredPoses == PoseAction.LeftHook);
        }
    }
}
