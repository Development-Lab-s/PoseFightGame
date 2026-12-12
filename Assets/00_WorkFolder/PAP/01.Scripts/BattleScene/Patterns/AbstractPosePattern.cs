using DG.Tweening;
using Mori.PoseDetection;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // KJS의 AbstractPattern과 같은 모양.
    // 패턴마다 "화면에 어떻게 띄울지"(Apply)만 정하고, 판정은 MusicPlayer(= PatternManager)가 한다.
    public abstract class AbstractPosePattern
    {
        public float DurationSecond { get; private set; }   // 큐가 뜬 뒤 맞춰야 하는 순간까지 걸리는 시간
        public PoseAction RequiredPoses { get; private set; }

        public abstract bool Apply(Sequence sequence, PoseCueViews views);
        public virtual bool MissOnTimeout => true;   // 끝까지 못 맞추면 MISS

        public virtual bool AcceptsPose(PoseAction pose) => (RequiredPoses & pose) != 0;

        // 타임라인 마커에 넣은 Pattern 에셋 → 패턴 클래스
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
