using DG.Tweening;
using Mori.PoseDetection;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 슬립: 피해야 하는 반대쪽이 빨갛게 차오른다
    public sealed class SlipPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowSlip(sequence, DurationSecond, RequiredPoses == PoseAction.LeftSlip);
        }
    }
}
