using DG.Tweening;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 덕: 화면 위쪽이 빨갛게 차오른다
    public sealed class DuckPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowDuck(sequence, DurationSecond);
        }
    }
}
