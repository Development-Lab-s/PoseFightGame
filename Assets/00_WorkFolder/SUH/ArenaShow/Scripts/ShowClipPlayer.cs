using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ShowClipPlayer : MonoBehaviour, IShowResettable
    {
        [SerializeField] private AnimationClip openClip;
        [SerializeField] private AnimationClip closeClip;

        private Animator _animator;
        private PlayableGraph _graph;

        private void Awake() => _animator = GetComponent<Animator>();

        private void OnDestroy() => DestroyGraph();

        public void PlayOpen() => Run(openClip, 0d);

        public void SnapOpen() => Run(openClip, openClip.length);

        public void SnapClosed() => Run(closeClip, closeClip.length);

        public void ResetShow() => SnapClosed();

        private void Run(AnimationClip clip, double time)
        {
            DestroyGraph();
            AnimationClipPlayable playable = AnimationPlayableUtilities.PlayClip(_animator, clip, out _graph);
            playable.SetTime(time);
            playable.SetDuration(clip.length);
            _graph.Evaluate();
        }

        private void DestroyGraph()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
