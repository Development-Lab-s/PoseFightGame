using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Show Director SO", menuName = "SO/ArenaShow/Director", order = 0)]
    public sealed class ShowDirectorSO : ScriptableObject
    {
        [field: SerializeField] public bool allowSkip { get; private set; } = true;
        [field: SerializeField] public bool skipWithMouse { get; private set; }
        [field: SerializeField] public float skipHoldTime { get; private set; } = 1.2f;
        [field: SerializeField] public float skipDrainSpeed { get; private set; } = 2.5f;
        [field: SerializeField] public float skipInputGrace { get; private set; } = .6f;
        [field: SerializeField] public float followSpotHeight { get; private set; } = 15f;
        [field: SerializeField] public float followSpotBack { get; private set; } = 5f;
        [field: SerializeField] public float followSpotTargetIntensity { get; private set; } = .4f;
        [field: SerializeField] public float eyeHeight { get; private set; } = 1.75f;
        [field: SerializeField] public float ambientFlashRate { get; private set; } = 1.5f;
        [field: SerializeField] public float letterboxOutTime { get; private set; } = .9f;
        [field: SerializeField] public float dipBlackHold { get; private set; } = .35f;
    }
}
