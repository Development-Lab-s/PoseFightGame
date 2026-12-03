using Mori.PoseDetection;
using UnityEngine;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CreateAssetMenu(fileName = "Pattern", menuName = "SO/Pattern")]
    public sealed class Pattern : ScriptableObject
    {
        [SerializeField] private PoseAction _requiredPoses;

        public PoseAction RequiredPoses => _requiredPoses;

        public bool AcceptsPose(PoseAction pose) => (_requiredPoses & pose) != 0;
    }
}
