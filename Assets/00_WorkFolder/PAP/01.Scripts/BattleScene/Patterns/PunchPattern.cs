using DG.Tweening;
using Mori.PoseDetection;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // 잽: 가운데 링으로 바깥 링이 줄어든다
    public sealed class PunchPattern : AbstractPosePattern
    {
        // 뒷손 스트레이트는 몸 안쪽으로 들어오면서 훅처럼 보일 때가 많아서 잽 노트는 훅도 받아 줌
        private const PoseAction Hooks = PoseAction.LeftHook | PoseAction.RightHook;

        public override bool AcceptsPose(PoseAction pose) => ((RequiredPoses | Hooks) & pose) != 0;

        public override bool Apply(Sequence sequence, PoseCueViews views)
        {
            return views.ShowPunch(sequence, DurationSecond);
        }
    }
}
