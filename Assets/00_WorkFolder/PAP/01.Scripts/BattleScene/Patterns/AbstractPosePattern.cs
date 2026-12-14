using DG.Tweening;
using Mori.PoseDetection;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    public abstract class AbstractPosePattern
    {
        public float DurationSecond { get; private set; }
        public PoseAction RequiredPoses { get; private set; }

        public abstract bool Apply(Sequence sequence, PoseCueViews views);
        public virtual bool MissOnTimeout => true;

        private const PoseAction Jabs = PoseAction.LeftPunch | PoseAction.RightPunch;
        private const PoseAction Hooks = PoseAction.LeftHook | PoseAction.RightHook;
        private const PoseAction Uppercuts = PoseAction.LeftUppercut | PoseAction.RightUppercut;

        public bool AcceptsPose(PoseAction pose)
        {
            PoseAction accepted = RequiredPoses;
            if ((accepted & Jabs) != 0) accepted |= Jabs;
            if ((accepted & Hooks) != 0) accepted |= Hooks;
            if ((accepted & Uppercuts) != 0) accepted |= Uppercuts;
            return (accepted & pose) != 0;
        }

        public static AbstractPosePattern Create(PoseAction poses, float duration)
        {
            AbstractPosePattern pattern = poses switch
            {
                PoseAction.Duck => new DuckPattern(),
                PoseAction.LeftSlip or PoseAction.RightSlip => new SlipPattern(),
                PoseAction.LeftHook or PoseAction.RightHook => new HookPattern(),
                PoseAction.LeftUppercut or PoseAction.RightUppercut => new UppercutPattern(),
                _ => new PunchPattern(),
            };
            pattern.RequiredPoses = poses;
            pattern.DurationSecond = duration;
            return pattern;
        }
    }
}
