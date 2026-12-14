using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CreateAssetMenu(fileName = "Pattern", menuName = "SO/Pattern")]
    public sealed class Pattern : ScriptableObject
    {
        internal const float StandardCueLeadBeats = 1f;

        [SerializeField] private PoseAction _requiredPoses;
        [SerializeField, Min(0.5f), Tooltip("Beats before the note to show the cue, unless the marker overrides it. Rounded to half beats.")]
        private float _defaultCueLeadBeats = StandardCueLeadBeats;

        public PoseAction RequiredPoses => _requiredPoses;
        public float DefaultCueLeadBeats => _defaultCueLeadBeats;

        public bool AcceptsPose(PoseAction pose) => (_requiredPoses & pose) != 0;
    }
}
