using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Walkout Gate SO", menuName = "SO/ArenaShow/Walkout Gate", order = 0)]
    public sealed class WalkoutGateSO : ScriptableObject
    {
        [field: SerializeField] public float ledIntensity { get; private set; } = 2f;
        [field: SerializeField] public float pulseSpeed { get; private set; } = .5f;
        [field: SerializeField] public float pulseAmount { get; private set; } = .35f;
        [field: SerializeField] public float strobeRate { get; private set; } = 8f;
        [field: SerializeField] public float strobeLedBoost { get; private set; } = 2.2f;
        [field: SerializeField] public float backLightBoost { get; private set; } = 1.6f;
    }
}
