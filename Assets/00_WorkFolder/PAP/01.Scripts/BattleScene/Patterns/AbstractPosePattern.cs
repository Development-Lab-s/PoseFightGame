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

        // 훅은 팔이 몸 앞을 지나가서 웹캠으론 왼손 오른손이 자주 바뀜
        // (플레이 기록: 놓친 훅 노트의 절반 가까이가 반대 손 펀치로 인식)
        // 그래서 펀치 노트는 손은 상관없이 종류(잽 / 훅 / 어퍼)만 맞으면 받아 줌. 피하기 노트는 정확히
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
