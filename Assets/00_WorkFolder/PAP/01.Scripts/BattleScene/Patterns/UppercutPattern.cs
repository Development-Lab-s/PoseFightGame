using DG.Tweening;
using Mori.PoseDetection;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    public sealed class UppercutPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowUppercut(sequence, DurationSecond, RequiredPoses == PoseAction.LeftUppercut);
        }
    }
}
