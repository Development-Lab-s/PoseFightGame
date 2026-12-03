using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// AnimationClip 하나를 이 오브젝트의 Animator 로 재생 (컨트롤러 없이). 링 철장 문 열기/닫기용.
    /// 클립이 끝나면 마지막 프레임 상태를 유지한다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class ShowClipPlayer : MonoBehaviour
    {
        public AnimationClip openClip;
        public AnimationClip closeClip;

        PlayableGraph _graph;

        public void Play(AnimationClip clip) => Run(clip, 0.0);

        /// <summary>클립의 마지막 프레임으로 바로 맞춤 (스킵할 때).</summary>
        public void Snap(AnimationClip clip) => Run(clip, clip != null ? clip.length : 0.0);

        public void PlayOpen() => Play(openClip);
        public void PlayClose() => Play(closeClip);
        public void SnapClosed() => Snap(closeClip);
        public void SnapOpen() => Snap(openClip);

        void Run(AnimationClip clip, double time)
        {
            if (clip == null) return;
            if (_graph.IsValid()) _graph.Destroy();
            AnimationClipPlayable playable = AnimationPlayableUtilities.PlayClip(GetComponent<Animator>(), clip, out _graph);
            playable.SetTime(time);
            playable.SetDuration(clip.length); // 끝나면 마지막 프레임에서 멈춤
            _graph.Evaluate();
        }

        void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
