using DG.Tweening;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 잽: 가운데 링으로 바깥 링이 줄어든다
    public sealed class PunchPattern : AbstractPosePattern
    {
        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowPunch(sequence, DurationSecond);
        }
    }
}
