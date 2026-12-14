using DG.Tweening;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    public sealed class DuckPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowDuck(sequence, DurationSecond);
        }
    }
}
