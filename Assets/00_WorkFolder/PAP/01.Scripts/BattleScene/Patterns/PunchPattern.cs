using DG.Tweening;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    public sealed class PunchPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowPunch(sequence, DurationSecond);
        }
    }
}
