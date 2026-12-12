using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CreateAssetMenu(fileName = "Pattern", menuName = "SO/Pattern")]
    public sealed class Pattern : ScriptableObject
    {
        internal const float StandardCueLeadSeconds = 1.6f;

        [SerializeField] private PoseAction _requiredPoses;
        [SerializeField, Min(0f), Tooltip("Seconds before the target time to show the cue, unless the marker overrides it.")]
        private float _defaultCueLeadSeconds = StandardCueLeadSeconds;

        public PoseAction RequiredPoses => _requiredPoses;
        public float DefaultCueLeadSeconds => _defaultCueLeadSeconds;

        public bool AcceptsPose(PoseAction pose) => (_requiredPoses & pose) != 0;
    }
}
