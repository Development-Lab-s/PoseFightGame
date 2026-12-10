using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts.Data
{
    [CreateAssetMenu(fileName = "New Boxer Height SO", menuName = "SO/ArenaShow/Boxer Height", order = 0)]
    public sealed class BoxerHeightSO : ScriptableObject
    {
        [field: SerializeField] public float playerHeight { get; private set; } = 2.1f;
        [field: SerializeField] public float bossHeight { get; private set; } = 3.75f;
        [field: SerializeField] public float eyeRatio { get; private set; } = .93f;

        public float PlayerEye => playerHeight * eyeRatio;
        public float BossEye => bossHeight * eyeRatio;
    }
}
